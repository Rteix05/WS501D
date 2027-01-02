/*
 ToyCineVideo — lecteur des cinématiques Blender du lore (02/01/2027, storyboard : docs/cinematiques/STORYBOARD.md).

 Vidéos : Assets/StreamingAssets/Cinematiques/<id>.mp4 (H.264, yuv420p, SANS piste son ni texte). Pour livrer une version
 finale, remplacer le fichier en gardant le nom : rien d'autre à changer. Lecture par URL : seul mode qui marche en WebGL (borne).
   cine04  : fin du jardin, avant le bilan du chapitre 1              (ToyChapitre2, phase Maison)
   cine05  : fin de la rue, puis cine05b : les jouets sautent         (ToyChapitre2.FinirRue)
   cine06  : arrivée dans les égouts, puis cine06b : le « mouchard »   (ToyChapitre2.EntrerEgouts)
   cine_ko_razor, cine_ko_bruiser, cine_ko_ratking : défaite du boss  (ToyBossArene.KO)
   cine10  : enchaînée SANS FONDU après cine_ko_ratking, puis le podium ; sans la vidéo du K.O., elle reste à la sortie des égouts (ToyScreens.CheckEnd)
 Dialogues : docs/cinematiques/textes.json fait foi (nom du personnage, texte, début et fin). Il est recopié tout seul dans
 Resources/Cinematiques/textes.json (Editor/Proto25DTextesCine.cs) ; ne pas modifier la copie. Sons et musique : Table.
 B1 : toute la réplique d'un coup ; maintenu, la vidéo va deux fois plus vite. B2 deux fois : passer (une seule fois demande confirmation).
 Vidéo absente, illisible ou trop longue à charger : la suite est appelée, le jeu ne reste jamais bloqué.
 Deux lecteurs : pendant qu'une vidéo joue, la suivante (Cine.apres) se charge, et elle démarre sans trou.
*/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using static ToyHudKit;

[DefaultExecutionOrder(91)]
public class ToyCineVideo : MonoBehaviour
{
    struct Son { public float t, v, h; public string nom; public Son(float t, string nom, float v = .8f, float h = 1f) { this.t = t; this.nom = nom; this.v = v; this.h = h; } }
    [System.Serializable] class Txt { public string cinematique = "", qui = "", texte = ""; public float debut_s = 0f, fin_s = 0f; }
    [System.Serializable] class Fichier { public Txt[] l = new Txt[0]; }
    class Lecteur { public VideoPlayer vp; public string id = ""; public bool echec; }
    class Cine { public string musique = "", apres; public bool finNette; public float photo; public Son[] sons = new Son[0]; }   // apres : vidéo à charger pendant celle-ci ; finNette : pas de fondu à la fin ; photo : instant gardé comme image de fond

