/*
 ToyEcransDefaite — écrans quand on perd (18/12/2026).

 1. RETOUR AU POINT DE REPRISE (depuis le 25/12 : seulement dans le tuto ; ailleurs, plus de cœurs = game over) — ≈ 3,2 s, par-dessus le jeu :
    flash rouge, « PLUS DE CŒURS ! » qui claque, les 3 cœurs se brisent, puis une carte « RETOUR AU POINT DE REPRISE »
    (nom de la pièce, clé de remontage qui tourne) pendant que le fil ramène le jouet, et les cœurs se remplissent un à un.
 2. GAME OVER (Ginger attrape un jouet arrêté, ou plus de cœurs / tous K.O. depuis le 25/12) — refait le 31/12/2026 (maquette « 6c ») :
    écran grisé, « GAME OVER » en onomatopée qui tombe et tremble, « CRAC ! », la cause, la pièce où l'on a perdu,
    la frise des 12 pièces (croix rouge) et deux boutons : REJOUER LE CHAPITRE (1 ou 2, choisi d'office, seul au bout
    de 8 s) ou ÉCRAN TITRE. Rejouer le chapitre 2 recharge la partie avec le départ dans la rue (DepartAuChapitre2).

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
    int pieceIdx, choix = 1; float prevX; bool relance;
    /// Chapitre où l'on vient de perdre (1 ou 2 ; 0 = aucun) : lu par ToyBoss.RelancerPartie pour rejouer ce chapitre.
    public static int ChapitrePerdu;
    const float AutoRejouer = 8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyEcransDefaite").AddComponent<ToyEcransDefaite>();
        DontDestroyOnLoad(inst.gameObject);
    }

    public static bool Actif => inst && inst.kind != Kind.Off;
    /// Écran de game over affiché (le HUD se cache).
    public static bool GameOverVisible => inst && inst.kind == Kind.GameOver;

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
        if (inst.kind == Kind.GameOver) return;                              // déjà affiché : on attend le choix du joueur
        inst.kind = Kind.GameOver; inst.t = 0f; inst.duree = 9999f; inst.cause = cause; inst.sousCause = sousCause;
        inst.choix = 1; inst.relance = false;
        float X = float.MinValue; foreach (var q in Proto25DPlayer.All) if (q) X = Mathf.Max(X, -q.transform.position.x);
        if (X == float.MinValue) X = 0f;
        inst.piece = ToyHud.PieceDe(X); inst.pieceIdx = ToyHud.PieceIndex(X);
        ChapitrePerdu = ToyChapitre2.Present && inst.pieceIdx >= 6 ? 2 : 1;
        if (ToyGameSettings.secousses && Camera.main) ToyCameraManager.Shake(Camera.main.transform.position, 0.014f);
        foreach (var pc in ToyPhones.Slots) if (pc != null && pc.Connected) pc.Buzz(500, "game over");
        inst.cles = inst.clesTotal = 0;
        foreach (var kv in ToyKey.Count) if (ToyHud.ChapitreDe(kv.Key) == ChapitrePerdu) { inst.cles += kv.Value.got; inst.clesTotal += kv.Value.total; }   // clés du chapitre perdu
        var hud = FindAnyObjectByType<ToyHud>();
        inst.tempsJoue = hud ? hud.totalSeconds - ToyHud.Remaining : 0f;
    }

    void Update()
    {
        if (kind == Kind.Off) return;
        t += Time.unscaledDeltaTime;
        if (t >= duree || (kind == Kind.Reprise && (ToyScreens.InLobby || !ToyScreens.InGame))) kind = Kind.Off;
        if (kind == Kind.GameOver && !relance && t > 1.6f)
        {
            float x = ToyScreens.AxisX(0) + ToyScreens.AxisX(1);
            if (Mathf.Abs(x) > .5f && Mathf.Abs(prevX) <= .5f) { choix = x < 0 ? 0 : 1; t = Mathf.Max(t, 2.2f); }
            prevX = x;
            if (ToyScreens.Confirm() || (choix == 1 && t > 1.6f + AutoRejouer)) Choisir(choix == 1);
        }
    }

    /// REJOUER LE CHAPITRE (on recharge la partie au début du chapitre) ou ÉCRAN TITRE.
    void Choisir(bool rejouer)
    {
        relance = true;
        if (rejouer)
        {
            var pl = FindFirstObjectByType<Proto25DPlayer>();
            ToyBoss.RelancerPartie(pl ? pl.gameObject.scene : gameObject.scene);
        }
        else { ChapitrePerdu = 0; ToyScreens.BackToTitle(); }
        kind = Kind.Off;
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
        // écran grisé, bords rouges
        GUI.color = new Color(.35f, .35f, .38f, .55f * a); GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture);
        GUI.color = new Color(Ink.r, Ink.g, Ink.b, .55f * a); GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var redEdge = new Color(Red.r, Red.g, Red.b, .5f * a);
        GUI.DrawTexture(new Rect(0, 0, W, 260), Grad(redEdge, new Color(Red.r, Red.g, Red.b, 0)));
        GUI.DrawTexture(new Rect(0, 820, W, 260), Grad(new Color(Red.r, Red.g, Red.b, 0), redEdge));

        // GAME OVER : tombe d'en haut, écrase tout (rebond), puis tremble
        float ft = t - 0.1f;
        if (ft > 0f)
        {
            float y = ft < .25f ? Mathf.Lerp(-300f, 18f, ft / .25f) : ft < .37f ? Mathf.Lerp(18f, -8f, (ft - .25f) / .12f) : ft < .45f ? Mathf.Lerp(-8f, 0f, (ft - .37f) / .08f) : 0f;
            var c = new Vector2(cx, 250 + y);
            if (ft > .25f && !secoueGo) { secoueGo = true; if (ToyGameSettings.secousses && Camera.main) ToyCameraManager.Shake(Camera.main.transform.position, 0.014f); }
            var tr = ToyHudKit.Tremble(ft - .25f, .5f, 22f, 3f);
            ToyHudKit.Onomatopee(c + tr, "GAME OVER", 132, Cream, Red, ToyHudKit.Prune, 1120f, 51, -3f + Mathf.Sin(t * 7f), ToyGameSettings.secousses ? 4f + 8f * Mathf.Clamp01(1f - (ft - .25f) / .6f) : 0f, 15f);
            if (ft > .3f)
            {
                float k = ToyHudKit.Back((ft - .3f) / .2f) * (ft < 1.2f ? 1f : Mathf.Clamp01(1f - (ft - 1.2f) / .3f));
                if (k > .01f) { var p = new Vector2(250, 120); var m = GUI.matrix; ToyHudKit.Sca(k, p); ToyHudKit.Onomatopee(p, "CRAC !", 46, Gold, Red, new Color(0, 0, 0, 0), 300f, 41, -12f, 0f, 8f); GUI.matrix = m; }
            }
        }
        else secoueGo = false;

        // cause + pièce
        float ck = Back((t - 0.6f) * 3f);
        if (t > 0.6f)
        {
            var m = GUI.matrix; Sca(Mathf.Max(.01f, ck), new Vector2(cx, 470));
            var tag = new Rect(cx - 220, 440, 440, 40);
            ToyHudKit.Etiquette(tag, cause, 18, Ink, Gold);
            GUI.Label(new Rect(cx - 600, 488, 520, 70), "PERDU DANS", St(fMono, 20, Cream, TextAnchor.MiddleRight));
            ToyHudKit.Texte(new Rect(cx - 70, 488, 700, 70), piece, piece.Length > 16 ? 44 : 54, Cream, 9f, TextAnchor.MiddleLeft);
            int n = ChapitrePerdu == 2 ? pieceIdx - 6 + 1 : pieceIdx + 1;
            string info = "CHAPITRE " + ChapitrePerdu + " · PIÈCE " + n + "/" + (ChapitrePerdu == 2 ? ToyHud.NbPieces - 6 : 6) + " · " + cles + (clesTotal > 0 ? "/" + clesTotal : "") + " CLÉS · " + Mathf.FloorToInt(tempsJoue / 60f) + ":" + Mathf.FloorToInt(tempsJoue % 60f).ToString("00");
            GUI.Label(new Rect(cx - 600, 560, 1200, 30), info, St(fMono, 16, ToyHudKit.Lilas, TextAnchor.MiddleCenter));
            if (!string.IsNullOrEmpty(sousCause)) GUI.Label(new Rect(cx - 600, 592, 1200, 32), sousCause, St(fArchivo, 22, new Color(Cream.r, Cream.g, Cream.b, .8f), TextAnchor.MiddleCenter));
            GUI.matrix = m;
        }

        // frise des 12 pièces
        if (t > 1.0f)
        {
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((t - 1.0f) * 4f));
            var e = ToyHudKit.EtatsFrise(pieceIdx, ToyHudKit.Etat.Ratee, ToyChapitre2.DepartAuChapitre2);
            ToyHudKit.Frise(cx, 640, e);
            GUI.color = Color.white;
        }

        // boutons : ÉCRAN TITRE / REJOUER LE CHAPITRE n
        if (t > 1.4f)
        {
            float bk = Back((t - 1.4f) * 3f); var m = GUI.matrix; Sca(Mathf.Max(.01f, bk), new Vector2(cx, 900));
            string lab = "REJOUER LE CHAPITRE " + ChapitrePerdu;
            var bt = new Rect(cx - 160, 860, 600, 96); var bh = new Rect(cx - 500, 866, 300, 84);
            if (choix == 1) Box(new Rect(bt.x - 9, bt.y - 9, bt.width + 18, bt.height + 18), Cream, 38f);
            ToyHudKit.StickerRouge(bt, 30f);
            ToyHudKit.Picto("restart", new Vector2(bt.x + 54, bt.center.y), 50f);
            ToyHudKit.Texte(new Rect(bt.x + 84, bt.y - 4, bt.width - 100, bt.height), lab, 34, Cream, 7f);
            if (choix == 0) Box(new Rect(bh.x - 9, bh.y - 9, bh.width + 18, bh.height + 18), Cream, 34f);
            ToyHudKit.StickerCreme(bh, 26f);
            ToyHudKit.Picto("home", new Vector2(bh.x + 46, bh.center.y), 42f);
            GUI.Label(new Rect(bh.x + 74, bh.y, bh.width - 84, bh.height - 4), "ÉCRAN TITRE", St(fBungee, 25, Ink, TextAnchor.MiddleCenter));
            GUI.matrix = m;
            if (choix == 1)
            {
                float reste = Mathf.Max(0f, 1.6f + AutoRejouer - t);
                GUI.Label(new Rect(cx - 400, 990, 800, 30), "B1 : VALIDER · ON REJOUE SEUL DANS " + Mathf.CeilToInt(reste) + " S", St(fMono, 15, new Color(Cream.r, Cream.g, Cream.b, .8f), TextAnchor.MiddleCenter));
            }
        }
    }
    bool secoueGo;
}
