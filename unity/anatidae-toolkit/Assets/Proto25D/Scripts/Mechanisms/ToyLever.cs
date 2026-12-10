/*
 Levier (poignée de porte, cuillère du tiroir, loquet de la barrière) : le jouet saute dessus et s'y suspend
 un instant -> la poignée s'abaisse et ce qui y est relié s'ouvre (ToyOpenable). Une seule fois.
*/
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ToyLever : MonoBehaviour
{
    public ToyOpenable[] targets = new ToyOpenable[0];
    public Transform handle;                 // visuel qui s'abaisse
    public string label = "Levier";
    public bool Used { get; private set; }
    float anim;

    void Reset() { var c = GetComponent<SphereCollider>(); c.isTrigger = true; c.radius = 0.08f; }
    [Tooltip("04/12/2026 : zone d'accroche généreuse (on attrape la poignée en tombant à côté)")] public float minRadius = 0.13f;
    void Awake() { var c = GetComponent<SphereCollider>(); if (c && c.radius < minRadius) c.radius = minRadius; }

    void OnTriggerEnter(Collider other)
    {
        if (Used) return;
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        Used = true;
        foreach (var t in targets) if (t) t.Open();
        var rb = p.GetComponent<Rigidbody>();                   // petite traction vers le bas (on tire la poignée)
        if (rb && rb.linearVelocity.y > -0.2f) rb.linearVelocity = new Vector3(rb.linearVelocity.x, -0.2f, rb.linearVelocity.z);
        ToyPartyManager.Notify("CLAC ! " + label);
    }

    void Update()
    {
        if (!Used || !handle || anim >= 1f) return;
        anim = Mathf.Min(1f, anim + Time.deltaTime * 4f);
        handle.localRotation = Quaternion.Euler(0, 0, -35f * Mathf.Sin(anim * Mathf.PI * 0.5f));
    }
}
