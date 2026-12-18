/*
 ToyPersonality — le caractère de Cosmo (04/12/2026) : un jouet mécanique qui FUIT, donc qui panique souvent.
 Poses calculées par code par-dessus l'Animator (LateUpdate, après ToyProcedural, avant l'IK du grappin) :
   PANIQUE
   • Danger proche (plaque chaude, chat, aspirateur… = ToyHazard « Danger ») : à l'arrêt, bras agités au-dessus
     de la tête, tête qui secoue, corps qui tremble, gouttes de sueur ; en courant, moulinets des bras (il fuit).
   • Longue chute : moulinets des bras et pédalage des jambes, regard vers le bas.
   • Au bord du vide (immobile, plus de sol devant) : il vacille, bras en moulinet pour se rattraper.
   • Après un coup : tremble et transpire quelques instants.
   • Au repos : de temps en temps il sursaute, ou jette un regard inquiet derrière lui.
   ACTION
   • Sprint (boost) : penché en avant, bras qui pompent coudes à 90°, genoux hauts, talons qui remontent, rebond.
   • Roulade avant à la réception d'une grosse chute quand on court.
   • Genoux groupés au double saut.
   • Regard en arrière (au repos ou en pleine course) : buste et tête se tournent vers la caméra, bras rejeté en arrière,
     double regard, il déglutit et transpire, se retourne d'un coup, sursaute et repart en panique.
 Rien ici ne touche à la physique. Ajouté automatiquement par Proto25DPlayer.
*/
using UnityEngine;

[DefaultExecutionOrder(105)]
public class ToyPersonality : MonoBehaviour
{
    public Proto25DPlayer player;
    [Header("Panique")]
    [Tooltip("Distance (m) à laquelle un danger fait paniquer")] public float dangerRadius = 0.35f;
    [Tooltip("Durée de chute (s) avant les moulinets")] public float fallPanicTime = 0.3f;
    [Tooltip("Redressement du corps en chute (le clip Falling le met à plat) : 0 = clip, 1 = debout")] public float fallUpright = 0.5f;
    [Tooltip("Durée de la panique après un coup (s)")] public float hurtPanicTime = 1.6f;
    [Header("Action")]
    [Tooltip("Vitesse d'impact (m/s) qui déclenche une roulade si on court")] public float rollImpact = 1.5f;
    public float rollTime = 0.38f;
    [Header("Vie au repos")]
    public float fidgetMin = 3.5f, fidgetMax = 7f;

    public float Panic => panic;

    Transform head, torso, hips, uaL, laL, uaR, laR, hdL, hdR, ulL, llL, ftL, ulR, llR, ftR;
    ToyProcedural proc; ToyJuice juice;
    ToyHazard[] hazards = new ToyHazard[0]; Collider[] hazardCols = new Collider[0]; float hazardScan;
    float t, panic, airT, hurtT, teeterW, sweatT;
    float rollT = -1f, rollSign, tuckT = -1f;
    float idleT, nextFidget = 4f, fidgetT = -1f, fidgetDur; int fidgetKind;
    float runT, nextGlance = 6f;
    float lookT = -1f, lookDur = 1f, frightT; bool lookGulp;
    float sprintW, strideAmp = 0.03f;                              // sprint : poids et écart de foulée     // regard en arrière (séquence) et frayeur qui suit

    void Awake()
    {
        if (!player) player = GetComponent<Proto25DPlayer>();
        proc = GetComponent<ToyProcedural>(); juice = GetComponent<ToyJuice>();
        FindBones();
        nextFidget = Random.Range(fidgetMin, fidgetMax); nextGlance = Random.Range(5f, 9f);
    }
    /// Recherche les os par leur nom (rappelé par ToySkin quand on change de personnage).
    public void FindBones()
    {
        Transform F(string n) { foreach (var x in GetComponentsInChildren<Transform>(true)) if (x.name == n) return x; return null; }
        head = F("Head"); torso = F("Torso"); hips = F("Hips");
        uaL = F("UpperArmL"); laL = F("LowerArmL"); uaR = F("UpperArmR"); laR = F("LowerArmR"); hdL = F("HandL"); hdR = F("HandR");
        ulL = F("UpperLegL"); llL = F("LowerLegL"); ftL = F("FootL");
        ulR = F("UpperLegR"); llR = F("LowerLegR"); ftR = F("FootR");
    }
    void OnEnable() { if (player) { player.Jumped += OnJump; player.Landed += OnLand; player.Hurt += OnHurt; player.Boosted += OnBoost; } }
    void OnDisable() { if (player) { player.Jumped -= OnJump; player.Landed -= OnLand; player.Hurt -= OnHurt; player.Boosted -= OnBoost; } }
    void OnBoost() { if (proc && player.IsGrounded) proc.Punch(-0.1f); }   // départ de sprint : il se tasse puis s'élance

