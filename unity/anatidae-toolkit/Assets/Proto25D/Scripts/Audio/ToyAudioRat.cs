// Sons du rat motard, boss des égouts (29/12/2026) : moto qui rugit, rire couinant, batte, queue qui claque, K.O.,
// et sa musique : PUNK-ROCK MOTARD (168 bpm, mi mineur), guitare saturée en accords de quinte, batterie à fond.
// Joués par ToyRatBoss. Comme les autres sons, un vrai fichier posé dans Resources/Audio/ sous le même nom le remplace.
using UnityEngine;

public partial class ToyAudio
{
    static readonly string[] NomsRat = { "rat_moto", "rat_rire", "rat_couine", "rat_batte", "rat_queue", "rat_ventre", "rat_ko", "hulo_hulule", "hulo_panique", "hulo_joie" };   // + Hulo (01/01/2027)

    static float[] FabriqueRat(string nom)
    {
        switch (nom)
        {
            case "rat_moto":
            {   // la moto démarre et rugit : moteur bicylindre (dents de scie saturées), deux coups d'accélérateur
                var d = new float[N(1.8f)]; float ph = 0f; Svf f = default;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R;
                    float gaz = Mathf.Clamp01(t / 0.25f) * (0.55f + 0.45f * Mathf.Exp(-Mathf.Pow((t - 0.45f) / 0.18f, 2f)) + 0.5f * Mathf.Exp(-Mathf.Pow((t - 1.0f) / 0.22f, 2f)));
                    float fr = 32f + 70f * gaz;
                    ph += fr / R;
                    float x = (2f * (ph - Mathf.Floor(ph)) - 1f) + 0.6f * Mathf.Sin(2f * Mathf.PI * ph * 0.5f) + 0.25f * Bruit();
                    x = (float)System.Math.Tanh(x * 3f);
                    d[i] = f.Pas(x, 400f + 1800f * gaz, 0.5f) * Mathf.Min(1f, (1.8f - t) * 3f);
                }
                return Normaliser(d, .9f);
            }
            case "rat_rire":
            {   // « hé-hé-hé-hiii » : couinements nasillards qui montent
                var d = new float[N(1.1f)];
                for (int k = 0; k < 5; k++)
                {
                    int s0 = N(k * 0.17f); float dur = k == 4 ? 0.35f : 0.11f, f0 = 820f + k * 90f; float ph = 0f; int n = N(dur);
                    for (int i = 0; i < n && s0 + i < d.Length; i++)
                    {
                        float t = (float)i / R, u = t / dur;
                        float fr = f0 * (1f + 0.25f * Mathf.Sin(Mathf.PI * u)) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 32f * t));
                        ph += fr / R;
                        float x = Mathf.Sin(2f * Mathf.PI * ph) + 0.5f * Mathf.Sin(4f * Mathf.PI * ph) + 0.3f * Mathf.Sin(6f * Mathf.PI * ph);
                        d[s0 + i] += x * Mathf.Sin(Mathf.PI * u) * 0.5f;
                    }
                }
                return Normaliser(d, .8f);
            }
            case "rat_couine":
            {   // touché : couinement aigu qui tombe
                var d = new float[N(0.4f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R; ph += (1900f - 1100f * t / 0.4f + 60f * Mathf.Sin(2f * Mathf.PI * 40f * t)) / R;
                    d[i] = (Mathf.Sin(2f * Mathf.PI * ph) + 0.4f * Mathf.Sin(4f * Mathf.PI * ph)) * Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 6f);
                }
                Grosse(d, 0, 0.5f, 70f, 14f);
                return Normaliser(d, .85f);
            }
            case "rat_batte":
            {   // la batte cloutée frappe le sol : souffle, gros choc, ferraille
                var d = new float[N(0.9f)]; Bande b = default; int n = N(0.25f);
                for (int i = 0; i < n; i++) { float u = (float)i / n; b.Regler(Mathf.Lerp(600f, 2600f, u), 1.2f); d[i] += b.Pas(Bruit()) * u * 0.5f; }
                Grosse(d, n, 1.2f, 40f, 5f); Metal(d, n, 0.35f, 420f); Cymbale(d, n, 0.2f, 0.5f);
                return Normaliser(d, .95f);
            }
            case "rat_queue":
            {   // coup de queue : claquement de fouet
                var d = new float[N(0.45f)]; Bande b = default; int n = N(0.12f);
                for (int i = 0; i < n; i++) { float u = (float)i / n; b.Regler(Mathf.Lerp(900f, 4000f, u * u), 2f); d[i] += b.Pas(Bruit()) * u * 0.4f; }
                Claque(d, n, 0.9f);
                return Normaliser(d, .85f);
            }
            case "rat_ventre":
            {   // coup de ventre : « BOING » de gros ventre élastique
                var d = new float[N(0.6f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (90f + 70f * Mathf.Exp(-t * 8f) + 12f * Mathf.Sin(2f * Mathf.PI * 11f * t)) / R; d[i] = Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 300f); }
                Grosse(d, 0, 0.8f, 55f, 9f);
                return Normaliser(d, .9f);
            }
            case "rat_ko":
            {   // K.O. : long couinement qui s'effondre, la moto cale
                var d = new float[N(2.2f)]; float ph = 0f;
                for (int i = 0; i < N(1.2f); i++)
                {
                    float t = (float)i / R; ph += (1500f * Mathf.Exp(-t * 1.6f) + 260f + 80f * Mathf.Sin(2f * Mathf.PI * 7f * t)) / R;
                    d[i] = (Mathf.Sin(2f * Mathf.PI * ph) + 0.4f * Mathf.Sin(4f * Mathf.PI * ph)) * Mathf.Min(1f, t * 100f) * Mathf.Exp(-t * 1.5f) * 0.6f;
                }
                float pm = 0f;
                for (int i = N(1.1f); i < d.Length; i++)
                {   // pétarades de moto qui cale
                    float t = (float)i / R - 1.1f; pm += (55f - 35f * t) / R;
                    float x = (float)System.Math.Tanh(((2f * (pm - Mathf.Floor(pm)) - 1f) + 0.3f * Bruit()) * 3f);
                    d[i] += x * 0.35f * Mathf.Exp(-t * 2.2f) * (Mathf.Sin(2f * Mathf.PI * (6f - 4f * t) * t) > -0.2f ? 1f : 0.1f);
                }
                Grosse(d, N(0.9f), 1f, 40f, 4f);
                return Normaliser(d, .9f);
            }
            case "musique_boss_rat": return MusiqueRat();
            // ---------------------------------------------------------- Hulo, le hibou-veilleuse mécanique (01/01/2027)
            case "hulo_hulule":  return Hululement(new[] { 0f, 0.55f, 0.8f }, new[] { 0.42f, 0.16f, 0.5f }, 1f);          // « hou… hou-houuu »
            case "hulo_panique": return Hululement(new[] { 0f, 0.16f, 0.32f, 0.48f }, new[] { 0.12f, 0.12f, 0.12f, 0.2f }, 1.25f);   // hou-hou-hou-hou !
            case "hulo_joie":    return Hululement(new[] { 0f, 0.22f, 0.44f }, new[] { 0.16f, 0.16f, 0.55f }, 1.18f, true);
        }
        return FabriqueCine(nom);   // cinématiques (ToyAudioCine.cs)
    }

    /// Boss des égouts : PUNK-ROCK MOTARD, 168 bpm (croche ≈ 0,18 s), mi mineur. Riff de guitare saturée en accords de quinte
    /// (E5 E5 G5 A5 / E5 E5 D5 C5), basse à la croche, grosse caisse et caisse claire en « boum-tchak » rapide, charleston
    /// ouvert, et un « vroum » de moto toutes les 4 mesures.
    static float[] MusiqueRat()
    {
        const float bpm = 168f; float cro = 60f / bpm / 2f; int mes = 8; var d = new float[N(cro * 8 * mes)];
        int[][] riff = { new[] { 40, 40, 40, 43, 40, 40, 45, 43 }, new[] { 40, 40, 40, 43, 40, 40, 38, 36 } };
        float pa = 0f, pb = 0f, pc = 0f, pbas = 0f; Svf f = default;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / R; int c = (int)(t / cro); int m = c / 8, k = c % 8; float tc = t - c * cro;
            int note = riff[m % 2][k] + (m >= 4 && m % 2 == 1 && k >= 6 ? 2 : 0);
            float fr = Mtof(note);
            pa += fr / R; pb += fr * 1.4983f / R; pc += fr * 2.003f / R; pbas += fr * 0.5f / R;
            pa -= Mathf.Floor(pa); pb -= Mathf.Floor(pb); pc -= Mathf.Floor(pc); pbas -= Mathf.Floor(pbas);
            float g = (2f * pa - 1f) + (2f * pb - 1f) * 0.8f + (2f * pc - 1f) * 0.5f;
            bool etouffe = k % 2 == 1 && m % 2 == 0;                                            // palm mute sur les contretemps
            float env = Mathf.Min(1f, tc * 400f) * (etouffe ? Mathf.Exp(-tc * 18f) : Mathf.Exp(-tc * 2.5f));
            g = (float)System.Math.Tanh(g * 4f) * env;
            g = f.Pas(g, etouffe ? 900f : 2600f, 0.6f);
            float bas = (float)System.Math.Tanh(Mathf.Sin(2f * Mathf.PI * pbas) * 2f) * Mathf.Min(1f, tc * 300f) * Mathf.Exp(-tc * 4f);
            d[i] += 0.2f * g + 0.22f * bas;
        }
        for (int c = 0; c < 8 * mes; c++)
        {
            int s = N(c * cro), k = c % 8, m = c / 8;
            if (k % 2 == 0) Grosse(d, s, 0.95f, 48f, 9f);
            if (k == 2 || k == 6) Claque(d, s, 0.6f);
            if (m == mes - 1 && k >= 4) Claque(d, s, 0.35f + 0.08f * (k - 4));                // roulement de fin de boucle
            Charleston(d, s, k % 2 == 0 ? 0.08f : 0.12f, k % 2 == 0 ? 90f : 30f);
            if (k == 0 && m % 4 == 0) Cymbale(d, s, 0.25f, 1.0f);
            if (k == 0 && m % 4 == 3)
            {   // « vroum » de moto
                float ph = 0f; int n = N(cro * 4);
                for (int i = 0; i < n; i++) { float tt = (float)i / R; ph += (40f + 90f * Mathf.Sin(Mathf.PI * tt / (cro * 4))) / R; d[(s + i) % d.Length] += 0.08f * (float)System.Math.Tanh((2f * (ph - Mathf.Floor(ph)) - 1f) * 3f); }
            }
        }
        return Normaliser(d, .85f);
    }

    /// Hululement de hibou mécanique : notes douces (sinus + un peu de quinte, vibrato) et petit « tic » de ressort avant chaque note.
    static float[] Hululement(float[] debuts, float[] durees, float hauteur, bool monte = false)
    {
        float fin = debuts[debuts.Length - 1] + durees[durees.Length - 1] + 0.3f;
        var d = new float[N(fin)];
        for (int k = 0; k < debuts.Length; k++)
        {
            int s0 = N(debuts[k]), n = N(durees[k]); float ph = 0f;
            float f0 = 430f * hauteur * (k == debuts.Length - 1 ? (monte ? 1.2f : 0.92f) : 1f);
            for (int i = 0; i < n + N(0.18f) && s0 + i < d.Length; i++)
            {
                float t = (float)i / R, u = Mathf.Clamp01(t / durees[k]);
                float env = Mathf.Clamp01(t / 0.04f) * (t < durees[k] ? 1f : Mathf.Exp(-(t - durees[k]) * 18f));
                float glis = monte && k == debuts.Length - 1 ? 1f + 0.12f * u : 1f - 0.06f * u;   // la dernière note descend (ou monte de joie)
                float fr = f0 * glis * (1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 5.5f * t));
                ph += fr / R;
                float x = Mathf.Sin(2f * Mathf.PI * ph) + 0.18f * Mathf.Sin(3f * Mathf.PI * ph) + 0.06f * Mathf.Sin(4f * Mathf.PI * ph) + 0.03f * Bruit();
                d[s0 + i] += x * env * 0.55f;
            }
            // « tic » de ressort (c'est un jouet mécanique)
            for (int i = 0; i < N(0.012f) && s0 - N(0.03f) + i >= 0; i++) d[s0 - N(0.03f) + i] += Bruit() * 0.5f * (1f - i / (float)N(0.012f));
        }
        return Normaliser(d, .8f);
    }
}
