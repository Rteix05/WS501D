/*
 Plateforme instable (coussins du canapé) : elle s'enfonce et tangue sous le jouet, puis remonte quand il part.
 La collision (corps cinématique) et les coussins du décor bougent ensemble.
*/
using UnityEngine;

public class ToyUnstable : MonoBehaviour
{
    public float sink = 0.07f;               // enfoncement max (m)
    public float sinkTime = 0.45f;
    public float wobble = 0.012f;
    public Transform[] visuals = new Transform[0];
    Vector3 basePos; Vector3[] visBase; float k; bool occupied; Rigidbody body;

    void Awake()
    {
        basePos = transform.position;
        visBase = new Vector3[visuals.Length]; for (int i = 0; i < visuals.Length; i++) if (visuals[i]) visBase[i] = visuals[i].position;
        body = GetComponent<Rigidbody>(); if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate;
    }
    void OnCollisionStay(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) occupied = true; }

    void FixedUpdate()
    {
        k = Mathf.MoveTowards(k, occupied ? 1f : 0f, Time.fixedDeltaTime / sinkTime);
        occupied = false;
        float w = k > 0.01f ? Mathf.Sin(Time.time * 9f) * wobble * k : 0f;
        Vector3 off = Vector3.down * (sink * k * k * (3f - 2f * k)) + Vector3.up * w;
        body.MovePosition(basePos + off);
        for (int i = 0; i < visuals.Length; i++) if (visuals[i]) visuals[i].position = visBase[i] + off;
    }
}
