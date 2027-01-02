/*
 Interface du jeu : vies du joueur, compte à rebours « avant l'aube », pièce en cours, clés de la pièce, barre de boss.
 Dessinée en IMGUI à l'échelle 1920×1080 (aucune scène ni prefab à régler).

 31/12/2026 : rework « inspiré de Crash » (maquette validée par Rafael, outils dans ToyHudKit) :
 - plus de panneaux : un gros picto + un gros chiffre cerné d'encre, posés sur le jeu ;
 - clés en haut à gauche, chrono + jauge de la nuit au centre (toujours visible), tête du jouet + cœurs à droite ;
 - chaque compteur entre en glissant quand il change (clé ramassée, coup reçu, nouvelle pièce), saute, puis ressort après 3 s ;
   les cœurs restent toujours affichés (02/01/2027), et tout reste affiché pendant les 30 dernières secondes ;
 - nom de la pièce en bas à gauche pendant 3 s à l'entrée, avec les pastilles du chapitre ;
 - « VITE !! » en onomatopée qui bat chaque seconde (TIC / TAC, bord rouge qui pulse).
*/
using UnityEngine;
using static ToyHudKit;

public class ToyHud : MonoBehaviour
{
    public static bool Active;
    [Tooltip("Durée du compte à rebours « avant l'aube » (secondes)")] public float totalSeconds = 300f;

