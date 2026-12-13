/*
 Interface du jeu (maquette Figma) : vies du joueur, compte à rebours « avant l'aube », niveau en cours, clés de la pièce,
 barre de progression de la maison et pastilles des joueurs. Dessinée en IMGUI à l'échelle 1920×1080 (aucune scène ni
 prefab à régler). Elle remplace l'affichage de débogage de ToyPartyManager quand elle est active.
*/
using UnityEngine;

public class ToyHud : MonoBehaviour
{
    public static bool Active;
    [Tooltip("Durée du compte à rebours « avant l'aube » (secondes)")] public float totalSeconds = 600f;

    static readonly string[] RoomName = { "LA CHAMBRE", "LE COULOIR", "LE COULOIR D'EN BAS", "LA CUISINE", "LE SALON", "LE JARDIN" };
    static readonly string[] RoomShort = { "CHAMBRE", "COULOIR", "EN BAS", "CUISINE", "SALON", "JARDIN" };
    static readonly float[] RoomX = { 0f, 7.8f, 12.3f, 29f, 43.5f, 59.6f, 75.5f };   // début de chaque pièce (X Blender), puis fin du jardin
    static readonly Color Panel = new Color(.13f, .11f, .24f, .93f), Edge = new Color(.38f, .33f, .6f, 1f), Gold = new Color(1f, .8f, .2f), Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .3f, .38f), Dim = new Color(.28f, .26f, .4f);
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(1f, .55f, .1f), new Color(.2f, .78f, .4f) };

    Texture2D[] heads; float t; float scale = 1f;
    readonly System.Collections.Generic.Dictionary<string, GUIStyle> styles = new System.Collections.Generic.Dictionary<string, GUIStyle>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<ToyHud>() != null) return;
        var h = new GameObject("ToyHud").AddComponent<ToyHud>(); DontDestroyOnLoad(h.gameObject);              // survit au rechargement (recommencer, game over)
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (h && m == UnityEngine.SceneManagement.LoadSceneMode.Single) { h.t = 0; h.lastHp.Clear(); h.hitAt.Clear(); } };
    }

    /// Secondes restantes avant l'aube (fin de partie, score). Le temps ne passe qu'en jeu, et pas dans la démo.
    public static float Remaining = 600f;
    void Update() { if (ToyScreens.InGame && !ToyDemo.Active && !ToyBoss.CinematicPlaying) t += Time.deltaTime; Remaining = Mathf.Max(0, totalSeconds - t); }

    /// Personnage joué : 0 Clic, 1 Kwak, 2 Cosmo, 3 Banane Agent (d'après le nom de l'objet ; Cosmo par défaut).
    static int CharIndex(Proto25DPlayer p)
    {
        var sk = p.GetComponent<ToySkin>();                                   // perso choisi (F4 / F5), sinon nom de l'objet
        string n = (sk && sk.index >= 0 ? sk.Nom : p.name).ToLowerInvariant();
        if (n.Contains("clic")) return 0;
        if (n.Contains("kwak") || n.Contains("duck")) return 1;
        if (n.Contains("banane") || n.Contains("banana")) return 3;
        return 2;
    }

    /// Visage rond d'un joueur : portrait propre à son personnage (Resources/UI/Head_0..3) dans un anneau de sa couleur.
    void Face(Rect r, Proto25DPlayer p, float border = 4f)
    {
        int i = CharIndex(p);
        if (heads == null) heads = new Texture2D[4];
        if (!heads[i]) heads[i] = Resources.Load<Texture2D>("UI/Head_" + i);
        float rad = r.width / 2;
        Box(r, new Color(.14f, .12f, .26f), rad, PlayerCol[i], Mathf.Max(border, r.width * .09f));
        if (!heads[i]) { Txt(r, "J" + (i + 1), (int)(r.width * .4f), Color.white); return; }
        float b = Mathf.Max(border, r.width * .09f) - 1f;
        var inner = new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b);
        GUI.DrawTexture(inner, heads[i], ScaleMode.ScaleAndCrop, true, 0, Color.white, Vector4.zero, new Vector4(rad, rad, rad, rad));
    }

    float LeadX() { float m = float.MinValue; foreach (var p in Proto25DPlayer.All) m = Mathf.Max(m, -p.transform.position.x); return m; }
    static int RoomOf(float x) { for (int i = RoomX.Length - 2; i > 0; i--) if (x >= RoomX[i]) return i; return 0; }

    GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        string k = size + "|" + c + "|" + a;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = a, wordWrap = false, clipping = TextClipping.Overflow }; s.normal.textColor = c; styles[k] = s; }
        return s;
    }

    static void Box(Rect r, Color fill, float radius, Color edge, float bw = 3f)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, Vector4.zero, new Vector4(radius, radius, radius, radius));
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), new Vector4(radius, radius, radius, radius));
    }
    void Txt(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, St(size, new Color(0, 0, 0, .5f), a));   // ombre
        GUI.Label(r, s, St(size, c, a));
    }

    // ---- animations : cœur qui tremble quand on perd une vie, pulsation, jeton qui flotte
    readonly System.Collections.Generic.Dictionary<Proto25DPlayer, int> lastHp = new System.Collections.Generic.Dictionary<Proto25DPlayer, int>();
    readonly System.Collections.Generic.Dictionary<Proto25DPlayer, float> hitAt = new System.Collections.Generic.Dictionary<Proto25DPlayer, float>();

    /// Carte façon bande dessinée : ombre portée dure, fond dégradé, bande d'accent, contour épais.
    static void Card(Rect r, Color accent, float radius = 30f)
    {
        Box(new Rect(r.x + 5, r.y + 8, r.width, r.height), new Color(0, 0, 0, .38f), radius, Color.clear, 0);
        Box(r, Panel, radius, Edge, 4);
        Box(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height * .42f), new Color(1, 1, 1, .07f), radius * .8f, Color.clear, 0);
        Box(new Rect(r.x + radius, r.y + 6, r.width - 2 * radius, 5), accent, 2.5f, Color.clear, 0);
    }

    void Outlined(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var o = new Color(.06f, .04f, .14f, 1f);
        foreach (var d in new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(0, -3), new Vector2(0, 3), new Vector2(-2, -2), new Vector2(2, 2), new Vector2(-2, 2), new Vector2(2, -2) })
            GUI.Label(new Rect(r.x + d.x, r.y + d.y, r.width, r.height), s, St(size, o, a));
        GUI.Label(r, s, St(size, c, a));
    }

    void OnGUI()
    {
        if (Proto25DPlayer.All.Count == 0) { Active = false; return; }
        Active = true;
        var scr = ToyScreens.Current;                                        // écrans plein cadre (titre, fin, scores) : pas de HUD
        if (scr == ToyScreens.Screen.Titre || scr == ToyScreens.Screen.Persos || scr == ToyScreens.Screen.Fin || scr == ToyScreens.Screen.Nom || scr == ToyScreens.Screen.Scores) return;
        scale = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float W = Screen.width / scale;
        float lead = LeadX(); int room = RoomOf(lead);
        var pm = ToyPartyManager.Instance;
        bool versus = pm && pm.mode == ToyPartyManager.Mode.OutVersus;
        float rest = Mathf.Max(0, totalSeconds - t);
        bool urgent = rest < 60f;
        float beat = 1f + (urgent ? .06f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 0f);
        bool lowLife = false;

        // ---- vies (haut gauche)
        float y = 24f;
        foreach (var p in Proto25DPlayer.All)
        {
            if (lastHp.TryGetValue(p, out var lh) && p.hp < lh) hitAt[p] = Time.time;
            lastHp[p] = p.hp;
            float since = hitAt.TryGetValue(p, out var h0) ? Time.time - h0 : 9f;
            var pc = PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)];
            var r = new Rect(24, y, 380, 96); Card(r, pc, 44);
            Face(new Rect(r.x + 10, r.y + 14, 72, 72), p, 5);
            if (versus) Outlined(new Rect(r.x + 100, r.y + 6, 260, r.height), pm.IsOut(p) ? "OUT !" : "EN JEU", 38, pm.IsOut(p) ? Red : Teal, TextAnchor.MiddleLeft);
            else
            {
                if (p.hp == 1) lowLife = true;
                for (int i = 0; i < p.maxHp; i++)
                {
                    bool full = i < p.hp;
                    float pulse = full && p.hp == 1 ? 1f + .12f * Mathf.Abs(Mathf.Sin(Time.time * 7f)) : 1f;
                    float shake = (!full && i == p.hp && since < .6f) ? Mathf.Sin(since * 60f) * (1f - since / .6f) * 7f : 0f;
                    var hr = new Rect(r.x + 94 + i * 88 + shake, r.y + 8, 84, 84);
                    var piv = hr.center; var mm = GUI.matrix; GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), piv);
                    Outlined(hr, "♥", full ? 84 : 66, full ? Red : Dim);
                    if (full) GUI.Label(new Rect(hr.x - 12, hr.y - 14, hr.width, hr.height), "·", St(40, new Color(1, 1, 1, .55f), TextAnchor.MiddleCenter));
                    GUI.matrix = mm;
                }
            }
            y += 112;
        }

        // ---- compte à rebours (haut centre) avec segments colorés
        var tr = new Rect(W / 2 - 200, 18, 400, 124);
        var tm = GUI.matrix; GUIUtility.ScaleAroundPivot(new Vector2(beat, beat), tr.center);
        Card(tr, urgent ? Red : Gold, 38);
        Outlined(new Rect(tr.x, tr.y + 10, tr.width, 66), string.Format("{0:00}:{1:00}", (int)(rest / 60), (int)(rest % 60)), 68, urgent ? Red : Color.white);
        for (int i = 0; i < 10; i++)
        {
            bool on = rest / totalSeconds > i / 10f;
            var sc = Color.Lerp(Red, Teal, i / 9f); if (!on) sc = Dim;
            Box(new Rect(tr.x + 28 + i * 34.5f, tr.y + 78, 29, 10), sc, 5, Color.clear, 0);
        }
        Txt(new Rect(tr.x, tr.y + 90, tr.width, 28), "AVANT L'AUBE", 21, new Color(.82f, .78f, 1f));
        GUI.matrix = tm;
        if (pm) Txt(new Rect(tr.x, tr.yMax + 6, tr.width, 24), pm.ModeName, 18, new Color(.82f, .78f, 1f, .85f));

        // ---- niveau (haut droite)
        var nr = new Rect(W - 520, 18, 496, 112); Card(nr, Teal, 36);
        var tag = new Rect(nr.x + 24, nr.y + 20, 150, 34); Box(tag, Teal, 17, Color.clear, 0); Txt(tag, "NIVEAU " + (room + 1), 20, new Color(.05f, .12f, .15f));
        Outlined(new Rect(nr.x + 20, nr.y + 46, nr.width - 40, 62), RoomName[room], room == 2 ? 36 : 50, Color.white, TextAnchor.MiddleRight);

        // ---- clés de la pièce : une étoile par clé
        if (ToyKey.Count.TryGetValue(RoomName[room], out var k) && k.total > 0)
        {
            float kw = 36 + k.total * 52;
            var kr = new Rect(W - 24 - kw, 146, kw, 66); Card(kr, Gold, 30);
            for (int i = 0; i < k.total; i++)
            {
                bool got = i < k.got; float bob = got ? 0 : Mathf.Sin(Time.time * 3f + i) * 2f;
                Outlined(new Rect(kr.x + 18 + i * 52, kr.y + 8 + bob, 52, 54), "★", got ? 48 : 40, got ? Gold : Dim);
            }
        }

        // ---- progression de la maison (bas centre)
        float bw = 980, bx = W / 2 - bw / 2, by = 1080 - 126;
        Card(new Rect(bx, by, bw, 104), Gold, 44);
        int n = RoomName.Length; float x0 = bx + 80, x1 = bx + bw - 80, ly = by + 52;
        float prog = room + Mathf.Clamp01((lead - RoomX[room]) / Mathf.Max(0.1f, RoomX[room + 1] - RoomX[room]));
        Box(new Rect(x0, ly - 7, x1 - x0, 14), Dim, 7, new Color(.08f, .06f, .18f), 3);
        float fx = Mathf.Lerp(x0, x1, Mathf.Clamp01(prog / (n - 1)));
        Box(new Rect(x0, ly - 7, Mathf.Max(14, fx - x0), 14), Gold, 7, Color.clear, 0);
        Box(new Rect(x0 + 4, ly - 5, Mathf.Max(8, fx - x0 - 8), 4), new Color(1, 1, 1, .45f), 2, Color.clear, 0);
        for (int i = 0; i < n; i++)
        {
            float nx = Mathf.Lerp(x0, x1, i / (float)(n - 1)); bool done = i < room, cur = i == room;
            float sz = cur ? 34 + 4 * Mathf.Sin(Time.time * 4f) : 26;
            Box(new Rect(nx - sz / 2, ly - sz / 2, sz, sz), cur ? Teal : done ? Gold : Dim, sz / 2, new Color(.08f, .06f, .18f), 4);
            Txt(new Rect(nx - 70, ly + 22, 140, 24), RoomShort[i], cur ? 21 : 17, cur ? Color.white : new Color(.7f, .68f, .88f));
        }
        float bobT = Mathf.Sin(Time.time * 5f) * 4f;
        var tok = new Rect(Mathf.Clamp(fx, x0, x1) - 32, ly - 90 + bobT, 64, 64); Face(tok, Proto25DPlayer.All[0], 4);
        Txt(new Rect(tok.x, tok.yMax - 4, tok.width, 22), "▼", 22, Color.white);

        // ---- autocollant « VITE !! » quand le temps ou les vies s'épuisent
        if (urgent || lowLife)
        {
            var sr = new Rect(W / 2 - 150, 240, 300, 90); var sm = GUI.matrix;
            GUIUtility.RotateAroundPivot(-6f + 2f * Mathf.Sin(Time.time * 8f), sr.center); GUIUtility.ScaleAroundPivot(Vector2.one * (1f + .06f * Mathf.Abs(Mathf.Sin(Time.time * 6f))), sr.center);
            Box(new Rect(sr.x + 4, sr.y + 7, sr.width, sr.height), new Color(0, 0, 0, .4f), 40, Color.clear, 0);
            Box(sr, new Color(1f, .3f, .62f), 40, Color.white, 6);
            Outlined(sr, "VITE !!", 64, Color.white);
            GUI.matrix = sm;
        }

        // ---- pastilles des joueurs (bas gauche)
        float px = 24;
        foreach (var p in Proto25DPlayer.All)
        {
            var pc = PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)];
            Box(new Rect(px + 3, 1080 - 88 + 6, 150, 68), new Color(0, 0, 0, .35f), 34, Color.clear, 0);
            Box(new Rect(px, 1080 - 88, 150, 68), Panel, 34, pc, 4);
            Face(new Rect(px + 6, 1080 - 82, 56, 56), p, 3);
            Outlined(new Rect(px + 66, 1080 - 88, 80, 68), "J" + (p.playerIndex + 1), 32, pc, TextAnchor.MiddleLeft);
            px += 166;
        }
        GUI.matrix = m;
    }
}
