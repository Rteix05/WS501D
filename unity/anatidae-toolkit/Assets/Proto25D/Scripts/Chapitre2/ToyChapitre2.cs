/*
 ToyChapitre2 — déroulé du chapitre 2 (29/12/2026, plan : docs/niveaux/CHAPITRE-2-LD.md). Posé par le menu
 « Anatidae > Proto 2,5D > 10. Chapitre 2 » dans la scène Proto25D_Chapitre2 (chargée en plus des scènes du chapitre 1).
   Maison  : rien ne change. Le mur de fin du jardin est retiré : on sort dans la rue (X Blender 75,5).
   Rue     : écran « CHAPITRE 2 », la caméra avance seule (DefilementImpose), sortir du cadre = OUT! (HorsCadreFatal),
             chrono « TIENS BON » ; le camion poubelle roule devant et lâche ses déchets (ToyCamionPoubelle).
   Chute   : le chrono est fini, le camion lâche le carton de jouets qui glisse dans la bouche d'égout ouverte ;
             les jouets OUT! reviennent, on saute dans le trou.
   Égouts  : gameplay du chapitre 1 (caméra qui suit, cœurs, clés) sur 3 niveaux, puis le repaire.
   Libérés : le carton de jouets est ouvert (boss de Rafael à brancher ici : ToyChapitre2.Liberer()) ; la sortie gagne la partie.
 Lobby : DepartAuChapitre2 = la partie commence dans la rue.
 Coordonnées : X Blender = -x Unity (sens de la course), Z Blender = y Unity.
*/
using System.Collections.Generic;
using UnityEngine;

public class ToyChapitre2 : MonoBehaviour
{
    public static ToyChapitre2 Instance { get; private set; }
    public static bool Present => Instance;
    /// Mode « CHAPITRE 2 » du lobby : la partie commence dans la rue.
    public static bool DepartAuChapitre2;
    public enum Phase { Maison, Rue, Chute, Egouts, Liberes }
    public Phase phase = Phase.Maison;

    [Header("Rue (X Blender)")]
    public float xDebutRue = 75.7f;
    public float xBouche = 100.2f;
    [Tooltip("Durée de la poursuite (s). La caméra doit rester avant la bouche : (xBouche − xDebutRue) / vitesseCamera ≈ 51 s à 0,48 m/s")] public float dureeRue = 50f;
    [Tooltip("Vitesse de la caméra dans la rue (m/s ; le jouet court à ~0,55)")] public float vitesseCamera = 0.48f;
    public Vector3 departRue = new Vector3(-75.9f, -2.55f, -2.15f);
    public ToyCamionPoubelle camion;
    [Tooltip("Couvercle de la bouche d'égout (collision retirée à la chute)")] public Collider couvercle;
    public GameObject couvercleVisuel;
    [Tooltip("Mur invisible au bout de la rue : on ne court pas plus loin que la bouche")] public Collider murFinRue;

    [Header("Égouts")]
    [Tooltip("Sous cette hauteur (y Unity), le jouet est dans le puits : on le pose sur le quai du collecteur")] public float yEgouts = -2.95f;
    public Vector3 arriveeEgouts = new Vector3(-100.9f, -7.45f, -2.15f);   // quai du collecteur (Z Blender -7,50)
    public float xSortie = 156.5f;
    public ToyCartonJouets prison;
    [Tooltip("Points de grappin des égouts : ajoutés à ceux des jouets au démarrage")] public Transform[] grappins = new Transform[0];

    public static bool Termine => Instance && Instance.phase == Phase.Liberes && (Instance.epilogueVu || Instance.Lead() >= Instance.xSortie);
    /// Les vidéos du K.O. du Rat King et de l'épilogue ont été montrées : la partie est gagnée.
    [System.NonSerialized] public bool epilogueVu;
    /// La vidéo 5 a montré les rats qui emportent Hulo.
    [System.NonSerialized] public bool rapt;
    /// Chapitre 2 commencé : les barres de vie des boss de la maison ne s'affichent plus.
    public static bool HorsMaison => Instance && Instance.phase != Phase.Maison;
    /// Le grand titre « CHAPITRE 2 · LA DÉCHETTERIE » est à l'écran.
    public bool TitreVisible => phase == Phase.Rue && Time.time - titreT < 3.2f;
    public bool DansLaRue => phase == Phase.Rue;
    public float RestantRue => Mathf.Max(0f, dureeRue - tRue);

