using System.Collections.Generic;
using UnityEngine;

/*
 Parcours généré par morceaux (chunks) devant la caméra et détruit derrière elle.
 Chaque morceau reste franchissable : saut 3,3 m de haut / ~9 m de long, grappin, glissade.
*/
public class GrappleSurface : MonoBehaviour { }

public class Crate : MonoBehaviour
{
    public OutPlayer Owner;      // celui qui l'a posée ne se la prend pas tout de suite
    public float OwnerSafeUntil;

    void OnTriggerEnter2D(Collider2D other)
    {
        var p = other.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive) return;
        if (p == Owner && Time.time < OwnerSafeUntil) return;
        p.Stun();
        OutFx.Burst(transform.position, OutArt.White, 8);
        OutFx.Pop("BAM!", transform.position + Vector3.up * 1.4f, OutArt.White, 1.8f);
        Destroy(gameObject);
    }
}

public class BoostGem : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        var p = other.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive) return;
        p.AddBoost(.25f);
        OutFx.Burst(transform.position, OutArt.Blue, 5);
        Destroy(gameObject);
    }
}

// Boîte rouge « ? » : donne un objet au hasard si on n'en tient pas, réapparaît après 3 s
public class ItemBox : MonoBehaviour
{
    float hiddenUntil;
    void Update()
    {
        bool visible = Time.time >= hiddenUntil;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f) * 6f);
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time < hiddenUntil) return;
        var p = other.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive || p.Item != OutItem.None) return;
        // En solo, pas de grappin doré (personne devant à attraper)
        var pool = OutLevel.Solo ? new[] { OutItem.Crates, OutItem.Shield } : new[] { OutItem.Crates, OutItem.GoldHook, OutItem.Shield };
        p.GiveItem(pool[Random.Range(0, pool.Length)]);
        OutFx.Burst(transform.position, OutArt.Red, 8);
        hiddenUntil = Time.time + 3f;
    }
}

public class OutLevel : MonoBehaviour
{
    public static bool Solo;
    static OutLevel instance;
    void Awake() => instance = this;

    public const float CeilingHeight = 8.5f;   // hauteur des plafonds au-dessus du sol

    struct Chunk { public GameObject root; public float endX; }
    readonly List<Chunk> chunks = new();
    float cursorX, h;
    System.Random rng;

    public float Difficulty { get; set; }      // 0 → 1, augmenté par le jeu

    public void Build(int seed, float startX)
    {
        Clear();
        rng = new System.Random(seed);
        h = 0;
        cursorX = startX - 40f;
        var root = NewChunk("Départ");
        Ground(root, cursorX, startX + 22f, h);
        GemRow(root, startX + 8f, h + 1.2f, 4);
        cursorX = startX + 22f;
        EndChunk(root);
    }

    public void Clear()
    {
        foreach (var c in chunks) if (c.root) Destroy(c.root);
        chunks.Clear();
        foreach (Transform c in transform) Destroy(c.gameObject);   // caisses posées, objets de la carte
    }

    // Circuit fixe (page « Map » du Figma) : objets aux emplacements des losanges de la capture
    public void BuildFromMap(OutMap map)
    {
        Clear();
        var root = NewChunk("Objets de la carte");
        foreach (var p in map.D.items) ItemBoxAt(root, p.x, p.y - 1.1f);   // récompenses → boîtes « ? »
        foreach (var p in map.D.crates) {                                    // obstacles → caisses au sol
            var c = CrateAt(root, p.x, GroundBelow(new Vector2(p.x, p.y + .3f)));
            c.Owner = null;
        }
        foreach (var p in map.D.gems) GemRow(root, p.x - 1.1f, GroundBelow(new Vector2(p.x, p.y + .3f)) + 1.2f, 3);   // risques → boost
        BuildMechanisms(root, map.D);
        chunks.Add(new Chunk { root = root, endX = float.MaxValue });
    }

