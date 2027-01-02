/*
 ToyBoss — boss du proto 2,5D avec cinématique d'apparition (11/12/2026).

 • Aspirateur-robot (couloir du bas) : il patrouille au sol, puis fonce sur un jouet qui passe devant lui au même niveau
   (course, puis charge en toupie). Il ne grimpe pas : on lui échappe par le haut. Remplace la boîte provisoire
   « Danger_…_Aspirateur » de la scène Niveau (masquée au lancement, la scène de Rahman n'est pas modifiée).
 • Ginger, le chat (cuisine) : il sort du pot de whey posé sur le plan de travail près du frigo (à la place de
   l'ébauche grise « N3_PotWhey » de la scène Niveau, masquée au lancement), le pot tombe au sol (simple décor ensuite),
   puis il poursuit les jouets dans la cuisine. Il saute sur ce qui est à sa portée (0,6 m) et attaque quand il est
   tout près : COUP DE GRIFFE (−1 PV) si le jouet bouge, mais s'il est ARRÊTÉ au sol, Ginger l'ATTRAPE : game over,
   la partie recommence du début (en versus : griffe seulement).
 Contact = −1 PV et le fil ramène le jouet (solo/coop), OUT! en versus (zone ToyHazard « Danger »). Après un coup,
 le boss marque une pause.

 Combat contre Ginger (18/12/2026) : barre de vie de boss affichée par ToyHud. Ginger réagit moins vite (temps de réaction
 avant de faire demi-tour, ne saute pas sur un jouet en l'air) : on l'esquive en passant au-dessus de lui (grappin, double
 saut). Toutes les 15 s de chasse, il se pose 8 s pour faire sa toilette (REPOS, inoffensif) : une GLISSADE sur lui pendant
 ce repos lui retire 1 PV, et chaque coup ramène la fin du repos à 3 s au plus. À 0 PV : K.O.
 Depuis le 25/12 : on le blesse aussi À TOUT MOMENT en lui retombant dessus (façon Mario : le jouet rebondit) ou en lui
 glissant dessus PAR DERRIÈRE ; pendant le repos, la glissade marche de tous les côtés. Touché hors repos, il est sonné
 1,1 s (inoffensif). Il regagne 1 PV toutes les 45 s s'il est blessé, et rien d'autre ne le soigne.

 Cinématique : quand un jouet atteint « déclencheur » dans la pièce, les jouets sont figés, la caméra (ToyCameraBlender34)
 glisse vers le boss, bandes noires et nom du boss, puis retour au jeu. Une seule fois par session : après une
 réapparition, le boss reprend directement.
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class ToyBoss : MonoBehaviour, IBossBarre
{
    public enum Kind { Aspirateur, Chat }
    public static readonly List<ToyBoss> All = new List<ToyBoss>();
    /// Une cinématique est en cours : jouets figés, pas de défilement ni d'élimination hors cadre.
    public static bool CinematicPlaying { get; set; }
    static ToyBoss cineBoss;

    public Kind kind = Kind.Aspirateur;
    [Header("Présentation")]
    public string nomAffiche = "ASPIRO";
    public string sousTitre = "il aspire tout ce qui traîne";
    public Animator anim;
    [Tooltip("Rotation du modèle pour qu'il regarde dans le sens de la marche (°)")] public float yawOffset = 0f;

    [Header("Pièce (X Blender, le long du couloir)")]
    public float xMin = 22.6f, xMax = 28.5f;
    [Tooltip("X Blender à partir duquel un jouet déclenche l'apparition")] public float declencheur = 21f;
    [Tooltip("Hauteur (Unity) en dessous de laquelle le jouet doit être pour déclencher (étage du dessous)")] public float declencheurHauteurMax = -2.3f;
    [Tooltip("Le jouet doit venir du côté x < déclencheur (sinon x > déclencheur)")] public bool declencheParLaDroite = true;

    [Header("Mouvement (m/s)")]
    public float vitesseMarche = 0.22f;
    public float vitessePoursuite = 0.45f;
    public float vitesseSprint = 0.6f;
    [Tooltip("Au-delà de cette distance, il sprinte pour rattraper")] public float distanceSprint = 1.2f;
    [Tooltip("Distance à laquelle il repère un jouet (aspirateur : au même niveau)")] public float detection = 1.3f;
    [Tooltip("Distance à laquelle il abandonne")] public float abandon = 2.4f;
    [Tooltip("Hauteur qu'il peut sauter (0 = ne grimpe pas)")] public float porteeSaut = 0f;
    public float rayon = 0.08f;

    [Header("Attaque")]
    public float distanceAttaque = 0.32f;
    public float elanAttaque = 0.35f;
    public float dureeAttaque = 0.45f;
    public float pauseApresCoup = 2.5f;
    [Tooltip("Ginger : un jouet arrêté (plus lent que ça, au sol) se fait attraper = game over")] public bool attrapeGameOver = false;
    public float vitesseImmobile = 0.25f;
    [Tooltip("Objets du décor (autres scènes) masqués au lancement : leur nom commence par…")] public string masquerDecor = "";
    public ToyHazard zoneDanger;

    [Header("Combat (barre de vie, repos, glissade)")]
    [Tooltip("Barre de vie de boss, repos régulier et dégâts par glissade (Ginger)")] public bool combat = false;
    public int pvMax = 6;
    [Tooltip("Secondes de chasse entre deux repos")] public float intervalleRepos = 15f;
    [Tooltip("Durée du repos (s) : inoffensif, vulnérable à la glissade")] public float dureeRepos = 8f;
    [Tooltip("Après un coup, il ne reste au plus que ça de repos (s)")] public float reposApresDegat = 3f;
    [Tooltip("Délai entre deux coups (s)")] public float invulnerable = 0.6f;
    [Tooltip("Temps de réaction avant un demi-tour (s) : on peut lui passer par-dessus")] public float reactionDemiTour = 0.55f;
    [Tooltip("Distance (le long du couloir) à laquelle une glissade le touche")] public float porteeGlissade = 0.22f;
    [Tooltip("Retomber sur lui (façon Mario) ou lui glisser dessus par derrière le blesse aussi hors repos")] public bool coupsHorsRepos = true;
    [Tooltip("Il regagne 1 PV toutes les … s quand il est blessé (0 = jamais)")] public float soinIntervalle = 45f;
    [Tooltip("Touché hors repos : sonné (inoffensif) pendant … s")] public float etourdiApresCoup = 1.1f;

    /// Boss dont la barre de vie s'affiche (ToyHud) : en combat, sorti, pas encore oublié après son K.O.
    public static ToyBoss Barre
    {
        get
        {
            if (ToyScreens.InLobby || !ToyScreens.InGame || ToyChapitre2.HorsMaison) return null;
            foreach (var b in All)
                if (b.combat && b.state != State.Dormant && b.state != State.Intro && (b.state != State.Vaincu || b.stateT < 4f)) return b;
            return null;
        }
    }
    public int Pv { get; private set; }
    /// 0..1 : vie affichée (suit Pv en douceur), et part « fantôme » qui descend plus lentement après un coup.
    public float PvLisse { get; private set; } = 1f;
    public float PvFantome { get; private set; } = 1f;
    public float DernierCoup { get; private set; } = -9f;
    /// Dernier PV regagné (ToyHud : la jauge s'allume en vert)
    public float DernierSoin { get; private set; } = -9f;
    /// Dernier coup : true = écrasé par le dessus (sons)
    public bool DernierCoupDessus { get; private set; }
    public bool EnRepos => state == State.Repos;
    public bool Vaincu => state == State.Vaincu;
    /// 0..1 du repos écoulé (pour la jauge de vulnérabilité)
    public float Repos01 => state == State.Repos ? Mathf.Clamp01(reposReste / Mathf.Max(0.01f, dureeRepos)) : 0f;
    /// Secondes avant le prochain repos
    public float AvantRepos => Mathf.Max(0f, intervalleRepos - cycleT);
    public string NomBarre => nomAffiche;
    public int PvMax => pvMax;
    public string TexteRepos => kind == Kind.Chat ? "AU REPOS · GLISSE OU SAUTE-LUI DESSUS !" : "AU REPOS · GLISSE-LUI DESSUS !";
    public string MotRepos => "REPOS";
    /// Ginger est sorti de son pot (intro finie) : sert aux conseils (ToyConseils)
    public bool EnJeu => state != State.Dormant && state != State.Intro;
    public bool Reveille => state != State.Dormant;
    /// Cinématique de K.O. (ToyBossArene) : 0 debout .. 1 couché sur le flanc.
    public float KoBascule { get; set; }
    public string Etat => state.ToString();
    /// Un jouet arrive au mur de la cuisine sans l'avoir réveillé (passé par les étagères) : il sort quand même.
    public void Reveiller()
    {
        if (state != State.Dormant || ToyRoomTransition.Playing || CinematicPlaying) return;
        if (introSeen.Contains(name)) StartActive(); else StartCoroutine(Intro());
    }

    [Header("Cinématique")]
    public Transform pot;            // Ginger : pot de whey (point d'apparition)
    public Animator potAnim;
    public Vector3 cameraDecalage = new Vector3(0.25f, 0.10f, 0.75f);   // (le long du couloir, hauteur, vers la caméra)
    public float cameraFov = 38f;
    public float hauteurVisee = 0.08f;
    public float dureeCinematique = 3.2f;
    public float vitesseCinematique = 1f;

    enum State { Dormant, Intro, Patrouille, Poursuite, Attaque, Pause, Saut, Attrape, Repos, Vaincu }
    State state = State.Dormant;
    static readonly HashSet<string> introSeen = new HashSet<string>();
    /// Nouvelle partie (rechargement de la scène) : les apparitions des boss se rejouent. Un retour au point de reprise les garde.
    public static void ResetIntros() => introSeen.Clear();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { introSeen.Clear(); CinematicPlaying = false; }
    Vector3 R = new Vector3(-1, 0, 0), D = new Vector3(0, 0, -1);
    Vector3 spawnPos, potPos; Quaternion potRot;
    float targetDy; bool afterHit, grab; Proto25DPlayer attackTarget; float gameOver;
    float laneD, vy, stateT, facing = -1f, patrolDir = -1f, attackDir;
    string curAnim;
    Vector3 jumpFrom, jumpTo; float jumpDur;
    float title;                      // 0..1 pour l'affichage du nom
    float cycleT, reposReste, invulJusqua, demiTourT, coupAnimT, survolJusqua, soinT, etourdi; bool cibleEnAir;
    float bars;                       // 0..1 bandes noires

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); if (cineBoss == this) EndCinematic(); }

    void Start()
    {
        spawnPos = transform.position;
        if (pot) { potPos = pot.position; potRot = pot.rotation; }
        laneD = Vector3.Dot(spawnPos, D);
        if (zoneDanger) { zoneDanger.OnHit += OnHitPlayer; zoneDanger.ignorer = Attaquant; }
        if (masquerDecor.Length > 0)                                    // ébauche du décor remplacée par ce boss (ex. N3_PotWhey)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.StartsWith(masquerDecor) && !t.IsChildOf(transform) && (!pot || !t.IsChildOf(pot))) t.gameObject.SetActive(false);
        // (11/12/2026) on ne masque plus l'aspirateur de la scène Niveau : on garde celui de Rahman
        ResetBoss();
    }

    /// Autres boss (aspirateur du salon) : remis à zéro en même temps.
    public static event System.Action ResetAllEvent;
    /// Survol de la map (ToyIntroPartie) : Ginger ne se montre pas (19/12/2026) ; son pot de whey tremble par à-coups,
    /// comme si quelque chose bougeait dedans (« ce pot est suspect… »).
    public void Apercu(bool on)
    {
        if (kind != Kind.Chat || state != State.Dormant || !pot || introSeen.Contains(name)) return;
        if (secoue && !on) pot.SetPositionAndRotation(potPos, potRot);
        secoue = on; secoueT = 0f;
    }
    bool secoue; float secoueT;
    void LateUpdate()
    {
        if (!secoue || !pot) return;
        if (state != State.Dormant) { secoue = false; return; }
        secoueT += Time.deltaTime;
        // à-coups : 0,4 s de tremblement toutes les 0,85 s, de plus en plus fort
        float ph = secoueT % 0.85f, k = ph < 0.4f ? Mathf.Sin(ph / 0.4f * Mathf.PI) : 0f;
        k *= Mathf.Lerp(0.6f, 1.2f, Mathf.Clamp01(secoueT / 2f));
        float a = Mathf.Sin(secoueT * 58f) * 7f * k, b = Mathf.Cos(secoueT * 47f) * 4f * k;
        pot.SetPositionAndRotation(potPos + Vector3.up * (0.008f * k * Mathf.Abs(Mathf.Sin(secoueT * 31f))), potRot * Quaternion.Euler(b, 0f, a));
    }

    public static void ResetAll() { foreach (var b in All) b.ResetBoss(); ResetAllEvent?.Invoke(); }

    void ResetBoss()
    {
        StopAllCoroutines();
        if (cineBoss == this) EndCinematic();
        if (state == State.Attrape) { Proto25DPlayer.Frozen = false; CinematicPlaying = false; }
        gameOver = 0f; secoue = false; KoBascule = 0f;
        transform.position = spawnPos; vy = 0f; facing = -1f; patrolDir = -1f;
        state = State.Dormant; stateT = 0f; title = 0f; bars = 0f;
        Pv = pvMax; PvLisse = PvFantome = 1f; cycleT = 0f; reposReste = 0f; invulJusqua = 0f; demiTourT = 0f; coupAnimT = 0f; DernierCoup = -9f; survolJusqua = 0f;
        soinT = 0f; etourdi = 0f; DernierSoin = -9f;
        if (zoneDanger) zoneDanger.gameObject.SetActive(false);
        bool seen = introSeen.Contains(name);
        if (kind == Kind.Chat)
        {
            if (anim) anim.gameObject.SetActive(seen);                   // caché dans le pot tant qu'il n'est pas sorti
            if (pot)
            {
                if (seen) PotFallen(); else { pot.position = potPos; pot.rotation = potRot; }
                if (potAnim && potAnim.enabled) { potAnim.speed = seen ? 1f : 0f; potAnim.Play("PotSpawn", 0, seen ? 1f : 0f); }
            }
        }
        else Play("Idle");
        if (anim && anim.gameObject.activeSelf) Play("Idle");
        Face();
    }

    // ------------------------------------------------------------------ boucle
    void Update()
    {
        if (ToyScreens.InLobby) return;                                     // jouets dans le salon pour le lobby : le boss ne les voit pas
        if (Proto25DPlayer.All.Count > 0) { R = Proto25DPlayer.All[0].right; D = Proto25DPlayer.All[0].depth; }
        float dt = Time.deltaTime; stateT += dt;
        var party = ToyPartyManager.Instance;

        if (state == State.Dormant) { CheckTrigger(party); return; }
        if (state == State.Intro) return;

        var target = Target(party, out float dist, out float dy); targetDy = target ? dy : 0f;
        cibleEnAir = target && (!target.IsGrounded || target.IsGrappling);
        float s = Along(transform.position);
        // Ginger : un jouet qui lui passe par-dessus (saut, grappin) ne se blesse pas en lui retombant sur le dos
        if (kind == Kind.Chat && target && cibleEnAir && dy > 0.06f && Mathf.Abs(dist) < 0.6f) survolJusqua = Time.time + 0.4f;   // + 0,4 s après la réception
        if (kind == Kind.Chat && zoneDanger && (state == State.Poursuite || state == State.Patrouille || state == State.Saut))
            zoneDanger.gameObject.SetActive(Time.time >= survolJusqua);
        if (combat) Combat(dt);
        switch (state)
        {
            case State.Repos:
                Gravity(dt);
                if (coupAnimT > 0f) { coupAnimT -= dt; Play("HitReact", 0.05f); }
                else Play(reposReste < 0.8f ? "GetUp" : "Groom");
                reposReste -= dt;
                if (reposReste <= 0f) { Go(State.Poursuite); cycleT = 0f; }
                break;
            case State.Vaincu:
                Gravity(dt); Play(stateT < 0.6f ? "Stagger" : "Fall");
                break;
            case State.Patrouille:
                if (target && Mathf.Abs(dist) < detection && SameLevel(dy)) { Go(State.Poursuite); break; }
                if (s <= xMin + rayon + 0.02f) patrolDir = 1f; else if (s >= xMax - rayon - 0.02f) patrolDir = -1f;
                Move(patrolDir, vitesseMarche, dt); Play("Walk");
                break;
            case State.Poursuite:
                if (!target || Mathf.Abs(dist) > abandon || (kind == Kind.Aspirateur && !SameLevel(dy)))
                { Go(kind == Kind.Aspirateur ? State.Patrouille : State.Pause); break; }
                if (kind == Kind.Chat && reactionDemiTour > 0f)
                {
                    // le jouet est passé derrière lui (par-dessus) : il s'arrête net, puis fait demi-tour
                    if (Mathf.Sign(dist) != facing && Mathf.Abs(dist) > 0.02f) demiTourT += dt; else demiTourT = 0f;
                    if (demiTourT > 0f && demiTourT < reactionDemiTour) { Idle("SuddenStop"); break; }
                }
                if (kind == Kind.Chat && Time.time < survolJusqua) { Idle("LookAround"); break; }   // il le regarde passer au-dessus
                if (Mathf.Abs(dist) < distanceAttaque && SameLevel(dy) && !(kind == Kind.Chat && cibleEnAir))
                {
                    attackDir = Mathf.Sign(dist); attackTarget = target;
                    bool versus = party && party.mode == ToyPartyManager.Mode.OutVersus;
                    bool still = target.IsGrounded && target.Velocity.magnitude < vitesseImmobile;
                    if (attrapeGameOver && !versus && still && !target.Invulnerable) { StartGrab(target); break; }
                    Go(State.Attaque); break;
                }
                if (kind == Kind.Chat && dy > porteeSaut + 0.05f && Mathf.Abs(dist) < 0.35f) { Idle("LookAround"); break; }   // trop haut : il guette
                float spd = Mathf.Abs(dist) > distanceSprint ? vitesseSprint : vitessePoursuite;
                if (!Move(Mathf.Sign(dist), spd, dt)) Idle(kind == Kind.Chat ? "LookAround" : "Idle");
                else Play(kind == Kind.Chat ? (spd >= vitesseSprint ? "Sprint" : "Run") : "Run");
                break;
            case State.Attaque:
                Play(kind == Kind.Chat ? "ScratchAttack" : "Attack4_SpinCharge");
                if (stateT < dureeAttaque) Move(attackDir, elanAttaque / dureeAttaque, dt);
                else Go(State.Pause);
                break;
            case State.Pause:
                Gravity(dt);
                if (coupAnimT > 0f) { coupAnimT -= dt; Play("HitReact", 0.05f); }                  // sonné par un coup (dessus, glissade)
                else Idle(kind == Kind.Chat ? (afterHit ? "Groom" : "LookAround") : (afterHit ? "HitReaction" : "Idle"));   // après un coup : il fait sa toilette, on a le temps de fuir
                if (stateT > (etourdi > 0f ? etourdi : afterHit ? pauseApresCoup : 0.8f)) Go(kind == Kind.Aspirateur ? State.Patrouille : State.Poursuite);
                break;
            case State.Attrape:
                if (attackTarget)                                                        // le jouet pend dans la gueule de Ginger
                {
                    Vector3 mouth = transform.position + R * facing * 0.11f + Vector3.up * 0.09f;
                    attackTarget.transform.position = Vector3.Lerp(attackTarget.transform.position, mouth, 1f - Mathf.Exp(-dt * 12f));
                }
                if (stateT > 0.9f) Play("GrabHold");
                if (gameOver <= 0f) ToyEcransDefaite.GameOver("GINGER T'A ATTRAPÉ !", "Ne reste jamais immobile près de lui : il attrape les jouets arrêtés.");
                gameOver = Mathf.Clamp01(stateT / 0.5f);
                // 31/12/2026 : c'est l'écran de game over (ToyEcransDefaite) qui relance le chapitre ou revient au titre
                break;
            case State.Saut:
                float u = Mathf.Clamp01(stateT / jumpDur);
                Vector3 p = Vector3.Lerp(jumpFrom, jumpTo, u); p.y += Mathf.Sin(u * Mathf.PI) * 0.10f;
                transform.position = p; Play("Jump");
                if (u >= 1f) { vy = 0f; Go(State.Poursuite); Play("Landing"); }
                break;
        }
        Face();
    }

    void Go(State st) { state = st; stateT = 0f; afterHit = false; demiTourT = 0f; etourdi = 0f; if (zoneDanger) zoneDanger.gameObject.SetActive(st == State.Patrouille || st == State.Poursuite || st == State.Attaque || st == State.Saut); }
    // ------------------------------------------------------------------ combat (Ginger)
    void Combat(float dt)
    {
        float f = pvMax > 0 ? Pv / (float)pvMax : 0f;
        PvLisse = Mathf.MoveTowards(PvLisse, f, dt * 2.5f);
        if (Time.time - DernierCoup > 0.6f) PvFantome = Mathf.MoveTowards(PvFantome, PvLisse, dt * 0.6f);
        if (state == State.Vaincu || state == State.Attrape) return;

        // soin : 1 PV toutes les « soinIntervalle » secondes tant qu'il est blessé, rien d'autre (25/12/2026)
        if (soinIntervalle > 0f && Pv < pvMax)
        {
            soinT += dt;
            if (soinT >= soinIntervalle) { soinT = 0f; Pv++; DernierSoin = Time.time; ToyAudio.Sfx("boss_soin", 0.8f); }
        }
        else soinT = 0f;

        // coups : glissade (repos : de tous les côtés ; sinon par derrière), ou jouet qui lui retombe dessus
        if (Time.time >= invulJusqua) Coups();
        Retenir();
        if (state == State.Vaincu) return;

        // chasse : toutes les « intervalleRepos » secondes, il se pose (pas en plein saut ni en pleine attaque)
        if (state != State.Repos)
        {
            cycleT += dt;
            if (cycleT >= intervalleRepos && state != State.Saut && state != State.Attaque && state != State.Pause)
            { Go(State.Repos); reposReste = dureeRepos; coupAnimT = 0f; Gravity(dt); }
        }
    }

    /// Le jouet est en train de l'attaquer (il retombe sur lui, ou glisse vers son dos) : la zone de danger l'épargne.
    bool Attaquant(Proto25DPlayer p)
    {
        if (!combat || state == State.Vaincu || state == State.Attrape || state == State.Dormant || state == State.Intro) return false;
        Vector3 q = p.transform.position, me = transform.position;
        float da = Along(q) - Along(me), dy = q.y - me.y;
        if (Ecrase(p, da, dy, 0.04f)) return true;
        return Glisse(p, da, dy, porteeGlissade + 0.06f);
    }
    bool Ecrase(Proto25DPlayer p, float da, float dy, float bas)
        => coupsHorsRepos && !p.IsGrounded && !p.IsGrappling && p.Velocity.y < 0.05f && dy > bas && dy < 0.27f && Mathf.Abs(da) < 0.17f;
    bool Glisse(Proto25DPlayer p, float da, float dy, float portee)
    {
        if (!p.IsSliding || Mathf.Abs(da) > portee || Mathf.Abs(dy) > 0.15f) return false;
        if (state == State.Repos) return true;
        if (!coupsHorsRepos) return false;
        // par derrière : le jouet est dans son dos (ou contre lui) et glisse vers lui
        return da * facing < 0.04f && Vector3.Dot(p.Velocity, R) * facing > 0.05f;
    }

    /// Position de chaque jouet à l'image précédente : une chute rapide (ou une image qui saccade) peut traverser
    /// la fenêtre « au-dessus de lui » entre deux images ; on compare donc avant / après.
    readonly Dictionary<Proto25DPlayer, Vector3> avant = new Dictionary<Proto25DPlayer, Vector3>();   // (dy, vy, en l'air)
    void Retenir()
    {
        Vector3 me = transform.position;
        foreach (var p in Proto25DPlayer.All) if (p) avant[p] = new Vector3(p.transform.position.y - me.y, p.Velocity.y, p.IsGrounded ? 0f : 1f);
    }
    bool RetombeDessus(Proto25DPlayer p, float da, float dy)
    {
        if (Ecrase(p, da, dy, 0.06f)) return true;
        if (!coupsHorsRepos || !avant.TryGetValue(p, out var a)) return false;
        // à l'image d'avant il tombait au-dessus de lui ; maintenant il est arrivé à sa hauteur, contre lui
        return a.z > 0.5f && a.y < 0.05f && a.x > 0.06f && dy <= 0.27f && dy > -0.06f && Mathf.Abs(da) < 0.19f;
    }

    void Coups()
    {
        var party = ToyPartyManager.Instance; Vector3 me = transform.position;
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            Vector3 q = p.transform.position;
            float da = Along(q) - Along(me), dy = q.y - me.y;
            bool dessus = RetombeDessus(p, da, dy);
            if (!dessus && !Glisse(p, da, dy, porteeGlissade)) continue;
            Pv = Mathf.Max(0, Pv - 1); DernierCoup = Time.time; DernierCoupDessus = dessus; invulJusqua = Time.time + invulnerable;
            survolJusqua = Time.time + 0.8f;                                          // le jouet a le temps de s'éloigner sans se blesser
            if (zoneDanger) zoneDanger.gameObject.SetActive(false);
            ToyCameraManager.Shake(me, dessus ? 0.011f : 0.008f); ToyCameraManager.Kick(-2f);
            if (dessus) p.Rebondir(0.85f);                                              // façon Mario : on rebondit sur sa tête
            if (Pv <= 0) { Go(State.Vaincu); ToyCameraManager.Shake(me, 0.014f); return; }
            if (state == State.Repos) { reposReste = Mathf.Min(reposReste, reposApresDegat); coupAnimT = 0.45f; curAnim = null; }
            else
            {
                if (state == State.Saut) vy = 0f;
                Go(State.Pause); etourdi = etourdiApresCoup; coupAnimT = 0.45f; curAnim = null;   // sonné : inoffensif un instant
                facing = Mathf.Sign(da); if (facing == 0f) facing = 1f;
            }
            break;
        }
    }

    void Idle(string clip) { Gravity(Time.deltaTime); Play(clip); }
    float Along(Vector3 p) => Vector3.Dot(p, R);
    static bool SameLevel(float dy) => Mathf.Abs(dy) < 0.10f;

    Proto25DPlayer Target(ToyPartyManager party, out float dist, out float dy)
    {
        Proto25DPlayer best = null; float bestD = float.MaxValue; dist = 0f; dy = 0f;
        Vector3 me = transform.position;
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            float s = Along(p.transform.position);
            if (s < xMin - 0.3f || s > xMax + 0.3f) continue;
            float d = s - Along(me), h = p.transform.position.y - me.y;
            if (Mathf.Abs(h) > 1.6f) continue;                            // autre étage
            float score = Mathf.Abs(d) + Mathf.Abs(h) * 2f;
            if (score < bestD) { bestD = score; best = p; dist = d; dy = h; }
        }
        return best;
    }

    void CheckTrigger(ToyPartyManager party)
    {
        if (ToyRoomTransition.Playing) return;                         // d'abord la cinématique de passage de la pièce
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            Vector3 q = p.transform.position;
            if (q.y > declencheurHauteurMax) continue;
            float s = Along(q);
            if (s < xMin - 1.5f || s > xMax + 1.5f) continue;
            float decl = kind == Kind.Chat ? xMin + 0.3f : declencheur;     // Ginger : dès l'entrée dans la cuisine
            if (declencheParLaDroite ? s >= decl : s <= decl)
            {
                if (introSeen.Contains(name) || cineBoss) StartActive();
                else StartCoroutine(Intro());
                return;
            }
        }
    }

    void StartActive()
    {
        if (anim) anim.gameObject.SetActive(true);
        if (kind == Kind.Chat && pot) PotFallen();
        Go(kind == Kind.Aspirateur ? State.Patrouille : State.Poursuite);
    }

    // ------------------------------------------------------------------ déplacement
    /// Avance le long du couloir ; renvoie false si bloqué (mur trop haut, bord de la pièce).
    bool Move(float dir, float speed, float dt)
    {
        facing = dir;
        Vector3 pos = transform.position;
        float s = Along(pos), ns = Mathf.Clamp(s + dir * speed * dt, xMin + rayon, xMax - rayon);
        if (Mathf.Abs(ns - s) < 1e-5f) { Gravity(dt); return false; }
        Vector3 c = pos + Vector3.up * (rayon + 0.02f);
        if (Physics.SphereCast(c, rayon * 0.7f, R * dir, out var h, Mathf.Abs(ns - s) + 0.01f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)
            && Mathf.Abs(h.normal.y) < 0.4f)
        {
            // mur : le chat saute dessus s'il est à sa portée
            if (porteeSaut > 0f && !cibleEnAir && TopAt(pos + R * dir * (h.distance + rayon + 0.05f), pos.y, porteeSaut, out float top) && top > pos.y + 0.03f)
            {
                jumpFrom = pos; jumpTo = new Vector3(0, top, 0) + Flat(pos + R * dir * (h.distance + rayon + 0.06f));
                jumpDur = 0.45f; Go(State.Saut); return true;
            }
            Gravity(dt); return false;
        }
        Vector3 next = pos + R * (ns - s);
        bool ledge = !(TopAt(next, pos.y, 0.05f, out float gy) && gy >= pos.y - 0.02f);
        if (ledge && porteeSaut > 0f && vy == 0f && targetDy > -0.05f && !cibleEnAir)   // (si la cible est plus bas, il saute simplement en bas)
        {
            // bord : le chat franchit le vide s'il y a où atterrir devant (au même niveau ou plus haut, à 0,8 m au plus)
            for (float d = 0.12f; d <= 0.8f; d += 0.04f)
            {
                Vector3 q = pos + R * dir * d;
                float sq = Along(q); if (sq < xMin + rayon || sq > xMax - rayon) break;
                if (TopAt(q, pos.y, porteeSaut, out float top) && top >= pos.y - 0.05f)
                { jumpFrom = pos; jumpTo = new Vector3(q.x, top, q.z); jumpDur = 0.35f + d * 0.25f; Go(State.Saut); return true; }
            }
        }
        if (!ledge) { next.y = gy; vy = 0f; transform.position = next; }
        else { transform.position = new Vector3(next.x, pos.y, next.z); Gravity(dt); }
        return true;
    }
    Vector3 Flat(Vector3 p) => p - D * Vector3.Dot(p, D) + D * laneD - Vector3.up * p.y;

    void Gravity(float dt)
    {
        Vector3 pos = transform.position;
        if (TopAt(pos, pos.y, 0.05f, out float gy) && gy >= pos.y - 0.005f) { pos.y = gy; vy = 0f; transform.position = pos; return; }
        vy -= 6f * dt;
        float ny = pos.y + vy * dt;
        if (TopAt(pos, pos.y, 0.05f, out gy) && ny <= gy) { ny = gy; vy = 0f; }
        transform.position = new Vector3(pos.x, ny, pos.z);
    }

    /// Dessus de la surface sous p, cherché depuis fromY + up (vers le bas). False si le départ est dans un décor.
    static bool TopAt(Vector3 p, float fromY, float up, out float y)
    {
        y = 0f;
        // départ le plus haut possible hors du décor (sous un placard, on redescend par pas de 3 cm)
        float oy = fromY + up + 0.01f;
        while (oy > fromY + 0.02f && Physics.CheckSphere(new Vector3(p.x, oy, p.z), 0.004f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) oy -= 0.03f;
        Vector3 o = new Vector3(p.x, oy, p.z);
        if (Physics.CheckSphere(o, 0.004f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) return false;
        if (!Physics.Raycast(o, Vector3.down, out var h, (oy - fromY) + 4f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) return false;
        y = h.point.y; return true;
    }

    void Face()
    {
        if (!anim) return;
        Vector3 f = R * facing;
        Transform t = anim.transform.parent && anim.transform.parent != transform ? anim.transform.parent : anim.transform;   // le Pivot
        t.rotation = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f) * Quaternion.Euler(0f, 0f, 85f * KoBascule);
    }

    void Play(string clip, float fade = 0.15f)
    {
        if (!anim || !anim.isActiveAndEnabled || curAnim == clip) return;
        curAnim = clip; anim.CrossFadeInFixedTime(clip, fade);
    }

    void StartGrab(Proto25DPlayer p)
    {
        Go(State.Attrape); Play("Grab", 0.08f);
        Proto25DPlayer.Frozen = true; CinematicPlaying = true;               // plus d'élimination ni de défilement
        var rb = p.GetComponent<Rigidbody>(); if (rb) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
    }

    /// Game over : on recharge la partie depuis le début (scène de jeu, puis Niveau et Lumières par Proto25DSceneLoader).
    void RestartGame()
    {
        if (state != State.Attrape) return;
        state = State.Dormant;
        RelancerPartie(gameObject.scene);
    }

    /// Game over (attrapé par Ginger, ou plus de cœurs) : on recharge la partie depuis le début
    /// (scène de jeu, puis Niveau et Lumières par Proto25DSceneLoader).
    public static void RelancerPartie(UnityEngine.SceneManagement.Scene scene)
    {
        Proto25DPlayer.Frozen = false; CinematicPlaying = false; ToyCameraBlender34.CineWeight = 0f;
        ToyKey.Count.Clear();
        ResetIntros(); ToyRoomTransition.ResetSeen();                       // on recommence du début : passages et apparition de Ginger se rejouent
        // 31/12/2026 : on rejoue le chapitre où l'on a perdu (chapitre 2 = départ dans la rue)
        if (ToyEcransDefaite.ChapitrePerdu == 2) ToyChapitre2.DepartAuChapitre2 = true;
        else if (ToyEcransDefaite.ChapitrePerdu == 1) ToyChapitre2.DepartAuChapitre2 = false;
        ToyScreens.SkipTitle = true; ToyScreens.MemoriserJoueurs();   // coop : J2 revient après le rechargement
        ToyIntroPartie.Charger();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
#endif
    }

    void OnHitPlayer(Proto25DPlayer p) { if (state != State.Intro && state != State.Dormant) { Go(State.Pause); afterHit = true; } }

    // ------------------------------------------------------------------ pot de whey (Ginger)
    // Comme dans le trailer : le pot explose, le couvercle retombe sur le plan de travail, puis le pot bascule
    // vers la caméra, tombe par terre et roule jusqu'à s'arrêter HORS du couloir de jeu (il n'a pas de collider).
    const float PotRayon = .16f, PotRoule = .45f;
    [Tooltip("Ginger : profondeur (Y Blender) où le pot finit couché, hors du couloir de jeu")] public float potReposY = 1.80f;
    float potFloorY = float.NaN;
    float PotFloor()
    {
        if (!float.IsNaN(potFloorY)) return potFloorY;
        Vector3 o = Flat(potPos) + Vector3.up * (potPos.y - 0.3f);                 // depuis l'intérieur du meuble bas : le rayon trouve le sol
        potFloorY = Physics.Raycast(o, Vector3.down, out var h, 3f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore) ? h.point.y : potPos.y - 0.9f;
        return potFloorY;
    }
    Vector3 PotRest(float roll) => R * (Along(potPos) + roll) + D * potReposY + Vector3.up * (PotFloor() + PotRayon);
    Quaternion PotTip(float tip, float roll) => Quaternion.AngleAxis(roll / PotRayon * Mathf.Rad2Deg, -D) * Quaternion.AngleAxis(-90f * tip, R) * potRot;

    /// Couvercle (os du rig) : une fois retombé, il quitte le pot pour ne pas basculer avec lui.
    void DetachLid()
    {
        if (!pot || !potAnim) return;
        Transform lid = null; foreach (var t in pot.GetComponentsInChildren<Transform>(true)) if (t.name == "PotLid" && !t.GetComponent<Renderer>()) lid = t;
        if (!lid || !lid.IsChildOf(pot)) return;
        Vector3 keepP = pot.position; Quaternion keepR = pot.rotation;
        pot.SetPositionAndRotation(potPos, potRot);                                // pose finale de l'explosion, pot debout
        potAnim.enabled = true; potAnim.speed = 1f; potAnim.Play("PotSpawn", 0, 1f); potAnim.Update(0f);
        potAnim.enabled = false;                                                   // l'Animator ne réécrit plus les os
        lid.SetParent(pot.parent, true);
        pot.SetPositionAndRotation(keepP, keepR);
    }

    void PotFallen()
    {
        if (!pot) return;
        DetachLid();
        pot.SetPositionAndRotation(PotRest(PotRoule), PotTip(1f, PotRoule));
    }

    // ------------------------------------------------------------------ cinématique
    IEnumerator Intro()
    {
        state = State.Intro; introSeen.Add(name);
        CinematicPlaying = true; cineBoss = this; Proto25DPlayer.Frozen = true;
        facing = -1f;
        if (kind == Kind.Chat && pot) { yield return IntroChat(); yield break; }
        Face();
        Vector3 focus = transform.position + Vector3.up * hauteurVisee;
        Vector3 camPos = focus + R * cameraDecalage.x * -1f + Vector3.up * cameraDecalage.y - D * cameraDecalage.z;
        ToyCameraBlender34.CinePos = camPos;
        ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus - camPos, Vector3.up);
        ToyCameraBlender34.CineFov = cameraFov;
        if (anim) { anim.speed = vitesseCinematique; Play("Attack3_DustBlast", 0.1f); }
        float total = dureeCinematique / vitesseCinematique;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.6f));
            ToyCameraBlender34.CineWeight = w; bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - total * 0.35f) / 0.3f) * Mathf.Clamp01((total - 0.5f - t) / 0.3f);
            yield return null;
        }
        if (anim) anim.speed = 1f;
        EndCinematic();
        Go(State.Patrouille);
    }

    // Apparition de Ginger, comme dans le trailer (17/12/2026) : le pot tremble, explose, Ginger en jaillit et atterrit
    // plus loin sur le plan de travail face au joueur ; le couvercle retombe, puis le pot bascule, tombe et roule par terre.
    IEnumerator IntroChat()
    {
        const float tBurst = 1.6f, tLand = 2.25f, tTip = 2.6f, tFloor = 3.05f, tStop = 4.2f, total = 5.4f;
        float sp = Mathf.Max(0.1f, vitesseCinematique);
        pot.SetPositionAndRotation(potPos, potRot);
        if (anim) anim.gameObject.SetActive(false);
        if (potAnim) { potAnim.enabled = true; potAnim.speed = 1f; potAnim.Play("PotSpawn", 0, 0f); }
        Vector3 from = potPos + Vector3.up * 0.22f;                                  // sort par le haut du pot
        Vector3 land = Flat(potPos - R * 0.55f); land.y = potPos.y;
        if (TopAt(land, potPos.y + 0.2f, 0.3f, out float ly)) land.y = ly;
        // cadrage : le pot, l'endroit où Ginger atterrit et le sol où roule le pot
        Vector3 focus = Flat((potPos + land) * .5f + R * 0.1f) + Vector3.up * (potPos.y - 0.2f);    // le saut de Ginger en haut, le sol en bas
        Vector3 camPos = focus - D * 2.7f + Vector3.up * 0.3f;
        ToyCameraBlender34.CinePos = camPos;
        ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus - camPos, Vector3.up);
        ToyCameraBlender34.CineFov = cameraFov;
        bool burst = false, landed = false, looked = false, lid = false;
        for (float t = 0f; t < total; t += Time.deltaTime * sp)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.6f));
            ToyCameraBlender34.CineWeight = w; bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - 2.7f) / 0.3f) * Mathf.Clamp01((total - 0.4f - t) / 0.3f);
            if (potAnim) potAnim.speed = sp;

            // le pot tremble de plus en plus fort jusqu'à l'explosion
            if (t < tBurst)
            {
                float k = Mathf.Clamp01((t - 0.3f) / (tBurst - 0.3f)); k *= k;
                pot.SetPositionAndRotation(potPos + R * (Mathf.Sin(t * 61f) * 0.008f * k) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 47f)) * 0.006f * k,
                                           Quaternion.AngleAxis(Mathf.Sin(t * 53f) * 7f * k, D) * potRot);
            }
            else if (t < tTip) pot.SetPositionAndRotation(potPos, potRot);

            // Ginger jaillit et retombe plus loin
            if (t >= tBurst && !burst)
            {
                burst = true;
                if (anim) { anim.gameObject.SetActive(true); anim.speed = sp; curAnim = null; Play("Jump", 0f); }
                facing = -1f; Face();
            }
            if (burst && t < tLand)
            {
                float u = Mathf.Clamp01((t - tBurst) / (tLand - tBurst));
                transform.position = Vector3.Lerp(from, land, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.2f);
            }
            if (t >= tLand && !landed) { landed = true; transform.position = land; Play("Landing", 0.05f); }
            if (t >= tLand + 0.4f && !looked) { looked = true; Play("LookAround", 0.2f); }

            // le couvercle est retombé : le pot bascule vers la caméra, tombe par terre et roule
            if (t >= tTip && !lid) { lid = true; DetachLid(); }
            if (t >= tTip)
            {
                Vector3 edge = potPos - D * 0.22f;                                    // bord avant du plan de travail
                if (t < tFloor)
                {
                    float u = (t - tTip) / (tFloor - tTip), tip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.6f));
                    Vector3 a = Vector3.Lerp(potPos, edge, Mathf.Clamp01(u * 1.6f));
                    Vector3 b = PotRest(0f);
                    float fall = Mathf.Clamp01((u - 0.45f) / 0.55f);
                    Vector3 q = Vector3.Lerp(a, new Vector3(b.x, a.y, b.z), fall); q.y = Mathf.Lerp(a.y, b.y, fall * fall);
                    pot.SetPositionAndRotation(q, PotTip(tip, 0f));
                }
                else
                {
                    float u = Mathf.Clamp01((t - tFloor) / (tStop - tFloor));
                    float roll = PotRoule * (1f - (1f - u) * (1f - u));                   // ralentit jusqu'à l'arrêt
                    float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.04f * (1f - u);
                    pot.SetPositionAndRotation(PotRest(roll) + Vector3.up * bounce, PotTip(1f, roll));
                }
            }
            yield return null;
        }
        if (anim) anim.speed = 1f;
        PotFallen();
        transform.position = land;
        EndCinematic();
        Go(State.Poursuite);
    }

    void EndCinematic()
    {
        CinematicPlaying = false; cineBoss = null; Proto25DPlayer.Frozen = false;
        ToyCameraBlender34.CineWeight = 0f; bars = 0f; title = 0f;
    }

    GUIStyle big, small;
    void OnGUI()
    {
        if (state == State.Attrape && gameOver > 0f) return;               // écran GAME OVER : ToyEcransDefaite
        if (cineBoss != this || bars <= 0f) return;
        float H = Screen.height, W = Screen.width, bh = H * 0.11f * bars;
        var old = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, W, bh), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H - bh, W, bh), Texture2D.whiteTexture);
        if (title > 0f)
        {
            if (big == null)
            {   // police du jeu (Bungee pour le nom, Archivo pour la phrase), comme les écrans et le HUD
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Resources.Load<Font>("UI/Polices/Bungee"), clipping = TextClipping.Overflow };
                small = new GUIStyle(big) { font = Resources.Load<Font>("UI/Polices/Archivo-Bold") };
            }
            big.fontSize = Mathf.RoundToInt(H * 0.085f); small.fontSize = Mathf.RoundToInt(H * 0.035f);
            float slide = (1f - title) * W * 0.06f;
            Rect r = new Rect(slide, H * 0.60f, W, H * 0.12f), r2 = new Rect(slide, H * 0.71f, W, H * 0.06f);
            GUI.color = new Color(0, 0, 0, 0.7f * title);
            GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), nomAffiche, big);
            GUI.color = new Color(1f, 0.82f, 0.2f, title); GUI.Label(r, nomAffiche, big);
            GUI.color = new Color(1, 1, 1, title); GUI.Label(r2, sousTitre, small);
        }
        GUI.color = old;
    }
}
