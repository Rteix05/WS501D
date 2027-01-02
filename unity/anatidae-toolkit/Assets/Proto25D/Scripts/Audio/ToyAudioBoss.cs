// Sons des boss (24/12/2026) : voix de Ginger, aspirateur Aspiro, K.O., musiques de boss.
//
// Plus réalistes que la première passe :
// - chat : synthèse additive (les harmoniques de la voix) passée dans trois formants qui bougent comme la bouche
//   (fermée « m », ouverte « ia », arrondie « ou »), avec vibrato, voix éraillée et souffle ; feulement, griffes, ronron ;
// - aspirateur : turbine (sifflement à harmoniques, raie des pales), souffle d'air dans le tuyau, brosse qui frotte,
//   charbons du moteur qui crépitent ; démarrage, aspiration, charge, geyser, batterie faible, panne.
// Comme les autres, chaque son est remplacé par un vrai fichier posé dans Resources/Audio/ sous le même nom (docs/SONS.md).
using System.Collections.Generic;
using UnityEngine;

public partial class ToyAudio
{
    static readonly string[] NomsBoss = {
        "miaou", "chat_miaou", "chat_mrrp", "chat_grogne", "chat_feule", "chat_griffe", "chat_aie", "chat_ronron", "chat_ko", "pot_pop",
        "aspiro_moteur", "aspiro_reveil", "aspiro_aspire", "aspiro_charge", "aspiro_geyser", "aspiro_bip", "aspiro_batterie",
        "aspiro_coup", "aspiro_choc", "aspiro_panne", "ko_impact", "boss_vaincu", "barriere", "coup_boss", "ecrase", "boss_soin" };

    // ================================================================== pilotage (appelé par Update)
    ToyBoss ginger; float chercheGinger, gIntroT = -1f, prochainGrogne; string etatG = "", etatA = "";
    float gCoup = -9f, aCoup = -9f; bool popFait, criFait;

    static float Proximite(Vector3 p)
    {
        var c = Camera.main; if (!c) return 1f;
        return 0.3f + 0.7f * Mathf.Clamp01(1f - (Vector3.Distance(p, c.transform.position) - 1f) / 5f);
    }

    void SonsBoss(ToyAspirateurBoss asp)
    {
        if (Time.unscaledTime > chercheGinger) { chercheGinger = Time.unscaledTime + 2f; if (!ginger) foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat) ginger = b; }
        bool jeu = ToyScreens.Current == ToyScreens.Screen.Jeu && !ToyScreens.InLobby;
        float vd = ToyDemo.Active ? 0.4f : 1f;

        // ---- Ginger
        if (ginger)
        {
            string e = ginger.Etat; float pr = Proximite(ginger.transform.position) * vd;
            if (e != etatG && jeu)
            {
                switch (e)
                {
                    case "Intro": gIntroT = Time.unscaledTime; popFait = criFait = false; Sfx("tremble", 0.8f, 1f, 0f); break;
                    case "Poursuite": if (etatG == "Repos" || etatG == "Patrouille") { Sfx("chat_grogne", 0.6f * pr, 1f, 0.06f); prochainGrogne = Time.unscaledTime + 3f; } break;
                    case "Attaque": Sfx("chat_griffe", 0.8f * pr); Sfx("chat_feule", 0.5f * pr, 1.05f, 0.08f); break;
                    case "Saut": Sfx("chat_mrrp", 0.6f * pr, 1f, 0.1f); break;
                    case "Attrape": Sfx("chat_feule", 1f, 1f, 0f); Sfx("miaou", 0.9f, 1f, 0f); break;
                    case "Repos": Sfx("chat_miaou", 0.5f * pr, 0.92f, 0.05f); break;
                }
            }
            etatG = e;
            if (gIntroT > 0f)
            {   // apparition : le pot tremble, explose, Ginger en jaillit en feulant puis crie en atterrissant
                float t = Time.unscaledTime - gIntroT;
                if (t > 1.6f && !popFait) { popFait = true; Sfx("pot_pop", 1f, 1f, 0f); Sfx("chat_feule", 0.8f, 1f, 0f); }
                if (t > 2.3f && !criFait) { criFait = true; Sfx("miaou", 1f, 1f, 0f); }
                if (t > 6f || e != "Intro" && t > 3f) gIntroT = -1f;
            }
            Boucle("chat_ronron", jeu && e == "Repos" ? 0.6f * pr : 0f);
            if (jeu && e == "Poursuite" && Time.unscaledTime > prochainGrogne)
            { prochainGrogne = Time.unscaledTime + Random.Range(2.5f, 5f); Sfx(Random.value < 0.6f ? "chat_grogne" : "chat_mrrp", 0.42f * pr, 1f, 0.08f); }
            if (ginger.DernierCoup != gCoup) { if (ginger.DernierCoup > 0f && jeu && !ginger.Vaincu) { Sfx("chat_aie", 0.9f, 1f, 0.06f); Sfx("coup_boss", 0.7f); if (ginger.DernierCoupDessus) Sfx("ecrase", 0.9f); } gCoup = ginger.DernierCoup; }
        }

