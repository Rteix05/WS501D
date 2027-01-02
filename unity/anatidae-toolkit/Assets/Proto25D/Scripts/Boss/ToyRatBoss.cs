/*
 ToyRatBoss — le RAT MOTARD, boss des égouts (chapitre 2, 29/12/2026). Modèle et 18 animations : Rafael
 (blender/RatKing_Skinned.glb -> blender/export_ratking.py -> Boss/RatKing/RatKing@<Clip>.fbx).

 Il attend dans son repaire, debout sur le tas d'ordures à côté de sa moto-trône (X 174). Quand un jouet entre dans
 l'arène : CINÉMATIQUE D'APPARITION — la caméra glisse vers le trône, la moto rugit (le phare et les fûts de feu
 s'emballent, fumée d'échappement), il ricane, puis bondit du trône (clip Spawn) et atterrit sur le couloir de jeu
 dans un nuage de poussière et une secousse. Bandes noires, nom « RAT KING » et sa phrase.

 Ensuite, trois attaques ANNONCÉES (il s'arrête, tremble, un « ! » rouge clignote au-dessus de sa tête) :
   • COUP DE BATTE (BatSmash) : jouet au sol devant lui, tout près : la batte cloutée frappe le sol, onde de choc
     au ras du sol devant lui (on l'évite en sautant au bon moment) ;
   • COUP DE QUEUE (TailWhip) : jouet resté trop longtemps dans son dos ou perché bas tout près : la queue balaie
     autour de lui jusqu'à 0,55 m de haut ;
   • CHARGE AU VENTRE (SuddenBoost, MaxSpeedSprint, BellyBump) : jouet loin, au sol : il fonce jusqu'au bout de
     l'arène, ventre en avant. On l'évite par le haut : double saut, pneus, fûts, pont-tuyau, chaînes à grappin.

 COMBAT (mêmes règles que Ginger et Aspiro) : barre de vie de boss (ToyHud, IBossBarre), 8 PV.
   • RETOMBER SUR SA TÊTE (façon Mario, le jouet rebondit) lui enlève 1 PV à tout moment ;
   • GLISSADE PAR DERRIÈRE aussi ; pendant son repos, la glissade marche de tous les côtés ;
   • toutes les 16 s il est À BOUT DE SOUFFLE pendant 7 s (il titube, inoffensif), un coup réduit ce repos à 3 s ;
   • touché hors repos : SONNÉ 1,1 s (clip Hit), inoffensif ; il regagne 1 PV toutes les 45 s s'il est blessé.
 À 0 PV : K.O. (clip KO, figé sur la dernière image), cinématique de ToyBossArene, la barrière de la cage saute,
 et le carton des jouets s'ouvre au contact (ToyCartonJouets.attendreBoss).

 Placé par le menu « 10. Chapitre 2 » (Proto25DChapitre2Builder) au point EG_MECA_Boss_Depart. Coordonnées : X Blender le
 long du couloir (Unity x = −X).
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class ToyRatBoss : MonoBehaviour, IBossBarre
{
    [Header("Présentation")]
    [Tooltip("Le Rat King (boss final du chapitre 2). Décoché : RAZOR, BRUISER ou leurs versions affaiblies (01/01/2027)")] public bool estRoi = true;
    [Tooltip("Entrée en scène avec cinématique (boss et sous-boss). Décoché : il se réveille simplement (gardes affaiblies)")] public bool cinematique = true;
    [Tooltip("Rat King : moto de Rafael (clip SpawnMoto), enfant du Pivot pendant l'arrivée, laissée sur l'estrade ensuite")] public Animator moto;
    [Tooltip("Sortie de l'arène (X Blender) : mur de ToyBossArene tant qu'il n'est pas K.O.")] public float xSortieArene = 177.35f;
    [Header("Clips (repli automatique si le modèle ne l'a pas)")]
    public string clipBatte = "BatSmash", clipQueue = "TailWhip", clipElan = "SuddenBoost", clipCharge = "MaxSpeedSprint", clipVentre = "BellyBump",
                  clipKO = "KO", clipSpawn = "Spawn", clipSouffle = "LosingBalance", clipSonne = "Hit";
    [Tooltip("Rotation de la moto et du rat pendant l'arrivée (°, autour de la verticale)")] public float motoYaw = 0f;
    [Tooltip("Durée du clip SpawnMoto (s)")] public float dureeSpawnMoto = 4f;
    [Tooltip("Parent de la moto pendant l'arrivée (le Pivot du rat)")] public Transform motoPere;
    public string nomAffiche = "RAT KING";
    public string sousTitre = "il garde Hulo, « le mouchard » qui a fait chasser les rats !";
    public Transform pivot;                       // tourné et secoué par le script (parent du modèle)
    public Animator anim;
    [Tooltip("Rotation du modèle pour qu'il regarde dans le sens de la marche (°)")] public float yawOffset = 0f;

    [Header("Arène (X Blender)")]
    public float xMin = 170.8f, xMax = 176.2f;    // entre la pile de pneus et les fûts
    public float declencheur = 169.4f;            // un jouet qui dépasse ce X (au sol de l'arène) déclenche l'apparition
    public float xTrone = 173.83f;                // debout sur la selle de sa moto-trône
    [Tooltip("Profondeur du trône derrière le couloir de jeu (m)")] public float troneDerriere = 1.2f;
    [Tooltip("Hauteur de la selle (m)")] public float troneHaut = 1.25f;
    public float xAtterrissage = 174.0f;

    [Header("Mouvement (m/s)")]
    public float vitesseMarche = 0.3f, vitessePoursuite = 0.5f, vitesseCharge = 1.6f;
    public Vector2 pauseEntreAttaques = new Vector2(0.9f, 1.8f);
    public float pauseApresCoup = 1.4f;

    [Header("Combat")]
    public bool combat = true;
    public int pvMax = 8;
    public float intervalleRepos = 16f, dureeRepos = 7f, reposApresDegat = 3f, invulnerable = 0.6f;
    public float porteeGlissade = 0.28f, soinIntervalle = 45f, etourdiApresCoup = 1.1f;
    [Tooltip("Hauteur du dessus de la tête (m)")] public float hauteurTete = 0.42f;
    [Tooltip("Demi-largeur du rat le long du couloir (m)")] public float rayon = 0.14f;
    [Tooltip("Temps passé dans son dos avant le coup de queue (s)")] public float reactionDemiTour = 0.7f;

    enum S { Dort, Intro, Patrouille, Poursuite, Annonce, Batte, Queue, Elan, Charge, Recul, Repos, Sonne, Vaincu }
    S state = S.Dort, nextAttack;
    float pivotLift, stateT, facing = -1f, patrolDir = 1f, cooldown, floorY, laneZ, demiTourT, chargeFin;
    bool introDone, impactFait;
    Vector3 R = Vector3.left, D = Vector3.back;
    readonly Dictionary<Proto25DPlayer, float> hurtAt = new Dictionary<Proto25DPlayer, float>();
    readonly HashSet<Proto25DPlayer> dejaTouche = new HashSet<Proto25DPlayer>();
    readonly Dictionary<Proto25DPlayer, Vector3> avant = new Dictionary<Proto25DPlayer, Vector3>();
    string clipCourant;
    ParticleSystem psDust, psSmoke, psSparks; Material psMat; Light phare; readonly List<(Light l, float i)> feux = new List<(Light, float)>();
    float bars, title, alerte;

    static ToyRatBoss inst;                                              // le Rat King
    /// Survol des égouts (ToyIntroPartie) : le Rat King est montré sur son estrade avant son arrivée à moto.
    public static bool Apercu;
    // ---- présentation dans le survol des égouts (02/01/2027, Rafael : « avec des animations, pas immobile ») ----
    static string presente; static float presenteX;
    public static void Presenter(string nom, float x) { presente = nom; presenteX = x; }
    bool ap; float apT; int apCoup;
    /// Il arrive en courant devant la caméra (pas le Rat King : il est déjà sur son estrade), puis frappe deux fois.
    bool MajPresentation(float dt)
    {
        bool moi = presente == nomAffiche && Mathf.Abs(xTrone - presenteX) < 8f && anim && anim.gameObject.activeInHierarchy;
        if (!moi) { if (ap) { ap = false; transform.position = Trone(); clipCourant = null; Play("Idle", 0f); } return false; }
        if (!ap) { ap = true; apT = 0f; apCoup = 0; clipCourant = null; }
        apT += dt;
        float arrive = estRoi ? 0f : nomAffiche == "BRUISER" ? 1.05f : 0.8f, chemin = nomAffiche == "BRUISER" ? 0.8f : 1.3f;
        if (!estRoi) transform.position = At(presenteX) + R * (chemin * (1f - Mathf.Clamp01(apT / arrive)));
        if (apT < arrive) { facing = -1f; Play(nomAffiche == "BRUISER" ? "NormalRun" : clipCharge, 0.05f); Pose(0, 0); return true; }
        PoseToward(-D * 0.85f - R * 0.5f, 0, 0);                                         // de trois quarts, vers la caméra
        float[] quand = { arrive + 0.25f, arrive + 1.35f };
        for (int i = 0; i < 2; i++)
        {
            if (apCoup == i * 2 && apT >= quand[i])
            { apCoup++; Rejouer(i == 0 || !estRoi ? clipBatte : clipVentre, 0.08f); if (estRoi) ToyAudio.Sfx("rat_rire", i == 0 ? 0.9f : 0f, 1.1f, 0f); }
            if (apCoup == i * 2 + 1 && apT >= quand[i] + 0.43f)
            {
                apCoup++; ToyAudio.Sfx("rat_batte", 0.8f, nomAffiche == "BRUISER" ? 0.8f : 1f, 0f);
                ToyCameraManager.Shake(transform.position, nomAffiche == "RAZOR" ? 0.004f : 0.008f);
                var q = transform.position - D * 0.12f + Vector3.up * 0.03f; psDust.transform.position = q; psDust.Emit(35); psSparks.transform.position = q; psSparks.Emit(14);
            }
        }
        if (apCoup == 0) Play("Idle", 0.12f); else if (apCoup == 4 && apT > quand[1] + 1.1f) Play("Idle", 0.25f);
        return true;
    }
    /// Tous les rats boss de la scène : Rat King, RAZOR, BRUISER et leurs versions affaiblies (01/01/2027).
    public static readonly List<ToyRatBoss> Tous = new List<ToyRatBoss>();
    public static ToyRatBoss Inst => inst;
    /// Le Rat King est K.O. : le carton des jouets s'ouvre (ToyCartonJouets)
    public static bool EstVaincu => inst && inst.state == S.Vaincu;
    bool BarreVisible()
    {
        if (!combat || ToyScreens.InLobby || !ToyScreens.InGame) return false;
        return !(state == S.Dort || state == S.Intro || (state == S.Vaincu && stateT >= 4f));
    }
    /// Barre de vie à afficher : le rat boss réveillé le plus proche du jouet de tête.
    public static ToyRatBoss Barre
    {
        get
        {
            ToyRatBoss best = null; float bd = float.MaxValue;
            float lead = float.MinValue; foreach (var p in Proto25DPlayer.All) if (p) lead = Mathf.Max(lead, -p.transform.position.x);
            foreach (var b in Tous)
            {
                if (!b || !b.BarreVisible()) continue;
                float d = Mathf.Abs(-b.transform.position.x - lead);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }
    }
    int pv; float cycleT, reposReste, invulJusqua, soinT;
    public string NomBarre => nomAffiche;
    public int PvMax => pvMax;
    public float PvLisse { get; private set; } = 1f;
    public float PvFantome { get; private set; } = 1f;
    public float DernierCoup { get; private set; } = -9f;
    public float DernierSoin { get; private set; } = -9f;
    public bool EnRepos => state == S.Repos;
    public bool Vaincu => state == S.Vaincu;
    public float Repos01 => state == S.Repos ? Mathf.Clamp01(reposReste / Mathf.Max(0.01f, dureeRepos)) : 0f;
    public float AvantRepos => Mathf.Max(0f, intervalleRepos - cycleT);
    public string TexteRepos => "À BOUT DE SOUFFLE · SAUTE-LUI SUR LA TÊTE !";
    public string MotRepos => "SOUFFLE";
    public string Etat => state.ToString();
    public bool Reveille => state != S.Dort;
    public void Reveiller() { if (state == S.Dort && !ToyRoomTransition.Playing && !ToyBoss.CinematicPlaying && ToyScreens.InGame) StartCoroutine(Entree()); }

    void Start()
    {
        laneZ = transform.position.z; floorY = transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var h, 1f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) floorY = h.point.y;
        if (estRoi) inst = this;
        if (!Tous.Contains(this)) Tous.Add(this);
        if (!anim) anim = GetComponentInChildren<Animator>();
        if (!pivot) pivot = transform.Find("Pivot");
        if (pivot) pivotLift = pivot.localPosition.y;
        BuildFx();
        ToyBoss.ResetAllEvent += ResetBoss;
        ResetBoss();
    }
    void OnDestroy() { ToyBoss.ResetAllEvent -= ResetBoss; if (state == S.Intro) EndCinematic(); if (inst == this) inst = null; Tous.Remove(this); }

    float Along(Vector3 p) => Vector3.Dot(p, R);
    /// Point du couloir de jeu (X Blender), décalé vers la caméra et vers le haut.
    Vector3 At(float x, float versCamera = 0f, float up = 0f) => new Vector3(-x, floorY + up, laneZ) - D * versCamera;
    Vector3 Trone() => new Vector3(-xTrone, floorY + troneHaut, laneZ) + D * troneDerriere;   // derrière le couloir (loin de la caméra)

    void ResetBoss()
    {
        StopAllCoroutines();
        if (state == S.Intro) EndCinematic();
        if (!introDone) { state = S.Dort; transform.position = Trone(); facing = -1f; if (moto && motoPere) { moto.transform.SetParent(motoPere, false); moto.gameObject.SetActive(false); if (anim) anim.gameObject.SetActive(false); } }   // il arrive sur sa moto : caché avant
        else { state = S.Patrouille; transform.position = At(xAtterrissage); }
        stateT = 0f; cooldown = 1.5f; alerte = 0f;
        pv = pvMax; PvLisse = PvFantome = 1f; cycleT = 0f; reposReste = 0f; invulJusqua = 0f; DernierCoup = -9f; soinT = 0f; DernierSoin = -9f;
        avant.Clear(); dejaTouche.Clear();
        Play("Idle", 0f);
        if (state == S.Dort) PoseToward(-D, 0, 0); else Pose(0, 0);
    }

    // ------------------------------------------------------------------ animation
    void Play(string clip, float fade = 0.15f, float vitesse = 1f)
    {
        if (!anim || !anim.runtimeAnimatorController || !anim.gameObject.activeInHierarchy) return;
        anim.speed = vitesse;
        clip = Repli(clip);
        if (clip == clipCourant) return;
        clipCourant = clip;
        if (fade <= 0f) anim.Play(clip, 0, 0f); else anim.CrossFadeInFixedTime(clip, fade);
    }
    void Rejouer(string clip, float fade = 0.08f) { clipCourant = null; Play(clip, fade); }
    /// Clip absent du modèle (RAZOR et BRUISER n'ont pas tous les clips du Rat King) : un clip proche, sinon Idle.
    string Repli(string clip)
    {
        if (string.IsNullOrEmpty(clip)) return "Idle";
        if (anim.HasState(0, Animator.StringToHash(clip))) return clip;
        string[] essais = clip == clipKO ? new[] { clipSouffle, "LosingBalance", "Falling" }
                        : clip == clipSonne ? new[] { "PanickedLookBack", "LosingBalance" }
                        : clip == clipQueue || clip == clipVentre ? new[] { clipBatte, "BatSmash" }
                        : clip == clipSpawn ? new[] { "Landing", "Jump" }
                        : new[] { "Idle" };
        foreach (var e in essais) if (anim.HasState(0, Animator.StringToHash(e))) return e;
        return "Idle";
    }

    void Pose(float pitch, float roll, float hop = 0f)
    {
        if (!pivot) return;
        pivot.rotation = Quaternion.LookRotation(R * facing, Vector3.up) * Quaternion.Euler(pitch, yawOffset, roll);
        pivot.localPosition = Vector3.up * (pivotLift + hop);
    }
    void PoseToward(Vector3 look, float pitch, float roll)
    {
        if (!pivot) return;
        pivot.rotation = Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(pitch, yawOffset, roll);
        pivot.localPosition = Vector3.up * pivotLift;
    }

    // ------------------------------------------------------------------ boucle
    void Update()
    {
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) { R = Proto25DPlayer.All[0].right; D = Proto25DPlayer.All[0].depth; }
        float dt = Time.deltaTime; stateT += dt;
        UpdateFeux();
        if (state == S.Intro) return;
        if (ToyScreens.InLobby || !ToyScreens.InGame) return;

        if (state == S.Dort && estRoi && moto && anim && anim.gameObject.activeSelf != Apercu)
        {   // survol des égouts : debout au sol à l'endroit où il garera sa moto (pas en l'air, au-dessus du trône vide)
            anim.gameObject.SetActive(Apercu);
            var ap = At(xAtterrissage);                                                   // sur le dessus de ce qui est là (estrade du repaire)
            if (Physics.Raycast(ap + Vector3.up * 2.5f, Vector3.down, out var hs, 3f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) ap.y = hs.point.y;
            transform.position = Apercu ? ap : Trone();
        }
        if (state == S.Dort && MajPresentation(Mathf.Min(Time.unscaledDeltaTime, 0.05f))) return;
        if (state == S.Dort)
        {
            Play("Idle", 0.2f); PoseToward(-D, 0, 0);
            if (!ToyRoomTransition.Playing && !ToyBoss.CinematicPlaying && Triggered()) StartCoroutine(Entree());
            return;
        }
        if (state != S.Vaincu || stateT < 2f) ToyCameraBlender34.CadrerBoss(transform.position, transform.position + Vector3.up * (hauteurTete + 0.05f));   // la caméra recule pour le garder à l'image
        if (ToyBoss.CinematicPlaying && state != S.Vaincu) return;           // une autre cinématique (K.O. compris) : il attend
        if (combat && Combat(dt)) return;

        alerte = Mathf.MoveTowards(alerte, state == S.Annonce || state == S.Elan ? 1f : 0f, dt * 6f);
        var target = Target(out float d, out float dy);
        cooldown -= dt;
        switch (state)
        {
            case S.Patrouille:
                if (target) { Go(S.Poursuite); break; }
                { float s = Along(transform.position); if (s <= xMin + 0.02f) patrolDir = 1f; else if (s >= xMax - 0.02f) patrolDir = -1f; }
                Move(patrolDir, vitesseMarche, dt); Play("NormalRun", 0.2f, 0.7f); Pose(0, 0);
                break;

            case S.Poursuite:
            {
                if (!target) { Go(S.Patrouille); break; }
                bool derriere = Mathf.Abs(d) > 0.04f && Mathf.Sign(d) != facing;
                if (derriere)
                {   // il met un instant à se retourner : on peut lui glisser dans le dos ; s'il y reste, coup de queue
                    demiTourT += dt;
                    if (demiTourT > reactionDemiTour && Mathf.Abs(d) < 0.6f && cooldown <= 0f) { StartAttack(S.Queue, facing); break; }
                    if (demiTourT < reactionDemiTour) { Play("PanickedLookBack", 0.15f, 0.8f); Move(facing, vitessePoursuite * 0.25f, dt); Pose(0, 0); break; }
                }
                demiTourT = 0f;
                if (cooldown <= 0f)
                {
                    float ad = Mathf.Abs(d);
                    if (dy < 0.12f && ad < 0.7f) { StartAttack(S.Batte, d); break; }
                    if (dy > 0.12f && dy < 0.55f && ad < 0.45f) { StartAttack(S.Queue, d); break; }
                    if (dy < 0.15f && ad > 1.3f) { StartAttack(S.Elan, d); break; }
                }
                if (Mathf.Abs(d) > 0.3f) { Move(Mathf.Sign(d), vitessePoursuite, dt); Play("NormalRun", 0.15f); }
                else { facing = Mathf.Sign(d == 0 ? facing : d); Play("Idle", 0.2f); }
                Pose(0, 0);
                break;
            }

            case S.Annonce:                                                    // il s'arrête et tremble : l'attaque arrive
            {
                Play("Idle", 0.1f, 1.6f);
                Pose(-4f * Mathf.Clamp01(stateT / 0.3f), Mathf.Sin(Time.time * 60f) * 2.5f);
                if (stateT > 0.42f) { Go(nextAttack); impactFait = false; Rejouer(nextAttack == S.Batte ? clipBatte : clipQueue, 0.06f); }
                break;
            }

            case S.Batte:                                                      // impact entre 0,43 et 0,52 s (clip de 1 s)
            {
                Pose(0, 0);
                if (stateT >= 0.43f && !impactFait)
                {
                    impactFait = true;
                    Vector3 p = At(Along(transform.position) + facing * 0.32f);
                    psDust.transform.position = p + Vector3.up * 0.02f; psDust.Emit(45); psSparks.transform.position = p + Vector3.up * 0.05f; psSparks.Emit(20);
                    ToyCameraManager.Shake(p, 0.012f); ToyAudio.Sfx("rat_batte", 0.95f);
                }
                if (stateT >= 0.43f && stateT < 0.56f) HurtBox(facing * 0.35f, 0.55f, 0.1f, "la batte du rat");   // onde de choc au ras du sol
                if (stateT > 1.0f) Finish();
                break;
            }

            case S.Queue:                                                      // balayage entre 0,26 et 0,62 s (clip de 0,97 s)
            {
                Pose(0, 0);
                if (stateT >= 0.26f && !impactFait) { impactFait = true; ToyAudio.Sfx("rat_queue", 0.9f); psDust.transform.position = transform.position + Vector3.up * 0.03f; psDust.Emit(15); }
                if (stateT >= 0.26f && stateT < 0.62f) HurtBox(0f, 0.6f, 0.55f, "la queue du rat");
                if (stateT > 0.97f) Finish();
                break;
            }

            case S.Elan:                                                       // il prend son élan (SuddenBoost), puis fonce
            {
                Play(clipElan, 0.08f);
                Pose(-6f * Mathf.Clamp01(stateT / 0.4f), Mathf.Sin(Time.time * 50f) * 2f);
                if (Random.value < dt * 20f) psDust.Emit(1);
                if (stateT > 0.75f) { Go(S.Charge); chargeFin = facing > 0 ? xMax : xMin; ToyAudio.Sfx("rat_moto", 0.5f, 1.4f); }
                break;
            }

            case S.Charge:
            {
                Play(clipCharge, 0.08f); Pose(8f, 0);
                bool moved = Move(facing, vitesseCharge, dt);
                if (Random.value < dt * 30f) { psDust.transform.position = transform.position + Vector3.up * 0.02f; psDust.Emit(1); }
                HurtBox(facing * 0.1f, 0.2f, 0.42f, "la charge du rat");
                if (!moved || Mathf.Abs(Along(transform.position) - chargeFin) < 0.02f)
                {   // il pile au bout et donne un coup de ventre
                    Rejouer(clipVentre, 0.06f); ToyAudio.Sfx("rat_ventre", 0.8f); psDust.transform.position = transform.position; psDust.Emit(25);
                    ToyCameraManager.Shake(transform.position, 0.008f); Go(S.Recul);
                }
                break;
            }

            case S.Recul:
            {
                Pose(0, 0);
                if (stateT < 0.45f) HurtBox(facing * 0.2f, 0.25f, 0.4f, "le ventre du rat");
                if (stateT > 0.9f) Play("Idle", 0.2f);
                if (stateT > pauseApresCoup) { facing = -facing; Go(S.Poursuite); }
                break;
            }
        }
    }

    // ------------------------------------------------------------------ combat
    bool Combat(float dt)
    {
        float f = pvMax > 0 ? pv / (float)pvMax : 0f;
        PvLisse = Mathf.MoveTowards(PvLisse, f, dt * 2.5f);
        if (Time.time - DernierCoup > 0.6f) PvFantome = Mathf.MoveTowards(PvFantome, PvLisse, dt * 0.6f);

        if (state == S.Vaincu)
        {
            anim.speed = 1f; Play(clipKO, 0.06f);
            Pose(0, 0);
            if (Random.value < dt * 5f) { psSmoke.transform.position = transform.position + Vector3.up * 0.2f; psSmoke.Emit(1); }
            return true;
        }
        if (soinIntervalle > 0f && pv < pvMax)
        {
            soinT += dt;
            if (soinT >= soinIntervalle) { soinT = 0f; pv++; DernierSoin = Time.time; ToyAudio.Sfx("boss_soin", 0.8f); }
        }
        else soinT = 0f;

        if (Time.time >= invulJusqua) Coups();
        Retenir();
        if (state == S.Vaincu) return true;

        if (state == S.Sonne)
        {
            Pose(0, Mathf.Sin(Time.time * 9f) * 6f * Mathf.Clamp01(1f - stateT / etourdiApresCoup));
            if (stateT > 0.5f) Play("Idle", 0.2f, 0.6f);
            if (Random.value < dt * 8f) { psSparks.transform.position = transform.position + Vector3.up * (hauteurTete + 0.05f); psSparks.Emit(1); }
            if (stateT > etourdiApresCoup) Finish();
            return true;
        }

        if (state != S.Repos)
        {
            cycleT += dt;
            bool attaque = state == S.Annonce || state == S.Batte || state == S.Queue || state == S.Elan || state == S.Charge || state == S.Recul;
            if (cycleT < intervalleRepos || attaque) return false;
            Go(S.Repos); reposReste = dureeRepos; Rejouer(clipSouffle, 0.15f); alerte = 0f;
        }

        // À BOUT DE SOUFFLE : il titube, puis halète sur place
        reposReste -= dt;
        if (stateT > 1.0f) Play("Idle", 0.3f, 0.45f);
        Pose(6f + 3f * Mathf.Sin(Time.time * 3f), Mathf.Sin(Time.time * 1.7f) * 4f);
        if (Random.value < dt * 3f) { psSmoke.transform.position = transform.position + Vector3.up * (hauteurTete * 0.85f) + R * facing * 0.08f; psSmoke.Emit(1); }
        if (reposReste <= 0f) { cycleT = 0f; cooldown = 0.8f; Go(S.Poursuite); }
        return true;
    }

    bool Ecrase(Proto25DPlayer p, float da, float dy)
        => !p.IsGrounded && !p.IsGrappling && p.Velocity.y < 0.05f && dy > hauteurTete * 0.6f && dy < hauteurTete + 0.12f && Mathf.Abs(da) < rayon + 0.04f;
    bool Glisse(Proto25DPlayer p, float da, float dy)
    {
        if (!p.IsSliding || Mathf.Abs(da) > porteeGlissade || dy > 0.15f) return false;
        if (state == S.Repos) return true;
        return da * facing < 0.04f && Vector3.Dot(p.Velocity, R) * facing > 0.05f;     // par derrière, vers lui
    }
    void Retenir() { foreach (var p in Proto25DPlayer.All) if (p) avant[p] = new Vector3(p.transform.position.y - floorY, p.Velocity.y, p.IsGrounded ? 0f : 1f); }
    bool RetombeDessus(Proto25DPlayer p, float da, float dy)
    {
        if (Ecrase(p, da, dy)) return true;
        if (!avant.TryGetValue(p, out var a)) return false;
        return a.z > 0.5f && a.y < 0.05f && a.x > hauteurTete * 0.7f && dy <= hauteurTete + 0.12f && dy > hauteurTete * 0.3f && Mathf.Abs(da) < rayon + 0.06f;
    }

    void Coups()
    {
        var party = ToyPartyManager.Instance; float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            Vector3 q = p.transform.position;
            float da = Along(q) - me, dy = q.y - floorY;
            bool dessus = RetombeDessus(p, da, dy);
            bool glisse = !dessus && Glisse(p, da, dy);
            if (!glisse) dejaTouche.Remove(p);
            if (!dessus && (!glisse || dejaTouche.Contains(p))) continue;
            if (glisse) dejaTouche.Add(p);
            pv = Mathf.Max(0, pv - 1); DernierCoup = Time.time; invulJusqua = Time.time + invulnerable;
            hurtAt[p] = Time.time;
            ToyCameraManager.Shake(transform.position, dessus ? 0.011f : 0.008f); ToyCameraManager.Kick(-2f);
            psSparks.transform.position = transform.position + Vector3.up * (dessus ? hauteurTete : 0.15f); psSparks.Emit(24);
            ToyAudio.Sfx(dessus ? "ecrase" : "coup_boss", 0.85f); ToyAudio.Sfx("rat_couine", 0.9f, 1f, 0.1f);
            if (dessus) p.Rebondir(0.9f);
            if (pv <= 0)
            {
                Go(S.Vaincu); Rejouer(clipKO, 0.05f); ToyAudio.Sfx("rat_ko", 1f, 1f, 0f);
                psDust.transform.position = transform.position; psDust.Emit(50); return;
            }
            if (state == S.Repos) { reposReste = Mathf.Min(reposReste, reposApresDegat); Rejouer(clipSonne, 0.04f); }
            else { Go(S.Sonne); Rejouer(clipSonne, 0.04f); facing = da == 0f ? facing : Mathf.Sign(da); }
            return;
        }
    }

    void Go(S st) { state = st; stateT = 0f; demiTourT = 0f; }
    void StartAttack(S a, float d)
    {
        if (a != S.Queue) facing = Mathf.Sign(d == 0 ? facing : d);
        nextAttack = a;
        if (a == S.Elan) Go(S.Elan); else Go(S.Annonce);
    }
    void Finish() { cooldown = Random.Range(pauseEntreAttaques.x, pauseEntreAttaques.y); Pose(0, 0); Go(S.Poursuite); }

    bool Triggered()
    {
        var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (s >= declencheur && s <= xMax + 3f && h < 1.0f) return true;
        }
        return false;
    }

    Proto25DPlayer Target(out float dist, out float dy)
    {
        var party = ToyPartyManager.Instance; Proto25DPlayer best = null; float bs = float.MaxValue; dist = 0f; dy = 0f;
        float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (s < xMin - 1.4f || s > xMax + 1.4f || h > 2.4f) continue;
            float score = Mathf.Abs(s - me) + h;
            if (score < bs) { bs = score; best = p; dist = s - me; dy = h; }
        }
        return best;
    }

    bool Move(float dir, float speed, float dt)
    {
        if (state != S.Recul) facing = dir;
        float s = Along(transform.position), ns = Mathf.Clamp(s + dir * speed * dt, xMin, xMax);
        transform.position = At(ns);
        return Mathf.Abs(ns - s) > 1e-5f;
    }

    // ------------------------------------------------------------------ dégâts
    void Hurt(Proto25DPlayer p, string what)
    {
        if (p.Invulnerable || (hurtAt.TryGetValue(p, out float t) && Time.time - t < 1.2f)) return;   // 1,2 s : le jouet qui vient de frapper le boss
        hurtAt[p] = Time.time;
        ToyPartyManager.HurtByDanger(p, what);
        if (state == S.Charge) { Rejouer(clipVentre, 0.06f); Go(S.Recul); }
    }
    void HurtBox(float ahead, float half, float height, string what)
    {
        var party = ToyPartyManager.Instance; float c = Along(transform.position) + ahead;
        foreach (var p in Proto25DPlayer.All.ToArray())
        {
            if (!p || (party && !party.InPlay(p))) continue;
            float s = Along(p.transform.position), h = p.transform.position.y - floorY;
            if (Mathf.Abs(s - c) < half && h < height && h > -0.1f) { Hurt(p, what); return; }
        }
    }

    // ------------------------------------------------------------------ cinématique d'apparition
    /// Entrée en scène : moto (Rat King), saut dans l'arène (sous-boss) ou simple réveil (gardes affaiblies).
    IEnumerator Entree()
    {
        if (estRoi && moto) return IntroMoto();
        if (estRoi) return Intro();
        if (cinematique) return IntroSousBoss();
        return ReveilSimple();
    }

    IEnumerator ReveilSimple()
    {
        introDone = true; Go(S.Poursuite); cooldown = 0.8f;
        transform.position = At(xAtterrissage);
        Rejouer(clipBatte, 0.05f); ToyAudio.Sfx("rat_rire", 0.9f, 1.1f, 0f);
        ToyGrosMessages.Cri(nomAffiche + " !", transform.position + Vector3.up * (hauteurTete + 0.1f), new Color(1f, .45f, .2f));
        yield break;
    }

    /// Sous-boss (RAZOR, BRUISER) : il attend au fond de l'arène, ricane, bondit sur le couloir de jeu. Bandes noires et nom.
    IEnumerator IntroSousBoss()
    {
        state = S.Intro; introDone = true;
        ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true;
        Vector3 depart = Trone(), sol = At(xAtterrissage);
        transform.position = depart; facing = -1f; Play("Idle", 0f); PoseToward(-D, 0, 0);
        Vector3 cam0 = At(xAtterrissage - 1.3f, 1.5f, 0.55f), cam1 = At(xAtterrissage - 0.6f, 1.2f, 0.4f);
        ToyCameraBlender34.CineFov = 42f;
        const float tRire = 0.5f, tSaut = 1.6f, tSol = 2.3f, total = 4.6f;
        bool rire = false, saut = false, atterri = false;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            if (ToyScreens.Current != ToyScreens.Screen.Jeu && ToyScreens.Current != ToyScreens.Screen.Pause) break;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.6f));
            ToyCameraBlender34.CineWeight = w;
            bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - 2.5f) / 0.3f) * Mathf.Clamp01((total - 0.5f - t) / 0.3f);
            Vector3 cam = Vector3.Lerp(cam0, cam1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / total)));
            if (t >= tSol) { float sh = Mathf.Exp(-(t - tSol) * 5f) * 0.025f; cam += new Vector3(Mathf.Sin(t * 83f), Mathf.Sin(t * 71f), 0f) * sh; }
            ToyCameraBlender34.CinePos = cam;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(transform.position + Vector3.up * 0.25f - cam, Vector3.up);
            if (t >= tRire && !rire) { rire = true; Rejouer(clipBatte, 0.05f); ToyAudio.Sfx("rat_rire", 1f, 1.1f, 0f); }
            if (t >= tSaut && !saut) { saut = true; Rejouer("Jump", 0.05f); }
            if (t >= tSaut && t < tSol)
            {
                float u = (t - tSaut) / (tSol - tSaut);
                transform.position = Vector3.Lerp(depart, sol, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.4f;
            }
            if (t >= tSol && !atterri)
            {
                atterri = true; transform.position = sol; Rejouer("Landing", 0.05f);
                psDust.transform.position = sol + Vector3.up * 0.02f; psDust.Emit(60);
                ToyCameraManager.Shake(sol, 0.012f); ToyAudio.Sfx("rat_batte", 0.8f, 0.9f, 0f);
            }
            if (t < tSaut || t >= tSol) PoseToward(-D, 0, 0);
            yield return null;
        }
        transform.position = sol; facing = -1f;
        EndCinematic();
        Play("Idle", 0.2f); cooldown = 1.0f;
        Go(S.Poursuite);
    }

    /// Rat King : il arrive sur sa moto (clip SpawnMoto du rat et de la moto, 4 s), la gare sur l'estrade, puis bondit (Spawn).
    IEnumerator IntroMoto()
    {
        state = S.Intro; introDone = true;
        ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true;
        Vector3 trone = Trone(), sol = At(xAtterrissage);
        transform.position = trone; facing = -1f; PoseToward(Quaternion.AngleAxis(motoYaw, Vector3.up) * -D, 0, 0);
        moto.gameObject.SetActive(true); if (anim) anim.gameObject.SetActive(true);
        if (motoPere) { moto.transform.SetParent(motoPere, false); moto.transform.localPosition = Vector3.zero; moto.transform.localRotation = Quaternion.identity; moto.transform.localScale = Vector3.one; }
        moto.speed = 1f; moto.Play("SpawnMoto", 0, 0f); Rejouer("SpawnMoto", 0f);
        Vector3 cam0 = At(xTrone - 1.4f, 1.9f, troneHaut + 0.6f), cam1 = At(xTrone - 0.6f, 1.6f, troneHaut + 0.45f);
        ToyCameraBlender34.CineFov = 44f;
        float dureeMoto = Mathf.Max(1f, dureeSpawnMoto);
        float tSaut = dureeMoto + 0.3f, tSol = tSaut + 0.9f, total = tSol + 2.6f;
        bool vroum = false, rire = false, saut = false, atterri = false;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            if (ToyScreens.Current != ToyScreens.Screen.Jeu && ToyScreens.Current != ToyScreens.Screen.Pause) break;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.7f));
            ToyCameraBlender34.CineWeight = w;
            bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - tSol - 0.3f) / 0.3f) * Mathf.Clamp01((total - 0.6f - t) / 0.3f);
            Vector3 cam = Vector3.Lerp(cam0, cam1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tSaut)));
            Vector3 aim = trone + Vector3.up * 0.25f;
            if (t >= tSaut)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - tSaut) / 1.2f));
                cam = Vector3.Lerp(cam1, At(xAtterrissage - 0.35f, 1.3f, 0.55f), u);
                aim = Vector3.Lerp(aim, transform.position + Vector3.up * 0.28f, u);
            }
            if (t >= tSol) { float sh = Mathf.Exp(-(t - tSol) * 5f) * 0.03f; cam += new Vector3(Mathf.Sin(t * 83f), Mathf.Sin(t * 71f), 0f) * sh; }
            ToyCameraBlender34.CinePos = cam;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(aim - cam, Vector3.up);
            if (!vroum) { vroum = true; ToyAudio.Sfx("rat_moto", 1f, 1f, 0f); }
            if (t < dureeMoto && Random.value < 0.4f) { psSmoke.transform.position = transform.position + Vector3.up * 0.05f; psSmoke.Emit(1); }
            if (t >= dureeMoto - 0.6f && !rire) { rire = true; ToyAudio.Sfx("rat_rire", 1f, 1f, 0f); }
            if (t >= tSaut && !saut)
            {
                saut = true;
                moto.transform.SetParent(transform.parent, true);            // la moto reste garée sur l'estrade
                Rejouer(clipSpawn, 0.05f);
            }
            if (t >= tSaut && t < tSol)
            {
                float u = (t - tSaut) / (tSol - tSaut);
                transform.position = Vector3.Lerp(trone, sol, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.45f;
                PoseToward(Vector3.Slerp(-D, -D * 0.6f + R * -0.4f, u).normalized, 0, 0);
            }
            if (t >= tSol && !atterri)
            {
                atterri = true; transform.position = sol;
                psDust.transform.position = sol + Vector3.up * 0.02f; psDust.Emit(70);
                ToyCameraManager.Shake(sol, 0.014f); ToyAudio.Sfx("rat_batte", 0.8f, 0.8f, 0f);
            }
            if (t >= tSol) PoseToward(-D, 0, 0);
            yield return null;
        }
        transform.position = sol; facing = -1f;
        if (moto && moto.transform.parent == motoPere) moto.transform.SetParent(transform.parent, true);
        if (anim) anim.gameObject.SetActive(true);
        EndCinematic();
        Play("Idle", 0.2f); cooldown = 1.0f;
        Go(S.Poursuite);
    }

    IEnumerator Intro()
    {
        state = S.Intro; introDone = true;
        ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true;
        Vector3 trone = Trone(), sol = At(xAtterrissage);
        transform.position = trone; facing = -1f; Play("Idle", 0f); PoseToward(-D, 0, 0);
        Vector3 focusTrone = trone + Vector3.up * 0.3f;
        // caméra au-dessus du pont-tuyau, à hauteur de la selle, qui plonge légèrement sur le trône
        Vector3 cam0 = At(xTrone - 1.0f, 1.7f, troneHaut + 0.55f), cam1 = At(xTrone - 0.45f, 1.55f, troneHaut + 0.5f);
        ToyCameraBlender34.CineFov = 40f;
        const float tVroum = 0.6f, tRire = 1.7f, tSaut = 2.6f, tSol = 3.5f, total = 6.6f;
        bool vroum = false, rire = false, saut = false, atterri = false;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            if (ToyScreens.Current != ToyScreens.Screen.Jeu && ToyScreens.Current != ToyScreens.Screen.Pause) break;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - t) / 0.7f));
            ToyCameraBlender34.CineWeight = w;
            bars = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((total - t) / 0.4f);
            title = Mathf.Clamp01((t - 3.9f) / 0.3f) * Mathf.Clamp01((total - 0.6f - t) / 0.3f);

            // caméra : lente approche du trône, puis elle suit le saut et recule sur l'atterrissage
            Vector3 cam = Vector3.Lerp(cam0, cam1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tSaut)));
            Vector3 aim = focusTrone;
            if (t >= tSaut)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - tSaut) / 1.2f));
                cam = Vector3.Lerp(cam1, At(xAtterrissage - 0.35f, 1.3f, 0.55f), u);
                cam += Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.35f;                     // arc : au-dessus du pont-tuyau
                aim = Vector3.Lerp(focusTrone, transform.position + Vector3.up * 0.28f, u);
            }
            if (t >= tSol) { float sh = Mathf.Exp(-(t - tSol) * 5f) * 0.03f; cam += new Vector3(Mathf.Sin(t * 83f), Mathf.Sin(t * 71f), 0f) * sh; }
            ToyCameraBlender34.CinePos = cam;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(aim - cam, Vector3.up);

            // la moto rugit : phare et feux qui s'emballent, fumée d'échappement
            if (t >= tVroum && !vroum) { vroum = true; ToyAudio.Sfx("rat_moto", 1f, 1f, 0f); }
            if (t >= tVroum && t < tSaut) { if (Random.value < 0.5f) { psSmoke.transform.position = trone + R * 0.45f + Vector3.up * -0.35f; psSmoke.Emit(1); } }
            if (t >= tRire && !rire) { rire = true; ToyAudio.Sfx("rat_rire", 1f, 1f, 0f); }
            if (t < tSaut) PoseToward(-D, 0, Mathf.Sin(t * 40f) * (t > tVroum ? 1.5f : 0f));

            // il bondit du trône (clip Spawn) et retombe sur le couloir de jeu
            if (t >= tSaut && !saut) { saut = true; Rejouer(clipSpawn, 0.05f); }
            if (t >= tSaut && t < tSol)
            {
                float u = (t - tSaut) / (tSol - tSaut);
                transform.position = Vector3.Lerp(trone, sol, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.45f;
                PoseToward(Vector3.Slerp(-D, -D * 0.6f + R * -0.4f, u).normalized, 0, 0);
            }
            if (t >= tSol && !atterri)
            {
                atterri = true; transform.position = sol;
                psDust.transform.position = sol + Vector3.up * 0.02f; psDust.Emit(70);
                ToyCameraManager.Shake(sol, 0.014f); ToyAudio.Sfx("rat_batte", 0.8f, 0.8f, 0f);
            }
            if (t >= tSol) PoseToward(-D, 0, 0);
            yield return null;
        }
        transform.position = sol; facing = -1f;
        EndCinematic();
        Play("Idle", 0.2f); cooldown = 1.0f;
        Go(S.Poursuite);
    }

    void EndCinematic()
    {
        ToyBoss.CinematicPlaying = false; Proto25DPlayer.Frozen = false;
        ToyCameraBlender34.CineWeight = 0f; bars = 0f; title = 0f;
    }

    // ------------------------------------------------------------------ effets
    void UpdateFeux()
    {
        // pendant l'intro, le phare de la moto et les fûts de feu s'emballent
        bool emballe = state == S.Intro;
        if (!estRoi) return;
        foreach (var f in feux) if (f.l) f.l.intensity = emballe ? f.i * (1.3f + 0.5f * Mathf.PerlinNoise(Time.time * 12f, f.i * 10f)) : f.l.intensity;
        if (phare) phare.intensity = emballe ? (Mathf.PerlinNoise(Time.time * 20f, 0f) > 0.35f ? 0.9f : 0.15f) : state == S.Dort ? 0.35f : 0f;
    }

    void BuildFx()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dd = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = Mathf.Clamp01(1f - dd); a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        psMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        psDust = Ps("Fx_Poussiere", new Color(0.55f, 0.52f, 0.5f), new Vector2(0.06f, 0.18f), new Vector2(0.6f, 1.3f), new Vector2(0.4f, 1.4f), 0.15f);
        psSmoke = Ps("Fx_Fumee", new Color(0.3f, 0.3f, 0.34f), new Vector2(0.05f, 0.12f), new Vector2(1.0f, 1.8f), new Vector2(0.1f, 0.35f), -0.05f);
        psSparks = Ps("Fx_Etincelles", new Color(1f, 0.8f, 0.3f), new Vector2(0.012f, 0.03f), new Vector2(0.25f, 0.5f), new Vector2(0.8f, 1.8f), 1.6f);
        { var lv = psSparks.limitVelocityOverLifetime; lv.enabled = false; }

        if (!estRoi) return;                                                 // sous-boss : pas de phare ni de feux du repaire
        // phare de la moto (lumière qui s'allume dans l'intro) et feux du repaire
        var lg = new GameObject("Phare_Moto"); lg.transform.SetParent(transform.parent, false);
        lg.transform.position = Trone() + R * 0.3f + Vector3.up * -0.2f;
        phare = lg.AddComponent<Light>(); phare.type = LightType.Point; phare.color = new Color(1f, 0.85f, 0.55f); phare.range = 1.2f; phare.intensity = 0f; phare.shadows = LightShadows.None;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.name.Contains("Fut_Feu") || l.name.Contains("Trone")) feux.Add((l, l.intensity));
    }

    ParticleSystem Ps(string name, Color c, Vector2 size, Vector2 life, Vector2 speed, float gravity)
    {
        var go = new GameObject(name); go.transform.SetParent(transform.parent, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 500; m.gravityModifier = gravity;
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var e = ps.emission; e.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.12f;
        go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.8f, 0.8f, 0.8f), 1) },
                  new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0f, 1) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.08f; limit.limit = 0.25f;
        var rd = go.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = psMat; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.layer = 2;
        ps.Play();
        return ps;
    }

    // ------------------------------------------------------------------ bandes noires, nom, alerte « ! »
    GUIStyle big, small, bang;
    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Resources.Load<Font>("UI/Polices/Bungee"), clipping = TextClipping.Overflow };
            small = new GUIStyle(big) { font = Resources.Load<Font>("UI/Polices/Archivo-Bold") };
            bang = new GUIStyle(big);
        }
        float H = Screen.height, W = Screen.width;
        var old = GUI.color;
        if (alerte > 0.01f && state != S.Intro && Camera.main)
        {   // « ! » rouge au-dessus de sa tête : une attaque arrive
            Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (hauteurTete + 0.16f));
            if (sp.z > 0f)
            {
                bang.fontSize = Mathf.RoundToInt(H * 0.07f * (0.8f + 0.2f * Mathf.Abs(Mathf.Sin(Time.time * 14f))));
                var r = new Rect(sp.x - 60, H - sp.y - 60, 120, 120);
                GUI.color = new Color(0, 0, 0, 0.7f * alerte); GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), "!", bang);
                GUI.color = new Color(1f, 0.2f, 0.15f, alerte); GUI.Label(r, "!", bang);
            }
        }
        if (state == S.Intro && bars > 0f)
        {
            float bh = H * 0.11f * bars;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, bh), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, H - bh, W, bh), Texture2D.whiteTexture);
            if (title > 0f)
            {
                big.fontSize = Mathf.RoundToInt(H * 0.085f); small.fontSize = Mathf.RoundToInt(H * 0.035f);
                float slide = (1f - title) * W * 0.06f;
                Rect r = new Rect(slide, H * 0.60f, W, H * 0.12f), r2 = new Rect(slide, H * 0.71f, W, H * 0.06f);
                GUI.color = new Color(0, 0, 0, 0.7f * title); GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), nomAffiche, big);
                GUI.color = new Color(1f, 0.55f, 0.15f, title); GUI.Label(r, nomAffiche, big);
                GUI.color = new Color(1, 1, 1, title); GUI.Label(r2, sousTitre, small);
            }
        }
        GUI.color = old;
    }
}
