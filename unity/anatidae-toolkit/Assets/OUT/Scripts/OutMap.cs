using System;
using UnityEngine;

/*
 Circuit fixe repris de la page « Map » du Figma (capture d'un niveau SpeedRunners).
 Les données sont générées par Assets/OUT/Editor/build_map.py.txt à partir de Assets/OUT/MapSource.png :
 - OutMap.json : contours du décor (noir = solide), départ, lignes d'arrivée, marqueurs (objets, caisses, boost) ;
 - OutMapField.bytes : pour chaque case de 2 px, la distance restante jusqu'à l'arrivée (en dixièmes de case).
 Le circuit est une boucle (sens horaire) : l'avancée d'un joueur = longueur du tour − distance restante.
*/
public class OutMap : MonoBehaviour
{
    [Serializable] public class Pt { public float x, y; }
    [Serializable] public class Path { public float[] p; }
    [Serializable] public class Data
    {
        public float scale, width, height;
        public int cell, gridW, gridH, loopLength, finishLength;
        public Pt start;
        public Path[] loops, cuts;
        public Pt[] items, crates, gems;
        // carte V3 : mécanismes (absents de la carte V1)
        public Pad[] launchers, rings, boosts;
        public DoorData[] doors;
        public LeverData[] levers;
    }
    [Serializable] public class Pad { public float x0, x1, y, y1, h, dir, vx; }   // y1 : hauteur en x1 (boost en pente), vx : poussée horizontale du lanceur
    [Serializable] public class DoorData { public float x0, y0, x1, y1; public int pivot; }
    [Serializable] public class LeverData { public float x, y, time, hang; public int door; }   // hang : levier suspendu, hauteur de la boule au-dessus du sol

    public Data D { get; private set; }
    public Vector2 Start => new(D.start.x, D.start.y);
    public float LapLength => D.loopLength / 10f * CellSize;   // en unités (mètres) : tour complet, jusqu'à la ligne de départ
    // Distance jusqu'au damier (contre-la-montre). Carte V4 : l'arrivée est en bas, la remontée du tube vient après.
    public float FinishLength => (D.finishLength > 0 ? D.finishLength : D.loopLength) / 10f * CellSize;
    float CellSize => D.cell * D.scale;
    ushort[] field;
    ushort[] botField;   // guide des bots (sans les chemins qu'ils ne savent pas prendre), facultatif
    const ushort Inf = 65535;

    public static OutMap Load(Transform parent)
    {
        var json = Resources.Load<TextAsset>("OutMap");
        var bytes = Resources.Load<TextAsset>("OutMapField");
        if (json == null || bytes == null) { Debug.LogError("OutMap : données de la carte introuvables dans Resources."); return null; }
        var go = new GameObject("Carte");
        go.transform.SetParent(parent, false);
        var map = go.AddComponent<OutMap>();
        map.D = JsonUtility.FromJson<Data>(json.text);
        var raw = bytes.bytes;
        map.field = new ushort[raw.Length / 2];
        Buffer.BlockCopy(raw, 0, map.field, 0, map.field.Length * 2);
        var botBytes = Resources.Load<TextAsset>("OutMapBotField");
        if (botBytes != null && botBytes.bytes.Length == raw.Length) {
            map.botField = new ushort[raw.Length / 2];
            Buffer.BlockCopy(botBytes.bytes, 0, map.botField, 0, map.botField.Length * 2);
        }
        map.BuildGeometry();
        map.BuildFinishLines();
        return map;
    }

