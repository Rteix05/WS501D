/*
 Rabats d'un carton : ils se plient vers l'extérieur quand le jouet atterrit sur le carton, et se redressent
 (avec un petit rebond) dès qu'il saute ou qu'il part. Les rabats du décor pivotent autour du bord du carton.
 Le bloc de collision ne bouge pas : seul le visuel se plie.
*/
using UnityEngine;

public class ToyFlaps : MonoBehaviour
{
    public Transform[] flaps = new Transform[0];
    public Vector3[] hinges = new Vector3[0];   // un point de charnière (monde) par rabat
    public Vector3 axis = Vector3.forward;      // axe de la charnière : le sens de la profondeur du couloir
    public float foldAngle = 70f;               // degrés de pliage en plus de l'inclinaison de départ
    public float stiffness = 260f, damping = 16f;   // ressort : plie vite, se redresse avec un léger rebond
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
            // le bon sens est celui qui fait descendre le bout du rabat (il se couche vers l'extérieur)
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
        float next = Mathf.Clamp(cur + vel * dt, -12f, foldAngle + 8f);   // le rebond reste petit
        float d = next - cur; cur = next;
        if (Mathf.Abs(d) < 1e-5f) return;
        for (int i = 0; i < flaps.Length; i++) if (flaps[i]) flaps[i].RotateAround(hinges[i], axis, sign[i] * d);
    }
}
