/*
 ToyTableaux — met les images dans les cadres du couloir du bas (17/12/2026).

 Les 8 cadres CI_Cadre_0..7 (scène Niveau de Rahman) ont une « image » sans coordonnées de texture et un matériau blanc
 (SAL_Photo_*), d'où des rectangles blancs qui éblouissent. Sans toucher à la scène Niveau, ce script cache ces surfaces
 au lancement et pose à leur place un quad avec une image de Resources/Tableaux (peintes par blender/niveaux/tableaux_salon.py),
 recadrée au centre pour garder ses proportions.
 Créé tout seul au chargement du jeu ; il attend que la scène Niveau (additive) soit chargée.
*/
using UnityEngine;
using UnityEngine.Rendering;

public class ToyTableaux : MonoBehaviour
{
    /// Image de chaque cadre CI_Cadre_i (dans Resources/Tableaux).
    static readonly string[] Images =
    {
        "photo_famille_plage", "photo_phare_sepia", "tableau_lac_montagne", "planche_botanique_tulipe",
        "affiche_champagne", "photo_ville_nuit", "tableau_foret_brume", "tableau_abstrait",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<ToyTableaux>()) return;
        var go = new GameObject("ToyTableaux"); DontDestroyOnLoad(go); go.AddComponent<ToyTableaux>();
    }

    float next;

    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.5f;                       // la scène Niveau arrive en additif, et revient après un rechargement
        for (int i = 0; i < Images.Length; i++)
        {
            var img = GameObject.Find("CI_Cadre_" + i + "_Image");
            if (!img) continue;
            var r = img.GetComponent<MeshRenderer>();
            if (!r || !r.enabled) continue;                     // déjà fait
            Poser(r, Images[i]);
        }
    }

    static void Poser(MeshRenderer blanc, string nom)
    {
        var tex = Resources.Load<Texture2D>("Tableaux/" + nom);
        if (!tex) return;
        Bounds b = blanc.bounds;
        blanc.enabled = false;

        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = blanc.name + "_" + nom;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(blanc.transform.parent, true);
        // le cadre est contre le mur du fond, la caméra est côté +Z : le quad (visible depuis -Z par défaut) est retourné
        q.transform.SetPositionAndRotation(new Vector3(b.center.x, b.center.y, b.max.z + 0.002f), Quaternion.Euler(0f, 180f, 0f));
        q.transform.localScale = Vector3.one;
        var s = q.transform.lossyScale;
        q.transform.localScale = new Vector3(b.size.x / s.x, b.size.y / s.y, 1f);

        var mr = q.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Tableau_" + nom };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.92f));    // un peu plus sombre que blanc pur : ne brûle pas sous les lampes
        m.SetFloat("_Smoothness", 0.35f);                            // léger reflet de verre
        // recadrage au centre : l'image garde ses proportions
        float cadre = b.size.x / Mathf.Max(0.001f, b.size.y), image = tex.width / (float)tex.height;
        Vector2 sc = Vector2.one, off = Vector2.zero;
        if (image > cadre) { sc.x = cadre / image; off.x = (1f - sc.x) * 0.5f; }
        else { sc.y = image / cadre; off.y = (1f - sc.y) * 0.5f; }
        m.SetTextureScale("_BaseMap", sc); m.SetTextureOffset("_BaseMap", off);
        mr.sharedMaterial = m;
    }
}