    // ---------- Décor : collisions + rendu style B4 ----------
    void BuildGeometry()
    {
        var col = gameObject.AddComponent<PolygonCollider2D>();
        col.pathCount = D.loops.Length;
        for (int i = 0; i < D.loops.Length; i++) col.SetPath(i, ToPoints(D.loops[i].p));
        gameObject.AddComponent<GrappleSurface>();   // le grappin s'accroche à tous les plafonds

        // Aplat noir : maillage du collider (les chemins imbriqués forment des trous)
        var mesh = col.CreateMesh(false, false);
        if (mesh != null) {
            var colors = new Color[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = OutArt.Black;
            mesh.colors = colors;
            var fill = new GameObject("Aplat noir");
            fill.transform.SetParent(transform, false);
            fill.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = fill.AddComponent<MeshRenderer>();
            mr.sharedMaterial = OutArt.SpriteMaterial;
            mr.sortingOrder = 2;
        }

        // Liseré blanc sur tous les bords, comme une case de BD
        foreach (var loop in D.loops) {
            var lr = new GameObject("Liseré").AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.useWorldSpace = false;
            lr.sharedMaterial = OutArt.SpriteMaterial;
            lr.startColor = lr.endColor = OutArt.White;
            lr.startWidth = lr.endWidth = .1f;
            lr.loop = true;
            lr.numCornerVertices = 2;
            lr.sortingOrder = 3;
            var pts = ToPoints(loop.p);
            lr.positionCount = pts.Length;
            for (int i = 0; i < pts.Length; i++) lr.SetPosition(i, pts[i]);
        }
    }

    // Damier noir et blanc sur les lignes d'arrivée (fin du tour)
    void BuildFinishLines()
    {
        foreach (var c in D.cuts) {
            Vector2 a = new(c.p[0], c.p[1]), b = new(c.p[2], c.p[3]);
            float len = Vector2.Distance(a, b);
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;   // 2 rangées de cases de part et d'autre de la ligne
            int n = Mathf.Max(2, Mathf.RoundToInt(len / .5f));
            float s = len / n;
            for (int i = 0; i < n; i++)
                for (int r = 0; r < 2; r++) {
                    var col = (i + r) % 2 == 0 ? OutArt.Black : OutArt.White;
                    OutArt.Box("Damier", transform, Vector2.Lerp(a, b, (i + .5f) / n) + normal * ((r - .5f) * s), new Vector2(s, s), col, 4);
                }
        }
    }

    static Vector2[] ToPoints(float[] p)
    {
        var pts = new Vector2[p.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(p[2 * i], p[2 * i + 1]);
        return pts;
    }

    // ---------- Champ de distance ----------
    bool ToCell(Vector2 pos, out int gx, out int gy)
    {
        gx = Mathf.FloorToInt(pos.x / CellSize);
        gy = Mathf.FloorToInt((D.height - pos.y) / CellSize);   // ligne 0 = haut de la capture
        return gx >= 0 && gy >= 0 && gx < D.gridW && gy < D.gridH;
    }

    ushort At(int gx, int gy) =>
        gx < 0 || gy < 0 || gx >= D.gridW || gy >= D.gridH ? Inf : field[gy * D.gridW + gx];

    // Distance restante (dixièmes de case) au point, en cherchant une case d'air proche si besoin
    ushort Remaining(Vector2 pos, out int cx, out int cy)
    {
        ToCell(pos, out cx, out cy);
        ushort best = At(cx, cy);
        if (best != Inf) return best;
        for (int r = 1; r <= 4; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++) {
                    ushort v = At(cx + dx, cy + dy);
                    if (v < best) { best = v; }
                }
        return best;
    }

    // Avancée dans le tour, en mètres (0 au départ → LapLength à l'arrivée). NaN si hors circuit.
    public float Progress(Vector2 pos)
    {
        ushort d = Remaining(pos, out _, out _);
        if (d == Inf) return float.NaN;
        return (D.loopLength - d) / 10f * CellSize;
    }

    // Direction « vers l'avant » (descente de la distance restante)
    public Vector2 Forward(Vector2 pos)
    {
        Remaining(pos, out int cx, out int cy);
        ushort here = At(cx, cy);
        int bx = cx, by = cy; ushort best = here;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++) {
                ushort v = At(cx + dx, cy + dy);
                if (v < best) { best = v; bx = cx + dx; by = cy + dy; }
            }
        if (bx == cx && by == cy) return Vector2.right;
        return new Vector2(bx - cx, -(by - cy)).normalized;   // y de la grille vers le bas
    }

    // Direction « vers l'avant » lissée (pente du champ sur ±4 cases) : utilisée par les bots.
    // Dans les grands couloirs, Forward() tombe souvent sur une diagonale (le bot croyait devoir grimper).
    public Vector2 Gradient(Vector2 pos, bool forBot = false)
    {
        var f = forBot && botField != null ? botField : field;
        ushort A(int gx, int gy) => gx < 0 || gy < 0 || gx >= D.gridW || gy >= D.gridH ? Inf : f[gy * D.gridW + gx];
        Remaining(pos, out int cx, out int cy);
        ushort h = A(cx, cy);
        if (h == Inf) return Forward(pos);
        float S(int dx, int dy) { ushort v = A(cx + dx, cy + dy); return v == Inf ? h : v; }
        float gx = 0, gy = 0;
        for (int k = 1; k <= 4; k++) {
            gx += (S(-k, 0) - S(k, 0)) / k;
            gy += (S(0, k) - S(0, -k)) / k;     // ligne 0 = haut de la carte : y du monde vers le haut
        }
        var g = new Vector2(gx, gy);
        return g.sqrMagnitude < 1e-4f ? Forward(pos) : g.normalized;
    }

    // Fait avancer un point le long du circuit (guide de caméra en solo)
    public Vector2 Advance(Vector2 pos, float distance)
    {
        float step = CellSize * .5f;
        while (distance > 0) {
            float s = Mathf.Min(step, distance);
            pos += Forward(pos) * s;
            distance -= s;
        }
        return pos;
    }

    // Avancée « déroulée » : tours complets compris (gère le passage de la ligne dans les deux sens)
    public float Unwrap(float previousTotal, Vector2 pos)
    {
        float p = Progress(pos);
        if (float.IsNaN(p)) return previousTotal;
        float lap = LapLength;
        float laps = Mathf.Floor(previousTotal / lap);
        float total = laps * lap + p;
        if (total - previousTotal < -lap / 2f) total += lap;        // ligne franchie vers l'avant
        else if (total - previousTotal > lap / 2f) total -= lap;    // ligne franchie à reculons
        return total;
    }
}
