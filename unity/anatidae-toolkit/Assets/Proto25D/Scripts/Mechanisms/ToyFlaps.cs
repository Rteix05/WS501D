/*
 Rabats d'un carton : le carton SE FERME quand le jouet passe dessus (les rabats se couchent à plat sur le dessus,
 sans s'enfoncer dans la boîte) et se rouvre dès qu'il saute ou qu'il part. Les rabats pivotent autour du bord du carton.
 Le bloc de collision ne bouge pas : seul le visuel bouge.
*/
using UnityEngine;

public class ToyFlaps : MonoBehaviour
{
    public Transform[] flaps = new Transform[0];
    public Vector3[] hinges = new Vector3[0];   // un point de charnière (monde) par rabat
    public Vector3 axis = Vector3.forward;      // axe de la charnière : le sens de la profondeur du couloir
    public float foldAngle = 55f;               // degrés pour passer de l'inclinaison de départ (35° par rapport à la verticale) à plat (90°)
    public float stiffness = 260f, damping = 34f;   // ressort amorti sans rebond : le rabat se pose à plat, jamais en dessous
    public float grace = 0.08f;                 // délai avant de se redresser (évite le clignotement quand on frotte le sol)

    float[] sign; float cur, vel, lastContact = -10f; Rigidbody body;

    void Awake()
    {
        sign = new float[flaps.Length];
        for (int i = 0; i < flaps.Length; i++)
        {
            sign[i] = 1f;
            var r = flaps[i] ? flaps[i].GetComponentInChildren<Renderer>() : null;
            if (!r) continue;
            Vector3 v = r.bounds.center - hinges[i];
            // le bon sens est celui qui fait descendre le bout du rabat vers l'intérieur : il se couche sur le dessus du carton
            sign[i] = (Quaternion.AngleAxis(10f, axis) * v).y < v.y ? 1f : -1f;
        }
        body = GetComponent<Rigidbody>(); if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
    }

    void OnCollisionStay(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) lastContact = Time.time; }
    void OnCollisionEnter(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) lastContact = Time.time; }

    void Update()
    {
        float target = Time.time - lastContact < grace ? foldAngle : 0f;
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        vel += (stiffness * (target - cur) - damping * vel) * dt;
        float next = Mathf.Clamp(cur + vel * dt, 0f, foldAngle);   // jamais au-delà de « à plat » ni de l'état ouvert
        float d = next - cur; cur = next;
        if (Mathf.Abs(d) < 1e-5f) return;
        for (int i = 0; i < flaps.Length; i++) if (flaps[i]) flaps[i].RotateAround(hinges[i], axis, sign[i] * d);
    }
}
