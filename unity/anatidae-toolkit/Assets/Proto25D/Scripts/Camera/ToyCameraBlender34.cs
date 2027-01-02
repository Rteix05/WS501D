/*
 ToyCameraBlender34 — caméra 3/4 fixe reprise de la vue Blender + poursuite façon SpeedRunners (10-11/12/2026).

 Vue : la vue 3D laissée dans blender/derniereversionrafael.blend (« User Perspective », objectif 50 mm), relevée par MCP :
   position (4,0294 ; -0,1867 ; 1,0495), visée sur le couloir de jeu en (5,04 ; 0,38 ; 0,89), rotation (82,16° ; 0° ; -60,72°).
   Conversion Blender (Z haut, main droite) -> Unity (Y haut, main gauche) du projet : Unity = (-x, z, -y)
   (vérifiée sur MECA_G1_Grappin_AvionRouge : Blender (4,25 ; 0,38 ; 1,25) = Unity (-4,25 ; 1,25 ; -0,38)).
   -> décalage caméra - point visé = (1,0106 ; 0,1595 ; 0,5667), rotation Unity (7,84° ; 240,72° ; 0°),
      champ vertical 44,1° en 16:9 (même champ horizontal que la vue Blender, 71,5°).

 Parcours et sens : chaque jouet a une avancée = ordre de sa zone (ToyCourseZone) × 1000 + position × sens de la zone.
 La caméra suit le jouet le plus avancé et prend le sens de sa zone : sur une portion « retour », elle pivote vers la vue
 miroir (yaw inversé, décalage symétrique), l'anticipation et le bord d'élimination s'inversent avec elle.
 Sans zone, option « demi-tour automatique » (le jouet de tête court durablement dans l'autre sens).

 Cadrage : en multi, la caméra essaie plusieurs reculs entre « zoom min » et « zoom max » et prend le premier qui garde
 tous les jouets dans le cadre (hauteur comprise), centrée verticalement entre eux. Si même le recul max ne suffit pas,
 elle reste sur le jouet de tête et le distancé sort par le bord arrière.
 Coop (18/12/2026) : la caméra se place au milieu des deux jouets et dézoome jusqu'à « recul max coop » pour les garder
 tous les deux, sans défilement automatique. Au-delà de « écart max coop », elle reprend le jouet de tête et le distancé
 sort du cadre : -1 PV et retour par le fil.
 Vue arrière (18/12/2026) : en coop, quand un jouet passe au-dessus d'un meuble et l'autre en dessous (lit), la caméra
 passe derrière eux, un peu en hauteur, et regarde vers l'avant du parcours (vue à la troisième personne façon GTA) :
 chacun voit son chemin sans que le meuble le cache. Elle revient à la vue 3/4 quand ils se retrouvent au même niveau.
 Pendant la vue arrière, personne n'est éliminé hors cadre (au-delà de l'écart max coop, on repasse en vue 3/4).

 Défilement façon SpeedRunners (solo, coop et OUT!) : après un délai, la caméra avance seule et accélère ; un jouet qui
 traîne sort par le bord arrière ou le bas. ToyPartyManager applique la règle du mode : -1 PV + fil de remontage (solo /
 coop), OUT! (versus). Le test de sortie est IsOutOfFrame (bord arrière selon le sens, bas, derrière l'objectif).

 Actif = le CinemachineBrain est coupé (la caméra diorama Cinemachine reprend la main si on décoche « actif »).
*/
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

[DefaultExecutionOrder(200)]          // après les jouets, le gestionnaire de partie et ToyCameraManager
public class ToyCameraBlender34 : MonoBehaviour
{
    [Tooltip("Coché : vue 3/4 Blender + poursuite. Décoché : caméra diorama Cinemachine d'avant")] public bool actif = true;

    [Header("Vue 3/4 (relevée dans Blender, convertie en Unity)")]
    [Tooltip("Position de la caméra par rapport au point visé (m, repère Unity)")] public Vector3 positionOffset = new Vector3(1.0106f, 0.1595f, 0.5667f);
    [Tooltip("Rotation fixe de la caméra (°, repère Unity)")] public Vector3 rotationEuler = new Vector3(7.840f, 240.720f, 0f);
    [Tooltip("Champ de vision vertical (°)")] public float fieldOfView = 44.1f;
    [Tooltip("Hauteur du point visé au-dessus des pieds du jouet (m)")] public float pivotHeight = 0.12f;
    public float nearClip = 0.02f;

    [Header("Suivi")]
    [Tooltip("Lissage le long du couloir et en profondeur (s)")] public float smoothTime = 0.22f;
    [Tooltip("Lissage vertical (s) : la caméra suit le dernier sol touché, les sauts sont absorbés")] public float verticalSmoothTime = 0.45f;
    [Tooltip("Anticipation devant le jouet, dans le sens de la course (m)")] public float lookAhead = 0.22f;
    [Tooltip("Vitesse (m/s) à laquelle l'anticipation est complète")] public float lookAheadFullSpeed = 0.9f;
    [Tooltip("Lissage de l'anticipation (s)")] public float lookAheadSmooth = 0.35f;
    [Tooltip("Au-delà de cette distance (m), la caméra se replace d'un coup (téléportation, reprise)")] public float snapDistance = 3f;
    [Tooltip("Le lissage raccourcit avec la vitesse du jouet : lissage / (1 + vitesse × …)")] public float rattrapageVitesse = 2.5f;
    [Tooltip("Le jouet de tête n'est jamais à moins de … du bord de l'image (la caméra est recalée)")] [Range(0f, 0.3f)] public float bordSecurite = 0.08f;

