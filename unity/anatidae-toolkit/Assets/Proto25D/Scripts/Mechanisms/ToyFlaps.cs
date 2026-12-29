/*
 Rabats d'un carton : le carton SE FERME quand le jouet passe dessus (les rabats se couchent à plat sur le dessus,
 sans s'enfoncer dans la boîte) et se rouvre dès qu'il saute ou qu'il part. Les rabats pivotent autour du bord du carton.
 Le bloc de collision ne bouge pas : seul le visuel bouge.
 18/12/2026 : l'angle « fermé » de chaque rabat est calculé au démarrage (l'angle où il est à plat). Avec un foldAngle
 trop grand (70° dans la scène Niveau, à plat = 55°), les rabats fermés s'enfonçaient de 6 cm sous le dessus de la
 collision et les jouets semblaient léviter au-dessus du carton.
*/
using UnityEngine;

public class ToyFlaps : MonoBehaviour
{
    public Transform[] flaps = new Transform[0];
    public Vector3[] hinges = new Vector3[0];   // un point de charnière (monde) par rabat
    public Vector3 axis = Vector3.forward;      // axe de la charnière : le sens de la profondeur du couloir
    public float foldAngle = 55f;               // degrés max pour passer de l'inclinaison de départ à plat (l'angle exact « à plat » est recalculé)
    public float stiffness = 260f, damping = 34f;   // ressort amorti sans rebond : le rabat se pose à plat, jamais en dessous
    public float grace = 0.08f;                 // délai avant de se redresser (évite le clignotement quand on frotte le sol)

    float[] sign, flat; float cur, vel, lastContact = -10f; Rigidbody body;   // cur : 0 ouvert .. 1 fermé (à plat)

    void Awake()
    {
        sign = new float[flaps.Length]; flat = new float[flaps.Length];
        for (int i = 0; i < flaps.Length; i++)
        {
            sign[i] = 1f; flat[i] = foldAngle;
            var r = flaps[i] ? flaps[i].GetComponentInChildren<Renderer>() : null;
            if (!r) continue;
            Vector3 v = r.bounds.center - hinges[i];
            // le bon sens est celui qui fait descendre le bout du rabat vers l'intérieur : il se couche sur le dessus du carton
            sign[i] = (Quaternion.AngleAxis(10f, axis) * v).y < v.y ? 1f : -1f;
            flat[i] = AngleAPlat(flaps[i], r, hinges[i], sign[i]);
        }
        body = GetComponent<Rigidbody>(); if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
    }

    /// Angle (degrés) où le rabat est à plat : celui où sa boîte englobante est la moins haute. Le rabat est remis en place.
    float AngleAPlat(Transform t, Renderer r, Vector3 hinge, float sg)
    {
        Vector3 p0 = t.position; Quaternion q0 = t.rotation; float best = foldAngle, bh = float.MaxValue;
        for (float a = 0f; a <= 120f; a += 0.5f)
        {
            t.SetPositionAndRotation(p0, q0); t.RotateAround(hinge, axis, sg * a);
            float h = r.bounds.size.y; if (h < bh - 1e-5f) { bh = h; best = a; }
        }
        t.SetPositionAndRotation(p0, q0);
        return best;
    }

    void OnCollisionStay(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) lastContact = Time.time; }
    void OnCollisionEnter(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) lastContact = Time.time; }

    void Update()
    {
        float target = Time.time - lastContact < grace ? 1f : 0f;
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        vel += (stiffness * (target - cur) - damping * vel) * dt;
        float next = Mathf.Clamp01(cur + vel * dt);                  // jamais au-delà de « à plat » ni de l'état ouvert
        float d = next - cur; cur = next;
        if (Mathf.Abs(d) < 1e-6f) return;
        for (int i = 0; i < flaps.Length; i++) if (flaps[i]) flaps[i].RotateAround(hinges[i], axis, sign[i] * d * flat[i]);
    }
}
