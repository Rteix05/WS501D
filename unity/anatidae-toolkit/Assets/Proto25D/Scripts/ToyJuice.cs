/*
 ToyJuice — le « jus » de Cosmo (04/12/2026), DA juicy : rien ici ne touche à la physique.
   • Poussière : nuage à la réception (selon la hauteur de chute), bouffée au saut, petits pas en courant,
     traînée en glissade, nuage de dérapage quand on fait demi-tour vite.
   • Étincelles : quand le crochet du grappin mord, et au lâcher (anneau de bouffées).
   • Traînée : ruban coloré derrière le jouet quand il va vite (boost, lâcher de grappin, vrille).
   • Caméra : petites secousses (impulsions Cinemachine) et coup de zoom (FOV) sur les moments forts,
     micro-arrêt (hitstop) quand le crochet mord ou qu'on se fait toucher.
   • Squash : coup de ressort sur ToyProcedural au dérapage et à l'accroche.
 Ajouté automatiquement par Proto25DPlayer (Awake) s'il manque.
*/
using UnityEngine;

[DefaultExecutionOrder(120)]
public class ToyJuice : MonoBehaviour
{
    public Proto25DPlayer player;
    [Header("Poussière")]
    public Color dust = new Color(0.96f, 0.9f, 0.82f, 0.85f);
    public Color spark = new Color(1f, 0.85f, 0.3f, 1f);
    [Tooltip("Étincelles quand le crochet (rouge) mord")] public Color hookSpark = new Color(1f, 0.35f, 0.18f, 1f);
    public float stepEvery = 0.09f;          // m parcourus entre deux bouffées de pas
    [Header("Caméra")]
    public bool shake = true;
    public bool hitstop = true;
    [Header("Traînée")]
    public Color trailColor = new Color(1f, 0.5f, 0.75f, 0.55f);

    ParticleSystem ps; TrailRenderer trail; ToyProcedural proc;
    float stepAcc, slideAcc, wallAcc, trailT, lastVx; Vector3 lastPos;
    static Texture2D softDot; static Material sharedMat;

    void Awake()
    {
        if (!player) player = GetComponent<Proto25DPlayer>();
        proc = GetComponent<ToyProcedural>();
        BuildParticles();
        BuildTrail();
        lastPos = transform.position;
    }
    void OnEnable()
    {
        if (!player) return;
        player.Jumped += OnJump; player.Landed += OnLand; player.GrappleAttached += OnHook; player.GrappleReleased += OnRelease;
        player.Hurt += OnHurt; player.Boosted += OnBoost;
        player.WallJumped += OnWallJump; player.Mantled += OnMantle; player.SlideJumped += OnSlideJump;
    }
    void OnDisable()
    {
        if (!player) return;
        player.Jumped -= OnJump; player.Landed -= OnLand; player.GrappleAttached -= OnHook; player.GrappleReleased -= OnRelease;
        player.Hurt -= OnHurt; player.Boosted -= OnBoost;
        player.WallJumped -= OnWallJump; player.Mantled -= OnMantle; player.SlideJumped -= OnSlideJump;
    }

    // ------------------------------------------------------------------ construction
    static Material Mat()
    {
        if (sharedMat) return sharedMat;
        if (!softDot)
        {
            const int N = 32; softDot = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Juice_Point" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            softDot.SetPixels32(px); softDot.Apply();
        }
        sharedMat = new Material(Shader.Find("Sprites/Default")) { name = "Juice_Particules", mainTexture = softDot };
        return sharedMat;
    }