    [Header("Cadrage des éléments de jeu (11/12/2026)")]
    [Tooltip("Les points de grappin à portée sont gardés dans le cadre (zoom arrière et recentrage vertical)")] public bool cadrerGrappins = true;
    [Tooltip("Points de grappin cadrés jusqu'à … m devant le jouet de tête (portée du grappin = 1,15)")] public float grappinDevant = 1.2f;
    [Tooltip("… et jusqu'à … m derrière lui")] public float grappinDerriere = 0.3f;
    [Tooltip("… et jusqu'à … m au-dessus de ses pieds")] public float grappinHauteurMax = 1.3f;
    [Tooltip("Les grappins peuvent remonter la visée d'au plus … m (le jouet reste prioritaire)")] public float grappinDecalageMax = 0.12f;
    [Tooltip("Au grappin : la visée monte vers l'ancre (0 = reste sur le jouet, 1 = sur l'ancre)")] [Range(0f, 1f)] public float grappinSuiviAncre = 0.45f;
    [Tooltip("Au grappin : la visée monte d'au plus … m au-dessus du cadrage normal")] public float grappinMonteeMax = 0.45f;
    [Tooltip("Sur le treillis : part de la hauteur du jouet que la visée garde au-dessus de lui (1 = centré sur lui)")] [Range(0f, 2f)] public float grimpeSuivi = 1f;
    [Tooltip("Marge d'écran minimale autour du JOUET (prioritaire sur tout le reste)")] [Range(0f, 0.35f)] public float margeJoueur = 0.15f;
    [Tooltip("Part de la hauteur d'un saut suivie par la caméra (0 = ne suit pas les sauts, 1 = suit tout)")] [Range(0f, 1f)] public float suiviSaut = 0.5f;
    [Tooltip("Rotation de la vue autour du jouet (°) : 0 = vue Blender ; vers 30-60 = plus de profil (on voit mieux le parcours de gauche à droite)")] [Range(-30f, 70f)] public float yawVersProfil = 0f;

    [Header("Cadrage (zoom = recul × décalage) : jouets + éléments de jeu, en solo comme en multi")]
    [Tooltip("Recul quand les jouets sont groupés (zoom min)")] public float reculMin = 1f;
    [Tooltip("Recul maximal pour garder tout le monde (zoom max)")] public float reculMax = 1.8f;
    [Tooltip("Nombre de reculs essayés entre min et max")] [Range(2, 12)] public int reculEssais = 6;
    [Tooltip("Marge d'écran gardée autour des points de grappin (fraction)")] [Range(0f, 0.3f)] public float margeCadrage = 0.06f;
    [Tooltip("Le centre du cadre recule au plus de … m derrière le jouet de tête (priorité au premier)")] public float reculCentreMax = 0.45f;
    [Tooltip("Lissage du zoom (s)")] public float zoomSmooth = 0.5f;

    [Header("Coop : cadrer les deux jouets (18/12/2026)")]
    [Tooltip("En coop, la caméra se centre entre les jouets et dézoome pour les garder tous (sinon : priorité au jouet de tête)")] public bool coopCadrerTous = true;
    [Tooltip("Recul maximal en coop (zoom max quand les jouets s'écartent)")] public float reculMaxCoop = 2.4f;
    [Tooltip("Écart maximal le long du parcours (m) : au-delà, la caméra reprend le jouet de tête et le distancé revient par le fil")] public float ecartMaxCoop = 2.2f;
    [Tooltip("En coop, la caméra défile aussi seule (décoché : elle suit les jouets)")] public bool defilementCoop = false;

    [Header("Coop : vue arrière quand un jouet passe dessus et l'autre dessous (18/12/2026)")]
    [Tooltip("Vue de derrière, façon troisième personne, quand les deux jouets sont à des hauteurs différentes")] public bool vueArriere = true;
    [Tooltip("Écart de hauteur entre les pieds des jouets (m) qui déclenche la vue arrière")] public float vueArriereEcartHauteur = 0.35f;
    [Tooltip("Temps (s) avec cet écart avant de passer en vue arrière")] public float vueArriereDelai = 0.25f;
    [Tooltip("Durée de la bascule entre les deux vues (s)")] public float vueArriereTransition = 0.8f;
    [Tooltip("Distance minimale derrière le milieu des jouets (m)")] public float vueArriereDistance = 1.1f;
    [Tooltip("La caméra reste au moins … m derrière le jouet le plus en retard")] public float vueArriereMarge = 0.55f;
    [Tooltip("Hauteur de la caméra au-dessus du point visé (m)")] public float vueArriereHauteur = 0.42f;
    [Tooltip("Décalage de la caméra vers le côté du joueur (m) : 0 = pile dans l'axe du couloir")] public float vueArriereCote = 0.12f;
    [Tooltip("Champ de vision vertical en vue arrière (°)")] public float vueArriereFov = 62f;
    [Tooltip("Espace gardé au-dessus de la tête du jouet du haut (m) : on voit le « ciel » et les points d'ancrage")] public float vueArriereCiel = 0.5f;
    [Tooltip("Espace gardé sous les pieds du jouet du bas (m) : il reste au-dessus de la barre de progression du HUD")] public float vueArriereSol = 0.16f;
    [Tooltip("Les points de grappin devant les jouets agrandissent le cadre vers le haut, jusqu'à … m au-dessus du jouet du haut")] public float vueArriereGrappinMax = 1.0f;
    float rearW, rearWVel, splitT, calmT; bool rearOn, rearApplied, rearInit; Vector3 gamePos, rearPos, rearVel;
    /// Vue arrière en cours (0 = vue 3/4, 1 = vue de derrière).
    public static float RearWeight => Live ? instance.rearW : 0f;

