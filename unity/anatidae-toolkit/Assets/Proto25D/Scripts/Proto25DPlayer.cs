/*
 Prototype 2,5D — contrôleur de Cosmo (test de la map « couloir »).
 Déplacement sur un seul axe (le couloir de jeu), profondeur bloquée.
 Touches : ← → / Q D / A : courir   ↑ Z W Espace F : sauter   ↓ S : glisser
           G / Maj : grappin (maintenir)   H / Ctrl : boost   C (J2 : pavé 4) : grimper (maintenir)   R : revenir au départ
 Borne : axe P1_Horizontal / P1_Vertical, B1 saut, B2 grappin, B3 boost (si les axes existent).
*/
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class Proto25DPlayer : MonoBehaviour
{
    [Header("Axes (remplis par le builder)")]
    public Vector3 right = Vector3.right;      // axe du couloir, vers la droite de l'écran
    public Vector3 depth = Vector3.forward;    // axe de profondeur (bloqué)
    public Vector3 spawn;

    [Header("Échelle : Clic / Cosmo = 0,15 m")]
    public float height = 0.15f;
    public float radius = 0.035f;

    [Header("Réglages (source unique : ToyTuning, passe d'équilibrage 26/11/2026)")]
    [Tooltip("Configuration de travail : Assets/Proto25D/Tuning/Tuning_CURRENT.asset")]
    public ToyTuning tuning;
    ToyTuning T => tuning ? tuning : ToyTuning.Fallback;
    // lecture seule : on règle dans le fichier de configuration, jamais ici
    public float runSpeed => T.runSpeed;            public float sprintSpeed => T.sprintSpeed;
    public float groundAccel => T.groundAccel;      public float groundDecel => T.groundDecel;
    public AnimationCurve accelCurve => T.accelCurve;
    public float airAccel => T.airAccel;            public float gravity => T.gravity;
    public float fallMultiplier => T.fallMultiplier;
    /// Gravité de montée du vol libre (saut flottant, section 3b du réglage).
    float FreeG => T.JumpRiseGravity;
    public float jumpHeight => T.jumpHeight;        public float coyoteTime => T.coyoteTime;
    public float jumpBuffer => T.jumpBuffer;        public bool doubleJump => T.doubleJump;
    public float apexThreshold => T.apexThreshold;  public float apexGravityMul => T.apexGravityMul;
    public float slideSpeed => T.slideSpeed;        public float slideTime => T.slideTime;
    public float slideHeight => T.slideHeight;      public float colliderLerp => T.colliderLerp;
    public float grappleRange => T.grappleRange;    public float reelSpeed => T.reelSpeed;
    public float minRope => T.minRope;              public float boostTime => T.boostTime;
    public float swingGravity => T.swingGravity;    public float swingAssist => T.swingAssist;
    public float swingPump => T.swingPump;          public float swingMaxSpeed => T.swingMaxSpeed;
    public float ropeStiffness => T.ropeStiffness;  public float swingDamping => T.swingDamping;
    public float releaseBoost => T.releaseBoost;    public float releaseFling => T.releaseFling;
    public float ropeShorten => T.ropeShorten;      public float climbSpeed => T.climbSpeed;
    public float maxSwingRope => T.maxSwingRope;

    public Transform[] grapplePoints;

    [Header("Visuel")]
    public Transform pivot;          // tourné vers la gauche / la droite
    public Animation anim;           // ancien système (clips Legacy) — remplacé par l'Animator ci-dessous
    [Tooltip("Animator de Cosmo (contrôleur Cosmo.controller : Blend Trees + transitions en fondu)")]
    public Animator animator;
    static readonly int HSpeed = Animator.StringToHash("Speed"), HVelY = Animator.StringToHash("VelY"), HGrounded = Animator.StringToHash("Grounded"),
        HSlide = Animator.StringToHash("Sliding"), HGrapple = Animator.StringToHash("Grappling"), HEmote = Animator.StringToHash("Emote"),
        HSwing = Animator.StringToHash("SwingRate"), HRunRate = Animator.StringToHash("RunRate"), HJump = Animator.StringToHash("Jump"),
        HDouble = Animator.StringToHash("DoubleJump"), HLand = Animator.StringToHash("Land"), HImpact = Animator.StringToHash("Impact"),
        HBoost = Animator.StringToHash("Boost"), HHurt = Animator.StringToHash("Hurt"), HKo = Animator.StringToHash("KO"),
        HClimb = Animator.StringToHash("Climbing");
    float climbAnimT; bool hasClimbParam, climbParamChecked;   // animation « Climb » : course murale + hissage (11/12/2026)
    /// Réactions jouées par le gestionnaire de partie (rappel par le fil, K.O.).
    public void AnimHurt() { if (animator) animator.SetTrigger(HHurt); Hurt?.Invoke(); }
    /// Effets (ToyJuice) : coup reçu, boost déclenché.
    public event System.Action Hurt, Boosted;
    public void AnimKO(bool on) { if (animator) animator.SetBool(HKo, on); }
    public float yawRight = 90f;     // rotation du modèle pour regarder vers la droite
    public LineRenderer rope;

    // événements pour les animations procédurales (ToyProcedural)
    public event System.Action<bool> Jumped;            // true = double saut
    public event System.Action<float> Landed;           // vitesse d'impact (m/s)
    public float LandLag { get; private set; }
    float airVy, colH;

    Rigidbody rb; CapsuleCollider col;
    bool grounded, wasGrounded, sliding, grappling, usedDouble;
    float coyote, buffer, slideTimer, boostTimer, landTimer, facing = 1f;
    float ropeLen; Transform anchor;
    string current = "";

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); col = GetComponent<CapsuleCollider>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var c = RigidbodyConstraints.FreezeRotation;
        if (Mathf.Abs(depth.z) > 0.9f) c |= RigidbodyConstraints.FreezePositionZ;
        else if (Mathf.Abs(depth.x) > 0.9f) c |= RigidbodyConstraints.FreezePositionX;
        rb.constraints = c;
        var pm = new PhysicsMaterial("Cosmo_SansFriction") { dynamicFriction = 0, staticFriction = 0,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0 };
        col.sharedMaterial = pm;
        SetCollider(height); colH = height;
        gameObject.layer = 2; // Ignore Raycast : les tests de sol ne touchent pas le perso
        if (spawn == Vector3.zero) spawn = transform.position;
        hp = maxHp; GroundY = transform.position.y;
        if (!GetComponent<ToyDepthAlign>()) gameObject.AddComponent<ToyDepthAlign>();   // modèle aligné au milieu des étagères (11/12/2026)
        if (!GetComponent<ToyGrappleFx>()) gameObject.AddComponent<ToyGrappleFx>().player = this;   // visuel du grappin v2
        if (!GetComponent<ToyJuice>()) gameObject.AddComponent<ToyJuice>().player = this;           // poussière, étincelles, secousses
        if (!GetComponent<ToyPersonality>()) gameObject.AddComponent<ToyPersonality>().player = this; // caractère : panique, roulade, regards
    }

    void SetCollider(float h)
    {
        col.radius = radius; col.height = h; col.center = new Vector3(0, h * 0.5f, 0);
        col.contactOffset = T.playerContactOffset;
    }

    // ---------- joueurs (26/11/2026) ----------
    [Header("Joueur")]
    [Tooltip("0 = J1, 1 = J2 ... Seul, J1 accepte toutes les touches.")]
    public int playerIndex = 0;
    public int maxHp = 3;
    [HideInInspector] public int hp = 3;
    /// Règle unique des dégâts (01/01/2027) : perdre un cœur rend invulnérable pendant ce temps, quelle que soit la source.
    public const float DureeInvulnerable = 3f;
    float invulJusqua = -1f; Renderer[] clignotants;
    public bool Invulnerable => Time.time < invulJusqua;
    /// Retire un cœur et protège le jouet. Renvoie false (rien de perdu) s'il est déjà protégé.
    public bool PerdreCoeur() { if (Invulnerable) return false; hp--; Proteger(); return true; }
    public void Proteger() { FinProtection(); invulJusqua = Time.time + DureeInvulnerable; clignotants = GetComponentsInChildren<Renderer>(true); }
    public void FinProtection() { invulJusqua = -1f; Clignoter(false); clignotants = null; }
    /// Le jouet clignote tant qu'il est protégé (forceRenderingOff : indépendant de « enabled », utilisé par OUT! et K.O.).
    void Clignoter(bool cache) { if (clignotants != null) foreach (var r in clignotants) if (r && !(r is LineRenderer)) r.forceRenderingOff = cache; }
    void LateUpdate()
    {
        if (clignotants == null) return;
        if (!Invulnerable) FinProtection(); else Clignoter(hp > 0 && controllable && Mathf.Repeat(invulJusqua - Time.time, 0.24f) < 0.08f);
    }
    /// Faux pendant un rappel par le fil de remontage ou après un OUT! : les entrées sont ignorées.
    [HideInInspector, UnityEngine.Serialization.FormerlySerializedAs("controllable")] public bool controllableSelf = true;
    /// Tous les jouets figés (cinématique d'apparition d'un boss).
    public static bool Frozen;
    /// Cinématique de passage entre deux pièces : petite poussée vers l'avant si le joueur ne touche à rien (−1 / 0 / +1).
    /// Lobby (choix du jouet) : rotation imposée du jouet par rapport à « face à droite » (NaN = normal).
    [System.NonSerialized] public float lobbyYaw = float.NaN;
    /// Passage de porte : orientation imposée (degrés par rapport à « face à droite », NaN = normal), sans toucher à l'animation.
    [System.NonSerialized] public float turnYaw = float.NaN;
    public static float CineAssist; public static bool CineLock;   // CineLock : la cinématique conduit le jouet, le stick est ignoré
    public bool controllable { get => controllableSelf && !Frozen && ToyScreens.InGame; set => controllableSelf = value; }   // menus (titre, choix, pause, fin) : jouets à l'arrêt
    public static readonly System.Collections.Generic.List<Proto25DPlayer> All = new System.Collections.Generic.List<Proto25DPlayer>();
    void OnEnable() { if (!All.Contains(this)) All.Add(this); All.Sort((a, b) => a.playerIndex.CompareTo(b.playerIndex)); }
    void OnDisable() { All.Remove(this); FinProtection(); }

    // état lu par la caméra et le gestionnaire de partie
    public bool IsGrounded => grounded;
    public bool IsSliding => sliding;
    /// « Bas » maintenu (clavier, manette, téléphone ou pilote automatique).
    public bool WantsDown => InDown();
    /// Démarre une glissade même à l'arrêt (collé contre un obstacle à glisser dessous : encombrants de la rue, 30/12/2026).
    public void ForceSlide(float dir) { if (!sliding && grounded && controllable) StartSlide(Mathf.Sign(dir) * slideSpeed); }
    public bool IsEmoting => emoting;
    public float GroundY { get; private set; }          // hauteur du dernier sol touché (la caméra ne suit pas les sauts)
    public float Facing => facing;
    public Vector3 Velocity => rb ? rb.linearVelocity : Vector3.zero;
    public ToyClimbZone climbZone;                      // zone de grimpe en cours (posée par ToyClimbZone)
    /// Accroché à une zone de grimpe (treillis de rosiers du jardin) : face au mur, animation « Climb » (18/12/2026).
    public bool IsClimbing => climbZone != null || climbing;   // treillis (ToyClimbZone) ou grimpe libre (GRIMPER)
    [Tooltip("Treillis : 0 = face au mur, 1 = dos à la caméra")] [Range(0f, 1f)] public float climbFaceCamera = 0.5f;
    public bool HasMoveInput { get; private set; }      // un input de mouvement ce frame (annule l'emote et sa caméra)

    // ---------- entrées (clavier + borne si configurée) ----------
    // borne (axes P1_/P2_) + manette téléphone du même joueur (ToyPhones)
    static float Axis(string a) { float v; try { v = Input.GetAxisRaw(a); } catch { v = 0; } float ph = ToyPhones.Axis(a); return Mathf.Abs(ph) > Mathf.Abs(v) ? ph : v; }
    static bool Btn(string b) { bool v; try { v = Input.GetButton(b); } catch { v = false; } return v || ToyPhones.Button(b); }
    static bool BtnDown(string b) { bool v; try { v = Input.GetButtonDown(b); } catch { v = false; } return v || ToyPhones.ButtonDown(b); }
    bool Solo => All.Count <= 1;
    bool Auto => Proto25DAutopilot.Active && playerIndex == 0;
    string P => "P" + (playerIndex + 1);
    // J1 : ZQSD (ou WASD) + F saut, G grappin, H boost, E emote. J2 : flèches + pavé 1 saut, 2 grappin, 3 boost, 0 emote.
    // Seul, J1 garde aussi les flèches, Espace, Maj et Ctrl.
    bool K(KeyCode k) => Input.GetKey(k);
    bool KD(KeyCode k) => Input.GetKeyDown(k);
    bool UseSet(int set) => playerIndex == set || (Solo && set == 1 && playerIndex == 0);
    float InX()
    {
        if (!controllable) return 0;
        if (Auto) return Proto25DAutopilot.X;
        float x = 0;
        if (UseSet(0)) { if (K(KeyCode.D)) x += 1; if (K(KeyCode.Q) || K(KeyCode.A)) x -= 1; }
        if (UseSet(1)) { if (K(KeyCode.RightArrow)) x += 1; if (K(KeyCode.LeftArrow)) x -= 1; }
        float b = Axis(P + "_Horizontal"); if (Mathf.Abs(b) > 0.3f) x = Mathf.Sign(b);
        if (CineAssist != 0f && (Mathf.Abs(x) < 0.1f || CineLock)) x = CineAssist;
        return Mathf.Clamp(x, -1, 1);
    }
    bool InDown() => controllable && (Auto ? Proto25DAutopilot.Down : (UseSet(0) && K(KeyCode.S)) || (UseSet(1) && K(KeyCode.DownArrow)) || Axis(P + "_Vertical") < -0.5f);
    /// « Haut » maintenu (passage de porte vers l'arrière-plan).
    public bool WantsUp => InUp();
    bool InUp() => controllable && ((Auto && Proto25DAutopilot.Up) || (UseSet(0) && (K(KeyCode.Z) || K(KeyCode.W))) || (UseSet(1) && K(KeyCode.UpArrow)));
    /// Saut demandé par une cinématique (passage de porte bloqué par un petit obstacle) : actif jusqu'à cette heure.
    [System.NonSerialized] public float cineJumpUntil = -1f;
    bool CineJump => controllable && Time.time < cineJumpUntil;
    bool JumpDown() => CineJump || controllable && (Auto ? Proto25DAutopilot.Jump :
        (UseSet(0) && (KD(KeyCode.Z) || KD(KeyCode.W) || KD(KeyCode.F))) || (UseSet(1) && (KD(KeyCode.UpArrow) || KD(KeyCode.Keypad1) || (Solo && KD(KeyCode.Space)))) || BtnDown(P + "_B1"));
    bool JumpHeld() => CineJump || controllable && (Auto ? Proto25DAutopilot.JumpHold :
        (UseSet(0) && (K(KeyCode.Z) || K(KeyCode.W) || K(KeyCode.F))) || (UseSet(1) && (K(KeyCode.UpArrow) || K(KeyCode.Keypad1) || (Solo && K(KeyCode.Space)))) || Btn(P + "_B1"));
    bool GrappleHeld() => controllable && (Auto ? Proto25DAutopilot.Grapple :
        (UseSet(0) && K(KeyCode.G)) || (UseSet(1) && (K(KeyCode.Keypad2) || (Solo && (K(KeyCode.LeftShift) || K(KeyCode.RightShift))))) || Btn(P + "_B2"));
    /// Saut « franc » (pas les touches Haut, qui servent à grimper le long de la corde) : lâcher + saut au grappin.
    bool JumpReleaseDown() => controllable && !Auto && ((UseSet(0) && KD(KeyCode.F)) || (UseSet(1) && (KD(KeyCode.Keypad1) || (Solo && KD(KeyCode.Space)))) || BtnDown(P + "_B1"));
    bool BoostDown() => controllable && ((UseSet(0) && KD(KeyCode.H)) || (UseSet(1) && (KD(KeyCode.Keypad3) || (Solo && KD(KeyCode.LeftControl)))) || BtnDown(P + "_B3"));
    /// Touche GRIMPER maintenue (bouton GRIMPER du téléphone = B5, C au clavier pour J1, pavé 4 pour J2).
    bool ClimbHeld() => controllable && !Auto && ((UseSet(0) && K(KeyCode.C)) || (UseSet(1) && K(KeyCode.Keypad4)) || Btn(P + "_B5"));
    bool EmoteDown() => controllable && ((UseSet(0) && KD(KeyCode.E)) || (UseSet(1) && KD(KeyCode.Keypad0)));

    // ---------- emote : immobile au sol, E (ou rester accroupi 0,4 s sans bouger) ; le moindre mouvement l'annule ----------
    bool emoting; float crouchIdle;
    /// Podium de victoire (ToyScreens) : le jouet danse sans s'arrêter, même si on appuie sur un bouton.
    [System.NonSerialized] public bool celebre;
    public string emoteClip = "Gangnam";
    // Emotes livrées avec chaque perso (29/12/2026, ToySkinList.emotes) : en partie, E / pavé 0 / accroupi lance la dernière
    // choisie, et pendant l'emote E / pavé 0 / un nouvel appui sur Bas passe à la suivante. Sur le podium (écran de fin),
    // gauche / droite, Bas, E / pavé 0, B2 ou B3 changent d'emote (B1 reste « continuer »).
    int emoteIdx; bool downPrev, celebrePrev; float podAxPrev;
    /// ToySkin a changé le modèle : ses emotes ne sont plus les mêmes (autre squelette), on repart de la première.
    void OnSkinChanged()
    {
        emoteOvr = null; emoteIdx = 0;
        if (emoting) StartEmote(0);
    }
    AnimatorOverrideController emoteOvr;
    static readonly int HEmoteState = Animator.StringToHash("Emote");
    /// Nom de l'emote en cours et heure du dernier changement (bulle au-dessus du jouet, ToyScreens).
    public string EmoteNom { get; private set; } = "";
    public float EmoteNomT { get; private set; } = -99f;
    public int EmoteIndex => emoteIdx;
    ToySkinList.Perso PersoPorte()
    {
        var L = ToySkin.List; if (!L || L.persos.Length == 0) return null;
        var sk = GetComponent<ToySkin>();
        int i = sk && sk.index >= 0 ? sk.index : ToySkin.IndexOf("Cosmo");
        return i >= 0 && i < L.persos.Length ? L.persos[i] : null;
    }
    public int EmoteCount { get { var pe = PersoPorte(); return pe != null && pe.emotes != null ? pe.emotes.Length : 0; } }

    void StartEmote(int idx)
    {
        emoting = true; crouchIdle = -99f;
        var pe = PersoPorte(); var L = ToySkin.List;
        int n = pe != null && pe.emotes != null ? pe.emotes.Length : 0;
        if (n > 0) emoteIdx = ((idx % n) + n) % n;
        var clip = n > 0 ? pe.emotes[emoteIdx] : null;
        if (clip && animator && L && L.emoteSlot && animator.runtimeAnimatorController)
        {
            var ctrl = animator.runtimeAnimatorController;
            if (ctrl != emoteOvr)                                                // 1re emote, ou le perso a changé : surcharge propre au joueur
            {
                var baseC = ctrl; var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
                var aoc = ctrl as AnimatorOverrideController;
                if (aoc) { baseC = aoc.runtimeAnimatorController; aoc.GetOverrides(pairs); }
                emoteOvr = new AnimatorOverrideController(baseC) { name = ctrl.name + " (emotes J" + (playerIndex + 1) + ")" };
                if (pairs.Count > 0) emoteOvr.ApplyOverrides(pairs);
                animator.runtimeAnimatorController = emoteOvr;
            }
            if (emoteOvr[L.emoteSlot] != clip) emoteOvr[L.emoteSlot] = clip;
            animator.SetBool(HEmote, true);
            animator.Play(HEmoteState, 0, 0f);
        }
        EmoteNom = n > 0 && pe.emoteNoms != null && emoteIdx < pe.emoteNoms.Length ? pe.emoteNoms[emoteIdx] : "";
        EmoteNomT = Time.unscaledTime;
        Play(emoteClip, true);                                                   // ancien modèle à Animation (legacy)
    }

    /// Podium : changement d'emote sans passer par « controllable » (les jouets sont figés pendant l'écran de fin).
    bool PodiumEmoteDown()
    {
        if (ToyScreens.Current != ToyScreens.Screen.Fin || Auto) return false;
        float ax = Axis(P + "_Horizontal"), ay = Axis(P + "_Vertical");
        float a = Mathf.Abs(ax) > Mathf.Abs(ay) ? Mathf.Abs(ax) : (ay < 0 ? -ay : 0f);
        bool edge = a > 0.5f && podAxPrev <= 0.5f; podAxPrev = a;
        return edge || BtnDown(P + "_B2") || BtnDown(P + "_B3")
            || (UseSet(0) && (KD(KeyCode.E) || KD(KeyCode.S) || KD(KeyCode.Q) || KD(KeyCode.A) || KD(KeyCode.D) || KD(KeyCode.H)))
            || (UseSet(1) && (KD(KeyCode.Keypad0) || KD(KeyCode.DownArrow) || KD(KeyCode.LeftArrow) || KD(KeyCode.RightArrow) || KD(KeyCode.Keypad3)));
    }

    void UpdateEmote(float x)
    {
        bool podiumDebut = celebre && !celebrePrev; celebrePrev = celebre;
        if (celebre)
        {
            if (!emoting || podiumDebut) StartEmote(emoteIdx);                  // arrivée sur le podium : la danse repart avec le jouet porté
            else if (PodiumEmoteDown() && EmoteCount > 1) StartEmote(emoteIdx + 1);
            RejouerEmote();
            return;
        }
        bool down = InDown(), downEdge = down && !downPrev; downPrev = down;
        bool idle = grounded && !sliding && !grappling && Mathf.Abs(Vector3.Dot(rb.linearVelocity, right)) < 0.08f;
        crouchIdle = idle && down && Mathf.Abs(x) < 0.1f ? crouchIdle + Time.deltaTime : 0f;
        if (!emoting && idle && (EmoteDown() || crouchIdle > 0.4f)) StartEmote(emoteIdx);
        else if (emoting && (EmoteDown() || downEdge) && EmoteCount > 1) StartEmote(emoteIdx + 1);
        if (emoting && (HasMoveInput || !grounded)) { emoting = false; current = ""; }
        if (emoting) RejouerEmote();
    }

    /// Emote jouée une fois (Remontage, Ressort vide…) : on la relance quand elle se termine, comme une danse en boucle.
    void RejouerEmote()
    {
        if (!animator || !animator.isActiveAndEnabled || animator.IsInTransition(0)) return;
        var st = animator.GetCurrentAnimatorStateInfo(0);
        if (st.shortNameHash == HEmoteState && !st.loop && st.normalizedTime >= 1f) animator.Play(HEmoteState, 0, 0f);
    }

    bool jumpHeld;
    void Update()
    {
        float x0 = InX();
        HasMoveInput = Mathf.Abs(x0) > 0.1f || JumpDown() || GrappleHeld();
        if (JumpDown()) buffer = jumpBuffer;
        jumpHeld = JumpHeld();
        if (BoostDown()) { boostTimer = boostTime; if (animator) animator.SetTrigger(HBoost); Boosted?.Invoke(); }
        UpdateEmote(x0);
        if (Input.GetKeyDown(KeyCode.R) && playerIndex == 0) Respawn();

        // grappin : on vise en continu (réticule), G lance le crochet, relâcher G lâche, saut = lâcher + saut
        regrabT -= Time.deltaTime;
        if (grounded) lastAnchor = null;
        AimTarget = grappling || firing ? null : (T.grappleZoya ? FindTargetZoya() : FindTarget());
        bool gHeld = GrappleHeld();
        bool gPressed = gHeld && !gWasHeld; gWasHeld = gHeld;
        if (gHeld && !grappling && !firing && AimTarget) FireHook(AimTarget);
        else if (T.grappleZoya && gPressed && !grappling && !firing) FireMiss();     // Zoya : rien d'accrochable visé -> le crochet part quand même et rebondit
        if (!gHeld) { if (grappling) ReleaseGrapple(false); else if (firing) CancelHook(); }
        else if (grappling && JumpReleaseDown()) { buffer = 0f; ReleaseGrapple(true); }
        if (!rb.isKinematic && transform.position.y < spawn.y - T.fallRespawnDepth) Respawn();
        UpdateAnimation();
    }

    void FixedUpdate()
    {
        // déplacé par un script (passage de porte, rappel par le fil) : la physique du perso est en pause.
        // (avant : « Setting linear velocity of a kinematic body » à chaque pas physique → console saturée, saccades)
        if (rb.isKinematic) { if (!float.IsNaN(lobbyYaw)) grounded = true; return; }   // lobby : posé, pose debout
        float dt = Time.fixedDeltaTime;
        wasGrounded = grounded;
        grounded = CheckGround();
        if (grounded) { coyote = coyoteTime; usedDouble = false; GroundY = transform.position.y; } else coyote -= dt;
        if (grounded && !wasGrounded)
        {
            landTimer = 0.18f;
            float impact = Mathf.Max(0f, -airVy);
            LandLag = Mathf.Clamp(impact * T.landLagPerImpact, 0f, T.landLagMax);      // amorti : courte perte d'élan si on tombe de haut
            Landed?.Invoke(impact); landImpact = impact; landedNow = true;
            if (animator) { animator.SetFloat(HImpact, impact); if (impact > 0.9f) animator.SetTrigger(HLand); }
        }
        if (!grounded) airVy = rb.linearVelocity.y;
        if (grounded && launched && rb.linearVelocity.y <= 0.05f)
        {   // réception d'un lancer : on reprend pied (vitesse ramenée au sprint, pas de glissade d'un mètre)
            launched = false;
            float lv = Vector3.Dot(rb.linearVelocity, right);
            if (!T.flowMovement && Mathf.Abs(lv) > sprintSpeed) rb.linearVelocity = right * Mathf.Sign(lv) * sprintSpeed + Vector3.up * rb.linearVelocity.y;
        }
        TrackSafe();
        buffer -= dt; boostTimer -= dt; landTimer -= dt; LandLag -= dt;
        // glissade : le collider se rétracte / se déplie en douceur (pas de « pop »)
        float wantH = sliding ? slideHeight : height;
        if (!Mathf.Approximately(colH, wantH)) { colH = Mathf.MoveTowards(colH, wantH, colliderLerp * dt); SetCollider(colH); }

        Vector3 v = rb.linearVelocity;
        float vx = Vector3.Dot(v, right), vy = v.y;
        float x = InX();
        if (Mathf.Abs(x) > 0.1f && wallLock <= 0f && !grappling) facing = Mathf.Sign(x);   // au grappin : il garde le sens de l'accroche (plus de demi-tour à chaque élan, 18/12/2026)

        if (firing) UpdateHook(dt);
        if (grappling) { Swing(x, dt); return; }
        if (climbZone && climbZone.Drive(this, rb, x, InUp(), InDown(), JumpDown(), dt)) return;   // grimpe au mur (ToyClimbZone, treillis du jardin)
        if (WallClimb(x, dt)) return;                                         // grimpe libre : GRIMPER maintenu contre n'importe quel mur

        // glissade
        bool ceiling = CeilingAbove();
        if (T.flowMovement && landedNow && InDown() && T.landSlideConvert > 0f)
        {   // chute -> glissade : la vitesse de chute devient de l'élan vers l'avant
            float dir = Mathf.Abs(vx) > 0.05f ? Mathf.Sign(vx) : facing;
            vx = dir * Mathf.Min(T.slideMaxSpeed, Mathf.Abs(vx) + landImpact * T.landSlideConvert);
            if (!sliding) { StartSlide(vx); vx = Vector3.Dot(rb.linearVelocity, right); }
            else slideTimer = slideTime;                             // glissade commencée avant la chute : on la relance
        }
        landedNow = false;
        if (!sliding && grounded && InDown() && Mathf.Abs(vx) > T.slideMinSpeed)
        {   // correctif 26/11/2026 : on repart de la vitesse de glissade (avant, l'ancienne vitesse l'écrasait)
            StartSlide(vx); if (T.slideBoostFix) vx = Vector3.Dot(rb.linearVelocity, right);
        }
        if (sliding)
        {
            slideTimer -= dt;
            // décélération progressive (exponentielle) : on glisse loin puis on s'arrête en douceur
            vx = Mathf.Lerp(vx, Mathf.Sign(vx) * T.slideEndSpeed, 1f - Mathf.Exp(-T.slideDecay * dt));
            if (T.flowMovement && T.slideSlopeAccel > 0f && grounded)
            {   // en descente, la glissade prend de la vitesse (gravité le long de la pente)
                float nr = Vector3.Dot(groundNormal, right);
                if (Mathf.Abs(nr) > 0.15f && Mathf.Sign(nr) == Mathf.Sign(vx))
                {
                    vx += Mathf.Sign(vx) * gravity * Mathf.Abs(nr) * groundNormal.y * T.slideSlopeAccel * dt;
                    vx = Mathf.Sign(vx) * Mathf.Min(Mathf.Abs(vx), T.slideMaxSpeed);
                    if (InDown()) slideTimer = Mathf.Max(slideTimer, 0.1f);       // on glisse tant que la pente descend
                }
            }
            if ((slideTimer <= 0 || !InDown()) && !ceiling) StopSlide();
        }
        else
        {
            float speed = boostTimer > 0 ? sprintSpeed : runSpeed;
            float target = x * speed * speedMul;
            bool braking = Mathf.Abs(target) < Mathf.Abs(vx) - 0.01f || (Mathf.Abs(vx) > 0.05f && Mathf.Sign(target) != Mathf.Sign(vx) && Mathf.Abs(x) > 0.1f);
            float a = !grounded ? airAccel
                    : braking ? groundDecel
                    : groundAccel * accelCurve.Evaluate(Mathf.Clamp01(Mathf.Abs(vx) / Mathf.Max(0.01f, speed)));
            if (T.flowMovement)
            {   // accélération réactive, arrêt glissé, demi-tour vif, élan au-delà de la course qui retombe doucement
                bool hasIn = Mathf.Abs(x) > 0.1f;
                bool turning = hasIn && Mathf.Abs(vx) > 0.05f && Mathf.Sign(x) != Mathf.Sign(vx);
                bool over = hasIn && !turning && Mathf.Abs(vx) > Mathf.Abs(target);
                if (grounded) a = turning ? T.groundTurnDecel : !hasIn ? T.groundStopDecel : over ? T.overspeedDecelGround : a;
                else a = turning ? airAccel : !hasIn ? T.airStopDecel : over ? T.overspeedDecelAir : airAccel;
            }
            if (LandLag > 0f) a *= T.landLagAccelMul;                          // réception lourde : on repart doucement
            if (wallLock > 0f && !grounded) { }                                // juste après un saut mural : pas de contrôle (on décolle du mur)
            else if (!((launched || carry) && !grounded && Mathf.Abs(vx) > Mathf.Abs(target) && (Mathf.Abs(target) < 0.01f || Mathf.Sign(vx) != -Mathf.Sign(target))))   // (Mathf.Sign(0) = +1 : sans le test du 0, l'élan vers la gauche était freiné)   // lancé / saut glissé : on ne freine pas en l'air
                vx = Mathf.MoveTowards(vx, target, a * dt);
        }

        // mouvements avancés : mur et rebord
        wallLock -= dt; mantleCd -= dt;
        if (grounded) carry = false;
        wallSide = !grounded && !sliding ? WallDir() : 0f;
        bool pushWall = wallSide != 0f && Mathf.Abs(x) > 0.1f && Mathf.Sign(x) == wallSide;
        if (!grounded && !sliding && mantleCd <= 0f && T.mantleHeight > 0f && vy < 0.4f)
        {
            float dir = Mathf.Abs(x) > 0.1f ? Mathf.Sign(x) : (Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) : 0f);
            if (dir != 0f && TryMantle(dir, out float rise))
            {
                vy = Mathf.Max(vy, Mathf.Sqrt(2f * FreeG * (rise + 0.015f)));
                vx = dir * Mathf.Max(Mathf.Abs(vx), runSpeed * 0.6f);
                mantleCd = 0.3f; Mantled?.Invoke(); climbAnimT = 0.35f;
            }
        }
        // agrippé au mur : seulement en vraie chute, loin du sol (17/12/2026 : au ras d'un obstacle, le jouet « restait en l'air »)
        onWall = T.wallSlide && pushWall && vy < -0.25f && !InDown()
              && !Physics.Raycast(transform.position + Vector3.up * 0.01f, Vector3.down, 0.18f, SolidMask, QueryTriggerInteraction.Ignore);
        if (grounded) wallHopUsed = false;
        if (T.flowMovement) Flow(x, ref vx, ref vy, pushWall, dt);

        // saut (+ saut annulable, coyote time, tampon)
        if (buffer > 0 && !ceiling)
        {
            if (coyote > 0)
            {
                vy = Mathf.Sqrt(2f * FreeG * jumpHeight); buffer = 0; coyote = 0;
                bool fromSlide = sliding || Time.time - slideEndT < 0.12f;    // tolérance : on lâche souvent ↓ en appuyant sur saut
                if (fromSlide)
                {   // saut glissé : saut long qui garde l'élan
                    if (sliding) StopSlide();
                    if (Mathf.Abs(vx) > 0.2f) { vx = Mathf.Sign(vx) * Mathf.Max(Mathf.Abs(vx), slideSpeed) * T.slideJumpBoost; carry = true; SlideJumped?.Invoke(); }
                }
                oneShotLock = 0; Play("Jump", true); Jumped?.Invoke(false); if (animator) animator.SetTrigger(HJump);
            }
            else if (pushWall && !wallHopUsed && wallLock <= 0f)
            {   // saut en poussant vers le mur (17/12/2026) : on monte le long du mur, sans être renvoyé en arrière ;
                // le rattrapage de rebord fait le reste. Une fois par saut (rendu au sol).
                wallHopUsed = true; buffer = 0; onWall = false; carry = false;
                vy = Mathf.Max(vy, Mathf.Sqrt(2f * FreeG * jumpHeight * T.wallJumpHeightMul)); vx = 0f;
                climbAnimT = 0.35f; Jumped?.Invoke(false); if (animator) animator.SetTrigger(HJump);
            }
            else if (T.wallJump && (!Auto || autoWallJump) && !pushWall && (wallSide != 0f || (T.flowMovement && wallCoyoteT > 0f)) && wallLock <= 0f)
            {   // saut mural : on repart à l'opposé du mur, double saut rendu
                if (wallSide == 0f) wallSide = lastWallSide;                    // coyote : le mur vient d'être quitté
                wallCoyoteT = 0f; wallRunT = 0f;
                vy = Mathf.Sqrt(2f * FreeG * jumpHeight * T.wallJumpHeightMul);
                vx = -wallSide * T.wallJumpPush; facing = -wallSide;
                wallLock = T.wallJumpLock; usedDouble = false; buffer = 0; onWall = false; carry = false;
                Jumped?.Invoke(false); WallJumped?.Invoke(-wallSide); if (animator) animator.SetTrigger(HJump);
            }
            else if (doubleJump && !usedDouble && !grappling) { vy = Mathf.Sqrt(2f * FreeG * jumpHeight * T.doubleJumpRatio); usedDouble = true; buffer = 0; PlayOneShot("DoubleJump", 0.9f); Jumped?.Invoke(true); if (animator) animator.SetTrigger(HDouble); }
        }
        if (flung && (vy <= 0f || grounded)) flung = false;                     // projeté par le grappin : vol complet jusqu'au sommet
        // vol libre (saut, chute d'un rebord) : gravité flottante de la section 3b ; lanceurs et projection du grappin : gravité générale
        bool freeFlight = !launched && !flung;
        float g = freeFlight ? FreeG * (vy < 0 ? T.jumpFallMultiplier : (jumpHeld ? 1f : T.jumpCutMultiplier))
                             : gravity * (vy < 0 ? fallMultiplier : 1f);
        // sommet du saut légèrement flottant (saut maintenu) : transition douce entre montée et chute
        if (!grounded && jumpHeld && Mathf.Abs(vy) < apexThreshold) g *= apexGravityMul;
        // chute rapide : ↓ maintenu en l'air (on choisit où retomber)
        if (!grounded && !sliding && InDown() && vy < 0.3f) g *= T.fastFallMul;
        if (!grounded || vy > 0) vy -= g * dt; else vy = Mathf.Max(vy, -T.groundStick);
        if (onWall && vy < -T.wallSlideMaxFall) vy = Mathf.MoveTowards(vy, -T.wallSlideMaxFall, 10f * dt);   // agrippé : on glisse doucement
        rb.linearVelocity = right * vx + Vector3.up * vy;
    }

    bool CheckGround()
    {
        Vector3 o = transform.position + Vector3.up * (radius + 0.02f);
        bool hit = Physics.SphereCast(o, radius * T.groundCheckRadiusMul, Vector3.down, out var gh, T.groundCheckDistance, SolidMask, QueryTriggerInteraction.Ignore);
        groundNormal = hit ? gh.normal : Vector3.up;
        return hit && rb.linearVelocity.y <= T.groundMaxVy;
    }
    bool CeilingAbove()
    {
        if (!sliding) return false;
        Vector3 o = transform.position + Vector3.up * (slideHeight * 0.5f);
        return Physics.SphereCast(o, radius * 0.9f, Vector3.up, out _, height - slideHeight * 0.5f, SolidMask, QueryTriggerInteraction.Ignore);
    }
    // ---------- mouvements avancés (04/12/2026) : mur, saut mural, rattrapage de rebord, saut glissé ----------
    // • Contre un mur en l'air, en poussant vers lui : Cosmo glisse lentement (agrippé).
    // • Saut près d'un mur en l'air : saut mural (repart à l'opposé ; rend le double saut s'il est activé).
    // • Un rebord qui arrive juste sous la hanche est « rattrapé » : petit coup de reins pour monter dessus.
    // • Sauter pendant une glissade : saut long qui garde l'élan de la glissade jusqu'à l'atterrissage.
    bool onWall, carry; float wallSide, wallLock, mantleCd;
    /// Test : autorise le saut mural au pilote automatique (désactivé : ses doubles sauts au ras des rebords deviendraient des sauts muraux).
    [System.NonSerialized] public bool autoWallJump;
    public bool IsWallSliding => onWall;
    public float WallSide => wallSide;                  // +1 : mur côté « right », -1 : de l'autre côté
    public event System.Action<float> WallJumped;       // côté vers lequel on repart
    public event System.Action Mantled, SlideJumped;
    float WallDir()
    {
        Vector3 c = transform.position + Vector3.up * (colH * 0.55f);
        for (int s = -1; s <= 1; s += 2)
            if (Physics.SphereCast(c, radius * 0.8f, right * s, out var h, radius * 0.2f + 0.012f, SolidMask, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(h.normal.y) < 0.3f) return s;
        return 0f;
    }
    // ---------- grimpe libre (18/12/2026) ----------
    // GRIMPER maintenu contre un mur (au sol ou en l'air) : le jouet s'y colle et monte, sans limite de hauteur.
    // GRIMPER + GLISSE (bas) : il redescend. En haut du mur, il se hisse sur le rebord. SAUT : saut mural à l'opposé.
    // Lâcher GRIMPER : on se décroche (glissade le long du mur si on pousse vers lui).
    [Tooltip("Vitesse de la grimpe libre (m/s)")] public float wallClimbSpeed = 0.5f;
    bool climbing; float climbSide, climbRegrab;
    public event System.Action ClimbStarted;
    bool WallClimb(float x, float dt)
    {
        climbRegrab -= dt;
        bool held = ClimbHeld();
        if (!climbing)
        {
            if (!held || sliding || climbRegrab > 0f || wallClimbSpeed <= 0f) return false;
            float side = Mathf.Abs(x) > 0.1f ? WallAhead(Mathf.Sign(x)) : 0f;
            if (side == 0f) side = WallAhead(facing);
            if (side == 0f) side = WallAhead(-facing);
            if (side == 0f) return false;
            climbing = true; climbSide = side; facing = side; usedDouble = false; carry = false; launched = false;
            ClimbStarted?.Invoke();
        }
        Vector3 v;
        if (buffer > 0f)
        {   // saut mural : on repart à l'opposé du mur
            climbing = false; climbRegrab = 0.3f; buffer = 0f;
            float vyJ = Mathf.Sqrt(2f * FreeG * jumpHeight * T.wallJumpHeightMul);
            facing = -climbSide; wallLock = T.wallJumpLock;
            rb.linearVelocity = right * (-climbSide * T.wallJumpPush) + Vector3.up * vyJ;
            Jumped?.Invoke(false); WallJumped?.Invoke(-climbSide); if (animator) animator.SetTrigger(HJump);
            return true;
        }
        if (!held) { climbing = false; return false; }
        float dir = InDown() ? -1f : 1f;
        if (dir < 0f && grounded) { climbing = false; return false; }      // redescendu jusqu'au sol
        if (WallAhead(climbSide) == 0f)
        {   // plus de mur à hauteur du corps : en haut, on se hisse sur le rebord ; sinon on se décroche
            climbing = false; climbRegrab = 0.3f;
            if (dir > 0f && TryLedge(climbSide, height * 1.3f, out float rise))
            {
                v = right * (climbSide * runSpeed * 0.6f) + Vector3.up * Mathf.Sqrt(2f * FreeG * (rise + 0.02f));
                rb.linearVelocity = v; mantleCd = 0.3f; climbAnimT = 0.35f; Mantled?.Invoke();
                return true;
            }
            if (dir > 0f)
            {   // bord fin (rebord du bac, cloison) : pas de place pour se poser, on bondit par-dessus
                rb.linearVelocity = right * (climbSide * runSpeed * 0.7f) + Vector3.up * Mathf.Sqrt(2f * FreeG * height * 0.8f);
                mantleCd = 0.3f; climbAnimT = 0.35f; Mantled?.Invoke();
                return true;
            }
            return false;
        }
        float vy = dir > 0f ? (HeadFree(transform.position, 0.015f) ? wallClimbSpeed : 0f) : -wallClimbSpeed * 1.4f;
        rb.linearVelocity = Vector3.up * vy;                                   // pas de poussée contre le mur : le frottement bloquerait la montée
        facing = climbSide; climbAnimT = 0.2f;
        return true;
    }
    bool TryMantle(float dir, out float rise) => TryLedge(dir, T.mantleHeight, out rise);
    bool TryLedge(float dir, float maxH, out float rise)
    {
        rise = 0f;
        Vector3 p = transform.position;
        // 1. un obstacle devant, au niveau des pieds
        if (!Physics.Raycast(p + Vector3.up * (radius * 0.6f), right * dir, radius + 0.03f, SolidMask, QueryTriggerInteraction.Ignore)) return false;
        // 2. le dessus du rebord, juste devant, pas plus haut que mantleHeight
        Vector3 top = p + right * dir * (radius + 0.025f) + Vector3.up * (maxH + 0.01f);
        if (!Physics.Raycast(top, Vector3.down, out var h, maxH + 0.01f, SolidMask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.7f) return false;
        rise = h.point.y - p.y;
        if (rise <= 0.005f || rise > maxH) return false;
        // 3. de la place pour le jouet au-dessus du rebord
        // flow : CheckCapsule comptait le collider du jouet lui-même, tout proche -> rebord souvent refusé (gardé tel quel sans flow)
        if (T.flowMovement) return FreeAt(h.point + Vector3.up * 0.008f, height);
        return !Physics.CheckCapsule(h.point + Vector3.up * (radius + 0.012f), h.point + Vector3.up * (height - radius), radius * 0.9f, SolidMask, QueryTriggerInteraction.Ignore);
    }

    // ---------- flow façon Mirror's Edge (10/12/2026, T.flowMovement) ----------
    Vector3 groundNormal = Vector3.up;
    float landImpact; bool landedNow;
    float wallRunT, wallCoyoteT, lastWallSide, prevVx; bool wallRunUsed, wallHopUsed;
    public bool IsWallRunning => wallRunT > 0f;
    float wallRunDir;
    int diagN;
    /// Mur (paroi quasi verticale) juste devant, du côté dir : renvoie dir, sinon 0.
    float WallAhead(float dir)
    {
        if (dir == 0f) return 0f;
        Vector3 c = transform.position + Vector3.up * (colH * 0.55f);
        return Physics.SphereCast(c, radius * 0.8f, right * dir, out var h, radius * 0.2f + 0.03f, SolidMask, QueryTriggerInteraction.Ignore)
               && Mathf.Abs(h.normal.y) < 0.3f ? dir : 0f;
    }
    public event System.Action Vaulted, WallRan;
    static readonly Collider[] overlap = new Collider[8];
    /// Capsule du jouet posée en p (pieds) libre de tout décor (le jouet lui-même ignoré).
    bool FreeAt(Vector3 p, float h)
    {
        int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (radius + 0.004f), p + Vector3.up * Mathf.Max(radius + 0.004f, h - radius), radius * 0.95f, overlap, SolidMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (overlap[i].attachedRigidbody != rb) return false;
        return true;
    }
    /// Rien juste au-dessus de la tête (sonde étroite : le mur contre lequel on est collé ne compte pas).
    bool HeadFree(Vector3 feet, float d)
    {
        Vector3 head = feet + Vector3.up * (colH - radius);
        return !Physics.SphereCast(head, radius * 0.5f, Vector3.up, out _, radius * 0.5f + d, SolidMask, QueryTriggerInteraction.Ignore);
    }
    void Flow(float x, ref float vx, ref float vy, bool pushWall, float dt)
    {
        Vector3 p = rb.position;
        bool canAct = !Auto || autoWallJump || Proto25DAutopilot.Bench;
        float vxBefore = prevVx; prevVx = vx;                    // vitesse du pas précédent (le choc contre un mur l'annule)
        // direction : celle du joystick (au contact d'une marche, le choc annule la vitesse), sinon celle de l'élan
        float dir = Mathf.Abs(x) > 0.1f ? Mathf.Sign(x) : (Mathf.Abs(vx) > 0.05f ? Mathf.Sign(vx) : 0f);
        float speedIn = Mathf.Max(Mathf.Abs(vx), Mathf.Abs(vxBefore));
        if (grounded) { wallRunUsed = false; wallRunT = 0f; }
        if (Proto25DAutopilot.Bench && grounded && dir != 0f && (diagN++ % 10) == 0
            && Physics.Raycast(p + Vector3.up * 0.005f, right * dir, out var dh, radius + 0.04f, SolidMask, QueryTriggerInteraction.Ignore) && !dh.collider.name.StartsWith("Sol"))
        {
            bool ray021 = Physics.Raycast(p + Vector3.up * (radius * 0.6f), right * dir, radius + 0.03f, SolidMask, QueryTriggerInteraction.Ignore);
            Vector3 top = p + right * dir * (radius + 0.025f) + Vector3.up * (T.vaultHeight + 0.01f);
            bool topHit = Physics.Raycast(top, Vector3.down, out var th, T.vaultHeight + 0.01f, SolidMask, QueryTriggerInteraction.Ignore);
            Debug.Log($"[FlowDiag] {dh.collider.name} d={dh.distance:F3} ray021={ray021} top={(topHit ? (th.point.y - p.y).ToString("F3") + " n=" + th.normal.y.ToString("F2") + " " + th.collider.name : "rien")} " +
                      $"libreDessus={(topHit ? FreeAt(th.point + Vector3.up * 0.008f, height) : false)} vy={vy:F2} vx={vx:F2} vit={speedIn:F2} glisse={sliding} y={p.y:F3}");
        }
        // 1. marche : un rebord de quelques cm devant les pieds est monté sans sauter (la vitesse est gardée)
        if (grounded && !sliding && dir != 0f && T.stepHeight > 0f && vy <= 0.05f
            && TryLedge(dir, T.stepHeight, out float rise) && FreeAt(p + Vector3.up * (rise + 0.003f) + right * dir * 0.01f, colH))
        { rb.position = p + Vector3.up * (rise + 0.003f); vy = 0f; vx = dir * speedIn; prevVx = vx; return; }
        // 2. vault : en courant vite vers un obstacle un peu plus haut, petit bond par-dessus sans perdre la vitesse
        if (grounded && !sliding && canAct && dir != 0f && T.vaultHeight > T.stepHeight && speedIn >= T.vaultMinSpeed
            && Mathf.Abs(x) > 0.1f && Mathf.Sign(x) == dir && TryLedge(dir, T.vaultHeight, out float vr) && vr > T.stepHeight)
        {
            vy = Mathf.Sqrt(2f * FreeG * (vr + 0.03f)); vx = dir * speedIn * T.vaultSpeedKeep; prevVx = vx;
            coyote = 0f; buffer = 0f; carry = true; mantleCd = 0.25f;
            Vaulted?.Invoke(); Mantled?.Invoke(); if (animator) animator.SetTrigger(HJump);
            return;
        }
        // 3. coin de plafond : en montée, la tête frôle un rebord -> on glisse de côté au lieu de se cogner
        if (!grounded && vy > 0f && T.cornerCorrection > 0f && !FreeAt(p + Vector3.up * (vy * dt + 0.004f), colH))
        {
            float pref = dir != 0f ? dir : facing;
            for (int k = 1; k <= 3; k++)
            {
                float off = T.cornerCorrection * k / 3f; bool done = false;
                foreach (float s in new[] { pref, -pref })
                {
                    Vector3 q = p + right * s * off;
                    if (FreeAt(q, colH) && FreeAt(q + Vector3.up * (vy * dt + 0.004f), colH)) { rb.position = q; done = true; break; }
                }
                if (done) break;
            }
        }
        // 4. course murale :
        //    - ↑ maintenu face à un mur (au sol ou en l'air) : Cosmo monte le long du mur, sans élan ni saut préalable ;
        //    - ou arrivé vite contre un mur en l'air en poussant vers lui.
        float wallAhead = WallAhead(dir != 0f ? dir : facing);
        // (Z / W / ↑ sont aussi des touches de saut : maintenus avec le saut, ils ne lancent pas la course murale ; 17/12/2026)
        bool upWall = wallAhead != 0f && InUpAny() && !JumpHeld();
        bool fastWall = !grounded && pushWall && vy > -0.2f && Mathf.Abs(vxBefore) >= T.wallRunMinSpeed;
        bool headroom = HeadFree(p, 0.04f);                          // pas de course murale sous un plafond (sinon elle se relance en boucle)
        if (canAct && T.wallRunTime > 0f && !wallRunUsed && wallRunT <= 0f && (upWall || fastWall) && headroom)
        {
            wallRunUsed = true; wallRunT = T.wallRunTime; wallRunDir = upWall ? wallAhead : wallSide;
            coyote = 0f; buffer = 0f;                                // (↑ est aussi une touche de saut : pas de saut en plus)
            facing = wallRunDir; WallRan?.Invoke();
        }
        if (wallRunT > 0f)
        {
            bool still = WallAhead(wallRunDir) != 0f && (InUpAny() || (Mathf.Abs(x) > 0.1f && Mathf.Sign(x) == wallRunDir));
            if (!still || !HeadFree(rb.position, 0.015f)) wallRunT = 0f;   // tête contre un plafond : on arrête
            else { wallRunT -= dt; vy = Mathf.Max(vy, T.wallRunSpeed); vx = 0f; onWall = false; }
        }
        // 5. coyote du saut mural
        if (wallSide != 0f) { lastWallSide = wallSide; wallCoyoteT = T.wallCoyote; } else wallCoyoteT -= dt;
    }

    void StartSlide(float vx) { sliding = true; slideTimer = slideTime; rb.linearVelocity = right * Mathf.Sign(vx) * Mathf.Max(Mathf.Abs(vx), slideSpeed) + Vector3.up * rb.linearVelocity.y; }
    void StopSlide() { if (sliding) slideEndT = Time.time; sliding = false; }
    float slideEndT = -9f;

    // ---------- grappin v2 (04/12/2026), façon Spider-Man ----------
    // 1. Visée : le meilleur point devant (dans le sens de l'input, sinon du regard), à portée, au-dessus de la main
    //    et VISIBLE (pas à travers un meuble). Il est montré par un réticule (ToyGrappleFx).
    // 2. Lancer : le crochet voyage jusqu'au point (hookSpeed) ; relâcher pendant le vol annule.
    // 3. Balancement : pendule à corde « inextensible mais pas rigide » : la corde retient (vitesse radiale
    //    sortante supprimée) mais peut prendre du mou (passage au-dessus de l'ancre, chute libre jusqu'à la tension).
    // 4. Lâcher (relâcher G) = projection ; SAUT pendant le balancement = lâcher + saut. Garder G enfoncé
    //    raccroche automatiquement le point suivant dès qu'il est à portée (enchaînement), jamais le même tout de suite.
    float ropeTarget;
    Vector3 ropeDir = Vector3.up; float swingT, swingSpeed, swingTilt, tiltVel, swingDir = 1f, zipTimer, stuckSwing;
    bool firing; Transform hookTarget, lastAnchor; Vector3 hookPos; float regrabT, flipT, flipDur = 0.5f, flipDir;

    public static readonly int SolidMask = ~((1 << 2) | (1 << Proto25DCamera.CameraLayer));
    public bool IsGrappling => grappling;
    public Transform Anchor => anchor;
    /// Crochet en vol (lancé, pas encore accroché).
    public bool IsFiring => firing;
    /// Point vers lequel vole le crochet (null : tir dans le vide, grappin Zoya).
    public Transform HookTarget => firing ? hookTarget : null;
    public Vector3 HookPosition => firing ? hookPos : (anchor ? anchor.position : HandPoint);
    /// Point visé (réticule) : le point que G accrocherait maintenant.
    public Transform AimTarget { get; private set; }
    public Vector3 HandPoint => transform.position + Vector3.up * height * 0.7f;
    public float RopeLength => ropeLen;
    public float SwingSpeed => swingSpeed;
    public event System.Action<Transform> GrappleFired, GrappleAttached;
    public event System.Action<Vector3> GrappleReleased;                // vitesse au lâcher

    Transform FindTarget()
    {
        if (grapplePoints == null || !controllable) return null;
        Transform best = null; float bestScore = float.MaxValue;
        Vector3 hand = HandPoint;
        float x = InX(); float dir = Mathf.Abs(x) > 0.1f ? Mathf.Sign(x) : facing;
        foreach (var p in grapplePoints)
        {
            if (!p || (p == lastAnchor && regrabT > 0f)) continue;
            Vector3 d = p.position - hand;
            float dist = d.magnitude;
            float ahead = Vector3.Dot(d, right) * dir;                  // > 0 : devant
            if (dist > grappleRange || dist < minRope * 0.8f || ahead < -T.grappleBehind || d.y < T.grappleMinRise) continue;
            if (T.grappleLineOfSight && Blocked(hand, p.position)) continue;
            float score = dist - ahead * 0.6f + (ahead < 0.03f ? 0.4f : 0f);   // préfère nettement les points devant
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }
    // ---------- grappin façon Zoya (10/12/2026, réglage « grappleZoya ») ----------
    // 1. Visée libre : direction donnée par le joystick (devant, ↑ plus haut, ↓ plus bas), dans le plan du couloir.
    //    Seuls les points accrochables (grapplePoints) dans un petit cône autour de cette direction sont attrapés ;
    //    sinon le crochet part tout droit, touche le décor (ou rien) et rebondit (GrappleMissed).
    // 2. Pendule pur : gravité + longueur de corde imposée + poussée gauche/droite du joueur, sans aide automatique.
    // 3. ↑ / ↓ : enrouler / dérouler la corde. 4. Lâcher (relâcher B2) ou saut : la vitesse acquise est gardée telle quelle.
    bool gWasHeld, missing, missHit; Vector3 missEnd;
    /// Crochet raté : point d'arrivée, et vrai s'il a touché une surface (non accrochable).
    public event System.Action<Vector3, bool> GrappleMissed;
    public bool ZoyaMode => T.grappleZoya;
    bool InUpAny() => InUp() || (controllable && !Auto && Axis(P + "_Vertical") > 0.5f);
    /// Direction de visée du grappin Zoya (plan du couloir).
    public Vector3 ZoyaAimDir
    {
        get
        {
            float x = InX(); float side = Mathf.Abs(x) > 0.3f ? Mathf.Sign(x) : facing;
            float a = (InUpAny() ? T.zoyaAimAngleUp : InDown() ? T.zoyaAimAngleDown : T.zoyaAimAngle) * Mathf.Deg2Rad;
            return (right * side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)).normalized;
        }
    }
    /// Où irait le crochet sans cible : premier obstacle sur la ligne de visée (hit = vrai), sinon bout de la portée.
    public Vector3 ZoyaAimEnd(out bool hit)
    {
        Vector3 hand = HandPoint, dir = ZoyaAimDir;
        hit = Physics.Raycast(hand, dir, out var h, grappleRange, SolidMask, QueryTriggerInteraction.Ignore);
        return hit ? h.point : hand + dir * grappleRange;
    }
    Transform FindTargetZoya()
    {
        if (grapplePoints == null || !controllable) return null;
        Vector3 hand = HandPoint, aim = ZoyaAimDir;
        float cosCone = Mathf.Cos(T.zoyaAimCone * Mathf.Deg2Rad);
        Transform best = null; float bestScore = float.MaxValue;
        foreach (var p in grapplePoints)
        {
            if (!p || (p == lastAnchor && regrabT > 0f)) continue;
            Vector3 d = p.position - hand; d -= depth * Vector3.Dot(d, depth);        // plan 2D du joueur
            float dist = d.magnitude;
            if (dist > grappleRange || dist < minRope * 0.8f) continue;
            float c = Vector3.Dot(d / dist, aim);
            if (c < cosCone) continue;
            if (Blocked(hand, p.position)) continue;                                  // un meuble devant : le crochet le touche d'abord
            float score = (1f - c) * 4f + dist * 0.2f;                                // le plus près de la ligne de visée
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }
    void FireMiss()
    {
        Vector3 hand = HandPoint;
        missEnd = ZoyaAimEnd(out missHit);
        firing = true; missing = true; hookTarget = null; hookPos = hand; swingDir = facing;
        GrappleFired?.Invoke(null);
    }

    static bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from; float L = d.magnitude;
        if (L < 0.12f) return false;
        // le point est souvent posé SUR un objet (suspension, étagère) : on ne teste pas les 10 derniers cm
        return Physics.Raycast(from, d / L, L - 0.10f, SolidMask, QueryTriggerInteraction.Ignore);
    }

    void FireHook(Transform t)
    {
        firing = true; missing = false; hookTarget = t; hookPos = HandPoint; swingDir = facing;
        GrappleFired?.Invoke(t);
    }
    void UpdateHook(float dt)
    {
        if (missing)
        {   // Zoya : le crochet va jusqu'au décor (ou au bout de la portée) puis rebondit, sans accrocher
            hookPos = Vector3.MoveTowards(hookPos, missEnd, T.hookSpeed * dt);
            if ((hookPos - missEnd).sqrMagnitude < 1e-6f) { missing = false; firing = false; GrappleMissed?.Invoke(missEnd, missHit); }
            return;
        }
        if (!hookTarget) { firing = false; return; }
        hookPos = Vector3.MoveTowards(hookPos, hookTarget.position, T.hookSpeed * dt);
        if (Vector3.Distance(HandPoint, hookTarget.position) > grappleRange * 1.3f) { firing = false; hookTarget = null; return; }   // trop loin : raté
        if ((hookPos - hookTarget.position).sqrMagnitude < 1e-6f) { firing = false; Attach(hookTarget); hookTarget = null; }
    }
    void CancelHook() { firing = false; missing = false; hookTarget = null; }

    void Attach(Transform best)
    {
        Vector3 hand = HandPoint;
        float ahead = Vector3.Dot(best.position - hand, right);
        swingDir = Mathf.Abs(ahead) > 0.03f ? Mathf.Sign(ahead) : facing;
        facing = swingDir;
        anchor = best; swingT = 0f; stuckSwing = 0f;
        ropeLen = Vector3.Distance(hand, best.position);
        if (T.grappleZoya)
        {   // Zoya : la corde garde la longueur au moment de l'accroche (pas de traction), le pendule fait le reste
            ropeLen = ropeTarget = Mathf.Clamp(ropeLen, minRope, grappleRange); zipTimer = 0f;
            grappling = true;
            if (sliding) StopSlide();
            GrappleAttached?.Invoke(best);
            Play("Grapple", true);
            return;
        }
        // depuis le sol : phase « tirée » (la toile soulève Cosmo avant le balancement), sinon le pendule
        // voudrait d'abord descendre et Cosmo s'écraserait contre le sol
        zipTimer = grounded ? T.zipTimeGround : T.zipTimeAir;
        ropeTarget = Mathf.Max(minRope, Mathf.Min(ropeLen * (grounded ? T.groundRopeShorten : ropeShorten), maxSwingRope));
        if (ropeLen > maxSwingRope + 0.05f) zipTimer = Mathf.Max(zipTimer, (ropeLen - ropeTarget) / T.zipSpeed + 0.05f);   // accroche de loin : on tire d'abord
        if (grounded) rb.linearVelocity = (best.position - hand).normalized * T.groundLaunchSpeed;
        grappling = true;
        if (sliding) StopSlide();
        GrappleAttached?.Invoke(best);
        // on garde la vitesse d'arrivée (élan), projetée sur l'arc dès la première frame dans Swing
        Play("Grapple", true);
    }
    void ReleaseGrapple(bool withJump)
    {
        grappling = false;
        var v = rb.linearVelocity;
        if (T.grappleZoya)
        {   // Zoya : on garde exactement la vitesse du balancement ; le saut ajoute un vrai saut vers le haut
            Vector3 zv = v;
            if (withJump) zv.y = Mathf.Max(zv.y, 0f) + Mathf.Sqrt(2f * FreeG * jumpHeight) * T.jumpReleaseMul;
            rb.linearVelocity = zv;
            usedDouble = false; buffer = 0f;
            lastAnchor = anchor; regrabT = T.regrabCooldown;
            flung = true; carry = true;            // pas de saut coupé ni de freinage en l'air : l'élan va jusqu'à l'atterrissage
            float zx = Vector3.Dot(zv, right);
            if (zv.magnitude > T.releaseFlipSpeed || withJump) { flipT = flipDur; flipDir = Mathf.Abs(zx) > 0.05f ? Mathf.Sign(zx) : facing; }
            Jumped?.Invoke(withJump || flipT > 0f);
            if (animator && withJump) animator.SetTrigger(HDouble);
            GrappleReleased?.Invoke(zv);
            PlayOneShot("Jump", 0.35f);
            return;
        }
        // projection : on garde (et amplifie un peu) la vitesse de l'arc ; lâcher en montée envoie haut et loin
        float rising = Mathf.Clamp01(v.y / 1.0f);
        Vector3 fwd = right * (Mathf.Abs(Vector3.Dot(v, right)) > 0.1f ? Mathf.Sign(Vector3.Dot(v, right)) : facing);
        Vector3 nv = v * releaseFling + fwd * T.releaseForward;
        // « pop » vers le haut au lâcher (plus fort si on lâche en remontant), comme Spider-Man
        nv.y = Mathf.Max(nv.y, 0f) + releaseBoost * (0.6f + 0.4f * rising);
        if (withJump) nv.y += Mathf.Sqrt(2f * FreeG * jumpHeight) * T.jumpReleaseMul;
        nv = Vector3.ClampMagnitude(nv, swingMaxSpeed * 1.6f);
        rb.linearVelocity = nv;
        usedDouble = false; buffer = 0f;    // comme Spidey : on peut encore faire un saut en l'air après le lâcher
        lastAnchor = anchor; regrabT = T.regrabCooldown; flung = true;
        // vrille si on part vite (sens = sens du déplacement)
        float vx = Vector3.Dot(nv, right);
        if (nv.magnitude > T.releaseFlipSpeed || withJump) { flipT = flipDur; flipDir = Mathf.Abs(vx) > 0.05f ? Mathf.Sign(vx) : facing; }
        Jumped?.Invoke(withJump || flipT > 0f);
        if (animator && withJump) animator.SetTrigger(HDouble);
        GrappleReleased?.Invoke(nv);
        PlayOneShot("Jump", 0.35f);
    }
    void Swing(float x, float dt)
    {
        if (T.grappleZoya) { SwingZoya(x, dt); return; }
        // la corde se raccourcit un peu juste après l'accroche (on tire sur la toile, plus vite pendant la
        // phase « tirée »), puis reste à longueur fixe
        zipTimer -= dt; swingT += dt;
        // grimper / descendre le long de la corde : ↑ = on remonte, ↓ = on donne du mou
        if (InUp() || (Auto && Proto25DAutopilot.JumpHold)) ropeTarget = Mathf.Max(minRope, ropeTarget - climbSpeed * dt);
        else if (InDown()) ropeTarget = Mathf.Min(grappleRange, ropeTarget + climbSpeed * 0.7f * dt);
        ropeLen = Mathf.MoveTowards(ropeLen, ropeTarget, (zipTimer > 0 ? T.zipSpeed : Mathf.Max(reelSpeed, climbSpeed)) * dt);

        Vector3 hand = rb.position + Vector3.up * height * 0.7f;
        Vector3 d = hand - anchor.position;
        float len = d.magnitude;
        Vector3 n = d / Mathf.Max(len, 1e-4f);                     // de l'ancre vers la main
        Vector3 t = Vector3.Cross(depth, n).normalized;              // tangente de l'arc dans le plan du couloir
        if (Vector3.Dot(t, right) < 0) t = -t;                       // orientée vers la droite de l'écran (fixe)
        Vector3 v = rb.linearVelocity;
        v += Vector3.down * gravity * swingGravity * dt;             // la gravité agit toujours (la corde ne fait que retenir)

        if (len >= ropeLen - 0.005f)
        {
            // corde tendue : pendule. Composante tangentielle = vitesse le long de l'arc
            float vt = Vector3.Dot(v, t);
            // assistance vers l'avant : surtout dans la moitié basse de l'arc, comme Spider-Man qui « plonge »
            float low = Mathf.Clamp01(Vector3.Dot(n, Vector3.down));
            vt += swingDir * swingAssist * (0.4f + 0.6f * low) * Mathf.SmoothStep(0f, 1f, swingT / Mathf.Max(0.01f, T.swingRampTime)) * dt;   // élan progressif vers l'avant
            vt += x * swingPump * dt;
            vt *= Mathf.Exp(-swingDamping * dt);
            vt = Mathf.Clamp(vt, -swingMaxSpeed, swingMaxSpeed);
            // radial : la corde empêche de s'éloigner, mais on peut se rapprocher de l'ancre (mou)
            float vr = Mathf.Min(Vector3.Dot(v, n), 0f);
            float stretch = len - ropeLen;
            v = t * vt + n * vr - n * Mathf.Max(0f, stretch) * ropeStiffness;   // corde tendue sans à-coup
            // au sol, l'arc ne doit pas pousser dans le plancher : on garde au moins une petite montée
            if (grounded && v.y < 0.15f) v.y = 0.15f;
            // bloqué contre un obstacle (tête de lit, meuble) : la toile tire vers l'ancre pour passer par-dessus
            float realSpeed = rb.linearVelocity.magnitude;
            stuckSwing = realSpeed < 0.35f ? stuckSwing + dt : Mathf.Max(0f, stuckSwing - dt * 0.5f);
            if (stuckSwing > 0.06f)
            {
                ropeTarget = Mathf.Max(minRope, ropeTarget - 1.8f * dt);
                ropeLen = Mathf.Max(minRope, ropeLen - 1.8f * dt);
                v += -n * 1.1f + Vector3.up * 0.9f + right * swingDir * 0.3f;   // on « passe par-dessus »
            }
        }
        else
        {
            // corde molle (accroche en l'air, ou passage au-dessus de l'ancre) : chute libre + un peu de contrôle
            v += right * x * airAccel * T.slackAirControl * dt;
        }
        v -= depth * Vector3.Dot(v, depth);                          // on reste dans le plan du couloir
        v = Vector3.ClampMagnitude(v, swingMaxSpeed * 1.4f);
        rb.linearVelocity = v;
        ropeDir = -n; swingSpeed = Vector3.Dot(v, t);
    }
    void SwingZoya(float x, float dt)
    {
        swingT += dt;
        // enrouler (↑) / dérouler (↓) la corde
        if (InUpAny() || (Auto && Proto25DAutopilot.JumpHold)) ropeTarget = Mathf.Max(minRope, ropeTarget - T.zoyaReelSpeed * dt);
        else if (InDown()) ropeTarget = Mathf.Min(grappleRange, ropeTarget + T.zoyaReelSpeed * dt);
        ropeLen = ropeTarget;

        Vector3 hand = rb.position + Vector3.up * height * 0.7f;
        Vector3 d = hand - anchor.position;
        float len = d.magnitude;
        Vector3 n = d / Mathf.Max(len, 1e-4f);                       // de l'ancre vers la main
        Vector3 t = Vector3.Cross(depth, n).normalized;
        if (Vector3.Dot(t, right) < 0) t = -t;
        Vector3 v = rb.linearVelocity;
        v += Vector3.down * gravity * T.zoyaGravityMul * dt;           // gravité du balancement (plus franche que le saut)

        if (T.zoyaRigid && (!grounded || len > ropeLen))
        {
            // corde RIGIDE : la vitesse est purement tangentielle (ni éloignement ni mou) et la position est
            // recalée exactement à la longueur de corde (enroulement compris) ; au sol, elle peut se détendre
            v -= n * Vector3.Dot(v, n);
            v += t * x * T.zoyaPump * dt;
            Vector3 fix = n * (ropeLen - len);
            rb.position += fix; hand += fix;
        }
        else if (len >= ropeLen - 0.005f)
        {
            // contrainte de distance : la corde empêche de s'éloigner de l'ancre (pendule) ; elle peut se détendre
            float vr = Vector3.Dot(v, n);
            if (vr > 0f) v -= n * vr;
            v += t * x * T.zoyaPump * dt;                               // le joueur se balance avec gauche / droite
            float stretch = len - ropeLen;                              // corde trop longue (enroulement) : on rattrape la moitié par pas
            if (stretch > 0f)
            {   // vitesse vers l'ancre IMPOSÉE (pas ajoutée à chaque pas : sinon la corde rebondit et se détend)
                float want = -Mathf.Min(stretch * 0.5f / dt, 2f), cur = Vector3.Dot(v, n);
                if (cur > want) v += n * (want - cur);
            }
        }
        else v += right * x * airAccel * T.slackAirControl * dt;      // corde molle : chute libre + un peu de contrôle

        v *= Mathf.Exp(-T.zoyaDamping * dt);
        v -= depth * Vector3.Dot(v, depth);                            // axe de profondeur verrouillé
        v = Vector3.ClampMagnitude(v, T.zoyaMaxSpeed);
        rb.linearVelocity = v;
        ropeDir = -n; swingSpeed = Vector3.Dot(v, t);
    }
    // (le dessin de la corde, du crochet et du réticule est dans ToyGrappleFx)

    // ---------- mécanismes de la maison (rework 26/11/2026) ----------
    /// Multiplicateur de vitesse imposé par le décor (piège de l'évier : 0,5). Remis à 1 en sortant.
    [System.NonSerialized] public float speedMul = 1f;
    /// Vitesse utilisée par l'Animator quand le perso est déplacé par un script (passage de porte).
    [System.NonSerialized] public Vector3? animVelocityOverride;
    bool launched, flung;
    /// Lanceur (grille-pain) : projette le perso ; l'élan est conservé en l'air jusqu'à l'atterrissage.
    public void Launch(Vector3 v)
    {
        grappling = false; firing = false;
        if (sliding) StopSlide();
        rb.linearVelocity = v; launched = true; carry = false; usedDouble = false; buffer = 0; coyote = 0;
        Jumped?.Invoke(false); if (animator) animator.SetTrigger(HJump);
    }
    /// Rebond sur la tête d'un boss (façon Mario, 25/12/2026) : hauteur = ratio × saut, élan horizontal gardé, double saut rendu.
    public void Rebondir(float ratio)
    {
        if (!rb || rb.isKinematic) return;
        if (sliding) StopSlide();
        float vx = Vector3.Dot(rb.linearVelocity, right);
        rb.linearVelocity = right * vx + Vector3.up * Mathf.Sqrt(2f * FreeG * jumpHeight * ratio);
        usedDouble = false; buffer = 0; coyote = 0;
        Jumped?.Invoke(false); if (animator) animator.SetTrigger(HJump);
    }
    // dernier sol sûr (hors danger) : on y revient après une brûlure ou une morsure
    readonly System.Collections.Generic.Queue<(float t, Vector3 p)> safeTrail = new System.Collections.Generic.Queue<(float, Vector3)>();
    [System.NonSerialized] public int dangerContacts;
    public Vector3 LastSafe { get; private set; }
    void TrackSafe()
    {
        if (grounded && dangerContacts == 0 && controllable) safeTrail.Enqueue((Time.time, transform.position));
        while (safeTrail.Count > 0 && Time.time - safeTrail.Peek().t > 0.35f) LastSafe = safeTrail.Dequeue().p;   // position d'il y a 0,35 s
        if (LastSafe == Vector3.zero) LastSafe = spawn;
    }

    /// Banc de mesure (ToyTuningBench) : appui sur le saut injecté au pas physique, pour des mesures reproductibles.
    public void BenchPressJump() { buffer = jumpBuffer; }

    /// Téléporte le perso (porte entre deux niveaux). checkpoint = devient le point de reprise.
    public void TeleportTo(Vector3 pos, bool checkpoint)
    {
        if (checkpoint) spawn = pos;
        grappling = false; firing = false; if (sliding) StopSlide();
        rb.position = pos; transform.position = pos; if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        // la profondeur bloquée change : on réapplique la contrainte sur la nouvelle position
        rb.constraints = rb.constraints;
    }

    public void Respawn()
    {
        if (rb.isKinematic) return;                  // en plein rappel / passage de porte : le script qui déplace le perso décide
        grappling = false; firing = false; if (sliding) StopSlide();
        rb.position = spawn; transform.position = spawn; rb.linearVelocity = Vector3.zero;
    }

    void OnTriggerStay(Collider other)
    {
        if (other.GetComponent<Proto25DBoostPad>()) boostTimer = Mathf.Max(boostTimer, 0.5f);
    }

    // ---------- animations (clips Legacy de Cosmo) ----------
    // Une animation « ponctuelle » (double saut, lâcher du grappin, réception) est jouée EN ENTIER :
    // la boucle d'animation ne peut pas la remplacer tant que le verrou n'est pas écoulé.
    float oneShotLock; string oneShot = "";
    void Play(string clip, bool restart = false)
    {
        if (!anim || anim[clip] == null) return;
        if (current == clip && !restart) return;
        current = clip;
        anim[clip].speed = 1f;
        if (restart) { anim.Stop(clip); anim[clip].time = 0; anim.CrossFade(clip, 0.06f, PlayMode.StopAll); }
        else anim.CrossFade(clip, 0.12f);
    }
    void PlayOneShot(string clip, float maxLock = 1.0f)
    {
        if (!anim || anim[clip] == null) { Play(clip, true); return; }
        Play(clip, true);
        oneShot = clip; oneShotLock = Mathf.Min(anim[clip].length, maxLock);
    }
    void UpdateAnimation()
    {
        if (pivot)
        {
            float yaw = !float.IsNaN(lobbyYaw) ? yawRight + lobbyYaw : !float.IsNaN(turnYaw) ? yawRight + turnYaw : facing > 0 ? yawRight : yawRight + 180f;
            // sur le treillis (18/12/2026) : le jouet se tourne vers le mur. La caméra du jardin est très de biais :
            // face au mur pile, on le voyait de profil ; on le tourne à mi-chemin entre le mur et l'axe de la caméra,
            // pour qu'on le voie de dos en train de grimper
            if (IsClimbing && float.IsNaN(lobbyYaw) && float.IsNaN(turnYaw))
            {
                var camM = Camera.main;
                Vector3 away = camM ? Vector3.ProjectOnPlane(transform.position - camM.transform.position, Vector3.up).normalized : depth;
                float side = Mathf.Sign(Vector3.Dot(away, depth)); if (side == 0f) side = 1f;
                Vector3 look = Vector3.Slerp(depth * side, away, climbFaceCamera);
                yaw = yawRight + Vector3.SignedAngle(right, look, Vector3.up);
            }
            // au grappin : le corps s'aligne sur la toile (jambes devant), en pivotant autour de la MAIN
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float targetTilt = 0f;
            if (grappling)
            {
                // le corps suit la corde avec un temps de retard (ressort légèrement sous-amorti : les jambes
                // « traînent » puis dépassent un peu au bout de l'arc), penché dans le sens du mouvement
                float ropeAngle = Vector3.SignedAngle(Vector3.up, ropeDir, depth);
                targetTilt = Mathf.Clamp(ropeAngle, -80f, 80f) - Mathf.Clamp(swingSpeed * 12f, -24f, 24f);
                tiltVel += ((targetTilt - swingTilt) * 160f - tiltVel * 15f) * dt;
                swingTilt += tiltVel * dt;
            }
            else
            {
                tiltVel = 0f;
                swingTilt = Mathf.Lerp(swingTilt, 0f, 1 - Mathf.Exp(-9f * dt));
            }
            Vector3 axis = transform.InverseTransformDirection(depth);
            Quaternion lean = Quaternion.AngleAxis(swingTilt, axis);
            pivotBase = pivotBaseSet ? pivotBase : pivot.localRotation; pivotBaseSet = true;
            pivotBase = Quaternion.Slerp(pivotBase, lean * Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-T.turnSpeed * dt));
            // vrille au lâcher : un tour complet dans le sens du déplacement, centré sur le ventre, qui ralentit en fin de tour
            float flip = 0f;
            if (flipT > 0f)
            {
                flipT -= dt;
                if (grounded || grappling) flipT = 0f;
                float u = 1f - Mathf.Clamp01(flipT / flipDur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                float s = Mathf.Sign(Vector3.Dot(Vector3.Cross(depth, Vector3.up), right));   // signe pour « la tête part vers l'avant »
                flip = s * flipDir * 360f * (flipT > 0f ? e : 1f);
            }
            Quaternion flipQ = Quaternion.AngleAxis(flip, axis);
            pivot.localRotation = flipQ * pivotBase;
            Vector3 handLocal = Vector3.up * height * 0.7f, bellyLocal = Vector3.up * height * 0.45f;
            pivot.localPosition = (handLocal - lean * handLocal) + (bellyLocal - flipQ * bellyLocal);   // balancement autour de la main, vrille autour du ventre
        }
        if (animator) { DriveAnimator(); return; }
        if (!anim) return;
        oneShotLock -= Time.deltaTime;
        if (emoting) return;                                                    // l'emote tourne en boucle jusqu'au prochain input
        float vx = Mathf.Abs(Vector3.Dot(rb.linearVelocity, right)), vy = rb.linearVelocity.y;
        if (IsClimbing && anim["Climb"] != null) { Play("Climb"); anim["Climb"].speed = Mathf.Clamp(rb.linearVelocity.magnitude / 0.42f, 0f, 1.3f); return; }
        if (grappling)
        {   // pose de suspension fixe (18/12/2026) : le clip en boucle donnait l'impression de nager dans l'air
            Play("Grapple");
            var gs = anim["Grapple"]; if (gs != null) { gs.speed = 0f; gs.normalizedTime = grappleHoldPose; }
            return;
        }
        if (oneShotLock > 0 && !(grounded && oneShot != "Landing")) return;     // laisse finir l'animation ponctuelle
        if (sliding) Play("Slide");
        else if (!grounded) { if (vy > 0.1f) { if (current != "Jump") Play("Jump"); } else Play("Falling"); }
        else if (!wasGroundedAnim) PlayOneShot("Landing", 0.25f);
        else if (boostTimer > 0 && vx > 0.3f) Play(boostTimer > boostTime - 0.25f ? "SuddenBoost" : "MaxSpeedSprint");
        else if (vx > 0.15f) Play("NormalRun");
        else Play("Idle");
        wasGroundedAnim = grounded;
    }
    bool wasGroundedAnim = true;
    [Tooltip("Grappin : moment (0-1) du clip Grapple gardé comme pose de suspension fixe")] [Range(0f, 1f)] public float grappleHoldPose = 0.875f;
    bool grapplePosed;
    static readonly int HGrappinState = Animator.StringToHash("Grappin");
    Quaternion pivotBase; bool pivotBaseSet;

    /// Animator : l'état est choisi par les transitions du contrôleur ; ici on ne fait que nourrir les paramètres
    /// (lissés pour que les Blend Trees glissent d'une animation à l'autre sans coupure).
    void DriveAnimator()
    {
        float dt = Time.deltaTime;
        bool lobby = !float.IsNaN(lobbyYaw);                                     // lobby : debout, immobile
        Vector3 vel = lobby ? Vector3.zero : animVelocityOverride ?? rb.linearVelocity;
        float vx = Mathf.Abs(Vector3.Dot(vel, right)) + (animVelocityOverride.HasValue ? Mathf.Abs(Vector3.Dot(vel, depth)) : 0f);
        animator.SetFloat(HSpeed, vx, 0.12f, dt);                                  // m/s (seuils du Blend Tree en m/s)
        animator.SetFloat(HVelY, lobby ? 0f : rb.linearVelocity.y, 0.08f, dt);
        animator.SetBool(HGrounded, grounded || lobby);
        animator.SetBool(HSlide, sliding);
        animator.SetBool(HGrapple, grappling);
        animator.SetBool(HEmote, emoting);
        if (!climbParamChecked) { climbParamChecked = true; foreach (var prm in animator.parameters) if (prm.nameHash == HClimb) hasClimbParam = true; }
        climbAnimT -= dt;
        if (hasClimbParam) animator.SetBool(HClimb, IsClimbing || (!grounded && !grappling && (wallRunT > 0f || climbAnimT > 0f)));
        // sur le treillis : les bras et les jambes avancent au rythme de la montée, et s'arrêtent quand on ne bouge plus
        float climbRate = IsClimbing ? Mathf.Clamp(rb.linearVelocity.magnitude / 0.42f, 0f, 1.3f) : 1f;
        animator.speed = Mathf.MoveTowards(animator.speed, climbRate, dt * 6f);
        // grappin (18/12/2026) : le clip « Grapple » en boucle faisait battre bras et jambes, on aurait dit qu'il nageait
        // dans l'air. On le fige sur une pose de suspension (bras vers la corde, jambes pendantes) ; le balancement,
        // l'inclinaison et les jambes qui traînent (ToyGrappleFx) donnent le mouvement.
        if (grappling && !grapplePosed && animator.HasState(0, HGrappinState))
        { grapplePosed = true; animator.CrossFade(HGrappinState, 0.12f, 0, grappleHoldPose); }
        if (!grappling) grapplePosed = false;
        animator.SetFloat(HSwing, grappling ? 0f : 0.5f);
        // cadence : les pieds suivent la vitesse réelle (pas de patinage), bornée pour rester lisible
        animator.SetFloat(HRunRate, Mathf.Clamp(vx / Mathf.Max(0.01f, runSpeed), 0.55f, 1.25f), 0.15f, dt);
    }

    bool debugHud;
    void OnGUI()
    {
        var e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F1) { debugHud = !debugHud; e.Use(); }
        if (ToyPartyManager.MasquerHud) return;   // menus ouverts (interface d'Adam) : pas d'aide de debug par-dessus
        GUI.color = new Color(1, 1, 1, 0.85f);
        if (!debugHud && (!ToyScreens.InGame || ToyHud.Active)) return;   // aide clavier : cachée sous les menus et quand le HUD est là (F1 la remontre)
        GUI.Label(new Rect(16, 12, 1400, 24), "PROTO 2,5D   |   ← → / Q D : courir   ↑ / Espace / F : sauter (↑ face à un mur = course murale)   ↓ / S : glisser (saut pendant la glissade = saut long ; en l'air = chute rapide)   saut contre un mur = saut mural   G / Maj : grappin (maintenir = lancer sur le point visé ; ↑ grimper, ↓ descendre ; saut = lâcher + saut ; lâcher = projection)   H : boost   R : reprise   F1 : debug");
        if (debugHud)
        {
            var v = rb ? rb.linearVelocity : Vector3.zero;
            GUI.Label(new Rect(16, 36, 1200, 24),
                $"sol={grounded}  glisse={sliding}  grappin={grappling} ({(anchor ? anchor.name : "-")})  corde={ropeLen:F2}/{ropeTarget:F2}  vitesse=({Vector3.Dot(v, right):F2}, {v.y:F2})  " +
                $"double={(doubleJump ? (usedDouble ? "utilisé" : "dispo") : "OFF")}  anim={current}{(oneShotLock > 0 ? " (verrou " + oneShotLock.ToString("F2") + ")" : "")}");
        }
    }
}
