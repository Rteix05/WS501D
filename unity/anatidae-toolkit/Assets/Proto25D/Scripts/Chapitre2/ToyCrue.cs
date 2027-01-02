/*
 ToyCrue — crue du bassin d'orage (égouts, niveau 3 du chapitre 2, 29/12/2026).
 Quand la vanne (ToyLever) est tournée, l'eau monte de « bas » à « haut » en « duree » secondes : la surface est un danger
 (-1 PV, retour au dernier sol sûr). Il faut grimper les grilles plus vite qu'elle. Elle redescend si tout le monde est K.O.
 (rechargement de partie) ou à la main avec Reset().
*/
using UnityEngine;

public class ToyCrue : MonoBehaviour
{
    public ToyLever vanne;
    [Tooltip("Zone danger (trigger) qui suit la surface")] public BoxCollider zone;
    [Tooltip("Visuel de la surface (plan / boîte bleue)")] public Transform surface;
    public float bas, haut, duree = 26f;
    [Tooltip("Pause avant la montée, le temps de lire le message (s)")] public float delai = 1.2f;
    float t = -1f;

    public float Niveau => t < 0f ? bas : Mathf.Lerp(bas, haut, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - delai) / Mathf.Max(1f, duree))));

    void Update()
    {
        if (t < 0f && vanne && vanne.Used) { t = 0f; ToyPartyManager.Notify("LA CRUE ARRIVE ! GRIMPE !"); }
        if (t >= 0f && !Proto25DPlayer.Frozen) t += Time.deltaTime;
        float y = Niveau;
        if (zone) { var p = zone.transform.position; zone.transform.position = new Vector3(p.x, y - zone.size.y * 0.5f + 0.01f, p.z); }
        if (surface) { var p = surface.position; surface.position = new Vector3(p.x, y, p.z); }
    }

    public void Reset() { t = -1f; }
}
