/*
 ToyTableaux — met les images dans les cadres et sur les affiches de la maison (17/12/2026).

 Les cadres de la map (scène Niveau de Rahman) ont une « image » sans coordonnées de texture et un matériau uni
 (SAL_Photo_*, N2_Photo_Famille, affiches du couloir), d'où des rectangles blancs. Sans toucher à la scène Niveau,
 ce script cache ces surfaces au lancement et pose à leur place un quad avec une image de Resources/Tableaux :
   • tableaux et photos peints par blender/niveaux/tableaux_salon.py (cadres du salon : même image que prévu par le script) ;
   • dessins d'enfant et cartes postales du frigo (docs/niveaux/rework/textures/frigo_*).
 Deux façons de poser l'image :
   • Remplir : l'image couvre tout le cadre, recadrée au centre (photos, tableaux) ;
   • Contenir : l'image entière, posée au centre du papier (affiches scotchées, dessin) : on voit le papier blanc autour.
 Créé tout seul au chargement du jeu ; il attend que la scène Niveau (additive) soit chargée.
*/
using UnityEngine;
using UnityEngine.Rendering;

public class ToyTableaux : MonoBehaviour
{
    struct Pose { public string objet, image; public bool contenir; public Pose(string o, string i, bool c = false) { objet = o; image = i; contenir = c; } }

    static readonly Pose[] Poses =
    {
        // chambre : les deux dessins scotchés au-dessus du bac à jouets du départ
        new Pose("DESSIN_Enfant_0", "dessin_famille", true),
        new Pose("DESSIN_Enfant_1", "dessin_voiture", true),
        // couloir de l'étage : affiches d'enfant scotchées au mur, photo sur la commode
        new Pose("N2_Poster_0_Affiche", "dessin_out", true),
        new Pose("N2_Poster_1_Affiche", "dessin_famille", true),
        new Pose("N2_Poster_2_Affiche", "carte_newyork", true),
        new Pose("N2_Poster_3_Affiche", "dessin_voiture", true),
        new Pose("N2_Poster_4_Affiche", "carte_tokyo", true),
        new Pose("N2_Poster_5_Affiche", "carte_troyes", true),
        new Pose("N2_Poster_6_Affiche", "carte_paris", true),
        new Pose("N2_Commode_Cadre_Photo_Image", "photo_famille_plage"),
        // couloir du bas
        new Pose("CI_Cadre_0_Image", "photo_famille_plage"),
        new Pose("CI_Cadre_1_Image", "photo_phare_sepia"),
        new Pose("CI_Cadre_2_Image", "tableau_lac_montagne"),
        new Pose("CI_Cadre_3_Image", "planche_botanique_tulipe"),
        new Pose("CI_Cadre_4_Image", "affiche_champagne"),
        new Pose("CI_Cadre_5_Image", "photo_ville_nuit"),
        new Pose("CI_Cadre_6_Image", "tableau_foret_brume"),
        new Pose("CI_Cadre_7_Image", "tableau_abstrait"),
        // salon : le mur de cadres (images prévues par tableaux_salon.py), cheminée, bibliothèque, rebord de fenêtre
        new Pose("SAL_Cadre_0_Image", "planche_botanique_tulipe"),
        new Pose("SAL_Cadre_1_Image", "tableau_lac_montagne"),
        new Pose("SAL_Cadre_2_Image", "photo_phare_sepia"),
        new Pose("SAL_Cadre_3_Image", "photo_famille_plage"),
        new Pose("SAL_Cadre_4_Image", "tableau_abstrait"),
        new Pose("SAL_Cadre_5_Image", "photo_ville_nuit"),
        new Pose("SAL_Cadre_6_Image", "tableau_foret_brume"),
        new Pose("SAL_Cadre_7_Image", "affiche_champagne"),
        new Pose("SAL_Manteau_Cadre_Photo", "carte_lisboa"),
        new Pose("SAL_Biblio_Cadre_Photo_Image", "carte_egypte"),
        new Pose("SAL_Rebord_Dessin", "dessin_voiture", true),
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
        foreach (var p in Poses)
        {
            var go = GameObject.Find(p.objet);
            if (!go) continue;
            var r = go.GetComponent<MeshRenderer>();
            if (!r || !r.enabled) continue;                     // déjà fait
            Poser(r, p);
        }
    }

    static void Poser(MeshRenderer uni, Pose p)
    {
        var tex = Resources.Load<Texture2D>("Tableaux/" + p.image);
        if (!tex) return;
        Bounds b = uni.bounds;
        uni.enabled = false;

        // dimensions de l'image dans le cadre : tout le cadre (remplir) ou l'image entière au centre (contenir)
        float w = b.size.x, h = b.size.y, cadre = w / Mathf.Max(0.001f, h), image = tex.width / (float)tex.height;
        Vector2 sc = Vector2.one, off = Vector2.zero;
        if (p.contenir)
        {
            float marge = 0.9f;                                  // un peu de papier autour
            if (image > cadre) { w *= marge; h = w / image; } else { h *= marge; w = h * image; }
        }
        else if (image > cadre) { sc.x = cadre / image; off.x = (1f - sc.x) * 0.5f; }
        else { sc.y = image / cadre; off.y = (1f - sc.y) * 0.5f; }

        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = uni.name + "_" + p.image;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(uni.transform.parent, true);
        // les cadres sont contre le mur du fond, la caméra est côté +Z : le quad (visible depuis -Z par défaut) est retourné
        q.transform.SetPositionAndRotation(new Vector3(b.center.x, b.center.y, b.max.z + 0.002f), Quaternion.Euler(0f, 180f, 0f));
        q.transform.localScale = Vector3.one;
        var s = q.transform.lossyScale;
        q.transform.localScale = new Vector3(w / s.x, h / s.y, 1f);

        var mr = q.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Tableau_" + p.image };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.92f));    // un peu plus sombre que blanc pur : ne brûle pas sous les lampes
        m.SetFloat("_Smoothness", p.contenir ? 0.1f : 0.35f);        // papier mat, ou léger reflet de verre
        m.SetTextureScale("_BaseMap", sc); m.SetTextureOffset("_BaseMap", off);
        mr.sharedMaterial = m;
    }
}