    [Header("Vue plongeante (escalier) : la caméra monte et regarde vers le bas (18/12/2026)")]
    [Tooltip("Vue plongeante dans l'escalier de l'étage (palier + volée), réglée dans le code")] public bool plongeeEscalier = true;
    [Tooltip("Zones en plus (boîtes orientées, repère du monde) où la caméra plonge quand le jouet de tête y est")] public PlongeeZone[] zonesPlongee = new PlongeeZone[0];
    static readonly PlongeeZone[] zonesEscalier = { PlongeeZone.Palier, PlongeeZone.Escalier };
    [Tooltip("Durée de la bascule vers la vue plongeante et retour (s)")] public float plongeeLissage = 0.35f;
    float plongeeW, plongeeVel, plPitch, plAhead, plDown, plYaw, plRecul = 1f;
    [System.Serializable] public struct PlongeeZone
    {
        public string nom;
        [Tooltip("Centre de la boîte (monde)")] public Vector3 centre;
        [Tooltip("Taille de la boîte (dans son repère)")] public Vector3 taille;
        [Tooltip("Rotation de la boîte (°) : penchée comme la volée de marches")] public Vector3 rotation;
        [Tooltip("Plongée ajoutée à la vue 3/4 (°)")] public float plongee;
        [Tooltip("La visée part de … m devant le jouet, dans le sens du parcours")] public float devant;
        [Tooltip("… et de … m sous ses pieds (on voit les marches suivantes)")] public float dessous;
        [Tooltip("Recul multiplié par … (vue plus large)")] public float recul;
        [Tooltip("La caméra tourne de … ° vers le profil (on voit la volée de côté, la barrière ne passe plus devant)")] public float profil;
        public bool Contient(Vector3 p) { var l = Quaternion.Inverse(Quaternion.Euler(rotation)) * (p - centre); return Mathf.Abs(l.x) <= taille.x * 0.5f && Mathf.Abs(l.y) <= taille.y * 0.5f && Mathf.Abs(l.z) <= taille.z * 0.5f; }
        /// Palier avant la descente (cartons de repli + barrière bébé, X -11,1 à -12,35) : la caméra plonge DÈS l'approche,
        /// sinon on est sur la barrière sans voir les marches derrière elle (retour de test du 18/12/2026).
        public static PlongeeZone Palier => new PlongeeZone { nom = "Palier avant l'escalier (cartons, barrière)", centre = new Vector3(-11.72f, 0.45f, -1.95f),
            taille = new Vector3(1.25f, 1.1f, 1.5f), rotation = Vector3.zero, plongee = 28f, devant = 0.45f, dessous = 0.2f, recul = 1.6f, profil = 35f };
        /// Volée de l'étage vers le couloir du bas : marches de X -12,3 à -15,3 (Unity), de Y 0 à -2,6, couloir Z -1,4 à -2,45.
        /// La boîte suit la pente et couvre de 25 cm sous les marches à 1,35 m au-dessus (les sauts) : pas le couloir du bas, dessous.
        public static PlongeeZone Escalier => new PlongeeZone { nom = "Escalier étage -> couloir du bas", centre = new Vector3(-14.16f, -0.88f, -1.95f),
            taille = new Vector3(4.8f, 1.6f, 1.5f), rotation = new Vector3(0f, 0f, 40.9f), plongee = 28f, devant = 0.15f, dessous = 0.08f, recul = 1.6f, profil = 35f };
    }

    [Header("Défilement automatique façon SpeedRunners")]
    [Tooltip("En OUT! (versus)")] public bool autoScrollVersus = true;
    [Tooltip("En solo / coop (sortie du cadre = -1 PV + fil de remontage)")] public bool autoScrollSoloCoop = true;
    [Tooltip("En SOLO seulement (17/12/2026 : décoché, la caméra suit le jouet et ne part pas devant quand on s'arrête)")] public bool autoScrollSolo = false;
    [Tooltip("Délai avant que la caméra commence à avancer seule, en début de manche / après une reprise (s)")] public float scrollDelai = 2f;
    [Tooltip("Vitesse de départ du défilement (m/s ; course de Cosmo = 0,6)")] public float scrollVitesseDepart = 0.25f;
    [Tooltip("Accélération du défilement (m/s par seconde de manche)")] public float scrollAcceleration = 0.008f;
    [Tooltip("Vitesse maximale du défilement (m/s)")] public float scrollVitesseMax = 0.5f;
    [Tooltip("La caméra ne revient jamais en arrière dans le sens du parcours")] public bool pasDeRetourEnArriere = true;
    [Tooltip("Le défilement ne démarre qu'après le premier vrai déplacement du jouet de tête (m parcourus)")] public float scrollDemarrage = 0.25f;
    [Tooltip("Pause du défilement après un retour par le fil ou une téléportation (s)")] public float scrollPauseApresRappel = 1.5f;
    [Tooltip("La caméra n'est jamais à plus de … m devant le jouet de tête (elle ne part pas dans le décor)")] public float avanceMax = 1.0f;

    [Header("Sens du parcours")]
    [Tooltip("Durée de la rotation de la caméra lors d'un changement de sens (s)")] public float demiTourDuree = 0.7f;
    [Tooltip("Sans zone de parcours sous le jouet de tête : se retourner quand il court durablement dans l'autre sens")] public bool demiTourAuto = false;
    [Tooltip("Demi-tour auto : vitesse moyenne (m/s) dans l'autre sens")] public float demiTourVitesse = 0.3f;
    [Tooltip("Demi-tour auto : lissage de la vitesse moyenne (s)")] public float demiTourMoyenne = 0.5f;
    [Tooltip("Demi-tour auto : temps dans l'autre sens avant de se retourner (s)")] public float demiTourDelai = 0.35f;

    [Header("Élimination hors cadre (lue par ToyPartyManager)")]
    [Tooltip("Sortir par le bas du cadre élimine")] public bool eliminerParLeBas = true;
    [Tooltip("Sortir par l'avant ou le haut élimine aussi (sinon seuls l'arrière et le bas comptent)")] public bool eliminerAvantEtHaut = false;

    [Header("Collision")]
    [Tooltip("Décoché (défaut) : la caméra garde son recul et les murs qui cachent les jouets s'effacent (trame). Coché : la caméra reste dans la pièce (glisse le long du couloir, puis se rapproche)")] public bool collisionMurs = false;
    public float rayonCollision = 0.06f;
    [Tooltip("Distance minimale caméra -> point visé (m)")] public float distanceMini = 0.35f;
    [Tooltip("Coché : un mur de bout de pièce (départ contre le mur de la chambre) fait tourner la caméra autour du jouet au lieu de passer derrière")] public bool contournerMursDeBout = true;
    [Tooltip("Rotation maximale autour du jouet pour contourner un mur de bout (°)")] [Range(10f, 90f)] public float orbiteMax = 75f;
    [Tooltip("Lissage de cette rotation (s)")] public float orbiteLissage = 0.45f;
    float orbit, orbitVel;
    readonly RaycastHit[] wallHits = new RaycastHit[16];

