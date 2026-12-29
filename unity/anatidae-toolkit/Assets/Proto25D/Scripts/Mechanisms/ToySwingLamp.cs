/*
 Lampe suspendue qui se balance quand on s'y accroche au grappin (18/12/2026, lanterne G2 du couloir du bas).
 Pendule amorti autour du point d'attache au plafond (la rosace ne bouge pas) :
   - accroché : la corde tire la lampe vers le jouet (elle penche de son côté et suit son balancement, avec retard) ;
   - lâché : la lampe continue sur son élan, puis se calme.
 Le point de grappin et la lumière de la lampe suivent le balancement : la corde reste attachée à l'ampoule.
 Les collisions de la lampe (dessus praticable, abat-jour) ne bougent pas : l'écart reste petit et la lampe se calme vite.
*/
using UnityEngine;

public class ToySwingLamp : MonoBehaviour
{
    [Tooltip("Point d'attache au plafond (monde) : axe du balancement")] public Vector3 pivot;
    [Tooltip("Axe de rotation (monde) : la profondeur du couloir")] public Vector3 axis = Vector3.forward;
    [Tooltip("Pièces qui se balancent (lampe, chaîne, ampoule…)")] public Transform[] visuals = new Transform[0];
    [Tooltip("Point de grappin accroché à la lampe (il suit le balancement)")] public Transform grapplePoint;
    [Tooltip("Lumière de la lampe, cherchée par son nom au lancement (scène Lumières)")] public string lightName = "";

    [Header("Pendule")]
    [Tooltip("Longueur du pendule (m) : du plafond à l'abat-jour")] public float length = 1.0f;
    [Tooltip("Amortissement (1/s) : plus grand = se calme plus vite")] public float damping = 0.9f;
    [Tooltip("Angle maximal (°)")] public float maxAngle = 22f;
    [Tooltip("Accroché : part de l'angle de la corde que prend la lampe (0 = ne bouge pas, 1 = s'aligne sur la corde)")] [Range(0f, 1f)] public float entrainement = 0.45f;
    [Tooltip("Accroché : raideur du rappel vers cet angle (1/s²)")] public float raideurCorde = 18f;
    [Tooltip("À l'accroche, coup donné à la lampe (°/s par m/s de vitesse du jouet)")] public float coupAccroche = 18f;

    float angle, vel;                       // degrés, degrés/s
    Vector3[] basePos; Quaternion[] baseRot; Vector3 gBase, lBase; Transform lightT; bool wasHeld;

    void Start()
    {
        basePos = new Vector3[visuals.Length]; baseRot = new Quaternion[visuals.Length];
        for (int i = 0; i < visuals.Length; i++) if (visuals[i]) { basePos[i] = visuals[i].position; baseRot[i] = visuals[i].rotation; }
        if (grapplePoint) gBase = grapplePoint.position;
        if (!string.IsNullOrEmpty(lightName)) { var l = GameObject.Find(lightName); if (l) { lightT = l.transform; lBase = lightT.position; } }
        axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.forward;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        if (dt <= 0f) return;
        Proto25DPlayer holder = null;
        if (grapplePoint) foreach (var p in Proto25DPlayer.All) if (p && p.IsGrappling && p.Anchor == grapplePoint) { holder = p; break; }

        float g = 9.81f / Mathf.Max(0.2f, length);                    // ω0² du pendule (rad/s²) -> appliqué en degrés
        float acc = -g * Mathf.Sin(angle * Mathf.Deg2Rad) * Mathf.Rad2Deg - damping * vel;
        if (holder)
        {
            // angle de la corde vu du point d'attache : la lampe penche vers le jouet qui tire dessus
            Vector3 a = grapplePoint.position, t = holder.transform.position + Vector3.up * 0.08f, d = t - a;
            Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;          // horizontal, dans le plan du balancement
            float ropeDeg = Mathf.Atan2(Vector3.Dot(d, side), Mathf.Max(0.05f, -d.y)) * Mathf.Rad2Deg;
            float target = Mathf.Clamp(ropeDeg * entrainement, -maxAngle, maxAngle);
            // rotation autour de « axis » : un angle positif fait partir le bas de la lampe vers… (signe mesuré)
            target *= SideSign(side);
            acc += raideurCorde * (target - angle);
            if (!wasHeld) vel += Vector3.Dot(holder.Velocity, side) * coupAccroche * SideSign(side);   // le choc de l'accroche
        }
        wasHeld = holder;
        vel += acc * dt;
        angle = Mathf.Clamp(angle + vel * dt, -maxAngle, maxAngle);
        if (Mathf.Abs(angle) >= maxAngle - 1e-3f && Mathf.Sign(vel) == Mathf.Sign(angle)) vel *= -0.3f;   // petite butée
        Apply();
    }

    // signe tel qu'un angle positif déplace le bas du pendule dans le sens « side »
    float SideSign(Vector3 side) => Vector3.Dot(Quaternion.AngleAxis(10f, axis) * Vector3.down, side) > 0f ? 1f : -1f;

    void Apply()
    {
        var q = Quaternion.AngleAxis(angle, axis);
        for (int i = 0; i < visuals.Length; i++) if (visuals[i]) { visuals[i].position = pivot + q * (basePos[i] - pivot); visuals[i].rotation = q * baseRot[i]; }
        if (grapplePoint) grapplePoint.position = pivot + q * (gBase - pivot);
        if (lightT) lightT.position = pivot + q * (lBase - pivot);
    }

    /// Angle actuel (°), pour les tests.
    public float Angle => angle;
}
