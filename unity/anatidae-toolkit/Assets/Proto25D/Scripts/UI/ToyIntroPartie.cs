/*
 ToyIntroPartie — écran de chargement façon Fortnite + présentation de la map façon Fall Guys (18/12/2026).

 1. CHARGEMENT : illustration plein écran qui avance doucement (Resources/UI/Chargement/*), logo, nom de la partie,
    mission, une ASTUCE au hasard, barre de progression et têtes des joueurs (« PRÊT »). Affiché au lancement du jeu,
    à chaque rechargement de la scène (recommencer, game over) et au « JOUER » du lobby.
 2. TRANSITION : bandes de couleur qui balayent l'écran.
 3. SURVOL (une vraie partie seulement, pas le tuto) : comme la présentation d'une manche de Fall Guys, la caméra part
    de l'ARRIVÉE (fond du jardin) et remonte toute la maison jusqu'au DÉPART (chambre), en regardant vers l'arrivée.
    Elle s'arrête sur les deux boss : l'aspirateur-robot qui dort sous le canapé du salon (ses yeux rouges s'allument)
    et Ginger, sorti de son pot de whey sur le plan de travail de la cuisine. Bandeau en bas à gauche (pièce + mission),
    carte de boss. B1 (ou Entrée, Espace, F, un bouton du téléphone) : passer.
 4. DÉCOMPTE : la caméra rejoint les jouets, « 3, 2, 1, COURS ! », puis les jouets sont libérés.

 Pendant 1 à 4 : jouets figés (Proto25DPlayer.Frozen), HUD caché et chrono arrêté (ToyBoss.CinematicPlaying).
 La caméra est pilotée par ToyCameraBlender34.CinePos/CineRot/CineFov/CineWeight.
 Coordonnées des plans : X Blender le long du couloir (Unity x = −X).
 CHAPITRE 2 (30/12/2026, mode « 2 · LA DÉCHETTERIE » du lobby) : son propre chargement (titre, mission, astuces) et son
 propre survol. Depuis le 01/01/2027, rien ne divulgâche les égouts : le premier survol ne montre que la rue et le camion
 (« Hulo est dans sa benne »). Le survol des égouts (LancerEgouts) est joué à l'arrivée en bas, après la chute : Hulo dans
 son carton, le Rat King sur son estrade, puis les salles et leurs sous-boss jusqu'aux jouets.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(70)]
public class ToyIntroPartie : MonoBehaviour
{
    enum Phase { Off, Chargement, Volet, Survol, Retour, Decompte }
    static ToyIntroPartie inst;
    Phase phase = Phase.Off;
    float phaseT, chargeMin = 2.2f, progres;
    bool enchainer;              // après le chargement : survol puis décompte
    int art = -1, astuce;
    float tSurvol, survolTotal; int segPrec = -1;
    string piece = ""; float pieceT;
    Plan bossPlan; float bossT; float coupeK = -1f;

    /// Une présentation (chargement, survol ou décompte) est en cours : le chrono ne tourne pas.
    public static bool EnCours => inst && inst.phase != Phase.Off;
    /// Décompte en cours (le HUD réapparaît).
    public static bool Decompte => inst && inst.phase == Phase.Decompte;
    /// Durée du survol (s) sans pause sur les boss
    public static float VitesseSurvol = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyIntroPartie").AddComponent<ToyIntroPartie>();
        DontDestroyOnLoad(inst.gameObject);
        inst.Show(2.4f, false);                                                // premier lancement : chargement jusqu'au lobby
    }

    /// Écran de chargement seul (rechargement de scène, retour au titre).
    public static void Charger() { if (inst) inst.Show(1.6f, false); }
    /// Nouvelle partie : chargement (s'il n'est pas déjà affiché), puis survol de la map et décompte.
    public static void Lancer()
    {
        if (!inst) return;
        if (inst.phase == Phase.Chargement) { inst.enchainer = true; inst.chargeMin = Mathf.Max(inst.chargeMin, 2.2f); return; }
        inst.Show(2.2f, true);
    }

    void Show(float min, bool thenFly)
    {
        egouts = false;
        if (phase != Phase.Chargement) { phaseT = 0f; progres = 0f; art = -1; astuce = Random.Range(0, 1000); }
        phase = Phase.Chargement; chargeMin = min; enchainer = thenFly;
    }

    // ------------------------------------------------------------------ boucle
    void Update()
    {
        if (phase == Phase.Off) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); phaseT += dt;
        switch (phase)
        {
            case Phase.Chargement:
            {
                bool pret = Proto25DPlayer.All.Count > 0 && Camera.main && (ToyScreens.InLobby || ToyScreens.InGame || ToyDemo.Active || ToyScreens.Current == ToyScreens.Screen.Titre);
                float cible = pret && phaseT >= chargeMin ? 1f : Mathf.Min(0.92f, phaseT / Mathf.Max(0.5f, chargeMin) * 0.92f);
                progres = Mathf.MoveTowards(progres, cible, dt * (cible >= 1f ? 1.6f : 0.55f));
                if (enchainer) Bloquer(true);
                if (pret && progres >= 1f && phaseT >= chargeMin + 0.25f)
                {
                    if (enchainer && ToyScreens.InGame && !ToyDemo.Active) { phase = Phase.Volet; phaseT = 0f; }
                    else { Liberer(); phase = Phase.Off; }
                }
                break;
            }
            case Phase.Volet:                                                    // bandes qui couvrent l'écran, puis le survol commence derrière
                Bloquer(true);
                if (phaseT >= 0.38f) { DebutSurvol(); phase = Phase.Survol; phaseT = 0f; }
                break;
            case Phase.Survol:
                Bloquer(true);
                MajSurvol(dt);
                if (phaseT > 1.0f && Passer()) FinSurvol();
                break;
            case Phase.Retour:                                                   // la caméra de jeu reprend la main en douceur
                Bloquer(true);
                ToyCameraBlender34.CineWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseT / 0.9f));
                if (phaseT >= 0.9f) { ToyCameraBlender34.CineWeight = 0f; phase = Phase.Decompte; phaseT = 0f; }
                break;
            case Phase.Decompte:
                Proto25DPlayer.Frozen = true; ToyBoss.CinematicPlaying = false;
                if (phaseT >= 2.4f) { Liberer(); phase = Phase.Off; }
                break;
        }
    }

    static void Bloquer(bool on) { Proto25DPlayer.Frozen = on; ToyBoss.CinematicPlaying = on; }
    void Liberer()
    {
        Proto25DPlayer.Frozen = false; ToyBoss.CinematicPlaying = false; ToyCameraBlender34.CineWeight = 0f;
        ApercuBoss(null);
        egouts = false;
        ToyHud.Relancer();
    }

    static bool BD(string n) { bool v; try { v = Input.GetButtonDown(n); } catch { v = false; } return v || ToyPhones.ButtonDown(n); }
    static bool Passer() => BD("P1_B1") || BD("P2_B1") || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)
                            || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetMouseButtonDown(0);

    // ------------------------------------------------------------------ plans du survol (de l'arrivée au départ)
    public struct Plan
    {
        public float X, sol, z, recul, haut, derriere, fov, pause, duree;
        public string piece, boss, sousTitre;
        public bool coupe;           // vers le plan suivant : coupe cachée par un balayage (un mur entre les deux)
        public Plan(float X, float sol, float z, float recul, float haut, float derriere, float fov, float duree, string piece, float pause = 0f, string boss = null, string sousTitre = null, bool coupe = false)
        { this.X = X; this.sol = sol; this.z = z; this.recul = recul; this.haut = haut; this.derriere = derriere; this.fov = fov; this.duree = duree; this.piece = piece; this.pause = pause; this.boss = boss; this.sousTitre = sousTitre; this.coupe = coupe; }
        public Vector3 Pos => new Vector3(-X + derriere, sol + haut, z + recul);
        public Vector3 Vise => boss == "HULO" ? new Vector3(-X, sol + 0.12f, z - 0.14f) : new Vector3(-X, sol + 0.22f, z);   // Hulo : par-dessus le bord du carton
    }

    /// Plans du survol, de l'ARRIVÉE (jardin) au DÉPART (chambre). duree = temps pour aller au plan suivant.
    public static readonly Plan[] Plans =
    {
        new Plan(71.5f, -2.60f, -2.15f, 2.6f, 1.40f, 1.5f, 55f, 1.4f, "L'ARRIVÉE"),
        new Plan(63.0f, -2.60f, -2.15f, 2.6f, 1.40f, 1.5f, 55f, 1.4f, "LE JARDIN"),
        new Plan(55.0f, -2.60f, -2.15f, 2.5f, 1.45f, 1.5f, 55f, 1.3f, "LE SALON"),
        new Plan(49.5f, -1.90f, -2.15f, 3.4f, 0.50f, 0.0f, 60f, 1.0f, "LE SALON", 1.6f),   // plan large : les 3 clés du salon (table basse, au-dessus du grappin, cheminée)
        new Plan(48.6f, -2.60f, -2.15f, 1.5f, 0.55f, 0.6f, 48f, 0.9f, "LE SALON", 2.0f, "ASPIRO", "l'aspirateur-robot dort sous le canapé… pour l'instant", true),
        new Plan(40.6f, -1.70f, -2.15f, 1.2f, 0.45f, 0.5f, 48f, 1.2f, "LA CUISINE", 2.0f, "CE POT EST SUSPECT…", "il vient de bouger… non ?"),
        new Plan(33.0f, -2.60f, -2.15f, 2.6f, 1.50f, 1.5f, 55f, 0.9f, "LA CUISINE", 0f, null, null, true),
        new Plan(22.0f, -2.60f, -2.15f, 2.4f, 1.20f, 1.5f, 55f, 0.9f, "LE COULOIR D'EN BAS", 0f, null, null, true),
        new Plan(13.5f, -1.30f, -2.15f, 2.2f, 1.40f, 1.0f, 55f, 0.9f, "L'ESCALIER", 0f, null, null, true),
        new Plan( 9.8f,  0.00f, -2.15f, 1.7f, 1.00f, 0.5f, 55f, 0.9f, "LE COULOIR", 0f, null, null, true),
        new Plan( 3.5f,  0.00f, -0.38f, 2.4f, 1.30f, 1.5f, 55f, 1.3f, "LA CHAMBRE"),
    };

    /// Plans du survol du CHAPITRE 2, de l'ARRIVÉE (repaire du Rat King) au DÉPART (début de la rue).
    public static readonly Plan[] PlansChap2 =
    {
        // 01/01/2027 : la rue seulement (pas les égouts ni leurs boss : ce serait divulgâcher le lore)
        new Plan( 98.0f, -2.60f, -2.15f, 2.6f, 1.40f, 1.5f, 55f, 1.4f, "LA RUE"),
        new Plan( 84.0f, -2.60f, -2.15f, 4.2f, 1.60f, 2.8f, 52f, 1.2f, "LA RUE", 2.6f, "LE CAMION POUBELLE", "Hulo est dans sa benne : rattrape-le !"),
    };

    /// 01/01/2027 : survol des ÉGOUTS, joué quand les jouets y arrivent (après la chute du carton) : d'abord Hulo et le Rat King
    /// au fond du repaire, puis on remonte les salles jusqu'aux jouets, sur le quai du collecteur.
    public static readonly Plan[] PlansEgouts =
    {
        new Plan(230.3f, -7.50f, -2.40f, 0.70f, 0.72f, 0.12f, 34f, 1.0f, "LE REPAIRE", 3.6f, "HULO", "il pleure dans son carton, au fond du repaire", true),
        new Plan(225.9f, -7.50f, -2.15f, 1.7f, 0.50f, 0.5f, 44f, 0.9f, "LE REPAIRE", 3.6f, "RAT KING", "il croit que Hulo a fait chasser les rats", true),
        new Plan(201.0f, -7.00f, -2.15f, 2.8f, 1.60f, 1.6f, 55f, 0.9f, "LE TERRITOIRE DU RAT KING", 0f, null, null, true),
        new Plan(180.7f, -7.20f, -2.15f, 2.4f, 0.50f, 1.0f, 50f, 0.9f, "LE RING DE BRUISER", 3.4f, "BRUISER", "le cogneur du gang garde le passage", true),
        new Plan(167.0f, -7.50f, -2.15f, 3.0f, 1.70f, 1.6f, 58f, 0.9f, "LA GRANDE CITERNE", 0f, null, null, true),
        new Plan(145.1f, -7.50f, -2.15f, 1.9f, 0.50f, 0.4f, 46f, 0.9f, "LA DÉCHARGE", 3.2f, "LES RATS DU GANG", "un saut sur la tête et ils sont K.O. !", true),
        new Plan(138.9f, -7.20f, -2.15f, 2.4f, 0.50f, 1.0f, 50f, 0.9f, "L'ATELIER DE RAZOR", 3.2f, "RAZOR", "il veut démonter Hulo pour ses pièces", true),
        new Plan(126.0f, -7.50f, -2.15f, 2.6f, 1.40f, 1.5f, 55f, 0.9f, "LA STATION DE POMPAGE", 0f, null, null, true),
        new Plan(108.5f, -7.50f, -2.15f, 2.6f, 1.40f, 1.5f, 55f, 0.9f, "LE COLLECTEUR"),
    };
    static bool egouts;          // survol des égouts en cours (LancerEgouts)
    /// Arrivée dans les égouts : survol des égouts (Hulo, le Rat King, les salles), puis 3, 2, 1.
    public static void LancerEgouts()
    {
        if (!inst || ToyDemo.Active) return;
        egouts = true; inst.phase = Phase.Volet; inst.phaseT = 0f; Bloquer(true);
    }

    /// La partie se joue au chapitre 2 (départ dans la rue).
    public static bool Chap2 => ToyChapitre2.DepartAuChapitre2 && ToyChapitre2.Present;
    static Plan[] PlansActifs => egouts ? PlansEgouts : Chap2 ? PlansChap2 : Plans;

    /// Plan final : au-dessus des jouets, au départ.
    static Plan PlanDepart()
    {
        if (Chap2 && !egouts) { var d = ToyChapitre2.Instance.departRue; return new Plan(-d.x, d.y - 0.05f, d.z, 1.05f, 1.45f, -0.35f, 50f, 0f, "LE DÉPART"); }
        Vector3 c = Vector3.zero; int n = 0;
        foreach (var p in Proto25DPlayer.All) { c += p.transform.position; n++; }
        if (n == 0) c = new Vector3(-0.3f, 0.3f, -0.38f); else c /= n;
        return new Plan(-c.x, c.y - 0.1f, c.z, 1.05f, 1.45f, -0.35f, 50f, 0f, "LE DÉPART");
    }

    static Plan PlanN(int i) => i < PlansActifs.Length ? PlansActifs[i] : PlanDepart();
    static int NbPlans => PlansActifs.Length + 1;

    /// Pose de la caméra au temps t du survol (pauses comprises). Public pour les tests dans l'éditeur.
    public static void Pose(float t, out Vector3 pos, out Quaternion rot, out float fov, out int seg, out float u)
    {
        seg = 0; u = 0f; float avance = 1f;                                     // 02/01/2027 : la caméra s'approche doucement pendant l'arrêt (égouts)
        for (int i = 0; i < NbPlans - 1; i++)
        {
            var a = PlanN(i);
            if (t < a.pause) { seg = i; u = 0f; avance = t / a.pause; break; }                       // arrêt sur ce plan (boss)
            t -= a.pause;
            if (t < a.duree || i == NbPlans - 2) { seg = i; u = Mathf.Clamp01(t / a.duree); break; }
            t -= a.duree;
        }
        if (PlanN(seg).coupe)
        {
            // coupe : petit travelling sur le plan, balayage, puis on arrive sur le suivant (pas de traversée de mur)
            var a = PlanN(seg); var b = PlanN(seg + 1); var dx = Vector3.right * 0.35f;
            Plan q = u < 0.5f ? a : b; Vector3 off = u < 0.5f ? dx * u : -dx * (1f - u);
            if (q.pause > 0f) off += Vector3.left * q.recul * 0.26f;                 // le sujet à gauche, la fiche à droite
            pos = q.Pos + off; if (egouts && q.pause > 0f) pos = Vector3.Lerp(pos, q.Vise + off, 0.22f * (u < 0.5f ? Mathf.SmoothStep(0f, 1f, avance) : 0f));
            rot = Quaternion.LookRotation(q.Vise + off - pos, Vector3.up); fov = q.fov; return;
        }
        float e = Mathf.SmoothStep(0f, 1f, u) * 0.35f + u * 0.65f;               // un peu d'élan, pas d'arrêt net entre les plans
        var p0 = PlanN(Mathf.Max(0, seg - 1)); var p1 = PlanN(seg); var p2 = PlanN(Mathf.Min(NbPlans - 1, seg + 1)); var p3 = PlanN(Mathf.Min(NbPlans - 1, seg + 2));
        pos = CatmullRom(p0.Pos, p1.Pos, p2.Pos, p3.Pos, e);
        Vector3 vise = CatmullRom(p0.Vise, p1.Vise, p2.Vise, p3.Vise, e);
        rot = Quaternion.LookRotation(vise - pos, Vector3.up);
        fov = Mathf.Lerp(p1.fov, p2.fov, e);
    }
    public static float DureeTotale()
    {
        float d = 0f; for (int i = 0; i < NbPlans - 1; i++) d += PlanN(i).pause + PlanN(i).duree; return d;
    }
    static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * b) + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (-a + 3f * b - 3f * c + d) * t3);
    }

    void DebutSurvol()
    {
        tSurvol = 0f; survolTotal = DureeTotale() / Mathf.Max(0.2f, VitesseSurvol); segPrec = -1; piece = ""; bossPlan = default; bossT = 0f;
        ToyCameraBlender34.CineWeight = 1f;
        if (Chap2 && !egouts && ToyChapitre2.Instance.camion) ToyChapitre2.Instance.camion.Presenter(ToyChapitre2.Instance.departRue);   // le camion attend devant le départ
        MajSurvol(0f);
    }

    void MajSurvol(float dt)
    {
        tSurvol += dt * VitesseSurvol;
        Pose(tSurvol, out var pos, out var rot, out var fov, out int seg, out float u);
        ToyCameraBlender34.CinePos = pos; ToyCameraBlender34.CineRot = rot; ToyCameraBlender34.CineFov = fov; ToyCameraBlender34.CineWeight = 1f;
        var cur = PlanN(seg);
        coupeK = cur.coupe && u > 0f ? u : -1f;
        string p = u < 0.5f ? cur.piece : PlanN(seg + 1).piece;
        if (p != piece) { piece = p; pieceT = 0f; } else pieceT += dt;
        // carte de boss : pendant l'arrêt sur son plan
        bool surBoss = cur.boss != null && u <= 0f;
        if (surBoss) { if (bossPlan.boss != cur.boss) { bossPlan = cur; bossT = 0f; ApercuBoss(cur.boss); } bossT += dt; }
        else if (bossPlan.boss != null) { bossT = -Mathf.Abs(bossT); bossPlan.boss = null; }
        if (!surBoss && (!cur.coupe || u >= 0.5f)) ApercuBoss(null);               // il reste à l'image jusqu'au balayage
        if (tSurvol >= DureeTotale()) FinSurvol();
    }

    void FinSurvol()
    {
        ApercuBoss(null);
        phase = Phase.Retour; phaseT = 0f;
    }

    // ------------------------------------------------------------------ boss montrés pendant le survol
    string bossMontre;
    void ApercuBoss(string boss)
    {
        if (boss == bossMontre) return;
        bossMontre = boss;
        ToyAspirateurBoss.Apercu = boss != null && boss == "ASPIRO";
        ToyRatBoss.Presenter(boss == "RAZOR" || boss == "BRUISER" || boss == "RAT KING" ? boss : null, bossPlan.X);   // 02/01/2027 : ils attaquent devant la caméra
        ToyRatSoldat.Presenter(boss == "LES RATS DU GANG", bossPlan.X);
        ToyCartonJouets.Montrer(boss == "HULO");
        ToyRatBoss.Apercu = boss == "RAT KING";                                        // 01/01/2027 : le Rat King attend sur son estrade (sans sa moto)
        foreach (var b in ToyBoss.All) if (b.kind == ToyBoss.Kind.Chat) b.Apercu(boss == "CE POT EST SUSPECT…");   // Ginger reste caché : seul son pot tremble
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fArchivo, fMono;
    static readonly Dictionary<string, Texture2D> grads = new Dictionary<string, Texture2D>();
    static Texture2D[] arts; static Texture2D logo;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static readonly Color Ink = new Color(.08f, .06f, .12f), Cream = new Color(1f, .97f, .92f), Gold = new Color(1f, .8f, .2f), Teal = new Color(.1f, .75f, .65f),
        Pink = new Color(1f, .3f, .62f), Violet = new Color(.42f, .3f, .85f), Red = new Color(1f, .3f, .38f), Green = new Color(.25f, .85f, .45f);

    static readonly string[] Astuces =
    {
        "Saute sur la tête de Ginger, ou glisse-lui dessus par derrière : il regagne 1 PV toutes les 45 s.",
        "Passe par-dessus Ginger en double saut ou au grappin : il met du temps à se retourner.",
        "Ne reste jamais immobile près de Ginger : il t'attrape, et la nuit recommence depuis le début.",
        "Aspiro, l'aspirateur-robot, dort sous le canapé du salon. Ses yeux rouges, c'est mauvais signe…",
        "Le grappin s'accroche aux points dorés : lâche-le au bon moment pour garder ton élan.",
        "Dans l'escalier, les flèches jaunes te propulsent : laisse-toi glisser jusqu'en bas !",
        "Chaque pièce cache des clés : ramasse-les pour faire grimper ton score.",
        "L'aube arrive vite : chaque seconde qui reste compte dans le score final.",
        "En coop, le fil de remontage ramène celui qui traîne derrière. Restez groupés !",
    };
    static readonly string[] AstucesChap2 =
    {
        // 01/01/2027 : rien sur les égouts ni leurs boss (la chute doit rester une surprise)
        "Dans la rue, la caméra n'attend personne : sors du cadre et c'est OUT !",
        "Un cercle rouge au sol ? Un déchet va tomber dessus : change de place !",
        "Bande orange au sol : le camion jette un encombrant. Appuie sur BAS pour glisser dessous !",
        "Sacs et cartons restent par terre : saute par-dessus. Les canettes roulent et te bousculent !",
        "Tends l'oreille : le hululement de Hulo te dit où il est.",
        "Les clés de Hulo sont tombées du carton : ramasse-les avant que le camion ne les enterre !",
    };
    static readonly string[] AstucesEgouts =
    {
        "Dans la station de pompage, la vanne de la passerelle coupe les jets de vapeur.",
        "Dans la grande citerne, la vanne lance la crue : grimpe vite avant que l'eau monte !",
        "Les rats du gang ? Un saut sur la tête et ils sont K.O. !",
        "Razor, Bruiser, le Rat King : saute-leur sur la tête, ou glisse-leur dessus par derrière !",
        "Les passerelles et les crochets du repaire servent à passer au-dessus du Rat King quand il charge.",
    };
    static string[] AstucesActives => Chap2 ? (ToyChapitre2.Instance && ToyChapitre2.Instance.phase >= ToyChapitre2.Phase.Egouts ? AstucesEgouts : AstucesChap2) : Astuces;

    static void Kit()
    {
        if (fBungee) return;
        fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold");
        var l = new List<Texture2D>(Resources.LoadAll<Texture2D>("UI/Chargement"));
        if (l.Count == 0) { var f = Resources.Load<Texture2D>("UI/Menu/fond-titre"); if (f) l.Add(f); }
        arts = l.ToArray(); logo = Resources.Load<Texture2D>("UI/Menu/logo-out");
    }
    static Texture2D Grad(Color top, Color bottom)
    {
        string k = top + "|" + bottom;
        if (!grads.TryGetValue(k, out var t) || !t)
        {
            t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
            t.Apply(); grads[k] = t;
        }
        return t;
    }
    GUIStyle St(Font f, int size, Color c, TextAnchor a, bool wrap = false)
    {
        string k = (f ? f.name : "-") + size + c + a + wrap;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (!f) s.fontStyle = FontStyle.Bold;
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }
    void T(Rect r, string s, Font f, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false, float ombre = 3f)
    {
        if (ombre > 0) GUI.Label(new Rect(r.x, r.y + ombre, r.width, r.height), s, St(f, size, new Color(0, 0, 0, .5f * c.a), a, wrap));
        GUI.Label(r, s, St(f, size, c, a, wrap));
    }
    void Contour(Rect r, string s, Font f, int size, Color c, float w, TextAnchor a = TextAnchor.MiddleLeft)
    {
        var st = St(f, size, new Color(Ink.r, Ink.g, Ink.b, c.a), a);
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * w, r.y + Mathf.Sin(an) * w, r.width, r.height), s, st); }
        GUI.Label(new Rect(r.x, r.y + w * 1.2f, r.width, r.height), s, st);
        GUI.Label(r, s, St(f, size, c, a));
    }
    static void Box(Rect r, Color c, float rad) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
    /// Parallélogramme (étiquette penchée façon Fall Guys) : rectangle cisaillé.
    static void Penche(Rect r, Color c, float pente = 0.25f)
    {
        var m = GUI.matrix;
        GUI.matrix = m * Matrix4x4.TRS(new Vector3(r.x, r.yMax, 0), Quaternion.identity, Vector3.one) * Shear(-pente) * Matrix4x4.TRS(new Vector3(-r.x, -r.yMax, 0), Quaternion.identity, Vector3.one);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, Vector4.zero);
        GUI.matrix = m;
    }
    static void Sca(float k, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(k, k, 1)) * Matrix4x4.Translate(-(Vector3)p);
    static Matrix4x4 Shear(float k) { var s = Matrix4x4.identity; s.m01 = k; return s; }
    static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
    static float Back(float x) { x = Mathf.Clamp01(x); float c = 1.7f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3) + c * Mathf.Pow(x - 1f, 2); }

    void OnGUI()
    {
        if (phase == Phase.Off) return;
        Kit();
        GUI.depth = -1000;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;
        switch (phase)
        {
            case Phase.Chargement: DessinChargement(W, 1f); break;
            case Phase.Volet: DessinChargement(W, 1f); DessinVolet(W, phaseT / 0.38f, true); break;
            case Phase.Survol:
                DessinSurvol(W);
                if (phaseT < 0.4f) DessinVolet(W, phaseT / 0.4f, false);
                else if (coupeK >= 0.22f && coupeK <= 0.78f) DessinVolet(W, coupeK < 0.5f ? (coupeK - 0.22f) / 0.28f : (coupeK - 0.5f) / 0.28f, coupeK < 0.5f);
                break;
            case Phase.Retour: DessinSurvol(W, 1f - phaseT / 0.5f); break;
            case Phase.Decompte: DessinDecompte(W); break;
        }
        GUI.matrix = m0;
    }

    // ---- 1. chargement (Fortnite) ----
    void DessinChargement(float W, float a)
    {
        if (art < 0) art = arts.Length > 0 ? Random.Range(0, arts.Length) : 0;
        GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture); GUI.color = Color.white;
        if (arts.Length > 0 && arts[art])
        {
            var tx = arts[art]; float z = 1.04f + 0.06f * Mathf.Clamp01(phaseT / 8f);            // lent zoom avant
            float h = 1080 * z, w = h * tx.width / tx.height; if (w < W * z) { w = W * z; h = w * tx.height / tx.width; }
            GUI.DrawTexture(new Rect((W - w) / 2 - phaseT * 4f, (1080 - h) / 2, w, h), tx, ScaleMode.StretchToFill);
        }
        // voiles : haut (logo) et bas (textes)
        GUI.DrawTexture(new Rect(0, 0, W, 220), Grad(new Color(Ink.r, Ink.g, Ink.b, .75f), new Color(Ink.r, Ink.g, Ink.b, 0)));
        GUI.DrawTexture(new Rect(0, 560, W, 520), Grad(new Color(Ink.r, Ink.g, Ink.b, 0), new Color(Ink.r, Ink.g, Ink.b, .94f)));
        GUI.DrawTexture(new Rect(0, 0, 900, 1080), Grad(new Color(Ink.r, Ink.g, Ink.b, .0f), new Color(Ink.r, Ink.g, Ink.b, .0f)));
        if (logo) { float lh = 130, lw = lh * logo.width / logo.height; GUI.DrawTexture(new Rect(40, 26, lw, lh), logo); }

        float e = Back(phaseT * 2.2f), dx = (1f - e) * -120f;
        // étiquette du mode
        var pm = ToyPartyManager.Instance; string mode = pm ? pm.ModeName : "";
        var tag = new Rect(70 + dx, 642, 300, 44); Penche(tag, Gold, 0.3f);
        T(new Rect(tag.x + 22, tag.y, tag.width, tag.height), (Chap2 ? "CHAPITRE 2" : "NIVEAU 1") + (mode.Length > 0 ? " · " + mode : ""), fBungee, 24, Ink, TextAnchor.MiddleLeft, false, 0);
        Contour(new Rect(64 + dx, 690, 1200, 110), Chap2 ? "LA DÉCHETTERIE" : "LA NUIT DE CLIC", fBungee, 92, Cream, 5);
        T(new Rect(72 + dx, 800, 1100, 44), Chap2 ? "Hulo a été jeté dans le camion poubelle : rattrape-le avant qu'il ne disparaisse !" : "Fuis le carton des dons et traverse toute la maison avant l'aube !", fArchivo, 32, new Color(.9f, .87f, 1f));

        // astuce
        var ab = new Rect(70 + dx, 870, 1060, 120); Box(new Rect(ab.x, ab.y + 6, ab.width, ab.height), new Color(0, 0, 0, .35f), 22);
        Box(ab, new Color(.13f, .1f, .26f, .9f), 22); Box(new Rect(ab.x, ab.y, 10, ab.height), Teal, 5);
        T(new Rect(ab.x + 34, ab.y + 14, 300, 30), "ASTUCE", fBungee, 24, Teal, TextAnchor.MiddleLeft, false, 0);
        T(new Rect(ab.x + 34, ab.y + 46, ab.width - 60, 66), AstucesActives[astuce % AstucesActives.Length], fArchivo, 28, Cream, TextAnchor.UpperLeft, true, 0);

        // joueurs (en bas à droite) : tête + PRÊT
        float px = W - 90;
        for (int i = Proto25DPlayer.All.Count - 1; i >= 0; i--)
        {
            var p = Proto25DPlayer.All[i]; var head = Resources.Load<Texture2D>("UI/Head_" + CharIndex(p));
            var r = new Rect(px - 92, 760, 92, 92);
            Box(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), i == 0 ? Red : new Color(.25f, .5f, 1f), 51);
            if (head) GUI.DrawTexture(r, head, ScaleMode.ScaleAndCrop, true, 0, Color.white, Vector4.zero, new Vector4(46, 46, 46, 46));
            bool ok = progres >= 1f || phaseT > 0.6f + i * 0.4f;
            var pr = new Rect(r.x - 14, r.yMax + 8, r.width + 28, 30); Box(pr, ok ? Green : new Color(.3f, .28f, .42f), 15);
            T(pr, ok ? "PRÊT" : "…", fBungee, 18, Ink, TextAnchor.MiddleCenter, false, 0);
            px -= 130;
        }

        // barre de progression
        float bw = 560, bx = W - 70 - bw, by = 950;
        T(new Rect(bx, by - 44, bw, 34), progres >= 1f ? (enchainer ? "EN ATTENTE DES JOUEURS…" : "C'EST PRÊT !") : "CHARGEMENT…", fBungee, 24, Cream, TextAnchor.MiddleLeft, false, 2);
        T(new Rect(bx, by - 44, bw, 34), Mathf.RoundToInt(progres * 100) + " %", fMono, 24, Gold, TextAnchor.MiddleRight, false, 2);
        Box(new Rect(bx, by, bw, 22), new Color(0, 0, 0, .6f), 11);
        Box(new Rect(bx + 3, by + 3, Mathf.Max(16, (bw - 6) * progres), 16), Gold, 8);
        Box(new Rect(bx + 8, by + 5, Mathf.Max(6, (bw - 6) * progres - 14), 4), new Color(1, 1, 1, .5f), 2);
        // petit engrenage (clé de remontage) qui tourne
        var gc = new Vector2(bx - 40, by + 11); var m = GUI.matrix;
        GUI.matrix = m * Matrix4x4.TRS(gc, Quaternion.Euler(0, 0, phaseT * 220f), Vector3.one) * Matrix4x4.Translate(-(Vector3)gc);
        T(new Rect(gc.x - 30, gc.y - 30, 60, 60), "✸", null, 44, Gold, TextAnchor.MiddleCenter, false, 0);
        GUI.matrix = m;
    }

    static int CharIndex(Proto25DPlayer p)
    {
        var sk = p.GetComponent<ToySkin>(); string n = (sk && sk.index >= 0 ? sk.Nom : p.name).ToLowerInvariant();
        if (n.Contains("clic")) return 0; if (n.Contains("kwak") || n.Contains("duck")) return 1; if (n.Contains("banane") || n.Contains("banana")) return 3; return 2;
    }

    // ---- 2. volet : bandes penchées de couleur ----
    void DessinVolet(float W, float k, bool entree)
    {
        Color[] cols = { Gold, Teal, Pink, Violet, Gold, Teal, Pink, Violet, Gold };
        int n = cols.Length; float bandW = (W + 800) / n;
        for (int i = 0; i < n; i++)
        {
            float d = Mathf.Clamp01(k * 1.6f - i * 0.6f / n);            // décalage entre les bandes
            float e = Ease(d);
            float x0 = -400 + i * bandW;
            float off = entree ? (1f - e) * -(W + 1200) : e * (W + 1200);
            Penche(new Rect(x0 + off, -20, bandW + 4, 1120), cols[i], 0.35f);
        }
    }

    // ---- clés : chaque clé visible pendant le survol est repérée (anneau doré qui pulse + « CLÉ ») ----
    void DessinCles(float W, float a)
    {
        var cam = Camera.main; if (!cam) return;
        float sc = Screen.height / 1080f, t = Time.unscaledTime;
        foreach (var k in ToyKey.Tous)
        {
            if (!k || k.Prise || !k.gameObject.activeInHierarchy) continue;
            Vector3 s = cam.WorldToScreenPoint(k.transform.position);
            if (s.z <= 0f) continue;
            var c = new Vector2(s.x / sc, (Screen.height - s.y) / sc);
            if (c.x < 30 || c.x > W - 30 || c.y < 70 || c.y > 880) continue;
            float ph = (t * 1.6f + k.transform.position.x * 0.37f) % 1f;          // les clés ne pulsent pas toutes en même temps
            float r = 46f + 8f * Mathf.Sin(t * 6f);
            Anneau(c, r + 50f * ph, 6f * (1f - ph), new Color(Gold.r, Gold.g, Gold.b, (1f - ph) * a));   // onde qui s'ouvre
            Anneau(c, r + 7f, 16f, new Color(0f, 0f, 0f, .5f * a));
            Anneau(c, r, 7f, new Color(Gold.r, Gold.g, Gold.b, a));
            Box(new Rect(c.x - r + 8, c.y - r + 8, 2 * r - 16, 2 * r - 16), new Color(1f, .85f, .3f, .14f * a), r - 8);
            // étiquette + flèche qui rebondit vers la clé
            float bond = 8f * Mathf.Abs(Mathf.Sin(t * 4f));
            var lr = new Rect(c.x - 80, c.y - r - 92 - bond, 160, 46);
            Box(lr, new Color(Gold.r, Gold.g, Gold.b, a), 23);
            T(lr, "CLÉ !", fBungee, 30, new Color(Ink.r, Ink.g, Ink.b, a), TextAnchor.MiddleCenter, false, 0);
            T(new Rect(c.x - 40, lr.yMax - 10, 80, 44), "▼", null, 34, new Color(Gold.r, Gold.g, Gold.b, a), TextAnchor.MiddleCenter, false, 0);
        }
    }
    static void Anneau(Vector2 c, float r, float ep, Color col)
    {
        GUI.DrawTexture(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, col, new Vector4(ep, ep, ep, ep), new Vector4(r, r, r, r));
    }

    // ---- 3. survol (Fall Guys) ----
    void DessinSurvol(float W, float a = 1f)
    {
        a = Mathf.Clamp01(a); if (a <= 0f) return;
        // bandes de cinéma légères
        GUI.color = new Color(0, 0, 0, .9f * a); GUI.DrawTexture(new Rect(0, 0, W, 54), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, 1026, W, 54), Texture2D.whiteTexture); GUI.color = Color.white;
        DessinCles(W, a);

        // bandeau bas gauche : étiquette verte (pièce) + barre noire (mission)
        float e = Back(Mathf.Min(phaseT, 9f) * 2.5f), x = -40 + (1f - e) * -700;
        int fs = piece.Length > 16 ? 28 : piece.Length > 12 ? 32 : 40;                 // noms longs du chapitre 2 (« LA STATION DE POMPAGE »)
        float tagW = Mathf.Max(360f, St(fBungee, fs, Color.white, TextAnchor.MiddleLeft).CalcSize(new GUIContent(piece)).x + 120f);
        var bar = new Rect(x + tagW - 60f, 900, 1000, 74);
        Penche(new Rect(bar.x, bar.y, bar.width, bar.height), new Color(.06f, .05f, .1f, .92f * a), 0.3f);
        T(new Rect(bar.x + 100, bar.y, bar.width - 200, bar.height), Chap2 || egouts ? (egouts ? "Suis le hululement de Hulo et arrache-le au Rat King !" : "Rattrape le camion poubelle pour sauver Hulo !") : "Fuis le carton des dons et file au jardin avant l'aube !", fArchivo, 27, new Color(1, 1, 1, a), TextAnchor.MiddleLeft, false, 0);
        var ic = new Rect(bar.xMax - 92, bar.y + 7, 60, 60); Box(ic, new Color(Gold.r, Gold.g, Gold.b, a), 30); T(ic, "☀", null, 36, new Color(Ink.r, Ink.g, Ink.b, a), TextAnchor.MiddleCenter, false, 0);
        float pk = Back(pieceT * 3f);
        var tag = new Rect(x, 884, tagW, 106);
        Penche(tag, new Color(Green.r, Green.g, Green.b, a), 0.3f);
        var m = GUI.matrix; Sca(Mathf.Lerp(0.6f, 1f, pk), tag.center);
        Contour(new Rect(tag.x + 70, tag.y, tag.width - 60, tag.height), piece, fBungee, fs, new Color(1, 1, 1, a), 3, TextAnchor.MiddleLeft);
        GUI.matrix = m;

        // en haut à droite : passer
        if (phase == Phase.Survol && phaseT > 1f)
        {
            var sk = new Rect(W - 300, 76, 250, 46); Box(sk, new Color(0, 0, 0, .55f), 23);
            T(sk, "B1 · PASSER ▸", fBungee, 22, new Color(1, 1, 1, .9f), TextAnchor.MiddleCenter, false, 0);
        }

        // carte de boss
        if (bossPlan.boss != null && bossT > 0.2f)
        {
            float k = Back((bossT - 0.2f) * 2.6f), sx = (1f - k) * 900f;
            var card = new Rect(W - 820 + sx, 300, 760, 230);
            var mm = GUI.matrix; Penche(new Rect(card.x + 8, card.y + 12, card.width, card.height), new Color(0, 0, 0, .4f), 0.12f);
            Penche(card, new Color(.13f, .1f, .26f, .94f), 0.12f); Penche(new Rect(card.x, card.y, card.width, 12), Red, 0.12f);
            var bt = new Rect(card.x + 50, card.y + 34, bossPlan.boss == "HULO" ? 205 : 150, 44); Penche(bt, Red, 0.3f); T(new Rect(bt.x + 26, bt.y, bt.width, bt.height), bossPlan.boss.StartsWith("CE POT") ? "???" : bossPlan.boss.StartsWith("LE CAMION") ? "DANGER" : bossPlan.boss == "HULO" ? "À SAUVER" : bossPlan.boss == "LES RATS DU GANG" ? "GANG" : "BOSS", fBungee, 26, Cream, TextAnchor.MiddleLeft, false, 0);
            Contour(new Rect(card.x + 46, card.y + 84, card.width - 60, 90), bossPlan.boss, fBungee, bossPlan.boss.Length > 16 ? 44 : bossPlan.boss.Length > 12 ? 50 : 70, Gold, 4);
            T(new Rect(card.x + 50, card.y + 172, card.width - 80, 40), bossPlan.sousTitre, fArchivo, 28, new Color(.9f, .87f, 1f), TextAnchor.MiddleLeft, false, 0);
            GUI.matrix = mm;
        }
    }

    // ---- 4. décompte ----
    void DessinDecompte(float W)
    {
        float t = phaseT; int n = 3 - Mathf.FloorToInt(t / 0.6f); string s; Color c; float lt;
        if (n >= 1) { s = n.ToString(); c = n == 3 ? Pink : n == 2 ? Gold : Teal; lt = t % 0.6f / 0.6f; }
        else { s = "COURS !"; c = Green; lt = (t - 1.8f) / 0.6f; }
        float k = Back(lt * 3f), fade = 1f - Mathf.Clamp01((lt - 0.75f) / 0.25f);
        var r = new Rect(0, 340, W, 300); var m = GUI.matrix;
        Sca(Mathf.Lerp(2.2f, 1f, k), r.center);
        Contour(r, s, fBungee, s.Length > 2 ? 150 : 230, new Color(c.r, c.g, c.b, fade), 8, TextAnchor.MiddleCenter);
        GUI.matrix = m;
    }
}
