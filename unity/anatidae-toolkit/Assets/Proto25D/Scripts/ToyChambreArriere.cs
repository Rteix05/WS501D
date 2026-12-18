using UnityEngine;
using UnityEngine.SceneManagement;

/// Chambre agrandie vers l'arrière (17/12/2026, Rafael).
/// Au départ, la caméra est à 11 cm du lambris gauche (ARCHI_Lambris_G, X 0) : il cachait toute la gauche de l'écran,
/// et derrière il n'y a que du vide (ARCHI_MurGauche retiré le 13/12). Au chargement, sans toucher à la scène Niveau
/// ni au .blend : le sol, le mur du fond, ses moulures et le plafond sont prolongés vers X négatif, puis le lambris
/// et la cimaise de gauche sont reculés à X = -recul avec un vrai mur derrière. Les collisions ne changent pas
/// (Col_Mur_Chambre_Gauche reste à X 0 : on ne va pas dans l'agrandissement).
public static class ToyChambreArriere
{
    public const float Recul = 1.6f;    // m (X Blender) : nouveau mur gauche à X = -1,6
    const string Marque = "EXT_Chambre_Arriere";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
        Build();
    }
    static void OnLoaded(Scene s, LoadSceneMode m) => Build();

    // X Blender = -x Unity : reculer de d m vers l'arrière (X plus petit) = x Unity + d
    static void Build()
    {
        var root = GameObject.Find("Map_N1_Chambre");
        if (!root || root.transform.Find(Marque)) return;
        var ext = new GameObject(Marque).transform; ext.SetParent(root.transform, false);

        // pièces qui partent de X 0 : une copie collée juste derrière (même largeur, sans recouvrement)
        foreach (Transform c in root.transform)
        {
            string n = c.name;
            bool prolonge = n.StartsWith("ARCHI_Parquet_Lame_") || n == "ARCHI_Sol_Dalle" || n == "ARCHI_MurFond_A" || n == "ARCHI_Lambris_Fond_A"
                         || n == "ARCHI_Cimaise_Fond_A" || n == "ARCHI_Plinthe_Fond_A" || n == "ARCHI_Corniche_Fond" || n == "ARCHI_LED_Bande_Fond" || n == "ARCHI_Plafond";
            if (!prolonge) continue;
            var rd = c.GetComponent<Renderer>(); if (!rd) continue;
            Copy(c, ext, -rd.bounds.size.x);                                // collée juste derrière l'original
        }
        // montants du lambris du fond, tous les 60 cm
        var montant = root.transform.Find("ARCHI_Lambris_Montant_A_0.30");
        if (montant) for (float x = -0.30f; x > -Recul + .05f; x -= .60f) Copy(montant, ext, x - .30f);

        // lambris et cimaise de gauche reculés, nouveau mur gauche derrière eux
        foreach (var n in new[] { "ARCHI_Lambris_G", "ARCHI_Cimaise_G" })
        {
            var t = root.transform.Find(n); if (t) t.position += new Vector3(Recul, 0, 0);
        }
        var murD = root.transform.Find("ARCHI_MurDroit");
        if (murD && murD.GetComponent<Renderer>())
        {
            var b = murD.GetComponent<Renderer>().bounds;                   // X 7,80–7,92
            float xMin = -b.max.x;
            Copy(murD, ext, -Recul - b.size.x - xMin).name = "EXT_MurGauche";
        }
    }

    // copie décalée de dx (X Blender), sans collider
    static Transform Copy(Transform src, Transform parent, float dx)
    {
        var go = Object.Instantiate(src.gameObject, src.position + new Vector3(-dx, 0, 0), src.rotation, parent);
        go.transform.localScale = src.localScale;
        go.name = "EXT_" + src.name;
        foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
        return go.transform;
    }
}
