/*
 ToyEcransDefaite — écrans quand on perd (18/12/2026).

 1. RETOUR AU POINT DE REPRISE (depuis le 25/12 : seulement dans le tuto ; ailleurs, plus de cœurs = game over) — ≈ 3,2 s, par-dessus le jeu :
    flash rouge, « PLUS DE CŒURS ! » qui claque, les 3 cœurs se brisent, puis une carte « RETOUR AU POINT DE REPRISE »
    (nom de la pièce, clé de remontage qui tourne) pendant que le fil ramène le jouet, et les cœurs se remplissent un à un.
 2. GAME OVER (Ginger attrape un jouet arrêté, ou plus de cœurs / tous K.O. depuis le 25/12) — jusqu'au rechargement : écran assombri, bandes rayées rouge et noir
    qui traversent, « GAME OVER » qui claque et tremble, la cause, un résumé de la partie (pièce atteinte, clés, temps)
    et « ON RECOMMENCE DU DÉBUT… » avec une barre.

 Appelés par ToyPartyManager.Hurt (reprise) et ToyBoss (attrape). Le HUD reste visible sous la reprise (on voit les cœurs).
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(90)]
public class ToyEcransDefaite : MonoBehaviour
{
    static ToyEcransDefaite inst;
    enum Kind { Off, Reprise, GameOver }
    Kind kind = Kind.Off;
    float t, duree;
    string piece = "", cause = "", sousCause = "";
    int cles, clesTotal; float tempsJoue; bool coop;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyEcransDefaite").AddComponent<ToyEcransDefaite>();
        DontDestroyOnLoad(inst.gameObject);
    }

    public static bool Actif => inst && inst.kind != Kind.Off;

    /// Plus de cœurs (solo) ou tous K.O. (coop) : retour au point de reprise.
    public static void Reprise(Proto25DPlayer p, bool tousKo)
    {
        if (!inst || inst.kind == Kind.GameOver) return;
        inst.kind = Kind.Reprise; inst.t = 0f; inst.duree = 3.2f; inst.coop = tousKo;
        float X = p ? -p.transform.position.x : 0f;
        inst.piece = ToyHud.PieceDe(X);
    }

    /// Game over : la partie recommence du début.
    public static void GameOver(string cause, string sousCause)
    {
        if (!inst) return;
        if (inst.kind == Kind.GameOver && inst.t < 3f) return;
        inst.kind = Kind.GameOver; inst.t = 0f; inst.duree = 3.6f; inst.cause = cause; inst.sousCause = sousCause;
        float X = float.MinValue; foreach (var q in Proto25DPlayer.All) if (q) X = Mathf.Max(X, -q.transform.position.x);
        inst.piece = ToyHud.PieceDe(X == float.MinValue ? 0f : X);
        inst.cles = inst.clesTotal = 0;
        foreach (var kv in ToyKey.Count) { inst.cles += kv.Value.got; inst.clesTotal += kv.Value.total; }
        var hud = FindAnyObjectByType<ToyHud>();
        inst.tempsJoue = hud ? hud.totalSeconds - ToyHud.Remaining : 0f;
    }

    void Update()
    {
        if (kind == Kind.Off) return;
        t += Time.unscaledDeltaTime;
        if (t >= duree || (kind == Kind.Reprise && (ToyScreens.InLobby || !ToyScreens.InGame))) kind = Kind.Off;
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fArchivo, fMono;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static readonly Dictionary<string, Texture2D> grads = new Dictionary<string, Texture2D>();
    static readonly Color Ink = new Color(.08f, .06f, .12f), Cream = new Color(1f, .97f, .92f), Gold = new Color(1f, .8f, .2f),
        Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .27f, .35f), Dim = new Color(.35f, .32f, .45f), Card = new Color(.11f, .08f, .22f, .95f);

    GUIStyle St(Font f, int size, Color c, TextAnchor a, bool wrap = false)
    {
        string k = (f ? f.name : "-") + size + c + a + wrap;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (!f) s.fontStyle = FontStyle.Bold;
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }
    static Texture2D Grad(Color top, Color bottom)
    {
        string k = top + "|" + bottom;
        if (!grads.TryGetValue(k, out var tx) || !tx)
        {
            tx = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) tx.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
            tx.Apply(); grads[k] = tx;
        }
        return tx;
    }
    static void Box(Rect r, Color c, float rad, Color edge = default, float bw = 0f)
    {
        c *= GUI.color; edge *= GUI.color;                                   // DrawTexture avec couleur ignore GUI.color : on applique le fondu ici
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
        if (bw > 0f) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), new Vector4(rad, rad, rad, rad));
    }
    void Contour(Rect r, string s, Font f, int size, Color c, float w, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var st = St(f, size, new Color(Ink.r, Ink.g, Ink.b, c.a), a);
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * w, r.y + Mathf.Sin(an) * w, r.width, r.height), s, st); }
        GUI.Label(new Rect(r.x, r.y + w * 1.6f, r.width, r.height), s, st);
        GUI.Label(r, s, St(f, size, c, a));
    }
    static void Sca(float k, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(k, k, 1)) * Matrix4x4.Translate(-(Vector3)p);
    static void Rot(float deg, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.Translate(-(Vector3)p);
    static Matrix4x4 Shear(float k) { var s = Matrix4x4.identity; s.m01 = k; return s; }
    static void Penche(Rect r, Color c, float pente)
    {
        var m = GUI.matrix;
        GUI.matrix = m * Matrix4x4.TRS(new Vector3(r.x, r.yMax, 0), Quaternion.identity, Vector3.one) * Shear(-pente) * Matrix4x4.TRS(new Vector3(-r.x, -r.yMax, 0), Quaternion.identity, Vector3.one);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, Vector4.zero);
        GUI.matrix = m;
    }
    static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
    static float Back(float x) { x = Mathf.Clamp01(x); float c = 1.7f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3) + c * Mathf.Pow(x - 1f, 2); }

    void OnGUI()
    {
        if (kind == Kind.Off) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); }
        GUI.depth = kind == Kind.GameOver ? -900 : -60;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;
        if (kind == Kind.Reprise) DrawReprise(W); else DrawGameOver(W);
        GUI.color = Color.white; GUI.matrix = m0;
    }

    // ---- 1. retour au point de reprise ----
    void DrawReprise(float W)
    {
        float fadeOut = Mathf.Clamp01((duree - t) / 0.35f);
        // flash rouge sur les bords, qui retombe
        float flash = Mathf.Clamp01(1f - t / 0.7f) * fadeOut;
        var red = new Color(Red.r, Red.g, Red.b, .55f * flash);
        GUI.DrawTexture(new Rect(0, 0, W, 260), Grad(red, new Color(Red.r, Red.g, Red.b, 0)));
        GUI.DrawTexture(new Rect(0, 820, W, 260), Grad(new Color(Red.r, Red.g, Red.b, 0), red));
        GUI.color = new Color(Ink.r, Ink.g, Ink.b, .35f * fadeOut * Ease(t / 0.3f)); GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture); GUI.color = Color.white;

        float cx = W / 2;
        // « PLUS DE CŒURS ! » (ou « TOUS K.O. ! ») qui claque, puis remonte
        float k = Back(t * 3.5f), up = Ease((t - 0.9f) * 2.5f) * -120f, shake = t < 0.45f ? Mathf.Sin(t * 90f) * 10f * (1f - t / 0.45f) : 0f;
        var tr = new Rect(0, 300 + up, W, 140); var m = GUI.matrix;
        Sca(Mathf.Lerp(2.4f, 1f, k), new Vector2(cx + shake, tr.center.y)); Rot(-3f, new Vector2(cx, tr.center.y));
        Contour(new Rect(tr.x + shake, tr.y, tr.width, tr.height), coop ? "TOUS K.O. !" : "PLUS DE CŒURS !", fBungee, 104, new Color(Red.r, Red.g, Red.b, fadeOut), 7);
        GUI.matrix = m;

        // trois cœurs : se brisent, puis se remplissent un à un pendant le retour
        for (int i = 0; i < 3; i++)
        {
            float hx = cx + (i - 1) * 130f, hy = 500 + up * 0.6f;
            float casse = Ease((t - 0.15f - i * 0.08f) * 4f), rempli = Ease((t - 1.7f - i * 0.28f) * 5f);
            bool plein = rempli > 0.5f; float pop = plein ? Back((t - 1.7f - i * 0.28f) * 5f) : 1f;
            var hr = new Rect(hx - 60, hy - 60, 120, 120); var mh = GUI.matrix;
            Sca(plein ? Mathf.Lerp(1.6f, 1f, pop) : 1f, hr.center);
            if (!plein)
            {
                // le cœur rougit puis grisaille et se fend : ses deux moitiés s'écartent et tombent un peu
                float split = casse * 16f, drop = casse * 12f;
                var hc = Color.Lerp(Red, Dim, casse); hc.a = fadeOut;
                float hw = hr.width / 2f;
                GUI.BeginGroup(new Rect(hr.x - split, hr.y + drop - 30, hw, hr.height + 60));
                Contour(new Rect(0, 30, hr.width, hr.height), "♥", null, 110, hc, 4);
                GUI.EndGroup();
                GUI.BeginGroup(new Rect(hr.x + hw + split, hr.y + drop - 30, hw, hr.height + 60));
                Contour(new Rect(-hw, 30, hr.width, hr.height), "♥", null, 110, hc, 4);
                GUI.EndGroup();
            }
            else Contour(hr, "♥", null, 110, new Color(Red.r, Red.g, Red.b, fadeOut), 4);
            GUI.matrix = mh;
        }

        // carte « RETOUR AU POINT DE REPRISE »
        float ck = Back((t - 0.75f) * 3f);
        if (t > 0.75f)
        {
            var card = new Rect(cx - 430, 640 + (1f - ck) * 80f + up * 0.3f, 860, 150);
            GUI.color = new Color(1, 1, 1, fadeOut);
            Box(new Rect(card.x, card.y + 8, card.width, card.height), new Color(0, 0, 0, .35f), 30);
            Box(card, Card, 30, Gold, 4);
            var chip = new Rect(card.x + 30, card.y - 22, 250, 44); Box(chip, Gold, 22, Ink, 3);
            GUI.Label(chip, "FIL DE REMONTAGE", St(fBungee, 20, Ink, TextAnchor.MiddleCenter));
            // clé de remontage qui tourne
            var kc = new Vector2(card.x + 92, card.center.y + 4); var mk = GUI.matrix; Rot(t * 360f, kc);
            GUI.Label(new Rect(kc.x - 50, kc.y - 50, 100, 100), "✸", St(null, 84, Gold, TextAnchor.MiddleCenter)); GUI.matrix = mk;
            GUI.Label(new Rect(card.x + 170, card.y + 26, card.width - 200, 54), "RETOUR AU POINT DE REPRISE", St(fBungee, 38, Cream, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(card.x + 172, card.y + 84, card.width - 200, 40), (coop ? "On repart ensemble · " : "Cœurs remplis · ") + piece, St(fArchivo, 26, new Color(.85f, .82f, 1f), TextAnchor.MiddleLeft));
            GUI.color = Color.white;
        }
    }

    // ---- 2. game over ----
    void DrawGameOver(float W)
    {
        float a = Ease(t / 0.35f), cx = W / 2;
        GUI.color = new Color(Ink.r, Ink.g, Ink.b, .78f * a); GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var redEdge = new Color(Red.r, Red.g, Red.b, .5f * a);
        GUI.DrawTexture(new Rect(0, 0, W, 300), Grad(redEdge, new Color(Red.r, Red.g, Red.b, 0)));
        GUI.DrawTexture(new Rect(0, 780, W, 300), Grad(new Color(Red.r, Red.g, Red.b, 0), redEdge));

        // bandes rayées rouge et noir qui traversent (haut et bas du titre)
        float sl = Ease((t - 0.05f) * 2.2f);
        for (int b = 0; b < 2; b++)
        {
            float y = b == 0 ? 210 : 560, off = (b == 0 ? 1f : -1f) * ((1f - sl) * (W + 400) + t * 60f);
            var band = new Rect(-200 + off, y, W + 400, 46);
            Penche(new Rect(band.x - 40, band.y, band.width + 80, band.height), new Color(Ink.r, Ink.g, Ink.b, .95f), 0f);
            for (float x = band.x - 60; x < band.xMax; x += 64) Penche(new Rect(x, band.y, 32, band.height), Red, 0.7f);
        }

        // GAME OVER qui claque et tremble
        float k = Back((t - 0.15f) * 2.8f), shake = t > 0.15f && t < 0.7f ? Mathf.Sin(t * 80f) * 14f * (1f - (t - 0.15f) / 0.55f) : 0f;
        if (t > 0.15f)
        {
            var r = new Rect(0, 280, W, 260); var m = GUI.matrix;
            Sca(Mathf.Lerp(3f, 1f, k), new Vector2(cx, r.center.y)); Rot(-2.5f, new Vector2(cx, r.center.y));
            Contour(new Rect(r.x + shake, r.y, r.width, r.height), "GAME OVER", fBungee, 200, Red, 10);
            GUI.matrix = m;
        }

        // cause
        float ck = Back((t - 0.6f) * 3f);
        if (t > 0.6f)
        {
            var tag = new Rect(cx - 380, 640 + (1f - ck) * 60f, 760, 70);
            Penche(tag, Gold, 0.25f);
            GUI.Label(tag, cause, St(fBungee, 36, Ink, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(cx - 500, tag.yMax + 14, 1000, 40), sousCause, St(fArchivo, 28, Cream, TextAnchor.MiddleCenter));
        }

        // résumé : pièce, clés, temps
        if (t > 1.0f)
        {
            string[] lab = { "PIÈCE ATTEINTE", "CLÉS", "TEMPS" };
            string[] val = { piece, cles + (clesTotal > 0 ? " / " + clesTotal : ""), Mathf.FloorToInt(tempsJoue / 60f) + ":" + Mathf.FloorToInt(tempsJoue % 60f).ToString("00") };
            float bw = 300, gap = 24, x0 = cx - (3 * bw + 2 * gap) / 2;
            for (int i = 0; i < 3; i++)
            {
                float e = Back((t - 1.0f - i * 0.12f) * 4f);
                var r = new Rect(x0 + i * (bw + gap), 800 + (1f - e) * 50f, bw, 96);
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((t - 1.0f - i * 0.12f) * 5f));
                Box(r, Card, 22, new Color(1, 1, 1, .18f), 2);
                GUI.Label(new Rect(r.x, r.y + 12, r.width, 26), lab[i], St(fMono, 17, Gold, TextAnchor.MiddleCenter));
                GUI.Label(new Rect(r.x, r.y + 40, r.width, 46), val[i], St(fBungee, i == 0 && val[i].Length > 12 ? 24 : 32, Cream, TextAnchor.MiddleCenter));
                GUI.color = Color.white;
            }
        }

        // on recommence
        if (t > 1.4f)
        {
            float p = Mathf.Clamp01((t - 1.4f) / 1.6f);
            var r = new Rect(cx - 300, 940, 600, 18);
            GUI.Label(new Rect(cx - 400, 900, 800, 34), "ON RECOMMENCE DU DÉBUT…", St(fBungee, 24, new Color(Cream.r, Cream.g, Cream.b, .6f + .4f * Mathf.Sin(t * 6f)), TextAnchor.MiddleCenter));
            Box(r, new Color(0, 0, 0, .6f), 9);
            Box(new Rect(r.x + 3, r.y + 3, Mathf.Max(12, (r.width - 6) * p), 12), Red, 6);
        }
    }
}
