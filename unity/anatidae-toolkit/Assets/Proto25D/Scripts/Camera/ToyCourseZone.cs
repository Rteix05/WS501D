/*
 ToyCourseZone — zone de parcours : fixe le SENS de progression (avant / retour) et l'ORDRE d'une portion du parcours (11/12/2026).

 Chaque jouet garde la dernière zone dans laquelle ses pieds sont entrés. Son avancée sur le parcours vaut
   ordre × 1000 + (position le long du couloir) × sens
 ce qui permet de comparer deux jouets même si l'un est déjà sur la portion « retour » (ex. l'étagère à chapeaux du
 couloir du bas, parcourue de droite à gauche) et l'autre encore au sol. La caméra 3/4 (ToyCameraBlender34) prend le
 sens de la zone du jouet de tête : elle se retourne, l'anticipation et le bord d'élimination s'inversent avec elle.

 Hors de toute zone, un jouet garde sa dernière zone (au départ : ordre 0, sens avant).
 Les zones se règlent dans la scène (BoxCollider en trigger, calque Ignore Raycast : aucun effet sur la physique).
 Si plusieurs zones se chevauchent, la plus petite gagne.
*/
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyCourseZone : MonoBehaviour
{
    [Tooltip("Ordre de la portion sur le parcours (plus grand = plus loin)")] public int ordre = 1;
    [Tooltip("+1 = on avance vers la droite de l'écran (sens normal), -1 = portion « retour »")] public int sens = 1;
    public Color couleurGizmo = new Color(1f, 0.6f, 0.1f, 0.25f);

    public static readonly List<ToyCourseZone> All = new List<ToyCourseZone>();
    BoxCollider box;
    public float Volume { get { var b = Box.bounds.size; return b.x * b.y * b.z; } }
    BoxCollider Box => box ? box : (box = GetComponent<BoxCollider>());

    void OnEnable() { All.Add(this); Box.isTrigger = true; gameObject.layer = 2; }
    void OnDisable() { All.Remove(this); }

    public bool Contains(Vector3 p) => Box.enabled && Box.bounds.Contains(p);

    /// Zone (la plus petite) qui contient ce point, ou null.
    public static ToyCourseZone At(Vector3 p)
    {
        ToyCourseZone best = null; float bv = float.MaxValue;
        foreach (var z in All) if (z && z.Contains(p)) { float v = z.Volume; if (v < bv) { bv = v; best = z; } }
        return best;
    }

    void OnDrawGizmos()
    {
        var b = Box; if (!b) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = couleurGizmo; Gizmos.DrawCube(b.center, b.size);
        Gizmos.color = new Color(couleurGizmo.r, couleurGizmo.g, couleurGizmo.b, 1f); Gizmos.DrawWireCube(b.center, b.size);
    }

#if UNITY_EDITOR
    /// Zones par défaut des boucles forcées (couloir du bas, cuisine, salon : aller-retour). Coordonnées Blender (x le long, z hauteur), couloir y = 2,15.
    public static void CreateDefaults(Transform parent)
    {
        var old = parent.Find("Zones_Parcours"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Zones_Parcours").transform; root.SetParent(parent, false);
        void Make(string name, int ordre, int sens, float x0, float x1, float z0, float z1)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false); go.layer = 2;
            // Blender (x, y, z) -> Unity (-x, z, -y)
            go.transform.position = new Vector3(-(x0 + x1) * 0.5f, (z0 + z1) * 0.5f, -2.15f);
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(x1 - x0, z1 - z0, 0.9f);
            var z = go.AddComponent<ToyCourseZone>(); z.ordre = ordre; z.sens = sens;
            if (sens < 0) z.couleurGizmo = new Color(0.2f, 0.6f, 1f, 0.25f);
        }
        // sol + cartons : on monte vers la droite
        Make("Zone_1_CI_Sol_Cartons (->)", 1, 1, 16.0f, 29.0f, -2.70f, -0.93f);
        // étagère à chapeaux : retour vers la gauche jusqu'au grappin G1
        Make("Zone_2_CI_Etagere_Chapeaux (<-)", 2, -1, 18.0f, 24.6f, -0.92f, -0.44f);
        // cimaise haute : vers la droite jusqu'au grappin G2, puis l'armoire et la porte
        Make("Zone_3_CI_Cimaise (->)", 3, 1, 18.0f, 29.0f, -0.43f, 0.40f);
        // armoire à chaussures et poignée de la porte de la cuisine (au-dessus du sol : le sol reste en zone 1)
        Make("Zone_4_CI_Armoire_Porte (->)", 4, 1, 27.5f, 29.0f, -1.32f, 0.40f);

        // CUISINE (rework_layout.py, chemin principal) : montée vers la droite jusqu'au frigo (X 41,4)…
        Make("Zone_5_N3_Sol_PlanTravail (->)", 5, 1, 29.0f, 43.5f, -2.70f, -1.10f);
        // … retour vers la gauche sur l'étagère ouverte basse (dessus Z −1,05, X 36,6–41,1) jusqu'au grappin de la poêle (X 36,45)
        Make("Zone_6_N3_Etagere_Basse (<-)", 6, -1, 36.0f, 41.6f, -1.09f, -0.45f);
        // … étagère ouverte haute (dessus Z −0,40) vers la droite, dessus du frigo, loquet de la barrière
        Make("Zone_7_N3_Etagere_Haute_Frigo (->)", 7, 1, 35.0f, 43.5f, -0.44f, 0.60f);

        // SALON : montée vers la droite (canapé, table, foyer, bibliothèque en escalier jusqu'à X 55,9)…
        Make("Zone_9_SAL_Sol_Bibliotheque (->)", 9, 1, 43.5f, 60.0f, -2.70f, -0.52f);
        // … retour vers la gauche sur l'étagère haute à plantes (dessus Z −0,50, X 47,6–55,55) jusqu'à la suspension en rotin (X 47,70)
        Make("Zone_10_SAL_Etagere_Plantes (<-)", 10, -1, 47.3f, 55.7f, -0.51f, -0.01f);
        // … poutre sur corbeaux (dessus Z 0,15) vers la droite…
        Make("Zone_11_SAL_Poutre (->)", 11, 1, 47.3f, 59.0f, 0.0f, 1.20f);
        // … étagère de la porte-fenêtre (Z −1,30) et poignée (au-dessus du sol : le sol reste en zone 9)
        Make("Zone_12_SAL_Porte_Fenetre (->)", 12, 1, 57.6f, 60.0f, -1.40f, 1.20f);
    }
#endif
}
