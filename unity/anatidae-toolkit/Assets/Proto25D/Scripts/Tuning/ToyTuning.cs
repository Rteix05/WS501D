/*
 ToyTuning — SOURCE UNIQUE des paramètres de game feel du proto 2,5D (passe d'équilibrage du 26/11/2026).
 Trois fichiers dans Assets/Proto25D/Tuning/ :
   Tuning_BASELINE.asset   comportement d'origine, verrouillé (jamais modifié)
   Tuning_CURRENT.asset    configuration de travail (celle que la scène utilise)
   Tuning_VALIDATED.asset  dernière configuration approuvée explicitement
 Les valeurs par défaut ci-dessous = BASELINE (y compris les constantes autrefois écrites en dur dans le code).
 Outils : menu Anatidae > Tuning (instantanés, restauration, validation) et ToyTuningBench (mesures).
*/
using UnityEngine;

[CreateAssetMenu(menuName = "OUT!/Toy Tuning", fileName = "Tuning")]
public class ToyTuning : ScriptableObject
{
    [Tooltip("Configuration verrouillée (BASELINE) : ne pas modifier")] public bool locked;
    [TextArea] public string note;

    [Header("1. Sol")]
    public float runSpeed = 0.60f;
    public float sprintSpeed = 1.00f;
    public float boostTime = 1.0f;
    public float groundAccel = 3.2f;
    [Tooltip("Multiplicateur d'accélération selon vitesse/vitesse max")]
    public AnimationCurve accelCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.45f, 1f), new Keyframe(1f, 0.65f));
    public float groundDecel = 4.5f;
    [Tooltip("Vitesse de retournement visuel du modèle (1/s)")] public float turnSpeed = 18f;

    [Header("2. Air")]
    public float gravity = 5.6f;
    public float fallMultiplier = 1.6f;
    public float airAccel = 2.6f;
    [Tooltip("Plaquage au sol : vitesse verticale mini au sol (m/s, valeur positive)")] public float groundStick = 0.5f;

    [Header("3. Saut")]
    [Tooltip("Hauteur du saut (m)")] public float jumpHeight = 0.26f;
    [Header("3b. Saut flottant (11/12/2026) : gravité du vol libre (saut, chute d'un rebord ; pas les lanceurs ni le grappin)")]
    [Tooltip("Gravité en montée (m/s²). 0 = gravité générale (section 2)")] public float jumpGravity = 0f;
    [Tooltip("Gravité en descente = gravité en montée × … (fall multiplier du vol libre)")] public float jumpFallMultiplier = 1.6f;
    [Tooltip("Durée de montée du saut (s). Si > 0, la gravité en montée est calculée pour atteindre « hauteur du saut » en ce temps (remplace « gravité en montée »)")] public float jumpRiseTime = 0f;
    [Tooltip("(lecture seule) Durée de montée calculée (s)")] public float infoMontee;
    [Tooltip("(lecture seule) Durée de descente calculée (s), sans le plané du sommet")] public float infoDescente;
    [Tooltip("(lecture seule) Temps en l'air d'un saut complet (s)")] public float infoTempsEnLAir;
    [Tooltip("(lecture seule) Distance d'un saut en course (m)")] public float infoDistanceCourse;
    /// Gravité de montée du vol libre (saut).
    public float JumpRiseGravity => jumpRiseTime > 0f ? 2f * jumpHeight / (jumpRiseTime * jumpRiseTime) : (jumpGravity > 0f ? jumpGravity : gravity);
    void OnValidate()
    {
        float g = JumpRiseGravity, gf = g * Mathf.Max(0.01f, jumpFallMultiplier);
        infoMontee = Mathf.Sqrt(2f * jumpHeight / g); infoDescente = Mathf.Sqrt(2f * jumpHeight / gf);
        infoTempsEnLAir = infoMontee + infoDescente; infoDistanceCourse = infoTempsEnLAir * runSpeed;
    }
    [Tooltip("Gravité ×… en montée quand on relâche le saut (saut court)")] public float jumpCutMultiplier = 2.2f;
    public float apexThreshold = 0.22f;
    public float apexGravityMul = 0.5f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.14f;
    [Tooltip("Double saut en l'air (11/12/2026 : retiré, un seul saut depuis le sol ; coyote time et saut mural gardés)")] public bool doubleJump = true;
    [Tooltip("Hauteur du double saut / hauteur du saut")] public float doubleJumpRatio = 0.8f;

    [Header("4. Grappin")]
    public float grappleRange = 1.15f;
    [Tooltip("Vitesse d'attraction de la corde pendant la phase tirée (m/s)")] public float zipSpeed = 1.6f;
    public float zipTimeGround = 0.30f;
    public float zipTimeAir = 0.10f;
    [Tooltip("Vitesse de décollage vers l'ancre depuis le sol (m/s)")] public float groundLaunchSpeed = 0.9f;
    [Tooltip("Corde visée = longueur × … (accroche depuis le sol)")] public float groundRopeShorten = 0.72f;
    [Tooltip("Corde visée = longueur × … (accroche en l'air)")] public float ropeShorten = 0.88f;
    public float maxSwingRope = 0.62f;
    public float minRope = 0.22f;
    public float reelSpeed = 0.28f;
    public float climbSpeed = 0.55f;
    [Tooltip("Montée progressive de l'élan après l'accroche (s)")] public float swingRampTime = 0.6f;
    public float swingGravity = 1.0f;
    public float swingAssist = 0.8f;
    public float swingPump = 1.0f;
    public float swingMaxSpeed = 1.7f;
    public float swingDamping = 0.30f;
    public float ropeStiffness = 10f;
    public float releaseBoost = 0.9f;
    public float releaseFling = 1.08f;
    [Tooltip("Petite poussée vers l'avant au lâcher (m/s)")] public float releaseForward = 0.15f;
    [Tooltip("Affaissement de la corde quand elle a du mou (× mou)")] public float ropeSag = 0.6f;
    [Tooltip("Amplitude de l'ondulation de la corde à l'accroche (m)")] public float ropeWobbleAmp = 0.018f;
    public float ropeWobbleDecay = 2.5f;
    public float ropeWobbleFreq = 24f;
    [Header("4b. Grappin v2 (04/12/2026)")]
    [Tooltip("Vitesse du crochet lancé vers le point (m/s) : l'accroche n'est plus instantanée")] public float hookSpeed = 7f;
    [Tooltip("Hauteur mini du point au-dessus de la main (m)")] public float grappleMinRise = 0.05f;
    [Tooltip("Tolérance pour un point légèrement derrière (m)")] public float grappleBehind = 0.06f;
    [Tooltip("Pas d'accroche à travers un meuble ou un mur (désactivé : les niveaux font viser à travers le dessus des meubles)")] public bool grappleLineOfSight = false;
    [Tooltip("Délai avant de pouvoir raccrocher le même point (s ; remis à zéro au sol)")] public float regrabCooldown = 0.5f;
    [Tooltip("Saut pendant le balancement : lâcher + saut (× vitesse d'un saut normal)")] public float jumpReleaseMul = 0.75f;
    [Tooltip("Vitesse au lâcher au-delà de laquelle Cosmo fait une vrille (m/s)")] public float releaseFlipSpeed = 1.05f;
    [Tooltip("Contrôle en l'air quand la corde a du mou (× airAccel)")] public float slackAirControl = 0.5f;
    [Header("4c. Grappin façon Zoya (10/12/2026)")]
    [Tooltip("Coché : grappin « Zoya » (visée libre, pendule pur, inertie gardée). Décoché : grappin v2 (assisté, façon Spider-Man)")] public bool grappleZoya = false;
    [Tooltip("Angle de visée par défaut au-dessus de l'horizontale, vers l'avant (°)")] public float zoyaAimAngle = 55f;
    [Tooltip("Angle de visée en maintenant ↑ (°)")] public float zoyaAimAngleUp = 80f;
    [Tooltip("Angle de visée en maintenant ↓ (°)")] public float zoyaAimAngleDown = 30f;
    [Tooltip("Tolérance autour de la direction visée : un point accrochable dans ce cône est attrapé (°)")] public float zoyaAimCone = 14f;
    [Tooltip("Poussée du joueur sur l'arc (gauche/droite, m/s²)")] public float zoyaPump = 2.6f;
    [Tooltip("Gravité du balancement (× gravité du perso) : plus haut = pendule plus rapide et plus franc")] public float zoyaGravityMul = 1.8f;
    [Tooltip("Corde rigide en l'air : longueur exacte à chaque pas, jamais de mou (décoché : corde souple qui peut se détendre)")] public bool zoyaRigid = true;
    [Tooltip("Frottement de l'air pendant le balancement (1/s, petit = pendule libre)")] public float zoyaDamping = 0.05f;
    [Tooltip("Vitesse max pendant le balancement (m/s, sécurité)")] public float zoyaMaxSpeed = 3f;
    [Tooltip("Vitesse d'enroulement / déroulement de la corde (↑/↓, m/s)")] public float zoyaReelSpeed = 0.6f;
    [Header("2b. Air v2 (04/12/2026)")]
    [Tooltip("Gravité × … quand on maintient ↓ en l'air (chute rapide)")] public float fastFallMul = 1.6f;
    [Header("2c. Mouvements avancés (04/12/2026)")]
    [Tooltip("En l'air contre un mur, en poussant vers lui : on glisse lentement")] public bool wallSlide = true;
    [Tooltip("Vitesse de chute maxi agrippé au mur (m/s)")] public float wallSlideMaxFall = 0.35f;
    [Tooltip("Saut près d'un mur en l'air = saut mural (rend le double saut)")] public bool wallJump = true;
    [Tooltip("Vitesse horizontale du saut mural, à l'opposé du mur (m/s)")] public float wallJumpPush = 0.75f;
    [Tooltip("Hauteur du saut mural / hauteur du saut")] public float wallJumpHeightMul = 0.9f;
    [Tooltip("Durée sans contrôle après un saut mural (s)")] public float wallJumpLock = 0.16f;
    [Tooltip("Rebord rattrapé s'il est à moins de … m au-dessus des pieds (0 = désactivé)")] public float mantleHeight = 0.06f;
    [Tooltip("Saut pendant une glissade = saut long : vitesse de glissade × … (élan gardé jusqu'à l'atterrissage)")] public float slideJumpBoost = 1.1f;

    [Header("2d. Flow façon Mirror's Edge (10/12/2026)")]
    [Tooltip("Coché : déplacement « flow » (élan conservé, arrêt glissé, marches, saut d'obstacle, course murale). Décoché : comportement d'avant")] public bool flowMovement = false;
    [Tooltip("Relâcher la direction au sol : décélération (m/s²). Plus bas = petite glisse à l'arrêt")] public float groundStopDecel = 4.5f;
    [Tooltip("Direction opposée au sol (demi-tour) : décélération (m/s²). Haut = demi-tour réactif")] public float groundTurnDecel = 4.5f;
    [Tooltip("En l'air sans direction : décélération (m/s², petit = on garde l'élan)")] public float airStopDecel = 3.2f;
    [Tooltip("Au sol, plus vite que la course (boost fini, sortie de grappin, glissade) : perte de vitesse (m/s²)")] public float overspeedDecelGround = 4.5f;
    [Tooltip("En l'air, plus vite que la course : perte de vitesse (m/s²)")] public float overspeedDecelAir = 3.2f;
    [Tooltip("Marche franchie automatiquement au sol, sans sauter (m ; 0 = désactivé)")] public float stepHeight = 0f;
    [Tooltip("Obstacle sauté automatiquement en courant (vault) jusqu'à … m (0 = désactivé)")] public float vaultHeight = 0f;
    [Tooltip("Vitesse mini pour le vault (m/s)")] public float vaultMinSpeed = 0.7f;
    [Tooltip("Vitesse gardée pendant le vault (× vitesse d'entrée)")] public float vaultSpeedKeep = 1f;
    [Tooltip("Tête contre un coin de plafond en montée : décalage latéral toléré (m ; 0 = désactivé)")] public float cornerCorrection = 0f;
    [Tooltip("Atterrir avec ↓ maintenu : glissade dont la vitesse = élan + … × vitesse de chute (0 = désactivé)")] public float landSlideConvert = 0f;
    [Tooltip("Glissade en descente : accélération (× gravité le long de la pente ; 0 = désactivé)")] public float slideSlopeAccel = 0f;
    [Tooltip("Vitesse max de la glissade (m/s)")] public float slideMaxSpeed = 2f;
    [Tooltip("Course murale : durée de montée le long d'un mur (s ; 0 = désactivé)")] public float wallRunTime = 0f;
    [Tooltip("Course murale : vitesse de montée (m/s)")] public float wallRunSpeed = 0.8f;
    [Tooltip("Course murale : vitesse horizontale mini à l'arrivée contre le mur (m/s)")] public float wallRunMinSpeed = 0.75f;
    [Tooltip("Coyote time du saut mural : on peut encore sauter … s après avoir quitté le mur")] public float wallCoyote = 0f;

    [Header("5. Collisions et interactions")]
    public float groundCheckDistance = 0.04f;
    public float groundCheckRadiusMul = 0.9f;
    [Tooltip("Au-dessus de cette vitesse verticale, on n'est pas au sol (m/s)")] public float groundMaxVy = 0.05f;
    public float landLagPerImpact = 0.06f;
    public float landLagMax = 0.12f;
    public float landLagAccelMul = 0.4f;
    public float slideSpeed = 0.90f;
    public float slideTime = 0.75f;
    public float slideMinSpeed = 0.25f;
    public float slideEndSpeed = 0.40f;
    public float slideDecay = 1.5f;
    public float slideHeight = 0.07f;
    [Tooltip("Correctif du 26/11/2026 : la glissade part bien à slideSpeed (BASELINE = faux, comportement d'origine)")] public bool slideBoostFix = false;
    public float colliderLerp = 0.7f;
    [Tooltip("Retour au départ si on tombe de plus de … m sous le point de départ")] public float fallRespawnDepth = 4f;
    [Tooltip("Distance de contact du collider du jouet (PhysX ; s'ajoute à celle du décor, 0,01)")] public float playerContactOffset = 0.01f;

    [Header("6. Caméra")]
    public Vector2 composerDamping = new Vector2(0.35f, 1.8f);
    public Vector2 deadZone = new Vector2(0.06f, 0.26f);
    public Vector2 hardLimits = new Vector2(0.75f, 0.8f);
    public Vector2 screenPosition = new Vector2(-0.04f, -0.06f);
    public float lookaheadRun = 0.22f;
    public float lookaheadSlide = 0.55f;
    public float lookaheadSmoothing = 8f;
    public Vector3 dollyDamping = new Vector3(0.35f, 0.6f, 0.35f);
    public float platformDeadZone = 0.04f;
    public float riseTime = 0.45f;
    public float fallTime = 0.35f;
    public float maxRise = 1.4f;
    public float framingSize = 0.62f;
    public float framingDamping = 1.2f;
    public Vector2 dollyRange = new Vector2(-0.45f, 0.10f);
    public Vector2 fovRange = new Vector2(34f, 50f);
    public float lensFov = 40f;
    public float playerRadius = 0.36f;
    public float anchorWeight = 0.35f;
    public float landingWeight = 0.2f;
    public float landingAhead = 0.45f;
    public float weightSpeed = 2.5f;
    public float defaultBlend = 0.8f;

    static ToyTuning fallback;
    /// Valeurs BASELINE si aucune configuration n'est assignée.
    public static ToyTuning Fallback => fallback ? fallback : (fallback = CreateInstance<ToyTuning>());
}