    // images du storyboard / 24 i/s
    static float I(int image) => image / 24f;
    static readonly Dictionary<string, Cine> Table = new Dictionary<string, Cine>
    {
        ["cine04"] = new Cine { musique = "musique_nappe",
            sons = new[] { new Son(0f, "camion_moteur", .8f), new Son(I(54), "camion_frein", .7f), new Son(I(78), "whoosh", .8f), new Son(I(84), "hulo_panique", .6f), new Son(I(112), "boum", .9f),
                           new Son(I(128), "alerte", .5f), new Son(I(150), "hulo_panique", .4f), new Son(I(188), "saut", .7f), new Son(I(193), "saut", .7f, 1.15f), new Son(I(198), "saut", .7f, .9f), new Son(I(196), "camion_moteur", .5f, .9f) } },
        ["cine05"] = new Cine { apres = "cine05b", musique = "musique_poursuite",
            sons = new[] { new Son(0f, "camion_moteur", .7f), new Son(I(26), "whoosh", .8f), new Son(I(34), "hulo_panique", .6f), new Son(I(56), "boum", .9f), new Son(I(62), "tremble", .7f), new Son(I(78), "tac", .9f, .6f),
                           new Son(I(92), "rat_couine", .7f), new Son(I(108), "grappin_tir"), new Son(I(111), "grappin_tir", .8f, 1.1f), new Son(I(114), "grappin_tir", .8f, .9f), new Son(I(122), "grappin_accroche", 1f),
                           new Son(I(124), "hulo_panique", .8f), new Son(I(136), "rat_couine", .6f, 1.1f), new Son(I(148), "hulo_panique", .8f), new Son(I(164), "whoosh", .9f, .8f), new Son(I(184), "boum", 1f, .8f) } },
        ["cine05b"] = new Cine { apres = "cine06", musique = "musique_poursuite",
            sons = new[] { new Son(2.17f, "saut", .8f), new Son(2.38f, "saut", .8f, 1.15f), new Son(2.58f, "saut", .8f, .9f), new Son(2.75f, "whoosh", .8f, .8f), new Son(3.5f, "whoosh", .9f, .65f),
                           new Son(5.71f, "atterrissage", .9f), new Son(5.92f, "atterrissage", .9f, 1.1f), new Son(6.13f, "atterrissage", 1f, .85f), new Son(6.13f, "tremble", .4f), new Son(6.9f, "rat_couine", .35f, .8f) } },
        // mises à terre : coup raté, glissade dans le dos, saut sur la tête, chute
        ["cine_ko_razor"] = new Cine { musique = "musique_boss_rat",
            sons = new[] { new Son(.15f, "rat_rire", .5f, 1.1f), new Son(1.05f, "whoosh", .7f), new Son(1.21f, "rat_batte", .9f), new Son(2.12f, "glissade", .9f), new Son(2.3f, "rat_couine", .7f), new Son(2.75f, "saut", .7f),
                           new Son(3.12f, "ecrase", 1f), new Son(3.12f, "ko_impact", .9f), new Son(4.29f, "boum", 1f), new Son(4.29f, "rat_ko", .9f), new Son(4.92f, "metal_tombe", .9f), new Son(5f, "boss_vaincu", .6f) } },
        ["cine_ko_bruiser"] = new Cine { musique = "musique_boss_rat",
            sons = new[] { new Son(.15f, "rat_rire", .6f, .75f), new Son(1.05f, "whoosh", .7f, .8f), new Son(1.25f, "rat_batte", 1f, .8f), new Son(1.25f, "tremble", .5f), new Son(2.29f, "glissade", .9f), new Son(2.47f, "rat_couine", .7f, .8f),
                           new Son(2.92f, "saut", .7f), new Son(3.29f, "ecrase", 1f, .9f), new Son(3.29f, "ko_impact", .9f), new Son(5.12f, "boum", 1f, .8f), new Son(5.12f, "tremble", .9f), new Son(5.12f, "rat_ko", .9f, .8f), new Son(5.9f, "boss_vaincu", .6f) } },
        ["cine_ko_ratking"] = new Cine { apres = "cine10", finNette = true, musique = "musique_boss_rat",
            sons = new[] { new Son(.15f, "rat_rire", .7f, .7f), new Son(1f, "whoosh", .7f, .8f), new Son(1.17f, "rat_batte", 1f), new Son(1.17f, "tremble", .5f), new Son(2.12f, "glissade", .9f), new Son(2.3f, "rat_couine", .7f, .7f), new Son(2.75f, "saut", .7f),
                           new Son(3.12f, "ecrase", 1f), new Son(3.12f, "ko_impact", 1f), new Son(4.12f, "couronne_tombe", .9f), new Son(4.62f, "boum", 1f, .85f), new Son(4.62f, "tremble", .8f), new Son(4.62f, "rat_ko", 1f), new Son(6.35f, "saut", .5f, 1.2f), new Son(6.58f, "atterrissage", .7f, 1.2f), new Son(6.6f, "hulo_joie", .7f) } },
        ["cine06"] = new Cine { apres = "cine06b", musique = "musique_boss_rat",
            sons = new[] { new Son(0f, "neon_gresille", .5f), new Son(I(8), "carton_racle", .6f), new Son(I(36), "carton_racle", .6f, .95f), new Son(I(70), "hulo_panique", .6f), new Son(I(84), "reveil", .25f, 1.4f),
                           new Son(I(112), "rat_couine", .6f, .7f), new Son(I(153), "rat_batte", 1f), new Son(I(153), "tremble", .7f), new Son(I(178), "rat_rire", .8f, .7f) } },
        ["cine06b"] = new Cine { musique = "musique_nappe",
            sons = new[] { new Son(0f, "transition", .5f), new Son(I(20), "rat_couine", .35f, 1.2f), new Son(I(48), "rat_couine", .3f, 1.35f), new Son(I(84), "hulo_hulule", .8f), new Son(I(102), "hulo_hulule", .8f),
                           new Son(I(132), "alerte", .5f), new Son(I(150), "miaou", .9f), new Son(I(154), "rat_couine", .7f), new Son(I(170), "rat_couine", .7f, 1.15f), new Son(I(186), "rat_couine", .7f, .95f), new Son(I(210), "boum", .9f), new Son(I(228), "transition", .6f) } },
        ["cine10"] = new Cine { photo = 9.3f, musique = "musique_nappe",
            sons = new[] { new Son(I(24), "hulo_hulule", .9f), new Son(I(90), "rat_couine", .4f, .7f), new Son(I(100), "hulo_hulule", .9f), new Son(I(140), "rue_aube", .6f), new Son(I(158), "hulo_hulule", .3f),
                           new Son(I(186), "transition", .7f), new Son(I(196), "hulo_joie", .9f), new Son(I(202), "victoire", .8f) } },
    };