        // ---- Aspiro
        if (asp)
        {
            string e = asp.Etat; float pr = Proximite(asp.transform.position) * vd;
            if (e != etatA && jeu)
            {
                switch (e)
                {
                    case "Intro": Sfx("aspiro_reveil", 0.9f, 1f, 0f); break;
                    case "Annonce": Sfx("aspiro_bip", 0.6f * pr, 1f, 0f); break;
                    case "Charge": Sfx("aspiro_charge", 0.85f * pr); break;
                    case "Geyser": Sfx("aspiro_geyser", 0.9f * pr); break;
                    case "Recul": Sfx("aspiro_choc", 0.7f * pr); break;
                    case "Repos": Sfx("aspiro_batterie", 0.8f * pr, 1f, 0f); break;
                }
            }
            etatA = e;
            Boucle("aspiro_aspire", jeu && e == "Aspiration" ? 0.85f * pr : 0f);
            if (asp.DernierCoup != aCoup) { if (asp.DernierCoup > 0f && jeu && !asp.Vaincu) { Sfx("aspiro_coup", 0.9f); Sfx("coup_boss", 0.6f); if (asp.DernierCoupDessus) Sfx("ecrase", 0.9f); } aCoup = asp.DernierCoup; }
        }
    }

    // ================================================================== synthèse
    delegate float Courbe(float u);
    static float Sq(float x) => x * x;
    static float Seg(float u, float a, float b, float va, float vb) => Mathf.Lerp(va, vb, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, u)));

    /// Voix de chat. f0 = hauteur (Hz), ouv = bouche 0 (fermée, « m / ou ») .. 1 (ouverte, « a »), env = volume, tous selon u = 0..1.
    static float[] VoixChat(float dur, Courbe f0, Courbe ouv, Courbe env, float rauque, float souffle, float vib = 0.03f)
    {
        var d = new float[N(dur)]; const int K = 22; var ph = new double[K + 1]; var tilt = new float[K + 1];
        for (int k = 1; k <= K; k++) tilt[k] = Mathf.Pow(k, -0.45f);
        Bas jit = default, rq = default; Bande b1 = default, b2 = default, b3 = default; double sub = 0;
        float F1 = 500f, F2 = 1200f, F3 = 3000f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / R, u = (float)i / d.Length;
            float j = jit.Pas(Bruit(), 0.003f) * 6f;
            float f = f0(u) * (1f + vib * Mathf.Sin(2f * Mathf.PI * 5.8f * t) * Mathf.Clamp01(u * 4f) + 0.015f * j);
            if ((i & 15) == 0)
            {
                float o = Mathf.Clamp01(ouv(u));
                F1 = Mathf.Lerp(380f, 1100f, o); F2 = Mathf.Lerp(950f, 2150f, o); F3 = Mathf.Lerp(2700f, 3700f, o);
                if ((i & 63) == 0) { b1.Regler(F1, 4f); b2.Regler(F2, 5f); b3.Regler(F3, 6f); }
            }
            float s = 0f;
            for (int k = 1; k <= K; k++)
            {
                float fk = f * k; if (fk > 10000f) break;
                ph[k] += fk / R; if (ph[k] > 1.0) ph[k] -= 1.0;
                float a = 1f / (1f + Sq((fk - F1) / 170f)) + 0.75f / (1f + Sq((fk - F2) / 240f)) + 0.35f / (1f + Sq((fk - F3) / 400f)) + 0.04f;
                s += a * tilt[k] * Mathf.Sin((float)(2.0 * System.Math.PI * ph[k]));
            }
            sub += f * 0.5f / R; if (sub > 1.0) sub -= 1.0;
            float rugueux = 1f + rauque * (0.55f * Mathf.Sin((float)(2.0 * System.Math.PI * sub)) + 0.8f * rq.Pas(Bruit(), 0.02f) * 3f);
            float x = Bruit(); float air = (b1.Pas(x) + 0.7f * b2.Pas(x) + 0.4f * b3.Pas(x)) * souffle * 3f;
            d[i] = (s * rugueux + air) * env(u);
        }
        return d;
    }

    /// Feulement : souffle aigu et rêche, avec un « crachat » au début.
    static void Feule(float[] d, int s0, float dur, float v)
    {
        Bande a = default, b = default, c = default; a.Regler(2800f, 1.2f); b.Regler(5200f, 1.6f); c.Regler(8200f, 2f); Bas am = default;
        int n = N(dur);
        for (int i = 0; i < n && s0 + i < d.Length; i++)
        {
            float t = (float)i / R, u = (float)i / n, x = Bruit();
            float e = Mathf.Min(1f, t * 60f) * (u < 0.35f ? 1f : Mathf.Exp(-(u - 0.35f) * 4.5f));
            float rugueux = 0.75f + 0.5f * Mathf.Abs(am.Pas(Bruit(), 0.05f)) * 3f;
            float crache = t < 0.018f ? Bruit() * 2.2f * (1f - t / 0.018f) : 0f;
            d[s0 + i] += v * ((a.Pas(x) * 0.8f + b.Pas(x) + c.Pas(x) * 0.6f) * e * rugueux * 1.6f + crache);
        }
    }

    /// Cuivres : trois scies désaccordées, filtre qui s'ouvre à l'attaque (stab de fanfare / de boss).
    static void Cuivre(float[] d, int s0, float f, float dur, float v)
    {
        int n = N(dur + 0.1f); float p1 = 0f, p2 = 0f, p3 = 0f; Bas lp = default, lp2 = default;
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R;
            p1 += f / R; p2 += f * 1.004f / R; p3 += f * 0.996f / R;
            float o = (p1 - Mathf.Floor(p1)) + (p2 - Mathf.Floor(p2)) + (p3 - Mathf.Floor(p3)) - 1.5f;
            float ouvre = Mathf.Min(1f, t * 25f) * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(t / 0.25f));
            float e = Mathf.Min(1f, t * 60f) * (t < dur ? 1f : Mathf.Max(0f, 1f - (t - dur) / 0.1f));
            d[j] += v * e * lp2.Pas(lp.Pas(o, 0.05f + 0.4f * ouvre), 0.1f + 0.5f * ouvre);
        }
    }
    static void Cymbale(float[] d, int s0, float v, float dur)
    {
        Bande b = default; b.Regler(7500f, 0.7f); float prev = 0f; int n = N(dur);
        for (int i = 0; i < n; i++) { int j = (s0 + i) % d.Length; float t = (float)i / R, x = Bruit(), hp = x - prev; prev = x; d[j] += v * (hp * 0.5f + b.Pas(x)) * Mathf.Exp(-t * 4f / dur) * Mathf.Min(1f, t * 800f); }
    }
    /// Choc de métal : partiels inharmoniques, très courts.
    static void Metal(float[] d, int s0, float v, float f)
    {
        float[] m = { 1f, 2.76f, 5.4f, 8.93f }, a = { 1f, .6f, .4f, .25f }; int n = N(0.3f);
        for (int i = 0; i < n; i++) { int j = (s0 + i) % d.Length; float t = (float)i / R, s = 0f; for (int k = 0; k < 4; k++) s += a[k] * Mathf.Sin(2f * Mathf.PI * f * m[k] * t) * Mathf.Exp(-t * (22f + 14f * k)); d[j] += v * (s + (i < 30 ? Bruit() * .6f : 0f)); }
    }
    /// Choc de plastique creux (coque d'aspirateur-robot).
    static void Plastique(float[] d, int s0, float v)
    {
        float[] m = { 380f, 910f, 1730f, 2800f }, a = { 1f, .7f, .45f, .25f }; int n = N(0.3f); Bas lp = default;
        for (int i = 0; i < n && s0 + i < d.Length; i++) { float t = (float)i / R, s = 0f; for (int k = 0; k < 4; k++) s += a[k] * Mathf.Sin(2f * Mathf.PI * m[k] * t) * Mathf.Exp(-t * (28f + 12f * k)); d[s0 + i] += v * (s * 0.8f + lp.Pas(Bruit(), 0.2f) * Mathf.Exp(-t * 70f) * 2f); }
    }
    static void Bip(float[] d, int s0, float f, float dur, float v)
    {
        int n = N(dur);
        for (int i = 0; i < n && s0 + i < d.Length; i++) { float t = (float)i / R, e = Mathf.Min(1f, t * 400f) * Mathf.Min(1f, (dur - t) * 300f); d[s0 + i] += v * e * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3f * t)); }
    }

    /// Aspirateur : turbine, air, brosse. regime 0..1,3 (vitesse du moteur), air 0..1,5 (débit), selon u = 0..1.
    static float[] Aspirateur(float dur, Courbe regime, Courbe air, float brosse, float sifflet, float debris = 0f)
    {
        var d = new float[N(dur)]; var ph = new float[11]; float[] amp = { 0, 1f, .55f, .35f, .2f, .15f, .2f, .6f, .15f, .1f, .25f };   // raie des 7 pales
        Bande a1 = default, a2 = default, sf = default, br = default, ch = default; Bas lp = default, wob = default; float phB = 0f;
        a2.Regler(2600f, 2f); br.Regler(1500f, 1.5f); ch.Regler(4800f, 1.2f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / R, u = (float)i / d.Length, rg = Mathf.Max(0f, regime(u)), ai = Mathf.Max(0f, air(u));
            float w = 1f + wob.Pas(Bruit(), 0.0005f) * 3f;
            float fm = (60f + 380f * rg) * w;
            if ((i & 31) == 0) { a1.Regler(700f + 900f * Mathf.Min(1.5f, ai), 0.8f); sf.Regler(2400f + 1400f * rg, 14f); }
            float s = 0f;
            for (int k = 1; k <= 10; k++) { float fk = fm * k; if (fk > 10000f) break; ph[k] += fk / R; if (ph[k] > 1f) ph[k] -= 1f; s += amp[k] * Mathf.Sin(2f * Mathf.PI * ph[k]); }
            float x = Bruit();
            float souffle = (a1.Pas(x) * 1.2f + a2.Pas(x) * 0.5f) * ai;
            float charbons = ch.Pas(Bruit()) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * ph[1] * 2f)) * 0.25f * rg;
            phB += 52f / R; if (phB > 1f) phB -= 1f;
            float brossage = (br.Pas(Bruit()) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * phB * 2f)) * 0.5f + lp.Pas(Bruit(), 0.02f) * 2f) * brosse * Mathf.Min(1f, rg * 2f);
            float sif = sf.Pas(Bruit()) * sifflet * 2.5f * rg;
            float deb = debris > 0f && rnd.NextDouble() < debris / R * 25f ? Bruit() * 3f : 0f;
            d[i] = s * 0.22f * rg * Mathf.Min(1f, rg * 1.5f) + souffle + charbons + brossage + sif + deb;
        }
        return d;
    }

    static float[] FabriqueBoss(string nom)
    {
        switch (nom)
        {
            // ---------------------------------------------------------- Ginger
            case "chat_miaou":
                return Normaliser(VoixChat(0.78f, u => u < 0.28f ? Seg(u, 0f, 0.28f, 470f, 730f) : Seg(u, 0.28f, 1f, 730f, 500f),
                    u => u < 0.12f ? Seg(u, 0f, 0.12f, 0.05f, 0.35f) : u < 0.45f ? Seg(u, 0.12f, 0.45f, 0.35f, 1f) : Seg(u, 0.45f, 1f, 1f, 0.12f),
                    u => Mathf.Clamp01(u / 0.07f) * Mathf.Clamp01((1f - u) / 0.28f), 0.15f, 0.05f), .85f);
            case "miaou":
            {   // Ginger en colère : « MRRAAOUH ! » éraillé, qui finit en feulement
                var d = VoixChat(0.95f, u => u < 0.3f ? Seg(u, 0f, 0.3f, 380f, 800f) : Seg(u, 0.3f, 1f, 800f, 430f),
                    u => u < 0.1f ? Seg(u, 0f, 0.1f, 0.05f, 0.4f) : u < 0.4f ? Seg(u, 0.1f, 0.4f, 0.4f, 1f) : Seg(u, 0.4f, 0.85f, 1f, 0.2f),
                    u => Mathf.Clamp01(u / 0.05f) * Mathf.Clamp01((0.82f - u) / 0.12f), 0.6f, 0.15f, 0.045f);
                var o = new float[N(1.35f)]; System.Array.Copy(d, o, d.Length);
                Feule(o, N(0.7f), 0.6f, 0.35f);
                return Normaliser(o, .95f);
            }
            case "chat_aie":
                return Normaliser(VoixChat(0.4f, u => u < 0.25f ? Seg(u, 0f, 0.25f, 850f, 1250f) : Seg(u, 0.25f, 1f, 1250f, 680f),
                    u => u < 0.2f ? Seg(u, 0f, 0.2f, 0.5f, 1f) : Seg(u, 0.2f, 1f, 1f, 0.3f),
                    u => Mathf.Clamp01(u / 0.04f) * Mathf.Clamp01((1f - u) / 0.35f), 0.5f, 0.1f, 0.02f), .85f);
            case "chat_ko":
            {   // long cri qui retombe, puis soupir : Ginger s'effondre
                var d = VoixChat(1.7f, u => Seg(u, 0f, 0.12f, 600f, 780f) * Seg(u, 0.12f, 1f, 1f, 0.3f),
                    u => u < 0.15f ? Seg(u, 0f, 0.15f, 0.3f, 1f) : Seg(u, 0.15f, 1f, 1f, 0.05f),
                    u => Mathf.Clamp01(u / 0.05f) * Mathf.Clamp01((1f - u) / 0.4f), 0.45f, 0.1f, 0.07f);
                var o = new float[N(2.3f)]; System.Array.Copy(d, o, d.Length);
                Bande b = default; b.Regler(900f, 1.5f);
                for (int i = N(1.75f); i < o.Length; i++) { float t = (float)(i - N(1.75f)) / R; o[i] += b.Pas(Bruit()) * 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)); }
                return Normaliser(o, .9f);
            }
            case "chat_mrrp":
            {   // petit « mrrrp » roulé (il bondit)
                var d = VoixChat(0.32f, u => Seg(u, 0f, 0.7f, 320f, 560f), u => Seg(u, 0f, 0.6f, 0.2f, 0.75f),
                    u => Mathf.Clamp01(u / 0.06f) * Mathf.Clamp01((1f - u) / 0.3f) * (u < 0.6f ? 0.55f + 0.45f * Mathf.Sin(u * 0.32f * 2f * Mathf.PI * 28f) : 1f), 0.25f, 0.06f);
                return Normaliser(d, .8f);
            }
            case "chat_grogne":
            {   // grondement « grrrrr… AOU ! »
                Bas am = default; var env = new float[N(1.3f)];
                for (int i = 0; i < env.Length; i++) { float u = (float)i / env.Length; env[i] = 0.6f + 0.4f * Mathf.Abs(am.Pas(Bruit(), 0.01f)) * 6f; }
                var d = VoixChat(1.3f, u => u < 0.68f ? 105f + 12f * Mathf.Sin(u * 17f) : Seg(u, 0.68f, 0.82f, 120f, 430f) * Seg(u, 0.82f, 1f, 1f, 0.8f),
                    u => u < 0.68f ? 0.25f : Seg(u, 0.68f, 0.85f, 0.25f, 0.9f) * Seg(u, 0.85f, 1f, 1f, 0.4f),
                    u => Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.15f) * (u < 0.68f ? 0.7f : 1f), 0.9f, 0.12f, 0.01f);
                for (int i = 0; i < d.Length; i++) d[i] *= env[Mathf.Min(i, env.Length - 1)] > 0f && (float)i / d.Length < 0.68f ? env[i] : 1f;
                return Normaliser(d, .8f);
            }
            case "chat_feule":
            {
                var d = new float[N(0.8f)]; Feule(d, 0, 0.75f, 1f);
                return Normaliser(d, .8f);
            }
            case "chat_griffe":
            {   // trois coups de griffes sur le bois : crissement granuleux
                var d = new float[N(0.45f)];
                foreach (float t0 in new[] { 0f, 0.1f, 0.22f })
                {
                    int s0 = N(t0), n = N(0.075f); Bande b = default;
                    for (int i = 0; i < n && s0 + i < d.Length; i++)
                    {
                        float u = (float)i / n; if ((i & 15) == 0) b.Regler(2400f + 2800f * u, 3f);
                        float grain = rnd.NextDouble() < 0.12 ? Bruit() * 4f : Bruit() * 0.4f;
                        d[s0 + i] += b.Pas(grain) * Mathf.Sin(Mathf.PI * u);
                    }
                }
                return Normaliser(d, .75f);
            }
            case "chat_ronron":
            {   // ronron en boucle : inspiration (24 Hz) puis expiration (27 Hz)
                int n = N(2.2f), f = N(0.12f); var d = new float[n + f]; Bande b = default; b.Regler(280f, 1.3f); Bas lp = default; float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = ((float)i / R) % 2.2f; bool insp = t < 0.95f;
                    float cycle = insp ? Mathf.Sin(Mathf.PI * t / 0.95f) * 0.7f : (t > 1.05f && t < 2.1f ? Mathf.Sin(Mathf.PI * (t - 1.05f) / 1.05f) : 0f);
                    ph += (insp ? 24f : 27f) / R; if (ph > 1f) ph -= 1f;
                    float pulse = Mathf.Exp(-ph * 9f);
                    float x = (0.6f + 0.4f * Bruit()) * pulse;
                    d[i] = (b.Pas(x) * 2.2f + lp.Pas(x, 0.04f) * 1.5f) * Mathf.Max(0f, cycle);
                }
                return Normaliser(Boucler(d, f), .7f);
            }
            case "pot_pop":
            {   // le couvercle du pot de whey saute
                var d = new float[N(0.7f)]; float ph = 0f;
                for (int i = 0; i < N(0.12f); i++) { float t = (float)i / R; ph += (700f - 2600f * t) / R; d[i] += Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 30f) * 0.8f + (i < 80 ? Bruit() : 0f); }
                Grosse(d, 0, 0.9f, 70f, 9f); Plastique(d, N(0.02f), 0.6f); Cymbale(d, 0, 0.15f, 0.4f);
                return Normaliser(d, .9f);
            }

            // ---------------------------------------------------------- Aspiro
            case "aspiro_moteur":
            {   // aspirateur-robot en marche (boucle) : turbine, air, brosse
                int f = N(0.2f); var d = Aspirateur(2.4f + 0.2f, u => 0.8f + 0.03f * Mathf.Sin(u * 13f), u => 0.65f, 0.6f, 0.15f);
                return Normaliser(Boucler(d, f), .7f);
            }
            case "aspiro_aspire":
            {   // aspiration à fond (boucle) : sifflement d'air, débris qui claquent dans le tuyau
                int f = N(0.2f); var d = Aspirateur(2.2f, u => 1.15f, u => 1.3f, 0.3f, 0.5f, 1f);
                return Normaliser(Boucler(d, f), .8f);
            }
            case "aspiro_reveil":
            {   // il se réveille : deux bips, déclic, la turbine monte en régime
                var d = Aspirateur(2.4f, u => Seg(u, 0.18f, 0.8f, 0f, 0.85f), u => Seg(u, 0.25f, 0.9f, 0f, 0.7f), 0.5f, 0.2f);
                for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Clamp01((2.4f - (float)i / R) * 4f);
                Bip(d, N(0.02f), 1568f, 0.08f, 0.35f); Bip(d, N(0.16f), 2093f, 0.12f, 0.35f); Plastique(d, N(0.4f), 0.5f);
                return Normaliser(d, .8f);
            }
            case "aspiro_charge":
            {   // il fonce : la turbine hurle, les roues crissent
                var d = Aspirateur(1.1f, u => Seg(u, 0f, 0.3f, 0.8f, 1.3f), u => Seg(u, 0f, 0.3f, 0.6f, 1.1f) * Seg(u, 0.7f, 1f, 1f, 0.5f), 0.9f, 0.3f);
                for (int i = N(0.04f); i < N(0.45f); i++) { float t = (float)i / R - 0.04f; float f0 = 1750f * (1f + 0.02f * Mathf.Sin(t * 2f * Mathf.PI * 33f)); d[i] += (Mathf.Sin(2f * Mathf.PI * f0 * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * f0 * t)) * 0.25f * Mathf.Sin(Mathf.PI * t / 0.41f); }
                return Normaliser(d, .85f);
            }
            case "aspiro_geyser":
            {   // il recrache tout : grosse bouffée d'air qui siffle en descendant, débris projetés
                var d = Aspirateur(1.4f, u => Seg(u, 0f, 0.1f, 0.9f, 1.25f) * Seg(u, 0.5f, 1f, 1f, 0.7f), u => Seg(u, 0f, 0.05f, 0.4f, 1.6f) * Mathf.Exp(-u * 2.2f), 0.2f, 0.6f, 2f);
                Grosse(d, 0, 0.5f, 60f, 10f);
                return Normaliser(d, .9f);
            }
            case "aspiro_bip":
            {   // annonce d'attaque : bips d'alerte de robot
                var d = new float[N(0.45f)]; Bip(d, 0, 1760f, 0.09f, 0.5f); Bip(d, N(0.13f), 1760f, 0.09f, 0.5f); Bip(d, N(0.26f), 2350f, 0.15f, 0.5f);
                return Normaliser(d, .6f);
            }
            case "aspiro_batterie":
            {   // batterie faible : le moteur ralentit, trois bips qui descendent
                var d = Aspirateur(1.5f, u => Seg(u, 0f, 1f, 0.7f, 0.15f), u => Seg(u, 0f, 1f, 0.5f, 0.05f), 0.3f, 0.1f);
                for (int i = 0; i < d.Length; i++) d[i] *= 0.6f;
                Bip(d, N(0.1f), 1320f, 0.15f, 0.5f); Bip(d, N(0.4f), 990f, 0.15f, 0.5f); Bip(d, N(0.7f), 660f, 0.35f, 0.5f);
                return Normaliser(d, .7f);
            }
            case "aspiro_coup":
            {   // touché : choc de coque en plastique + bip d'erreur
                var d = new float[N(0.6f)]; Plastique(d, 0, 1f);
                int s0 = N(0.1f); for (int i = 0; i < N(0.25f); i++) { float t = (float)i / R; d[s0 + i] += ((Mathf.Repeat(t * 220f, 1f) < 0.5f ? 0.3f : -0.3f) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 30f))) * Mathf.Min(1f, (0.25f - t) * 40f); }
                return Normaliser(d, .85f);
            }
            case "aspiro_choc":
            {
                var d = new float[N(0.3f)]; Plastique(d, 0, 1f); Grosse(d, 0, 0.4f, 80f, 25f);
                return Normaliser(d, .7f);
            }
            case "aspiro_panne":
            {   // K.O. : étincelles, la turbine s'étouffe et tousse, bip triste, la coque retombe
                Bas sp = default;
                var d = Aspirateur(2.9f, u => { float r = Mathf.Pow(Mathf.Clamp01(1f - u / 0.78f), 1.6f) * 1.1f; return r * (sp.Pas(Bruit(), 0.0004f) * 9f > 0.25f ? 0.45f : 1f); },
                                      u => Mathf.Pow(Mathf.Clamp01(1f - u / 0.7f), 2f) * 0.9f, 0.4f, 0.25f);
                for (int k = 0; k < 26; k++) { int s0 = N((float)rnd.NextDouble() * 1.5f); Bande b = default; b.Regler(4500f + 2500f * (float)rnd.NextDouble(), 3f); for (int i = 0; i < N(0.02f) && s0 + i < d.Length; i++) d[s0 + i] += b.Pas(Bruit()) * 2.5f * Mathf.Exp(-(float)i / R * 200f); }
                float ph = 0f; int s1 = N(2.0f);
                for (int i = 0; i < N(0.6f) && s1 + i < d.Length; i++) { float t = (float)i / R; ph += Mathf.Lerp(880f, 220f, t / 0.6f) / R; d[s1 + i] += Mathf.Sin(2f * Mathf.PI * ph) * 0.3f * Mathf.Min(1f, (0.6f - t) * 10f); }
                Plastique(d, N(2.6f), 0.7f); Grosse(d, N(2.6f), 0.4f, 70f, 18f);
                return Normaliser(d, .9f);
            }

            // ---------------------------------------------------------- K.O. et sortie
            case "ko_impact":
            {   // le coup final : énorme impact, cymbale, tintement
                var d = new float[N(2.0f)]; Grosse(d, 0, 1.3f, 34f, 3.2f); Cymbale(d, 0, 0.5f, 1.8f); Cloche(d, 0, 2637f, 0.25f, 3f); Cloche(d, 0, 3520f, 0.15f, 4f);
                return Normaliser(d, .95f);
            }
            case "coup_boss":
            {
                var d = new float[N(0.4f)]; Grosse(d, 0, 0.9f, 55f, 12f); Cymbale(d, 0, 0.12f, 0.25f);
                return Normaliser(d, .85f);
            }
            case "boss_vaincu":
            {   // fanfare de victoire sur le boss : sol-sol-sol, puis grand accord de do, timbales et carillon
                var d = new float[N(3.4f)]; float tr = 0.12f;
                for (int k = 0; k < 3; k++) { foreach (int m in new[] { 67, 74 }) Cuivre(d, N(k * tr), Mtof(m - 12), tr * 0.8f, 0.2f); Grosse(d, N(k * tr), 0.4f, 75f, 14f); }
                foreach (int m in new[] { 48, 55, 60, 64, 67, 72 }) Cuivre(d, N(3 * tr), Mtof(m), 1.6f, 0.14f);
                for (int k = 0; k < 10; k++) Grosse(d, N(3 * tr + 1.2f + k * 0.045f), 0.15f + 0.03f * k, 70f, 10f);
                Grosse(d, N(3 * tr), 0.9f, 45f, 5f); Cymbale(d, N(3 * tr), 0.4f, 2.2f); Cymbale(d, N(3 * tr + 1.7f), 0.3f, 1.4f);
                int[] arp = { 84, 88, 91, 96, 100, 103 };
                for (int k = 0; k < arp.Length; k++) Cloche(d, N(3 * tr + 0.25f + 0.07f * k), Mtof(arp[k]), 0.18f, 3.5f);
                foreach (int m in new[] { 48, 55, 60, 64, 67, 72 }) Cuivre(d, N(3 * tr + 1.7f), Mtof(m), 1.0f, 0.12f);
                return Normaliser(d, .9f);
            }
            case "barriere":
            {   // la barrière saute : craquement, éclats qui tintent, souffle
                var d = new float[N(1.2f)]; Grosse(d, 0, 0.8f, 60f, 8f); Plastique(d, 0, 0.6f);
                for (int k = 0; k < 18; k++) Cloche(d, N(0.02f + (float)rnd.NextDouble() * 0.5f), 1800f + 3500f * (float)rnd.NextDouble(), 0.12f, 14f);
                Bande bp = default; int n = N(0.7f);
                for (int i = 0; i < n; i++) { float u = (float)i / n; bp.Regler(Mathf.Lerp(3000f, 500f, u), 1.4f); d[i] += bp.Pas(Bruit()) * Mathf.Sin(Mathf.PI * u) * 0.5f; }
                return Normaliser(d, .85f);
            }

            case "ecrase":
            {   // on retombe sur la tête de Ginger : « pouf » mou + ressort qui rebondit (boing)
                var d = new float[N(0.6f)]; Grosse(d, 0, 0.7f, 70f, 14f); Plastique(d, 0, 0.25f);
                float ph = 0f; int n = N(0.5f);
                for (int i = 0; i < n; i++) { float t = (float)i / R; ph += (180f + 260f * (1f - Mathf.Exp(-t * 9f)) + 25f * Mathf.Sin(2f * Mathf.PI * 14f * t)) / R; d[i] += 0.5f * Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 6f) * Mathf.Min(1f, t * 300f); }
                return Normaliser(d, .85f);
            }
            case "boss_soin":
            {   // le boss regagne 1 PV : arpège qui monte et scintille
                var d = new float[N(1.2f)]; int[] arp = { 72, 76, 79, 84, 88 };
                for (int k = 0; k < arp.Length; k++) Cloche(d, N(0.07f * k), Mtof(arp[k]), 0.22f, 5f);
                for (int k = 0; k < 8; k++) Cloche(d, N(0.35f + 0.05f * k), Mtof(96 + (k % 3) * 3), 0.06f, 9f);
                return Normaliser(d, .8f);
            }
            case "musique_boss_ginger": return MusiqueGinger();
            case "musique_boss_aspiro": return MusiqueAspiro();
        }
        return FabriqueRat(nom);   // le rat des égouts (ToyAudioRat.cs)
    }

    // ================================================================== musiques de boss (refaites le 25/12/2026)
    // Elles ne doivent rien avoir de commun avec la musique de base (poursuite : 150 bpm, binaire, batterie, basse en scie,
    // lead carré). Ginger = danse macabre orchestrale à 6/8 ; Aspiro = électro « dubstep » en demi-tempo, basse qui wobble.

    /// Corde pincée (Karplus-Strong) : pizzicato (amort bas) ou clavecin (brillant, amort haut).
    static void Pince(float[] d, int s0, float f, float dur, float v, float brill = 0.5f, float amort = 0.995f)
    {
        int L = Mathf.Max(2, Mathf.RoundToInt(R / f)); var buf = new float[L]; Bas lp = default;
        for (int i = 0; i < L; i++) buf[i] = lp.Pas(Bruit(), 0.15f + 0.85f * brill);
        int n = N(dur), k = 0, fin = Mathf.Min(300, n / 3);
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length, k2 = k + 1 == L ? 0 : k + 1;
            float x = buf[k]; buf[k] = amort * 0.5f * (x + buf[k2]); k = k2;
            d[j] += v * x * (i > n - fin ? (float)(n - i) / fin : 1f);
        }
    }
    /// Chœur « ah / oh » : trois scies désaccordées dans les formants d'une voix, attaque lente.
    static void Choeur(float[] d, int s0, float f, float dur, float v, float ouvert = 1f)
    {
        Bande b1 = default, b2 = default, b3 = default;
        b1.Regler(Mathf.Lerp(420f, 760f, ouvert), 5f); b2.Regler(Mathf.Lerp(880f, 1180f, ouvert), 6f); b3.Regler(2650f, 7f);
        float p1 = 0f, p2 = 0f, p3 = 0f; int n = N(dur + 0.45f);
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R, vib = 1f + 0.007f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
            p1 += f * vib / R; p2 += f * 1.006f * vib / R; p3 += f * 0.994f / R;
            float o = (p1 - Mathf.Floor(p1)) + (p2 - Mathf.Floor(p2)) + (p3 - Mathf.Floor(p3)) - 1.5f;
            float e = Mathf.Min(1f, t / 0.3f) * (t < dur ? 1f : Mathf.Max(0f, 1f - (t - dur) / 0.45f));
            d[j] += v * e * (b1.Pas(o) + 0.6f * b2.Pas(o) + 0.3f * b3.Pas(o)) * 3f;
        }
    }
    /// Timbale : peau accordée (fondamentale + partiel 1,5), coup de mailloche.
    static void Timbale(float[] d, int s0, float f, float v, float dec = 2.6f)
    {
        int n = N(1.6f); float ph = 0f, ph2 = 0f; Bas lp = default;
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R, ff = f * (1f + 0.06f * Mathf.Exp(-t * 20f));
            ph += ff / R; ph2 += ff * 1.5f / R;
            d[j] += v * (Mathf.Exp(-t * dec) * (Mathf.Sin(2f * Mathf.PI * ph) + 0.35f * Mathf.Sin(2f * Mathf.PI * ph2) * Mathf.Exp(-t * 4f))
                       + lp.Pas(Bruit(), 0.3f) * Mathf.Exp(-t * 60f) * 1.5f);
        }
    }
    /// Castagnettes : deux claquements de bois très secs.
    static void Castagnettes(float[] d, int s0, float v)
    {
        for (int c = 0; c < 2; c++)
        {
            Bande b = default; b.Regler(c == 0 ? 2300f : 2650f, 3f); int a = s0 + N(c * 0.022f), n = N(0.05f);
            for (int i = 0; i < n; i++) { int j = (a + i) % d.Length; float t = (float)i / R; d[j] += v * (c == 0 ? 0.7f : 1f) * b.Pas(Bruit()) * Mathf.Exp(-t * 140f) * 4f; }
        }
    }

    /// Boss Ginger : DANSE MACABRE à 6/8 (croche = 0,125 s), la mineur harmonique. Pas de batterie : pizzicati de
    /// violoncelle (oum-pa-pa), clavecin qui mène une tarentelle, timbales, castagnettes, chœur dans la 2e moitié, cloches.
    static float[] MusiqueGinger()
    {
        const float cr = 0.125f; const int mes = 16; var d = new float[N(cr * 6 * mes)];
        int[] fond = { 45, 45, 40, 40, 45, 45, 38, 40, 38, 38, 45, 45, 41, 40, 45, 40 };      // la la mi mi la la ré mi | ré ré la la fa mi la mi
        int[][] acc = { new[] { 57, 60, 64 }, new[] { 56, 59, 62, 65 }, new[] { 57, 62, 65 }, new[] { 57, 60, 65 } };
        int[] quelAcc = { 0, 0, 1, 1, 0, 0, 2, 1, 2, 2, 0, 0, 3, 1, 0, 1 };
        int[] mel = {
            76, 75, 76, 72, 69, 72,   76, 75, 76, 81, -1, 76,   74, 73, 74, 71, 68, 71,   74, 76, 74, 71, -1, 68,
            69, 71, 72, 74, 76, 77,   76, 74, 72, 71, 69, -1,   74, 72, 74, 77, 76, 74,   72, 71, 69, 68, -1, 64,
            77, -1, 77, 76, 74, 72,   74, -1, 74, 72, 71, 69,   72, -1, 72, 71, 69, 68,   69, 71, 72, 76, -1, 81,
            77, 76, 77, 81, 77, 72,   80, -1, 76, 74, 71, 68,   69, 72, 76, 81, 76, 72,   68, 71, 74, 76, 80, 83 };
        for (int m = 0; m < mes; m++)
        {
            var a = acc[quelAcc[m]]; bool fort = m >= 8;
            for (int c = 0; c < 6; c++)
            {
                int s = N((m * 6 + c) * cr);
                if (c == 0) Pince(d, s, Mtof(fond[m] - 12), 0.5f, 0.55f, 0.35f, 0.994f);          // violoncelle : oum…
                if (c == 3) Pince(d, s, Mtof(fond[m] - 5), 0.4f, 0.42f, 0.35f, 0.993f);
                if (c == 1 || c == 2 || c == 4 || c == 5)                                            // …pa-pa (altos)
                    foreach (int x in a) Pince(d, s, Mtof(x), 0.16f, 0.09f, 0.55f, 0.985f);
                int n = mel[m * 6 + c];
                if (n > 0)
                {
                    Pince(d, s, Mtof(n), 0.35f, 0.24f, 0.95f, 0.997f);                              // clavecin
                    if (fort) Pince(d, s, Mtof(n + 12), 0.25f, 0.1f, 0.9f, 0.996f);
                }
                if (c == 0 || c == 2 || c == 3 || c == 5) Castagnettes(d, s, c == 0 || c == 3 ? (fort ? 0.2f : 0.13f) : 0.08f);
                if (c == 0 && m % 2 == 0) Timbale(d, s, Mtof(fond[m] - 12), 0.5f);
                if ((m == 7 || m == 15) && c >= 3)                                                  // roulement de timbale en fin de phrase
                    for (int r = 0; r < 4; r++) Timbale(d, s + N(r * cr / 4f), Mtof(40 - 12), 0.12f + 0.04f * (c - 3), 6f);
            }
            if (fort && m % 2 == 0) foreach (int x in acc[quelAcc[m]]) Choeur(d, N(m * 6 * cr), Mtof(x), cr * 12 - 0.2f, 0.05f, 1f);
            if (!fort && m % 4 == 0) Choeur(d, N(m * 6 * cr), Mtof(fond[m] + 12), cr * 24 - 0.3f, 0.04f, 0.15f);   // « ooh » grave
            if (m == 0 || m == 8) foreach (int x in new[] { 93, 100 }) Cloche(d, N(m * 6 * cr), Mtof(x), 0.08f, 2.2f, true);
        }
        return Normaliser(d, .85f);
    }

    /// Filtre d'état variable (passe-bas résonant) : la basse « wobble ».
    struct Svf { float lp, bp; public float Pas(float x, float fc, float amorti) { float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, 3200f) / R); lp += f * bp; float hp = x - lp - amorti * bp; bp += f * hp; return lp; } }
    static void Claque(float[] d, int s0, float v)
    {
        Bande b = default; b.Regler(1400f, 1.1f); int n = N(0.5f);
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R;
            float e = Mathf.Exp(-((t % 0.011f) * 260f)) * (t < 0.033f ? 1f : 0f) + Mathf.Exp(-(t - 0.033f) * 9f) * (t >= 0.033f ? 1f : 0f);
            d[j] += v * b.Pas(Bruit()) * e * 3f;
        }
    }

    /// Boss Aspiro : ÉLECTRO EN DEMI-TEMPO (140 bpm, double-croche ≈ 0,107 s), do mineur. Grosse caisse lourde, une seule
    /// claque par mesure (temps 3), shaker, basse « wobble » (filtre résonant qui bat au rythme du moteur), sub-basse,
    /// tirs laser, bips de robot et turbine qui monte.
    static float[] MusiqueAspiro()
    {
        const float bpm = 140f; float dbl = 60f / bpm / 4f; int mes = 8; var d = new float[N(dbl * 16 * mes)];
        int[][] notes = { new[] { 36, 36 }, new[] { 36, 39 }, new[] { 32, 32 }, new[] { 34, 31 }, new[] { 36, 36 }, new[] { 36, 43 }, new[] { 32, 34 }, new[] { 31, 31 } };
        float[] vitesse = { 2f, 2f, 4f, 3f, 2f, 4f, 6f, 8f };                                    // battements du wobble par temps
        // basse wobble + sub, calculées en continu
        float pa = 0f, pb = 0f, ps = 0f; Svf f1 = default, f2 = default;
        float mesDur = dbl * 16;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / R; int m = Mathf.Min(mes - 1, (int)(t / mesDur)); float tm = t - m * mesDur;
            int moitie = tm < mesDur / 2 ? 0 : 1; float f = Mtof(notes[m][moitie]);
            float temps = tm / (dbl * 4f);
            float lfo = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * temps * vitesse[m]);
            bool trou = tm > dbl * 7.6f && tm < dbl * 8.4f;                                      // la basse se coupe sur la claque
            pa += f / R; pb += f * 1.012f / R; ps += f * 0.5f / R;
            pa -= Mathf.Floor(pa); pb -= Mathf.Floor(pb); ps -= Mathf.Floor(ps);
            float osc = (2f * pa - 1f) + (2f * pb - 1f) + (pa < 0.5f ? 0.6f : -0.6f);
            float fc = 90f + 2300f * lfo * lfo;
            float w = f2.Pas(f1.Pas(osc, fc, 0.35f), fc * 1.1f, 0.6f);
            float e = trou ? 0.15f : Mathf.Min(1f, (tm % (mesDur / 2)) * 200f);
            d[i] += (0.22f * w + 0.32f * Mathf.Sin(2f * Mathf.PI * ps)) * e;
        }
        for (int m = 0; m < mes; m++)
            for (int c = 0; c < 16; c++)
            {
                int s = N((m * 16 + c) * dbl);
                if (c == 0 || c == 10 || (c == 3 && m % 2 == 1)) Grosse(d, s, 1f, 38f, 6f);
                if (c == 8) Claque(d, s, 0.55f);
                if (c == 15 && m % 4 == 3) Claque(d, s, 0.25f);
                Charleston(d, s, c % 2 == 1 ? 0.09f : 0.04f, 160f);                                // shaker sec
                if (c == 14 && m % 2 == 0)
                {   // tir laser
                    float ph = 0f; int n = N(0.18f);
                    for (int i = 0; i < n; i++) { float tt = (float)i / R; ph += (2400f * Mathf.Exp(-tt * 22f) + 180f) / R; d[(s + i) % d.Length] += 0.09f * Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-tt * 10f); }
                }
                if (m >= 4 && (c == 2 || c == 6 || c == 13)) Bip(d, s, Mtof(84 + (c == 6 ? 3 : c == 13 ? 7 : 0) + (m == 7 ? 5 : 0)), 0.05f, 0.06f);
                if (c == 0 && m % 4 == 0) Metal(d, s, 0.12f, 300f);
            }
        // turbine qui monte sur les deux dernières mesures
        int a = N(dbl * 16 * 6); float pt = 0f;
        for (int i = a; i < d.Length; i++) { float u = (float)(i - a) / (d.Length - a); pt += (300f + 1300f * u * u) / R; if (pt > 1f) pt -= 1f; d[i] += (Mathf.Sin(2f * Mathf.PI * pt) + 0.4f * Mathf.Sin(4f * Mathf.PI * pt)) * 0.06f * u; }
        return Normaliser(d, .85f);
    }
}
