/*
 Prototype 2,5D — caméra figée « par-dessus l'épaule » (référence fournie, en miroir) :
 derrière et au-dessus de Cosmo, elle regarde dans le sens de la course en diagonale vers le fond.
 Son orientation ne change jamais ; elle suit le perso (X / Y / profondeur au changement de niveau).
 Anti-murs : au lancement, le décor reçoit des collisions « caméra seulement » (calque 30, ignoré par
 le perso). Si un mur ou un meuble se trouve entre le perso et la caméra, elle se rapproche aussitôt,
 puis revient en douceur quand la vue est dégagée.
*/
using UnityEngine;

public class Proto25DCamera : MonoBehaviour
{
    public const int CameraLayer = 30;
    public Transform target;
    public Vector3 right = Vector3.right, depth = Vector3.forward;
    [Header("Cadrage")]
    public float yaw = -60f;
    public float pitch = 13f;
    public float distance = 0.95f;
    public float height = 0.20f;
    public float lookAhead = 0.30f;
    public float side = 0.16f;       // positif = perso plus à gauche de l'écran
    public float smooth = 0.18f;
    public float deadZoneY = 0.10f;
    [Header("Anti-murs")]
    public float radius = 0.05f;
    public float minDistance = 0.18f;

    Vector3 vel, fwd; float baseY, curDist, baseFov, swingExtra;

    [HideInInspector] public int reglages = 0;
    const int ReglagesActuels = 3;
    void OnValidate()
    {
        if (reglages >= ReglagesActuels) return;
        yaw = -60f; pitch = 13f; distance = 0.95f; height = 0.20f; lookAhead = 0.30f; side = 0.16f; smooth = 0.18f;
        reglages = ReglagesActuels;
    }

    void Awake() { ComputeRotation(); curDist = distance; }

    void Start()
    {
        BuildCameraColliders();
        if (target) { baseY = target.position.y; Snap(); }
    }

    /// Collisions réservées à la caméra sur le décor (murs, plafonds, meubles).
    void BuildCameraColliders() => ToyCameraColliders.EnsureBuilt();   // ancienne caméra (gardée pour comparaison)

    public void ComputeRotation()
    {
        float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
        Vector3 h = (depth * Mathf.Cos(y) - right * Mathf.Sin(y)).normalized;
        fwd = (h * Mathf.Cos(p) - Vector3.up * Mathf.Sin(p)).normalized;
        transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
    }

    public void Snap() { if (!target) return; baseY = target.position.y; vel = Vector3.zero; curDist = distance; transform.position = Desired(Time.deltaTime, true); }

    float swingBlend;   // 0 = suivi normal, 1 = cadrage du balancement (perso + point d'accroche)
    Vector3 Aim()
    {
        Vector3 p = target.position; p.y = baseY;
        Vector3 camRight = Vector3.Cross(Vector3.up, fwd).normalized;
        Vector3 aim = p + Vector3.up * height + right * lookAhead + camRight * side;
        var pl = target.GetComponent<Proto25DPlayer>();
        if (pl && pl.IsGrappling && pl.Anchor)
        {
            // pendant le grappin : on vise entre Cosmo (position réelle, sans zone morte) et l'ancre
            Vector3 mid = Vector3.Lerp(target.position + Vector3.up * 0.08f, pl.Anchor.position, 0.4f);
            aim = Vector3.Lerp(aim, mid + camRight * side * 0.5f, swingBlend);
        }
        return aim;
    }

    const int ViewMask = ~(1 << 2);   // tout sauf le perso (murs, meubles, collisions caméra)

    /// Point visé « sûr » : le point devant le perso, ramené vers lui s'il tombe dans un mur / un meuble.
    Vector3 SafeAim()
    {
        Vector3 body = target.position + Vector3.up * 0.10f;
        Vector3 aim = Aim();
        Vector3 d = aim - body; float len = d.magnitude;
        if (len > 1e-3f && Physics.SphereCast(body, radius * 0.6f, d / len, out var hit, len, ViewMask, QueryTriggerInteraction.Ignore))
            aim = body + d / len * Mathf.Max(0f, hit.distance - 0.02f);
        return aim;
    }

    Vector3 Desired(float dt, bool instant)
    {
        Vector3 aim = SafeAim();
        // la ligne de vue part du point réellement visé vers la caméra idéale : si un objet la coupe, on se rapproche
        float want = distance + swingExtra;
        float allowed = want;
        if (Physics.SphereCast(aim, radius, -fwd, out var hit, want, ViewMask, QueryTriggerInteraction.Ignore))
            allowed = Mathf.Max(minDistance, hit.distance - 0.03f);
        // et le perso lui-même doit rester visible depuis la caméra : sinon on avance encore
        Vector3 body = target.position + Vector3.up * 0.10f;
        for (int i = 0; i < 6; i++)
        {
            Vector3 camPos = aim - fwd * allowed;
            Vector3 toBody = body - camPos; float l = toBody.magnitude;
            if (l < 1e-3f || !Physics.Raycast(camPos, toBody / l, l - 0.05f, ViewMask, QueryTriggerInteraction.Ignore)) break;
            allowed = Mathf.Max(minDistance * 0.5f, allowed * 0.7f);
        }
        // se rapproche tout de suite, s'éloigne en douceur
        curDist = (allowed < curDist || instant) ? allowed : Mathf.MoveTowards(curDist, allowed, 0.8f * dt);
        lastAim = aim;
        return aim - fwd * curDist;
    }
    Vector3 lastAim;

    void LateUpdate()
    {
        if (!target) return;
        // sensation de vitesse (balancement, sprint) : le champ s'élargit un peu
        var plr = target.GetComponent<Proto25DPlayer>();
        bool swinging = plr && plr.IsGrappling;
        swingBlend = Mathf.MoveTowards(swingBlend, swinging ? 1f : 0f, Time.deltaTime * (swinging ? 3f : 1.5f));
        // pendant le balancement : on suit la hauteur réelle (pas de zone morte) et on recule un peu
        if (swinging) baseY = Mathf.Lerp(baseY, target.position.y, 1 - Mathf.Exp(-6f * Time.deltaTime));
        swingExtra = Mathf.Lerp(swingExtra, swinging ? 0.35f : 0f, 1 - Mathf.Exp(-3f * Time.deltaTime));
        var cam = GetComponent<Camera>(); var trb = target.GetComponent<Rigidbody>();
        if (cam && trb) { if (baseFov <= 0) baseFov = cam.fieldOfView; float k = Mathf.Clamp01((trb.linearVelocity.magnitude - 0.8f) / 1.4f); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + 7f * k, 1 - Mathf.Exp(-4f * Time.deltaTime)); }
        float ty = target.position.y;
        if (ty > baseY + deadZoneY) baseY = ty - deadZoneY;
        if (ty < baseY - deadZoneY * 0.5f) baseY = ty + deadZoneY * 0.5f;
        Vector3 goal = Desired(Time.deltaTime, false);
        // le suivi est amorti, mais le rapprochement anti-murs est immédiat
        Vector3 smoothed = Vector3.SmoothDamp(transform.position, goal, ref vel, smooth);
        Vector3 aim = lastAim;
        float sd = Vector3.Dot(smoothed - aim, -fwd);
        transform.position = sd > curDist + 0.01f ? aim - fwd * curDist : smoothed;
    }
}