    static ToyCineVideo inst;
    /// Une vidéo est à l'écran (ou se charge) : le jeu est figé, le HUD caché, les menus n'écoutent pas.
    public static bool EnCours => inst && inst.joue;
    /// Tests : dossier de remplacement pour les vidéos (les fichiers absents sont pris au même endroit, donc illisibles).
    public static string DossierTest;
    /// La dernière vidéo demandée a vraiment été montrée (sinon le jeu raconte la scène à sa façon).
    public static bool DerniereMontree;
    /// Image gardée de la cinématique 10, avant son fondu au blanc (fond de l'écran de fin) ; celle où on l'a passée, sinon.
    public static Texture Image => inst ? inst.photo : null;
    /// Le joueur a passé la dernière vidéo avec B1.
    public static bool DernierePassee;

    readonly Lecteur[] lecteurs = new Lecteur[2]; Lecteur cour; RenderTexture rt; Cine cine; System.Action suite;
    readonly HashSet<string> absentes = new HashSet<string>();                     // déjà demandées et introuvables : on n'attend plus
    readonly List<Txt> textes = new List<Txt>(); Txt ligne; float ecrites; int bips;
    string id = ""; bool joue, finie, lance, net; float t, attente, fin = -1f, demande = -99f; int prochainSon; double prevT;
    const float ChargeMax = 6f, Fondu = .3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyCineVideo").AddComponent<ToyCineVideo>();
        DontDestroyOnLoad(inst.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (inst && m == UnityEngine.SceneManagement.LoadSceneMode.Single) { inst.Arreter(false); inst.absentes.Clear(); } };
    }

    void Awake()
    {
        rt = new RenderTexture(1920, 1080, 0) { name = "RT_Cinematique" };
        for (int i = 0; i < 2; i++)
        {
            var l = lecteurs[i] = new Lecteur(); var vp = l.vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false; vp.isLooping = false; vp.source = VideoSource.Url; vp.renderMode = VideoRenderMode.RenderTexture;
            vp.aspectRatio = VideoAspectRatio.FitInside; vp.audioOutputMode = VideoAudioOutputMode.None;      // muette : pas de blocage de lecture automatique par le navigateur
            vp.skipOnDrop = true; vp.waitForFirstFrame = true; vp.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            vp.errorReceived += (v, m) => { l.echec = true; absentes.Add(l.id); Debug.LogWarning("[Cinématique] " + l.id + " : " + m); };
            vp.loopPointReached += v => { if (l == cour) finie = true; };
        }
        LireTextes();
    }
    void OnDestroy() { if (rt) rt.Release(); if (photo) photo.Release(); }
    RenderTexture photo; bool photoPrise;

    void LireTextes()
    {
        var f = Resources.Load<TextAsset>("Cinematiques/textes"); if (!f) { Debug.LogWarning("[Cinématique] Resources/Cinematiques/textes.json introuvable : vidéos sans dialogues"); return; }
        try { textes.Clear(); textes.AddRange(JsonUtility.FromJson<Fichier>("{\"l\":" + f.text.Trim('\uFEFF') + "}").l); }
        catch (System.Exception e) { Debug.LogWarning("[Cinématique] textes.json illisible : " + e.Message); }
    }

    Lecteur Trouver(string nom) { foreach (var l in lecteurs) if (l.id == nom && !l.echec) return l; return null; }

    /// Charge une vidéo à l'avance : elle démarrera sans attente. Peut être appelé à chaque image.
    public static void Precharger(string nom)
    {
        if (!inst || nom == null || !Table.ContainsKey(nom) || Manque(nom) || inst.Trouver(nom) != null) return;
        inst.Charger(nom);
    }
    /// La vidéo est chargée et prête à partir.
    public static bool Prete(string nom) { var l = inst ? inst.Trouver(nom) : null; return l != null && l.vp.isPrepared; }

    static string Dossier => string.IsNullOrEmpty(DossierTest) ? Application.streamingAssetsPath + "/Cinematiques" : DossierTest;
    /// Vidéo introuvable : on n'attend pas le délai de chargement (dans le navigateur, c'est l'erreur 404 du préchargement qui le dit).
    static bool Manque(string nom)
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (!System.IO.File.Exists(Dossier + "/" + nom + ".mp4")) return true;
#endif
        return inst.absentes.Contains(nom);
    }

    Lecteur Charger(string nom)
    {
        var l = joue ? (cour == lecteurs[0] ? lecteurs[1] : lecteurs[0]) : lecteurs[0].id == "" || lecteurs[1].id != "" ? lecteurs[0] : lecteurs[1];
        l.vp.Stop(); l.id = nom; l.echec = false; l.vp.targetTexture = null; l.vp.playbackSpeed = 1f;      // pas de cible tant qu'elle ne joue pas : elle n'efface pas l'image à l'écran
        l.vp.url = Dossier + "/" + nom + ".mp4"; l.vp.Prepare();
        return l;
    }

    /// Joue la vidéo puis appelle « ensuite » (aussi si on la passe ou si elle est illisible). enchainee : sans fondu, derrière la vidéo précédente.
    public static void Jouer(string nom, System.Action ensuite, bool enchainee = false)
    {
        DerniereMontree = DernierePassee = false;
        if (!inst || inst.joue || ToyDemo.Active || !Table.TryGetValue(nom, out var c) || Manque(nom)) { ensuite?.Invoke(); return; }
        var i = inst; i.cour = i.Trouver(nom) ?? i.Charger(nom);
        i.id = nom; i.cine = c; i.suite = ensuite; i.joue = true; i.finie = i.lance = false; i.net = enchainee; i.t = i.attente = i.ecrites = 0f; i.fin = -1f; i.demande = -99f; i.prochainSon = 0; i.ligne = null; i.photoPrise = false;
        System.Array.Sort(c.sons, (a, b) => a.t.CompareTo(b.t));
        if (!enchainee) { RenderTexture.active = i.rt; GL.Clear(true, true, Color.black); RenderTexture.active = null; }
        ToyAudio.CouperBoucles(); ToyAudio.MusiqueForcee = c.musique;
        Bloquer(true);
    }

    /// Test dans le navigateur, partie en cours : unityInstance.SendMessage("ToyCineVideo", "Tester", "cine04").
    public void Tester(string nom) => Jouer(nom, () => Debug.Log("[Cinématique] " + nom + " terminée, montrée : " + DerniereMontree));

    static void Bloquer(bool on) { Proto25DPlayer.Frozen = on; ToyBoss.CinematicPlaying = on; }

    void Arreter(bool enchainer)
    {
        if (!joue) { if (!enchainer) foreach (var l in lecteurs) { l.vp.Stop(); l.id = ""; } return; }
        joue = false; cour.vp.Stop(); cour.id = ""; ligne = null;
        ToyAudio.MusiqueForcee = null; Bloquer(false);
        var s = suite; suite = null; if (enchainer) s?.Invoke();
    }

    static bool Maintenu(string n) { bool v; try { v = Input.GetButton(n); } catch { v = false; } return v || ToyPhones.Button(n); }
    static bool Accelere() => Maintenu("P1_B1") || Maintenu("P2_B1") || Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.Keypad1) || Input.GetMouseButton(0);

    float maintien;
    void Update()
    {
        if (!joue) return;
        if (!ToyScreens.InGame) { Arreter(false); return; }                       // retour au menu pendant la vidéo
        Bloquer(true);
        float dt = Time.unscaledDeltaTime; var vp = cour.vp;
        if (!lance)
        {
            attente += dt;
            if (cour.echec || attente > ChargeMax) { absentes.Add(id); Debug.LogWarning("[Cinématique] " + id + " ignorée (" + (cour.echec ? "illisible" : "trop longue à charger") + ")"); Arreter(true); return; }
            if (!vp.isPrepared) return;
            lance = DerniereMontree = true; prevT = 0; attente = maintien = 0f; vp.targetTexture = rt; vp.Play(); Precharger(cine.apres); return;
        }
        if (cour.echec) { Arreter(true); return; }
        // temps réel de la vidéo ; si elle se fige (onglet en arrière-plan, décodeur), on n'attend pas plus de 3 s
        if (vp.time > prevT + .0001) { prevT = vp.time; attente = 0f; } else attente += dt;
        t = (float)vp.time;
        while (prochainSon < cine.sons.Length && cine.sons[prochainSon].t <= t) { var s = cine.sons[prochainSon++]; if (t - s.t < .5f) ToyAudio.Sfx(s.nom, s.v, s.h, 0f); }

        if (cine.photo > 0f && !photoPrise && (t >= cine.photo || fin >= 0f))
        {
            photoPrise = true; if (!photo) photo = new RenderTexture(1920, 1080, 0) { name = "RT_Photo" };
            Graphics.Blit(rt, photo);
        }

        // réplique en cours : les lettres défilent, avec une petite voix par personnage
        Txt l = null; foreach (var x in textes) if (x.cinematique == id && t >= x.debut_s && t <= x.fin_s) { l = x; break; }
        if (l != ligne) { ligne = l; ecrites = 0f; bips = 0; }
        if (ligne != null && ecrites < ligne.texte.Length)
        {
            ecrites += dt * Mathf.Max(34f, ligne.texte.Length / (.55f * (ligne.fin_s - ligne.debut_s))) * vp.playbackSpeed;
            if (ligne.qui != "NARRATEUR" && (int)(ecrites / 3f) >= bips) { bips = (int)(ecrites / 3f) + 1; ToyAudio.Sfx("tic", .22f, Voix(ligne.qui), .12f); }
        }

        if (fin < 0f)
        {
            if (Time.unscaledTime - demande > 3f) demande = -99f;
            if (ToyScreens.Confirm() || Input.GetMouseButtonDown(0)) ecrites = 9999f;                          // toute la réplique
            maintien = Accelere() ? maintien + dt : 0f;
            float vitesse = maintien > .35f ? 2f : 1f; if (vp.playbackSpeed != vitesse) vp.playbackSpeed = vitesse;
            if (t > .5f && ToyScreens.Retour())
            {
                if (demande < 0f) { demande = Time.unscaledTime; ToyAudio.Sfx("tic", .6f); }
                else if (Time.unscaledTime - demande > .25f) { fin = 0f; DernierePassee = true; }
            }
            if (finie || attente > 3f) { if (cine.finNette && finie) { Arreter(true); return; } fin = 0f; }
        }
        else if ((fin += dt) >= Fondu) Arreter(true);
    }

    static float Voix(string qui) => qui == "HULO" ? 1.5f : qui == "DUCKBOT" ? 1.25f : qui == "BANANE" ? 1.1f : qui == "COSMO" ? .95f : qui.StartsWith("RAT KING") ? .5f : qui == "BRUISER" ? .45f : qui == "RAZOR" ? .65f : .8f;
    static Color Teinte(string qui) => qui == "HULO" ? Gold : qui == "DUCKBOT" ? Orange : qui == "BANANE" ? Hex("#FFE27A") : qui == "COSMO" ? Teal : Hex("#FF6B70");

    /// Boîte de dialogue : nom du personnage en étiquette, texte qui s'écrit.
    void Dialogue(float W)
    {
        var x = ligne; if (x == null) return;
        float u = Mathf.Clamp01((t - x.debut_s) / .15f), a = Mathf.Clamp01((x.fin_s - t) * 8f) * u;
        var g = GUI.color; GUI.color = new Color(1, 1, 1, a);
        var r = new Rect(W / 2 - 660, 858 + (1f - u) * 24f, 1320, 158);
        Box(new Rect(r.x + 6, r.y + 9, r.width, r.height), A(Ink, .55f), 26f);
        Box(r, Cream, 26f, Ink, 6f);
        bool narre = x.qui == "NARRATEUR";
        if (!narre)
        {
            var t0 = new Rect(r.x + 34, r.y - 32, x.qui.Length * 25f + 56f, 58f);
            Box(t0, Ink, 16f); GUI.Label(t0, x.qui, St(Bungee, 34, A(Teinte(x.qui), a)));
        }
        int n = Mathf.Min((int)ecrites, x.texte.Length);
        // le texte entier est mis en page dès le début (lettres à venir transparentes) : pas de mot qui saute à la ligne
        string s = n >= x.texte.Length ? x.texte : x.texte.Substring(0, n) + "<color=#00000000>" + x.texte.Substring(n) + "</color>";
        var st = St(Archivo, 44, A(Ink, a), narre ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true); st.richText = true;
        GUI.Label(new Rect(r.x + 48, r.y + 20, r.width - 96, r.height - 34), s, st);
        GUI.color = g;
    }

    void OnGUI()
    {
        if (!joue || Event.current.type != EventType.Repaint) return;
        GUI.depth = -95;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;
        GUI.color = Color.white; GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Color.black, 0, 0);
        if (lance || net) GUI.DrawTexture(new Rect(0, 0, W, 1080), rt, ScaleMode.ScaleToFit, false);
        if (lance)
        {
            Dialogue(W);
            bool encore = demande > 0f;
            if (t > .5f && fin < 0f)
            {
                if (encore) Etiquette(new Rect(W - 440, 36, 400, 48), "ENCORE B2 POUR PASSER", 23, Ink, Gold);
                else Etiquette(new Rect(W - 520, 36, 480, 48), cour.vp.playbackSpeed > 1f ? "ACCÉLÉRÉ ×2 · B2 : PASSER" : "B1 : ACCÉLÉRER · B2 : PASSER", 23, Cream, A(Ink, .6f));
            }
        }
        float noir = fin >= 0f ? Mathf.Clamp01(fin / Fondu) : net ? 0f : lance ? 1f - Mathf.Clamp01(t / Fondu) : 1f;
        if (noir > 0f) GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, noir), 0, 0);
        GUI.color = Color.white; GUI.matrix = m0;
    }
}
