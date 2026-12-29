/*
 ToyProcedural — mouvements secondaires calculés par code, APRÈS l'Animator (LateUpdate), pour donner vie au jouet :
   • étirement / écrasement (squash & stretch) au décollage, au double saut et à la réception (ressort amorti) ;
   • inclinaison du buste selon l'accélération (on se penche pour démarrer, on se redresse pour freiner),
     et vers l'arrière pendant la glissade ;
   • antenne (Horn) et sac à réacteurs montés sur ressorts : ils traînent derrière les mouvements ;
   • clé de remontage (si le jouet en a une : objet nommé « Cle* » / « Key* ») qui tourne selon la vitesse ;
   • IK de pieds (2 os, analytique) : à l'arrêt, chaque pied se pose sur le sol réel (petits dénivelés).
 Rien ici ne touche à la physique : seulement l'affichage.
*/
using UnityEngine;

[DefaultExecutionOrder(100)]
public class ToyProcedural : MonoBehaviour
{
    public Proto25DPlayer player;
    [Header("Os (remplis par Setup)")]
    public Transform scaler, torso, antenna, backpack, windKey;
    public Transform upperLegL, lowerLegL, footL, upperLegR, lowerLegR, footR;

    [Header("Squash & stretch")]
    public float springK = 170f, springDamp = 13f;
    public float jumpStretch = 0.16f, doubleStretch = 0.12f, landSquashPerMs = 0.10f, maxSquash = 0.22f;

    [Header("Inclinaison du buste")]
    public float leanPerAccel = 3.5f;      // degrés par m/s²
    public float leanPerSpeed = 7f;        // degrés à la vitesse de course
    public float slideLean = -14f;
    public float maxLean = 16f, leanSmooth = 9f;
    [Tooltip("Inclinaison en vol (degrés à la vitesse de course)")] public float airLean = 9f;
    [Tooltip("Étirement en l'air par m/s de vitesse verticale")] public float airStretch = 0.03f;
    [Tooltip("Agrippé au mur : buste penché en arrière (degrés)")] public float wallLean = 12f;

    [Header("Ressorts secondaires")]
    public float antennaGain = 9f, antennaK = 120f, antennaDamp = 7f;
    public float windKeySpeed = 540f;      // degrés / s à la vitesse de course

    [Header("IK des pieds")]
    public bool footIK = true;
    public float footMaxAdjust = 0.025f;   // m (à l'échelle du jouet de 15 cm)

    Vector3 baseScale; float s, sv;        // squash
    float lean, prevVx; Vector3 prevVel;
    float antA, antV;                       // angle et vitesse du ressort d'antenne
    float footW;

