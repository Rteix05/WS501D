/*
 Lumières vivantes des égouts (29/12/2026) : posé par « 10. Chapitre 2 » sur les lumières dont le nom contient
 Feu / Trone (vacillement des fûts de feu, comme le feu de cheminée du salon : ToyAmbianceDetails.feuVacillement)
 ou Clignote (néon / ampoule en panne : allumé, puis de brèves coupures irrégulières).
 L'intensité de base est celle réglée dans l'éditeur (Proto25DLighting.Tune), relue au lancement.
*/
using UnityEngine;

[RequireComponent(typeof(Light))]
public class ToyLumiereVivante : MonoBehaviour
{
    public enum Mode { Feu, Panne }
    public Mode mode = Mode.Feu;
    [Range(0f, 0.6f)] public float vacillement = 0.25f;
    [Tooltip("Panne : coupures toutes les n secondes environ")] public float coupures = 3.5f;

    Light l; float baseI, seed, prochaine, finCoupure;

    void Start()
    {
        l = GetComponent<Light>(); baseI = l.intensity; seed = Random.value * 100f;
        prochaine = Time.time + Random.Range(0.5f, coupures);
    }

    void Update()
    {
        if (!l) return;
        float t = Time.time;
        if (mode == Mode.Feu)
        {
            float n = Mathf.PerlinNoise(t * 7f + seed, seed) * 0.7f + Mathf.PerlinNoise(t * 19f + seed, seed + 3f) * 0.3f;
            l.intensity = baseI * (1f + (n - 0.5f) * 2f * vacillement);
            return;
        }
        if (t >= prochaine)
        {
            // une rafale de 1 à 3 coupures courtes
            finCoupure = t + Random.Range(0.05f, 0.18f);
            prochaine = Random.value < 0.45f ? finCoupure + Random.Range(0.06f, 0.15f) : t + Random.Range(coupures * 0.4f, coupures * 1.6f);
        }
        l.intensity = t < finCoupure ? baseI * 0.08f : baseI * (0.92f + Mathf.PerlinNoise(t * 30f, seed) * 0.08f);
    }
}