    float tRue, tChute, titreT = -99f, messageT = -99f; string message = ""; bool departFait, bilanOuvert; int placements;

    void Awake() { Instance = this; }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        ToyCameraBlender34.DefilementImpose = 0f; ToyPartyManager.HorsCadreFatal = false;
    }

    void Start()
    {
        // le mur de fin de la maison (scène Niveau, Proto25DBuilder) ferme le jardin : on l'efface sans toucher la scène de Rahman
        foreach (var c in FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.name == "Col_Mur_Fin_Maison") c.enabled = false;
        AjouterGrappins();
        ClesDeLaRue();
        ToyFinChapitre.SecondesChap1 = 0; ToyFinChapitre.ClesChap1 = 0;            // nouvelle partie : rien du chapitre 1 pour l'instant
    }

    [Header("Clés de la rue (X Blender, hauteur au-dessus du sol)")]
    public Vector2[] clesRue = { new Vector2(80.6f, 0.10f), new Vector2(87.2f, 0.30f), new Vector2(94.0f, 0.10f) };

    /// 30/12/2026 : clés le long de la rue, devant le départ (la seule clé proche était celle du jardin, derrière le départ du chapitre 2).
    void ClesDeLaRue()
    {
        var parent = new GameObject("CH2_Cles_Rue").transform; parent.SetParent(transform);
        int i = 0;
        foreach (var c in clesRue)
        {
            var key = GameObject.CreatePrimitive(PrimitiveType.Sphere); key.name = "Cle_Rue_" + (++i);
            key.transform.SetParent(parent); key.transform.position = new Vector3(-c.x, departRue.y + c.y, departRue.z); key.transform.localScale = Vector3.one * 0.04f;
            var sc = key.GetComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;
            var tk = key.AddComponent<ToyKey>(); tk.room = "LA RUE"; tk.label = "Clé de la rue " + i;
        }
    }

    /// Départ au chapitre 2 : les clés de la maison (toutes derrière le départ) sont retirées, et du bilan aussi.
    void RetirerClesMaison()
    {
        var pieces = new HashSet<string>();
        foreach (var k in ToyKey.Tous.ToArray())
            if (k && -k.transform.position.x < xDebutRue) { pieces.Add(k.room); k.gameObject.SetActive(false); }
        foreach (var r in pieces) ToyKey.Count.Remove(r);
    }

    void AjouterGrappins()
    {
        foreach (var p in FindObjectsByType<Proto25DPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var l = new System.Collections.Generic.List<Transform>(p.grapplePoints ?? new Transform[0]);
            foreach (var g in grappins) if (g && !l.Contains(g)) l.Add(g);
            p.grapplePoints = l.ToArray();
        }
    }

    float Lead() { float m = float.MinValue; foreach (var p in Proto25DPlayer.All) if (p) m = Mathf.Max(m, -p.transform.position.x); return m; }
    bool Jouable => ToyScreens.InGame && !ToyIntroPartie.EnCours && !Proto25DPlayer.Frozen;

    void Update()
    {
        if (!ToyScreens.InGame) { departFait = false; return; }
        // dès le chargement (avant le survol et le décompte) : le « 3, 2, 1 » se fait dans la rue, pas dans la chambre
        if (DepartAuChapitre2 && !departFait) { departFait = true; placements = 0; PlacerAuDebutDeLaRue(); return; }
        // 31/12/2026 : après un rechargement (rejouer le chapitre 2), le jouet peut être remis à son départ de la chambre
        // juste après notre placement (scènes réveillées l'une après l'autre) : on le replace tant qu'il n'est pas dans la rue
        if (DepartAuChapitre2 && phase == Phase.Maison && placements < 60 && Proto25DPlayer.All.Count > 0 && Lead() < xDebutRue - 1.5f)
        { placements++; PlacerAuDebutDeLaRue(); return; }
        if (ToyCineVideo.EnCours) { ToyCameraBlender34.DefilementImpose = 0f; ToyPartyManager.HorsCadreFatal = false; return; }   // vidéo du lore à l'écran
        switch (phase)
        {
            case Phase.Maison:
                if (!bilanOuvert && !DepartAuChapitre2 && Lead() > xDebutRue - 8f) ToyCineVideo.Precharger("cine04");
                // 31/12/2026 : en venant de la maison, bilan du chapitre 1 d'abord (ToyFinChapitre), puis la poursuite
                if (Lead() >= xDebutRue && !ToyIntroPartie.EnCours && !bilanOuvert)
                {
                    bilanOuvert = true;
                    if (DepartAuChapitre2) CommencerRue(); else ToyCineVideo.Jouer("cine04", () => ToyFinChapitre.Ouvrir(CommencerRue));   // le carton de Hulo part dans le camion
                }
                break;
            case Phase.Rue:
                if (Jouable && !ToyBoss.CinematicPlaying) tRue += Time.deltaTime;
                ToyCameraBlender34.DefilementImpose = Time.time - titreT > 1.2f ? vitesseCamera : 0f;   // le temps de lire le titre
                // après 1,5 s seulement : le temps que les jouets touchent la rue et que la caméra les rattrape (sinon « chute » au départ)
                ToyPartyManager.HorsCadreFatal = Time.time - titreT > 1.5f && Jouable;
                if (tRue > dureeRue - 10f) ToyCineVideo.Precharger("cine05");
                if (tRue >= dureeRue) FinirRue();
                // garde-fou : la caméra arrive à la bouche avant la fin du chrono (vitesse ou durée changées) → la chute commence
                else if (ToyCameraBlender34.FramePoint.HasValue && -ToyCameraBlender34.FramePoint.Value.x > xBouche - 0.6f) FinirRue();
                break;
            case Phase.Chute:
                tChute += Time.deltaTime;
                // un jouet qui passe sous la rue (puits de la bouche) est posé sur le quai du collecteur ; au bout de 9 s, tout le monde y va
                bool tous = true; int n = 0;
                foreach (var p in Proto25DPlayer.All)
                {
                    if (!p) continue;
                    bool dedans = p.transform.position.y < arriveeEgouts.y + 1.5f;
                    if (!dedans && (p.transform.position.y < yEgouts || tChute > 9f)) { p.TeleportTo(arriveeEgouts - p.right * 0.15f * n, true); dedans = true; if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped(); ToyCameraBlender34.Warped(); }
                    if (!dedans) tous = false; n++;
                }
                if (tous) EntrerEgouts();
                break;
        }
    }

    void PlacerAuDebutDeLaRue()
    {
        RetirerClesMaison();
        int i = 0;
        foreach (var p in Proto25DPlayer.All) { if (!p) continue; p.spawn = departRue - p.right * 0.15f * i; p.TeleportTo(p.spawn, true); i++; }
        if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped();
        ToyCameraBlender34.Warped();
    }

    void CommencerRue()
    {
        phase = Phase.Rue; tRue = 0f; titreT = Time.time;
        OmbresRue(true);
        ToyHud.Relancer();                                                            // nouveau compte à rebours pour le chapitre
        foreach (var p in Proto25DPlayer.All) if (p) p.spawn = departRue;
        if (camion) camion.Demarrer(this);
        Dire("LE CAMION EMPORTE LE CARTON DE HULO !");
    }

    /// Fin de la poursuite : vidéo des rats qui tirent le carton dans la bouche d'égout, puis on saute.
    void FinirRue()
    {
        ToyCameraBlender34.DefilementImpose = 0f; ToyPartyManager.HorsCadreFatal = false;
        ToyCineVideo.Jouer("cine05", () =>
        {
            rapt = ToyCineVideo.DerniereMontree;
            if (ToyCineVideo.DernierePassee && ToyCineVideo.Prete("cine05b")) { ArriverApresVideo(); return; }          // on a passé la 5 : la 5b aussi
            ToyCineVideo.Jouer("cine05b", () => { if (ToyCineVideo.DerniereMontree) ArriverApresVideo(); else { CommencerChute(); ToyCineVideo.Precharger("cine06"); } });
        });
    }

    /// La vidéo 5b a montré le saut dans la bouche : tout le monde est déjà sur le quai du collecteur.
    void ArriverApresVideo()
    {
        var pm = ToyPartyManager.Instance; if (pm) pm.RevenirTous(arriveeEgouts);
        int n = 0; foreach (var p in Proto25DPlayer.All) if (p) { p.TeleportTo(arriveeEgouts - p.right * 0.15f * n, true); n++; }
        if (couvercle) couvercle.enabled = false;
        if (couvercleVisuel) couvercleVisuel.SetActive(false);
        if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped();
        ToyCameraBlender34.Warped();
        EntrerEgouts();
    }

    void CommencerChute()
    {
        phase = Phase.Chute; tChute = 0f;
        ToyCameraBlender34.DefilementImpose = 0f; ToyPartyManager.HorsCadreFatal = false;
        var pm = ToyPartyManager.Instance; if (pm) pm.RevenirTous(new Vector3(-(xBouche - 1.2f), departRue.y, departRue.z));
        if (couvercle) couvercle.enabled = false;
        if (couvercleVisuel) couvercleVisuel.SetActive(false);
        if (camion) camion.LacherCarton(new Vector3(-xBouche, departRue.y, departRue.z), !rapt);
        Dire(rapt ? "LES RATS ONT EMPORTÉ HULO ! SAUTE !" : "LE CARTON DE HULO TOMBE DANS LES ÉGOUTS ! SAUTE !");
    }

    // 29/12/2026 : la rue de Mathis passe au-dessus des égouts (jusqu'à X 116) et son trottoir avant cachait le soleil de
    // ToyAmbiance (la lumière de face de la maison) : sous terre, la rue ne projette plus d'ombre ; on la lui rend dans la rue.
    readonly List<(Renderer r, UnityEngine.Rendering.ShadowCastingMode m)> ombresRue = new List<(Renderer, UnityEngine.Rendering.ShadowCastingMode)>();
    void OmbresRue(bool actives)
    {
        if (ombresRue.Count == 0)
        {
            var rue = GameObject.Find("Map_RT_Route");
            if (rue) foreach (var r in rue.GetComponentsInChildren<Renderer>(true)) ombresRue.Add((r, r.shadowCastingMode));
        }
        foreach (var o in ombresRue) if (o.r) o.r.shadowCastingMode = actives ? o.m : UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void EntrerEgouts()
    {
        phase = Phase.Egouts;
        OmbresRue(false);
        foreach (var p in Proto25DPlayer.All) if (p) p.spawn = arriveeEgouts;
        if (camion) camion.Partir();
        // le Rat King reconnaît Hulo, puis son souvenir (sauté aussi si on a passé la première)
        ToyCineVideo.Jouer("cine06", () => { if (ToyCineVideo.DernierePassee) SurvolEgouts(); else ToyCineVideo.Jouer("cine06b", SurvolEgouts); });
    }
    void SurvolEgouts()
    {
        Dire("LES ÉGOUTS : SUIS LE HULULEMENT DE HULO !");
        ToyIntroPartie.LancerEgouts();            // 01/01/2027 : survol des égouts (Hulo, le Rat King, les salles), puis 3, 2, 1
    }

    /// Appelé quand le carton de jouets est ouvert (aujourd'hui en le touchant ; demain à la fin du combat de boss).
    public static void Liberer()
    {
        var c = Instance; if (!c || c.phase == Phase.Liberes) return;
        c.phase = Phase.Liberes; ToyCineVideo.Precharger("cine10");
        c.Dire("HULO EST LIBRE ! FILE PAR L'ÉCHELLE !");
    }

    /// Après cine_ko_ratking puis cine10 : Hulo est sauvé, la partie se termine sur le podium.
    public static void FinirParVideo()
    {
        var c = Instance; if (!c) return;
        c.phase = Phase.Liberes; c.epilogueVu = true; ToyScreens.VerifierFin();
    }

    void Dire(string s) { message = s; messageT = Time.time; }

    // ------------------------------------------------------------------ titre, chrono de la rue, messages (style ToyHudKit, 31/12/2026)
    void OnGUI()
    {
        if (!ToyScreens.InGame || phase == Phase.Maison || ToyFinChapitre.Visible) return;
        if (ToyPartyManager.MasquerHud || ToyBoss.CinematicPlaying) return;
        float k = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k;
        float ta = Time.time - titreT;
        if (ta < 3.2f)
        {
            float a = Mathf.Clamp01(ta * 4f) * Mathf.Clamp01((3.2f - ta) * 3f);
            GUI.color = new Color(1, 1, 1, a);
            float pk = ToyHudKit.Back(ta / .35f);
            var st = new Rect(W / 2 - 330, 380, 660, 116); var m2 = GUI.matrix; ToyHudKit.Sca(pk, st.center); ToyHudKit.Rot(-3f, st.center);
            ToyHudKit.StickerSarcelle(st, 28f);
            ToyHudKit.Picto("truck", new Vector2(st.x + 74, st.center.y - 2), 84f);
            ToyHudKit.Texte(new Rect(st.x + 120, st.y - 4, st.width - 140, st.height), "CHAPITRE 2", 64, ToyHudKit.Cream, 10f);
            GUI.matrix = m2;
            ToyHudKit.Texte(new Rect(0, 512, W, 70), "LA DÉCHETTERIE", 50, ToyHudKit.Gold, 9f);
            var tg = new Rect(W / 2 - 430, 596, 860, 34);
            ToyHudKit.Etiquette(tg, "HULO EST DANS LE CAMION : RATTRAPE-LE SANS SORTIR DU CADRE !", 16, ToyHudKit.Cream, ToyHudKit.Ink);
            GUI.color = Color.white;
        }
        if (phase == Phase.Rue)
        {
            int s = Mathf.CeilToInt(RestantRue);
            var r = new Rect(W / 2 - 150, 200, 300, 64);
            ToyHudKit.StickerOr(r, 22f);
            ToyHudKit.Picto("truck", new Vector2(r.x + 46, r.center.y - 2), 50f);
            GUI.Label(new Rect(r.x + 78, r.y, r.width - 90, r.height - 4), "TIENS BON", ToyHudKit.St(ToyHudKit.Bungee, 26, ToyHudKit.Ink));
            float bat = s <= 10 ? 1f + .12f * Mathf.Pow(Mathf.Repeat(RestantRue, 1f), 6f) : 1f;
            var nr = new Rect(W / 2 - 150, 268, 300, 100); var m3 = GUI.matrix; ToyHudKit.Sca(bat, nr.center);
            ToyHudKit.Texte(nr, s.ToString(), 88, s <= 10 ? ToyHudKit.Red : ToyHudKit.Cream, 11f);
            GUI.matrix = m3;
        }
        float mt = Time.time - messageT;
        if (mt < 3.5f && ta > 3.0f)
        {
            float a = Mathf.Clamp01(mt * 5f) * Mathf.Clamp01((3.5f - mt) * 3f);
            GUI.color = new Color(1, 1, 1, a);
            ToyHudKit.Texte(new Rect(0, ToyPile.Y("message", 70f), W, 70), message, 38, ToyHudKit.Cream, 7f);
            GUI.color = Color.white;
        }
        GUI.matrix = m;
    }
}
