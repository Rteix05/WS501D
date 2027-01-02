/*
 ToyHudKit — boîte à outils de la nouvelle UI (31/12/2026, maquette « OUT! — Rework UI » validée par Rafael).
 Style « autocollants vernis façon logo OUT! » : encre #1E1A2B épaisse, tranche sombre dessous, reflet clair en haut,
 couleurs bonbon. HUD inspiré de Crash (gros picto + gros chiffre, sans panneau) et gros messages en onomatopées.

 - Pictos : Resources/UI/Icones/<nom>.png (31 pictos 256 px rendus depuis la maquette : heart, heart0, key, key0, moon,
   sun, clock, crown, danger, jump, hook, bolt, slide, pause, play, restart, home, star, trophy, flag, lock, check, cross,
   phone, sound, door, truck, users, left, right, bulb).
 - Bulles d'onomatopée : générées au vol (étoile à pointes irrégulières cernée d'encre), aucune image à importer.
 Tout est en IMGUI à l'échelle 1920×1080, comme le reste de l'interface.
*/
using System.Collections.Generic;
using UnityEngine;

public static class ToyHudKit
{
    public static readonly Color Ink = Hex("#1E1A2B"), Cream = Hex("#FFF6E4"), Red = Hex("#F23A4B"), Gold = Hex("#FFD23F"),
        Teal = Hex("#2BC4BE"), Prune = Hex("#3B3155"), Nuit = Hex("#2A2140"), Orange = Hex("#FF7A2B"), Lilas = Hex("#A99FD6"), Violet = Hex("#6B5BD6");

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    // ------------------------------------------------------------------ polices
    static Font fB, fA, fM;
    public static Font Bungee { get { if (!fB) fB = Resources.Load<Font>("UI/Polices/Bungee"); return fB; } }
    public static Font Archivo { get { if (!fA) fA = Resources.Load<Font>("UI/Polices/Archivo-Bold"); return fA; } }
    public static Font MonoF { get { if (!fM) fM = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); return fM; } }

    static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    public static GUIStyle St(Font f, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool wrap = false)
    {
        string k = (f ? f.name : "-") + "|" + size + "|" + c + "|" + a + "|" + wrap;
        if (!styles.TryGetValue(k, out var s) || s == null)
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (!f) s.fontStyle = FontStyle.Bold;
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }

    // ------------------------------------------------------------------ formes
    static readonly Dictionary<string, Texture2D> grads = new Dictionary<string, Texture2D>();
    public static Texture2D Grad(Color top, Color bottom)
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

    /// Rectangle arrondi (respecte GUI.color pour les fondus).
    public static void Box(Rect r, Color c, float rad, Color edge = default, float bw = 0f)
    {
        c *= GUI.color; edge *= GUI.color;
        var R = new Vector4(rad, rad, rad, rad);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, R);
        if (bw > 0f) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), R);
    }

    /// Autocollant vernis : tranche d'encre dessous, bord encre, dégradé bonbon, reflet en haut, ombre en bas.
    public static void Sticker(Rect r, Color top, Color bottom, float rad, float bord = 5f, float tranche = 7f)
    {
        var g = GUI.color;
        Box(new Rect(r.x, r.y + tranche, r.width, r.height), Ink, rad);
        Box(r, Ink, rad);
        var inner = new Rect(r.x + bord, r.y + bord, r.width - 2 * bord, r.height - 2 * bord);
        float ri = Mathf.Max(0, rad - bord);
        GUI.DrawTexture(inner, Grad(top * g, bottom * g), ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, new Vector4(ri, ri, ri, ri));
        Box(new Rect(inner.x, inner.yMax - 7, inner.width, 7), new Color(0, 0, 0, .16f), Mathf.Min(ri, 3.5f));
        Box(new Rect(inner.x + ri * .5f, inner.y + 3, inner.width - ri, 5), new Color(1, 1, 1, .45f), 2.5f);
    }
    public static void StickerRouge(Rect r, float rad) => Sticker(r, Hex("#FF6B70"), Hex("#E3262F"), rad);
    public static void StickerSarcelle(Rect r, float rad) => Sticker(r, Hex("#45DDD5"), Hex("#16A19C"), rad);
    public static void StickerOr(Rect r, float rad) => Sticker(r, Hex("#FFE27A"), Hex("#FFB21F"), rad);
    public static void StickerCreme(Rect r, float rad) => Sticker(r, Hex("#FFF9EE"), Hex("#F3E6CF"), rad);

    /// Étiquette Space Mono sur fond d'encre (ou d'une autre couleur).
    public static void Etiquette(Rect r, string s, int size, Color texte, Color fond)
    {
        Box(r, fond, 8f);
        GUI.Label(r, s, St(MonoF, size, A(texte, GUI.color.a)));
    }

    // ------------------------------------------------------------------ texte cerné d'encre (Bungee)
    static readonly Vector2[] ring = BuildRing(16);
    static Vector2[] BuildRing(int n) { var v = new Vector2[n]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } return v; }

    /// Texte Bungee crème (ou autre) avec un épais contour d'encre et une ombre portée sous lui.
    public static void Texte(Rect r, string s, int size, Color fill, float contour = 8f, TextAnchor a = TextAnchor.MiddleCenter, float ombre = -1f, Font f = null)
    {
        if (string.IsNullOrEmpty(s)) return;
        f = f ? f : Bungee;
        if (ombre < 0f) ombre = contour * .65f;
        float al = fill.a * GUI.color.a;
        var st = St(f, size, new Color(Ink.r, Ink.g, Ink.b, al), a);
        if (ombre > 0f) foreach (var d in ring) GUI.Label(new Rect(r.x + d.x * contour, r.y + ombre + d.y * contour, r.width, r.height), s, st);
        foreach (var d in ring) GUI.Label(new Rect(r.x + d.x * contour, r.y + d.y * contour, r.width, r.height), s, st);
        if (contour > 5f) foreach (var d in ring) GUI.Label(new Rect(r.x + d.x * contour * .5f, r.y + d.y * contour * .5f, r.width, r.height), s, st);
        GUI.Label(r, s, St(f, size, new Color(fill.r, fill.g, fill.b, al), a));
    }

    // ------------------------------------------------------------------ pictos
    static readonly Dictionary<string, Texture2D> icones = new Dictionary<string, Texture2D>();
    public static Texture2D Icone(string k)
    {
        if (!icones.TryGetValue(k, out var t) || !t) { t = Resources.Load<Texture2D>("UI/Icones/" + k); icones[k] = t; }
        return t;
    }
    /// Picto centré en c, de taille « taille », tourné de « rot » degrés.
    public static void Picto(string k, Vector2 c, float taille, float rot = 0f, float alpha = 1f)
    {
        var t = Icone(k); if (!t) return;
        var m = GUI.matrix; if (rot != 0f) Rot(rot, c);
        var g = GUI.color; GUI.color = new Color(g.r, g.g, g.b, g.a * alpha);
        GUI.DrawTexture(new Rect(c.x - taille / 2, c.y - taille / 2, taille, taille), t, ScaleMode.ScaleToFit, true);
        GUI.color = g; GUI.matrix = m;
    }

    // ------------------------------------------------------------------ matrices
    public static void Sca(float k, Vector2 p) { k = Mathf.Max(k, 0.001f); GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(k, k, 1)) * Matrix4x4.Translate(-(Vector3)p); }
    public static void Rot(float deg, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.Translate(-(Vector3)p);
    public static void Dep(Vector2 d) => GUI.matrix = GUI.matrix * Matrix4x4.Translate(d);

    public static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
    public static float Back(float x) { x = Mathf.Clamp01(x); const float c = 1.9f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3) + c * Mathf.Pow(x - 1f, 2); }

    /// Tremblement (px) qui s'amortit : t = temps depuis le choc, dur = durée, amp = amplitude.
    public static Vector2 Tremble(float t, float dur, float amp, float seed = 0f)
    {
        if (t < 0f || t > dur || !ToyGameSettings.secousses) return Vector2.zero;
        float k = 1f - t / dur;
        return new Vector2(Mathf.Sin(t * 71f + seed) * amp * k, Mathf.Cos(t * 63f + seed * 1.7f) * amp * .6f * k);
    }

    // ------------------------------------------------------------------ bulles d'onomatopée (étoile à pointes)
    static readonly Dictionary<string, Texture2D> bulles = new Dictionary<string, Texture2D>();
    /// Bulle de BD 512×256 (pointes irrégulières, bord d'encre). « pointes » = nombre de pointes, « creux » = rayon intérieur (0,5–0,85).
    public static Texture2D Bulle(Color fond, int seed, int pointes = 14, float creux = .72f, float jitter = .22f)
    {
        string k = fond + "|" + seed + "|" + pointes + "|" + creux + "|" + jitter;
        if (bulles.TryGetValue(k, out var tx) && tx) return tx;
        const int W = 512, H = 256;
        var rnd = new System.Random(seed);
        int n = pointes * 2; var ang = new float[n]; var rad = new float[n];
        for (int i = 0; i < n; i++)
        {
            ang[i] = Mathf.PI * 2f * i / n + (float)(rnd.NextDouble() - .5) * .12f;
            rad[i] = i % 2 == 0 ? .96f * (1f - jitter * (float)rnd.NextDouble()) : creux * (.92f + .1f * (float)rnd.NextDouble());
        }
        tx = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var px = new Color32[W * H]; Color32 ink = Ink, fill = fond, clear = new Color32(0, 0, 0, 0);
        const float bord = .075f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + .5f - W / 2f) / (W / 2f), v = (y + .5f - H / 2f) / (H / 2f);
                float d = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u); if (a < 0) a += Mathf.PI * 2f;
                int i0 = n - 1; for (int i = 0; i < n; i++) if (ang[i] > a) { i0 = (i - 1 + n) % n; break; }
                int i1 = (i0 + 1) % n; float a0 = ang[i0], a1 = ang[i1]; if (a1 <= a0) a1 += Mathf.PI * 2f; float aa = a < a0 ? a + Mathf.PI * 2f : a;
                float r = Mathf.Lerp(rad[i0], rad[i1], Mathf.Clamp01((aa - a0) / Mathf.Max(1e-4f, a1 - a0)));
                Color32 c = d > r ? clear : d > r - bord ? ink : fill;
                // anticrénelage du bord extérieur
                if (d > r && d < r + .012f) c = new Color32(ink.r, ink.g, ink.b, (byte)(255 * (1f - (d - r) / .012f)));
                px[y * W + x] = c;
            }
        tx.SetPixels32(px); tx.Apply(); bulles[k] = tx; return tx;
    }

    /// Onomatopée : bulle(s) + lettres penchées une à une + doublure rouge / sarcelle décalée (l'image qui tremble).
    public static void Onomatopee(Vector2 c, string mot, int size, Color lettres, Color fond, Color fond2, float largeur, int seed, float rot = -4f, float tremble = 0f, float contour = 12f)
    {
        var m = GUI.matrix; Rot(rot, c);
        float h = largeur * .5f;
        if (fond2.a > 0f) GUI.DrawTexture(new Rect(c.x - largeur * .56f, c.y - h * .58f, largeur * 1.12f, h * 1.16f), Bulle(fond2, seed + 1, 16, .7f, .28f));
        GUI.DrawTexture(new Rect(c.x - largeur / 2, c.y - h / 2, largeur, h), Bulle(fond, seed, 14, .74f, .2f));
        // lettres : largeur estimée Bungee ≈ 0,78 em
        float lw = size * .78f, total = 0f;
        foreach (char ch in mot) total += ch == ' ' ? size * .35f : lw;
        float x = c.x - total / 2f;
        var rnd = new System.Random(seed * 7 + mot.Length);
        for (int i = 0; i < mot.Length; i++)
        {
            char ch = mot[i]; float w = ch == ' ' ? size * .35f : lw;
            if (ch != ' ')
            {
                float rr = (float)(rnd.NextDouble() * 20 - 10), dy = (float)(rnd.NextDouble() * 16 - 8);
                var lc = new Vector2(x + w / 2, c.y + dy);
                var m2 = GUI.matrix; Rot(rr, lc);
                var cell = new Rect(lc.x - w, lc.y - size * .6f, w * 2, size * 1.2f);
                if (tremble > 0f)
                {
                    GUI.Label(new Rect(cell.x - tremble, cell.y + tremble * .4f, cell.width, cell.height), ch.ToString(), St(Bungee, size, A(Teal, .8f * GUI.color.a)));
                    GUI.Label(new Rect(cell.x + tremble, cell.y - tremble * .4f, cell.width, cell.height), ch.ToString(), St(Bungee, size, A(Red, .8f * GUI.color.a)));
                }
                Texte(cell, ch.ToString(), size, lettres, contour);
                GUI.matrix = m2;
            }
            x += w;
        }
        GUI.matrix = m;
    }

    // ------------------------------------------------------------------ frise des 12 pièces (écrans de fin, game over)
    public static readonly string[] PiecesCourt = { "CHAMBRE", "COULOIR", "EN BAS", "CUISINE", "SALON", "JARDIN", "RUE", "COLLECTEUR", "POMPES", "ATELIER", "DÉCHARGE", "CITERNE", "RING", "TERRITOIRE", "REPAIRE" };
    /// États de la frise : faites avant « courante », puis verrous (couronne sur les pièces de boss).
    public static Etat[] EtatsFrise(int courante, Etat etatCourante, bool chap1Fait = false)
    {
        var e = new Etat[PiecesCourt.Length];
        for (int i = 0; i < e.Length; i++)
            e[i] = i < courante ? Etat.Faite : i == courante ? etatCourante : (i >= 6 && System.Array.IndexOf(ToyHud.PiecesBoss, i) >= 0) ? Etat.Boss : Etat.Verrou;
        if (chap1Fait) for (int i = 0; i < 6; i++) e[i] = Etat.Faite;
        return e;
    }
    public enum Etat { Faite, Prochaine, Ratee, Verrou, Boss }
    /// Frise centrée en x = cx, haut en y : chapitre 1 (6 pièces) → chapitre 2 (9 pièces depuis le 01/01/2027).
    public static void Frise(float cx, float y, Etat[] etats)
    {
        int n1 = 6, nt = etats.Length;
        const float pas = 102f, gapGroupes = 64f;
        float largeur = nt * pas + gapGroupes + 52f;
        var cadre = new Rect(cx - largeur / 2, y, largeur, 168);
        Box(cadre, A(Ink, .88f), 26f, Ink, 4f);
        for (int g = 0; g < 2; g++)
        {
            int ng = g == 0 ? n1 : nt - n1, i0 = g == 0 ? 0 : n1;
            float gx = cadre.x + 26 + g * (n1 * pas + gapGroupes);
            string lab = g == 0 ? "CHAPITRE 1 · LA NUIT DE CLIC" : "CHAPITRE 2 · LA DÉCHETTERIE";
            Etiquette(new Rect(gx, y + 14, lab.Length * 9.6f + 20, 26), lab, 14, Ink, g == 0 ? Gold : Teal);
            int faites = 0; for (int i = 0; i < ng; i++) if (etats[i0 + i] == Etat.Faite) faites++;
            var rail = new Rect(gx + pas / 2, y + 80, (ng - 1) * pas, 12);
            Box(rail, Ink, 6f);
            if (faites > 0) Box(new Rect(rail.x + 2, rail.y + 2, Mathf.Min(ng - 1, faites) * pas - 4, 8), Teal, 4f);
            for (int i = 0; i < ng; i++)
            {
                int idx = i0 + i; var e = etats[idx];
                bool secret = idx >= 7 && (e == Etat.Verrou || e == Etat.Boss);                    // 01/01/2027 : égouts pas encore atteints = « ??? » (pas de divulgâchage)
                if (secret) e = Etat.Verrou;
                var c = new Vector2(gx + pas / 2 + i * pas, y + 86);
                bool grand = e == Etat.Prochaine || e == Etat.Ratee;
                float d = grand ? 64 : 50;
                var r = new Rect(c.x - d / 2, c.y - d / 2, d, d);
                if (grand)
                {
                    float pul = e == Etat.Prochaine ? 6f * Mathf.Sin(Time.unscaledTime * 6f) : 0f;
                    Box(new Rect(r.x - 7 + pul * .3f, r.y - 7, d + 14, d + 14), Cream, d / 2 + 7);
                    if (e == Etat.Prochaine) r.x += pul;
                }
                Box(new Rect(r.x, r.y + 4, r.width, r.height), Ink, d / 2);
                Color f = e == Etat.Faite ? Teal : e == Etat.Prochaine ? Gold : e == Etat.Ratee ? Red : Prune;
                Box(r, f, d / 2, Ink, 4f);
                string ic = e == Etat.Faite ? "check" : e == Etat.Prochaine ? "play" : e == Etat.Ratee ? "cross" : e == Etat.Boss ? "crown" : "lock";
                Picto(ic, r.center, e == Etat.Verrou ? 22f : d * .56f, 0f, e == Etat.Verrou ? .8f : 1f);
                GUI.Label(new Rect(c.x - 56, y + 128, 112, 24), secret ? "???" : PiecesCourt[idx], St(MonoF, 12, A(e == Etat.Verrou || e == Etat.Boss ? Lilas : Cream, GUI.color.a)));
            }
            if (g == 0) Picto("right", new Vector2(gx + n1 * pas + gapGroupes / 2 - 8, y + 86), 44f);
        }
    }
}