    // ---------- Mécanismes de la carte V3 ----------
    void BuildMechanisms(GameObject root, OutMap.Data d)
    {
        if (d.launchers != null)
            foreach (var l in d.launchers) Launcher(root, l, false);
        if (d.rings != null)
            foreach (var l in d.rings) Launcher(root, l, true);
        if (d.boosts != null)
            foreach (var b in d.boosts) BoostStrip(root, b);
        var doors = new List<OutDoor>();
        if (d.doors != null)
            foreach (var dd in d.doors) doors.Add(Door(root, dd));
        if (d.levers != null)
            foreach (var lv in d.levers) Lever(root, lv, lv.door >= 0 && lv.door < doors.Count ? doors[lv.door] : null);
    }

    void Launcher(GameObject root, OutMap.Pad l, bool ring)
    {
        float w = l.x1 - l.x0, cx = (l.x0 + l.x1) / 2f;
        var go = new GameObject(ring ? "Anneau du tube" : "Lanceur");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector2(cx, l.y);
        var pad = go.AddComponent<LaunchPad>();
        pad.Ring = ring;
        pad.Speed = LaunchPad.SpeedFor(l.h);
        pad.PushX = l.vx;
        var vis = new GameObject("visuel").transform;
        vis.SetParent(go.transform, false);
        pad.Visual = vis;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        if (ring) {
            // anneau rouge en travers du tube, avec flèche vers le haut
            col.size = new Vector2(w, 1.2f);
            OutArt.Box("contour", vis, Vector2.zero, new Vector2(w - 1.2f, .55f), OutArt.Black, 5);
            OutArt.Box("anneau", vis, Vector2.zero, new Vector2(w - 1.4f, .35f), OutArt.Red, 6);
            var arrow = OutArt.SpriteObj("flèche", vis, OutArt.Diamond, new Vector2(0, .7f), .8f, OutArt.Red, 6);
            arrow.transform.localScale = new Vector3(.9f, .6f, 1);
        }
        else {
            // plaque rouge au sol, avec flèche ; la zone de déclenchement dépasse un peu au-dessus
            col.size = new Vector2(w, 1.4f); col.offset = new Vector2(0, .7f);
            OutArt.Box("contour", vis, new Vector2(0, .22f), new Vector2(w + .12f, .56f), OutArt.Black, 5);
            OutArt.Box("plaque", vis, new Vector2(0, .22f), new Vector2(w - .1f, .36f), OutArt.Red, 6);
            OutArt.SpriteObj("flèche contour", vis, OutArt.Diamond, new Vector2(0, .95f), .95f, OutArt.Black, 5);
            OutArt.SpriteObj("flèche", vis, OutArt.Diamond, new Vector2(0, .95f), .7f, OutArt.Red, 6);
            if (l.vx != 0) {   // tremplin : flèche penchée dans le sens de la poussée
                float tilt = -Mathf.Sign(l.vx) * 25f;
                vis.Find("flèche").localRotation = vis.Find("flèche contour").localRotation = Quaternion.Euler(0, 0, tilt);
                OutArt.WorldText("TREMPLIN", go.transform, new Vector2(0, -.8f), 1f, OutArt.White, 7);
            }
        }
    }

