/*
 ToyAudioObjets — les objets de la map font du bruit quand on s'en approche (30/12/2026, Adam).
 PREMIÈRE MAP (niveau 1 : la maison, de la chambre au jardin). Pour une autre map, ajouter ses objets à la Liste.

 Les objets sont retrouvés par leur nom dans la map (la scène n'est pas modifiée). Chaque objet a une boucle dont
 le volume monte quand un jouet s'approche (rayon en mètres) et qui vient du bon côté (gauche / droite).
   Couloir du bas : lave-linge, radiateur, frigo du couloir de l'étage.
   Cuisine        : robinet de l'évier, marmite, plaques de la cuisinière, frigo.
   Salon          : cheminée, pendule, téléphone perdu qui vibre.
   Jardin         : arroseur (seulement pendant le jet, gouttes pendant l'avertissement), lanterne, gouttière.
 Et le game over : voix grave « Game over » (même voix que le décompte) + coup sourd.
 Sons dans Resources/Audio (obj_*.ogg, voix_gameover, gameover), synthétisés pour le jeu.
*/
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(96)]
public class ToyAudioObjets : MonoBehaviour
{
    class Source
    {
        public string objet, son; public float volume, rayon;
        public Vector3 pos; public bool trouve; public AudioSource src;
        public ParticleSystem jet;          // arroseur : le son suit le jet de particules
    }

    // objet (début du nom dans la map), son, volume, rayon (m)
    static readonly (string, string, float, float)[] Liste =
    {
        ("CI_Buanderie_LaveLinge", "obj_lavelinge", 0.45f, 3.0f),
        ("CI_Radiateur_Fonte",     "obj_radiateur", 0.35f, 2.0f),
        ("N2_Cuisine_Frigo",       "obj_frigo",     0.30f, 2.2f),
        ("N3_Robinet",             "obj_robinet",   0.55f, 2.2f),
        ("N3_Marmite",             "obj_marmite",   0.40f, 2.0f),
        ("N3_Cuisiniere_Plaque",   "obj_plaque",    0.35f, 1.6f),
        ("N3_Frigo",               "obj_frigo",     0.30f, 2.2f),
        ("SAL_Feu",                "obj_feu",       0.60f, 3.5f),
        ("SAL_Horloge",            "obj_horloge",   0.45f, 3.0f),
        ("SAL_Telephone_Perdu",    "obj_telephone", 0.40f, 2.2f),
        ("JD_Lanterne_Deco_Flamme","obj_lanterne",  0.40f, 2.2f),
        ("JD_Maison_Aile_Gouttiere_Regard", "obj_gouttiere", 0.45f, 2.5f),   // l'eau tombe au pied de la descente
        ("Jet_Gouttes",            "obj_arroseur",  0.70f, 4.5f),
        ("Avertissement_Gouttes",  "obj_arroseur_goutte", 0.45f, 3.0f),
    };

