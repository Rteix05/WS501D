/*
 ToyGrappleFx — tout le visuel du grappin de Cosmo (v2, 04/12/2026). Aucun effet sur la physique.
   • Réticule : anneau qui pulse autour du point que G accrocherait maintenant ; il se resserre pendant le lancer.
   • Crochet : petit grappin à 3 griffes (créé par code) qui vole jusqu'au point en tournant, puis se referme.
   • Grappin ROUGE (04/12/2026) : crochet en métal rouge verni, corde rouge profond -> rouge vif avec un reflet qui court ;
     spirale en vol, griffes sur ressort qui claquent, double onde de choc, coup de fouet au retour, viseur qui se cale.
   • Corde : ondule derrière le crochet pendant le vol, claque et vibre à l'accroche, pend quand elle
     a du mou, s'affine quand elle est tendue et rapide ; au lâcher, elle revient dans la main.
   • Éclair d'accroche : anneau qui s'ouvre et s'efface sur l'ancre.
   • Bras : IK simple du bras le plus visible (vers la caméra) qui se tend vers le crochet / l'ancre ;
     jambes qui traînent derrière le balancement et genoux qui se plient au creux de l'arc.
 • Lisibilité (20/12/2026) : contour encre derrière la corde (comme le fil de remontage) et lueur rouge additive
   qui s'allume à l'accroche et quand la corde est tendue ; corde un peu plus épaisse.
 Ajouté automatiquement par Proto25DPlayer (Awake) s'il manque. S'exécute après ToyProcedural.
*/
using UnityEngine;

[DefaultExecutionOrder(110)]
public class ToyGrappleFx : MonoBehaviour
{
    public Proto25DPlayer player;
    [Header("Couleurs : grappin ROUGE (04/12/2026)")]
    public Color ropeHand = new Color(0.55f, 0.02f, 0.05f);     // rouge profond côté main
    public Color ropeTip = new Color(1f, 0.16f, 0.12f);         // rouge vif côté crochet
    public Color reticle = new Color(1f, 0.22f, 0.18f);
    public Color locked = new Color(1f, 0.9f, 0.85f);          // blanc rosé : cible verrouillée, choc d'accroche
    public Color hookColor = new Color(0.82f, 0.05f, 0.07f);
    public Color hookAccent = new Color(1f, 0.82f, 0.78f);      // pointes des griffes
    public Color gleam = new Color(1f, 0.8f, 0.72f);            // reflet qui court sur le câble
    [Tooltip("Grappin façon Zoya : viseur sans cible et étincelle du crochet qui rebondit")] public Color missColor = new Color(0.78f, 0.78f, 0.84f);
    [Header("Corde")]
    public float ropeWidth = 0.0095f;
    public Color ropeOutline = new Color(.08f, .05f, .14f);
    public int segments = 28;
    [Header("Bras / jambes")]
    public bool armIK = true;
    public float legTrail = 16f, kneeBend = 22f;

    LineRenderer rope, ring, burst, burst2, shine, outline, glow;
    Transform hook; Transform[] claws = new Transform[3];
    Transform upperL, lowerL, handL, upperR, lowerR, handR, legUL, legUR, legLL, legLR;
    Transform upper, lower, hand;                     // bras utilisé
    float wobble, hookSpin, clawClose, armW, legW, burstT = -1f, retractT = -1f, ringPulse;
    Vector3 burstAt, retractFrom; Material mat;
    float clawV, aimPop = 1f, aimPopV; Transform lastAim;      // ressort des griffes, « pop » du viseur au changement de cible