    void OnJump(bool dbl) { if (dbl) tuckT = 0f; idleT = 0f; }
    void OnHurt() { hurtT = hurtPanicTime; Sweat(3); }
    void OnLand(float impact)
    {
        float vx = Vector3.Dot(player.Velocity, player.right);
        if (impact > rollImpact && Mathf.Abs(vx) > player.runSpeed * 0.7f && !player.IsSliding)
        {
            rollT = 0f;
            float sR = Mathf.Sign(Vector3.Dot(Vector3.Cross(player.depth, Vector3.up), player.right));
            rollSign = sR * Mathf.Sign(vx);                      // la tête part vers l'avant
        }
    }

    // ------------------------------------------------------------------ boucle
    void LateUpdate()
    {
        if (!player) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;
        t += dt;
        bool g = player.IsGrounded, grap = player.IsGrappling || player.IsFiring || player.IsClimbing, emote = player.IsEmoting;
        Vector3 v = player.Velocity;
        float vx = Vector3.Dot(v, player.right), spd = Mathf.Abs(vx);
        Vector3 fwd = player.right * player.Facing, up = Vector3.up, side = player.depth;

        // ---- sources de panique (aucune dans le lobby : le jouet est posé sur son socle, en idle, 18/12/2026)
        bool lobby = !float.IsNaN(player.lobbyYaw);
        airT = !lobby && !g && !grap && !player.IsWallSliding && v.y < -0.2f ? airT + dt : 0f;
        float fallW = Mathf.Clamp01((airT - fallPanicTime) * 4f);
        hurtT -= dt;
        float danger = lobby ? 0f : DangerNear();
        if (lobby) { hurtT = 0f; frightT = 0f; }
        bool teeter = !lobby && g && !grap && !emote && spd < 0.05f && !player.HasMoveInput && EdgeAhead();
        teeterW = Mathf.MoveTowards(teeterW, teeter ? 1f : 0f, dt * (teeter ? 3f : 6f));
        frightT -= dt;
        float target = Mathf.Max(danger, hurtT > 0f ? 1f : 0f, fallW * 0.8f, teeterW * 0.6f, frightT > 0f ? 0.75f : 0f);
        panic = Mathf.MoveTowards(panic, target, dt * (target > panic ? 5f : 1.2f));

        // ---- repos : sursaut, regard autour / derrière
        if (g && spd < 0.05f && !player.HasMoveInput && !emote && panic < 0.2f) idleT += dt; else { idleT = 0f; if (fidgetT >= 0f && fidgetKind != 2) fidgetT = -1f; }
        if (fidgetT < 0f && idleT > nextFidget)
        {
            float r = Random.value;
            fidgetKind = r < 0.25f ? 2 : r < 0.6f ? 1 : 0;           // 2 = sursaut, 1 = regard inquiet derrière, 0 = regarde autour
            fidgetDur = fidgetKind == 2 ? 0.7f : fidgetKind == 1 ? 1.1f : 1.8f;
            fidgetT = 0f; idleT = 0f; nextFidget = Random.Range(fidgetMin, fidgetMax);
            if (fidgetKind == 2) { if (proc) proc.Punch(0.14f); Sweat(2); }
            if (fidgetKind == 1) { StartLook(1.5f); fidgetT = -1f; }
        }
        float fidU = -1f;
        if (fidgetT >= 0f) { fidgetT += dt; fidU = fidgetT / fidgetDur; if (fidU >= 1f) { fidgetT = -1f; fidU = -1f; } }

        // ---- course : coup d'œil par-dessus l'épaule
        runT = g && spd > player.runSpeed * 0.7f && !player.IsSliding ? runT + dt : 0f;
        if (lookT < 0f && runT > nextGlance) { StartLook(1.1f); runT = 0f; nextGlance = Random.Range(6f, 10f); }

        // ---- séquence « regard en arrière » : se tourne, fixe (double regard), déglutit, se retourne d'un coup, frayeur
        float back = 0f, jerk = 0f;
        if (lookT >= 0f)
        {
            lookT += dt; float u = lookT / lookDur;
            if (u < 0.25f) { float k = u / 0.25f; back = 1f - (1f - k) * (1f - k); }                  // se tourne (ralenti en fin)
            else if (u < 0.6f)
            {
                back = 1f;
                float d = (u - 0.38f) / 0.08f; if (d > 0f && d < 1f) jerk = Mathf.Sin(d * Mathf.PI);   // double regard : petit sursaut de la tête
                if (!lookGulp && u > 0.5f) { lookGulp = true; if (proc) proc.Punch(-0.08f); Sweat(2); }   // gloups
            }
            else if (u < 0.72f) { float k = (u - 0.6f) / 0.12f; back = 1f - k * k * (3f - 2f * k); }  // se retourne d'un coup
            else
            {   // il a vu quelque chose : sursaut et panique
                lookT = -1f; frightT = 0.9f;
                if (proc) proc.Punch(0.12f); Sweat(3);
            }
            if (grap || !player.controllable) lookT = -1f;
        }

        if (emote) return;

        // ---- roulade (rotation du modèle autour du ventre)
        if (rollT >= 0f)
        {
            rollT += dt; float u = rollT / rollTime;
            if (u >= 1f || !g || grap) rollT = -1f;
            else if (player.pivot)
            {
                float e = u * u * (3f - 2f * u);
                Vector3 axisL = player.transform.InverseTransformDirection(player.depth);
                Quaternion R = Quaternion.AngleAxis(rollSign * 360f * e, axisL);
                Vector3 c = Vector3.up * player.height * 0.35f;
                player.pivot.localPosition = c + R * (player.pivot.localPosition - c);
                player.pivot.localRotation = R * player.pivot.localRotation;
            }
        }
        bool rolling = rollT >= 0f;
        if (tuckT >= 0f) { tuckT += dt; if (tuckT > 0.4f || g || grap) tuckT = -1f; }

        // ---- longue chute : le clip « Falling » met le corps à plat ; on le redresse (chute debout, façon cartoon)
        float upW = Mathf.Max(fallW * 0.85f, !g && !grap && !player.IsWallSliding && v.y < 0f ? fallUpright : 0f);
        if (upW > 0.01f && hips && head && !rolling)
        {
            Vector3 bodyUp = (head.position - hips.position).normalized;
            Quaternion R = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(bodyUp, up), upW);
            Vector3 c = transform.position + up * player.height * 0.45f;
            hips.position = c + R * (hips.position - c);
            hips.rotation = R * hips.rotation;
        }

