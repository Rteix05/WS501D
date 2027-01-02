// Sons des cinématiques Blender du lore (02/01/2027) : camion, néon, carton qui racle, rue à l'aube. Joués par ToyCineVideo.
// Comme les autres sons, un vrai fichier posé dans Resources/Audio/ sous le même nom le remplace.
using UnityEngine;

public partial class ToyAudio
{
    static readonly string[] NomsCine = { "camion_moteur", "camion_frein", "neon_gresille", "carton_racle", "rue_aube", "metal_tombe", "couronne_tombe" };

    static float[] FabriqueCine(string nom)
    {
        switch (nom)
        {
            case "camion_moteur":
            {   // gros diesel qui arrive puis s'éloigne
                var d = new float[N(3.2f)]; float ph = 0f; Svf f = default;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R; ph += (38f + 10f * Mathf.Sin(Mathf.PI * t / 3.2f)) / R;
                    float x = (2f * (ph - Mathf.Floor(ph)) - 1f) + .5f * Mathf.Sin(Mathf.PI * ph) + .2f * Bruit();
                    d[i] = f.Pas((float)System.Math.Tanh(x * 2f), 520f, .6f) * Mathf.Sin(Mathf.PI * t / 3.2f) * (1f + .15f * Mathf.Sin(2f * Mathf.PI * 9f * t));
                }
                return Normaliser(d, .8f);
            }
            case "camion_frein":
            {   // crissement, puis « pschhh » de l'air comprimé
                var d = new float[N(1.1f)]; float ph = 0f; Bande b = default; b.Regler(3200f, .8f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R; ph += (1500f - 500f * t + 25f * Mathf.Sin(2f * Mathf.PI * 30f * t)) / R;
                    d[i] = (t < .5f ? .35f * Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Sin(Mathf.PI * t / .5f) : 0f) + (t > .45f ? b.Pas(Bruit()) * Mathf.Exp(-(t - .45f) * 6f) : 0f);
                }
                return Normaliser(d, .7f);
            }
            case "neon_gresille":
            {   // bourdonnement du secteur qui saute
                var d = new float[N(1.6f)];
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, on = Mathf.PerlinNoise(t * 14f, 3f) > .45f ? 1f : .08f;
                    float x = Mathf.Sin(2f * Mathf.PI * 100f * t) + .6f * Mathf.Sin(2f * Mathf.PI * 300f * t) + .4f * Mathf.Sin(2f * Mathf.PI * 700f * t) + .35f * Bruit();
                    d[i] = x * on * Mathf.Min(1f, (1.6f - t) * 4f);
                }
                return Normaliser(d, .5f);
            }
            case "carton_racle":
            {   // carton poussé par à-coups sur le béton
                var d = new float[N(1.1f)]; Bande b = default; b.Regler(900f, .7f);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; d[i] = b.Pas(Bruit()) * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * t / .37f)), 1.5f) * Mathf.Min(1f, (1.1f - t) * 5f); }
                return Normaliser(d, .6f);
            }
            case "metal_tombe":      // clé à molette de RAZOR : lourde, trois rebonds
                return Metal(1.1f, 620f, new[] { 0f, .22f, .36f, .44f }, 9f, .8f);
            case "couronne_tombe":   // couronne du Rat King : claire, elle tourne sur elle-même de plus en plus vite
                return Metal(1.7f, 1500f, new[] { 0f, .30f, .52f, .69f, .82f, .92f, 1f, 1.06f, 1.11f, 1.15f, 1.18f }, 7f, .7f);
            case "rue_aube":
            {   // air du matin et trois petits oiseaux
                var d = new float[N(2.4f)]; Bande b = default; b.Regler(500f, .5f);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; d[i] = b.Pas(Bruit()) * .25f * Mathf.Sin(Mathf.PI * t / 2.4f); }
                foreach (float s in new[] { .4f, .62f, 1.3f, 1.48f, 1.66f })
                { float ph = 0f; int s0 = N(s), n = N(.1f); for (int i = 0; i < n && s0 + i < d.Length; i++) { float u = (float)i / n; ph += (3100f + 900f * Mathf.Sin(Mathf.PI * u)) / R; d[s0 + i] += .3f * Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Sin(Mathf.PI * u); } }
                return Normaliser(d, .5f);
            }
        }
        return null;
    }

    /// Objet en métal qui rebondit : partiels non harmoniques, un choc par instant donné.
    static float[] Metal(float duree, float f0, float[] chocs, float chute, float niveau)
    {
        var d = new float[N(duree)]; float[] rap = { 1f, 1.51f, 2.33f, 3.17f, 4.41f };
        for (int c = 0; c < chocs.Length; c++)
        {
            int s0 = N(chocs[c]); float v = Mathf.Pow(.78f, c);
            for (int i = s0; i < d.Length; i++)
            {
                float t = (float)(i - s0) / R, x = 0f;
                for (int k = 0; k < rap.Length; k++) x += Mathf.Sin(2f * Mathf.PI * f0 * rap[k] * (1f + .01f * c) * t) * Mathf.Exp(-t * chute * (1f + .5f * k)) / (k + 1f);
                d[i] += v * (x + (t < .012f ? Bruit() * .8f : 0f)) * Mathf.Min(1f, (duree - (float)i / R) * 12f);
            }
        }
        return Normaliser(d, niveau);
    }
}