    // chapitre 2 (29/12/2026) : la rue, puis les 3 niveaux des égouts et le repaire du boss (indices 6 à 10)
    static readonly string[] RoomName = { "LA CHAMBRE", "LE COULOIR", "LE COULOIR D'EN BAS", "LA CUISINE", "LE SALON", "LE JARDIN",
        "LA RUE", "LE COLLECTEUR", "LA STATION DE POMPAGE", "L'ATELIER DE RAZOR", "LA DÉCHARGE", "LA GRANDE CITERNE", "LE RING DE BRUISER",
        "LE TERRITOIRE DU RAT KING", "LE REPAIRE" };   // 01/01/2027 : égouts en 3 zones (RAZOR, BRUISER, RAT KING)
    static readonly string[] RoomShort = { "CHAMBRE", "COULOIR", "EN BAS", "CUISINE", "SALON", "JARDIN", "RUE", "COLLECTEUR", "POMPES", "ATELIER", "DÉCHARGE", "CITERNE", "RING", "TERRITOIRE", "REPAIRE" };
    static readonly float[] RoomX = { 0f, 7.8f, 12.3f, 29f, 43.5f, 59.6f, 75.5f, 99.5f, 117.5f, 134f, 144f, 160f, 174f, 186f, 216f, 232f };
    /// Pièces où l'on affronte un boss (couronne sur la frise).
    public static readonly int[] PiecesBoss = { 3, 4, 9, 12, 14 };
    public static int NbPieces => RoomName.Length;   // début de chaque pièce (X Blender), puis fin
    const int Chap2 = 6;                                                                  // première pièce du chapitre 2
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(1f, .55f, .1f), new Color(.2f, .78f, .4f) };

    Texture2D[] heads; float t; float scale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<ToyHud>() != null) return;
        var h = new GameObject("ToyHud").AddComponent<ToyHud>(); DontDestroyOnLoad(h.gameObject);              // survit au rechargement (recommencer, game over)
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (h && m == UnityEngine.SceneManagement.LoadSceneMode.Single) { h.t = 0; h.lastHp.Clear(); h.hitAt.Clear(); h.lastRoom = -1; } };
    }

    /// Secondes restantes avant l'aube (fin de partie, score). Le temps ne passe qu'en jeu, et pas dans la démo.
    public static float Remaining = 300f;
    public static ToyHud Instance { get; private set; }
    void Awake() { Instance = this; }
    void Update() { ToyIconeCle.Preparer(); if (ToyScreens.InGame && !ToyDemo.Active && !ToyBoss.CinematicPlaying && !ToyIntroPartie.EnCours && !ToyFinChapitre.Visible && !ToyEcransDefaite.Actif) t += Time.deltaTime; Remaining = Mathf.Max(0, totalSeconds - t); }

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
        if (!heads[i]) heads[i] = Resources.Load<Texture2D>("UI/Tetes/Tete_" + i);          // portraits nets (31/12), repli : anciens
        if (!heads[i]) heads[i] = Resources.Load<Texture2D>("UI/Head_" + i);
        float rad = r.width / 2, b = Mathf.Max(border, r.width * .05f);
        Box(new Rect(r.x, r.y + 7, r.width, r.height), Ink, rad);                         // tranche
        Box(r, Ink, rad);
        var ring = new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b);
        float rr = ring.width / 2;
        GUI.DrawTexture(ring, Grad(Color.Lerp(PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)], Color.white, .35f) * GUI.color, PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)] * GUI.color), ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, new Vector4(rr, rr, rr, rr));
        if (!heads[i]) { Texte(r, "J" + (p.playerIndex + 1), (int)(r.width * .35f), Cream, 5f); return; }
        GUI.DrawTexture(ring, heads[i], ScaleMode.ScaleAndCrop, true, 0, GUI.color, Vector4.zero, new Vector4(rr, rr, rr, rr));
        Box(new Rect(ring.x + rr * .45f, ring.y + 6, ring.width - rr * .9f, 6), new Color(1, 1, 1, .4f), 3f);   // reflet
    }

    float LeadX() { float m = float.MinValue; foreach (var p in Proto25DPlayer.All) m = Mathf.Max(m, -p.transform.position.x); return m; }
    /// Nom de la pièce à cette position (X Blender), pour les écrans de défaite.
    public static string PieceDe(float x) => RoomName[RoomOf(x)];
    /// Indice de la pièce (0–5 chapitre 1, 6–11 chapitre 2) à cette position (X Blender).
    public static int PieceIndex(float x) => RoomOf(x);
    /// Chapitre d'une pièce d'après son nom (1 ou 2 ; 1 si inconnue).
    public static int ChapitreDe(string piece) => System.Array.IndexOf(RoomName, piece) >= Chap2 ? 2 : 1;
    static int RoomOf(float x) { for (int i = RoomX.Length - 2; i > 0; i--) if (x >= RoomX[i]) return i; return 0; }

    // ================= état des compteurs (ils entrent quand ils changent, puis ressortent) =================
    readonly System.Collections.Generic.Dictionary<Proto25DPlayer, int> lastHp = new System.Collections.Generic.Dictionary<Proto25DPlayer, int>();
    readonly System.Collections.Generic.Dictionary<Proto25DPlayer, float> hitAt = new System.Collections.Generic.Dictionary<Proto25DPlayer, float>();
    int lastRoom = -1; float roomT = -99f, uneVieT = -99f;
    const float Tenue = 3f;                                                               // un compteur reste 3 s à l'écran

    /// 0 → 1 : entrée en glissant (0,25 s), tenue, puis sortie (0,3 s). « garde » = reste affiché.
    static float Vis(float depuis, bool garde = false)
    {
        if (garde) return Ease(Mathf.Max(depuis, .25f) / .25f);
        if (depuis < 0f) return 0f;
        if (depuis < .25f) return Ease(depuis / .25f);
        if (depuis < Tenue) return 1f;
        return 1f - Ease((depuis - Tenue) / .3f);
    }

    // ================= clés : façon Crash (la clé vole au compteur en haut à gauche, le chiffre saute) =================
    static readonly Vector2 CompteurCle = new Vector2(44 + 66, 26 + 66);                  // centre du picto du compteur
    static float CleTient(int got, int total) => got >= total ? .95f : .35f;              // la dernière clé de la pièce = gros moment
    static float CleVol(int got, int total) => CleTient(got, total) + .3f;

    void DrawCles(float W, string salle, int got, int total, bool garde)
    {
        float since = ToyKey.DerniereSalle == salle ? Time.time - ToyKey.DerniereT : 99f;
        float vol = CleVol(got, total);
        int affiches = since < vol ? Mathf.Max(0, got - 1) : got;                         // le chiffre attend l'arrivée de la clé
        float depuis = Mathf.Min(since, Time.time - roomT);
        float v = Vis(depuis, garde);
        if (v <= 0f) return;
        float x0 = -(1f - v) * 420f;
        var m = GUI.matrix; Dep(new Vector2(x0, 0));
        float arrive = since - vol;                                                       // la clé vient d'arriver : le chiffre saute
        float bump = arrive >= 0f && arrive < .35f ? 1f + .3f * Mathf.Sin(arrive / .35f * Mathf.PI) : 1f;
        if (arrive >= 0f && arrive < .5f)                                                 // éclat doré derrière le picto
            Box(new Rect(CompteurCle.x - 90, CompteurCle.y - 70, 300, 140), new Color(Gold.r, Gold.g, Gold.b, .45f * (1f - arrive / .5f)), 70f);
        Picto("key", CompteurCle, 132f * (arrive >= 0f && arrive < .3f ? bump * .9f + .1f : 1f), -20f);
        var nr = new Rect(CompteurCle.x + 62, CompteurCle.y - 66, 140, 132);
        var m2 = GUI.matrix; Rot(-4f, nr.center); Sca(bump, new Vector2(nr.x + 40, nr.center.y));
        Texte(new Rect(nr.x, nr.y, 90, nr.height), affiches.ToString(), 112, affiches >= total ? Teal : Gold, 12f, TextAnchor.MiddleCenter);
        Texte(new Rect(nr.x + 86, nr.y + 18, 120, nr.height), "/" + total, 58, Cream, 9f, TextAnchor.MiddleLeft);
        GUI.matrix = m2;
        if (affiches >= total && arrive >= 0f && arrive < 2.5f)
            Etiquette(new Rect(56, 196, 250, 30), "TOUTES LES CLÉS !", 16, Ink, Gold);
        GUI.matrix = m;
    }

    void DrawRamassage(float W)
    {
        float s = Time.time - ToyKey.DerniereT;
        int got = ToyKey.DernierGot, total = ToyKey.DernierTotal;
        float tient = CleTient(got, total), vol = CleVol(got, total);
        if (s < 0f || s >= vol) return;
        bool grosMoment = got >= total;
        var centre = new Vector2(W / 2, 400);
        float f = Mathf.Clamp01((s - tient) / (vol - tient)), fe = f * f;                // départ lent, arrivée rapide
        var pos = Vector2.Lerp(centre, CompteurCle, fe) + Vector2.up * -140f * Mathf.Sin(f * Mathf.PI);
        float taille = Mathf.Lerp((grosMoment ? 200f : 130f) * Back(s / .18f), 90f, fe);
        if (f < 1f)
        {
            var m0 = GUI.matrix; float aR = (1f - f) * Mathf.Clamp01(s / .18f);
            for (int i = 0; i < 12; i++)                                                  // rayons qui tournent derrière la clé
            {
                GUI.matrix = m0; Rot(i * 30f + Time.time * 40f, pos);
                float L = taille * (i % 2 == 0 ? 1.05f : .8f);
                Box(new Rect(pos.x - 9, pos.y - L, 18, L - taille * .3f), new Color(Gold.r, Gold.g, Gold.b, .4f * aR), 9f);
            }
            GUI.matrix = m0;
        }
        Picto("key", pos, taille, -12f + 20f * f);
        if (f <= 0f)
        {
            float pk = Back((s - .06f) / .22f);
            var m1 = GUI.matrix; Sca(pk, new Vector2(W / 2, 560));
            Texte(new Rect(W / 2 - 120, 520, 240, 50), "+250", 44, Gold, 8f);
            if (grosMoment)
            {
                var r = new Rect(W / 2 - 230, 580, 460, 100); var m2 = GUI.matrix; Rot(-3f, r.center);
                StickerOr(r, 26f);
                Texte(new Rect(r.x, r.y - 4, r.width, r.height), "CLÉ !  " + got + "/" + total, 60, Cream, 9f);
                GUI.matrix = m2;
            }
            GUI.matrix = m1;
        }
    }

    // ================= vies : tête du jouet + cœurs, en haut à droite =================
    void DrawVies(float W, Proto25DPlayer p, float y, bool versus, ToyPartyManager pm, bool garde, ref bool lowLife, float sc = 1f)
    {
        if (sc != 1f) { var m0 = GUI.matrix; Sca(sc, new Vector2(W - 44, y)); DrawVies(W, p, y, versus, pm, garde, ref lowLife, 1f); GUI.matrix = m0; return; }
        if (lastHp.TryGetValue(p, out var lh) && p.hp < lh) { hitAt[p] = Time.time; if (p.hp == 1) uneVieT = Time.time; }
        lastHp[p] = p.hp;
        float since = hitAt.TryGetValue(p, out var h0) ? Time.time - h0 : 99f;
        if (!versus && p.hp == 1) lowLife = true;
        float v = Vis(Mathf.Min(since, Time.time - roomT), true);                    // 02/01/2027 (Rafael) : la barre de vie reste toujours affichée
        if (v <= 0f) return;
        var m = GUI.matrix; Dep(new Vector2((1f - v) * 480f, 0));
        var head = new Rect(W - 44 - 136, y, 136, 136);
        float sh = since < .5f ? Mathf.Sin(since * 50f) * 10f * (1f - since / .5f) : 0f;   // la tête tremble quand on est touché
        var mh = GUI.matrix; Rot(6f + sh, head.center);
        if (since < .25f) Box(new Rect(head.x - 8, head.y - 8, head.width + 16, head.height + 16), new Color(1, 1, 1, .7f * (1f - since / .25f)), 76f);
        bool ko = ToyPartyManager.KoJusqua.TryGetValue(p, out float koFin);  // coop : K.O. en attendant le fil
        if (ko) GUI.color = new Color(.55f, .55f, .65f);
        Face(head, p, 6f);
        GUI.color = Color.white;
        GUI.matrix = mh;
        var tag = new Rect(head.x + 40, head.yMax - 18, 56, 32);
        bool plusieurs = Proto25DPlayer.All.Count > 1;                       // à plusieurs : étiquette à la couleur du joueur
        var pc = PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)];
        if (plusieurs) Sticker(tag, pc, Color.Lerp(pc, Color.black, .2f), 12f, 4f, 4f); else Sticker(tag, Cream, Hex("#F3E6CF"), 12f, 4f, 4f);
        GUI.Label(new Rect(tag.x, tag.y - 2, tag.width, tag.height), "J" + (p.playerIndex + 1), St(MonoF, 18, plusieurs ? Cream : Ink));

        if (ko)
        {
            float reste = Mathf.Max(0f, koFin - Time.time);
            var kr = new Rect(head.x - 300, y + 14, 280, 70); var mk = GUI.matrix; Rot(-4f, kr.center);
            Texte(kr, "K.O. !", 64, Red, 10f, TextAnchor.MiddleRight);
            GUI.matrix = mk;
            Texte(new Rect(head.x - 300, y + 80, 280, 34), "RETOUR DANS " + Mathf.CeilToInt(reste) + " S", 22, Cream, 5f, TextAnchor.MiddleRight);
        }
        else if (versus)
        {
            bool o = pm.IsOut(p);
            Texte(new Rect(head.x - 330, y + 20, 310, 96), o ? "OUT !" : "EN JEU", 60, o ? Red : Teal, 10f, TextAnchor.MiddleRight);
        }
        else
        {
            float[] rot = { -8f, 4f, 10f }, dy = { 4f, -4f, 4f };
            int n = Mathf.Max(1, p.maxHp);
            for (int i = 0; i < n; i++)
            {
                bool plein = i < p.hp;
                var c = new Vector2(head.x - 50 - (n - 1 - i) * 72, y + 68 + dy[i % 3]);
                float pulse = plein && p.hp == 1 ? 1f + .14f * Mathf.Abs(Mathf.Sin(Time.time * 7f)) : 1f;
                bool casse = !plein && i == p.hp && since < .6f;
                if (casse)                                                                // le cœur perdu éclate
                {
                    float k = since / .6f;
                    Picto("heart", c + Tremble(since, .6f, 8f), 84f * (1f + .3f * k), rot[i % 3] + 30f * k, 1f - k);
                    for (int e = 0; e < 5; e++)
                    {
                        float a = e * 72f * Mathf.Deg2Rad + .4f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (20f + 90f * k);
                        var sr = new Rect(c.x + d.x - 8, c.y + d.y - 8, 16, 16);
                        var ms = GUI.matrix; Rot(e * 40f + 300f * k, sr.center);
                        GUI.color = new Color(1, 1, 1, 1f - k); Box(sr, Red, 3f, Ink, 3f); GUI.color = Color.white;
                        GUI.matrix = ms;
                    }
                    Picto("heart0", c, 80f, rot[i % 3], k);
                }
                else Picto(plein ? "heart" : "heart0", c, 80f * pulse, rot[i % 3], plein ? 1f : .9f);
            }
        }
        GUI.matrix = m;
    }

    // ================= à plusieurs : pastille J1 / J2 au-dessus de chaque jouet (31/12/2026) =================
    void DrawPastillesJoueurs()
    {
        var cam = Camera.main; if (!cam) return;
        float k = UnityEngine.Screen.height / 1080f;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || !p.gameObject.activeInHierarchy || ToyPartyManager.KoJusqua.ContainsKey(p)) continue;   // K.O. : le jouet a disparu
            Vector3 sp = cam.WorldToScreenPoint(p.transform.position + Vector3.up * (p.height + .02f));
            if (sp.z <= 0f) continue;
            var c = new Vector2(sp.x / k, (UnityEngine.Screen.height - sp.y) / k - 6f * Mathf.Abs(Mathf.Sin(Time.time * 3f + p.playerIndex)));
            var pc = PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)];
            var r = new Rect(c.x - 30, c.y - 46, 60, 34);
            Sticker(r, pc, Color.Lerp(pc, Color.black, .2f), 12f, 4f, 3f);
            GUI.Label(new Rect(r.x, r.y - 2, r.width, r.height), "J" + (p.playerIndex + 1), St(MonoF, 18, Cream));
            var tri = new Rect(c.x - 7, r.yMax - 2, 14, 12);                // petite pointe vers le jouet
            var m = GUI.matrix; Rot(45f, tri.center); Box(new Rect(tri.x + 1, tri.y - 3, 12, 12), pc, 2f, Ink, 3f); GUI.matrix = m;
        }
    }

    // ================= chrono + jauge de la nuit (toujours là) =================
    void DrawChrono(float W, float rest, bool tuto, bool urgent, bool panique)
    {
        float beat = 1f + (urgent ? .08f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI)), 8f) : 0f) + .16f * ToyPanique.Battement;
        var c = new Vector2(W / 2, 80);
        var m = GUI.matrix; Sca(beat, c);
        Picto("clock", new Vector2(c.x - 150, c.y), 104f, -12f + (urgent ? 8f * Mathf.Sin(Time.time * 18f) : 0f));
        string txt = tuto ? "--:--" : string.Format("{0}:{1:00}", (int)(rest / 60), (int)(rest % 60));
        var tr = new Rect(c.x - 90, c.y - 60, 300, 120); var m2 = GUI.matrix; Rot(-2f, tr.center);
        Texte(tr, txt, 100, tuto ? Lilas : urgent || panique ? Gold : Cream, 12f, TextAnchor.MiddleCenter);
        GUI.matrix = m2; GUI.matrix = m;
        if (tuto) { Etiquette(new Rect(W / 2 - 160, 150, 320, 30), "CHRONO EN PAUSE · TUTO", 15, Cream, Ink); return; }
        // jauge : la nuit se vide, le soleil (l'aube) approche
        float f = Mathf.Clamp01(1f - rest / Mathf.Max(1f, totalSeconds));
        var g = new Rect(W / 2 - 150, 150, 300, 20);
        Box(new Rect(g.x, g.y + 4, g.width, g.height), Ink, 10f);
        Box(g, Nuit, 10f, Ink, 4f);
        if (f > .02f) GUI.DrawTexture(new Rect(g.x + 4, g.y + 4, (g.width - 8) * f, g.height - 8), Grad(Hex("#B07BE0"), Violet), ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, new Vector4(6, 6, 6, 6));
        if (f > .02f) Box(new Rect(g.x + 4 + (g.width - 8) * f - 26, g.y + 4, 26, g.height - 8), Hex("#FFB547"), 6f);
        Box(new Rect(g.x + 10, g.y + 6, g.width - 20, 3), new Color(1, 1, 1, .35f), 1.5f);
        Picto("moon", new Vector2(g.x - 6, g.center.y), 46f);
        Picto("sun", new Vector2(g.xMax + 8, g.center.y), 52f, Time.time * 20f);
    }

    // ================= nom de la pièce (bas gauche, 3 s à l'entrée) =================
    void DrawPiece(float W, int room, bool tuto)
    {
        float v = Vis(Time.time - roomT);
        if (v <= 0f) return;
        var m = GUI.matrix; Dep(new Vector2(-(1f - v) * 900f, 0));
        int c0 = room >= Chap2 ? Chap2 : 0, n = room >= Chap2 ? RoomName.Length - Chap2 : Chap2;
        float x = 44, y = 1080 - 230;
        for (int i = 0; i < n; i++)
        {
            int idx = c0 + i; bool fait = idx < room, ici = idx == room;
            float d = ici ? 46 : 34; var r = new Rect(x, y + (46 - d) / 2, d, d);
            Box(new Rect(r.x, r.y + 4, r.width, r.height), Ink, d / 2);
            Box(r, fait ? Teal : ici ? Gold : Prune, d / 2, Ink, 4f);
            if (fait) Picto("check", r.center, 22f);
            if (ici) Picto("door", r.center, 28f);
            x += d + 10;
        }
        string tag = tuto ? "TUTO · LA CHAMBRE" : "CHAPITRE " + (room >= Chap2 ? 2 : 1) + " · PIÈCE " + (room - c0 + 1) + "/" + n;
        Etiquette(new Rect(x + 6, y + 6, tag.Length * 11.5f + 24, 34), tag, 17, Cream, Ink);
        string nom = RoomName[room]; int size = nom.Length > 16 ? 56 : 76;
        float w = nom.Length * size * .8f + 70;
        var sr = new Rect(44, y + 66, w, size + 34);
        var m2 = GUI.matrix; Rot(-3f, sr.center);
        StickerSarcelle(sr, 24f);
        Texte(new Rect(sr.x, sr.y - 4, sr.width, sr.height), nom, size, Cream, 10f);
        GUI.matrix = m2; GUI.matrix = m;
    }

    // ================= barre de boss (sous le chrono) =================
    void DrawBoss(IBossBarre b, float W)
    {
        float since = Time.time - b.DernierCoup;
        float bw = 760, bx = W / 2 - bw / 2, by = 196;
        var m = GUI.matrix; Dep(Tremble(since, .35f, 10f));
        Picto("crown", new Vector2(bx + 30, by + 26), 64f, -8f);
        Texte(new Rect(bx + 70, by, 500, 52), b.NomBarre, b.NomBarre.Length > 14 ? 32 : 40, b.Vaincu ? Lilas : Cream, 8f, TextAnchor.MiddleLeft);
        string etat; Color ec;
        float soin = Time.time - b.DernierSoin;                                          // le boss regagne 1 PV (toutes les 45 s)
        if (b.Vaincu) { etat = "K.O. !"; ec = Gold; }
        else if (soin < 1.6f) { etat = "SE SOIGNE ! +1"; ec = Hex("#7CE38B"); }
        else if (b.EnRepos) { etat = b.TexteRepos; ec = Teal; }
        else { etat = b.MotRepos + " DANS " + Mathf.CeilToInt(b.AvantRepos) + " S"; ec = Lilas; }
        float ew = etat.Length * 14f + 34;
        var er = new Rect(bx + bw - ew, by + 6, ew, 40);
        if (ec == Lilas) Etiquette(er, etat, 15, Cream, Ink);
        else { Sticker(er, Color.Lerp(ec, Color.white, .3f), ec, 14f, 4f, 4f); GUI.Label(er, etat, St(Bungee, 18, Ink)); }
        // jauge à crans : un par PV, la part perdue blanchit puis s'efface
        var g = new Rect(bx, by + 60, bw, 46);
        Box(new Rect(g.x, g.y + 6, g.width, g.height), Ink, 23f);
        Box(g, Nuit, 23f, Ink, 5f);
        int n = Mathf.Max(1, b.PvMax); float gap = 4f, iw = g.width - 18, sw = (iw - gap * (n - 1)) / n;
        for (int i = 0; i < n; i++)
        {
            var s = new Rect(g.x + 9 + i * (sw + gap), g.y + 9, sw, g.height - 18);
            float a0 = i / (float)n, a1 = (i + 1) / (float)n;
            float fl = Mathf.Clamp01((b.PvLisse - a0) / (a1 - a0)), fg = Mathf.Clamp01((b.PvFantome - a0) / (a1 - a0));
            Box(s, Prune, 5f);
            if (fg > fl) Box(new Rect(s.x, s.y, s.width * fg, s.height), Cream, 5f);
            if (fl > 0f)
            {
                Color hc = since < .15f ? Color.white : soin < 1.6f ? Hex("#7CE38B") : Red;
                GUI.DrawTexture(new Rect(s.x, s.y, s.width * fl, s.height), Grad(Color.Lerp(hc, Color.white, .3f), hc * .85f), ScaleMode.StretchToFill, true, 0, Color.white, Vector4.zero, new Vector4(5, 5, 5, 5));
            }
        }
        if (b.EnRepos && !b.Vaincu) Box(new Rect(g.x + 20, g.yMax + 10, (g.width - 40) * b.Repos01, 6), Teal, 3f);
        GUI.matrix = m;
    }

    // ================= VITE !! : onomatopée qui bat chaque seconde =================
    void DrawVite(float W, float rest, bool urgentTemps, bool lowLife)
    {
        float bt = urgentTemps ? Mathf.Repeat(rest, 1f) : 0f;                             // 1 → 0 chaque seconde
        float coup = urgentTemps ? Mathf.Pow(bt, 6f) : 0f;                                // pic juste après la seconde
        float a = urgentTemps ? .45f + .55f * coup : .35f;
        // bord rouge qui pulse
        var red = new Color(Red.r, Red.g, Red.b, .55f * a);
        GUI.DrawTexture(new Rect(0, 0, W, 220), Grad(red, new Color(Red.r, Red.g, Red.b, 0)));
        GUI.DrawTexture(new Rect(0, 860, W, 220), Grad(new Color(Red.r, Red.g, Red.b, 0), red));
        bool burst = urgentTemps || Time.time - uneVieT < 2.5f;
        if (!burst || ToyFilRemontage.Actifs.Count > 0 || ToyPanique.MessageVisible) return;
        var c = new Vector2(W / 2, ToyPile.Y("vite", 130f) + 65f);
        var m = GUI.matrix; Sca(1f + .14f * coup, c);
        Onomatopee(c + Tremble(1f - bt, .15f, 7f), "VITE !!", 78, Red, Gold, new Color(0, 0, 0, 0), 520f, 31, -5f, ToyGameSettings.secousses ? 3f + 5f * coup : 0f, 12f);
        GUI.matrix = m;
        if (urgentTemps)                                                                   // TIC / TAC dans les coins
        {
            bool tic = ((int)rest) % 2 == 0; float k = Back((1f - bt) / .15f) * (bt > .3f ? 1f : bt / .3f);
            var p = tic ? new Vector2(260, 330) : new Vector2(W - 260, 330);
            var m2 = GUI.matrix; Sca(Mathf.Max(.01f, k), p);
            Onomatopee(p, tic ? "TIC" : "TAC", 50, Cream, Teal, new Color(0, 0, 0, 0), 250f, tic ? 21 : 22, tic ? -14f : 12f, 0f, 9f);
            GUI.matrix = m2;
            if (rest < 10f && bt > .97f && ToyGameSettings.secousses && Camera.main) ToyCameraManager.Shake(Camera.main.transform.position, 0.003f);
        }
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
        if (ToyFinChapitre.Visible || ToyEcransDefaite.GameOverVisible) return;                                  // bilan du chapitre 1 : il prend l'écran
        scale = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float W = Screen.width / scale;
        float lead = LeadX(); int room = RoomOf(lead);
        if (room != lastRoom) { lastRoom = room; roomT = Time.time; }
        var pm = ToyPartyManager.Instance;
        bool versus = pm && pm.mode == ToyPartyManager.Mode.OutVersus;
        float rest = Mathf.Max(0, totalSeconds - t);
        bool urgent = !tuto && rest < 30f;
        bool panique = ToyPanique.Battement > .35f;
        bool lowLife = false;

        // ---- vies (haut droite) : une ligne par joueur
        float y = 26f;
        bool multi = Proto25DPlayer.All.Count > 1;                         // coop / versus : toutes les lignes restent, plus compactes
        foreach (var p in Proto25DPlayer.All) { DrawVies(W, p, y, versus, pm, urgent || multi, ref lowLife, multi ? .8f : 1f); y += multi ? 124f : 160f; }
        if (multi) DrawPastillesJoueurs();

        // ---- VITE !! sous le reste (bord rouge), puis chrono par-dessus
        if (!tuto && (urgent || lowLife)) DrawVite(W, rest, urgent, lowLife);
        DrawChrono(W, rest, tuto, urgent, panique);

        // ---- clés de la pièce (haut gauche)
        if (ToyKey.Count.TryGetValue(RoomName[room], out var k) && k.total > 0) DrawCles(W, RoomName[room], k.got, k.total, urgent);

        // ---- barre de vie du boss (sous le chrono)
        IBossBarre boss = ToyBoss.Barre; if (boss == null) boss = ToyAspirateurBoss.Barre; if (boss == null) boss = ToyRatBoss.Barre;
        if (boss != null) DrawBoss(boss, W);
        DrawRamassage(W);

        // ---- nom de la pièce à l'entrée (bas gauche) ; dans le tuto, la barre de dialogue est en bas
        if (!tuto) DrawPiece(W, room, tuto);
        GUI.color = Color.white;
        GUI.matrix = m;
    }
}