    void Awake()
    {
        if (!player) player = GetComponent<Proto25DPlayer>();
        rope = player ? player.rope : null;
        if (!rope) rope = GetComponent<LineRenderer>();
        mat = rope && rope.sharedMaterial ? rope.sharedMaterial : new Material(Shader.Find("Sprites/Default"));
        if (rope)
        {
            rope.useWorldSpace = true; rope.numCapVertices = 3; rope.numCornerVertices = 2;
            rope.alignment = LineAlignment.View; rope.textureMode = LineTextureMode.Stretch;
            rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rope.colorGradient = Grad(ropeHand, ropeTip);
            rope.enabled = false;
        }
        ring = NewLine("Grappin_Reticule", 40, true, 0.0045f);
        burst = NewLine("Grappin_Eclair", 40, true, 0.004f);
        burst2 = NewLine("Grappin_Eclair2", 40, true, 0.003f);
        shine = NewLine("Grappin_Reflet", Mathf.Max(8, segments), false, 0.0035f);
        outline = NewLine("Grappin_Contour", Mathf.Max(8, segments), false, 0.02f);
        outline.startColor = outline.endColor = ropeOutline; outline.numCapVertices = 3;
        glow = NewLine("Grappin_Lueur", Mathf.Max(8, segments), false, 0.03f);
        var shG = Shader.Find("Proto25D/RaiLumiere");
        if (shG) { var gm = new Material(shG); gm.SetColor("_Color", Color.white); gm.SetFloat("_NearFade", 0f); glow.sharedMaterial = gm; }
        if (rope) { outline.sortingOrder = rope.sortingOrder - 2; glow.sortingOrder = rope.sortingOrder - 1; }
        BuildHook();
        FindBones();
    }

    void OnEnable()
    {
        if (!player) return;
        player.GrappleFired += OnFired; player.GrappleAttached += OnAttached; player.GrappleReleased += OnReleased; player.GrappleMissed += OnMissed;
    }
    void OnDisable()
    {
        if (!player) return;
        player.GrappleFired -= OnFired; player.GrappleAttached -= OnAttached; player.GrappleReleased -= OnReleased; player.GrappleMissed -= OnMissed;
    }

    static Gradient Grad(Color a, Color b)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(Color.Lerp(a, b, 0.5f), 0.55f), new GradientColorKey(b, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    LineRenderer NewLine(string n, int count, bool loop, float w)
    {
        var go = new GameObject(n); go.transform.SetParent(transform, false); go.layer = 2;
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = count;
        lr.widthMultiplier = w; lr.numCornerVertices = 2; lr.alignment = LineAlignment.View;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }

    void BuildHook()
    {
        var root = new GameObject("Grappin_Crochet").transform; root.SetParent(transform, false); root.gameObject.layer = 2;
        // métal rouge verni (matière éclairée, comme le reste du décor « bonbon ») ; repli sur le matériau de la corde
        Material Lit(Color c, float smooth, float metal)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var lm = sh ? new Material(sh) : new Material(mat);
            lm.color = c;
            if (sh) { lm.SetColor("_BaseColor", c); lm.SetFloat("_Smoothness", smooth); lm.SetFloat("_Metallic", metal);
                      lm.EnableKeyword("_EMISSION"); lm.SetColor("_EmissionColor", c * 0.25f); }
            return lm;
        }
        Material m = Lit(hookColor, 0.85f, 0.35f), dark = Lit(hookColor * 0.45f, 0.6f, 0.5f), tipM = Lit(hookAccent, 0.9f, 0.6f);
        Transform Part(PrimitiveType t, Vector3 pos, Vector3 scale, Quaternion rot, Transform parent, Material pm)
        {
            var go = GameObject.CreatePrimitive(t); go.layer = 2;
            var c = go.GetComponent<Collider>(); if (c) Destroy(c);
            go.GetComponent<Renderer>().sharedMaterial = pm;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            return go.transform;
        }
        Part(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.012f, Quaternion.identity, root, m);                                  // noyau
        Part(PrimitiveType.Cylinder, new Vector3(0, 0.002f, 0), new Vector3(0.014f, 0.0015f, 0.014f), Quaternion.identity, root, dark); // collerette
        Part(PrimitiveType.Cylinder, new Vector3(0, -0.008f, 0), new Vector3(0.0045f, 0.0065f, 0.0045f), Quaternion.identity, root, dark); // tige
        Part(PrimitiveType.Sphere, new Vector3(0, -0.0145f, 0), Vector3.one * 0.0055f, Quaternion.identity, root, m);                    // anneau de la corde
        for (int i = 0; i < 3; i++)
        {
            var hinge = new GameObject("Griffe" + i).transform; hinge.SetParent(root, false);
            hinge.localRotation = Quaternion.Euler(0, i * 120f, 0);
            Part(PrimitiveType.Cube, new Vector3(0, 0.0065f, 0.0042f), new Vector3(0.0028f, 0.012f, 0.0028f), Quaternion.Euler(25f, 0, 0), hinge, m);
            Part(PrimitiveType.Cube, new Vector3(0, 0.0125f, 0.0004f), new Vector3(0.0026f, 0.0026f, 0.0065f), Quaternion.Euler(-20f, 0, 0), hinge, tipM);   // pointe recourbée, claire
            claws[i] = hinge;
        }
        hook = root; hook.gameObject.SetActive(false);
    }