    public void Setup(Proto25DPlayer p, Transform model)
    {
        player = p;
        scaler = model.parent;
        Transform F(string n) { foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        torso = F("Torso"); antenna = F("Horn"); backpack = F("Backpack");
        upperLegL = F("UpperLegL"); lowerLegL = F("LowerLegL"); footL = F("FootL");
        upperLegR = F("UpperLegR"); lowerLegR = F("LowerLegR"); footR = F("FootR");
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Cle") || t.name.StartsWith("Key") || t.name.Contains("Remontage")) { windKey = t; break; }
    }

    void OnEnable()
    {
        if (!player) player = GetComponent<Proto25DPlayer>();
        if (scaler) baseScale = scaler.localScale;
        if (player) { player.Jumped += OnJumped; player.Landed += OnLanded; }
    }
    void OnDisable() { if (player) { player.Jumped -= OnJumped; player.Landed -= OnLanded; } }

    // anticipation courte (écrasement) puis étirement : le ressort fait le reste
    void OnJumped(bool dbl) { s = -0.06f; sv = (dbl ? doubleStretch : jumpStretch) * 14f; }
    /// Coup de ressort ponctuel (+ = étirement, - = écrasement) : accroche du grappin, dérapage… (ToyJuice)
    public void Punch(float amount) { sv += amount * 14f; }
    void OnLanded(float impact) { float k = Mathf.Min(maxSquash, impact * landSquashPerMs); if (k > 0.015f) { sv -= k * 14f; } antV -= impact * antennaGain; }

    void LateUpdate()
    {
        if (!player) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        Vector3 vel = player.Velocity, acc = (vel - prevVel) / dt; prevVel = vel;
        Vector3 dir = player.right * player.Facing;
        float vx = Vector3.Dot(vel, player.right) * player.Facing;     // vitesse dans le sens du regard
        float ax = Vector3.Dot(acc, player.right) * player.Facing;

        // ---- squash & stretch (ressort amorti autour de 0)
        // en l'air, le jouet s'étire selon sa vitesse verticale (montée comme chute), puis le ressort le ramène
        float sTarget = !player.IsGrounded && !player.IsGrappling && !player.IsClimbing ? Mathf.Clamp(Mathf.Abs(vel.y) * airStretch, 0f, 0.08f) : 0f;
        sv += (-springK * (s - sTarget) - springDamp * sv) * dt; s += sv * dt;
        s = Mathf.Clamp(s, -maxSquash, 0.25f);
        if (scaler && baseScale != Vector3.zero)
            scaler.localScale = new Vector3(baseScale.x * (1f - s * 0.5f), baseScale.y * (1f + s), baseScale.z * (1f - s * 0.5f));

        // ---- inclinaison du buste (après l'animation)
        float target = 0f;
        if (player.IsSliding) target = slideLean;
        else if (player.IsGrounded && !player.IsGrappling && !player.IsEmoting)
            target = Mathf.Clamp(ax * leanPerAccel, -maxLean, maxLean) + leanPerSpeed * Mathf.Clamp01(vx / Mathf.Max(0.01f, player.runSpeed)) * 0.5f;
        else if (player.IsWallSliding) target = -wallLean;
        else if (!player.IsGrounded && !player.IsGrappling && !player.IsClimbing)
            target = airLean * Mathf.Clamp(vx / Mathf.Max(0.01f, player.runSpeed), -1f, 1.5f) - Mathf.Clamp(vel.y * 4f, -6f, 6f);   // penché vers l'avant en vol, redressé en montée
        lean = Mathf.Lerp(lean, Mathf.Clamp(target, -maxLean, maxLean), 1f - Mathf.Exp(-leanSmooth * dt));
        Vector3 leanAxis = Vector3.Cross(Vector3.up, dir);
        if (torso && Mathf.Abs(lean) > 0.01f) torso.rotation = Quaternion.AngleAxis(lean, leanAxis) * torso.rotation;

        // ---- antenne / sac : ressort qui traîne derrière les accélérations (verticales et horizontales)
        float force = -ax * 0.6f - acc.y * 0.25f;
        antV += (force * antennaGain - antennaK * antA - antennaDamp * antV) * dt; antA += antV * dt;
        antA = Mathf.Clamp(antA, -25f, 25f);
        if (antenna) antenna.rotation = Quaternion.AngleAxis(antA, leanAxis) * antenna.rotation;
        if (backpack) backpack.rotation = Quaternion.AngleAxis(antA * 0.25f, leanAxis) * backpack.rotation;

        // ---- clé de remontage : tourne avec la vitesse (le « moteur » du jouet)
        if (windKey) windKey.Rotate(Vector3.forward, windKeySpeed * (0.15f + Mathf.Abs(vx) / Mathf.Max(0.01f, player.runSpeed)) * dt, Space.Self);

        // ---- IK des pieds : seulement à l'arrêt, au sol, hors glissade / emote
        bool ik = footIK && player.IsGrounded && !player.IsSliding && !player.IsGrappling && Mathf.Abs(vx) < 0.12f;
        footW = Mathf.MoveTowards(footW, ik ? 1f : 0f, dt * 4f);
        if (footW > 0.001f)
        {
            PlantFoot(upperLegL, lowerLegL, footL);
            PlantFoot(upperLegR, lowerLegR, footR);
        }
    }

    void PlantFoot(Transform hip, Transform knee, Transform foot)
    {
        if (!hip || !knee || !foot) return;
        Vector3 f = foot.position;
        float rootY = player.transform.position.y;
        if (!Physics.Raycast(f + Vector3.up * 0.05f, Vector3.down, out var hit, 0.12f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) return;
        float footLift = f.y - rootY;                                   // hauteur du pied donnée par l'animation
        float dy = Mathf.Clamp(hit.point.y + footLift - f.y, -footMaxAdjust, footMaxAdjust) * footW;
        if (Mathf.Abs(dy) < 1e-4f) return;
        SolveTwoBone(hip, knee, foot, f + Vector3.up * dy);
    }

    /// IK analytique à 2 os (hanche -> genou -> cheville), plan de flexion conservé.
    static void SolveTwoBone(Transform A, Transform B, Transform C, Vector3 t)
    {
        Vector3 a = A.position, b = B.position, c = C.position;
        float lab = (b - a).magnitude, lcb = (c - b).magnitude;
        float lat = Mathf.Clamp((t - a).magnitude, 0.001f, lab + lcb - 1e-4f);
        float ac_ab0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((c - a).normalized, (b - a).normalized), -1f, 1f));
        float ba_bc0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((a - b).normalized, (c - b).normalized), -1f, 1f));
        float ac_ab1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
        float ba_bc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));
        Vector3 axis = Vector3.Cross(c - a, b - a);
        if (axis.sqrMagnitude < 1e-10f) return;                         // jambe tendue : pas de plan de flexion
        axis.Normalize();
        A.rotation = Quaternion.AngleAxis((ac_ab1 - ac_ab0) * Mathf.Rad2Deg, axis) * A.rotation;
        B.rotation = Quaternion.AngleAxis((ba_bc1 - ba_bc0) * Mathf.Rad2Deg, axis) * B.rotation;
        Vector3 c2 = C.position;
        A.rotation = Quaternion.FromToRotation(c2 - a, t - a) * A.rotation;
    }
}
