/*
 Petits accessoires du décor construits par le code (volumes visibles qui comblent un trou de level design).
 NewspaperStack : pile de journaux ficelée (jardin, entre le carton « DONS » et la benne).
*/
using UnityEngine;

public static class ToyProps
{
    // centre = centre de la pile ; w = largeur (sens du couloir), h = hauteur, d = profondeur ; right = sens du couloir, depth = vers la profondeur.
    public static Transform NewspaperStack(Transform parent, Vector3 centre, float w, float h, float d, Vector3 right, Vector3 depth, Material paper, Material twine)
    {
        var root = new GameObject("Visuel_pile de journaux").transform; root.SetParent(parent, true); root.position = centre; root.rotation = Quaternion.LookRotation(depth, Vector3.up);
        var rnd = new System.Random(7); int n = 9; float sh = h / n;
        for (int i = 0; i < n; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(s.GetComponent<Collider>()); s.name = "Feuillets_" + i;
            s.transform.SetParent(root, false);
            float dx = (float)(rnd.NextDouble() - 0.5) * 0.03f, dz = (float)(rnd.NextDouble() - 0.5) * 0.02f;     // les journaux ne sont pas alignés au millimètre
            float wi = w * (0.94f + (float)rnd.NextDouble() * 0.06f), di = d * (0.90f + (float)rnd.NextDouble() * 0.08f);
            s.transform.localPosition = new Vector3(dx, -h * 0.5f + sh * (i + 0.5f), dz);
            s.transform.localRotation = Quaternion.Euler(0f, ((float)rnd.NextDouble() - 0.5f) * 5f, 0f);
            s.transform.localScale = new Vector3(wi, sh * 0.96f, di);    // repère local : x = sens du couloir, z = profondeur
            if (paper) s.GetComponent<MeshRenderer>().sharedMaterial = paper;
        }
        for (int k = 0; k < 2; k++)       // deux ficelles qui font le tour de la pile
        {
            var t = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(t.GetComponent<Collider>()); t.name = "Ficelle_" + k;
            t.transform.SetParent(root, false); t.transform.localPosition = new Vector3((k == 0 ? -0.22f : 0.22f) * w, 0f, 0f);
            t.transform.localScale = new Vector3(0.014f, h + 0.012f, d * 0.99f + 0.012f);
            if (twine) t.GetComponent<MeshRenderer>().sharedMaterial = twine;
        }
        return root;
    }

    // Filet-trampoline bas (jardin) : 4 pieds, cadre jaune, toile tendue. Renvoie le pivot de la toile (échelle 1) pour l'animation « POP » du lanceur.
    // centre = centre de la surface ; w = largeur (sens du couloir), h = hauteur de la surface au-dessus du sol, d = profondeur.
    public static Transform Trampoline(Transform parent, Vector3 centre, float w, float h, float d, Vector3 depth, Material net, Material frame, Material legs)
    {
        var root = new GameObject("Visuel_filet trampoline").transform; root.SetParent(parent, true); root.position = centre; root.rotation = Quaternion.LookRotation(depth, Vector3.up);
        var pivot = new GameObject("Toile").transform; pivot.SetParent(root, false);                  // échelle 1 : le lanceur fait « sursauter » ce pivot
        Cube(pivot, "Filet", new Vector3(0f, -0.012f, 0f), new Vector3(w * 0.94f, 0.018f, d * 0.94f), net);
        float t = 0.022f;
        Cube(root, "Cadre_avant", new Vector3(0f, 0f, -d * 0.5f + t * 0.5f), new Vector3(w, t, t), frame);
        Cube(root, "Cadre_arriere", new Vector3(0f, 0f, d * 0.5f - t * 0.5f), new Vector3(w, t, t), frame);
        Cube(root, "Cadre_gauche", new Vector3(-w * 0.5f + t * 0.5f, 0f, 0f), new Vector3(t, t, d), frame);
        Cube(root, "Cadre_droite", new Vector3(w * 0.5f - t * 0.5f, 0f, 0f), new Vector3(t, t, d), frame);
        float lh = Mathf.Max(0.02f, h - t * 0.5f);
        foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
            Cube(root, "Pied", new Vector3(sx * (w * 0.5f - 0.03f), -(t * 0.5f + lh * 0.5f), sz * (d * 0.5f - 0.03f)), new Vector3(0.02f, lh, 0.02f), legs);
        return pivot;
    }

    static void Cube(Transform parent, string name, Vector3 localPos, Vector3 scale, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(c.GetComponent<Collider>()); c.name = name;
        c.transform.SetParent(parent, false); c.transform.localPosition = localPos; c.transform.localScale = scale;
        if (m) c.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    // Crochet de grappin fixé au mur : platine sur le mur, bras métallique jusqu'au point d'accroche, anneau doré au bout.
    // point = point d'accroche ; depth = vers le mur du fond ; murDist = distance du point au mur.
    public static Transform GrappleHook(Transform parent, Vector3 point, Vector3 depth, float murDist, Material iron, Material gold)
    {
        var root = new GameObject("Visuel_crochet de grappin").transform; root.SetParent(parent, true); root.position = point; root.rotation = Quaternion.LookRotation(depth, Vector3.up);
        Transform Part(string n, Vector3 pos, Vector3 scale, Material m, PrimitiveType t = PrimitiveType.Cube)
        {
            var c = GameObject.CreatePrimitive(t); Object.DestroyImmediate(c.GetComponent<Collider>()); c.name = n;
            c.transform.SetParent(root, false); c.transform.localPosition = pos; c.transform.localScale = scale;
            if (m) c.GetComponent<MeshRenderer>().sharedMaterial = m; return c.transform;
        }
        Part("Platine", new Vector3(0f, 0f, murDist), new Vector3(0.09f, 0.13f, 0.012f), iron);                        // plaque vissée au mur
        Part("Vis_haut", new Vector3(0f, 0.045f, murDist - 0.008f), new Vector3(0.012f, 0.012f, 0.008f), gold);
        Part("Vis_bas", new Vector3(0f, -0.045f, murDist - 0.008f), new Vector3(0.012f, 0.012f, 0.008f), gold);
        Part("Bras", new Vector3(0f, 0f, murDist * 0.5f), new Vector3(0.016f, 0.016f, murDist), iron);                 // tige horizontale
        Part("Renfort", new Vector3(0f, -0.035f, murDist * 0.72f), new Vector3(0.010f, 0.010f, murDist * 0.5f), iron).localRotation = Quaternion.Euler(-9f, 0f, 0f);
        Part("Anneau", Vector3.zero, new Vector3(0.05f, 0.05f, 0.012f), gold, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0f, 90f, 0f);   // anneau doré (point visé par le grappin)
        return root;
    }
}
