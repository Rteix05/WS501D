/*
 ToyAspirateurBoss — l'aspirateur-robot, boss du SALON (18/12/2026).

 Il dort sous le canapé. Quand un jouet arrive au salon, cinématique : deux yeux rouges s'allument dans le noir sous
 le canapé, les coussins tremblent puis sautent, et le robot jaillit de sous le canapé vers la caméra dans un nuage de
 poussière, en tournoyant. Il dérape, nous fait face (nom du boss), puis regagne le couloir de jeu.

 Ensuite il règne sur le sol du salon (entre le pouf et l'âtre) et choisit son attaque selon où est le jouet. Chaque
 attaque est annoncée (le robot tremble, ses yeux clignotent) pour qu'on ait le temps de réagir :
   • ASPIRATION : jouet au sol ou sur un meuble bas, devant lui : il aspire. Le jouet est tiré vers sa bouche (on
     s'en sort en courant dans l'autre sens ou en montant plus haut). Touché par la bouche = −1 PV.
   • CHARGE TOURNOYANTE : jouet au sol, plus loin : il fonce en toupie le long du sol.
   • GEYSER DE POUSSIÈRE : jouet perché juste au-dessus de lui (coussins, guéridon, meuble TV) : il se place dessous
     et souffle une colonne de poussière vers le haut.
 Le toucher fait aussi mal. Après un coup réussi, il recule et se calme un moment.

 COMBAT (18/12/2026, mêmes règles que Ginger) : barre de vie de boss (6 PV). Toutes les 15 s il se met EN RECHARGE
 pendant 8 s (yeux faibles qui clignotent, il ne bouge plus) : une glissade sur lui lui enlève 1 PV, et la recharge
 restante tombe à 3 s. À 0 PV : K.O. (il fume, penché, yeux éteints) et le salon est tranquille.

 COMBAT (25/12/2026, aligné sur Ginger) :
   • SAUT SUR LE BOUTON : retomber sur le gros bouton du dessus (point faible, il clignote en jaune) lui enlève 1 PV
     à tout moment, sauf pendant le geyser. Le jouet rebondit façon Mario.
   • GLISSADE PAR DERRIÈRE : hors recharge, une glissade dans son dos le touche ; en recharge, de tous les côtés.
   • Touché hors recharge : SONNÉ 1,2 s (étincelles, yeux qui tournent, inoffensif), puis il repart.
   • Il regagne 1 PV toutes les 45 s tant qu'il est blessé, rien d'autre ne le soigne.

 Les dégâts passent par ToyPartyManager.HurtByDanger (PV et fil en solo/coop, OUT! en versus).
 Coordonnées : X Blender le long du couloir (Unity x = −X).
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class ToyAspirateurBoss : MonoBehaviour, IBossBarre
{
    [Header("Présentation")]
    public string nomAffiche = "ASPIRO";
    public string sousTitre = "il dormait sous le canapé… plus maintenant !";
    public Transform pivot;                       // tourné, penché, secoué par le script (parent du modèle)
    public Transform modele;

    [Header("Salon (X Blender)")]
    public float xMin = 47.30f, xMax = 52.20f;   // du pouf à l'âtre
    public float declencheur = 46.2f;             // un jouet qui dépasse ce X déclenche l'apparition
    public float xCanape = 48.55f;                // milieu du canapé (cachette)
    public float xSortie = 50.0f;                 // où il rejoint le couloir de jeu après la cinématique
    public float devantCanape = 1.05f;            // jusqu'où il sort vers la caméra pendant la cinématique (m)
    public string prefixeCoussins = "SAL_Canape_Coussin_";

    [Header("Mouvement (m/s)")]
    public float vitessePatrouille = 0.25f, vitessePoursuite = 0.45f, vitesseCharge = 1.35f;

    [Header("Attaques")]
    public Vector2 pauseEntreAttaques = new Vector2(1.0f, 2.0f);
    public float porteeAspiration = 1.5f, forceAspiration = 0.38f, hauteurAspiration = 0.75f;
    public float hauteurGeyser = 1.2f;
    public float pauseApresCoup = 1.8f;

    [Header("Combat (barre de vie, recharge, glissade) — comme Ginger")]
    public bool combat = true;
    public int pvMax = 6;
    public float intervalleRepos = 15f, dureeRepos = 8f, reposApresDegat = 3f, invulnerable = 0.6f;
    [Tooltip("Distance (le long du couloir) à laquelle une glissade le touche")] public float porteeGlissade = 0.26f;
    [Tooltip("Saut sur le bouton et glissade par derrière aussi hors recharge (25/12/2026)")] public bool coupsHorsRepos = true;
    [Tooltip("Regagne 1 PV toutes les … s tant qu'il est blessé (0 = jamais)")] public float soinIntervalle = 45f;
    [Tooltip("Touché hors recharge : sonné (inoffensif) pendant … s")] public float etourdiApresCoup = 1.2f;
    [Tooltip("Hauteur du dessus (bouton) au-dessus du sol (m)")] public float hauteurDessus = 0.18f;
    [Tooltip("Rayon du robot le long du couloir (m)")] public float rayon = 0.17f;
    [Tooltip("Temps de réaction avant un demi-tour (s) : on peut lui glisser dans le dos")] public float reactionDemiTour = 0.6f;

    enum S { Dort, Intro, Patrouille, Poursuite, Annonce, Aspiration, Charge, Geyser, Recul, Repos, Sonne, Vaincu }
    S state = S.Dort, nextAttack;
    float stateT, facing = -1f, patrolDir = 1f, cooldown, floorY, laneZ, spin, chargeLeft, demiTourT;
    bool introDone;
    Vector3 R = Vector3.left, D = Vector3.back;   // axe du couloir (X Blender croissant) et profondeur
    Proto25DPlayer target;
    readonly Dictionary<Proto25DPlayer, float> hurtAt = new Dictionary<Proto25DPlayer, float>();

    // effets
    ParticleSystem psDust, psSuck, psTrail, psGeyser, psPuff, psSparks; Light eyeLight; Material psMat;
    readonly List<Material> boutonMats = new List<Material>();   // bouton du dessus : le point faible, il clignote
    readonly List<Material> eyeMats = new List<Material>(); readonly List<Color> eyeBase = new List<Color>();
    readonly List<(Transform t, Vector3 p, Quaternion r, int group)> cushions = new List<(Transform, Vector3, Quaternion, int)>();
    readonly Dictionary<int, Vector3> cushionCenter = new Dictionary<int, Vector3>();   // centre de chaque coussin (l'origine des objets est à l'origine du monde)
    float eyes;                                   // 0 éteints .. 1 allumés (> 1 : éclat)
    float bars, title;

    public static bool Active { get; private set; }
    /// Survol de la map (ToyIntroPartie) : il dort encore sous le canapé, mais ses yeux rouges s'allument.
    public static bool Apercu;
    public int CoussinsTrouves => cushions.Count;

    // ---- combat (IBossBarre, lu par la barre du HUD)
    static ToyAspirateurBoss inst;
    int pv; float cycleT, reposReste, invulJusqua, coupT, soinT;
    public static ToyAspirateurBoss Barre
    {
        get
        {
            if (!inst || !inst.combat || ToyScreens.InLobby || !ToyScreens.InGame || ToyChapitre2.HorsMaison) return null;
            var s = inst.state;
            if (s == S.Dort || s == S.Intro || (s == S.Vaincu && inst.stateT >= 4f)) return null;
            return inst;
        }
    }
    /// Sorti de sous le canapé (intro finie) : sert aux conseils (ToyConseils)
    public static bool EnJeu => inst && inst.state != S.Dort && inst.state != S.Intro;
    public static bool EnRechargeStatic => inst && inst.state == S.Repos;
    public string NomBarre => nomAffiche;
    public int PvMax => pvMax;
    public float PvLisse { get; private set; } = 1f;
    public float PvFantome { get; private set; } = 1f;
    public float DernierCoup { get; private set; } = -9f;
    public float DernierSoin { get; private set; } = -9f;
    /// Le dernier coup venait d'un saut sur le bouton (son « écrasé »)
    public bool DernierCoupDessus { get; private set; }
    public bool EnRepos => state == S.Repos;
    public bool Vaincu => state == S.Vaincu;
    public float Repos01 => state == S.Repos ? Mathf.Clamp01(reposReste / Mathf.Max(0.01f, dureeRepos)) : 0f;
    public float AvantRepos => Mathf.Max(0f, intervalleRepos - cycleT);
    public string TexteRepos => "EN RECHARGE · GLISSE OU SAUTE SUR LE BOUTON !";
    public string MotRepos => "RECHARGE";
    readonly HashSet<Proto25DPlayer> dejaTouche = new HashSet<Proto25DPlayer>();   // un seul coup par glissade
    public string Etat => state.ToString();
    /// Sorti de sa cachette (intro comprise) et pas encore K.O. : musique de boss, mur du salon (ToyBossArene).
    public static ToyAspirateurBoss Inst => inst;
    public bool Reveille => state != S.Dort;
    /// Un jouet arrive au mur du salon sans l'avoir réveillé (passé par en haut) : il sort quand même.
    public void Reveiller() { if (state == S.Dort && !ToyRoomTransition.Playing && !ToyBoss.CinematicPlaying && ToyScreens.InGame) StartCoroutine(Intro()); }

    void Start()
    {
        laneZ = transform.position.z;
        floorY = transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var h, 1f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) floorY = h.point.y;
        inst = this;
        BuildFx();
        FindCushions();
        ToyBoss.ResetAllEvent += ResetBoss;
        ResetBoss();
    }
    void OnDestroy() { ToyBoss.ResetAllEvent -= ResetBoss; if (state == S.Intro) EndCinematic(); Active = false; }

    float Along(Vector3 p) => Vector3.Dot(p, R);
    Vector3 At(float x, float zOffsetTowardCamera = 0f) => new Vector3(-x, floorY, laneZ) - D * zOffsetTowardCamera;

    void ResetBoss()
    {
        StopAllCoroutines();
        if (state == S.Intro) EndCinematic();
        RestoreCushions();
        Rate(psSuck, 0); Rate(psTrail, 0); Rate(psGeyser, 0);
        if (!introDone) { state = S.Dort; transform.position = At(xCanape); facing = -1f; eyes = 0f; }
        else { state = S.Patrouille; transform.position = At(xSortie); eyes = 1f; }
        stateT = 0f; cooldown = 1.5f; spin = 0f; Active = introDone;
        pv = pvMax; PvLisse = PvFantome = 1f; cycleT = 0f; reposReste = 0f; invulJusqua = 0f; coupT = 0f; DernierCoup = -9f;
        soinT = 0f; DernierSoin = -9f; avant.Clear();
        Pose(0, 0, 0, 0);
    }

    // ------------------------------------------------------------------ boucle
    void Update()
    {
        if (Proto25DPlayer.All.Count > 0) { R = Proto25DPlayer.All[0].right; D = Proto25DPlayer.All[0].depth; }
        float dt = Time.deltaTime; stateT += dt;
        UpdateEyes(dt);
        UpdateBouton();
        if (state == S.Intro) return;
        if (ToyScreens.InLobby || !ToyScreens.InGame) { Pose(0, 0, 0, 0); return; }

        if (state == S.Dort)
        {
            Pose(0, 0, 0.002f * Mathf.Sin(Time.time * 2f), 0);              // il « respire » sous le canapé
            if (!ToyRoomTransition.Playing && !ToyBoss.CinematicPlaying && Triggered()) StartCoroutine(Intro());
            return;
        }
        if (ToyBoss.CinematicPlaying && state != S.Vaincu) return;         // une autre cinématique : il attend (K.O. : il continue de s'éteindre)
        if (combat && Combat(dt)) return;                                  // recharge ou K.O. : géré par Combat

        float s = Along(transform.position);
        target = Target(out float d, out float dy);
        cooldown -= dt;
        switch (state)
        {
            case S.Patrouille:
                if (target) { Go(S.Poursuite); break; }
                if (s <= xMin + 0.02f) patrolDir = 1f; else if (s >= xMax - 0.02f) patrolDir = -1f;
                Move(patrolDir, vitessePatrouille, dt);
                Pose(0, 0, Wobble(6f, 0.003f), 0);
                break;

            case S.Poursuite:
                if (!target) { Go(S.Patrouille); break; }
                bool perched = dy > 0.22f;
                if (cooldown <= 0f && perched && dy < hauteurGeyser && Mathf.Abs(d) < 0.12f) { StartAttack(S.Geyser, d); break; }
                // (25/12/2026) jouet dans son dos : il met un instant à faire demi-tour (on peut lui glisser dans le dos)
                if (Mathf.Abs(d) > 0.05f && Mathf.Sign(d) != facing)
                {
                    demiTourT += dt;
                    if (demiTourT < reactionDemiTour) { Move(facing, vitessePoursuite * 0.35f, dt); Pose(0, Mathf.Sin(Time.time * 30f) * 2f, Wobble(9f, 0.003f), -25f * (demiTourT / reactionDemiTour)); break; }
                }
                demiTourT = 0f;
                if (cooldown <= 0f)
                {
                    if (!perched && Mathf.Abs(d) < 0.95f) { StartAttack(S.Aspiration, d); break; }
                    if (!perched && Mathf.Abs(d) < 2.6f) { StartAttack(S.Charge, d); break; }
                    if (perched && dy < hauteurAspiration && Mathf.Abs(d) < porteeAspiration && Mathf.Abs(d) > 0.35f) { StartAttack(S.Aspiration, d); break; }
                }
                if (Mathf.Abs(d) > 0.04f) Move(Mathf.Sign(d), vitessePoursuite, dt);
                Pose(0, 0, Wobble(9f, 0.004f), 0);
                break;

            case S.Annonce:                                                   // le robot se prépare : tremble, yeux qui clignotent
                {
                    float k = Mathf.Clamp01(stateT / 0.6f);
                    eyes = 1f + Mathf.PingPong(stateT * 8f, 1f) * 1.5f;
                    float shake = Mathf.Sin(Time.time * 70f) * 3f * k;
                    if (nextAttack == S.Charge) Pose(-8f * k, shake, 0, 0);       // se cabre avant de foncer
                    else if (nextAttack == S.Geyser) Pose(0, shake, 0.01f * k * Mathf.Abs(Mathf.Sin(Time.time * 40f)), 0);
                    else Pose(10f * k, shake, 0, 0);                             // se penche : il va aspirer
                    if (nextAttack == S.Geyser) Rate(psGeyser, 12f + 30f * k);                // petites bouffées : le geyser va sortir ici
                    if (stateT > 0.65f) { Go(nextAttack); if (nextAttack == S.Geyser) psDust.Emit(25); }
                }
                break;

            case S.Aspiration:
                {
                    float dur = 2.1f;
                    Rate(psSuck, stateT < dur - 0.2f ? 140f : 0f);
                    eyes = 1.3f;
                    Pose(14f, Mathf.Sin(Time.time * 55f) * 1.5f, 0.004f * Mathf.Sin(Time.time * 60f), 0);
                    Pull(dt);
                    HurtBox(facing * 0.20f, 0.18f, 0.14f, "l'aspirateur");     // la bouche
                    if (stateT > dur) { Rate(psSuck, 0); Finish(); }
                }
                break;

            case S.Charge:
                {
                    spin += dt * 1080f;
                    Rate(psTrail, 90f);
                    bool moved = Move(facing, vitesseCharge, dt);
                    chargeLeft -= vitesseCharge * dt;
                    Pose(6f, 0, 0, spin);
                    HurtBox(0f, 0.19f, 0.13f, "l'aspirateur");
                    if (!moved || chargeLeft <= 0f) { Rate(psTrail, 0); psDust.Emit(18); spin = 0f; Finish(); }
                }
                break;

            case S.Geyser:
                {
                    float dur = 0.9f;
                    Rate(psGeyser, stateT < dur - 0.15f ? 260f : 0f);
                    Pose(-6f, 0, 0.012f * Mathf.Abs(Mathf.Sin(Time.time * 45f)), 0);
                    if (stateT > 0.05f && stateT < dur - 0.1f && !geyserHit) HurtColumn();
                    if (stateT > dur) { Rate(psGeyser, 0); if (geyserHit) Go(S.Recul); else Finish(); }
                }
                break;

            case S.Recul:
                {
                    float k = 1f - Mathf.Clamp01(stateT / 0.5f);
                    Move(-facing, 0.5f * k, dt);
                    eyes = 0.6f + 0.4f * Mathf.PingPong(stateT * 3f, 1f);
                    Pose(-10f * k, Mathf.Sin(stateT * 20f) * 6f * k, 0, 0);
                    if (stateT > pauseApresCoup) Go(S.Patrouille);
                }
                break;
        }
    }

    // ------------------------------------------------------------------ combat (mêmes règles que Ginger)
    /// true : il est en recharge ou K.O., la suite de Update ne joue pas.
    bool Combat(float dt)
    {
        float f = pvMax > 0 ? pv / (float)pvMax : 0f;
        PvLisse = Mathf.MoveTowards(PvLisse, f, dt * 2.5f);
        if (Time.time - DernierCoup > 0.6f) PvFantome = Mathf.MoveTowards(PvFantome, PvLisse, dt * 0.6f);

        if (state == S.Vaincu)                                              // K.O. : penché, yeux éteints, il fume
        {
            eyes = Mathf.MoveTowards(eyes, 0f, dt * 0.8f);
            // (24/12/2026) cinématique de K.O. : il titube puis se retourne sur le dos, comme une tortue
            float fl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((stateT - 0.9f) / 0.45f));
            float tremble = fl >= 1f ? Mathf.Sin(Time.time * 40f) * 3f * Mathf.Clamp01(2.5f - (stateT - 1.35f)) : 0f;
            Pose(-8f * (1f - fl), Mathf.Lerp(18f * Mathf.Clamp01(stateT / 0.6f), 176f, fl) + tremble, 0.21f * fl + Mathf.Sin(fl * Mathf.PI) * 0.12f, 0);
            if (Random.value < dt * 6f) psDust.Emit(1);
            return true;
        }
        // soin : 1 PV toutes les « soinIntervalle » secondes tant qu'il est blessé, rien d'autre (25/12/2026)
        if (soinIntervalle > 0f && pv < pvMax)
        {
            soinT += dt;
            if (soinT >= soinIntervalle) { soinT = 0f; pv++; DernierSoin = Time.time; ToyAudio.Sfx("boss_soin", 0.8f); }
        }
        else soinT = 0f;

        // coups : saut sur le bouton, glissade (recharge : de tous les côtés ; sinon par derrière)
        if (Time.time >= invulJusqua) Coups();
        Retenir();
        if (state == S.Vaincu) return true;

        if (state == S.Sonne)                                               // SONNÉ : il tourne sur place, yeux qui clignotent, inoffensif
        {
            float k = Mathf.Clamp01(1f - stateT / etourdiApresCoup);
            eyes = 0.3f + 0.7f * (Mathf.Sin(Time.time * 18f) > 0f ? 1f : 0f);
            float hit = Mathf.Max(0f, coupT -= dt) / 0.45f;
            Pose(-6f * hit, Mathf.Sin(Time.time * 9f) * 9f * k, 0.03f * hit, Mathf.Sin(Time.time * 4f) * 35f * k);
            if (Random.value < dt * 10f * k) psSparks.Emit(1);
            if (stateT > etourdiApresCoup) Finish();
            return true;
        }

        if (state != S.Repos)
        {
            cycleT += dt;
            bool attaque = state == S.Annonce || state == S.Aspiration || state == S.Charge || state == S.Geyser;
            if (cycleT < intervalleRepos || attaque) return false;
            Rate(psSuck, 0); Rate(psTrail, 0); Rate(psGeyser, 0); spin = 0f;
            Go(S.Repos); reposReste = dureeRepos; coupT = 0f; psDust.Emit(10);
        }

        // EN RECHARGE : immobile, yeux faibles qui clignotent (batterie faible)
        reposReste -= dt; coupT -= dt;
        eyes = 0.18f + 0.22f * (Mathf.Sin(Time.time * 6f) > 0f ? 1f : 0f);
        float h2 = Mathf.Max(0f, coupT) / 0.45f;
        Pose(-5f + 12f * h2, Mathf.Sin(Time.time * 60f) * 10f * h2, 0.003f * Mathf.Abs(Mathf.Sin(Time.time * 3f)), 0);
        if (reposReste <= 0f) { cycleT = 0f; eyes = 1f; cooldown = 1f; psDust.Emit(12); Pose(0, 0, 0, 0); Go(S.Poursuite); }
        return true;
    }

    /// Saut sur le bouton : le jouet tombe, au-dessus de lui (pas pendant le geyser : la colonne le repousse).
    bool Ecrase(Proto25DPlayer p, float da, float dy)
        => (coupsHorsRepos || state == S.Repos) && state != S.Geyser && !p.IsGrounded && !p.IsGrappling && p.Velocity.y < 0.05f
           && dy > hauteurDessus * 0.45f && dy < hauteurDessus + 0.12f && Mathf.Abs(da) < rayon + 0.03f;
    bool Glisse(Proto25DPlayer p, float da, float dy)
    {
        if (!p.IsSliding || Mathf.Abs(da) > porteeGlissade || dy > 0.15f) return false;
        if (state == S.Repos) return true;
        if (!coupsHorsRepos) return false;
        // par derrière : le jouet est dans son dos (ou contre lui) et glisse vers lui
        return da * facing < 0.04f && Vector3.Dot(p.Velocity, R) * facing > 0.05f;
    }
    /// Position de chaque jouet à l'image précédente : une chute rapide ou une image qui saccade (WebGL) peut traverser
    /// la fenêtre « au-dessus de lui » entre deux images ; on compare donc avant / après (comme Ginger).
    readonly Dictionary<Proto25DPlayer, Vector3> avant = new Dictionary<Proto25DPlayer, Vector3>();   // (dy, vy, en l'air)
    void Retenir() { foreach (var p in Proto25DPlayer.All) if (p) avant[p] = new Vector3(p.transform.position.y - floorY, p.Velocity.y, p.IsGrounded ? 0f : 1f); }
    bool RetombeDessus(Proto25DPlayer p, float da, float dy)
    {
        if (Ecrase(p, da, dy)) return true;
        if (!(coupsHorsRepos || state == S.Repos) || state == S.Geyser || !avant.TryGetValue(p, out var a)) return false;
        return a.z > 0.5f && a.y < 0.05f && a.x > hauteurDessus * 0.6f && dy <= hauteurDessus + 0.12f && dy > -0.04f && Mathf.Abs(da) < rayon + 0.05f;
    }

    void Coups()
    {
        var party = ToyPartyManager.Instance; float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            Vector3 q = p.transform.position;
            float da = Along(q) - me, dy = q.y - floorY;
            bool dessus = RetombeDessus(p, da, dy);
            bool glisse = !dessus && Glisse(p, da, dy);
            if (!glisse) dejaTouche.Remove(p);
            if (!dessus && (!glisse || dejaTouche.Contains(p))) continue;
            if (glisse) dejaTouche.Add(p);                                  // un seul coup par glissade
            pv = Mathf.Max(0, pv - 1); DernierCoup = Time.time; DernierCoupDessus = dessus; invulJusqua = Time.time + invulnerable;
            hurtAt[p] = Time.time;                                          // le jouet qui frappe ne se blesse pas au même instant
            ToyCameraManager.Shake(transform.position, dessus ? 0.011f : 0.008f); ToyCameraManager.Kick(-2f);
            psDust.Emit(20); psSparks.Emit(dessus ? 26 : 18); coupT = 0.45f; eyes = 2.5f;
            if (dessus) p.Rebondir(0.85f);                                  // façon Mario : on rebondit sur le bouton
            Rate(psSuck, 0); Rate(psTrail, 0); Rate(psGeyser, 0); spin = 0f;
            if (pv <= 0) { Go(S.Vaincu); Active = false; ToyCameraManager.Shake(transform.position, 0.014f); psDust.Emit(40); psSparks.Emit(40); return; }
            if (state == S.Repos) reposReste = Mathf.Min(reposReste, reposApresDegat);
            else { Go(S.Sonne); coupT = 0.45f; facing = da == 0f ? facing : Mathf.Sign(da); }
            return;
        }
    }

    float Wobble(float f, float a) => a * Mathf.Abs(Mathf.Sin(Time.time * f));

    void Go(S st) { state = st; stateT = 0f; demiTourT = 0f; if (st == S.Geyser) geyserHit = false; }
    void StartAttack(S a, float d) { facing = Mathf.Sign(d == 0 ? facing : d); nextAttack = a; chargeLeft = 2.2f; Go(S.Annonce); }
    void Finish() { cooldown = Random.Range(pauseEntreAttaques.x, pauseEntreAttaques.y); eyes = 1f; Pose(0, 0, 0, 0); Go(S.Poursuite); }

    bool Triggered()
    {
        var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (s >= declencheur && s <= xMax + 1f && h < 1.6f) return true;
        }
        return false;
    }

    Proto25DPlayer Target(out float dist, out float dy)
    {
        var party = ToyPartyManager.Instance; Proto25DPlayer best = null; float bs = float.MaxValue; dist = 0f; dy = 0f;
        float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (s < xMin - 0.4f || s > xMax + 0.4f || h > hauteurGeyser + 0.1f) continue;
            float score = Mathf.Abs(s - me) + h;
            if (score < bs) { bs = score; best = p; dist = s - me; dy = h; }
        }
        return best;
    }

    /// Avance le long du sol du salon ; false s'il est au bout de sa zone.
    bool Move(float dir, float speed, float dt)
    {
        if (state != S.Recul) facing = dir;
        float s = Along(transform.position), ns = Mathf.Clamp(s + dir * speed * dt, xMin, xMax);
        transform.position = At(ns);
        return Mathf.Abs(ns - s) > 1e-5f;
    }

    // ------------------------------------------------------------------ dégâts
    bool geyserHit;
    void Hurt(Proto25DPlayer p, string what)
    {
        if (p.Invulnerable || (hurtAt.TryGetValue(p, out float t) && Time.time - t < 1.2f)) return;   // 1,2 s : le jouet qui vient de frapper le boss
        hurtAt[p] = Time.time;
        ToyPartyManager.HurtByDanger(p, what);
        if (state == S.Geyser) { geyserHit = true; return; }   // la colonne va jusqu'au bout (on la voit au-dessus des meubles), puis il recule
        if (state != S.Charge) { Rate(psSuck, 0); Rate(psGeyser, 0); }
        Rate(psTrail, 0); spin = 0f; Pose(0, 0, 0, 0);
        Go(S.Recul);
    }

    void HurtBox(float ahead, float half, float height, string what)
    {
        var party = ToyPartyManager.Instance; float c = Along(transform.position) + ahead;
        foreach (var p in Proto25DPlayer.All.ToArray())
        {
            if (party && !party.InPlay(p)) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (Mathf.Abs(s - c) < half && h < height) { Hurt(p, what); return; }
        }
    }

    void HurtColumn()
    {
        var party = ToyPartyManager.Instance; float c = Along(transform.position);
        foreach (var p in Proto25DPlayer.All.ToArray())
        {
            if (party && !party.InPlay(p)) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (Mathf.Abs(s - c) < 0.17f && h > 0.05f && h < hauteurGeyser) { Hurt(p, "le geyser de poussière"); return; }
        }
    }

    /// Aspiration : les jouets devant lui, pas trop haut, glissent vers sa bouche.
    void Pull(float dt)
    {
        var party = ToyPartyManager.Instance; float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            float d = Along(p.transform.position) - me, h = p.transform.position.y - floorY;
            if (Mathf.Sign(d) != facing || Mathf.Abs(d) > porteeAspiration || h > hauteurAspiration) continue;
            float k = 1f - Mathf.Abs(d) / porteeAspiration;               // plus fort près de la bouche
            var rb = p.GetComponent<Rigidbody>(); if (!rb || rb.isKinematic) continue;
            rb.position += -R * facing * forceAspiration * (0.45f + 0.55f * k) * dt;
        }
    }

    // ------------------------------------------------------------------ pose (le modèle n'a pas de clips utilisables)
    void Pose(float pitch, float roll, float hop, float extraYaw)
    {
        if (!pivot) return;
        Vector3 look = R * facing;
        pivot.rotation = Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(pitch, extraYaw, roll);
        pivot.localPosition = Vector3.up * hop;
    }

    void UpdateEyes(float dt)
    {
        float v = state == S.Dort ? (Apercu ? 1.15f : 0f) : eyes;
        for (int i = 0; i < eyeMats.Count; i++)
        {
            var m = eyeMats[i]; if (!m) continue;
            var c = eyeBase[i] * Mathf.Lerp(0.02f, 1f, Mathf.Clamp01(v)) * (1f + Mathf.Min(Mathf.Max(0, v - 1f), 1f) * 0.8f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(Color.black, eyeBase[i], Mathf.Clamp01(v)));
            m.SetColor("_EmissionColor", c * 0.9f);
        }
        if (eyeLight)
        {
            bool jeu = state != S.Intro && state != S.Dort;                // en jeu : une flaque rouge au sol le trahit derrière les meubles
            eyeLight.intensity = Mathf.Clamp(v, 0f, 1.6f) * (jeu ? 0.22f : Apercu && state == S.Dort ? 0.35f : 0.10f); eyeLight.range = jeu ? 0.65f : 0.45f; eyeLight.enabled = v > 0.01f;
        }
    }

    /// Le bouton du dessus est le point faible : il clignote en jaune quand on peut sauter dessus, fort quand il est sonné ou en recharge.
    void UpdateBouton()
    {
        if (boutonMats.Count == 0) return;
        bool jeu = state != S.Dort && state != S.Intro && state != S.Vaincu && ToyScreens.InGame && !ToyScreens.InLobby;
        float k = 0f;
        if (jeu)
        {
            bool ouvert = state == S.Repos || state == S.Sonne;
            k = state == S.Geyser ? 0.15f : ouvert ? 1.6f + 1.2f * Mathf.Abs(Mathf.Sin(Time.time * 9f)) : 0.6f + 0.9f * Mathf.Abs(Mathf.Sin(Time.time * 3.2f));
            if (Time.time - DernierCoup < 0.25f) k = 4f;
        }
        Color c = new Color(1f, 0.82f, 0.15f);
        foreach (var m in boutonMats) if (m) m.SetColor("_EmissionColor", c * k);
    }

    // ------------------------------------------------------------------ cinématique
    IEnumerator Intro()
    {
        state = S.Intro; introDone = true;
        ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true;
        SaveCushions();
        Vector3 under = At(xCanape), front = At(xCanape - 0.15f, devantCanape), exit = At(xSortie);
        transform.position = under; facing = -1f;
        Vector3 cam0 = At(xCanape - 0.45f, 2.6f) + Vector3.up * 0.50f, cam1 = At(xCanape - 0.4f, 2.3f) + Vector3.up * 0.40f;
        Vector3 aim0 = At(xCanape, 0.1f) + Vector3.up * 0.34f;
        ToyCameraBlender34.CineFov = 42f;
        const float tEyes = 0.8f, tRumble = 1.3f, tHop = 2.5f, tBurst = 3.1f, tSkid = 3.9f, tBack = 5.0f, total = 6.3f;
        bool burst = false, blink2 = false;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.7f));
            ToyCameraBlender34.CineWeight = w;
            bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - 3.9f) / 0.3f) * Mathf.Clamp01((total - 0.6f - t) / 0.3f);

            // caméra : lente approche au ras du sol, puis secousse à l'explosion et recul pour suivre le robot
            float push = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tBurst));
            Vector3 cam = Vector3.Lerp(cam0, cam1, push), aim = aim0;
            if (t >= tBurst)
            {
                float u = Mathf.Clamp01((t - tBurst) / 0.8f);
                cam = Vector3.Lerp(cam1, At(xCanape - 0.35f, devantCanape + 1.35f) + Vector3.up * 0.30f, Mathf.SmoothStep(0f, 1f, u));
                aim = Vector3.Lerp(aim0, transform.position + Vector3.up * 0.22f, Mathf.SmoothStep(0f, 1f, u));
                float shake = Mathf.Exp(-(t - tBurst) * 5f) * 0.025f;
                cam += new Vector3(Mathf.Sin(t * 83f), Mathf.Sin(t * 71f), 0f) * shake;
            }
            ToyCameraBlender34.CinePos = cam;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(aim - cam, Vector3.up);

            // les yeux s'allument dans le noir (deux clignements, puis fixes)
            if (t < tEyes) eyes = 0f;
            else if (t < tEyes + 0.5f) eyes = (t - tEyes < 0.12f || (t - tEyes > 0.25f && t - tEyes < 0.37f)) ? 1f : 0f;
            else if (t < tBurst) eyes = 1f;
            if (t >= tEyes + 0.5f && !blink2) { blink2 = true; }

            // grondement : les coussins tremblent de plus en plus, de la poussière s'échappe de dessous
            if (t >= tRumble && t < tBurst)
            {
                float k = Mathf.Clamp01((t - tRumble) / (tBurst - tRumble)); k *= k;
                ShakeCushions(t, k * 0.016f, t >= tHop ? (t - tHop) / (tBurst - tHop) : 0f);
                if (Random.value < 0.25f + k) psPuff.Emit(1);
                Pose(0, Mathf.Sin(t * 60f) * 4f * k, 0.004f * k * Mathf.Abs(Mathf.Sin(t * 50f)), 0);
            }

            // EXPLOSION : il jaillit de sous le canapé vers la caméra en tournoyant
            if (t >= tBurst && !burst)
            {
                burst = true; psDust.transform.position = At(xCanape, 0.6f) + Vector3.up * 0.05f; psDust.Emit(90);
                eyes = 2.5f;
            }
            if (t >= tBurst)
            {
                CushionsFly(t - tBurst);
                if (t < tSkid)
                {
                    float u = (t - tBurst) / (tSkid - tBurst), e = 1f - (1f - u) * (1f - u) * (1f - u);
                    transform.position = Vector3.Lerp(under, front, e) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.06f;
                    facing = -1f; spin = 900f * e;
                    Rate(psTrail, 80f);
                    PoseToward(-D, 8f * (1f - u), 0, spin);
                }
                else if (t < tBack)
                {
                    Rate(psTrail, 0);
                    float u = (t - tSkid);
                    eyes = 1.4f + 0.6f * Mathf.PingPong(u * 4f, 1f);
                    // il fait face à la caméra et « rugit » : se cabre deux fois
                    PoseToward(-D, -12f * Mathf.Abs(Mathf.Sin(u * 5f)) * Mathf.Exp(-u * 1.2f), Mathf.Sin(u * 30f) * 2f, 0);
                    transform.position = front;
                }
                else
                {
                    float u = Mathf.Clamp01((t - tBack) / (total - tBack - 0.4f)), e = Mathf.SmoothStep(0f, 1f, u);
                    Vector3 p = Vector3.Lerp(front, exit, e);
                    Vector3 dir = (exit - front).normalized;
                    transform.position = p; eyes = 1f;
                    PoseToward(Vector3.Slerp(-D, dir, Mathf.Clamp01(u * 3f)), 4f, 0, 0);
                    Rate(psTrail, u < 0.9f ? 40f : 0f);
                }
            }
            yield return null;
        }
        Rate(psTrail, 0);
        RestoreCushions();
        transform.position = exit; facing = -1f; eyes = 1f;
        EndCinematic();
        Active = true; cooldown = 1.2f;
        Go(S.Patrouille);
    }

    void PoseToward(Vector3 look, float pitch, float roll, float extraYaw)
    {
        if (!pivot) return;
        pivot.rotation = Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(pitch, extraYaw, roll);
        pivot.localPosition = Vector3.zero;
    }

    void EndCinematic()
    {
        ToyBoss.CinematicPlaying = false; Proto25DPlayer.Frozen = false;
        ToyCameraBlender34.CineWeight = 0f; bars = 0f; title = 0f;
    }

    // ------------------------------------------------------------------ coussins du canapé
    void FindCushions()
    {
        cushions.Clear();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string n = r.name;
            if (!n.StartsWith(prefixeCoussins)) continue;
            // groupe = coussin (Assise_0, Dossier_1…) : ses passepoils et boutons bougent avec lui
            string rest = n.Substring(prefixeCoussins.Length); var parts = rest.Split('_');
            int g = parts.Length >= 2 ? (parts[0].GetHashCode() ^ parts[1].GetHashCode()) : rest.GetHashCode();
            cushions.Add((r.transform, r.transform.position, r.transform.rotation, g));
            if (!cushionCenter.ContainsKey(g) || rest.Split('_').Length == 2) cushionCenter[g] = r.bounds.center;   // le coussin lui-même plutôt que ses passepoils
        }
    }
    void SaveCushions() { for (int i = 0; i < cushions.Count; i++) { var c = cushions[i]; if (c.t) cushions[i] = (c.t, c.t.position, c.t.rotation, c.group); } }
    void RestoreCushions() { foreach (var c in cushions) if (c.t) c.t.SetPositionAndRotation(c.p, c.r); }
    float Rnd(int g, int salt) => Mathf.Abs(Mathf.Sin((g * 0.0137f + salt) * 12.9898f) * 43758.5453f) % 1f;

    void ShakeCushions(float t, float amp, float hop)
    {
        foreach (var c in cushions)
        {
            if (!c.t) continue;
            float ph = Rnd(c.group, 1) * 6.28f, f = 40f + Rnd(c.group, 2) * 25f;
            float jump = hop > 0f ? Mathf.Max(0f, Mathf.Sin((t * 7f + ph) )) * 0.07f * hop : 0f;   // petits sauts avant l'explosion
            Place(c, Vector3.up * (Mathf.Abs(Mathf.Sin(t * f + ph)) * amp + jump), Quaternion.AngleAxis(Mathf.Sin(t * f * 0.7f + ph) * amp * 400f, D));
        }
    }

    /// Déplace un morceau de coussin : tourné autour du centre du coussin, puis décalé.
    void Place((Transform t, Vector3 p, Quaternion r, int group) c, Vector3 offset, Quaternion rot)
    {
        Vector3 piv = cushionCenter.TryGetValue(c.group, out var cc) ? cc : c.p;
        c.t.SetPositionAndRotation(piv + rot * (c.p - piv) + offset, rot * c.r);
    }

    void CushionsFly(float u)
    {
        foreach (var c in cushions)
        {
            if (!c.t) continue;
            float v0 = 1.1f + Rnd(c.group, 3) * 0.7f, g = 6.5f, y = v0 * u - 0.5f * g * u * u;   // projetés puis retombent
            float land = 2f * v0 / g;
            if (u > land) { float b = u - land; y = Mathf.Max(0f, 0.35f * v0 * b - 0.5f * g * b * b); }
            float rot = (Rnd(c.group, 4) - 0.5f) * 50f * Mathf.Clamp01(1f - u / (land + 0.4f));
            Place(c, Vector3.up * Mathf.Max(0f, y), Quaternion.AngleAxis(rot, D) * Quaternion.AngleAxis(rot * 0.5f, R));
        }
    }

    // ------------------------------------------------------------------ effets
    void BuildFx()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        psMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };

        Color dust = new Color(0.86f, 0.80f, 0.70f, 1f);
        psDust = Ps("Fx_Nuage", transform, Vector3.up * 0.05f, Quaternion.Euler(-90, 0, 0), dust, new Vector2(0.06f, 0.16f), new Vector2(0.6f, 1.2f), new Vector2(0.4f, 1.3f), ParticleSystemShapeType.Hemisphere, 0f, 0.15f, 0.6f);
        psDust.transform.SetParent(null, true);                                // le nuage reste où il est né
        psPuff = Ps("Fx_Bouffees", null, At(xCanape, 0.33f) + Vector3.up * 0.04f, Quaternion.LookRotation(-D), dust, new Vector2(0.03f, 0.07f), new Vector2(0.5f, 0.9f), new Vector2(0.1f, 0.35f), ParticleSystemShapeType.Box, 0f, 0f, 0.4f);
        var sh = psPuff.shape; sh.scale = new Vector3(2.0f, 0.02f, 0.02f);
        psSuck = Ps("Fx_Aspiration", transform, Vector3.up * 0.06f, Quaternion.identity, dust, new Vector2(0.02f, 0.05f), new Vector2(0.45f, 0.6f), new Vector2(2.4f, 3.2f), ParticleSystemShapeType.Cone, 18f, 0.25f, 0f);
        psTrail = Ps("Fx_Trainee", transform, Vector3.up * 0.03f, Quaternion.identity, dust, new Vector2(0.04f, 0.09f), new Vector2(0.4f, 0.7f), new Vector2(0.05f, 0.25f), ParticleSystemShapeType.Circle, 0f, 0.13f, 0.3f);
        psGeyser = Ps("Fx_Geyser", transform, Vector3.up * 0.09f, Quaternion.Euler(-90, 0, 0), dust, new Vector2(0.05f, 0.12f), new Vector2(0.45f, 0.6f), new Vector2(2.2f, 2.8f), ParticleSystemShapeType.Cone, 7f, 0.05f, 0.2f);

        foreach (var ps in new[] { psSuck, psGeyser }) { var lv = ps.limitVelocityOverLifetime; lv.enabled = false; }   // jets nets : pas de freinage
        // étincelles quand on le frappe (jaunes, retombent)
        psSparks = Ps("Fx_Etincelles", transform, Vector3.up * (hauteurDessus + 0.02f), Quaternion.Euler(-90, 0, 0), new Color(1f, 0.85f, 0.3f), new Vector2(0.012f, 0.028f), new Vector2(0.25f, 0.5f), new Vector2(0.8f, 1.8f), ParticleSystemShapeType.Hemisphere, 0f, 0.05f, 1.6f);
        { var lv = psSparks.limitVelocityOverLifetime; lv.enabled = false; var sz = psSparks.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.2f)); }

        // lumière rouge des yeux (sous le canapé, on ne voit qu'elle)
        var lg = new GameObject("Lumiere_Yeux"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 0.08f, 0) - D * 0.12f;
        eyeLight = lg.AddComponent<Light>(); eyeLight.type = LightType.Point; eyeLight.color = new Color(1f, 0.12f, 0.08f); eyeLight.range = 0.45f; eyeLight.intensity = 0f; eyeLight.shadows = LightShadows.None;

        if (modele)
            foreach (var r in modele.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.materials;                                             // copies : on n'abîme pas les matériaux partagés
                foreach (var m in ms)
                {
                    if (m && r.name == "TopButtonGlow") { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; boutonMats.Add(m); continue; }
                    if (!m || !(m.name.Contains("GlowRed") || m.name.Contains("EyeCore"))) continue;
                    m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    eyeMats.Add(m); eyeBase.Add(c);
                }
                r.materials = ms;
            }
    }

    ParticleSystem Ps(string name, Transform parent, Vector3 pos, Quaternion rot, Color c, Vector2 size, Vector2 life, Vector2 speed, ParticleSystemShapeType shape, float angle, float radius, float gravity)
    {
        var go = new GameObject(name);
        if (parent) { go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot; }
        else go.transform.SetPositionAndRotation(pos, rot);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600; m.gravityModifier = gravity;
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var e = ps.emission; e.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = shape; sh.angle = angle; sh.radius = radius;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.85f, 0.82f, 0.78f), 1) },
                  new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0f, 1) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.08f; limit.limit = 0.2f;
        var rd = go.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = psMat; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.layer = 2;
        return ps;
    }

    void Rate(ParticleSystem ps, float rate)
    {
        if (!ps) return;
        // orientation des jets selon le sens du robot
        if (ps == psSuck) { ps.transform.position = transform.position + Vector3.up * 0.06f + R * facing * (porteeAspiration * 0.9f); ps.transform.rotation = Quaternion.LookRotation(-R * facing); }
        if (ps == psTrail) ps.transform.rotation = Quaternion.LookRotation(-R * facing);
        var e = ps.emission; e.rateOverTime = rate;
        if (rate > 0 && !ps.isPlaying) ps.Play();
    }

    // ------------------------------------------------------------------ bandes noires et nom (comme ToyBoss)
    GUIStyle big, small;
    void OnGUI()
    {
        if (state != S.Intro || bars <= 0f) return;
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
            GUI.color = new Color(0, 0, 0, 0.7f * title); GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), nomAffiche, big);
            GUI.color = new Color(1f, 0.25f, 0.2f, title); GUI.Label(r, nomAffiche, big);
            GUI.color = new Color(1, 1, 1, title); GUI.Label(r2, sousTitre, small);
        }
        GUI.color = old;
    }
}
