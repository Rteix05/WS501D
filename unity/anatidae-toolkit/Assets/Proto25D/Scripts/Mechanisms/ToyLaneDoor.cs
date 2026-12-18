/*
 Passage de porte SANS COUPURE entre deux couloirs de jeu de profondeurs différentes (chambre Y 0,38 -> couloir
 de l'étage Y 2,15). Le joueur avance vers la porte : le jouet marche jusqu'au seuil puis s'enfonce dans la
 profondeur jusqu'au couloir suivant ; la caméra glisse d'un rail à l'autre (blend Cinemachine) : changement
 de parallaxe, pas de fondu au noir. Sens unique (progression) : sur la borne, « haut » sert déjà à sauter.
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToyLaneDoor : MonoBehaviour
{
    public float doorAlong;                  // abscisse du seuil (axe « right »)
    public float laneA, laneB;               // profondeurs des deux couloirs de jeu (axe « depth »)
    public float floorY;                     // hauteur du sol au seuil
    public float triggerBefore = 0.16f;      // côté A : on s'engage quand on arrive à moins de … du seuil
    public float glideSpeed = 1.3f;          // m/s dans la profondeur
    public string labelA = "LA CHAMBRE", labelB = "LE COULOIR";
    readonly HashSet<Proto25DPlayer> busy = new HashSet<Proto25DPlayer>();

    void FixedUpdate()
    {
        foreach (var p in Proto25DPlayer.All)
        {
            if (busy.Contains(p) || !p.controllable || !p.IsGrounded) continue;
            Vector3 pos = p.transform.position;
            float along = Vector3.Dot(pos, p.right) - doorAlong, d = Vector3.Dot(pos, p.depth);
            float vAlong = Vector3.Dot(p.Velocity, p.right);
            if (Mathf.Abs(d - laneA) < 0.15f && along > -triggerBefore && along < 0.25f && vAlong > 0.05f)
                StartCoroutine(Pass(p, laneB, labelB));
        }
    }

    IEnumerator Pass(Proto25DPlayer p, float toLane, string label)
    {
        busy.Add(p); p.controllable = false;
        var rb = p.GetComponent<Rigidbody>(); rb.isKinematic = true;
        var lockC = rb.constraints; rb.constraints = RigidbodyConstraints.FreezeRotation;   // la profondeur bloquée empêchait le glissement (17/12)
        Vector3 Pt(float lane) { Vector3 q = p.right * doorAlong + p.depth * lane; q.y = floorY + 0.002f; return q; }
        Vector3 start = p.transform.position, sill = Pt(Vector3.Dot(start, p.depth)), end = Pt(toLane);
        // 17/12 : au seuil, le jouet se tourne vers la porte (quart de tour), la traverse, puis se retourne vers
        // le couloir (second quart de tour) avant de repartir
        float towardDoor = Vector3.SignedAngle(p.right, (end - sill).sqrMagnitude > 1e-6f ? (end - sill).normalized : p.depth, Vector3.up);
        int leg = 0;
        foreach (var (a, b, speed) in new[] { (start, sill, Mathf.Max(0.3f, p.runSpeed)), (sill, end, glideSpeed) })
        {
            if (leg++ == 1)
            {
                p.turnYaw = towardDoor; p.animVelocityOverride = Vector3.zero;
                for (float w = 0f; w < 0.18f; w += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();   // le quart de tour se voit
            }
            float len = Vector3.Distance(a, b), t = 0f;
            while (t < 1f && len > 1e-3f)
            {
                t = Mathf.Min(1f, t + speed * Time.fixedDeltaTime / len);
                float e = t * t * (3f - 2f * t);
                Vector3 q = Vector3.Lerp(a, b, e);
                p.animVelocityOverride = (b - a).normalized * speed;
                rb.MovePosition(q); p.transform.position = q;
                yield return new WaitForFixedUpdate();
            }
        }
        p.turnYaw = 0f; p.animVelocityOverride = Vector3.zero;
        for (float w = 0f; w < 0.2f; w += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();       // se retourne vers le couloir
        p.turnYaw = float.NaN;
        p.animVelocityOverride = null;
        rb.constraints = lockC; rb.isKinematic = false;
        p.TeleportTo(end, true);                 // point de reprise + contrainte de profondeur sur le nouveau couloir
        p.controllable = true;
        busy.Remove(p);
        if (!ToyRoomTransition.Playing) ToyPartyManager.Notify(label);   // la cinématique de passage affiche déjà le nom
    }
}
