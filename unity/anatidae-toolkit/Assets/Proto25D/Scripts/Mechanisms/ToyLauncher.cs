/*
 Lanceur (grille-pain) : poser le pied dessus déclenche un « POP » après un court instant ; le jouet est projeté
 vers un point d'atterrissage (calculé avec la gravité ACTUELLE du perso, donc toujours juste après un réglage).
*/
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyLauncher : MonoBehaviour
{
    public Vector3 target;                   // point d'atterrissage (monde)
    public float apexAbove = 0.45f;          // hauteur du sommet au-dessus du lanceur
    public float delay = 0.15f;
    public Transform popVisual;              // le grille-pain qui sursaute
    Proto25DPlayer standing; float t; float pop;

    void OnTriggerStay(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>();
        if (!p || !p.IsGrounded || !p.controllable) return;
        if (standing != p) { standing = p; t = 0f; }
        t += Time.fixedDeltaTime;
        if (t < delay) return;
        float g = p.gravity, gf = p.gravity * p.fallMultiplier;
        Vector3 from = p.transform.position;
        float vy = Mathf.Sqrt(2f * g * apexAbove);
        float tUp = vy / g, fall = apexAbove + (from.y - target.y);
        float tDown = Mathf.Sqrt(2f * Mathf.Max(0.01f, fall) / gf);
        Vector3 flat = Vector3.ProjectOnPlane(target - from, Vector3.up);
        flat -= p.depth * Vector3.Dot(flat, p.depth);           // on reste dans le couloir de jeu
        p.Launch(flat / (tUp + tDown) + Vector3.up * vy);
        standing = null; pop = 1f;
        ToyPartyManager.Notify("POP !");
    }
    void OnTriggerExit(Collider other) { if (other.GetComponentInParent<Proto25DPlayer>() == standing) standing = null; }

    void Update()
    {
        if (!popVisual || pop <= 0f) return;
        pop = Mathf.Max(0f, pop - Time.deltaTime * 3f);
        popVisual.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(pop * Mathf.PI));
    }
}
