/*
 Lanceur (grille-pain) : poser le pied dessus déclenche un « POP » après un court instant ; le jouet est projeté
 vers un point d'atterrissage (calculé avec la gravité ACTUELLE du perso, donc toujours juste après un réglage).
 17/12/2026 (Adam, pour Rahman) :
   • le sursaut visuel se fait autour du CENTRE de l'objet : les maillages de la map ont leur pivot à l'origine du monde,
     et le sursaut faisait bondir tout un mur (grille-pain → N3_Mur_Fond, vélo → JD_Ciel, choisis par erreur par le builder) ;
   • popGroup : tous les objets dont le nom commence par ce préfixe sursautent ensemble (ex. JD_Velo_Roue_Avant) ;
   • panne aléatoire (failChance) : la roue avant du vélo crève parfois — petit saut mou sur place, la roue s'écrase et tremble.
*/
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyLauncher : MonoBehaviour
{
    public Vector3 target;                   // point d'atterrissage (monde)
    public float apexAbove = 0.45f;          // hauteur du sommet au-dessus du lanceur
    public float delay = 0.15f;
    public Transform popVisual;              // le grille-pain qui sursaute
    public string popGroup = "";             // préfixe de nom : toutes ces pièces sursautent ensemble (prioritaire sur popVisual)
    [Header("Panne aléatoire (optionnel)")]
    [Range(0f, 1f)] public float failChance = 0f;   // probabilité qu'un appui ne lance pas (roue crevée)
    public float failHop = 0.07f;                   // hauteur du petit saut mou
    public string failLabel = "Pfff… crevé !";
    Proto25DPlayer standing; float t; float pop, crevaison;
    Transform[] parts = new Transform[0]; Vector3[] basePos, baseScale; Vector3 center;

    void Awake()
    {
        var list = new System.Collections.Generic.List<Transform>();
        if (!string.IsNullOrEmpty(popGroup))
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.name.StartsWith(popGroup)) list.Add(r.transform);
        if (list.Count == 0 && popVisual)
        {
            var r = popVisual.GetComponent<Renderer>();
            if (!r || r.bounds.size.magnitude < 1.2f) list.Add(popVisual);       // un mur ou le ciel : mauvais choix du builder, on l'ignore
        }
        parts = list.ToArray(); basePos = new Vector3[parts.Length]; baseScale = new Vector3[parts.Length];
        Bounds b = default; bool any = false;
        for (int i = 0; i < parts.Length; i++)
        {
            basePos[i] = parts[i].position; baseScale[i] = parts[i].localScale;
            var r = parts[i].GetComponent<Renderer>(); if (!r) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        center = any ? new Vector3(b.center.x, b.min.y, b.center.z) : transform.position;
    }

    void OnTriggerStay(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>();
        if (!p || !p.IsGrounded || !p.controllable) return;
        if (standing != p) { standing = p; t = 0f; }
        t += Time.fixedDeltaTime;
        if (t < delay) return;
        if (failChance > 0f && Random.value < failChance)
        {
            // panne : petit saut mou sur place, pas de lancer ; on peut réessayer en reposant le pied
            p.Launch(Vector3.up * Mathf.Sqrt(2f * p.gravity * failHop) + p.right * (Vector3.Dot(target - p.transform.position, p.right) > 0f ? 0.25f : -0.25f));
            standing = null; crevaison = 1f;
            ToyPartyManager.Notify(failLabel);
            return;
        }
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
        if (parts.Length == 0 || (pop <= 0f && crevaison <= 0f)) return;
        pop = Mathf.Max(0f, pop - Time.deltaTime * 3f);
        crevaison = Mathf.Max(0f, crevaison - Time.deltaTime * 1.2f);
        // sursaut (POP) : grossit un instant ; panne : s'écrase vers le sol et tremble
        float sp = 1f + 0.15f * Mathf.Sin(pop * Mathf.PI);
        float sq = crevaison > 0f ? 1f - 0.18f * Mathf.Sin(Mathf.Min(1f, crevaison * 1.5f) * Mathf.PI * 0.5f) : 1f;
        Vector3 k = new Vector3(sp * (2f - sq), sp * sq, sp * (2f - sq));
        Vector3 shake = crevaison > 0f ? new Vector3(Mathf.Sin(Time.time * 60f), 0f, 0f) * 0.004f * crevaison : Vector3.zero;
        Vector3 floor = center;                                   // pivot : bas des pièces (la roue s'écrase sur le sol)
        for (int i = 0; i < parts.Length; i++)
        {
            if (!parts[i]) continue;
            parts[i].localScale = Vector3.Scale(baseScale[i], k);
            Vector3 d = basePos[i] - floor;                                   // mise à l'échelle autour du centre des pièces
            parts[i].position = floor + Vector3.Scale(d, k) + shake;
        }
    }
}
