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
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(.2f, .78f, .4f), new Color(1f, .6f, .15f) };

    Texture2D head; float t; float scale = 1f;
    readonly System.Collections.Generic.Dictionary<string, GUIStyle> styles = new System.Collections.Generic.Dictionary<string, GUIStyle>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindFirstObjectByType<ToyHud>() == null) new GameObject("ToyHud").AddComponent<ToyHud>(); }

    void Update() { t += Time.deltaTime; }

    /// Visage rond d'un joueur : fond de sa couleur + portrait de sa tête (J2 : même modèle, teinté comme en jeu).
    void Face(Rect r, Proto25DPlayer p, float border = 4f)
    {
        Box(r, PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)], r.width / 2, Color.white, border);
        if (!head) head = Resources.Load<Texture2D>("UI/Head_Cosmo");
        if (!head) { Txt(r, "J" + (p.playerIndex + 1), (int)(r.width * .4f), Color.white); return; }
        var tint = p.playerIndex == 1 ? new Color(.75f, 1f, .8f) : Color.white;
        var inner = new Rect(r.x + border, r.y + border, r.width - 2 * border, r.height - 2 * border);
        GUI.DrawTexture(inner, head, ScaleMode.ScaleAndCrop, true, 0, tint, Vector4.zero, new Vector4(inner.width / 2, inner.width / 2, inner.width / 2, inner.width / 2));
    }
    void OnDisable() { Active = false; }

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

    void OnGUI()
    {
        if (Proto25DPlayer.All.Count == 0) { Active = false; return; }
        Active = true;
        scale = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float W = Screen.width / scale;
        float lead = LeadX(); int room = RoomOf(lead);
        var pm = ToyPartyManager.Instance;
        bool versus = pm && pm.mode == ToyPartyManager.Mode.OutVersus;

        // ---- vies (haut gauche)
        float y = 24f;
        foreach (var p in Proto25DPlayer.All)
        {
            var r = new Rect(24, y, 360, 84); Box(r, Panel, 40, Edge);
            var face = new Rect(r.x + 8, r.y + 8, 68, 68); Face(face, p);
            if (versus) Txt(new Rect(r.x + 90, r.y, 250, r.height), pm.IsOut(p) ? "OUT !" : "EN JEU", 34, pm.IsOut(p) ? Red : Teal, TextAnchor.MiddleLeft);
            else for (int i = 0; i < p.maxHp; i++) Txt(new Rect(r.x + 86 + i * 82, r.y + 4, 80, 80), "♥", 70, i < p.hp ? Red : Dim);
            y += 96;
        }

        // ---- compte à rebours (haut centre)
        float rest = Mathf.Max(0, totalSeconds - t);
        var tr = new Rect(W / 2 - 190, 18, 380, 110); Box(tr, Panel, 34, Edge);
        Txt(new Rect(tr.x, tr.y + 6, tr.width, 70), string.Format("{0:00}:{1:00}", (int)(rest / 60), (int)(rest % 60)), 64, rest < 60 ? Red : Color.white);
        Txt(new Rect(tr.x, tr.y + 74, tr.width, 26), "AVANT L'AUBE", 20, new Color(.75f, .72f, .9f));
        if (pm) Txt(new Rect(tr.x, tr.yMax + 2, tr.width, 24), pm.ModeName, 18, new Color(.75f, .72f, .9f, .8f));

        // ---- niveau (haut droite) + clés de la pièce
        var nr = new Rect(W - 504, 18, 480, 110); Box(nr, Panel, 34, Edge);
        Txt(new Rect(nr.x + 24, nr.y + 8, nr.width - 48, 28), "NIVEAU " + (room + 1), 20, new Color(.75f, .72f, .9f), TextAnchor.MiddleRight);
        Txt(new Rect(nr.x + 24, nr.y + 38, nr.width - 48, 60), RoomName[room], room == 2 ? 36 : 48, Color.white, TextAnchor.MiddleRight);
        if (ToyKey.Count.TryGetValue(RoomName[room], out var k))
        {
            var kr = new Rect(W - 304, 140, 280, 64); Box(kr, Panel, 30, Edge);
            var coin = new Rect(kr.x + 12, kr.y + 8, 48, 48); Box(coin, Gold, 24, new Color(.6f, .4f, .05f), 4); Txt(coin, "★", 30, new Color(.6f, .4f, .05f));
            Txt(new Rect(kr.x + 70, kr.y, kr.width - 82, kr.height), "CLÉS  " + k.got + " / " + k.total, 32, k.got == k.total ? Teal : Gold, TextAnchor.MiddleRight);
        }

        // ---- progression de la maison (bas centre)
        float bw = 940, bx = W / 2 - bw / 2, by = 1080 - 112;
        Box(new Rect(bx, by, bw, 92), Panel, 40, Edge);
        int n = RoomName.Length; float x0 = bx + 70, x1 = bx + bw - 70, ly = by + 36;
        float prog = room + Mathf.Clamp01((lead - RoomX[room]) / Mathf.Max(0.1f, RoomX[room + 1] - RoomX[room]));
        GUI.DrawTexture(new Rect(x0, ly - 4, x1 - x0, 8), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Dim, Vector4.zero, new Vector4(4, 4, 4, 4));
        float fx = Mathf.Lerp(x0, x1, Mathf.Clamp01(prog / (n - 1)));
        GUI.DrawTexture(new Rect(x0, ly - 4, Mathf.Max(8, fx - x0), 8), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Gold, Vector4.zero, new Vector4(4, 4, 4, 4));
        for (int i = 0; i < n; i++)
        {
            float nx = Mathf.Lerp(x0, x1, i / (float)(n - 1)); bool done = i <= room;
            var dot = new Rect(nx - 13, ly - 13, 26, 26); Box(dot, i == room ? Teal : done ? Gold : Dim, 13, new Color(.1f, .08f, .2f), 3);
            Txt(new Rect(nx - 70, ly + 16, 140, 26), RoomShort[i], 18, i == room ? Color.white : new Color(.7f, .68f, .85f));
        }
        var tok = new Rect(Mathf.Clamp(fx, x0, x1) - 26, ly - 62, 52, 52); Face(tok, Proto25DPlayer.All[0], 3);

        // ---- pastilles des joueurs (bas gauche)
        float px = 24;
        foreach (var p in Proto25DPlayer.All)
        {
            var c = new Rect(px, 1080 - 84, 60, 60); Face(c, p, 3); Txt(new Rect(px + 66, 1080 - 84, 70, 60), "J" + (p.playerIndex + 1), 28, PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)], TextAnchor.MiddleLeft);
            px += 150;
        }
        GUI.matrix = m;
    }
}
