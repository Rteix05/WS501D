/*
 Zones du décor qui agissent sur le jouet (volume déclencheur) :
   • Danger (plaques chaudes, braises, chat endormi, aspirateur) : -1 PV, le fil ramène au dernier sol sûr ;
   • Piège (fond de l'évier savonneux) : on avance au ralenti tant qu'on y est.
 Option « patrouille » : la zone fait des allers-retours (aspirateur-robot du couloir).
*/
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyHazard : MonoBehaviour
{
    public enum Kind { Danger, Trap }
    public Kind kind = Kind.Danger;
    public string label = "Danger";
    [Header("Piège")] public float trapSpeedMul = 0.5f;
    [Header("Patrouille (optionnel)")]
    public bool patrol; public Vector3 patrolA, patrolB; public float patrolSpeed = 0.3f;
    float u; int dir = 1;
    public void Init(Kind k, string l) { kind = k; label = l; }

    void OnTriggerEnter(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        if (kind == Kind.Trap) { p.speedMul = trapSpeedMul; return; }
        p.dangerContacts++;
        ToyPartyManager.HurtByDanger(p, label);
    }
    void OnTriggerExit(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        if (kind == Kind.Trap) p.speedMul = 1f; else p.dangerContacts = Mathf.Max(0, p.dangerContacts - 1);
    }

    void FixedUpdate()
    {
        if (!patrol) return;
        float len = Mathf.Max(0.01f, Vector3.Distance(patrolA, patrolB));
        u += dir * patrolSpeed * Time.fixedDeltaTime / len;
        if (u >= 1f) { u = 1f; dir = -1; } else if (u <= 0f) { u = 0f; dir = 1; }
        var pos = Vector3.Lerp(patrolA, patrolB, u);
        var rb = GetComponent<Rigidbody>(); if (rb) rb.MovePosition(pos); else transform.position = pos;
        transform.rotation = Quaternion.LookRotation((patrolB - patrolA).normalized * dir, Vector3.up);
    }
}
