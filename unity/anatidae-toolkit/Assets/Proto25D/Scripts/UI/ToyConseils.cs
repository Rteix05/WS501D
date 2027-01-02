/*
 ToyConseils — petits messages de conseil en jeu (18/12/2026).

 1. CONSEILS DE PARCOURS : quand un jouet entre dans une zone (X Blender le long de la maison + hauteur au-dessus du
    sol de la pièce), une bulle « CONSEIL » apparaît en bas de l'écran, une seule fois par partie. Surtout aux
    endroits où il faut faire DEMI-TOUR (les boucles forcées du rez-de-chaussée : on monte vers la droite, on revient
    vers la gauche par une étagère, un grappin, puis on repart à droite tout en haut jusqu'à la sortie).
 2. CONSEILS DE BOSS : à la sortie de Ginger et de l'aspirateur-robot (fin de leur cinématique), une carte explique
    comment les battre ; puis un rappel la première fois qu'ils se mettent au repos / en recharge.

 Rien en démo, dans le tuto, au lobby ni pendant une cinématique. La liste est dans Conseils (facile à compléter).
 Coordonnées : X Blender (Unity x = −X) ; hauteur mesurée depuis le sol de la zone (sol).
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(80)]
public class ToyConseils : MonoBehaviour
{
    struct Zone
    {
        public string id, titre, texte, fleche; public float x0, x1, sol, h0, h1;
        public Zone(string id, float x0, float x1, float sol, float h0, float h1, string titre, string texte, string fleche = null)
        { this.id = id; this.x0 = x0; this.x1 = x1; this.sol = sol; this.h0 = h0; this.h1 = h1; this.titre = titre; this.texte = texte; this.fleche = fleche; }
    }

    const float RDC = -2.60f;     // sol du rez-de-chaussée (Unity y)
    static readonly Zone[] Conseils =
    {
        // ---- couloir de l'étage / escalier
        new Zone("escalier", 12.2f, 13.2f, 0f, -0.3f, 0.6f, "L'ESCALIER", "Laisse-toi glisser : les flèches jaunes te propulsent jusqu'en bas !"),
        // ---- couloir du bas (boucle forcée)
        new Zone("ci_porte", 26.6f, 29.0f, RDC, -0.1f, 0.7f, "LA PORTE EST FERMÉE", "Sa poignée s'attrape par le haut. Remonte l'escalier de cartons, vers la gauche !", "◀"),
        new Zone("ci_demitour", 24.3f, 25.3f, RDC, 1.25f, 1.65f, "DEMI-TOUR !", "Saute sur l'étagère à chapeaux au-dessus de toi et file vers la GAUCHE.", "◀"),
        new Zone("ci_grappin", 18.3f, 19.6f, RDC, 1.6f, 1.95f, "GRAPPIN !", "Accroche la lampe suspendue (B2), puis repars à DROITE sur la cimaise.", "▶"),
        new Zone("ci_lanterne", 26.6f, 27.5f, RDC, 2.1f, 2.4f, "LA LANTERNE", "Grappin sur la lanterne, puis descends sur l'armoire et tire la poignée de la porte.", "▶"),
        // ---- cuisine (boucle forcée)
        new Zone("cu_grillepain", 35.0f, 35.75f, RDC, 0.85f, 1.25f, "LE GRILLE-PAIN", "Monte dessus : il t'envoie de l'autre côté des plaques chaudes !", "▶"),
        new Zone("cu_demitour", 40.7f, 41.6f, RDC, 1.05f, 1.5f, "DEMI-TOUR !", "Grimpe sur l'étagère basse et repars vers la GAUCHE, jusqu'à la poêle.", "◀"),
        new Zone("cu_poele", 36.4f, 37.2f, RDC, 1.45f, 1.75f, "GRAPPIN !", "Accroche la poêle (B2) pour monter sur l'étagère du haut, puis file à DROITE.", "▶"),
        new Zone("cu_barriere", 42.3f, 43.5f, RDC, -0.1f, 0.6f, "LA BARRIÈRE EST FERMÉE", "Son loquet s'ouvre d'en haut, depuis le dessus du frigo. Passe par les étagères !", "◀"),
        // ---- salon (boucle forcée)
        new Zone("sa_coussins", 47.5f, 49.5f, RDC, 0.75f, 1.0f, "ATTENTION", "Les coussins du canapé bougent sous tes pieds : ne traîne pas dessus !"),
        new Zone("sa_demitour", 55.6f, 56.1f, RDC, 1.65f, 2.05f, "DEMI-TOUR !", "Saute sur l'étagère à plantes et repars vers la GAUCHE.", "◀"),
        new Zone("sa_rotin", 47.6f, 48.6f, RDC, 1.95f, 2.25f, "GRAPPIN !", "Accroche la suspension en rotin (B2), puis file à DROITE sur la poutre.", "▶"),
        new Zone("sa_porte", 57.6f, 59.5f, RDC, -0.1f, 0.6f, "LA PORTE-FENÊTRE EST FERMÉE", "Sa poignée s'attrape par le haut, depuis l'étagère juste à côté.", "◀"),
    };

    static ToyConseils inst;
    readonly HashSet<string> vus = new HashSet<string>();
    readonly List<(string titre, string texte, string fleche, bool boss)> file = new List<(string, string, string, bool)>();
    string titre, texte, fleche; bool boss; float t = -1f, duree;
    bool gingerVu, gingerReposVu, aspiVu, aspiReposVu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyConseils").AddComponent<ToyConseils>();
        DontDestroyOnLoad(inst.gameObject);
        ToyBoss.ResetAllEvent += Oublier;
    }

    /// Un conseil est affiché en bas au centre (les textes du récit se mettent au-dessus).
    public static bool Visible => inst && inst.t >= 0f && !ToyPartyManager.MasquerHud;
    /// Nouvelle partie (ou partie recommencée) : les conseils peuvent revenir.
    public static void Oublier()
    {
        if (!inst) return;
        inst.vus.Clear(); inst.file.Clear(); inst.t = -1f;
        inst.gingerVu = inst.gingerReposVu = inst.aspiVu = inst.aspiReposVu = false;
    }

    static bool Pause => !ToyScreens.InGame || ToyScreens.InLobby || ToyDemo.Active || ToyBoss.CinematicPlaying || ToyIntroPartie.EnCours || ToyRoomTransition.Playing || ToyEcransDefaite.Actif;

    void Update()
    {
        if (ToyScreens.InLobby) { if (vus.Count > 0 || gingerVu || aspiVu) Oublier(); return; }
        if (Pause) return;

        // ---- boss
        foreach (var b in ToyBoss.All)
        {
            if (!b || b.kind != ToyBoss.Kind.Chat || !b.combat) continue;
            if (b.EnJeu && !gingerVu) { gingerVu = true; Boss("GINGER", "SAUTE-LUI SUR LA TÊTE pour le blesser, ou GLISSE-LUI DESSUS PAR DERRIÈRE (bas en courant). Quand il fait sa toilette, la glissade marche de tous les côtés. Il regagne 1 PV toutes les 45 s : enchaîne ! Et ne reste jamais immobile près de lui."); }
            if (b.EnRepos && !gingerReposVu) { gingerReposVu = true; Ajouter("IL SE REPOSE !", "Vite, GLISSE ou SAUTE sur Ginger : chaque coup lui enlève 1 PV.", null, false, true); }
        }
        if (ToyAspirateurBoss.EnJeu && !aspiVu)
        { aspiVu = true; Boss("ASPIRO", "Son point faible : le GROS BOUTON JAUNE sur le dessus. SAUTE DESSUS, ou GLISSE-LUI DANS LE DOS (bas en courant). En recharge, la glissade marche de tous les côtés. Quand il tremble, il attaque : fuis son aspiration, saute sa charge, et méfie-toi du geyser sous toi. Il regagne 1 PV toutes les 45 s."); }
        if (ToyAspirateurBoss.EnRechargeStatic && !aspiReposVu) { aspiReposVu = true; Ajouter("IL RECHARGE !", "Vite : SAUTE SUR SON BOUTON ou GLISSE sur lui, chaque coup lui enlève 1 PV.", null, false, true); }

        // ---- zones
        var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            Vector3 q = p.transform.position; float X = -q.x;
            foreach (var z in Conseils)
            {
                if (vus.Contains(z.id) || X < z.x0 || X > z.x1) continue;
                float h = q.y - z.sol; if (h < z.h0 || h > z.h1) continue;
                vus.Add(z.id); Ajouter(z.titre, z.texte, z.fleche, false);
            }
        }
    }

    static bool GingerAuRepos() { foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat && b.EnRepos) return true; return false; }

    void Boss(string nom, string comment) => Ajouter("COMMENT BATTRE " + nom, comment, null, true);

    void Ajouter(string ti, string tx, string fl, bool estBoss, bool prioritaire = false)
    {
        var c = (ti, tx, fl, estBoss);
        if (prioritaire || estBoss) { if (t >= 0f && !boss) t = Mathf.Max(t, duree - 0.3f); file.Insert(0, c); }   // le conseil courant s'efface
        else file.Add(c);
    }

    void LateUpdate()
    {
        if (Pause) return;
        if (t >= 0f) { t += Time.deltaTime; if (t >= duree) t = -1f; }
        if (t < 0f && file.Count > 0)
        {
            var c = file[0]; file.RemoveAt(0);
            if (c.titre == "IL SE REPOSE !" && !GingerAuRepos()) return;              // rappel périmé (le repos est fini, ou K.O.)
            if (c.titre == "IL RECHARGE !" && !ToyAspirateurBoss.EnRechargeStatic) return;
            titre = c.titre; texte = c.texte; fleche = c.fleche; boss = c.boss; t = 0f;
            duree = boss ? 9f : 5.5f;
        }
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fArchivo;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static readonly Color Ink = new Color(.08f, .06f, .12f), Cream = new Color(1f, .97f, .92f), Gold = new Color(1f, .8f, .2f),
        Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .3f, .38f);

    GUIStyle St(Font f, int size, Color c, TextAnchor a, bool wrap)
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
    static void Box(Rect r, Color c, float rad, Color edge = default, float bw = 0f)
    {
        c *= GUI.color; edge *= GUI.color;                                   // DrawTexture avec couleur ignore GUI.color : on applique le fondu ici
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
        if (bw > 0f) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), new Vector4(rad, rad, rad, rad));
    }
    static float Back(float x) { x = Mathf.Clamp01(x); float c = 1.7f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3) + c * Mathf.Pow(x - 1f, 2); }

    void OnGUI()
    {
        if (t < 0f || Pause || ToyPartyManager.MasquerHud) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); }
        GUI.depth = -50;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;
        float a = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((duree - t) / 0.35f), e = Back(t * 3.2f);
        Color acc = boss ? Red : Gold;
        float w = boss ? 1040 : 900, h = boss ? 200 : 140;
        var r = new Rect(W / 2 - w / 2, (boss ? 752 : 806) + (1f - e) * 60f, w, h);
        GUI.color = new Color(1, 1, 1, a);
        Box(new Rect(r.x, r.y + 8, r.width, r.height), new Color(0, 0, 0, .35f), 26);
        Box(r, new Color(.11f, .08f, .22f, .94f), 26, acc, 4);
        // pastille
        var chip = new Rect(r.x + 24, r.y - 20, boss ? 120 : 150, 40);
        Box(chip, acc, 20, Ink, 3);
        GUI.Label(chip, boss ? "BOSS" : "CONSEIL", St(fBungee, 20, Ink, TextAnchor.MiddleCenter, false));
        // flèche (sens du demi-tour)
        float tx0 = r.x + 30, tw = r.width - 60;
        if (!string.IsNullOrEmpty(fleche))
        {
            var fr = new Rect(r.xMax - 118, r.y + (r.height - 84) / 2, 84, 84);
            float wig = Mathf.Sin(Time.time * 8f) * 8f * (fleche == "◀" ? -1f : 1f);
            Box(new Rect(fr.x + wig, fr.y, fr.width, fr.height), acc, 42, Ink, 4);
            GUI.Label(new Rect(fr.x + wig, fr.y - 2, fr.width, fr.height), fleche, St(null, 44, Ink, TextAnchor.MiddleCenter, false));
            tw -= 110;
        }
        GUI.Label(new Rect(tx0, r.y + 22, tw, 44), titre, St(fBungee, boss ? 34 : 32, acc, TextAnchor.MiddleLeft, false));
        GUI.Label(new Rect(tx0, r.y + 70, tw, h - 84), texte, St(fArchivo, boss ? 25 : 25, Cream, TextAnchor.UpperLeft, true));
        // temps restant
        Box(new Rect(r.x + 26, r.yMax - 12, (r.width - 52) * (1f - t / duree), 5), new Color(acc.r, acc.g, acc.b, .7f), 2.5f);
        GUI.color = Color.white; GUI.matrix = m0;
    }
}
