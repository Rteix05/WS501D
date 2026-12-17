/*
 ToyDepthAlign — aligne visuellement le jouet au milieu de la surface sur laquelle il se tient (11/12/2026).

 La physique reste sur le couloir de jeu (profondeur fixe, ex. Y = 2,15 dans la maison) : les collisions de la map y
 sont calées. Mais beaucoup d'étagères sont DERRIÈRE ce couloir (2,17 → 2,52) : le jouet semblait courir sur le rebord.
 Ce composant décale seulement le MODÈLE (le « pivot » du jouet, via un nœud intermédiaire) en profondeur :
   • au sol, on lit la vraie profondeur du meuble visible sous les pieds (étagère, plateau, rebord) ;
   • si elle est étroite (moins que « portée de sonde »), le modèle va en son milieu ;
   • si elle est large (sol d'une pièce, table), il reste sur le couloir.
 En l'air, le décalage est gardé (pas de saut visuel), puis recalé à l'atterrissage.
 Ajouté automatiquement par Proto25DPlayer.
*/
using UnityEngine;

[DefaultExecutionOrder(150)]
public class ToyDepthAlign : MonoBehaviour
{
    [Tooltip("Aligner le modèle au milieu des étagères / plateformes. 17/12/2026 : désactivé, il se trompait de meuble et décalait le jouet jusqu'à 25 cm du couloir (dessiné contre le mur ou dans le vide alors que la physique restait sur le couloir)")] public bool actif = false;
    [Tooltip("Décalage maximal en profondeur (m)")] public float decalageMax = 0.25f;
    [Tooltip("Profondeur au-delà de laquelle la surface est un sol (m) : on ne décale pas")] public float porteeSonde = 0.45f;
    [Tooltip("Lissage du décalage (s)")] public float lissage = 0.12f;
    [Tooltip("Intervalle entre deux sondages (s)")] public float intervalle = 0.08f;

    Proto25DPlayer p; Transform node; float offset, target, vel, t;

    void Start()
    {
        p = GetComponent<Proto25DPlayer>();
        if (!p || !p.pivot) { enabled = false; return; }
        node = new GameObject("Alignement_Profondeur").transform;
        node.SetParent(p.pivot.parent, false);
        p.pivot.SetParent(node, false);
    }

    void LateUpdate()
    {
        if (!node) return;
        if (!actif) target = 0f;
        else if (p.IsGrounded && (t -= Time.deltaTime) <= 0f) { t = intervalle; target = Probe(); }
        offset = Mathf.SmoothDamp(offset, target, ref vel, lissage);
        node.position = transform.position + p.depth * offset;
    }

    /// Décalage vers le milieu de la surface sous le jouet (0 si c'est un sol ou une surface large).
    float Probe()
    {
        Vector3 feet = transform.position;
        if (!Physics.Raycast(feet + Vector3.up * 0.05f, Vector3.down, out var h, 0.12f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) return target;
        if (!cache.TryGetValue(h.collider, out var range)) cache[h.collider] = range = DepthRange(h.collider);
        if (range.y - range.x > porteeSonde) return 0f;                        // sol, grande table : on reste sur le couloir
        float lane = Vector3.Dot(feet, p.depth);
        return Mathf.Clamp((range.x + range.y) * 0.5f - lane, -decalageMax, decalageMax);
    }
    readonly System.Collections.Generic.Dictionary<Collider, Vector2> cache = new System.Collections.Generic.Dictionary<Collider, Vector2>();
    static MeshRenderer[] decor;
    /// Profondeur réelle de la surface : le meuble VISIBLE dont le dessus est à la hauteur du collider et qui couvre
    /// le mieux sa longueur (les collisions de jeu sont des boîtes de 30 cm centrées sur le couloir, sans vraie profondeur).
    Vector2 DepthRange(Collider c)
    {
        Bounds b = c.bounds;
        float top = b.max.y, lane = Vector3.Dot(transform.position, p.depth);
        float a0 = Mathf.Min(Vector3.Dot(b.min, p.right), Vector3.Dot(b.max, p.right)), a1 = Mathf.Max(Vector3.Dot(b.min, p.right), Vector3.Dot(b.max, p.right));
        if (decor == null) decor = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        float best = 0f; Vector2 res = new Vector2(Vector3.Dot(b.min, p.depth), Vector3.Dot(b.max, p.depth));
        foreach (var r in decor)
        {
            if (!r || !r.enabled) continue;
            var rb = r.bounds;
            if (Mathf.Abs(rb.max.y - top) > 0.025f) continue;
            float r0 = Mathf.Min(Vector3.Dot(rb.min, p.right), Vector3.Dot(rb.max, p.right)), r1 = Mathf.Max(Vector3.Dot(rb.min, p.right), Vector3.Dot(rb.max, p.right));
            float ov = Mathf.Min(a1, r1) - Mathf.Max(a0, r0);
            if (ov < 0.5f * (a1 - a0)) continue;
            float d0 = Mathf.Min(Vector3.Dot(rb.min, p.depth), Vector3.Dot(rb.max, p.depth)), d1 = Mathf.Max(Vector3.Dot(rb.min, p.depth), Vector3.Dot(rb.max, p.depth));
            if (d1 < lane - 0.05f || d0 > lane + 0.6f) continue;      // doit croiser le couloir de jeu
            if (ov > best) { best = ov; res = new Vector2(d0, d1); }
        }
        return res;
    }
}
