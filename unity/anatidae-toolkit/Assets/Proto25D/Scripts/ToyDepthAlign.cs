/*
 ToyDepthAlign — aligne visuellement le jouet au milieu de la surface sur laquelle il se tient (11/12/2026).

 La physique reste sur le couloir de jeu (profondeur fixe, ex. Y = 2,15 dans la maison) : les collisions de la map y
 sont calées. Mais beaucoup d'étagères sont DERRIÈRE ce couloir (2,17 → 2,52) : le jouet semblait courir sur le rebord.
 Ce composant décale seulement le MODÈLE (le « pivot » du jouet, via un nœud intermédiaire) en profondeur :
   • au sol, on sonde tous les 2 cm en profondeur les collisions exactes du décor visible (calque caméra) :
     la bande de surface à hauteur des pieds donne la vraie profondeur du meuble (étagère, plateau, rebord) ;
   • si elle est étroite (moins que « portée de sonde »), le modèle va en son milieu ;
   • si elle est large (sol d'une pièce, table), il reste sur le couloir ;
   • s'il n'y a rien de visible sous les pieds, il reste sur le couloir.
 En l'air, le décalage est gardé (pas de saut visuel), puis recalé à l'atterrissage.
 Ajouté automatiquement par Proto25DPlayer.
*/
using UnityEngine;

[DefaultExecutionOrder(150)]
public class ToyDepthAlign : MonoBehaviour
{
    [Tooltip("Aligner le modèle au milieu des étagères / plateformes (17/12/2026 : sonde réécrite sur les collisions exactes du décor visible ; l'ancienne se trompait de meuble)")] public bool actif = true;
    [Tooltip("Décalage maximal vers le fond (m)")] public float decalageMax = 0.35f;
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

    /// Décalage vers le milieu de la surface VISIBLE sous les pieds (17/12/2026, réécrit).
    /// On sonde tous les 2 cm en profondeur, à la position du jouet, les collisions exactes du décor visible
    /// (calque caméra, MeshCollider des meubles) : une surface compte si son dessus est à hauteur des pieds.
    /// - sol ou grand meuble sous le couloir (plus large que « portée de sonde ») : pas de décalage ;
    /// - étagère étroite, ou surface visible à côté du couloir : le modèle va au milieu de la bande qui porte le jouet.
    float Probe()
    {
        ToyCameraColliders.EnsureBuilt();
        Vector3 feet = transform.position;
        const float pas = 0.02f, d0 = -0.12f;
        int n = Mathf.RoundToInt((decalageMax + 0.12f - d0) / pas) + 1;
        if (ok == null || ok.Length != n) ok = new bool[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 o = feet + p.depth * (d0 + i * pas) + Vector3.up * 0.05f;
            ok[i] = Visible(o, feet.y);
        }
        int zero = Mathf.RoundToInt(-d0 / pas);
        // bande porteuse : celle qui contient le couloir, sinon la plus proche
        int best = -1, bestDist = int.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (!ok[i]) continue;
            int j = i; while (j + 1 < n && ok[j + 1]) j++;
            int dist = zero < i ? i - zero : zero > j ? zero - j : 0;
            if (dist < bestDist) { bestDist = dist; best = i * 1000 + j; }
            i = j;
        }
        if (best < 0) return 0f;                                       // rien de visible sous les pieds : on reste sur le couloir
        int a = best / 1000, b = best % 1000;
        float lo = d0 + a * pas, hi = d0 + b * pas;
        bool bordA = a == 0, bordB = b == n - 1;                       // bande qui continue au-delà de la sonde : c'est large
        if (hi - lo >= porteeSonde || (bordA && bordB)) return 0f;     // sol, table : pas de décalage
        if (bestDist == 0 && (bordA || bordB)) return 0f;              // le couloir est sur une grande surface qui déborde
        float mid = (lo + hi) * 0.5f;
        if (bordB) mid = Mathf.Max(0f, lo + 0.06f);                    // surface large vers le fond : juste rentrer du bord
        if (bordA) mid = Mathf.Min(0f, hi - 0.06f);
        return Mathf.Clamp(mid, -0.12f, decalageMax);
    }
    bool[] ok;
    readonly RaycastHit[] hits = new RaycastHit[8];
    /// Une surface VISIBLE (collision qui porte un objet affiché : décor du calque caméra, ou meuble avec sa propre collision)
    /// dont le dessus est à hauteur des pieds. Les collisions de jeu invisibles (Col_…) ne comptent pas.
    public bool Visible(Vector3 from, float feetY)
    {
        int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 0.09f, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
        for (int k = 0; k < n; k++)
        {
            if (Mathf.Abs(hits[k].point.y - feetY) >= 0.03f) continue;
            var r = hits[k].collider.GetComponent<Renderer>();
            if (r && r.enabled && !hits[k].collider.GetComponentInParent<Proto25DPlayer>()) return true;
        }
        // décor dont la collision ne répond pas (maillage non lisible au jardin, faces retournées comme le dessus du radiateur) :
        // sa boîte englobante sert de surface. Seulement les boîtes à hauteur des pieds et sous le jouet (présélection).
        Candidats(from.x, feetY);
        for (int k = 0; k < cand.Count; k++)
        {
            var b = cand[k];
            if (from.z >= b.min.z && from.z <= b.max.z) return true;
        }
        return false;
    }
    static System.Collections.Generic.List<Bounds> boites;
    readonly System.Collections.Generic.List<Bounds> cand = new System.Collections.Generic.List<Bounds>();
    float candX = float.NaN, candY;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Raz() { boites = null; }
    void Candidats(float x, float feetY)
    {
        if (boites == null) Boites();
        if (Mathf.Abs(x - candX) < 0.005f && Mathf.Abs(feetY - candY) < 0.005f) return;     // même sondage
        candX = x; candY = feetY; cand.Clear();
        for (int k = 0; k < boites.Count; k++)
        {
            var b = boites[k];
            if (x < b.min.x || x > b.max.x || Mathf.Abs(b.max.y - feetY) >= 0.03f) continue;
            cand.Add(b);
        }
    }
    static void Boites()
    {
        boites = new System.Collections.Generic.List<Bounds>();
        foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!mf.transform.root.name.StartsWith("Map_")) continue;
            var mr = mf.GetComponent<MeshRenderer>(); if (!mr || !mr.enabled || !mf.sharedMesh) continue;
            var b = mr.bounds; if (b.size.y > 2f || Mathf.Max(b.size.x, b.size.z) < 0.08f) continue;    // murs, arbres ; miettes
            boites.Add(b);
        }
    }
}
