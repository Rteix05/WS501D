/*
 ToyGrappleFx — tout le visuel du grappin de Cosmo (v2, 04/12/2026). Aucun effet sur la physique.
   • Réticule : anneau qui pulse autour du point que G accrocherait maintenant ; il se resserre pendant le lancer.
   • Crochet : petit grappin à 3 griffes (créé par code) qui vole jusqu'au point en tournant, puis se referme.
   • Corde « bonbon » : ondule derrière le crochet pendant le vol, claque et vibre à l'accroche, pend quand elle
     a du mou, s'affine quand elle est tendue et rapide ; au lâcher, elle revient dans la main.
   • Éclair d'accroche : anneau qui s'ouvre et s'efface sur l'ancre.
   • Bras : IK simple du bras le plus visible (vers la caméra) qui se tend vers le crochet / l'ancre ;
     jambes qui traînent derrière le balancement et genoux qui se plient au creux de l'arc.
 Ajouté automatiquement par Proto25DPlayer (Awake) s'il manque. S'exécute après ToyProcedural.
*/
using UnityEngine;

[DefaultExecutionOrder(110)]
public class ToyGrappleFx : MonoBehaviour
{
    public Proto25DPlayer player;
    [Header("Couleurs (DA « bonbon »)")]
    public Color ropeHand = new Color(1f, 0.86f, 0.22f);
    public Color ropeTip = new Color(1f, 0.38f, 0.55f);
    public Color reticle = new Color(1f, 0.95f, 0.55f);
    public Color locked = new Color(0.45f, 1f, 0.85f);
    public Color hookColor = new Color(0.85f, 0.88f, 0.95f);
    [Header("Corde")]
    public float ropeWidth = 0.008f;
    public int segments = 28;
    [Header("Bras / jambes")]
    public bool armIK = true;
    public float legTrail = 16f, kneeBend = 22f;

    LineRenderer rope, ring, burst;
    Transform hook; Transform[] claws = new Transform[3];
    Transform upperL, lowerL, handL, upperR, lowerR, handR, legUL, legUR, legLL, legLR;
    Transform upper, lower, hand;                     // bras utilisé
    float wobble, hookSpin, clawClose, armW, legW, burstT = -1f, retractT = -1f, ringPulse;
    Vector3 burstAt, retractFrom; Material mat;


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
        BuildHook();
        FindBones();
    }

    void OnEnable()
    {
        if (!player) return;
        player.GrappleFired += OnFired; player.GrappleAttached += OnAttached; player.GrappleReleased += OnReleased;
    }
    void OnDisable()
    {
        if (!player) return;
        player.GrappleFired -= OnFired; player.GrappleAttached -= OnAttached; player.GrappleReleased -= OnReleased;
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
        var m = new Material(mat); m.color = hookColor;
        Transform Part(PrimitiveType t, Vector3 pos, Vector3 scale, Quaternion rot, Transform parent)
        {
            var go = GameObject.CreatePrimitive(t); go.layer = 2;
            var c = go.GetComponent<Collider>(); if (c) Destroy(c);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            return go.transform;
        }
        Part(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.011f, Quaternion.identity, root);                         // noyau
        Part(PrimitiveType.Cylinder, new Vector3(0, -0.007f, 0), new Vector3(0.004f, 0.006f, 0.004f), Quaternion.identity, root);   // tige
        for (int i = 0; i < 3; i++)
        {
            var hinge = new GameObject("Griffe" + i).transform; hinge.SetParent(root, false);
            hinge.localRotation = Quaternion.Euler(0, i * 120f, 0);
            Part(PrimitiveType.Cube, new Vector3(0, 0.006f, 0.004f), new Vector3(0.0025f, 0.011f, 0.0025f), Quaternion.Euler(25f, 0, 0), hinge);
            Part(PrimitiveType.Cube, new Vector3(0, 0.0115f, 0.0005f), new Vector3(0.0025f, 0.0025f, 0.006f), Quaternion.Euler(-20f, 0, 0), hinge);   // pointe recourbée
            claws[i] = hinge;
        }
        hook = root; hook.gameObject.SetActive(false);
    }

    void FindBones()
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
    void OnAttached(Transform t) { wobble = 1f; burstT = 0f; burstAt = t.position; }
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
                else { rope.enabled = true; DrawRope(start, Vector3.Lerp(retractFrom, start, u * u), 0f, 0.6f * (1 - u), dt); }
            }
            else if (active)
            {
                rope.enabled = true;
                float slack = attached ? Mathf.Max(0f, player.RopeLength - Vector3.Distance(player.HandPoint, tip)) : 0f;
                float fly = firing ? 1f : 0f;
                DrawRope(start, tip, slack, fly, dt);
            }
            else rope.enabled = false;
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
            clawClose = Mathf.MoveTowards(clawClose, attached ? 1f : 0f, dt * 10f);
            for (int i = 0; i < 3; i++) if (claws[i]) claws[i].localRotation = Quaternion.Euler(0, i * 120f, 0) * Quaternion.Euler(Mathf.Lerp(-35f, 30f, clawClose), 0, 0);
            float punch = attached ? 1f + 0.6f * wobble * wobble * wobble * wobble : 1f;      // « pop » du crochet qui mord
            hook.localScale = Vector3.one * punch;
        }
        else hook.gameObject.SetActive(false);

        // --- réticule : point visé (pulse), resserré et coloré pendant le lancer
        Transform aim = firing ? null : player.AimTarget;
        ringPulse += dt * 6f;
        if (aim && player.controllable)
        {
            ring.enabled = true; ring.startColor = ring.endColor = reticle;
            DrawRing(ring, aim.position, 0.042f + 0.006f * Mathf.Sin(ringPulse), 0.5f + 0.5f * Mathf.Sin(ringPulse * 0.5f));
        }
        else if (firing)
        {
            ring.enabled = true; ring.startColor = ring.endColor = locked;
            DrawRing(ring, (player.Anchor ? player.Anchor.position : tip), 0.02f, 0f);
        }
        else ring.enabled = false;

        // --- éclair d'accroche
        if (burstT >= 0f)
        {
            burstT += dt; float u = burstT / 0.28f;
            if (u >= 1f) { burstT = -1f; burst.enabled = false; }
            else
            {
                burst.enabled = true;
                var c = locked; c.a = 1f - u; burst.startColor = burst.endColor = c;
                burst.widthMultiplier = 0.006f * (1f - u);
                DrawRing(burst, burstAt, 0.015f + 0.07f * (1f - (1f - u) * (1f - u)), 0f);
            }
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
            p += side * Mathf.Sin(u * Mathf.PI * 5f - time * 55f) * 0.012f * fly * u * (1f - u) * 4f;          // vague derrière le crochet en vol
            rope.SetPosition(i, p);
        }
        // tendue et rapide : la corde s'affine ; molle : plus épaisse
        float tension = slack > 0.005f ? 0f : Mathf.Clamp01(Mathf.Abs(player.SwingSpeed) / 1.5f);
        float w = ropeWidth * Mathf.Lerp(1.15f, 0.75f, tension);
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