        // ---- jambes
        if (!grap && !player.IsWallSliding)
        {
            float tw = rolling ? 1f : tuckT >= 0f ? Mathf.Sin(Mathf.Clamp01(tuckT / 0.4f) * Mathf.PI) : 0f;
            if (tw > 0.01f)
            {   // genoux groupés : cuisses vers l'avant, tibias vers l'arrière
                Limb(ulL, llL, (fwd * 0.85f - up * 0.5f).normalized, tw); Limb(llL, ftL, (-up - fwd * 0.6f).normalized, tw);
                Limb(ulR, llR, (fwd * 0.75f - up * 0.6f).normalized, tw); Limb(llR, ftR, (-up - fwd * 0.5f).normalized, tw);
            }
            else if (fallW > 0.01f)
            {   // pédalage dans le vide
                for (int i = 0; i < 2; i++)
                {
                    float a = (25f + 35f * Mathf.Sin(t * 13f + i * Mathf.PI)) * Mathf.Deg2Rad;
                    Limb(i == 0 ? ulL : ulR, i == 0 ? llL : llR, (-up * Mathf.Cos(a) + fwd * Mathf.Sin(a)).normalized, fallW);
                }
            }
        }

        // ---- bras
        if (!grap)
        {
            float flee = g && spd > 0.3f ? panic : 0f;
            if (rolling) { ArmPair(k => (fwd * 0.7f - up * 0.3f + SideOf(k) * 0.3f).normalized, 1f); }
            else if (fallW > 0.01f) ArmPair(k => Windmill(k, 15f, fwd, up, 0.45f), fallW);
            else if (teeterW > 0.01f) ArmPair(k => Windmill(k, 9f, fwd, up, 0.7f), teeterW);
            else if (flee > 0.05f) ArmPair(k => Windmill(k, 17f, fwd, up, 0.3f), flee);
            else if (panic > 0.05f || fidgetKind == 2 && fidU >= 0f)
            {   // bras agités au-dessus de la tête
                float w = Mathf.Max(panic, fidgetKind == 2 && fidU >= 0f ? Mathf.Sin(fidU * Mathf.PI) : 0f);
                ArmPair(k => (up + SideOf(k) * 0.55f + fwd * 0.3f * Mathf.Sin(t * 26f + k * 2f) + SideOf(k) * 0.25f * Mathf.Sin(t * 33f + k)).normalized, w);
            }
        }

