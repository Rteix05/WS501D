/*
 ToyAudio — sons et musiques d'OUT! (22/12/2026).
 Tout est SYNTHÉTISÉ par le code au lancement (comme les bips de ToyUIKit) : aucun fichier, aucun droit d'auteur,
 et ça marche en WebGL (pas de filtres audio Unity, pas de PlayScheduled).

 Remplacer un son par un vrai fichier : poser un AudioClip dans Resources/Audio/ avec le MÊME nom
 (ex. Resources/Audio/saut.wav, Resources/Audio/musique_poursuite.ogg) : il est pris à la place du son synthétisé.

 Musiques (en boucle, choisies automatiquement selon l'écran) :
   musique_lobby      96 bpm, la mineur, boîte à musique de nuit (titre, choix du jouet, scores)
   musique_poursuite 150 bpm, ré mineur, basse et batterie qui foncent (partie)
   musique_panique   même tempo, calée sur la poursuite : tic-tac, sirène, toms ; monte quand l'aube approche
   musique_nappe     nappe grave et inquiétante (cinématique d'intro)
 Liste de sons de l'équipe (doc « WR505C », onglet SFX Musique, surtout Pixabay) : la télécharger puis la poser sous ces noms.
 Sons : voir Fabrique() (saut, atterrissage, grappin, clé, coup, cœur, halètement, Aspiro, Ginger, transitions…).
 Branchements : événements des joueurs (Proto25DPlayer), clés (ToyKey), pulsations de panique (ToyPanique),
 passages entre pièces (ToyRoomTransition), écrans (ToyScreens), Aspiro en jeu ; la cinématique appelle Sfx / Boucle.
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(90)]
public partial class ToyAudio : MonoBehaviour
{
    const int R = 22050;                       // fréquence d'échantillonnage des sons synthétisés
    public static float VolumeMusique = 0.42f, VolumeSfx = 0.8f;
    /// Musique imposée (ex. la cinématique) ; null = choix automatique selon l'écran.
    public static string MusiqueForcee;

    static ToyAudio inst;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly List<AudioSource> pool = new List<AudioSource>();
    readonly Dictionary<string, AudioSource> boucles = new Dictionary<string, AudioSource>();
    AudioSource musA, musB, panique;           // deux pistes pour les fondus, plus la couche de panique calée sur la poursuite
    string musiqueCourante; float fondu = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("OUT_Audio").AddComponent<ToyAudio>();
        DontDestroyOnLoad(inst.gameObject);
    }

    void Awake()
    {
        for (int i = 0; i < 14; i++) pool.Add(Source(false));
        musA = Source(true); musB = Source(true); panique = Source(true);
        StartCoroutine(Preparer());
    }
    AudioSource Source(bool boucle)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = boucle; s.spatialBlend = 0f; s.ignoreListenerPause = true; s.volume = 0f;
        return s;
    }

    /// Fabrique les sons un par un (une image chacun) pour ne pas figer le lancement, surtout en WebGL.
    IEnumerator Preparer()
    {
        foreach (var n in new[] { "musique_nappe", "musique_lobby", "coeur", "coeur2", "whoosh" }) { Clip(n); yield return null; }
        foreach (var n in Noms) { Clip(n); yield return null; }
        foreach (var n in new[] { "musique_poursuite", "musique_panique" }) { Clip(n); yield return null; }
        foreach (var n in NomsBoss) { Clip(n); yield return null; }
        foreach (var n in new[] { "musique_boss_ginger", "musique_boss_aspiro" }) { Clip(n); yield return null; }
    }
    static readonly string[] Noms = {
        "saut", "double_saut", "atterrissage", "grappin_tir", "grappin_accroche", "grappin_lache", "grappin_rate", "boost",
        "touche", "cle", "grimpe", "transition", "victoire", "defaite", "halete", "halete2", "aspiro_moteur", "aspiro_reveil",
        "miaou", "tremble", "montee", "boum", "logo", "glissade", "remontage", "tic", "tac", "reveil", "alerte" };

    // ------------------------------------------------------------------ API
    /// Joue un son une fois. hauteur : 1 = normal (petite variation aléatoire pour ne pas lasser).
    public static void Sfx(string nom, float volume = 1f, float hauteur = 1f, float variation = 0.04f)
    {
        if (!inst || volume <= 0.001f) return;
        var c = Clip(nom); if (!c) return;
        AudioSource s = null;
        foreach (var p in inst.pool) if (!p.isPlaying) { s = p; break; }
        if (!s) { s = inst.pool[0]; foreach (var p in inst.pool) if (p.time > s.time) s = p; }      // tous occupés : on reprend le plus avancé
        s.clip = c; s.volume = Mathf.Clamp01(volume * VolumeSfx); s.pitch = hauteur * (1f + Random.Range(-variation, variation)); s.Play();
    }
    /// Son en boucle (moteur d'Aspiro…) : volume 0 = coupé.
    public static void Boucle(string nom, float volume, float hauteur = 1f)
    {
        if (!inst) return;
        if (!inst.boucles.TryGetValue(nom, out var s))
        {
            if (volume <= 0.001f) return;
            s = inst.Source(true); s.clip = Clip(nom); inst.boucles[nom] = s;
        }
        s.volume = Mathf.Clamp01(volume * VolumeSfx); s.pitch = hauteur;
        if (volume > 0.001f && !s.isPlaying && s.clip) { s.time = Random.Range(0f, s.clip.length * .9f); s.Play(); }
        else if (volume <= 0.001f && s.isPlaying) s.Stop();
    }
    public static void CouperBoucles() { if (inst) foreach (var s in inst.boucles.Values) s.Stop(); }

    static AudioClip Clip(string nom)
    {
        if (clips.TryGetValue(nom, out var c)) return c;
        c = Resources.Load<AudioClip>("Audio/" + nom);                       // un vrai fichier remplace le son synthétisé
        if (!c) { var d = Fabrique(nom); if (d != null) { c = AudioClip.Create("OUT_" + nom, d.Length, 1, R, false); c.SetData(d, 0); } }
        clips[nom] = c;
        return c;
    }

    // ------------------------------------------------------------------ pilotage automatique
    readonly HashSet<Proto25DPlayer> branches = new HashSet<Proto25DPlayer>();
    float cleVue = -99f, battPrec; bool battHaut, transPrec, defaitePrec; ToyScreens.Screen ecranPrec = ToyScreens.Screen.Titre;
    ToyAspirateurBoss aspiro; float aspiroCherche;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        // --- musique
        string voulue = MusiqueForcee;
        if (voulue == null)
        {
            var e = ToyScreens.Current;
            if (ToyCinematiqueIntro.EnCours) voulue = ToyIntroPartie.EnCours ? "" : "musique_nappe";   // 29/12 : la musique de l'intro part avec l'image (pas pendant l'écran de chargement), elle est calée sur les plans
            else if (e == ToyScreens.Screen.Jeu || e == ToyScreens.Screen.Pause) voulue = ToyScreens.InLobby ? "musique_lobby" : (ToyBossArene.MusiqueBoss ?? "musique_poursuite");
            else if (e == ToyScreens.Screen.Fin) voulue = "";
            else voulue = "musique_lobby";
        }
        if (voulue != musiqueCourante) ChangerMusique(voulue);
        fondu = Mathf.MoveTowards(fondu, 1f, dt / 1.2f);
        bool boss = voulue != null && voulue.StartsWith("musique_boss");        // apparition du boss : sa musique démarre fort
        bool coupe = ToyScreens.Current == ToyScreens.Screen.Pause || ToyRoomTransition.Playing || (ToyBoss.CinematicPlaying && !boss) || ToyIntroPartie.EnCours;
        float vol = VolumeMusique * (coupe ? 0.45f : 1f) * (ToyDemo.Active ? 0.6f : 1f) * (voulue == "musique_nappe" ? 0.8f : 1f);
        musA.volume = vol * fondu; musB.volume = vol * (1f - fondu); if (fondu >= 1f && musB.isPlaying) musB.Stop();
        // couche de panique : monte dans les 2 dernières minutes, plein pot à la dernière, et sur chaque pulsation
        float pan = 0f;
        if (musiqueCourante == "musique_poursuite" && !ToyScreens.InLobby)
        {
            pan = Mathf.Clamp01((120f - ToyHud.Remaining) / 60f) * 0.75f + ToyPanique.Battement * 0.5f;
            if (ToyHud.Remaining <= 60f) pan = Mathf.Max(pan, 0.9f);
            if (!panique.isPlaying && musA.isPlaying && panique.clip) { panique.Play(); panique.timeSamples = Mathf.Min(musA.timeSamples, panique.clip.samples - 1); }
        }
        else if (panique.isPlaying && panique.volume < 0.01f) panique.Stop();
        panique.volume = Mathf.MoveTowards(panique.volume, Mathf.Clamp01(pan) * vol * fondu, dt * 0.6f);

        // --- sons du jeu
        foreach (var p in Proto25DPlayer.All) if (p && branches.Add(p)) Brancher(p);
        branches.RemoveWhere(p => !p);
        if (glisse.Count > 8) { var morts = new List<Proto25DPlayer>(); foreach (var k in glisse.Keys) if (!k) morts.Add(k); foreach (var k in morts) glisse.Remove(k); }
        if (ToyKey.DerniereT != cleVue) { if (cleVue > -90f || ToyKey.DerniereT > 0f) { if (ToyKey.DerniereT > 0f) Sfx("cle", 0.9f, 1f, 0f); } cleVue = ToyKey.DerniereT; }
        // pulsations de panique : boum-boum sur les deux pics du battement
        float b = ToyPanique.Battement;
        if (!battHaut && b > 0.6f && battPrec <= 0.6f) { battHaut = true; bool fin = ToyHud.Remaining <= 60f; Sfx(Time.unscaledTime - dernierCoeur > 0.22f ? "coeur" : "coeur2", fin ? 1f : 0.8f, 1f, 0f); dernierCoeur = Time.unscaledTime; }
        if (b < 0.45f) battHaut = false;
        battPrec = b;
        if (ToyRoomTransition.Playing && !transPrec) Sfx("transition", 0.7f);
        transPrec = ToyRoomTransition.Playing;
        if (ToyEcransDefaite.Actif && !defaitePrec && !ToyAudioObjets.EstGameOver()) Sfx("defaite", 0.8f, 1f, 0f);   // 30/12 (Adam) : au game over, c'est la voix grave (ToyAudioObjets)
        defaitePrec = ToyEcransDefaite.Actif;
        var ec = ToyScreens.Current;
        if (ec != ecranPrec) { if (ec == ToyScreens.Screen.Fin) { jingle = ToyScreens.Won ? "victoire" : "defaite"; jingleApres = Mathf.Max(jingleApres, Time.unscaledTime + 0.05f); } ecranPrec = ec; }
        if (jingle != null && Time.unscaledTime >= jingleApres) { Sfx(jingle, 0.9f, 1f, 0f); jingle = null; }
        // glissade (front montant), fil de remontage, tic-tac des 10 dernières secondes, réveil à l'aube, alerte quand Aspiro se lance
        foreach (var p in Proto25DPlayer.All) if (p) { bool g = p.IsSliding; glisse.TryGetValue(p, out bool avant); if (g && !avant) Sfx("glissade", ToyDemo.Active ? .3f : .55f); glisse[p] = g; }
        int fils = ToyFilRemontage.Actifs.Count; if (fils > filsPrec) Sfx("remontage", 0.8f); filsPrec = fils;
        bool enPartie = ToyScreens.Current == ToyScreens.Screen.Jeu && !ToyScreens.InLobby && !ToyDemo.Active && !ToyBoss.CinematicPlaying && !ToyIntroPartie.EnCours;
        float rest = ToyHud.Remaining;
        if (enPartie && rest > 0f && rest <= 10f && Mathf.Ceil(rest) != Mathf.Ceil(restPrec)) Sfx(Mathf.CeilToInt(rest) % 2 == 0 ? "tic" : "tac", 0.6f + 0.04f * (10f - rest), 1f, 0f);
        if (rest <= 0f && restPrec > 0f && restPrec < 2f && !ToyDemo.Active) { Sfx("reveil", 0.9f, 1f, 0f); jingleApres = Time.unscaledTime + 1.1f; }   // l'écran de fin peut s'ouvrir dans la même image
        restPrec = rest;
        bool aj = ToyAspirateurBoss.EnJeu; if (aj && !aspiroPrec && ToyScreens.Current == ToyScreens.Screen.Jeu) Sfx("alerte", 0.6f, 1f, 0f); aspiroPrec = aj;
        // moteur d'Aspiro en jeu : plus fort quand il est près de la caméra
        if (Time.unscaledTime > aspiroCherche) { aspiroCherche = Time.unscaledTime + 2f; if (!aspiro) aspiro = FindFirstObjectByType<ToyAspirateurBoss>(); }
        if (!ToyCinematiqueIntro.EnCours)
        {
            float va = 0f;
            if (aspiro && ToyAspirateurBoss.EnJeu && !aspiro.Vaincu && Camera.main && ToyScreens.Current == ToyScreens.Screen.Jeu)
            {
                var pos = aspiro.pivot ? aspiro.pivot.position : aspiro.transform.position;
                va = Mathf.Clamp01(1f - (Vector3.Distance(pos, Camera.main.transform.position) - 1.2f) / 5f) * (ToyAspirateurBoss.EnRechargeStatic ? 0.35f : 0.75f);
            }
            Boucle("aspiro_moteur", va, ToyAspirateurBoss.EnRechargeStatic ? 0.8f : 1f);
        }
        SonsBoss(aspiro);
    }
    string jingle; float jingleApres;
    float dernierCoeur = -9f, restPrec = 999f; int filsPrec; bool aspiroPrec;
    readonly Dictionary<Proto25DPlayer, bool> glisse = new Dictionary<Proto25DPlayer, bool>();

    void ChangerMusique(string nom)
    {
        musiqueCourante = nom;
        (musA, musB) = (musB, musA);               // l'ancienne musique s'efface sur musB pendant que la nouvelle monte sur musA
        fondu = 0f;
        if (string.IsNullOrEmpty(nom)) { musA.Stop(); musA.clip = null; panique.Stop(); return; }
        musA.clip = Clip(nom); musA.time = 0f; if (musA.clip) musA.Play();
        if (nom == "musique_poursuite") { panique.clip = Clip("musique_panique"); panique.volume = 0f; panique.Stop(); }
    }

    void Brancher(Proto25DPlayer p)
    {
        float V() => ToyDemo.Active ? 0.45f : 1f;
        p.Jumped += d => Sfx(d ? "double_saut" : "saut", (d ? 0.75f : 0.6f) * V());
        p.WallJumped += _ => Sfx("saut", 0.6f * V(), 1.15f);
        p.Landed += v => { float k = Mathf.Clamp01((v - 0.6f) / 2.5f); if (k > 0.05f) Sfx("atterrissage", (0.25f + 0.6f * k) * V(), 1.1f - 0.2f * k); };
        p.GrappleFired += _ => Sfx("grappin_tir", 0.6f * V());
        p.GrappleAttached += _ => Sfx("grappin_accroche", 0.7f * V());
        p.GrappleReleased += _ => Sfx("grappin_lache", 0.5f * V());
        p.GrappleMissed += (_, __) => Sfx("grappin_rate", 0.55f * V());
        p.Boosted += () => Sfx("boost", 0.7f * V());
        p.Hurt += () => Sfx("touche", 0.9f * V());
        p.ClimbStarted += () => Sfx("grimpe", 0.6f * V());
        p.Mantled += () => Sfx("saut", 0.4f * V(), 1.3f);
    }

    // ================================================================== synthèse
    static float Mtof(float m) => 440f * Mathf.Pow(2f, (m - 69f) / 12f);
    static int N(float s) => Mathf.CeilToInt(s * R);
    static System.Random rnd = new System.Random(7);
    static float Bruit() => (float)(rnd.NextDouble() * 2.0 - 1.0);

    /// Passe-bande (biquad RBJ) réglable en cours de route.
    struct Bande
    {
        float b0, b2, a1, a2, x1, x2, y1, y2;
        public void Regler(float f, float q)
        {
            float w = 2f * Mathf.PI * Mathf.Clamp(f, 20f, R * 0.45f) / R, al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            b0 = al / a0; b2 = -al / a0; a1 = -2f * Mathf.Cos(w) / a0; a2 = (1f - al) / a0;
        }
        public float Pas(float x) { float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
    }
    /// Passe-bas à un pôle.
    struct Bas { float y; public float Pas(float x, float k) { y += k * (x - y); return y; } }

    static float[] Normaliser(float[] d, float crete = 0.9f)
    {
        float m = 1e-6f; foreach (var x in d) m = Mathf.Max(m, Mathf.Abs(x));
        float k = crete / m; for (int i = 0; i < d.Length; i++) d[i] *= k;
        return d;
    }
    /// Boucle sans clic : la queue (f échantillons) est fondue dans le début.
    static float[] Boucler(float[] d, int f)
    {
        int n = d.Length - f; var o = new float[n];
        for (int i = 0; i < n; i++) o[i] = d[i];
        for (int i = 0; i < f; i++) { float a = (float)i / f; o[i] = d[n + i] * (1f - a) + d[i] * a; }
        return o;
    }
    /// Cloche (boîte à musique) : fondamentale + partiels, décroissance exponentielle. Écrit en boucle si wrap.
    static readonly Dictionary<long, float[]> cloches = new Dictionary<long, float[]>();   // une cloche calculée une fois par hauteur
    static void Cloche(float[] d, int s0, float f, float v, float dec = 4f, bool wrap = false)
    {
        long cle = ((long)Mathf.RoundToInt(f * 10f) << 20) | (long)Mathf.RoundToInt(dec * 100f);
        if (!cloches.TryGetValue(cle, out var w))
        {
            w = new float[N(Mathf.Min(2.5f, 5f / dec))];
            for (int i = 0; i < w.Length; i++)
            {
                float t = (float)i / R, e = Mathf.Exp(-t * dec) * Mathf.Min(1f, t * 400f);
                w[i] = e * (Mathf.Sin(2f * Mathf.PI * f * t) + .35f * Mathf.Sin(2f * Mathf.PI * f * 2.01f * t) * Mathf.Exp(-t * dec * 2f) + .12f * Mathf.Sin(2f * Mathf.PI * f * 3.98f * t) * Mathf.Exp(-t * dec * 3f));
            }
            cloches[cle] = w;
        }
        for (int i = 0; i < w.Length; i++)
        {
            int j = s0 + i; if (j >= d.Length) { if (!wrap) break; j %= d.Length; }
            d[j] += v * w[i];
        }
    }
    static void Grosse(float[] d, int s0, float v, float f0 = 50f, float dec = 9f)
    {
        float ph = 0f; int n = N(0.35f);
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R;
            ph += 2f * Mathf.PI * (f0 + 90f * Mathf.Exp(-t * 30f)) / R;
            d[j] += v * Mathf.Exp(-t * dec) * (Mathf.Sin(ph) + (i < 60 ? .5f * Bruit() : 0f));
        }
    }
    static void Caisse(float[] d, int s0, float v, float dec = 16f)
    {
        float prev = 0f; int n = N(0.25f);
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R, x = Bruit(), hp = x - prev; prev = x;
            d[j] += v * (Mathf.Exp(-t * dec) * hp * .6f + Mathf.Exp(-t * 22f) * .45f * Mathf.Sin(2f * Mathf.PI * 185f * t));
        }
    }
    static void Charleston(float[] d, int s0, float v, float dec = 70f)
    {
        float prev = 0f; int n = N(0.08f);
        for (int i = 0; i < n; i++) { int j = (s0 + i) % d.Length; float x = Bruit(), hp = x - prev; prev = x; d[j] += v * Mathf.Exp(-(float)i / R * dec) * hp; }
    }
    /// Note synthétique : forme 0 = scie filtrée (basse), 1 = carré 25 % (lead), 2 = triangle.
    static void Note(float[] d, int s0, float f, float dur, float v, int forme, float coupure = 0.15f)
    {
        int n = N(dur + 0.04f); float ph = 0f; Bas lp = default;
        for (int i = 0; i < n; i++)
        {
            int j = (s0 + i) % d.Length; float t = (float)i / R;
            ph += f / R; ph -= Mathf.Floor(ph);
            float o = forme == 0 ? 2f * ph - 1f : forme == 1 ? (ph < .25f ? 1f : -.33f) : 4f * Mathf.Abs(ph - .5f) - 1f;
            float e = Mathf.Min(1f, t * 300f) * (t < dur ? Mathf.Lerp(1f, .55f, Mathf.Clamp01(t / dur)) : Mathf.Max(0f, 1f - (t - dur) / 0.04f));
            d[j] += v * e * (forme == 0 ? lp.Pas(o, coupure + .25f * Mathf.Exp(-t * 18f)) : o);
        }
    }

    static float[] Fabrique(string nom)
    {
        switch (nom)
        {
            // ---------------------------------------------------------- musiques
            case "musique_lobby": return MusiqueLobby();
            case "musique_poursuite": return MusiquePoursuite(false);
            case "musique_panique": return MusiquePoursuite(true);
            case "musique_nappe": return Nappe();

            // ---------------------------------------------------------- jeu
            case "saut":
            {   // « boïng » de jouet : triangle qui monte
                var d = new float[N(0.16f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (280f + 380f * Mathf.Min(1f, t / .09f)) / R; d[i] = (4f * Mathf.Abs(ph - Mathf.Floor(ph) - .5f) - 1f) * Mathf.Exp(-t * 16f) * Mathf.Min(1f, t * 500f); }
                return Normaliser(d, .8f);
            }
            case "double_saut":
            {
                var d = new float[N(0.35f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (420f + 560f * Mathf.Min(1f, t / .1f)) / R; d[i] = (4f * Mathf.Abs(ph - Mathf.Floor(ph) - .5f) - 1f) * Mathf.Exp(-t * 14f) * .8f; }
                Cloche(d, N(.05f), 1760f, .35f, 10f); Cloche(d, N(.1f), 2350f, .25f, 12f);
                return Normaliser(d, .8f);
            }
            case "atterrissage":
            {
                var d = new float[N(0.18f)]; float ph = 0f; Bas lp = default;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (55f + 90f * Mathf.Exp(-t * 35f)) / R; d[i] = Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 28f) + lp.Pas(Bruit(), .15f) * Mathf.Exp(-t * 45f) * 1.4f; }
                return Normaliser(d, .9f);
            }
            case "grappin_tir":
            {   // « piou » métallique avec cliquetis de cordelette
                var d = new float[N(0.2f)]; float ph = 0f; Bande bp = default;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, f = 600f + 1700f * Mathf.Min(1f, t / .14f); ph += f / R; bp.Regler(f * 1.5f, 4f);
                    float clic = (Mathf.Repeat(t * 70f, 1f) < .15f) ? 1f : .55f;
                    d[i] = ((2f * (ph - Mathf.Floor(ph)) - 1f) * .35f + bp.Pas(Bruit()) * 1.5f) * Mathf.Exp(-t * 12f) * clic;
                }
                return Normaliser(d, .8f);
            }
            case "grappin_accroche":
            {   // « clink » : partiels inharmoniques d'un crochet en métal
                var d = new float[N(0.45f)];
                float[] fs = { 1850f, 2790f, 4210f, 5600f }; float[] vs = { 1f, .6f, .4f, .2f };
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R, s = 0f; for (int k = 0; k < 4; k++) s += vs[k] * Mathf.Sin(2f * Mathf.PI * fs[k] * t) * Mathf.Exp(-t * (9f + 4f * k)); d[i] = s + (i < 40 ? Bruit() : 0f); }
                return Normaliser(d, .75f);
            }
            case "grappin_lache": case "whoosh": case "transition":
            {   // souffle : bruit filtré qui balaie
                float dur = nom == "grappin_lache" ? .25f : nom == "whoosh" ? .45f : .7f;
                var d = new float[N(dur)]; Bande bp = default;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R, u = t / dur; bp.Regler(Mathf.Lerp(2600f, 450f, u), 1.4f); d[i] = bp.Pas(Bruit()) * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * u); }
                if (nom == "transition") { Cloche(d, N(.25f), Mtof(79), .12f, 5f); Cloche(d, N(.36f), Mtof(86), .1f, 5f); }
                return Normaliser(d, .8f);
            }
            case "grappin_rate":
            {
                var d = new float[N(0.18f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (480f - 260f * (t / .18f)) / R; d[i] = ((ph - Mathf.Floor(ph)) < .5f ? 1f : -1f) * Mathf.Exp(-t * 14f) * .6f; }
                return Normaliser(d, .4f);
            }
            case "boost":
            {   // « zoum » qui monte
                var d = new float[N(0.38f)]; float ph = 0f; Bande bp = default;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, u = t / .38f, f = 260f + 1100f * u * u; ph += f / R; bp.Regler(f * 2f, 2f);
                    d[i] = ((2f * (ph - Mathf.Floor(ph)) - 1f) * .4f * (1f + .3f * Mathf.Sin(t * 2f * Mathf.PI * 30f)) + bp.Pas(Bruit())) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.1f));
                }
                return Normaliser(d, .8f);
            }
            case "touche":
            {   // craquement + couinement qui descend (le jouet se fait mal)
                var d = new float[N(0.42f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, f = (900f - 650f * Mathf.Min(1f, t / .35f)) * (1f + .06f * Mathf.Sin(t * 2f * Mathf.PI * 22f)); ph += f / R;
                    d[i] = ((ph - Mathf.Floor(ph)) < .5f ? .5f : -.5f) * Mathf.Exp(-t * 6f) + Bruit() * Mathf.Exp(-t * 35f) * 1.2f;
                }
                Grosse(d, 0, .8f, 70f, 14f);
                return Normaliser(d, .9f);
            }
            case "cle":
            {   // arpège scintillant do-mi-sol-do
                var d = new float[N(1.0f)];
                int[] m = { 84, 88, 91, 96 };
                for (int k = 0; k < 4; k++) Cloche(d, N(.065f * k), Mtof(m[k]), .5f, 5f);
                Cloche(d, N(.3f), Mtof(103), .2f, 7f);
                return Normaliser(d, .8f);
            }
            case "grimpe":
            {
                var d = new float[N(0.16f)]; Bande bp = default; bp.Regler(2400f, 3f);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; float e = Mathf.Exp(-t * 60f) + .7f * Mathf.Exp(-Mathf.Max(0f, t - .08f) * 60f) * (t > .08f ? 1f : 0f); d[i] = bp.Pas(Bruit()) * e; }
                return Normaliser(d, .6f);
            }
            case "victoire":
            {   // petite fanfare : arpège qui monte puis accord tenu
                var d = new float[N(2.2f)]; int[] m = { 72, 76, 79, 84 };
                for (int k = 0; k < 4; k++) { Note(d, N(.11f * k), Mtof(m[k]), .1f, .35f, 1); Cloche(d, N(.11f * k), Mtof(m[k] + 12), .2f, 6f); }
                foreach (int x in new[] { 72, 76, 79, 84 }) Note(d, N(.5f), Mtof(x), 1.1f, .22f, 1);
                Cloche(d, N(.5f), Mtof(96), .3f, 2.5f);
                return Normaliser(d, .85f);
            }
            case "defaite":
            {   // « wouah wouah wouaaah » : trombone qui descend
                var d = new float[N(2.0f)]; float ph = 0f; Bas lp = default;
                float[] m = { 67, 66, 65, 64 }; float[] dd = { .3f, .3f, .3f, 1.0f };
                float t0 = 0f; int k = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R; while (k < 3 && t > t0 + dd[k] + .04f) { t0 += dd[k] + .04f; k++; }
                    float lt = t - t0, vib = k == 3 ? .03f * Mathf.Sin(lt * 2f * Mathf.PI * 6f) * Mathf.Min(1f, lt * 2f) : 0f;
                    ph += Mtof(m[k] - 12) * (1f + vib) / R;
                    float e = lt < dd[k] ? Mathf.Min(1f, lt * 40f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, lt / dd[k]) * .5f + .3f) : Mathf.Max(0f, 1f - (lt - dd[k]) / .04f);
                    d[i] = lp.Pas(2f * (ph - Mathf.Floor(ph)) - 1f, .08f + .1f * e) * e;
                }
                return Normaliser(d, .6f);
            }

            // ---------------------------------------------------------- cinématique et ambiance
            case "coeur": case "coeur2":
            {   // battement grave (« boum » puis « bam » un peu plus aigu)
                var d = new float[N(0.3f)]; float ph = 0f; Bas lp = default; float f0 = nom == "coeur" ? 42f : 50f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; ph += (f0 + 45f * Mathf.Exp(-t * 25f)) / R; d[i] = Mathf.Sin(2f * Mathf.PI * ph) * Mathf.Exp(-t * 16f) * Mathf.Min(1f, t * 250f) + lp.Pas(Bruit(), .05f) * Mathf.Exp(-t * 30f) * 2f; }
                return Normaliser(d, nom == "coeur" ? .95f : .8f);
            }
            case "halete": case "halete2":
            {   // halètement : souffle filtré sur une voyelle « ha »
                float dur = nom == "halete" ? .26f : .22f; var d = new float[N(dur)]; Bande f1 = default, f2 = default;
                f1.Regler(nom == "halete" ? 900f : 1150f, 5f); f2.Regler(nom == "halete" ? 1500f : 1900f, 6f);
                for (int i = 0; i < d.Length; i++) { float u = (float)i / d.Length, x = Bruit(); d[i] = (f1.Pas(x) + .6f * f2.Pas(x)) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, .6f)), 2f); }
                return Normaliser(d, .7f);
            }
            case "tremble":
            {   // le pot de whey tremble : petits clacs de plastique
                var d = new float[N(1.6f)]; float tc = 0f;
                while (tc < 1.5f) { int s0 = N(tc); Bande bp = default; bp.Regler(1800f + 900f * (float)rnd.NextDouble(), 6f); for (int i = 0; i < N(.04f) && s0 + i < d.Length; i++) d[s0 + i] += bp.Pas(Bruit()) * Mathf.Exp(-(float)i / R * 90f); tc += .05f + .09f * (float)rnd.NextDouble(); }
                Grosse(d, N(.5f), .25f, 60f, 20f); Grosse(d, N(1.1f), .3f, 60f, 20f);
                return Normaliser(d, .7f);
            }
            case "montee":
            {   // montée de tension avant le saut de Ginger (1,35 s, s'arrête net)
                var d = new float[N(1.35f)]; float ph = 0f, ph2 = 0f; Bande bp = default;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, u = t / 1.35f; bp.Regler(400f + 4200f * u * u, 2f);
                    ph += (110f + 500f * u * u) / R; ph2 += (116f + 530f * u * u) / R;
                    d[i] = (bp.Pas(Bruit()) * .8f + (2f * (ph - Mathf.Floor(ph)) - 1f) * .25f + (2f * (ph2 - Mathf.Floor(ph2)) - 1f) * .25f) * u * u;
                }
                return Normaliser(d, .8f);
            }
            case "boum":
            {   // impact du « COURS ! » : grosse caisse énorme + fracas
                var d = new float[N(1.6f)]; float prev = 0f;
                Grosse(d, 0, 1.2f, 38f, 3.5f);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R, x = Bruit(), hp = x - prev; prev = x; d[i] += hp * .5f * Mathf.Exp(-t * 2.8f) + x * .35f * Mathf.Exp(-t * 18f); }
                return Normaliser(d, .95f);
            }
            case "glissade":
            {   // frottement « frrrt » sur le parquet
                var d = new float[N(0.38f)]; Bande bp = default;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R, u = t / .38f; if ((i & 31) == 0) bp.Regler(1700f - 700f * u, 2.5f); d[i] = bp.Pas(Bruit()) * (1f + .4f * Mathf.Sin(t * 2f * Mathf.PI * 45f)) * Mathf.Min(1f, t * 60f) * (1f - u); }
                return Normaliser(d, .6f);
            }
            case "remontage":
            {   // clé de jouet qu'on remonte : cliquetis de cliquet qui accélère, puis petit ressort
                var d = new float[N(1.1f)]; float tc = 0f, ec = .11f;
                while (tc < .85f) { int s0 = N(tc); Bande bp = default; bp.Regler(3200f, 7f); for (int i = 0; i < N(.03f) && s0 + i < d.Length; i++) { float t = (float)i / R; d[s0 + i] += (bp.Pas(Bruit()) * 1.4f + .3f * Mathf.Sin(2f * Mathf.PI * 1900f * t)) * Mathf.Exp(-t * 140f); } tc += ec; ec = Mathf.Max(.045f, ec * .9f); }
                float ph = 0f; for (int i = N(.88f); i < d.Length; i++) { float t = (float)(i - N(.88f)) / R; ph += (500f + 200f * Mathf.Sin(t * 2f * Mathf.PI * 18f)) / R; d[i] += Mathf.Sin(2f * Mathf.PI * ph) * .35f * Mathf.Exp(-t * 14f); }
                return Normaliser(d, .75f);
            }
            case "tic": case "tac":
            {   // tic-tac de réveil (bois et métal)
                var d = new float[N(0.08f)]; Bande bp = default; bp.Regler(nom == "tic" ? 2600f : 1900f, 8f);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R; d[i] = bp.Pas(Bruit()) * Mathf.Exp(-t * 110f) * 2f + Mathf.Sin(2f * Mathf.PI * (nom == "tic" ? 1320f : 990f) * t) * Mathf.Exp(-t * 80f) * .4f; }
                return Normaliser(d, .8f);
            }
            case "reveil":
            {   // vieux réveil à ressort qui sonne : l'aube est là
                var d = new float[N(1.8f)];
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / R, coup = Mathf.Repeat(t * 22f, 1f), e = Mathf.Exp(-coup * 6f) * Mathf.Clamp01((1.8f - t) / .4f);
                    bool gauche = Mathf.Repeat(t * 11f, 1f) < .5f; float f = gauche ? 2150f : 2580f;
                    d[i] = e * (Mathf.Sin(2f * Mathf.PI * f * t) + .5f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) + .25f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t)) + (coup < .02f ? Bruit() * .5f : 0f);
                }
                return Normaliser(d, .8f);
            }
            case "alerte":
            {   // alerte cartoon « ouin-ouin » : un danger arrive
                var d = new float[N(0.9f)]; float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / R, f = Mathf.Repeat(t * 4.4f, 1f) < .5f ? 988f : 740f; ph += f / R; d[i] = ((ph - Mathf.Floor(ph)) < .5f ? .5f : -.5f) * Mathf.Min(1f, t * 80f) * Mathf.Clamp01((.9f - t) / .1f); }
                return Normaliser(d, .32f);
            }
            case "logo":
            {   // arrivée du logo : accord brillant
                var d = new float[N(1.6f)];
                foreach (int m in new[] { 74, 78, 81, 86 }) Cloche(d, 0, Mtof(m), .3f, 3f);
                Cloche(d, N(.08f), Mtof(93), .2f, 4f);
                Grosse(d, 0, .4f, 55f, 10f);
                return Normaliser(d, .8f);
            }
        }
        return FabriqueBoss(nom);
    }

    // ------------------------------------------------------------------ musiques
    /// Lobby : boîte à musique de nuit, la mineur (Am F C G / Am F C E), 96 bpm, 8 mesures en boucle.
    static float[] MusiqueLobby()
    {
        const float bpm = 96f; float croche = 60f / bpm / 2f; int mes = 8; var d = new float[N(croche * 8 * mes)];
        int[][] acc = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 52, 56, 59 } };
        int[] motif = { 0, 1, 2, 3, 2, 1, 2, 1 };                                  // arpège (3 = octave de la fondamentale)
        int[] melodie = { 76, -1, 74, 72, 71, -1, 72, -1,  74, -1, 72, 69, 67, -1, -1, -1,  72, -1, 71, 72, 74, -1, 76, -1,  71, -1, -1, 68, 71, -1, -1, -1 };   // 4 mesures, répétées
        for (int m = 0; m < mes; m++)
        {
            var a = acc[m];
            for (int c = 0; c < 8; c++)
            {
                int s = N((m * 8 + c) * croche);
                int k = motif[c]; float note = k == 3 ? a[0] + 12 : a[k];
                Cloche(d, s, Mtof(note + 12), .16f, 3.2f, true);
                if (c == 0 || c == 3 || c == 4) Note(d, s, Mtof(a[0] - 12), croche * (c == 0 ? 2.5f : 1f), .22f, 0, .06f);
                if (c == 0 || c == 4) Grosse(d, s, .35f, 48f, 12f);
                if (c == 2 || c == 6) Caisse(d, s, .12f, 30f);
                Charleston(d, s, c % 2 == 0 ? .05f : .03f, 90f);
                int mel = melodie[(m % 4) * 8 + c];
                if (mel > 0 && m >= 2) Cloche(d, s, Mtof(mel + 12), .2f, 2.2f, true);   // la mélodie entre à la 3e mesure
            }
        }
        return Normaliser(d, .85f);
    }

    /// Poursuite (150 bpm, ré mineur : Dm Bb C A), ou sa couche de panique (même longueur, à superposer).
    static float[] MusiquePoursuite(bool couchePanique)
    {
        const float bpm = 150f; float dbl = 60f / bpm / 4f; int mes = 8; var d = new float[N(dbl * 16 * mes)];
        int[] fond = { 38, 34, 36, 33, 38, 34, 36, 33 };
        int[][] gamme = { new[] { 62, 65, 69, 72 }, new[] { 58, 62, 65, 70 }, new[] { 60, 64, 67, 72 }, new[] { 57, 61, 64, 69 } };
        bool[] rythme = { true, false, true, false, true, true, false, true, false, true, false, true, true, false, true, false };
        int[] riff = { 0, 0, 2, 0, 1, 3, 0, 2, 0, 1, 0, 3, 2, 0, 1, 0 };
        for (int m = 0; m < mes; m++)
        {
            int r = fond[m]; var g = gamme[m % 4];
            for (int c = 0; c < 16; c++)
            {
                int s = N((m * 16 + c) * dbl);
                if (couchePanique)
                {
                    Note(d, s, c % 4 == 0 ? 2093f : 1568f, .025f, c % 4 == 0 ? .16f : .09f, 1);          // tic-tac aigu
                    if (c == 0 || c == 8) { Note(d, s, m % 2 == 0 ? 880f : 932f, dbl * 7.5f, .07f, 1); }  // sirène à deux tons
                    if (m % 4 == 3 && c >= 8) Grosse(d, s, .25f + .03f * (c - 8), 90f - 4f * (c - 8), 18f); // roulement de toms
                    if (c % 4 == 2) Caisse(d, s, .06f, 40f);
                    continue;
                }
                if (c % 4 == 0) Grosse(d, s, .8f, 48f, 10f);
                if (c == 4 || c == 12) Caisse(d, s, .5f);
                Charleston(d, s, c % 4 == 2 ? .16f : .07f);
                if (c % 2 == 0) Note(d, s, Mtof(c % 4 == 0 ? r : r + 12), dbl * 1.6f, .45f, 0, .09f);
                if (m >= 2 && rythme[c]) Note(d, s, Mtof(g[riff[c]] + (m >= 4 ? 12 : 0)), dbl * .8f, m >= 4 ? .11f : .14f, 1);
                if (c == 0) foreach (int x in g) Note(d, s, Mtof(x - 12), dbl * 3f, .07f, 0, .2f);   // accord piqué en début de mesure
            }
        }
        return Normaliser(d, couchePanique ? .7f : .85f);
    }

    /// Nappe de la cinématique : ré grave + seconde mineure qui grince, trémolo et vent (boucle de 9,6 s).
    static float[] Nappe()
    {
        int n = N(9.6f), f = N(.5f); var d = new float[n + f]; Bas lp1 = default, lp2 = default; Bande vent = default;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / R;
            float a = lp1.Pas(2f * Mathf.Repeat(Mtof(38) * t, 1f) - 1f + 2f * Mathf.Repeat(Mtof(38) * 1.003f * t, 1f) - 1f, .03f);
            float b = lp2.Pas(2f * Mathf.Repeat(Mtof(51) * t, 1f) - 1f, .04f) * (.35f + .25f * Mathf.Sin(2f * Mathf.PI * t / 9.6f * 2f));
            if ((i & 63) == 0) vent.Regler(500f + 300f * Mathf.Sin(2f * Mathf.PI * t / 4.8f), 3f);
            d[i] = (a * .8f + b * .5f) * (1f + .2f * Mathf.Sin(2f * Mathf.PI * 5f * t)) + vent.Pas(Bruit()) * .25f;
        }
        var o = Boucler(d, f);
        for (int k = 0; k < 4; k++) Cloche(o, N(1.2f + 2.4f * k), Mtof(k % 2 == 0 ? 86 : 87), .06f, 1.5f, true);   // tintement lointain
        return Normaliser(o, .8f);
    }
}