    static ToyAudioObjets inst;
    readonly List<Source> sources = new List<Source>();
    float chercheT;
    bool gameOverPrec; float gameOverT = -1f; int gameOverEtape;
    static FieldInfo champKind, champInst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("OUT_AudioObjets").AddComponent<ToyAudioObjets>();
        DontDestroyOnLoad(inst.gameObject);
    }

    void Awake()
    {
        foreach (var (o, s, v, r) in Liste)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = Resources.Load<AudioClip>("Audio/" + s); a.loop = true; a.playOnAwake = false; a.volume = 0f; a.spatialBlend = 0f;
            sources.Add(new Source { objet = o, son = s, volume = v, rayon = r, src = a });
        }
        SceneManager.sceneLoaded += (_, __) => { foreach (var s in sources) { s.trouve = false; s.jet = null; } chercheT = 0f; };
        champKind = typeof(ToyEcransDefaite).GetField("kind", BindingFlags.Instance | BindingFlags.NonPublic);
        champInst = typeof(ToyEcransDefaite).GetField("inst", BindingFlags.Static | BindingFlags.NonPublic);
    }

    static bool EnPartie =>
        ToyScreens.Current == ToyScreens.Screen.Jeu && !ToyScreens.InLobby && !ToyCinematiqueIntro.EnCours && !ToyEcransDefaite.Actif;

    void Chercher()
    {
        var tous = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var s in sources)
        {
            if (s.trouve) continue;
            Bounds b = default; bool ok = false;
            foreach (var t in tous)
            {
                if (!t.name.StartsWith(s.objet) || (t.parent && t.parent.name.StartsWith(s.objet))) continue;
                if (s.objet.EndsWith("Gouttes")) { s.jet = t.GetComponent<ParticleSystem>(); s.pos = t.position; ok = true; break; }
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!ok) { b = r.bounds; ok = true; } else b.Encapsulate(r.bounds); }
            }
            if (ok) { if (!s.objet.EndsWith("Gouttes")) s.pos = b.center; s.trouve = true; }
        }
    }

    void Update()
    {
        GameOver();
        bool jeu = EnPartie;
        if (jeu && (chercheT -= Time.unscaledDeltaTime) <= 0f) { chercheT = 2f; Chercher(); }
        float calme = (ToyBoss.CinematicPlaying || ToyRoomTransition.Playing || ToyIntroPartie.EnCours) ? 0.5f : 1f;
        float boss = ToyBossArene.MusiqueBoss != null ? 0.8f : 1f;
        var joueurs = Proto25DPlayer.All;
        foreach (var s in sources)
        {
            float cible = 0f, pan = 0f;
            if (jeu && s.trouve && s.src.clip)
            {
                float best = float.MaxValue; float dxBest = 0f;
                foreach (var p in joueurs)
                {
                    if (!p) continue;
                    Vector3 d = s.pos - p.transform.position; float dist = Mathf.Sqrt(d.x * d.x + d.y * d.y * 0.25f);
                    if (dist < best) { best = dist; dxBest = -d.x; }            // X Blender = −x Unity : objet à droite si dxBest > 0
                }
                float k = Mathf.Clamp01(1f - best / s.rayon); cible = s.volume * k * k * calme * boss;
                pan = Mathf.Clamp(dxBest / s.rayon, -1f, 1f) * 0.7f;
                if (s.jet) cible *= s.jet.isEmitting ? 1f : 0f;                // l'arroseur ne fait du bruit que s'il crache
            }
            s.src.volume = Mathf.MoveTowards(s.src.volume, cible, Time.unscaledDeltaTime * (s.jet ? 4f : 1.2f));
            s.src.panStereo = Mathf.Lerp(s.src.panStereo, pan, Time.unscaledDeltaTime * 6f);
            if (s.src.volume > 0.001f) { if (!s.src.isPlaying) { s.src.time = Random.Range(0f, s.src.clip.length * 0.9f); s.src.Play(); } }
            else if (s.src.isPlaying) s.src.Stop();
        }
    }

    /// Game over : coup sourd tout de suite, puis la voix grave quand « GAME OVER » claque à l'écran.
    void GameOver()
    {
        bool go = EstGameOver();
        if (go && !gameOverPrec) { gameOverT = 0f; gameOverEtape = 0; }
        if (go && gameOverT >= 0f)
        {
            gameOverT += Time.unscaledDeltaTime;
            if (gameOverEtape == 0) { ToyAudio.Sfx("gameover", 1f, 1f, 0f); gameOverEtape = 1; }
            if (gameOverEtape == 1 && gameOverT >= 0.25f) { ToyAudio.Sfx("voix_gameover", 1f, 1f, 0f); gameOverEtape = 2; }
        }
        gameOverPrec = go;
    }

    /// Écran GAME OVER affiché (et pas la simple reprise) ? Lu aussi par ToyAudio pour ne pas jouer le « wah-wah » par-dessus la voix.
    public static bool EstGameOver()
    {
        if (!ToyEcransDefaite.Actif || champKind == null || champInst == null) return false;
        var e = champInst.GetValue(null); return e != null && champKind.GetValue(e).ToString() == "GameOver";
    }
}