        // ---- SPRINT (boost) : course de sprinteur calée sur la foulée réelle du clip
        bool sprinting = g && !grap && !rolling && !player.IsSliding && spd > player.runSpeed * 1.12f;
        sprintW = Mathf.MoveTowards(sprintW, sprinting ? 1f : 0f, dt * (sprinting ? 5f : 4f));
        if (sprintW > 0.01f && ulL && ulR && ftL && ftR)
        {
            // phase de foulée : quel pied est devant (normalisé par l'écart maxi récent)
            float s = Vector3.Dot(ftL.position - ftR.position, fwd);
            strideAmp = Mathf.Max(Mathf.Abs(s), Mathf.Lerp(strideAmp, Mathf.Abs(s), dt * 2f), 0.005f);
            float sn = Mathf.Clamp(s / strideAmp, -1f, 1f);                       // +1 : pied gauche devant
            Vector3 sideAx = Vector3.Cross(up, fwd);
            // jambes : genoux plus hauts devant, talon qui remonte derrière
            for (int i = 0; i < 2; i++)
            {
                Transform ul = i == 0 ? ulL : ulR, ll = i == 0 ? llL : llR, ft = i == 0 ? ftL : ftR;
                if (!ul || !ll || !ft) continue;
                Vector3 d = ll.position - ul.position;
                float th = Mathf.Atan2(Vector3.Dot(d, fwd), -Vector3.Dot(d, up));
                float th2 = th * 1.35f + 8f * Mathf.Deg2Rad;                          // amplitude + légère avance
                Limb(ul, ll, (-up * Mathf.Cos(th2) + fwd * Mathf.Sin(th2) + Vector3.Project(d.normalized, side)).normalized, sprintW);
                float behind = Mathf.Clamp01(-Mathf.Sin(th) * 2.5f);                  // jambe d'appui partie derrière : talon vers les fesses
                Vector3 shin = ft.position - ll.position;
                Limb(ll, ft, Quaternion.AngleAxis(-35f * behind, sideAx) * shin, sprintW);
            }
            // bras : pompent fort, coudes à 90°, à l'opposé des jambes ; une forte panique garde les moulinets
            if (panic < 0.5f && lookT < 0f)
            {
                for (int k = 0; k < 2; k++)
                {
                    Transform ua = k == 0 ? uaL : uaR, la = k == 0 ? laL : laR; if (!ua || !la) continue;
                    float a = (k == 0 ? -sn : sn) * 55f * Mathf.Deg2Rad;              // bras gauche devant quand la jambe droite est devant
                    Vector3 upperDir = (-up * Mathf.Cos(a) + fwd * Mathf.Sin(a) + SideOf(k) * 0.18f).normalized;
                    Limb(ua, la, upperDir, sprintW);
                    Transform hd = k == 0 ? hdL : hdR;
                    if (hd) Limb(la, hd, Quaternion.AngleAxis(-85f, sideAx) * upperDir, sprintW * 0.9f);   // avant-bras relevé (coude plié)
                }
            }
            // corps penché vers l'avant, tête relevée vers l'horizon, petit rebond à chaque foulée
            if (torso) torso.rotation = Quaternion.AngleAxis(14f * sprintW, sideAx) * torso.rotation;
            if (head) head.rotation = Quaternion.AngleAxis(-12f * sprintW, sideAx) * head.rotation;
            if (hips) hips.position += up * 0.006f * sprintW * (0.5f - Mathf.Abs(sn));
        }

        // côté de la caméra : c'est par là qu'il regarde derrière lui (on voit son visage)
        float sgn = 1f; int nearArm = 0;
        if (back > 0f)
        {
            var cam = Camera.main;
            Vector3 toCam = cam ? Vector3.ProjectOnPlane(cam.transform.position - transform.position, up) : -side;
            sgn = Mathf.Sign(Vector3.Dot(Vector3.Cross(fwd, toCam), up));
            nearArm = Vector3.Dot(SideOf(0), toCam) > 0f ? 0 : 1;
            if (!grap && !rolling)
            {   // bras côté caméra rejeté en arrière (il pivote), l'autre ramené devant
                Limb(nearArm == 0 ? uaL : uaR, nearArm == 0 ? laL : laR, (-fwd * 0.55f - up * 0.75f + SideOf(nearArm) * 0.35f).normalized, back * 0.75f);
                Limb(nearArm == 0 ? uaR : uaL, nearArm == 0 ? laR : laL, (fwd * 0.5f - up * 0.8f + SideOf(1 - nearArm) * 0.2f).normalized, back * 0.6f);
            }
        }