    /// Un mur « de bout » (perpendiculaire au couloir) coupe-t-il le segment point visé -> caméra ?
    bool EndWallBetween(Vector3 from, Vector3 offset, Vector3 R)
    {
        float len = offset.magnitude; if (len < 1e-4f) return false;
        Vector3 dir = offset / len;
        int n = Physics.SphereCastNonAlloc(from, rayonCollision, dir, wallHits, len, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = wallHits[i];
            if (h.collider && h.distance > 0f && ToyCameraColliders.IsWall(h.collider) && Mathf.Abs(Vector3.Dot(h.normal, R)) > 0.6f) return true;
        }
        return false;
    }

    Camera cam; CinemachineBrain brain;
    bool imposeAvant;
    Vector3 vel; float yVel, lookVel, look, recul = 1f, reculVel, anchorProg, roundTime, mirror, mirrorVel, flipT, startProg, pauseT; bool init, started;
    Proto25DPlayer followed; Vector3 framePoint, fwdScreen = Vector3.right; Matrix4x4 targetVP = Matrix4x4.identity; bool hasTarget;
    class Track { public ToyCourseZone zone; public float avg, travel = 1f; }
    readonly Dictionary<Proto25DPlayer, Track> tracks = new Dictionary<Proto25DPlayer, Track>();
    readonly List<Proto25DPlayer> inPlay = new List<Proto25DPlayer>();
    readonly List<Vector3> fitPts = new List<Vector3>(), softPts = new List<Vector3>();

    static ToyCameraBlender34 instance;
    static bool Live => instance && instance.actif && instance.isActiveAndEnabled;
    /// Sens de progression actuel (+1 = vers « right », -1 = portion retour).
    public static float Dir { get; private set; } = 1f;
    /// Jouet suivi par la caméra (null si la caméra 3/4 est coupée).
    public static Proto25DPlayer Leader => Live ? instance.followed : null;
    /// La caméra défile seule en ce moment.
    public static bool Scrolling { get; private set; }
    /// Chapitre 2, poursuite du camion (29/12/2026) : > 0 = la caméra avance seule à cette vitesse (m/s), dès maintenant,
    /// même si le jouet de tête traîne (elle peut le dépasser : il sort alors par le bord arrière).
    public static float DefilementImpose;
    /// Cinématique (boss) : pose de caméra imposée, mélangée avec la pose de jeu selon CineWeight (0..1).
    /// Boss en combat (29/12/2026) : il donne chaque image ses pieds et sa tête, gardés dans le cadre si possible (recul).
    public static Vector3 BossPieds, BossTete; public static float BossVu = -9f;
    public static void CadrerBoss(Vector3 pieds, Vector3 tete) { BossPieds = pieds; BossTete = tete; BossVu = Time.time; }
    public static float CineWeight; public static Vector3 CinePos; public static Quaternion CineRot = Quaternion.identity; public static float CineFov = 40f;
    /// Point du couloir au centre du cadre (pour ramener un jouet sorti par le fil).
    public static Vector3? FramePoint => Live && instance.followed ? instance.framePoint : (Vector3?)null;

    /// Jouets téléportés (nouvelle manche, rappel, porte) : la caméra se replace d'un coup.
    public static void Warped() { if (instance) { instance.init = false; instance.tracks.Clear(); instance.pauseT = instance.scrollPauseApresRappel; } }
    /// Nouvelle manche ou retour au point de reprise : sens remis vers l'avant, défilement relancé après le délai.
    public static void NewRound()
    {
        Dir = 1f; if (!instance) return;
        instance.init = false; instance.roundTime = 0f; instance.tracks.Clear(); instance.started = false;
    }

    /// Avancée d'un jouet sur le parcours (ordre de sa zone × 1000 + position × sens).
    public static float Progress(Proto25DPlayer p)
    {
        if (!instance) return Vector3.Dot(p.transform.position, p.right);
        var t = instance.TrackOf(p);
        float along = Vector3.Dot(p.transform.position, p.right);
        return t.zone ? t.zone.ordre * 1000f + along * t.zone.sens : along;
    }

    /// Le point est-il sorti du cadre ? Jugé sur le cadre VISÉ par la caméra (pas sur l'image en retard du lissage).
    /// Jouet de tête : seulement s'il est rattrapé par l'arrière pendant le défilement (jamais pour être allé trop vite).
    /// Autres jouets : bord arrière selon le sens du parcours, bas (option), derrière l'objectif ; avant / haut en option.
    public static bool IsOutOfFrame(Vector3 world, float margin, bool isLeader = false)
    {
        if (!Live || !instance.cam || !instance.hasTarget) return false;
        Vector4 c = instance.targetVP * new Vector4(world.x, world.y, world.z, 1f);
        bool fwdRight = instance.fwdScreen.x >= 0f;
        if (ToyBoss.CinematicPlaying) return false;                    // pendant une cinématique : personne n'est éliminé
        if (instance.rearW > 0.3f) return false;                       // vue arrière (coop dessus / dessous) : les bords ne veulent plus rien dire
        if (c.w <= 0f) return !isLeader || Scrolling;                 // derrière l'objectif : distancé
        float x = (c.x / c.w + 1f) * 0.5f, y = (c.y / c.w + 1f) * 0.5f;
        bool back = fwdRight ? x < -margin : x > 1f + margin;
        if (isLeader) return Scrolling && back;
        bool front = fwdRight ? x > 1f + margin : x < -margin;
        bool low = y < -margin, high = y > 1f + margin;
        return back || (instance.eliminerParLeBas && low) || (instance.eliminerAvantEtHaut && (front || high));
    }

    void OnEnable() { init = false; instance = this; }
    void OnDisable() { if (brain) brain.enabled = true; ToyOcclusionFader.WallsRequested = false; }

    Track TrackOf(Proto25DPlayer p)
    {
        if (!tracks.TryGetValue(p, out var t)) tracks[p] = t = new Track { travel = Dir };
        return t;
    }

