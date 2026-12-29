/*
 Interface du jeu (maquette Figma) : vies du joueur, compte à rebours « avant l'aube », niveau en cours, clés de la pièce,
 barre de progression de la maison et pastilles des joueurs. Dessinée en IMGUI à l'échelle 1920×1080 (aucune scène ni
 prefab à régler). Elle remplace l'affichage de débogage de ToyPartyManager quand elle est active.
*/
using UnityEngine;

public class ToyHud : MonoBehaviour
{
    public static bool Active;
    [Tooltip("Durée du compte à rebours « avant l'aube » (secondes)")] public float totalSeconds = 300f;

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
    public static float Remaining = 300f;
    public static ToyHud Instance { get; private set; }
    void Awake() { Instance = this; }
    void Update() { ToyIconeCle.Preparer(); if (ToyScreens.InGame && !ToyDemo.Active && !ToyBoss.CinematicPlaying && !ToyIntroPartie.EnCours) t += Time.deltaTime; Remaining = Mathf.Max(0, totalSeconds - t); }

    /// Remet le compte à rebours au départ (appelé par le menu au « COURS ! »).
    public static void Relancer() { var h = FindFirstObjectByType<ToyHud>(); if (h) h.t = 0f; }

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
    /// Nom de la pièce à cette position (X Blender), pour les écrans de défaite.
    public static string PieceDe(float x) => RoomName[RoomOf(x)];
    static int RoomOf(float x) { for (int i = RoomX.Length - 2; i > 0; i--) if (x >= RoomX[i]) return i; return 0; }

    GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        string k = size + "|" + c + "|" + a;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = a, wordWrap = false, clipping = TextClipping.Overflow }; s.normal.textColor = s.hover.textColor = c; styles[k] = s; }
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

    /// Carte : ombre douce, fond en dégradé (violet nuit vers indigo), reflet vitré en haut, liseré lumineux de la couleur d'accent.
    static Texture2D grad, gloss;
    static Texture2D VGrad(Color top, Color bottom)
    {
        var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int i = 0; i < 64; i++) t.SetPixel(0, i, Color.Lerp(bottom, top, Mathf.SmoothStep(0, 1, i / 63f)));
        t.Apply(); return t;
    }
    static void Card(Rect r, Color accent, float radius = 30f)
    {
        if (!grad) grad = VGrad(new Color(.25f, .21f, .44f, .96f), new Color(.09f, .07f, .19f, .96f));
        if (!gloss) gloss = VGrad(new Color(1, 1, 1, .16f), new Color(1, 1, 1, 0f));
        var R = new Vector4(radius, radius, radius, radius);
        for (int i = 3; i >= 1; i--)                                                     // ombre douce en 3 couches
            Box(new Rect(r.x - i * 2 + 2, r.y + i * 3, r.width + i * 4 - 4, r.height + i * 2), new Color(0, 0, 0, .13f), radius + i * 2, Color.clear, 0);
        Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(accent.r, accent.g, accent.b, .22f), radius + 3, Color.clear, 0);   // halo
        GUI.DrawTexture(r, grad, ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, R);
        GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height * .5f), gloss, ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, R * .85f);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, .16f), new Vector4(2, 2, 2, 2), R);   // filet clair
        GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .12f, .9f), new Vector4(3, 3, 3, 3), R);
        float w = Mathf.Min(r.width - 2 * radius, 160f);                                // barre d'accent centrée, qui brille
        Box(new Rect(r.center.x - w / 2, r.y - 3, w, 7), accent, 3.5f, Color.clear, 0);
        Box(new Rect(r.center.x - w / 2 + 6, r.y - 2, w - 12, 2), new Color(1, 1, 1, .55f), 1, Color.clear, 0);
    }

    void Outlined(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var o = new Color(.06f, .04f, .14f, 1f);
        foreach (var d in new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(0, -3), new Vector2(0, 3), new Vector2(-2, -2), new Vector2(2, 2), new Vector2(-2, 2), new Vector2(2, -2) })
            GUI.Label(new Rect(r.x + d.x, r.y + d.y, r.width, r.height), s, St(size, o, a));
        GUI.Label(r, s, St(size, c, a));
    }

    // ================= clés (19/12/2026) : ramassage façon Subway Surfers =================
    // 0 → 0,18 s : la clé jaillit au centre (rebond) avec des rayons ; jusqu'à 0,95 s : « CLÉ ! 2/3 » ;
    // 0,95 → 1,25 s : elle file vers le panneau de droite ; 1,25 → 1,55 s : son segment de la barre se remplit.
    const float ClePop = .18f, CleTient = .95f, CleVol = 1.25f, CleRemplit = 1.55f;
    static readonly Vector2 CleIconePanneau = new Vector2(-24 - 380 + 12 + 39, 146 + 9 + 39);   // centre de l'icône du panneau (x depuis la droite)
    static float BackOut(float x) { x = Mathf.Clamp01(x); float c1 = 1.9f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }

    void IconeCle(Vector2 c, float taille, float a = 1f)
    {
        var tex = ToyIconeCle.Get();
        if (tex) { GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(c.x - taille / 2, c.y - taille / 2, taille, taille), tex, ScaleMode.ScaleToFit, true); GUI.color = Color.white; return; }
        // repli : clé papillon dessinée (anneau, tige, dents)
        var col = new Color(Gold.r, Gold.g, Gold.b, a); var o = new Color(.06f, .04f, .14f, a); float s = taille / 100f;
        Box(new Rect(c.x - 40 * s, c.y - 30 * s, 36 * s, 36 * s), col, 18 * s, o, 4 * s);
        Box(new Rect(c.x - 40 * s, c.y - 4 * s, 36 * s, 36 * s), col, 18 * s, o, 4 * s);
        Box(new Rect(c.x - 8 * s, c.y - 6 * s, 50 * s, 12 * s), col, 6 * s, o, 3 * s);
        Box(new Rect(c.x + 28 * s, c.y + 4 * s, 10 * s, 16 * s), col, 3 * s, o, 3 * s);
    }

    void DrawCles(float W, string salle, int got, int total)
    {
        float since = ToyKey.DerniereSalle == salle ? Time.time - ToyKey.DerniereT : 99f;
        bool arrive = since >= CleVol - .05f && since < CleRemplit + .25f;             // la clé vient d'arriver : le panneau rebondit
        int affiches = since < CleVol ? Mathf.Max(0, got - 1) : got;                    // le segment de la nouvelle clé attend son arrivée
        float pump = arrive ? 1f + .12f * Mathf.Sin(Mathf.Clamp01((since - CleVol + .05f) / .55f) * Mathf.PI) : 1f;
        var kr = new Rect(W - 24 - 380, 146, 380, 96);
        var m0 = GUI.matrix; pump = Mathf.Max(pump, 0.01f); GUIUtility.ScaleAroundPivot(new Vector2(pump, pump), new Vector2(kr.xMax, kr.center.y));
        bool complet = affiches >= total;                                               // vert seulement quand la dernière clé est arrivée
        Card(kr, complet ? Teal : Gold, 34);

        // pastille de l'icône (cercle doré qui respire tant qu'il reste des clés)
        var ic = new Vector2(kr.x + 12 + 39, kr.y + 9 + 39);
        float resp = complet ? 0f : 2f * Mathf.Sin(Time.time * 3f);
        Box(new Rect(ic.x - 39 - resp, ic.y - 39 - resp, 78 + 2 * resp, 78 + 2 * resp), new Color(.05f, .03f, .12f, .9f), 39 + resp, complet ? Teal : Gold, 4);
        if (arrive) Box(new Rect(ic.x - 39, ic.y - 39, 78, 78), new Color(1, 1, 1, .6f * (1f - Mathf.Clamp01((since - CleVol) / .4f))), 39, Color.clear, 0);
        IconeCle(ic, 70);

        // titre + reste
        float tx = kr.x + 104, tw = kr.xMax - 20 - tx;
        Txt(new Rect(tx, kr.y + 8, tw, 30), "CLÉS", 22, new Color(1f, .9f, .6f), TextAnchor.MiddleLeft);
        int reste = total - affiches;
        string droite = affiches >= total ? "COMPLET !" : reste == 1 ? "PLUS QU'UNE !" : "ENCORE " + reste;
        Txt(new Rect(tx, kr.y + 8, tw, 30), droite, 20, affiches >= total ? Teal : reste == 1 ? Orange : Color.white, TextAnchor.MiddleRight);

        // barre à segments (un par clé de la pièce)
        float bx = tx, by = kr.y + 48, bw = tw, bh = 30, gap = 7, sw = (bw - gap * (total - 1)) / total;
        Box(new Rect(bx - 4, by - 4, bw + 8, bh + 8), new Color(.05f, .03f, .12f, .95f), (bh + 8) / 2, Color.clear, 0);
        for (int i = 0; i < total; i++)
        {
            var r = new Rect(bx + i * (sw + gap), by, sw, bh);
            Box(r, new Color(Dim.r, Dim.g, Dim.b, .9f), bh / 2, Color.clear, 0);
            float f = i < affiches ? 1f : 0f;
            bool neuf = i == got - 1 && since >= CleVol && since < CleRemplit + .3f;
            if (neuf) f = Mathf.SmoothStep(0, 1, (since - CleVol) / (CleRemplit - CleVol));
            if (f <= 0f) { Txt(r, (i + 1).ToString(), 16, new Color(.7f, .68f, .88f, .6f)); continue; }
            var fr = new Rect(r.x, r.y, Mathf.Max(bh, r.width * f), r.height);
            Color fc = affiches >= total && !neuf ? Color.Lerp(Teal, new Color(.5f, 1f, .9f), .5f + .5f * Mathf.Sin(Time.time * 5f + i)) : Gold;
            Box(fr, fc, bh / 2, Color.clear, 0);
            Box(new Rect(fr.x + 6, fr.y + 4, fr.width - 12, 7), new Color(1, 1, 1, .45f), 3.5f, Color.clear, 0);   // reflet
            if (neuf) Box(r, new Color(1, 1, 1, .7f * (1f - Mathf.Clamp01((since - CleVol) / .5f))), bh / 2, Color.clear, 0);   // éclair
        }
        GUI.matrix = m0;
    }

    void DrawRamassage(float W)
    {
        float s = Time.time - ToyKey.DerniereT;
        if (s < 0f || s >= CleVol) return;
        int got = ToyKey.DernierGot, total = ToyKey.DernierTotal;
        var centre = new Vector2(W / 2, 360);
        var cible = new Vector2(W + CleIconePanneau.x, CleIconePanneau.y);
        float vol = Mathf.Clamp01((s - CleTient) / (CleVol - CleTient)), ve = vol * vol;   // départ lent, arrivée rapide
        var pos = Vector2.Lerp(centre, cible, ve) + Vector2.up * -120f * Mathf.Sin(vol * Mathf.PI);   // petite courbe
        float taille = Mathf.Lerp(190f * BackOut(s / ClePop), 70f, ve);
        float aTxt = 1f - Mathf.Clamp01((s - CleTient + .1f) / .2f);

        // rayons qui tournent derrière la clé
        if (vol < 1f)
        {
            var m0 = GUI.matrix; float aR = (1f - vol) * Mathf.Clamp01(s / ClePop);
            for (int i = 0; i < 12; i++)
            {
                GUI.matrix = m0; GUIUtility.RotateAroundPivot(i * 30f + Time.time * 40f, pos);
                float L = taille * (i % 2 == 0 ? 1.05f : .8f);
                Box(new Rect(pos.x - 9, pos.y - L, 18, L - taille * .3f), new Color(Gold.r, Gold.g, Gold.b, .35f * aR), 9, Color.clear, 0);
            }
            GUI.matrix = m0;
            Box(new Rect(pos.x - taille * .55f, pos.y - taille * .55f, taille * 1.1f, taille * 1.1f), new Color(1f, .9f, .5f, .25f * aR), taille * .55f, Color.clear, 0);
        }
        IconeCle(pos, taille);

        if (aTxt > 0f)
        {
            float pk = BackOut((s - .06f) / .22f);
            var m1 = GUI.matrix; pk = Mathf.Max(pk, 0.01f); GUIUtility.ScaleAroundPivot(new Vector2(pk, pk), new Vector2(W / 2, 520));
            Box(new Rect(W / 2 - 330, 470, 660, 126), new Color(.06f, .04f, .14f, .72f * aTxt), 40, new Color(Gold.r, Gold.g, Gold.b, .8f * aTxt), 4);   // bandeau lisible sur les murs clairs
            Outlined(new Rect(W / 2 - 400, 470, 800, 80), "CLÉ !  " + got + " / " + total, 64, new Color(Gold.r, Gold.g, Gold.b, aTxt));
            string sous = got >= total ? "TOUTES LES CLÉS DE LA PIÈCE !" : total - got == 1 ? "PLUS QU'UNE À TROUVER !" : "ENCORE " + (total - got) + " À TROUVER";
            Outlined(new Rect(W / 2 - 400, 545, 800, 44), sous, 28, new Color(1, 1, 1, aTxt));
            GUI.matrix = m1;
        }
    }

    static readonly Color Orange = new Color(1f, .55f, .12f);
    void DrawBoss(IBossBarre b, float W)
    {
        float since = Time.time - b.DernierCoup;
        float shake = since < .35f ? Mathf.Sin(since * 70f) * (1f - since / .35f) * 8f : 0f;
        float bw = b.NomBarre.Length > 12 ? 960 : 760, bx = W / 2 - bw / 2 + shake, by = 156;
        Color acc = b.Vaincu ? Dim : b.EnRepos ? Teal : Red;
        var r = new Rect(bx, by, bw, 84); Card(r, acc, 30);
        // nom à gauche, état à droite
        Outlined(new Rect(r.x + 26, r.y + 6, 480, 34), b.NomBarre, 26, Gold, TextAnchor.MiddleLeft);
        string etat; Color ec;
        if (b.Vaincu) { etat = "K.O. !"; ec = Gold; }
        else if (b.EnRepos) { etat = b.TexteRepos; ec = new Color(.55f, 1f, .9f, .75f + .25f * Mathf.Sin(Time.time * 8f)); }
        else { etat = b.MotRepos + " DANS " + Mathf.CeilToInt(b.AvantRepos) + " s"; ec = new Color(.82f, .78f, 1f); }
        float soin = Time.time - b.DernierSoin;                                          // le boss regagne 1 PV (toutes les 45 s)
        if (soin < 1.6f && !b.Vaincu) { etat = "SE SOIGNE ! +1"; ec = new Color(.5f, 1f, .55f, .7f + .3f * Mathf.Sin(Time.time * 14f)); }
        Txt(new Rect(r.x + 26, r.y + 6, bw - 52, 34), etat, 19, ec, TextAnchor.MiddleRight);
        // jauge
        float gx = r.x + 24, gw = bw - 48, gy = r.y + 46, gh = 24;
        Box(new Rect(gx, gy, gw, gh), new Color(.05f, .03f, .12f, .95f), gh / 2, new Color(.05f, .03f, .12f), 3);
        float fg = b.PvFantome, fl = b.PvLisse;
        if (fg > fl) Box(new Rect(gx + 3, gy + 3, Mathf.Max(gh - 6, (gw - 6) * fg), gh - 6), new Color(1f, .95f, .8f, .9f), (gh - 6) / 2, Color.clear, 0);
        if (fl > 0f)
        {
            Color hc = since < .15f ? Color.white : Color.Lerp(Orange, Red, 1f - fl);
            if (soin < 1.6f) hc = Color.Lerp(new Color(.45f, 1f, .5f), hc, Mathf.Clamp01((soin - 0.8f) / 0.8f));
            Box(new Rect(gx + 3, gy + 3, Mathf.Max(gh - 6, (gw - 6) * fl), gh - 6), hc, (gh - 6) / 2, Color.clear, 0);
            Box(new Rect(gx + 10, gy + 5, Mathf.Max(4, (gw - 6) * fl - 16), 4), new Color(1, 1, 1, .45f), 2, Color.clear, 0);
        }
        for (int i = 1; i < b.PvMax; i++)                                             // crans : un par PV
        { float cx = gx + 3 + (gw - 6) * i / (float)b.PvMax; Box(new Rect(cx - 1.5f, gy + 4, 3, gh - 8), new Color(.05f, .03f, .12f, .75f), 1, Color.clear, 0); }
        // repos : la part de repos restante court sous la jauge
        if (b.EnRepos) Box(new Rect(gx, gy + gh + 4, gw * b.Repos01, 5), Teal, 2.5f, Color.clear, 0);
    }

    void OnGUI()
    {
        if (Proto25DPlayer.All.Count == 0) { Active = false; return; }
        if (ToyPartyManager.MasquerHud) return;   // écran titre ou pause ouverts : le menu prend tout l'écran
        if (ToyDemo.Overlay) return;               // tuto : écran d'accueil ou de fin
        bool tuto = ToyDemo.Active;
        Active = true;
        if (ToyBoss.CinematicPlaying || (ToyIntroPartie.EnCours && !ToyIntroPartie.Decompte)) return;   // cinématique de boss, chargement, survol : pas de HUD
        var scr = ToyScreens.Current;                                        // écrans plein cadre (titre, fin, scores) : pas de HUD
        if (scr == ToyScreens.Screen.Titre || scr == ToyScreens.Screen.Persos || scr == ToyScreens.Screen.Fin || scr == ToyScreens.Screen.Nom || scr == ToyScreens.Screen.Scores) return;
        scale = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float W = Screen.width / scale;
        float lead = LeadX(); int room = RoomOf(lead);
        var pm = ToyPartyManager.Instance;
        bool versus = pm && pm.mode == ToyPartyManager.Mode.OutVersus;
        float rest = Mathf.Max(0, totalSeconds - t);
        bool urgent = rest < 60f;
        float beat = 1f + (urgent ? .06f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 0f) + .16f * ToyPanique.Battement;   // coup de panique : le chrono bat
        bool panique = ToyPanique.Battement > .35f;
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
            var jt = new Rect(r.x + 22, r.yMax - 22, 48, 26); Box(jt, pc, 13, new Color(.05f, .03f, .12f), 3); Txt(jt, "J" + (p.playerIndex + 1), 18, Color.white);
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
        Card(tr, urgent || panique ? Red : Gold, 38);
        Outlined(new Rect(tr.x, tr.y + 8, tr.width, 66), tuto ? "--:--" : string.Format("{0:00}:{1:00}", (int)(rest / 60), (int)(rest % 60)), 68, tuto ? new Color(.73f, .7f, .82f) : urgent || panique ? Red : Color.white);
        if (!tuto) {   // jauge de la nuit : elle se vide vers la gauche, le petit soleil (l'aube) avance vers la droite
            float gx = tr.x + 36, gw = tr.width - 72, gy = tr.y + 78, f = Mathf.Clamp01(rest / totalSeconds);
            Box(new Rect(gx, gy, gw, 10), new Color(.05f, .03f, .12f, .85f), 5, Color.clear, 0);
            const int seg = 24;
            for (int i = 0; i < seg; i++) { float a = i / (float)seg; if (a >= f) break; Box(new Rect(gx + 2 + a * (gw - 4), gy + 2, (gw - 4) / seg - 1, 6), Color.Lerp(Red, Teal, a), 3, Color.clear, 0); }
            Outlined(new Rect(gx + f * gw - 14, gy - 10, 28, 28), "☀", 22, Gold);
        }
        string mode = pm ? pm.ModeName : "";
        Txt(new Rect(tr.x, tr.y + (tuto ? 84 : 92), tr.width, 26), tuto ? "CHRONO EN PAUSE  ·  TUTO" : mode.Length > 0 ? "AVANT L'AUBE  ·  " + mode : "AVANT L'AUBE", 19, new Color(.82f, .78f, 1f));
        GUI.matrix = tm;

        // ---- niveau (haut droite)
        var nr = new Rect(W - 520, 18, 496, 112); Card(nr, Teal, 36);
        var tag = new Rect(nr.x + 24, nr.y + 20, tuto ? 230 : 150, 34); Box(tag, Teal, 17, Color.clear, 0); Txt(tag, tuto ? "NIVEAU 1 · TUTO" : "NIVEAU " + (room + 1), 20, new Color(.05f, .12f, .15f));
        Outlined(new Rect(nr.x + 20, nr.y + 46, nr.width - 40, 62), RoomName[room], room == 2 ? 36 : 50, Color.white, TextAnchor.MiddleRight);

        // ---- clés de la pièce : panneau façon Subway Surfers (icône + barre à segments + « reste n »)
        if (ToyKey.Count.TryGetValue(RoomName[room], out var k) && k.total > 0) DrawCles(W, RoomName[room], k.got, k.total);

        // ---- barre de vie du boss (sous le compte à rebours) : nom, PV, part perdue qui s'efface, état (repos = vulnérable)
        IBossBarre boss = ToyBoss.Barre; if (boss == null) boss = ToyAspirateurBoss.Barre;
        if (boss != null) DrawBoss(boss, W);
        DrawRamassage(W);

        // ---- progression de la maison (bas centre) ; dans le tuto, la barre de dialogue prend sa place
        if (tuto) { GUI.matrix = m; return; }
        float bw = 900, bx = W / 2 - bw / 2, by = 1080 - 96;
        Card(new Rect(bx, by, bw, 78), Gold, 36);
        int n = RoomName.Length; float x0 = bx + 70, x1 = bx + bw - 70, ly = by + 30;
        float prog = room + Mathf.Clamp01((lead - RoomX[room]) / Mathf.Max(0.1f, RoomX[room + 1] - RoomX[room]));
        Box(new Rect(x0, ly - 6, x1 - x0, 12), new Color(.05f, .03f, .12f, .9f), 6, Color.clear, 0);
        float fx = Mathf.Lerp(x0, x1, Mathf.Clamp01(prog / (n - 1)));
        Box(new Rect(x0, ly - 6, Mathf.Max(12, fx - x0), 12), Gold, 6, Color.clear, 0);
        Box(new Rect(x0 + 4, ly - 4, Mathf.Max(6, fx - x0 - 8), 3), new Color(1, 1, 1, .5f), 2, Color.clear, 0);
        for (int i = 0; i < n; i++)
        {
            float nx = Mathf.Lerp(x0, x1, i / (float)(n - 1)); bool done = i < room, cur = i == room;
            float sz = cur ? 28 + 3 * Mathf.Sin(Time.time * 4f) : 20;
            if (cur) Box(new Rect(nx - sz / 2 - 6, ly - sz / 2 - 6, sz + 12, sz + 12), new Color(Teal.r, Teal.g, Teal.b, .3f), sz / 2 + 6, Color.clear, 0);
            Box(new Rect(nx - sz / 2, ly - sz / 2, sz, sz), cur ? Teal : done ? Gold : Dim, sz / 2, new Color(.05f, .03f, .12f), 3);
            Txt(new Rect(nx - 70, ly + 16, 140, 24), RoomShort[i], cur ? 19 : 15, cur ? Color.white : new Color(.7f, .68f, .88f, .85f));
        }
        float bobT = Mathf.Sin(Time.time * 5f) * 4f;
        var tok = new Rect(Mathf.Clamp(fx, x0, x1) - 26, ly - 78 + bobT, 52, 52); Face(tok, Proto25DPlayer.All[0], 4);
        Txt(new Rect(tok.x, tok.yMax - 6, tok.width, 20), "▼", 18, Color.white);

        // ---- autocollant « VITE !! » quand le temps ou les vies s'épuisent
        if ((urgent || lowLife) && ToyFilRemontage.Actifs.Count == 0 && !ToyPanique.MessageVisible)   // caché pendant le message du fil de remontage
        {
            var sr = new Rect(W / 2 - 150, 240, 300, 90); var sm = GUI.matrix;
            GUIUtility.RotateAroundPivot(-6f + 2f * Mathf.Sin(Time.time * 8f), sr.center); GUIUtility.ScaleAroundPivot(Vector2.one * (1f + .06f * Mathf.Abs(Mathf.Sin(Time.time * 6f))), sr.center);
            Box(new Rect(sr.x + 4, sr.y + 7, sr.width, sr.height), new Color(0, 0, 0, .4f), 40, Color.clear, 0);
            Box(sr, new Color(1f, .3f, .62f), 40, Color.white, 6);
            Outlined(sr, "VITE !!", 64, Color.white);
            GUI.matrix = sm;
        }

        GUI.matrix = m;
    }
}