        // ---- buste : vacille au bord, tremble de peur, pivote pour regarder derrière
        if (torso)
        {
            Vector3 leanAxis = Vector3.Cross(up, fwd);
            float wob = teeterW * 9f * Mathf.Sin(t * 7f);
            float trem = panic * 2.5f * (Mathf.PerlinNoise(t * 30f, 0.3f) - 0.5f) * 2f;
            float lb = -7f * back;                                               // se redresse / recule en regardant derrière
            if (Mathf.Abs(wob + trem + lb) > 0.01f) torso.rotation = Quaternion.AngleAxis(wob + trem + lb, leanAxis) * torso.rotation;
            if (back > 0f) torso.rotation = Quaternion.AngleAxis(sgn * 35f * back, up) * torso.rotation;
        }

        // ---- tête : secoue de panique, regarde en bas en chute, regarde autour / derrière
        if (head)
        {
            float yaw = panic * 14f * Mathf.Sin(t * 28f);
            if (fidU >= 0f && fidgetKind == 0) yaw += 55f * Mathf.Sin(fidU * Mathf.PI * 2f) * Mathf.Sin(fidU * Mathf.PI);
            if (back > 0f) yaw += sgn * (65f * back + 12f * jerk);              // + les 35° du buste : regard par-dessus l'épaule
            if (Mathf.Abs(yaw) > 0.01f) head.rotation = Quaternion.AngleAxis(yaw, up) * head.rotation;
            float pitch = fallW * 25f - teeterW * 15f;                          // + : regarde en bas
            if (Mathf.Abs(pitch) > 0.01f) head.rotation = Quaternion.AngleAxis(pitch, Vector3.Cross(up, fwd)) * head.rotation;
        }

        // ---- sueur
        sweatT -= dt;
        if (panic > 0.45f && sweatT <= 0f) { Sweat(1); sweatT = Random.Range(0.25f, 0.45f); }
    }

    void StartLook(float dur) { lookT = 0f; lookDur = dur; lookGulp = false; }

    // ------------------------------------------------------------------ outils
    Vector3 SideOf(int k)
    {
        var a = k == 0 ? uaL : uaR;
        float s = a && torso ? Mathf.Sign(Vector3.Dot(a.position - torso.position, player.depth)) : (k == 0 ? 1f : -1f);
        return player.depth * s;
    }
    Vector3 Windmill(int k, float speed, Vector3 fwd, Vector3 up, float sideAmt)
    {
        float a = t * speed + k * Mathf.PI;
        return (-up * Mathf.Cos(a) + fwd * Mathf.Sin(a) + SideOf(k) * sideAmt).normalized;
    }
    void ArmPair(System.Func<int, Vector3> dir, float w)
    {
        Limb(uaL, laL, dir(0), w);
        Limb(uaR, laR, dir(1), w);
    }
    /// Tourne l'os pour que le segment (os -> enfant) pointe vers dir (monde), pondéré par w.
    static void Limb(Transform bone, Transform child, Vector3 dir, float w)
    {
        if (!bone || !child || w <= 0.001f) return;
        Vector3 cur = child.position - bone.position;
        if (cur.sqrMagnitude < 1e-10f) return;
        bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, dir), Mathf.Clamp01(w)) * bone.rotation;
    }

    float DangerNear()
    {
        hazardScan -= Time.deltaTime;
        if (hazardScan <= 0f)
        {
            hazardScan = 2f;
            hazards = FindObjectsByType<ToyHazard>(FindObjectsSortMode.None);
            hazardCols = new Collider[hazards.Length];
            for (int i = 0; i < hazards.Length; i++) hazardCols[i] = hazards[i].GetComponent<Collider>();
        }
        Vector3 c = transform.position + Vector3.up * player.height * 0.5f;
        float best = 0f;
        for (int i = 0; i < hazards.Length; i++)
        {
            if (!hazards[i] || hazards[i].kind != ToyHazard.Kind.Danger || !hazardCols[i] || !hazardCols[i].enabled) continue;
            float d = Vector3.Distance(hazardCols[i].ClosestPoint(c), c);
            if (d < dangerRadius) best = Mathf.Max(best, 1f - d / dangerRadius);
        }
        return Mathf.Clamp01(best * 1.6f);
    }
    bool EdgeAhead()
    {
        Vector3 o = transform.position + player.right * player.Facing * (player.radius + 0.02f) + Vector3.up * 0.03f;
        return !Physics.Raycast(o, Vector3.down, 0.1f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);
    }
    void Sweat(int n)
    {
        if (juice && head) juice.Sweat(head.position + Vector3.up * player.height * 0.12f, n);
    }
}