    void BoostStrip(GameObject root, OutMap.Pad b)
    {
        // boost en pente (toboggan) : la bande suit le sol entre (x0, y) et (x1, y1)
        float y1 = b.y1 != 0 ? b.y1 : b.y;
        Vector2 a = new(b.x0, b.y), c = new(b.x1, y1);
        float w = Vector2.Distance(a, c), dir = b.dir >= 0 ? 1 : -1;
        var go = new GameObject("Boost au sol");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = (a + c) / 2f;
        go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(c.y - a.y, c.x - a.x) * Mathf.Rad2Deg);
        go.AddComponent<SpeedPad>().Dir = dir;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = new Vector2(w, 1.2f); col.offset = new Vector2(0, .6f);
        OutArt.Box("bande contour", go.transform, new Vector2(0, .1f), new Vector2(w + .1f, .32f), OutArt.Black, 5);
        OutArt.Box("bande", go.transform, new Vector2(0, .1f), new Vector2(w - .1f, .18f), OutArt.Blue, 6);
        // chevrons « >>> » dans le sens du boost
        for (int i = 0; i < 3; i++) {
            float x = -w / 2f + w * (i + 1) / 4f;
            for (int s = -1; s <= 1; s += 2) {
                var bar = OutArt.Box("chevron", go.transform, new Vector2(x, .75f + s * .22f), new Vector2(.6f, .16f), OutArt.Blue, 6);
                bar.transform.localRotation = Quaternion.Euler(0, 0, -s * 40f * dir);
            }
        }
    }

    OutDoor Door(GameObject root, OutMap.DoorData dd)
    {
        Vector2 center = new((dd.x0 + dd.x1) / 2f, (dd.y0 + dd.y1) / 2f), size = new(dd.x1 - dd.x0, dd.y1 - dd.y0);
        var go = new GameObject("Porte");
        go.transform.SetParent(root.transform, false);
        var door = go.AddComponent<OutDoor>();
        door.Pivot = dd.pivot; door.Center = center; door.Size = size;
        // collision fixe, désactivée quand la porte est ouverte
        var colGo = new GameObject("collision");
        colGo.transform.SetParent(go.transform, false);
        colGo.transform.localPosition = center;
        door.Col = colGo.AddComponent<BoxCollider2D>();
        door.Col.size = size;
        // barre rayée jaune et noir qui pivote sur sa charnière (comme dans SpeedRunners)
        Vector2 hinge = dd.pivot switch {
            0 => new Vector2(dd.x0, center.y),
            1 => new Vector2(dd.x1, center.y),
            _ => new Vector2(center.x, dd.y1),
        };
        var bar = new GameObject("barre").transform;
        bar.SetParent(go.transform, false);
        bar.localPosition = hinge;
        door.Bar = bar;
        bool horizontal = size.x >= size.y;
        float len = horizontal ? size.x : size.y, thick = Mathf.Max(.45f, horizontal ? size.y : size.x);
        Vector2 along = dd.pivot switch { 0 => Vector2.right, 1 => Vector2.left, _ => Vector2.down };
        Vector2 alongAbs = new(Mathf.Abs(along.x), Mathf.Abs(along.y)), across = new(alongAbs.y, alongAbs.x);
        OutArt.Box("contour", bar, along * len / 2f, alongAbs * (len + .15f) + across * (thick + .15f), OutArt.Black, 5);
        int n = Mathf.Max(3, Mathf.RoundToInt(len / .7f));
        for (int i = 0; i < n; i++)
            OutArt.Box("rayure", bar, along * (len * (i + .5f) / n), alongAbs * (len / n) + across * thick, i % 2 == 0 ? OutArt.Yellow : OutArt.Black, 6);
        OutArt.SpriteObj("charnière contour", bar, OutArt.Circle, Vector2.zero, thick * 1.5f, OutArt.Black, 7);
        OutArt.SpriteObj("charnière", bar, OutArt.Circle, Vector2.zero, thick * 1.05f, new Color(.55f, .55f, .55f), 8);
        return door;
    }

    void Lever(GameObject root, OutMap.LeverData lv, OutDoor door)
    {
        var go = new GameObject("Levier");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector2(lv.x, lv.y);
        var lever = go.AddComponent<OutLever>();
        lever.Door = door; lever.Duration = lv.time > 0 ? lv.time : 3f;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = new Vector2(1.6f, 2.2f); col.offset = new Vector2(0, 1.1f);
        if (lv.hang > 0) { HangingLever(go, lever, col, lv.hang); return; }
        OutArt.OutlinedBox("socle", go.transform, new Vector2(0, .2f), new Vector2(1f, .4f), OutArt.Black, 5, .08f, .1f);
        var handle = new GameObject("manche").transform;
        handle.SetParent(go.transform, false);
        handle.localPosition = new Vector2(0, .35f);
        lever.Handle = handle;
        OutArt.Box("tige", handle, new Vector2(0, .7f), new Vector2(.16f, 1.4f), OutArt.Black, 6);
        OutArt.SpriteObj("boule contour", handle, OutArt.Circle, new Vector2(0, 1.45f), .62f, OutArt.Black, 6);
        OutArt.SpriteObj("boule", handle, OutArt.Circle, new Vector2(0, 1.45f), .46f, OutArt.Red, 7);
    }

    // Levier suspendu au plafond : la boule est un peu en hauteur, il faut sauter pour l'attraper
    void HangingLever(GameObject go, OutLever lever, BoxCollider2D col, float hang)
    {
        Vector2 ball = (Vector2)go.transform.position + Vector2.up * hang;
        float top = 8f;   // longueur de la tige jusqu'au plafond
        foreach (var hit in Physics2D.RaycastAll(ball, Vector2.up, 20f))
            if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<OutPlayer>() == null) { top = hit.distance; break; }
        col.size = new Vector2(1.6f, 1.6f); col.offset = new Vector2(0, hang);   // pas touchable en restant au sol
        var handle = new GameObject("manche").transform;
        handle.SetParent(go.transform, false);
        handle.localPosition = new Vector2(0, hang + top);   // pivot au plafond
        lever.Handle = handle;
        lever.HangAngle = true;
        OutArt.OutlinedBox("fixation", handle, Vector2.zero, new Vector2(.9f, .3f), OutArt.Black, 5, .06f, 0f);
        OutArt.Box("tige", handle, new Vector2(0, -top / 2f), new Vector2(.16f, top), OutArt.Black, 6);
        OutArt.SpriteObj("boule contour", handle, OutArt.Circle, new Vector2(0, -top), .7f, OutArt.Black, 6);
        OutArt.SpriteObj("boule", handle, OutArt.Circle, new Vector2(0, -top), .52f, OutArt.Red, 7);
        OutArt.WorldText("SAUTE !", go.transform, new Vector2(0, hang + 1.5f), .9f, OutArt.Red, 7);
    }

    static float GroundBelow(Vector2 from)
    {
        foreach (var hit in Physics2D.RaycastAll(from, Vector2.down, 10f))
            if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<OutPlayer>() == null) return hit.point.y;
        return from.y - .5f;
    }

    public void UpdateGeneration(float camLeft, float camRight)
    {
        while (cursorX < camRight + 40f) Generate();
        for (int i = chunks.Count - 1; i >= 0; i--)
            if (chunks[i].endX < camLeft - 30f) { Destroy(chunks[i].root); chunks.RemoveAt(i); }
    }

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    bool Chance(float p) => rng.NextDouble() < p;

    GameObject NewChunk(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        return go;
    }

    void EndChunk(GameObject root) => chunks.Add(new Chunk { root = root, endX = cursorX });

    void Generate()
    {
        float d = Difficulty;
        float roll = R(0, 1);
        if (roll < .16f) Flat();
        else if (roll < .30f) JumpGap();
        else if (roll < .40f) Step();
        else if (roll < .57f) GrappleGap();
        else if (roll < .68f) SlideHurdle();
        else if (roll < .82f) Slope();
        else GrappleCorridor();
        // Petit palier entre deux morceaux, plus court quand c'est difficile
        var pad = NewChunk("Palier");
        float len = Mathf.Lerp(7f, 3.5f, d);
        Ground(pad, cursorX, cursorX + len, h);
        cursorX += len;
        EndChunk(pad);
    }

    // ---------- Morceaux ----------
    void Flat()
    {
        var root = NewChunk("Plat");
        float len = R(10, 18);
        Ground(root, cursorX, cursorX + len, h);
        if (Chance(.5f)) ItemBoxAt(root, cursorX + len * .3f, h);
        else if (Chance(.6f)) GemRow(root, cursorX + 2f, h + R(1.2f, 3f), 4);
        if (Chance(.25f + Difficulty * .5f)) {
            int n = Chance(.5f) ? 1 : 3;
            for (int i = 0; i < n; i++) CrateAt(root, cursorX + len * .6f + i * 1.05f, h);
        }
        cursorX += len;
        EndChunk(root);
    }

    void JumpGap()
    {
        var root = NewChunk("Trou");
        float gap = R(3f, 4.5f + Difficulty * 1.5f);
        float nh = Mathf.Clamp(h + R(-2f, 1f), -6f, 6f);
        GemRow(root, cursorX + gap * .5f - 1f, Mathf.Max(h, nh) + 3f, 3);
        cursorX += gap;
        h = nh;
        Ground(root, cursorX, cursorX + 6f, h);
        cursorX += 6f;
        EndChunk(root);
    }

    void Step()
    {
        var root = NewChunk("Marche");
        bool up = h < 4 && Chance(.5f);
        h = Mathf.Clamp(h + (up ? R(1.2f, 2.4f) : -R(1f, 3f)), -6f, 6f);
        Ground(root, cursorX, cursorX + 9f, h);
        cursorX += 9f;
        EndChunk(root);
    }

    void GrappleGap()
    {
        var root = NewChunk("Grappin");
        float gap = R(9f, 12f + Difficulty * 3f);
        Ceiling(root, cursorX - 6f, cursorX + gap + 2f, h + CeilingHeight);
        GemRow(root, cursorX + gap * .5f - 1.5f, h + 2.5f, 4);
        cursorX += gap;
        Ground(root, cursorX, cursorX + 7f, h);
        cursorX += 7f;
        EndChunk(root);
    }

    void SlideHurdle()
    {
        var root = NewChunk("Glissade");
        float len = 12f;
        Ground(root, cursorX, cursorX + len, h);
        // Mur rouge à passer en glissade : bas à 1 m du sol, monte jusqu'au plafond
        var wall = OutArt.OutlinedBox("Mur", root.transform, new Vector2(cursorX + 6f, h + 1f + 6f), new Vector2(2.4f, 12f), OutArt.Red, 3);
        var col = wall.gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2.4f, 12f);
        OutArt.WorldText("GLISSE !", root.transform, new Vector2(cursorX + 6f, h + 3.4f), 1.6f, OutArt.White, 6);
        cursorX += len;
        EndChunk(root);
    }

    void GrappleCorridor()
    {
        var root = NewChunk("Couloir");
        float len = R(14f, 20f);
        Ground(root, cursorX, cursorX + len, h);
        Ceiling(root, cursorX + 1f, cursorX + len - 1f, h + CeilingHeight);
        GemRow(root, cursorX + 4f, h + 5.5f, 5);
        if (Chance(.5f)) CrateAt(root, cursorX + len * .5f, h);
        cursorX += len;
        EndChunk(root);
    }

    // Pente : en descente, la glissade accélère beaucoup (GAMEPLAY.md)
    void Slope()
    {
        var root = NewChunk("Pente");
        bool downhill = h > -4 && Chance(.8f);   // surtout des descentes, sans trop descendre
        float len = R(9f, 13f);
        float drop = downhill ? -R(3f, 5f) : R(1.5f, 2.5f);
        float nh = Mathf.Clamp(h + drop, -7f, 6f);
        Ground(root, cursorX, cursorX + 3f, h);
        float x0 = cursorX + 3f, x1 = x0 + len;
        Poly(root, new[] { new Vector2(x0, h), new Vector2(x1, nh), new Vector2(x1, Mathf.Min(h, nh) - 30f), new Vector2(x0, Mathf.Min(h, nh) - 30f) });
        if (downhill) GemRow(root, x0 + len * .5f, (h + nh) / 2f + 1.5f, 3);
        h = nh;
        cursorX = x1;
        Ground(root, cursorX, cursorX + 6f, h);
        cursorX += 6f;
        EndChunk(root);
    }

    // ---------- Éléments ----------
    void Poly(GameObject root, Vector2[] pts)
    {
        var go = new GameObject("Pente");
        go.transform.SetParent(root.transform, false);
        var mesh = new Mesh();
        var verts = new Vector3[pts.Length];
        var colors = new Color[pts.Length];
        for (int i = 0; i < pts.Length; i++) { verts[i] = pts[i]; colors[i] = OutArt.Black; }
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 1; i < pts.Length - 1; i++) tris.AddRange(new[] { 0, i + 1, i });   // éventail (polygone convexe)
        mesh.vertices = verts; mesh.colors = colors; mesh.triangles = tris.ToArray();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = OutArt.SpriteMaterial;
        mr.sortingOrder = 2;
        go.AddComponent<PolygonCollider2D>().points = pts;
    }

    void ItemBoxAt(GameObject root, float x, float groundTop)
    {
        var box = OutArt.OutlinedBox("Boîte à objet", root.transform, new Vector2(x, groundTop + 1.1f), new Vector2(1f, 1f), OutArt.Red, 5, .1f, .14f);
        OutArt.WorldText("?", box, new Vector2(0, -.05f), 1.1f, OutArt.White, 7);
        var col = box.gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = new Vector2(1.2f, 1.2f);
        box.gameObject.AddComponent<ItemBox>();
    }

    // Caisse posée par un joueur (objet « Caisses ») : tombe jusqu'au sol
    public static void DropCrate(Vector2 pos, OutPlayer owner)
    {
        if (instance == null) return;
        var root = new GameObject("Caisse posée");
        root.transform.SetParent(instance.transform, false);
        float groundTop = pos.y - .5f;
        foreach (var hit in Physics2D.RaycastAll(pos, Vector2.down, 20f))
            if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<OutPlayer>() == null) { groundTop = hit.point.y; break; }
        var crate = instance.CrateAt(root, pos.x, groundTop);
        crate.Owner = owner; crate.OwnerSafeUntil = Time.time + 1f;
        Destroy(root, 40f);
    }

    void Ground(GameObject root, float x0, float x1, float top)
    {
        const float depth = 30f;
        var go = OutArt.Box("Sol", root.transform, new Vector2((x0 + x1) / 2f, top - depth / 2f), new Vector2(x1 - x0, depth), OutArt.Black, 2).gameObject;
        go.AddComponent<BoxCollider2D>();   // taille = le scale du sprite (1x1)
        // liseré blanc en haut, comme une case de BD
        OutArt.Box("Liseré", root.transform, new Vector2((x0 + x1) / 2f, top - .12f), new Vector2(x1 - x0 - .3f, .08f), OutArt.White, 3);
    }

    void Ceiling(GameObject root, float x0, float x1, float bottom)
    {
        const float thick = 1.2f;
        var go = OutArt.Box("Plafond", root.transform, new Vector2((x0 + x1) / 2f, bottom + thick / 2f), new Vector2(x1 - x0, thick), OutArt.Black, 2).gameObject;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<GrappleSurface>();
        // dents blanches dentelées
        var teeth = new GameObject("Dents").AddComponent<SpriteRenderer>();
        teeth.transform.SetParent(root.transform, false);
        teeth.transform.localPosition = new Vector2((x0 + x1) / 2f, bottom);   // pivot en haut : les dents pendent sous la barre
        teeth.sprite = OutArt.Teeth;
        teeth.drawMode = SpriteDrawMode.Tiled;
        teeth.size = new Vector2(x1 - x0 - .2f, .5f);
        teeth.sortingOrder = 3;
    }

    Crate CrateAt(GameObject root, float x, float groundTop)
    {
        var crate = OutArt.OutlinedBox("Caisse", root.transform, new Vector2(x, groundTop + .5f), new Vector2(.9f, .9f), OutArt.White, 5, .08f, .1f);
        for (int s = -1; s <= 1; s += 2) {
            var bar = OutArt.Box("X", crate, Vector2.zero, new Vector2(1.15f, .09f), OutArt.Black, 6);
            bar.transform.localRotation = Quaternion.Euler(0, 0, 45 * s);
        }
        var col = crate.gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(.9f, .9f);
        return crate.gameObject.AddComponent<Crate>();
    }

    void GemRow(GameObject root, float x, float y, int n)
    {
        for (int i = 0; i < n; i++) {
            var gem = new GameObject("Losange");
            gem.transform.SetParent(root.transform, false);
            gem.transform.localPosition = new Vector2(x + i * 1.1f, y);
            OutArt.SpriteObj("contour", gem.transform, OutArt.Diamond, Vector2.zero, .72f, OutArt.Black, 6);
            OutArt.SpriteObj("losange", gem.transform, OutArt.Diamond, Vector2.zero, .5f, OutArt.Blue, 7);
            var col = gem.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = .4f;
            gem.AddComponent<BoostGem>();
        }
    }
}
