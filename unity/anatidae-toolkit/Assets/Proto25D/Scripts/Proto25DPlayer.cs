/*
 Prototype 2,5D — contrôleur de Cosmo (test de la map « couloir »).
 Déplacement sur un seul axe (le couloir de jeu), profondeur bloquée.
 Touches : ← → / Q D / A : courir   ↑ Z W Espace F : sauter   ↓ S : glisser
           G / Maj : grappin (maintenir)   H / Ctrl : boost   R : revenir au départ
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
        HBoost = Animator.StringToHash("Boost"), HHurt = Animator.StringToHash("Hurt"), HKo = Animator.StringToHash("KO");
    /// Réactions jouées par le gestionnaire de partie (rappel par le fil, K.O.).
    public void AnimHurt() { if (animator) animator.SetTrigger(HHurt); }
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
    /// Faux pendant un rappel par le fil de remontage ou après un OUT! : les entrées sont ignorées.
    [HideInInspector] public bool controllable = true;
    public static readonly System.Collections.Generic.List<Proto25DPlayer> All = new System.Collections.Generic.List<Proto25DPlayer>();
    void OnEnable() { if (!All.Contains(this)) All.Add(this); All.Sort((a, b) => a.playerIndex.CompareTo(b.playerIndex)); }
    void OnDisable() { All.Remove(this); }

    // état lu par la caméra et le gestionnaire de partie
    public bool IsGrounded => grounded;
    public bool IsSliding => sliding;
    public bool IsEmoting => emoting;
    public float GroundY { get; private set; }          // hauteur du dernier sol touché (la caméra ne suit pas les sauts)
    public float Facing => facing;
    public Vector3 Velocity => rb ? rb.linearVelocity : Vector3.zero;
    public bool HasMoveInput { get; private set; }      // un input de mouvement ce frame (annule l'emote et sa caméra)

    // ---------- entrées (clavier + borne si configurée) ----------
    static float Axis(string a) { try { return Input.GetAxisRaw(a); } catch { return 0; } }
    static bool Btn(string b) { try { return Input.GetButton(b); } catch { return false; } }
    static bool BtnDown(string b) { try { return Input.GetButtonDown(b); } catch { return false; } }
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
        return Mathf.Clamp(x, -1, 1);
    }
    bool InDown() => controllable && (Auto ? Proto25DAutopilot.Down : (UseSet(0) && K(KeyCode.S)) || (UseSet(1) && K(KeyCode.DownArrow)) || Axis(P + "_Vertical") < -0.5f);
    /// « Haut » maintenu (passage de porte vers l'arrière-plan).
    public bool WantsUp => InUp();
    bool InUp() => controllable && ((UseSet(0) && (K(KeyCode.Z) || K(KeyCode.W))) || (UseSet(1) && K(KeyCode.UpArrow)));
    bool JumpDown() => controllable && (Auto ? Proto25DAutopilot.Jump :
        (UseSet(0) && (KD(KeyCode.Z) || KD(KeyCode.W) || KD(KeyCode.F))) || (UseSet(1) && (KD(KeyCode.UpArrow) || KD(KeyCode.Keypad1) || (Solo && KD(KeyCode.Space)))) || BtnDown(P + "_B1"));
    bool JumpHeld() => controllable && (Auto ? Proto25DAutopilot.JumpHold :
        (UseSet(0) && (K(KeyCode.Z) || K(KeyCode.W) || K(KeyCode.F))) || (UseSet(1) && (K(KeyCode.UpArrow) || K(KeyCode.Keypad1) || (Solo && K(KeyCode.Space)))) || Btn(P + "_B1"));
    bool GrappleHeld() => controllable && (Auto ? Proto25DAutopilot.Grapple :
        (UseSet(0) && K(KeyCode.G)) || (UseSet(1) && (K(KeyCode.Keypad2) || (Solo && (K(KeyCode.LeftShift) || K(KeyCode.RightShift))))) || Btn(P + "_B2"));
    bool BoostDown() => controllable && ((UseSet(0) && KD(KeyCode.H)) || (UseSet(1) && (KD(KeyCode.Keypad3) || (Solo && KD(KeyCode.LeftControl)))) || BtnDown(P + "_B3"));
    bool EmoteDown() => controllable && ((UseSet(0) && KD(KeyCode.E)) || (UseSet(1) && KD(KeyCode.Keypad0)));

    // ---------- emote : immobile au sol, E (ou rester accroupi 0,4 s sans bouger) ; le moindre mouvement l'annule ----------
    bool emoting; float crouchIdle;
    public string emoteClip = "Gangnam";
    void UpdateEmote(float x)
    {
        bool idle = grounded && !sliding && !grappling && Mathf.Abs(Vector3.Dot(rb.linearVelocity, right)) < 0.08f;
        crouchIdle = idle && InDown() && Mathf.Abs(x) < 0.1f ? crouchIdle + Time.deltaTime : 0f;
        if (!emoting && idle && (EmoteDown() || crouchIdle > 0.4f)) { emoting = true; crouchIdle = -99f; Play(emoteClip, true); }
        if (emoting && (HasMoveInput || !grounded)) { emoting = false; current = ""; }
    }

    bool jumpHeld;
    void Update()
    {
        float x0 = InX();
        HasMoveInput = Mathf.Abs(x0) > 0.1f || JumpDown() || GrappleHeld();
        if (JumpDown()) buffer = jumpBuffer;
        jumpHeld = JumpHeld();
        if (BoostDown()) { boostTimer = boostTime; if (animator) animator.SetTrigger(HBoost); }
        UpdateEmote(x0);
        if (Input.GetKeyDown(KeyCode.R) && playerIndex == 0) Respawn();

        // grappin : on accroche le point le plus proche au-dessus, on lâche en relâchant
        if (GrappleHeld() && !grappling) TryGrapple();
        if (!GrappleHeld() && grappling) ReleaseGrapple();

        if (rope)
        {
            rope.enabled = grappling;
            if (grappling) DrawRope();
        }
        if (!rb.isKinematic && transform.position.y < spawn.y - T.fallRespawnDepth) Respawn();
        UpdateAnimation();
    }

    void FixedUpdate()
    {
        // déplacé par un script (passage de porte, rappel par le fil) : la physique du perso est en pause.
        // (avant : « Setting linear velocity of a kinematic body » à chaque pas physique → console saturée, saccades)
        if (rb.isKinematic) return;
        float dt = Time.fixedDeltaTime;
        wasGrounded = grounded;
        grounded = CheckGround();
        if (grounded) { coyote = coyoteTime; usedDouble = false; GroundY = transform.position.y; } else coyote -= dt;
        if (grounded && !wasGrounded)
        {
            landTimer = 0.18f;
            float impact = Mathf.Max(0f, -airVy);
            LandLag = Mathf.Clamp(impact * T.landLagPerImpact, 0f, T.landLagMax);      // amorti : courte perte d'élan si on tombe de haut
            Landed?.Invoke(impact);
            if (animator) { animator.SetFloat(HImpact, impact); if (impact > 0.9f) animator.SetTrigger(HLand); }
        }
        if (!grounded) airVy = rb.linearVelocity.y;
        if (grounded && launched && rb.linearVelocity.y <= 0.05f)
        {   // réception d'un lancer : on reprend pied (vitesse ramenée au sprint, pas de glissade d'un mètre)
            launched = false;
            float lv = Vector3.Dot(rb.linearVelocity, right);
            if (Mathf.Abs(lv) > sprintSpeed) rb.linearVelocity = right * Mathf.Sign(lv) * sprintSpeed + Vector3.up * rb.linearVelocity.y;
        }
        TrackSafe();
        buffer -= dt; boostTimer -= dt; landTimer -= dt; LandLag -= dt;
        // glissade : le collider se rétracte / se déplie en douceur (pas de « pop »)
        float wantH = sliding ? slideHeight : height;
        if (!Mathf.Approximately(colH, wantH)) { colH = Mathf.MoveTowards(colH, wantH, colliderLerp * dt); SetCollider(colH); }

        Vector3 v = rb.linearVelocity;
        float vx = Vector3.Dot(v, right), vy = v.y;
        float x = InX();
        if (Mathf.Abs(x) > 0.1f) facing = Mathf.Sign(x);

        if (grappling) { Swing(x, dt); return; }

        // glissade
        bool ceiling = CeilingAbove();
        if (!sliding && grounded && InDown() && Mathf.Abs(vx) > T.slideMinSpeed)
        {   // correctif 26/11/2026 : on repart de la vitesse de glissade (avant, l'ancienne vitesse l'écrasait)
            StartSlide(vx); if (T.slideBoostFix) vx = Vector3.Dot(rb.linearVelocity, right);
        }
        if (sliding)
        {
            slideTimer -= dt;
            // décélération progressive (exponentielle) : on glisse loin puis on s'arrête en douceur
            vx = Mathf.Lerp(vx, Mathf.Sign(vx) * T.slideEndSpeed, 1f - Mathf.Exp(-T.slideDecay * dt));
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
            if (LandLag > 0f) a *= T.landLagAccelMul;                          // réception lourde : on repart doucement
            if (!(launched && !grounded && Mathf.Abs(vx) > Mathf.Abs(target) && Mathf.Sign(vx) != -Mathf.Sign(target)))   // lancé : on ne freine pas en l'air
                vx = Mathf.MoveTowards(vx, target, a * dt);
        }

        // saut (+ saut annulable, coyote time, tampon)
        if (buffer > 0 && !ceiling)
        {
            if (coyote > 0) { vy = Mathf.Sqrt(2f * gravity * jumpHeight); buffer = 0; coyote = 0; if (sliding) StopSlide(); oneShotLock = 0; Play("Jump", true); Jumped?.Invoke(false); if (animator) animator.SetTrigger(HJump); }
            else if (doubleJump && !usedDouble && !grappling) { vy = Mathf.Sqrt(2f * gravity * jumpHeight * T.doubleJumpRatio); usedDouble = true; buffer = 0; PlayOneShot("DoubleJump", 0.9f); Jumped?.Invoke(true); if (animator) animator.SetTrigger(HDouble); }
        }
        float g = gravity * (vy < 0 ? fallMultiplier : (jumpHeld || launched ? 1f : T.jumpCutMultiplier));
        // sommet du saut légèrement flottant (saut maintenu) : transition douce entre montée et chute
        if (!grounded && jumpHeld && Mathf.Abs(vy) < apexThreshold) g *= apexGravityMul;
        if (!grounded || vy > 0) vy -= g * dt; else vy = Mathf.Max(vy, -T.groundStick);
        rb.linearVelocity = right * vx + Vector3.up * vy;
    }

    bool CheckGround()
    {
        Vector3 o = transform.position + Vector3.up * (radius + 0.02f);
        return Physics.SphereCast(o, radius * T.groundCheckRadiusMul, Vector3.down, out _, T.groundCheckDistance, SolidMask, QueryTriggerInteraction.Ignore)
               && rb.linearVelocity.y <= T.groundMaxVy;
    }
    bool CeilingAbove()
    {
        if (!sliding) return false;
        Vector3 o = transform.position + Vector3.up * (slideHeight * 0.5f);
        return Physics.SphereCast(o, radius * 0.9f, Vector3.up, out _, height - slideHeight * 0.5f, SolidMask, QueryTriggerInteraction.Ignore);
    }
    void StartSlide(float vx) { sliding = true; slideTimer = slideTime; rb.linearVelocity = right * Mathf.Sign(vx) * Mathf.Max(Mathf.Abs(vx), slideSpeed) + Vector3.up * rb.linearVelocity.y; }
    void StopSlide() { sliding = false; }

    // ---------- grappin façon Spider-Man ----------
    // Vise uniquement VERS L'AVANT et au-dessus. Corde rigide : on tombe dans l'arc, la gravité donne
    // de la vitesse au creux, une petite assistance pousse vers l'avant, l'élan est conservé.
    // Lâcher en remontant = projection vers le haut et l'avant (on peut enchaîner sur le point suivant).
    float ropeTarget;
    Vector3 ropeDir = Vector3.up; float swingT, ropeWobble, swingSpeed, swingTilt, swingDir = 1f, zipTimer, stuckSwing;

    public static readonly int SolidMask = ~((1 << 2) | (1 << Proto25DCamera.CameraLayer));
    public bool IsGrappling => grappling;
    public Transform Anchor => anchor;

    void TryGrapple()
    {
        if (grapplePoints == null) return;
        Transform best = null; float bestScore = float.MaxValue;
        Vector3 hand = transform.position + Vector3.up * height * 0.7f;
        foreach (var p in grapplePoints)
        {
            if (!p) continue;
            Vector3 d = p.position - hand;
            float dist = d.magnitude;
            float ahead = Vector3.Dot(d, right) * facing;      // > 0 : devant Cosmo
            if (dist > grappleRange || ahead < 0.03f || d.y < 0.05f) continue;
            float score = dist - ahead * 0.5f;                  // préfère les points bien devant
            if (score < bestScore) { bestScore = score; best = p; }
        }
        if (!best) return;
        anchor = best; ropeWobble = 1f; swingDir = facing; swingT = 0f;
        ropeLen = Vector3.Distance(hand, best.position);
        // depuis le sol : phase « tirée » (la toile soulève Cosmo avant le balancement), sinon le pendule
        // voudrait d'abord descendre et Cosmo s'écraserait contre le sol
        zipTimer = grounded ? T.zipTimeGround : T.zipTimeAir;
        ropeTarget = Mathf.Max(minRope, Mathf.Min(ropeLen * (grounded ? T.groundRopeShorten : ropeShorten), maxSwingRope));
        if (ropeLen > maxSwingRope + 0.05f) zipTimer = Mathf.Max(zipTimer, (ropeLen - ropeTarget) / T.zipSpeed + 0.05f);   // accroche de loin : on tire d'abord
        if (grounded) rb.linearVelocity = (best.position - hand).normalized * T.groundLaunchSpeed;
        grappling = true;
        if (sliding) StopSlide();
        // on garde la vitesse d'arrivée (élan), projetée sur l'arc dès la première frame dans Swing
        Play("Grapple", true);
    }
    void ReleaseGrapple()
    {
        grappling = false;
        var v = rb.linearVelocity;
        // projection : on garde (et amplifie un peu) la vitesse de l'arc ; lâcher en montée envoie haut et loin
        float rising = Mathf.Clamp01(v.y / 1.0f);
        Vector3 fwd = right * facing;
        Vector3 nv = v * releaseFling + fwd * T.releaseForward;
        // « pop » vers le haut au lâcher (plus fort si on lâche en remontant), comme Spider-Man
        nv.y = Mathf.Max(nv.y, 0f) + releaseBoost * (0.6f + 0.4f * rising);
        rb.linearVelocity = nv;
        usedDouble = false;                 // comme Spidey : on peut encore faire un saut en l'air après le lâcher
        PlayOneShot("Jump", 0.35f);
    }
    void Swing(float x, float dt)
    {
        // la corde se raccourcit un peu juste après l'accroche (on tire sur la toile, plus vite pendant la
        // phase « tirée »), puis reste rigide
        zipTimer -= dt; swingT += dt;
        // grimper / descendre le long de la corde : ↑ (ou saut maintenu) = on remonte, ↓ = on donne du mou
        if (JumpHeld() || InUp()) ropeTarget = Mathf.Max(minRope, ropeTarget - climbSpeed * dt);
        else if (InDown()) ropeTarget = Mathf.Min(grappleRange, ropeTarget + climbSpeed * 0.7f * dt);
        ropeLen = Mathf.MoveTowards(ropeLen, ropeTarget, (zipTimer > 0 ? T.zipSpeed : Mathf.Max(reelSpeed, climbSpeed)) * dt);

        Vector3 hand = rb.position + Vector3.up * height * 0.7f;
        Vector3 d = hand - anchor.position;
        float len = d.magnitude;
        Vector3 n = d / Mathf.Max(len, 1e-4f);                     // de l'ancre vers la main
        Vector3 t = Vector3.Cross(depth, n).normalized;              // tangente de l'arc dans le plan du couloir
        if (Vector3.Dot(t, right) < 0) t = -t;                       // orientée vers la droite de l'écran (fixe)
        Vector3 v = rb.linearVelocity;

        if (len >= ropeLen - 0.005f)
        {
            // pendule : composante tangentielle de la gravité (vitesse au creux, ralentit en remontant)
            float vt = Vector3.Dot(v, t);
            vt += Vector3.Dot(Vector3.down * gravity * swingGravity, t) * dt;
            // assistance vers l'avant : surtout dans la moitié basse de l'arc, comme Spider-Man qui « plonge »
            float low = Mathf.Clamp01(Vector3.Dot(n, Vector3.down));
            vt += swingDir * swingAssist * (0.4f + 0.6f * low) * Mathf.SmoothStep(0f, 1f, swingT / Mathf.Max(0.01f, T.swingRampTime)) * dt;   // élan progressif vers l'avant
            vt += x * swingPump * dt;
            vt *= Mathf.Exp(-swingDamping * dt);
            vt = Mathf.Clamp(vt, -swingMaxSpeed, swingMaxSpeed);
            float stretch = len - ropeLen;
            v = t * vt - n * stretch * ropeStiffness;               // corde tendue sans à-coup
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
            // corde encore molle (accroche en l'air) : on tombe jusqu'à ce qu'elle se tende
            v += Vector3.down * gravity * dt;
        }
        v -= depth * Vector3.Dot(v, depth);                          // on reste dans le plan du couloir
        rb.linearVelocity = v;
        ropeDir = -n; swingSpeed = Vector3.Dot(v, t);
    }

    // corde vivante : ondulation qui s'amortit après l'accroche, mou quand elle n'est pas tendue
    void DrawRope()
    {
        const int N = 14;
        if (rope.positionCount != N) rope.positionCount = N;
        Vector3 a = transform.position + Vector3.up * height * 0.7f, b = anchor.position;
        float len = Vector3.Distance(a, b);
        float slack = Mathf.Max(0, ropeLen - len) * T.ropeSag;
        ropeWobble = Mathf.MoveTowards(ropeWobble, 0, Time.deltaTime * T.ropeWobbleDecay);
        Vector3 side = Vector3.Cross(depth, (b - a).normalized).normalized;
        for (int i = 0; i < N; i++)
        {
            float u = i / (N - 1f);
            Vector3 p = Vector3.Lerp(a, b, u);
            float bell = Mathf.Sin(Mathf.PI * u);
            p += Vector3.down * slack * bell;
            p += side * Mathf.Sin(u * Mathf.PI * 3f - Time.time * T.ropeWobbleFreq) * T.ropeWobbleAmp * ropeWobble * bell;
            rope.SetPosition(i, p);
        }
        rope.startWidth = 0.007f; rope.endWidth = 0.004f;
    }

    // ---------- mécanismes de la maison (rework 26/11/2026) ----------
    /// Multiplicateur de vitesse imposé par le décor (piège de l'évier : 0,5). Remis à 1 en sortant.
    [System.NonSerialized] public float speedMul = 1f;
    /// Vitesse utilisée par l'Animator quand le perso est déplacé par un script (passage de porte).
    [System.NonSerialized] public Vector3? animVelocityOverride;
    bool launched;
    /// Lanceur (grille-pain) : projette le perso ; l'élan est conservé en l'air jusqu'à l'atterrissage.
    public void Launch(Vector3 v)
    {
        if (grappling) { grappling = false; }
        if (sliding) StopSlide();
        rb.linearVelocity = v; launched = true; usedDouble = false; buffer = 0; coyote = 0;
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
        grappling = false; if (sliding) StopSlide();
        rb.position = pos; transform.position = pos; if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        // la profondeur bloquée change : on réapplique la contrainte sur la nouvelle position
        rb.constraints = rb.constraints;
    }

    public void Respawn()
    {
        if (rb.isKinematic) return;                  // en plein rappel / passage de porte : le script qui déplace le perso décide
        grappling = false; if (sliding) StopSlide();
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
            float yaw = facing > 0 ? yawRight : yawRight + 180f;
            // au grappin : le corps s'aligne sur la toile (jambes devant), en pivotant autour de la MAIN
            float targetTilt = 0f;
            if (grappling)
            {
                float ropeAngle = Vector3.SignedAngle(Vector3.up, ropeDir, depth);
                targetTilt = Mathf.Clamp(ropeAngle, -75f, 75f) - Mathf.Clamp(swingSpeed * 10f, -20f, 20f);
            }
            swingTilt = Mathf.Lerp(swingTilt, targetTilt, 1 - Mathf.Exp(-(grappling ? 14f : 8f) * Time.deltaTime));
            Vector3 axis = transform.InverseTransformDirection(depth);
            Quaternion lean = Quaternion.AngleAxis(swingTilt, axis);
            Quaternion rot = Quaternion.Slerp(pivot.localRotation, lean * Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-T.turnSpeed * Time.deltaTime));
            pivot.localRotation = rot;
            Vector3 handLocal = Vector3.up * height * 0.7f;
            pivot.localPosition = handLocal - lean * handLocal;          // rotation centrée sur la main
        }
        if (animator) { DriveAnimator(); return; }
        if (!anim) return;
        oneShotLock -= Time.deltaTime;
        if (emoting) return;                                                    // l'emote tourne en boucle jusqu'au prochain input
        float vx = Mathf.Abs(Vector3.Dot(rb.linearVelocity, right)), vy = rb.linearVelocity.y;
        if (grappling) { Play("Grapple"); if (anim["Grapple"] != null) anim["Grapple"].speed = 0.6f + Mathf.Abs(swingSpeed) * 0.5f; return; }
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

    /// Animator : l'état est choisi par les transitions du contrôleur ; ici on ne fait que nourrir les paramètres
    /// (lissés pour que les Blend Trees glissent d'une animation à l'autre sans coupure).
    void DriveAnimator()
    {
        float dt = Time.deltaTime;
        Vector3 vel = animVelocityOverride ?? rb.linearVelocity;
        float vx = Mathf.Abs(Vector3.Dot(vel, right)) + (animVelocityOverride.HasValue ? Mathf.Abs(Vector3.Dot(vel, depth)) : 0f);
        animator.SetFloat(HSpeed, vx, 0.12f, dt);                                  // m/s (seuils du Blend Tree en m/s)
        animator.SetFloat(HVelY, rb.linearVelocity.y, 0.08f, dt);
        animator.SetBool(HGrounded, grounded);
        animator.SetBool(HSlide, sliding);
        animator.SetBool(HGrapple, grappling);
        animator.SetBool(HEmote, emoting);
        animator.SetFloat(HSwing, 0.5f + Mathf.Abs(swingSpeed) * 0.3f, 0.1f, dt);
        // cadence : les pieds suivent la vitesse réelle (pas de patinage), bornée pour rester lisible
        animator.SetFloat(HRunRate, Mathf.Clamp(vx / Mathf.Max(0.01f, runSpeed), 0.55f, 1.25f), 0.15f, dt);
    }

    bool debugHud;
    void OnGUI()
    {
        var e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F1) { debugHud = !debugHud; e.Use(); }
        GUI.color = new Color(1, 1, 1, 0.85f);
        GUI.Label(new Rect(16, 12, 1400, 24), "PROTO 2,5D   |   ← → / Q D : courir   ↑ / Espace / F : sauter (2× = double saut)   ↓ / S : glisser   G / Maj : grappin (maintenir ; ↑ grimper, ↓ descendre, lâcher = projection)   H : boost   R : reprise   F1 : debug");
        if (debugHud)
        {
            var v = rb ? rb.linearVelocity : Vector3.zero;
            GUI.Label(new Rect(16, 36, 1200, 24),
                $"sol={grounded}  glisse={sliding}  grappin={grappling} ({(anchor ? anchor.name : "-")})  corde={ropeLen:F2}/{ropeTarget:F2}  vitesse=({Vector3.Dot(v, right):F2}, {v.y:F2})  " +
                $"double={(doubleJump ? (usedDouble ? "utilisé" : "dispo") : "OFF")}  anim={current}{(oneShotLock > 0 ? " (verrou " + oneShotLock.ToString("F2") + ")" : "")}");
        }
    }
}