    public void FindBones()
    {
        Transform F(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        upperL = F("UpperArmL"); lowerL = F("LowerArmL"); handL = F("HandL");
        upperR = F("UpperArmR"); lowerR = F("LowerArmR"); handR = F("HandR");
        legUL = F("UpperLegL"); legUR = F("UpperLegR"); legLL = F("LowerLegL"); legLR = F("LowerLegR");
    }

    // ------------------------------------------------------------------ événements
    void OnFired(Transform t)
    {
        // bras le plus proche de la caméra = le plus visible
        var cam = Camera.main;
        bool left = upperL && upperR && cam && (cam.transform.position - upperL.position).sqrMagnitude < (cam.transform.position - upperR.position).sqrMagnitude;
        upper = left ? upperL : upperR; lower = left ? lowerL : lowerR; hand = left ? handL : handR;
        clawClose = 0f; hookSpin = 0f; retractT = -1f;
    }
    void OnAttached(Transform t) { wobble = 1f; burstT = 0f; burstAt = t.position; burstMiss = false; }
    bool burstMiss;
    // grappin Zoya : le crochet a touché une surface non accrochable (ou rien) : il rebondit et revient dans la main
    void OnMissed(Vector3 p, bool hit) { retractT = 0f; retractFrom = p; if (hit) { burstT = 0f; burstAt = p; burstMiss = true; } }
    void OnReleased(Vector3 v) { retractT = 0f; retractFrom = player.Anchor ? player.Anchor.position : player.HookPosition; }

    // ------------------------------------------------------------------ rendu
    void LateUpdate()
    {
        if (!player) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        bool firing = player.IsFiring, attached = player.IsGrappling && player.Anchor;
        bool active = firing || attached;

        // --- bras et jambes (avant la corde : la corde part de la main déplacée)
        armW = Mathf.MoveTowards(armW, active ? 1f : 0f, dt * (active ? 12f : 5f));
        legW = Mathf.MoveTowards(legW, attached ? 1f : 0f, dt * 6f);
        Vector3 tip = player.HookPosition;
        if (armIK && armW > 0.001f && upper && lower && hand) AimArm(tip, armW);
        if (legW > 0.001f) TrailLegs(legW);

        Vector3 start = hand && armW > 0.5f ? hand.position : player.HandPoint;

        // --- corde
        if (rope)
        {
            if (retractT >= 0f)
            {   // au lâcher, la corde revient dans la main en 0,12 s
                retractT += dt; float u = retractT / 0.12f;
                if (u >= 1f) { retractT = -1f; rope.enabled = false; }
                else { rope.enabled = true; whip = 1f - u; DrawRope(start, Vector3.Lerp(retractFrom, start, u * u), 0f, 0f, dt); whip = 0f; }
            }
            else if (active)
            {
                rope.enabled = true;
                float slack = attached ? Mathf.Max(0f, player.RopeLength - Vector3.Distance(player.HandPoint, tip)) : 0f;
                float fly = firing ? 1f : 0f;
                DrawRope(start, tip, slack, fly, dt);
            }
            else rope.enabled = false;
            DrawShine(firing, attached, dt);
            DrawOutline(attached, dt);
        }

        // --- crochet
        if (active || retractT >= 0f)
        {
            hook.gameObject.SetActive(true);
            Vector3 end = retractT >= 0f && rope && rope.positionCount > 0 ? rope.GetPosition(rope.positionCount - 1) : tip;
            Vector3 dir = (end - start).sqrMagnitude > 1e-6f ? (end - start).normalized : Vector3.up;
            hookSpin += dt * (firing ? 1500f : 0f);
            hook.position = end;
            hook.rotation = Quaternion.LookRotation(dir, player.depth) * Quaternion.Euler(90f, 0, 0) * Quaternion.Euler(0, hookSpin, 0);
            // griffes sur ressort : grandes ouvertes en vol, elles claquent en se refermant (léger dépassement)
            float clawTarget = attached ? 1f : firing ? -0.3f : 0f;
            clawV += ((clawTarget - clawClose) * 900f - clawV * 26f) * dt; clawClose += clawV * dt;
            for (int i = 0; i < 3; i++) if (claws[i]) claws[i].localRotation = Quaternion.Euler(0, i * 120f, 0) * Quaternion.Euler(Mathf.LerpUnclamped(-35f, 30f, clawClose), 0, 0);
            float punch = attached ? 1f + 0.6f * wobble * wobble * wobble * wobble : firing ? 1.15f : 1f;   // « pop » du crochet qui mord
            hook.localScale = Vector3.one * punch;
        }
        else hook.gameObject.SetActive(false);

        // --- réticule : point visé (pulse), resserré et coloré pendant le lancer
        Transform aim = firing ? null : player.AimTarget;
        ringPulse += dt * 6f;
        if (aim != lastAim) { lastAim = aim; if (aim) { aimPop = 1.8f; aimPopV = 0f; } }      // nouvelle cible : le viseur s'y cale
        aimPopV += ((1f - aimPop) * 320f - aimPopV * 18f) * dt; aimPop += aimPopV * dt;
        if (aim && player.controllable && ToyGrappinUI.Visible) ring.enabled = false;   // viseur dessiné par-dessus l'écran (ToyGrappinUI)
        else if (aim && player.controllable)
        {
            ring.enabled = true; ring.startColor = ring.endColor = reticle;
            ring.widthMultiplier = 0.0045f * Mathf.Clamp(aimPop, 0.8f, 1.6f);
            DrawRing(ring, aim.position, (0.042f + 0.006f * Mathf.Sin(ringPulse)) * aimPop, ringPulse * 0.35f);
        }
        else if (firing)
        {
            ring.enabled = true; ring.startColor = ring.endColor = locked;
            DrawRing(ring, (player.Anchor ? player.Anchor.position : tip), 0.02f, 0f);
        }
        else if (player.ZoyaMode && player.controllable && !player.IsGrappling)
        {   // grappin Zoya sans cible : petit viseur gris là où le crochet irait (il rebondira)
            ring.enabled = true; var mc = missColor; mc.a = 0.55f; ring.startColor = ring.endColor = mc;
            ring.widthMultiplier = 0.003f;
            DrawRing(ring, player.ZoyaAimEnd(out _), 0.018f, ringPulse * 0.35f);
        }
        else ring.enabled = false;

        // --- éclair d'accroche
        if (burstT >= 0f)
        {
            burstT += dt; float u = burstT / 0.28f;
            if (u >= 1f) { burst.enabled = false; if (burstT > 0.42f) burstT = -1f; }
            else
            {
                burst.enabled = true;
                var c = burstMiss ? missColor : locked; c.a = 1f - u; burst.startColor = burst.endColor = c;
                burst.widthMultiplier = 0.006f * (1f - u);
                DrawRing(burst, burstAt, 0.015f + 0.07f * (1f - (1f - u) * (1f - u)), 0f);
            }
            // second anneau rouge, un peu en retard et plus large : double onde de choc
            float u2 = (burstT - 0.06f) / 0.34f;
            if (burstT >= 0f && u2 > 0f && u2 < 1f)
            {
                burst2.enabled = true;
                var c2 = ropeTip; c2.a = 1f - u2; burst2.startColor = burst2.endColor = c2;
                burst2.widthMultiplier = 0.005f * (1f - u2);
                DrawRing(burst2, burstAt, 0.02f + 0.11f * (1f - (1f - u2) * (1f - u2)), 0.4f);
            }
            else burst2.enabled = false;
        }
        else burst2.enabled = false;
    }

    // reflet brillant qui court sur le câble : de la main vers le crochet en vol, aller-retour lent une fois accroché
    float whip;
    void DrawShine(bool firing, bool attached, float dt)
    {
        if (!shine) return;
        if (!rope.enabled || retractT >= 0f || !(firing || attached)) { shine.enabled = false; return; }
        int n = rope.positionCount;
        if (shine.positionCount != n) shine.positionCount = n;
        var cam = Camera.main;
        Vector3 toCam = cam ? (cam.transform.position - rope.GetPosition(0)).normalized * 0.0015f : Vector3.zero;
        for (int i = 0; i < n; i++) shine.SetPosition(i, rope.GetPosition(i) + toCam + Vector3.up * 0.0012f);
        float g = firing ? Mathf.Repeat(Time.time * 4.5f, 1f) : 0.5f + 0.45f * Mathf.Sin(Time.time * 2.2f);
        float bw = firing ? 0.12f : 0.18f;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(gleam, 0f), new GradientColorKey(gleam, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0f, Mathf.Clamp(g - bw, 0.001f, 0.997f)),
                             new GradientAlphaKey(attached ? 0.75f + 0.25f * wobble : 0.9f, Mathf.Clamp(g, 0.002f, 0.998f)),
                             new GradientAlphaKey(0f, Mathf.Clamp(g + bw, 0.003f, 0.999f)), new GradientAlphaKey(0f, 1f) });
        shine.colorGradient = grad;
        shine.widthMultiplier = ropeWidth * 0.4f * (1f + wobble);
        shine.enabled = true;
    }

    // contour encre (lecture sur tous les décors) + lueur rouge qui s'allume à l'accroche et quand la corde est tendue
    float glowW;
    void DrawOutline(bool attached, float dt)
    {
        if (!outline) return;
        if (!rope.enabled) { outline.enabled = false; if (glow) glow.enabled = false; return; }
        int n = rope.positionCount;
        if (outline.positionCount != n) outline.positionCount = n;
        if (glow && glow.positionCount != n) glow.positionCount = n;
        var cam = Camera.main;
        Vector3 away = cam ? -(cam.transform.position - rope.GetPosition(0)).normalized * 0.002f : player.depth * 0.002f;
        for (int i = 0; i < n; i++) { var q = rope.GetPosition(i); outline.SetPosition(i, q + away); if (glow) glow.SetPosition(i, q + away * 0.5f); }
        var wc = rope.widthCurve; float w0 = wc.length > 0 ? wc.keys[0].value : ropeWidth;
        float wEnd = wc.length > 1 ? wc.keys[wc.length - 1].value : w0;
        outline.widthCurve = new AnimationCurve(new Keyframe(0f, w0 * 2f + 0.004f), new Keyframe(1f, wEnd * 2f + 0.004f));
        outline.widthMultiplier = 1f; outline.enabled = true;
        if (glow)
        {
            float tension = attached ? Mathf.Clamp01(Mathf.Abs(player.SwingSpeed) / 1.5f) : 0f;
            glowW = Mathf.MoveTowards(glowW, attached ? 0.35f + 0.4f * tension + 0.6f * wobble : (player.IsFiring ? 0.3f : 0f), dt * 4f);
            var c = ropeTip; c.a = glowW;
            glow.startColor = new Color(ropeHand.r, ropeHand.g, ropeHand.b, glowW * 0.4f); glow.endColor = c;
            glow.widthMultiplier = 0.026f * (1f + 0.15f * Mathf.Sin(Time.time * 14f));
            glow.enabled = glowW > 0.01f;
        }
    }

    void DrawRope(Vector3 a, Vector3 b, float slack, float fly, float dt)
    {
        int N = Mathf.Max(8, segments);
        if (rope.positionCount != N) rope.positionCount = N;
        var T = player.tuning ? player.tuning : ToyTuning.Fallback;
        wobble = Mathf.MoveTowards(wobble, 0f, dt * T.ropeWobbleDecay);
        Vector3 ab = b - a; float L = ab.magnitude;
        Vector3 side = L > 1e-4f ? Vector3.Cross(player.depth, ab / L).normalized : Vector3.right;
        float time = Time.time;
        for (int i = 0; i < N; i++)
        {
            float u = i / (N - 1f);
            Vector3 p = a + ab * u;
            float bell = Mathf.Sin(Mathf.PI * u);
            p += Vector3.down * slack * T.ropeSag * 1.4f * bell;                                              // mou : la corde pend
            p += side * Mathf.Sin(u * Mathf.PI * 3f - time * T.ropeWobbleFreq) * T.ropeWobbleAmp * 1.4f * wobble * bell;   // vibration après l'accroche
            // en vol : la corde vrille en spirale derrière le crochet (plus forte au milieu, nulle aux bouts)
            float env = u * (1f - u) * 4f * fly, ph = u * Mathf.PI * 6f - time * 70f;
            p += (side * Mathf.Sin(ph) + player.depth * Mathf.Cos(ph) * 0.6f) * 0.011f * env;
            // au lâcher : coup de fouet qui s'amortit pendant que la corde revient
            p += side * Mathf.Sin(u * Mathf.PI * 4f - time * 60f) * 0.022f * whip * bell;
            rope.SetPosition(i, p);
        }
        // tendue et rapide : la corde s'affine ; molle : plus épaisse ; elle « claque » (s'épaissit) à l'accroche
        float tension = slack > 0.005f ? 0f : Mathf.Clamp01(Mathf.Abs(player.SwingSpeed) / 1.5f);
        float w = ropeWidth * Mathf.Lerp(1.15f, 0.75f, tension) * (1f + 0.9f * wobble * wobble);
        rope.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(1f, w * 0.65f));
        rope.widthMultiplier = 1f;
    }

    void DrawRing(LineRenderer lr, Vector3 c, float r, float spin)
    {
        int n = lr.positionCount;
        Vector3 ax = player.right, ay = Vector3.up;
        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)n) * Mathf.PI * 2f + spin;
            // anneau en tirets : une petite encoche tous les quarts (lecture « viseur »)
            float rr = r * ((i % 10) < 1 ? 1.25f : 1f);
            lr.SetPosition(i, c + (ax * Mathf.Cos(a) + ay * Mathf.Sin(a)) * rr - player.depth * 0.01f);
        }
    }

    // le bras se tend vers la cible : épaule puis coude visent la cible (pondéré)
    void AimArm(Vector3 target, float w)
    {
        Vector3 s = upper.position;
        Quaternion q1 = Quaternion.FromToRotation(hand.position - s, target - s);
        upper.rotation = Quaternion.Slerp(Quaternion.identity, q1, w) * upper.rotation;
        Vector3 e = lower.position;
        Quaternion q2 = Quaternion.FromToRotation(hand.position - e, target - e);
        lower.rotation = Quaternion.Slerp(Quaternion.identity, q2, w * 0.85f) * lower.rotation;
    }

    // jambes : elles traînent derrière la vitesse de balancement, genoux pliés au creux de l'arc
    void TrailLegs(float w)
    {
        Vector3 axis = player.depth;
        float s = Mathf.Sign(Vector3.Dot(Vector3.Cross(axis, Vector3.up), player.right));
        float v = player.SwingSpeed;                                       // + = vers la droite de l'écran
        float trail = Mathf.Clamp(v * legTrail, -28f, 28f) * w;            // les pieds partent à l'opposé du mouvement
        float bend = kneeBend * w * (0.5f + 0.5f * Mathf.Clamp01(Mathf.Abs(v) / 1.2f));
        Quaternion qT = Quaternion.AngleAxis(s * trail, axis);
        if (legUL) legUL.rotation = qT * legUL.rotation;
        if (legUR) legUR.rotation = Quaternion.AngleAxis(s * trail * 0.8f, axis) * legUR.rotation;
        float kd = s * player.Facing * bend;                               // mollet vers l'arrière
        if (legLL) legLL.rotation = Quaternion.AngleAxis(kd, axis) * legLL.rotation;
        if (legLR) legLR.rotation = Quaternion.AngleAxis(kd * 1.2f, axis) * legLR.rotation;
    }
}
