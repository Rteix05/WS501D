/*
 Collisions réservées à la caméra (calque 30, ignoré par les persos) sur le décor : murs, plafonds, meubles.
 Servent à : générer les rails de caméra sans traverser les murs (éditeur), détecter les objets du premier plan
 qui cachent un jouet (ToyOcclusionFader). Construites une seule fois par scène.
*/
using System.Collections.Generic;
using UnityEngine;

public static class ToyCameraColliders
{
    public const int Layer = 30;
    public const int Mask = 1 << Layer;
    /// Décor visible ou bloquant : collisions caméra + collisions de gameplay (tout sauf les persos, calque 2).
    public static int SceneMask => Mask | (~((1 << 2) | Mask));

    static readonly string[] Skip = { "Feuille", "Liane", "Tige", "Petiole", "Cable", "Fil_", "Frange", "LED", "Vitre", "MECA_", "GP_", "ECH_", "REF_", "Exterieur", "Mouton",
                                      "MOBILE", "Applique", "Lampe", "SUSP_", "Charge_", "Plafonnier", "Patere", "Manteau", "Parka", "Sweat", "Echarpe", "SacDos", "Casquette" };
    /// Noms des pièces d'architecture : elles bornent le recul de la caméra (les meubles, eux, deviennent transparents).
    // (une porte ouverte qui dépasse dans la pièce n'est PAS un mur : elle s'efface comme un meuble)
    static readonly string[] Walls = { "Mur", "Lambris", "Plinthe", "Cimaise", "Fenetre", "Plafond", "Cloison", "Moulure" };

    public static bool IsWall(Component c)
    {
        string n = c.gameObject.name;
        if (n.Contains("Porte")) return false;
        foreach (var w in Walls) if (n.Contains(w)) return true;
        return false;
    }

    /// Ajoute un MeshCollider (calque 30) aux décors « Map_* ». Renvoie les colliders créés (pour les retirer en éditeur).
    public static List<Collider> Build()
    {
        var made = new List<Collider>();
        Physics.IgnoreLayerCollision(2, Layer, true);          // les persos (calque 2) ne les touchent pas
        foreach (var root in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (root.parent != null || !root.name.StartsWith("Map_")) continue;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var go = mf.gameObject; var mr = go.GetComponent<MeshRenderer>();
                if (!mr || !mr.enabled || go.GetComponent<Collider>() || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var s = mr.bounds.size; if (Mathf.Max(s.x, Mathf.Max(s.y, s.z)) < 0.10f) continue;
                bool bad = false; foreach (var k in Skip) if (go.name.Contains(k)) { bad = true; break; }
                if (bad) continue;
                go.layer = Layer;
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                made.Add(mc);
            }
        }
        return made;
    }

    static bool built;
    /// En jeu : construit une seule fois (le premier qui en a besoin).
    public static void EnsureBuilt()
    {
        if (built) return;
        built = true;
        int n = Build().Count;
        Debug.Log($"[Proto25D] Caméra : {n} collisions de décor");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { built = false; }
}