    void BuildParticles()
    {
        var go = new GameObject("Juice_Particules"); go.transform.SetParent(transform, false); go.layer = 2;
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false; main.loop = false; main.maxParticles = 400;
        main.startLifetime = 0.4f; main.startSpeed = 0f; main.startSize = 0.02f;
        main.gravityModifier = 0f;
        var em = ps.emission; em.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1.4f)));
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.12f; limit.limit = 0f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat(); r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.sortingFudge = -10f;
        ps.Play();
    }

    void BuildTrail()
    {
        var go = new GameObject("Juice_Trainee"); go.transform.SetParent(transform, false); go.layer = 2;
        go.transform.localPosition = Vector3.up * player.height * 0.5f;
        trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = Mat(); trail.time = 0.2f; trail.minVertexDistance = 0.008f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(1f, 0f));
        var c0 = trailColor; var c1 = trailColor; c1.a = 0f;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c0, 0f), new GradientColorKey(new Color(1f, 0.85f, 0.3f), 1f) },
                                          new[] { new GradientAlphaKey(c0.a, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.receiveShadows = false;
        trail.emitting = false;
    }

    // ------------------------------------------------------------------ émission
    void Puff(Vector3 pos, int n, float speed, float size, Color c, Vector3 bias, float life = 0.45f, float spread = 1f)
    {
        if (!ps) return;
        var ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = (player.right * Random.Range(-1f, 1f) * spread + Vector3.up * Random.Range(0.1f, 0.6f) + player.depth * Random.Range(-0.5f, 0.5f)).normalized;
            ep.position = pos + dir * size * 0.3f;
            ep.velocity = dir * speed * Random.Range(0.5f, 1.2f) + bias;
            ep.startSize = size * Random.Range(0.6f, 1.3f);
            ep.startLifetime = life * Random.Range(0.7f, 1.2f);
            var col = c; col.r *= Random.Range(0.92f, 1.05f); col.g *= Random.Range(0.92f, 1.05f);
            ep.startColor = col;
            ep.rotation = Random.Range(0f, 360f);
            ps.Emit(ep, 1);
        }
    }
    Vector3 Feet => transform.position + Vector3.up * 0.006f;

    void OnJump(bool dbl)
    {
        if (dbl) Puff(transform.position + Vector3.up * player.height * 0.2f, 8, 0.25f, 0.018f, dust, Vector3.down * 0.15f, 0.35f);
        else Puff(Feet, 5, 0.18f, 0.016f, dust, Vector3.zero, 0.35f);
    }
    void OnLand(float impact)
    {
        if (impact < 0.25f) return;
        int n = Mathf.RoundToInt(Mathf.Lerp(4, 16, Mathf.InverseLerp(0.3f, 2.2f, impact)));
        Puff(Feet, n, 0.12f + impact * 0.12f, 0.014f + impact * 0.008f, dust, Vector3.zero, 0.5f, 1.6f);
        if (impact > 1.1f) { Shake(0.004f * impact); ToyCameraManager.Kick(-0.8f * impact); }
    }
    void OnHook(Transform a)
    {
        Puff(a.position, 12, 0.55f, 0.008f, hookSpark, Vector3.zero, 0.24f, 1.5f);
        Shake(0.003f);
        if (proc) proc.Punch(0.08f);
        if (hitstop) ToyHitstop.Do(0.045f);
    }
    void OnRelease(Vector3 v)
    {
        Puff(player.HandPoint, 7, 0.2f, 0.014f, dust, -v * 0.15f, 0.35f, 1.4f);
        trailT = 0.6f;
        ToyCameraManager.Kick(2.5f);
    }
    void OnBoost() { trailT = Mathf.Max(trailT, player.boostTime); Puff(Feet, 8, 0.3f, 0.016f, dust, -player.right * player.Facing * 0.2f, 0.4f); ToyCameraManager.Kick(2f); }
    void OnHurt() { Shake(0.01f); if (hitstop) ToyHitstop.Do(0.08f); Puff(transform.position + Vector3.up * player.height * 0.5f, 12, 0.4f, 0.012f, spark, Vector3.zero, 0.3f, 1.5f); }

    /// Gouttes de sueur (panique, ToyPersonality) : petites gouttes bleutées qui jaillissent de la tête puis retombent.
    public void Sweat(Vector3 at, int n)
    {
        if (!ps) return;
        var ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            Vector3 d = (Vector3.up * Random.Range(0.6f, 1f) + player.right * Random.Range(-0.8f, 0.8f) + player.depth * Random.Range(-0.6f, -0.1f)).normalized;
            ep.position = at + d * 0.01f;
            ep.velocity = d * Random.Range(0.18f, 0.3f) + Vector3.down * 0.12f;
            ep.startSize = Random.Range(0.007f, 0.011f);
            ep.startLifetime = Random.Range(0.35f, 0.5f);
            ep.startColor = new Color(0.65f, 0.88f, 1f, 0.95f);
            ps.Emit(ep, 1);
        }
    }
    Vector3 WallPoint(float side) => transform.position + Vector3.up * player.height * 0.55f + player.right * side * player.radius;
    void OnWallJump(float away)
    {
        Puff(WallPoint(-away), 9, 0.25f, 0.016f, dust, player.right * away * 0.2f, 0.4f, 0.5f);
        if (proc) proc.Punch(0.07f);
        trailT = Mathf.Max(trailT, 0.35f);
        ToyCameraManager.Kick(1.2f); Shake(0.002f);
    }
    void OnMantle() { Puff(Feet, 5, 0.12f, 0.013f, dust, Vector3.up * 0.05f, 0.3f); if (proc) proc.Punch(-0.05f); }
    void OnSlideJump() { Puff(Feet, 8, 0.22f, 0.016f, dust, -player.right * player.Facing * 0.15f, 0.4f, 1.2f); trailT = Mathf.Max(trailT, 0.5f); ToyCameraManager.Kick(1.5f); }

    void Shake(float amp) { if (shake) ToyCameraManager.Shake(transform.position, amp); }

    // ------------------------------------------------------------------ continu
    void LateUpdate()
    {
        if (!player) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;
        Vector3 v = player.Velocity;
        float vx = Vector3.Dot(v, player.right);
        float moved = Vector3.Distance(transform.position, lastPos); lastPos = transform.position;
        if (moved > 0.5f) moved = 0f;                                      // téléportation

        if (player.IsGrounded && !player.IsSliding && Mathf.Abs(vx) > 0.3f)
        {
            stepAcc += moved;
            bool sprint = Mathf.Abs(vx) > player.runSpeed * 1.12f;                 // sprint : foulées plus marquées, poussière projetée derrière
            if (stepAcc > stepEvery * (sprint ? 1.3f : 1f)) { stepAcc = 0f; Puff(Feet - player.right * Mathf.Sign(vx) * 0.02f, sprint ? 3 : 1, sprint ? 0.12f : 0.06f, sprint ? 0.014f : 0.011f, dust, Vector3.up * 0.05f - player.right * vx * (sprint ? 0.2f : 0f), 0.35f, 0.6f); }
        }
        if (player.IsSliding && Mathf.Abs(vx) > 0.2f)
        {
            slideAcc += dt * 40f * Mathf.Abs(vx);
            while (slideAcc > 1f) { slideAcc -= 1f; Puff(Feet, 1, 0.12f, 0.013f, dust, -player.right * vx * 0.25f + Vector3.up * 0.05f, 0.35f, 0.4f); }
        }
        // dérapage : on part dans l'autre sens alors qu'on court vite
        if (player.IsGrounded && Mathf.Abs(lastVx) > 0.4f && Mathf.Sign(vx) != Mathf.Sign(lastVx) && Mathf.Abs(vx) > 0.02f)
        {
            Puff(Feet, 6, 0.2f, 0.016f, dust, player.right * lastVx * 0.25f, 0.4f, 0.8f);
            if (proc) proc.Punch(-0.07f);
        }
        lastVx = vx;
        // agrippé au mur : poussière qui gratte le long du mur
        if (player.IsWallSliding)
        {
            wallAcc += dt * 18f;
            while (wallAcc > 1f) { wallAcc -= 1f; Puff(WallPoint(player.WallSide), 1, 0.05f, 0.011f, dust, Vector3.up * 0.1f, 0.3f, 0.3f); }
        }

        // traînée : vitesse élevée en l'air ou boost
        trailT -= dt;
        bool fast = v.magnitude > player.sprintSpeed * 0.95f;
        trail.emitting = (trailT > 0f && !player.IsGrounded) || (fast && !player.IsGrounded) || (trailT > 0f && fast);
    }
}

/// Micro-arrêt du jeu (impact). Le plus long demandé l'emporte ; ignoré si le temps est déjà modifié par ailleurs.
public class ToyHitstop : MonoBehaviour
{
    static ToyHitstop inst; float until; bool active;
    public static void Do(float seconds)
    {
        if (!Application.isPlaying || seconds <= 0f) return;
        if (!inst) { var go = new GameObject("ToyHitstop"); DontDestroyOnLoad(go); inst = go.AddComponent<ToyHitstop>(); }
        if (!inst.active && !Mathf.Approximately(Time.timeScale, 1f)) return;
        inst.until = Mathf.Max(inst.until, Time.unscaledTime + seconds);
        if (!inst.active) { inst.active = true; Time.timeScale = 0.06f; }
    }
    void Update()
    {
        if (active && Time.unscaledTime >= until) { active = false; Time.timeScale = 1f; }
    }
}
