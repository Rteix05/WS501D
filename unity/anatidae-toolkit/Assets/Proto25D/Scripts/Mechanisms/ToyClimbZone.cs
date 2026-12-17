/*
 Zone de grimpe (treillis de rosiers du jardin, « grimper les fleurs ») : le jouet s'accroche au mur et monte comme on grimpe,
 sans sauter de plateforme en plateforme.
   • dans la zone, « haut » (W / flèche haut / manette) maintenu = on s'accroche et on monte ; « bas » = on descend ;
   • la gravité est coupée tant qu'on est accroché, on peut se décaler un peu de côté (dans la zone) ;
   • saut (sans « haut » maintenu) = on se décroche en sautant ; toucher le sol en descendant = on lâche ;
   • tout en haut, avec « haut » maintenu : le jouet se hisse sur le rebord (exitTarget).
 Le crochet est dans Proto25DPlayer.FixedUpdate (une ligne : climbZone.Drive). Zone posée par Proto25DReworkBuilder (données « grimpes »).
*/
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyClimbZone : MonoBehaviour
{
    public float climbSpeed = 0.55f;          // m/s vers le haut / le bas
    public float sideSpeed = 0.30f;           // décalage latéral sur le mur
    public float mantleTime = 0.35f;          // durée du rétablissement sur le rebord
    public float topMargin = 0.06f;           // on se hisse quand les pieds atteignent (haut de la zone − marge)
    public Vector3 exitTarget;                // point du rebord où l'on se hisse (monde)
    public string label = "Treillis";

    BoxCollider box;
    float mantleT = -1f; Vector3 mantleFrom;
    float blockUntil;                         // après un rétablissement ou un décrochage : pas de ré-accroche immédiate
    void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerStay(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>();
        if (!p || p.climbZone == this || Time.time < blockUntil || !p.WantsUp || p.IsGrappling) return;
        p.climbZone = this;                                                  // on s'accroche
    }

    void OnTriggerExit(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>();
        if (p && p.climbZone == this && mantleT < 0f) p.climbZone = null;
    }

    /// Appelé par Proto25DPlayer.FixedUpdate tant que la zone est active. Vrai = le joueur est pris en charge ce pas.
    public bool Drive(Proto25DPlayer p, Rigidbody rb, float x, bool up, bool down, bool jump, float dt)
    {
        Bounds b = box.bounds;
        Vector3 pos = rb.position;
        // rétablissement en haut : le jouet se hisse sur le rebord (déplacement guidé vers exitTarget)
        if (mantleT >= 0f)
        {
            mantleT += dt; float k = Mathf.Clamp01(mantleT / mantleTime);
            rb.position = Vector3.Lerp(mantleFrom, exitTarget, k * k * (3f - 2f * k)); rb.linearVelocity = Vector3.zero;
            if (k < 1f) return true;
            mantleT = -1f; p.climbZone = null; blockUntil = Time.time + 0.7f; return false;
        }
        // se décroche en sautant (sans « haut » : W sert à la fois de saut et de montée au clavier)
        if (jump && !up)
        {
            rb.linearVelocity = p.right * (x * 1.2f) + Vector3.up * p.jumpHeight * 3.2f;
            p.climbZone = null; blockUntil = Time.time + 0.5f; return false;
        }
        // en bas : on lâche au contact du sol
        if (down && p.IsGrounded) { p.climbZone = null; return false; }
        if (up && pos.y >= b.max.y - topMargin) { mantleT = 0f; mantleFrom = pos; rb.linearVelocity = Vector3.zero; return true; }
        float vy = up ? climbSpeed : down ? -climbSpeed : 0f;
        // décalage latéral borné à la zone
        float vx = x * sideSpeed;
        float u = Vector3.Dot(pos - b.center, p.right), half = Mathf.Abs(Vector3.Dot(b.extents, p.right));
        if ((u > half - 0.04f && vx > 0f) || (u < -half + 0.04f && vx < 0f)) vx = 0f;
        rb.linearVelocity = p.right * vx + Vector3.up * vy;
        return true;
    }
}