    float WallDistance(Vector3 from, Vector3 to, out Vector3 dir, out float len)
    {
        Vector3 d = to - from; len = d.magnitude; dir = d / Mathf.Max(1e-4f, len);
        int n = Physics.SphereCastNonAlloc(from, rayonCollision, dir, wallHits, len, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
        float best = len;
        for (int i = 0; i < n; i++) if (wallHits[i].collider && ToyCameraColliders.IsWall(wallHits[i].collider) && wallHits[i].distance > 0f) best = Mathf.Min(best, wallHits[i].distance);
        return best;
    }

    static float FeetY(Proto25DPlayer p) { float y = p.transform.position.y; return p.IsGrounded ? y : Mathf.Min(p.GroundY, y); }

    void LateUpdate()
    {
        if (!cam) { var cm = ToyCameraManager.Instance; cam = cm && cm.outputCamera ? cm.outputCamera : Camera.main; if (cam) brain = cam.GetComponent<CinemachineBrain>(); }
        if (!cam) return;
        if (brain) brain.enabled = !actif;
        ToyOcclusionFader.WallsRequested = actif && !collisionMurs;
        if (!actif) { init = false; return; }
        cam.fieldOfView = fieldOfView; cam.nearClipPlane = nearClip;

        var party = ToyPartyManager.Instance;
        bool versus = party && party.mode == ToyPartyManager.Mode.OutVersus;
        float dt = Time.deltaTime;
        if (ToyBoss.CinematicPlaying) pauseT = Mathf.Max(pauseT, scrollPauseApresRappel);   // le défilement attend la fin de la cinématique
        if (started) { if (pauseT > 0f) pauseT -= dt; else roundTime += dt; }   // le chrono du défilement attend le premier pas

        // zones et sens de course de chaque jouet
        float kAvg = 1f - Mathf.Exp(-dt / Mathf.Max(0.05f, demiTourMoyenne));
        inPlay.Clear();
        foreach (var p in Proto25DPlayer.All)
        {
            var t = TrackOf(p);
            bool playing = !party || party.InPlay(p);                                   // (pas pendant le fil de remontage)
            var z = playing ? ToyCourseZone.At(p.transform.position + Vector3.up * 0.02f) : null; if (z) t.zone = z;
            float v = Vector3.Dot(p.Velocity, p.right); t.avg += (v - t.avg) * kAvg;
            if (t.avg > demiTourVitesse) t.travel = 1f; else if (t.avg < -demiTourVitesse) t.travel = -1f;
            if (playing) inPlay.Add(p);
        }

        // jouet de tête : la plus grande avancée sur le parcours (petite hystérésis pour ne pas changer de cadre au moindre écart)
        Proto25DPlayer leader = null; float best = float.MinValue;
        foreach (var p in inPlay) { float a = Progress(p) + (p == followed ? 0.05f : 0f); if (a > best) { best = a; leader = p; } }
        if (!leader) { if (followed) leader = followed; else return; }
        followed = leader;
        var lt = TrackOf(leader);
        Vector3 R = leader.right, D = leader.depth, lp = leader.transform.position;

        // sens : celui de la zone du jouet de tête ; sans zone, demi-tour automatique (option)
        float wantDir = lt.zone ? Mathf.Sign(lt.zone.sens) : (init ? Dir : 1f);   // replacé hors zone : sens normal
        if (!lt.zone && demiTourAuto && lt.travel != Dir) { flipT += dt; if (flipT >= demiTourDelai) wantDir = lt.travel; } else flipT = 0f;
        if (wantDir != Dir) { Dir = wantDir; flipT = 0f; anchorProg = Vector3.Dot(lp, R) * Dir; }
        if (!init) { mirror = Dir < 0 ? 1f : 0f; mirrorVel = 0f; }
        mirror = Mathf.SmoothDamp(mirror, Dir < 0 ? 1f : 0f, ref mirrorVel, demiTourDuree * 0.35f);

        // coop : on cadre les deux jouets (centre au milieu, zoom jusqu'à reculMaxCoop) tant qu'ils restent assez proches
        bool coop = coopCadrerTous && party && party.mode == ToyPartyManager.Mode.Coop && inPlay.Count > 1;
        float tailCut = coop ? ecartMaxCoop : reculCentreMax * 4f, maxRecul = coop ? Mathf.Max(reculMax, reculMaxCoop) : reculMax;

        // centre du cadre (coordonnée « prog » = position le long du couloir × sens) : jouet de tête, reculé vers les autres
        float leadProg = Vector3.Dot(lp, R) * Dir, tailProg = leadProg;
        float minFeet = FeetY(leader), maxFeet = minFeet;
        foreach (var p in inPlay)
        {
            float a = Vector3.Dot(p.transform.position, R) * Dir;
            if (leadProg - a > tailCut) continue;                                     // trop loin derrière : plus cadré
            if (a < tailProg) tailProg = a;
            float fy = FeetY(p); minFeet = Mathf.Min(minFeet, fy); maxFeet = Mathf.Max(maxFeet, fy);
        }
        float centerProg = leadProg - (coop ? (leadProg - tailProg) * 0.5f : Mathf.Min((leadProg - tailProg) * 0.5f, reculCentreMax));

        if (!init && !started) startProg = leadProg;
        if (!started && Mathf.Abs(leadProg - startProg) > scrollDemarrage) started = true;
        bool solo = party && party.mode == ToyPartyManager.Mode.Solo;
        bool coopMode = party && party.mode == ToyPartyManager.Mode.Coop;
        Scrolling = (versus ? autoScrollVersus : solo ? autoScrollSolo : coopMode && coopCadrerTous ? autoScrollSoloCoop && defilementCoop : autoScrollSoloCoop) && started && pauseT <= 0f && roundTime > scrollDelai;
        bool impose = DefilementImpose > 0f && !ToyBoss.CinematicPlaying;
        if (impose) Scrolling = true;
        if (versus || Scrolling)
        {
            if (!init || (impose && !imposeAvant)) anchorProg = centerProg;
            float speed = impose ? DefilementImpose : Scrolling ? Mathf.Min(scrollVitesseMax, scrollVitesseDepart + scrollAcceleration * (roundTime - scrollDelai)) : 0f;
            float floor = pasDeRetourEnArriere ? anchorProg : float.MinValue;
            anchorProg = Mathf.Max(floor + speed * dt, impose ? Mathf.Min(centerProg, anchorProg + reculCentreMax) : centerProg);
            if (!impose) anchorProg = Mathf.Min(anchorProg, leadProg + avanceMax);       // jamais loin devant le jouet
            centerProg = anchorProg;
        }
        imposeAvant = impose;

        // anticipation dans le sens de la course (en défilement : seulement vers l'avant du parcours)
        float vx = Vector3.Dot(leader.Velocity, R);
        float wantLook = (coop ? 0.5f : 1f) * lookAhead * Mathf.Clamp(vx / Mathf.Max(0.01f, lookAheadFullSpeed), -1f, 1f);
        if (Scrolling) wantLook = Mathf.Max(wantLook * Dir, 0f) * Dir;
        look = Mathf.SmoothDamp(look, wantLook, ref lookVel, lookAheadSmooth);

        // points du cadre : les jouets (prioritaires, marge « margeJoueur »), puis les points de grappin à portée (si possible)
        fitPts.Clear(); softPts.Clear();
        float headTop = float.MinValue;
        foreach (var p in inPlay)
        {
            Vector3 b = p.transform.position;
            if (leadProg - Vector3.Dot(b, R) * Dir > tailCut) continue;
            fitPts.Add(b + Vector3.up * 0.02f); fitPts.Add(b + Vector3.up * 0.16f);
            headTop = Mathf.Max(headTop, b.y + 0.16f);
        }
        float gTop = float.MinValue;
        if (cadrerGrappins && leader.grapplePoints != null)
            foreach (var g in leader.grapplePoints)
            {
                if (!g || !g.gameObject.activeInHierarchy) continue;
                Vector3 gp = g.position;
                float da = Vector3.Dot(gp, R) * Dir - leadProg, dh = gp.y - FeetY(leader);
                if (da > grappinDevant || da < -grappinDerriere || dh > grappinHauteurMax || dh < -0.3f) continue;
                if (Mathf.Abs(Vector3.Dot(gp - lp, D)) > 0.6f) continue;               // autre couloir de jeu
                softPts.Add(gp); gTop = Mathf.Max(gTop, gp.y);
            }
        if (Time.time - BossVu < 0.25f && Mathf.Abs(Vector3.Dot(BossPieds, R) * Dir - leadProg) < 2.4f) { softPts.Add(BossPieds); softPts.Add(BossTete); }
        float groundMid = (minFeet + maxFeet) * 0.5f;
        // hauteur visée : le sol (les petits sauts sont absorbés), + une part de la hauteur des sauts, + un léger décalage vers les grappins
        float lift = 0f;
        foreach (var p in inPlay) lift = Mathf.Max(lift, p.transform.position.y - FeetY(p));
        float pivotY = groundMid + pivotHeight + lift * suiviSaut;
        if (gTop > float.MinValue) pivotY += Mathf.Clamp((gTop - pivotY) * 0.5f, 0f, grappinDecalageMax);
        // au grappin (18/12/2026) : la caméra monte avec le jouet, entre lui et l'ancre, pour qu'on voie la corde,
        // l'ancre et où il va. Le lissage vertical fait la transition, à l'accroche comme au lâcher.
        float montee = 0f;
        foreach (var p in inPlay)
        {
            if (!p.IsGrappling || !p.Anchor) continue;
            float yToy = p.transform.position.y + pivotHeight, yAnc = p.Anchor.position.y;
            montee = Mathf.Max(montee, Mathf.Lerp(yToy, yAnc, grappinSuiviAncre) - pivotY);
            softPts.Add(p.Anchor.position);
        }
        pivotY += Mathf.Clamp(montee, 0f, grappinMonteeMax);
        // sur le treillis (18/12/2026) : la caméra suit la montée du jouet (sinon il sortait par le haut de l'image)
        float grimpe = 0f;
        foreach (var p in inPlay)
            if (p.IsClimbing) grimpe = Mathf.Max(grimpe, p.transform.position.y + pivotHeight * grimpeSuivi - pivotY);
        pivotY += Mathf.Max(grimpe, 0f);
        Vector3 pivot = R * (centerProg * Dir + look) + D * Vector3.Dot(lp, D) + Vector3.up * pivotY;
        framePoint = R * (centerProg * Dir) + D * Vector3.Dot(lp, D) + Vector3.up * groundMid;

        // vue 3/4 et son miroir (sens retour) : la caméra pivote autour du point visé
        Quaternion yawQ = Quaternion.AngleAxis(-yawVersProfil * Mathf.Sign(Vector3.Dot(R, Vector3.left) + 1e-4f), Vector3.up);
        Vector3 off0 = yawQ * positionOffset, off1 = off0 - 2f * Vector3.Dot(off0, R) * R;
        Vector3 offset = Vector3.Slerp(off0, off1, mirror);
        Quaternion q0 = yawQ * Quaternion.Euler(rotationEuler);
        Vector3 f0 = q0 * Vector3.forward, u0 = q0 * Vector3.up;
        Quaternion q1 = Quaternion.LookRotation(f0 - 2f * Vector3.Dot(f0, R) * R, u0 - 2f * Vector3.Dot(u0, R) * R);
        Quaternion rot = Quaternion.Slerp(q0, q1, mirror);

        // escalier : vue plongeante. La caméra monte autour du point visé et regarde vers le bas, la visée part devant et
        // sous le jouet : on voit les marches à venir au lieu du plancher de l'étage et de la barrière (18/12/2026)
        float wantPl = 0f;
        for (int zi = 0, zn = (plongeeEscalier ? zonesEscalier.Length : 0) + (zonesPlongee != null ? zonesPlongee.Length : 0); zi < zn; zi++)
        {
            var z = plongeeEscalier && zi < zonesEscalier.Length ? zonesEscalier[zi] : zonesPlongee[zi - (plongeeEscalier ? zonesEscalier.Length : 0)];
            if (z.Contient(lp + Vector3.up * 0.05f)) { wantPl = 1f; plPitch = z.plongee; plAhead = z.devant; plDown = z.dessous; plRecul = Mathf.Max(1f, z.recul); plYaw = z.profil; break; }
        }
        plongeeW = init ? Mathf.SmoothDamp(plongeeW, wantPl, ref plongeeVel, plongeeLissage) : wantPl;
        if (!init) plongeeVel = 0f;
        if (plongeeW > 0.001f)
        {
            var yq = Quaternion.AngleAxis(-plYaw * plongeeW * Mathf.Sign(Vector3.Dot(R, Vector3.left) + 1e-4f), Vector3.up);
            offset = yq * offset; rot = yq * rot;
            var pq = Quaternion.AngleAxis(plPitch * plongeeW, rot * Vector3.right);
            offset = pq * offset * Mathf.Lerp(1f, plRecul, plongeeW); rot = pq * rot;
            pivot += (R * (Dir * plAhead) + Vector3.down * plDown) * plongeeW;
        }

        // mur de bout de pièce entre le jouet et la caméra (départ contre le mur gauche de la chambre) : la caméra
        // tourne autour du jouet (vue plus de profil) au lieu de passer derrière le mur, puis revient à la vue 3/4 (17/12/2026)
        if (contournerMursDeBout)
        {
            float rTest = init ? Mathf.Max(recul, reculMin) : reculMin, wantOrbit = 0f;
            if (EndWallBetween(pivot, offset * rTest, R))
            {
                float s = Mathf.Abs(Vector3.Dot(Quaternion.AngleAxis(10f, Vector3.up) * offset, R)) < Mathf.Abs(Vector3.Dot(offset, R)) ? 1f : -1f;
                wantOrbit = orbiteMax * s;
                for (float a = 10f; a < orbiteMax; a += 10f)
                    if (!EndWallBetween(pivot, Quaternion.AngleAxis(a * s, Vector3.up) * offset * rTest, R)) { wantOrbit = a * s; break; }
            }
            orbit = init ? Mathf.SmoothDamp(orbit, wantOrbit, ref orbitVel, orbiteLissage) : wantOrbit;
            if (!init) orbitVel = 0f;
            if (Mathf.Abs(orbit) > 0.01f) { var oq = Quaternion.AngleAxis(orbit, Vector3.up); offset = oq * offset; rot = oq * rot; }
        }

        // zoom : le plus petit recul qui garde tous les jouets cadrés (pieds et tête) ; sinon le max (le distancé sort)
        float wantRecul = -1f, playersOnly = -1f;
        for (int i = 0, n = coop ? reculEssais * 2 : reculEssais; i < n; i++)
        {
            float r = Mathf.Lerp(reculMin, maxRecul, i / (float)(coop ? reculEssais * 2 - 1 : reculEssais - 1));
            Vector3 cp = (coop ? CenterY(fitPts, pivot, offset, r, rot) : pivot) + offset * r;
            if (!Fits(fitPts, cp, rot, margeJoueur)) continue;
            if (playersOnly < 0f) playersOnly = r;
            if (softPts.Count == 0 || Fits(softPts, cp, rot, margeCadrage)) { wantRecul = r; break; }
        }
        // les grappins ne font jamais reculer de plus de 30 % par rapport au cadrage des seuls jouets
        if (wantRecul < 0f || (playersOnly > 0f && wantRecul > playersOnly * 1.15f)) wantRecul = playersOnly > 0f ? playersOnly : maxRecul;
        if (!init) { recul = wantRecul; reculVel = 0f; }
        // recule vite (garder tout le monde), revient lentement : pas d'effet de pompe quand un grappin entre et sort du cadre (17/12/2026)
        recul = Mathf.SmoothDamp(recul, wantRecul, ref reculVel, wantRecul > recul ? zoomSmooth : zoomSmooth * 3f);
        // coop : visée recentrée en hauteur entre les jouets À L'ÉCRAN (l'un sur le lit, l'autre dessous, 18/12/2026)
        if (coop) pivot = CenterY(fitPts, pivot, offset, recul, rot);
        Vector3 want = pivot + offset * recul;

        if (collisionMurs)
        {
            for (int it = 0; it < 4; it++)
            {
                want = pivot + offset * recul;
                float bd = WallDistance(pivot, want, out Vector3 dir, out float len);
                if (bd >= len) break;
                float k = Vector3.Dot(dir, R);
                if (Mathf.Abs(k) < 0.2f || it == 3) { want = pivot + dir * Mathf.Max(distanceMini, bd - rayonCollision); break; }
                pivot += R * (-Mathf.Sign(k)) * ((len - bd) * Mathf.Abs(k) + rayonCollision);
            }
        }

        // cadre visé (sert au test d'élimination : le retard du lissage ne compte pas)
        targetVP = cam.projectionMatrix * (Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(want, rot, Vector3.one).inverse);
        hasTarget = true;

        if (rearApplied) { cam.transform.position = gamePos; rearApplied = false; }   // la pose 3/4 lissée continue sous la vue arrière
        if (!init || (cam.transform.position - want).sqrMagnitude > snapDistance * snapDistance)
        { cam.transform.position = want; vel = Vector3.zero; yVel = 0f; init = true; }
        else
        {
            // plus le jouet va vite (grappin, glissade, chute), plus la caméra le rattrape vite
            float speed = leader.Velocity.magnitude;
            float k = 1f / (1f + speed * rattrapageVitesse);
            Vector3 cur = cam.transform.position;
            Vector3 flat = Vector3.SmoothDamp(new Vector3(cur.x, 0f, cur.z), new Vector3(want.x, 0f, want.z), ref vel, smoothTime * k);
            float y = Mathf.SmoothDamp(cur.y, want.y, ref yVel, verticalSmoothTime * k);
            cam.transform.position = new Vector3(flat.x, y, flat.z);
        }
        cam.transform.rotation = rot;
        // filet de sécurité : le jouet de tête ne frôle jamais un bord de l'image (sinon on recale vers la pose visée)
        for (int it = 0; it < 4; it++)
        {
            Vector3 v0 = cam.WorldToViewportPoint(lp + Vector3.up * 0.02f), v1 = cam.WorldToViewportPoint(lp + Vector3.up * 0.16f);
            float b = bordSecurite;
            bool ok = v0.z > 0f && v1.z > 0f && Mathf.Min(v0.x, v1.x) > b && Mathf.Max(v0.x, v1.x) < 1f - b && Mathf.Min(v0.y, v1.y) > b && Mathf.Max(v0.y, v1.y) < 1f - b;
            if (ok) break;
            cam.transform.position = Vector3.Lerp(cam.transform.position, want, 0.5f);
            vel *= 0.5f; yVel *= 0.5f;
        }

        // vue arrière : un jouet au-dessus de l'autre (coop)
        float spread = maxFeet - minFeet;
        bool split = vueArriere && coop && spread > vueArriereEcartHauteur;
        splitT = split ? splitT + dt : 0f;
        calmT = spread < vueArriereEcartHauteur * 0.6f || !coop ? calmT + dt : 0f;
        if (!rearOn && splitT >= vueArriereDelai) rearOn = true;
        if (rearOn && (!vueArriere || !coop || calmT >= 0.4f)) rearOn = false;
        rearW = init ? Mathf.SmoothDamp(rearW, rearOn ? 1f : 0f, ref rearWVel, vueArriereTransition * 0.35f) : (rearOn ? 1f : 0f);
        if (rearW < 0.001f) { rearW = 0f; rearInit = false; }
        else
        {
            // point visé : milieu des jouets (le long du couloir et en hauteur) ; caméra derrière, côté joueur, un peu au-dessus
            float midProg = (leadProg + tailProg) * 0.5f, lowY = minFeet - vueArriereSol, highY = maxFeet + 0.16f + vueArriereCiel;
            if (gTop > float.MinValue) highY = Mathf.Max(highY, Mathf.Min(gTop + 0.12f, maxFeet + 0.16f + vueArriereGrappinMax));   // ancrages à portée
            float laneD = Vector3.Dot(lp, D);
            Vector3 aim = R * (midProg * Dir) + D * laneD + Vector3.up * ((lowY + highY) * 0.5f);
            float half = Mathf.Tan(vueArriereFov * 0.5f * Mathf.Deg2Rad);
            float dist = Mathf.Max(vueArriereDistance, (highY - lowY) * 0.5f * 1.1f / half);
            float camProg = Mathf.Min(midProg - dist, tailProg - vueArriereMarge);
            Vector3 rp = R * (camProg * Dir) + D * laneD - D * vueArriereCote + Vector3.up * (aim.y + vueArriereHauteur);
            if (!rearInit) { rearPos = rp; rearVel = Vector3.zero; rearInit = true; }
            rearPos = Vector3.SmoothDamp(rearPos, rp, ref rearVel, smoothTime);
            Quaternion rr = Quaternion.LookRotation(aim - rearPos, Vector3.up);
            gamePos = cam.transform.position; rearApplied = true;
            cam.transform.position = Vector3.Lerp(gamePos, rearPos, rearW);
            cam.transform.rotation = Quaternion.Slerp(rot, rr, rearW);
            cam.fieldOfView = Mathf.Lerp(fieldOfView, vueArriereFov, rearW);
        }

        // cinématique : on glisse vers la pose imposée (la pose de jeu continue d'être calculée dessous, retour sans à-coup)
        if (CineWeight > 0f)
        {
            float w = Mathf.Clamp01(CineWeight);
            if (!rearApplied) { gamePos = cam.transform.position; rearApplied = true; }
            cam.transform.position = Vector3.Lerp(cam.transform.position, CinePos, w);
            cam.transform.rotation = Quaternion.Slerp(rot, CineRot, w);
            cam.fieldOfView = Mathf.Lerp(fieldOfView, CineFov, w);
            return;
        }
        // sens « vers l'avant » à l'écran (pour savoir quel bord est l'arrière) : en vue 3/4 seulement
        if (rearW > 0f) return;
        Vector3 a0 = cam.WorldToViewportPoint(lp), a1 = cam.WorldToViewportPoint(lp + R * Dir * 0.3f);
        if (Mathf.Abs(a1.x - a0.x) > 1e-4f) fwdScreen = new Vector3(a1.x - a0.x, a1.y - a0.y, 0f);
    }

    /// Décale la visée verticalement pour que ces points soient centrés en hauteur dans l'image (pose pivot + offset × r).
    Vector3 CenterY(List<Vector3> pts, Vector3 pivot, Vector3 offset, float r, Quaternion rot)
    {
        if (pts.Count == 0) return pivot;
        float h = 2f * (offset * r).magnitude * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);   // hauteur visible au point visé
        for (int it = 0; it < 2; it++)
        {
            Matrix4x4 vp = cam.projectionMatrix * (Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(pivot + offset * r, rot, Vector3.one).inverse);
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var b in pts)
            {
                Vector4 c = vp * new Vector4(b.x, b.y, b.z, 1f); if (c.w <= 0f) return pivot;
                float y = (c.y / c.w + 1f) * 0.5f; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
            }
            pivot.y += ((lo + hi) * 0.5f - 0.5f) * h;
        }
        return pivot;
    }

    /// Ces points tiennent-ils dans le cadre (avec cette marge) depuis cette pose ?
    bool Fits(List<Vector3> pts, Vector3 pos, Quaternion rot, float m)
    {
        Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(pos, rot, Vector3.one).inverse;
        Matrix4x4 vp = cam.projectionMatrix * view;
        foreach (var b in pts)
        {
            Vector4 c = vp * new Vector4(b.x, b.y, b.z, 1f);
            if (c.w <= 0f) return false;
            float x = (c.x / c.w + 1f) * 0.5f, y = (c.y / c.w + 1f) * 0.5f;
            if (x < m || x > 1f - m || y < m || y > 1f - m) return false;
        }
        return true;
    }
}
