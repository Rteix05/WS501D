/*
 Rail de caméra d'une pièce (Unity Splines). Généré par Proto25DCameraRigBuilder (menu Anatidae > Proto 2,5D > 6),
 puis modifiable à la main avec l'outil Spline. Chaque nœud est placé au recul maximal autorisé par les murs
 de la pièce, à « cameraHeight » au-dessus du sol du couloir de jeu.
*/
using UnityEngine;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class ToyCameraRail : MonoBehaviour
{
    [Tooltip("Nom affiché (debug)")] public string label = "Chambre";
    [Tooltip("Étendue du rail le long de l'axe du couloir de jeu (m, axe « right »)")] public float alongMin, alongMax;
    [Tooltip("Profondeur du couloir de jeu de la pièce (m, axe « depth »)")] public float laneDepth;
    [Tooltip("Hauteur des nœuds au-dessus du sol du couloir de jeu")] public float cameraHeight = 0.30f;
    [Tooltip("Recul moyen (m) : sert à décaler la caméra vers l'arrière pour l'angle trois-quarts")] public float meanDistance = 1.2f;
    public Vector3 right = Vector3.right, depth = Vector3.forward;

    SplineContainer container;
    public SplineContainer Container => container ? container : (container = GetComponent<SplineContainer>());

    /// Score de correspondance (plus petit = meilleur) d'un point du monde avec ce rail.
    public float Match(Vector3 p)
    {
        float along = Vector3.Dot(p, right), d = Vector3.Dot(p, depth);
        float outside = Mathf.Max(0, alongMin - along) + Mathf.Max(0, along - alongMax);
        return Mathf.Abs(d - laneDepth) + outside * 2f;
    }

    [Tooltip("Profil du sol du couloir de jeu (abscisse le long de « right », hauteur), relevé à la génération")]
    public float[] floorAlong = new float[0], floorY = new float[0];

    /// Hauteur du sol du couloir de jeu à une abscisse donnée (interpolée sur le profil relevé).
    public float FloorAt(float along)
    {
        int n = floorAlong.Length; if (n == 0) return 0f;
        bool inc = floorAlong[n - 1] >= floorAlong[0];
        for (int i = 0; i < n - 1; i++)
        {
            float a0 = floorAlong[i], a1 = floorAlong[i + 1];
            if ((inc && along <= a1) || (!inc && along >= a1))
                return Mathf.Lerp(floorY[i], floorY[i + 1], Mathf.InverseLerp(a0, a1, along));
        }
        return floorY[n - 1];
    }
}
