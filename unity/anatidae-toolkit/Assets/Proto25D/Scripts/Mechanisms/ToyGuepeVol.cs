/*
 Guêpe du treillis de rosiers (jardin, chemin B de la grimpe) — 17/12/2026, Adam pour Rahman.
 Visuel seulement : le corps flotte de haut en bas et les ailes battent. Le déplacement et les dégâts sont faits
 par le ToyHazard (patrouille) de l'objet parent « Grimpe_Guepe ».
*/
using UnityEngine;

public class ToyGuepeVol : MonoBehaviour
{
    public float flotte = 0.012f, battement = 38f;
    Vector3 basePos; Transform aileG, aileD; Quaternion rG, rD;
    void Start()
    {
        basePos = transform.localPosition;
        aileG = transform.Find("Aile_G"); aileD = transform.Find("Aile_D");
        if (aileG) rG = aileG.localRotation; if (aileD) rD = aileD.localRotation;
    }
    void Update()
    {
        float t = Time.time;
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(t * 5.3f) * flotte;
        float a = Mathf.Sin(t * battement) * 35f;
        if (aileG) aileG.localRotation = rG * Quaternion.Euler(0f, 0f, a);
        if (aileD) aileD.localRotation = rD * Quaternion.Euler(0f, 0f, -a);
    }
}
