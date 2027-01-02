/*
 ToyRatSoldat — rats du gang des égouts (chapitre 2, 01/01/2027). Modèle et animations : Rafael (blender/GenericBikerRat.glb
 -> blender/export_persos_ch2.py -> Boss/RatSoldat/RatSoldat@<Clip>.fbx).
   • rats de base (zones RAZOR et BRUISER) et soldats (territoire du Rat King) : même comportement, les soldats sont plus vifs ;
   • ronde sur leur sol (± ronde m), demi-tour au bord ; dès qu'un jouet approche (porteeVue), « ! » et ils viennent à lui ;
   • coup de tuyau (PipeAttack) annoncé : ils s'arrêtent, font un pas en avant et frappent ; s'ils ne peuvent pas avancer
     (bord, mur), ils attendent en le regardant ;
   • UN SAUT SUR LA TÊTE LES MET K.O. (le jouet rebondit) ;
   • 02/01/2027 (Rafael) : c'est toujours le coup de tuyau qui blesse. Les toucher de côté déclenche le coup aussitôt ;
   • ils reviennent à leur place quand la partie recommence (ToyBoss.ResetAllEvent).
 Placés par le menu « 10. Chapitre 2 » (Proto25DChapitre2Builder) aux marqueurs EG_MECA_Pnj_*. X Blender = −x Unity.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class ToyRatSoldat : MonoBehaviour
{
    public Transform pivot;
    public Animator anim;
    public bool soldat;
    [Tooltip("Demi-longueur de la ronde (m)")] public float ronde = 0.6f;
    public float vitesseRonde = 0.16f, vitesseChasse = 0.42f, porteeVue = 1.8f, porteeCoup = 0.24f;
    [Tooltip("Hauteur du dessus de la tête (m)")] public float hauteurTete = 0.2f;
    [Tooltip("Demi-largeur le long du couloir (m)")] public float rayon = 0.07f;
    public float yawOffset = 0f;

    enum S { Ronde, Chasse, Annonce, Coup, Recul, Ko }
    S state = S.Ronde;
    float stateT, facing = 1f, floorY, laneZ, x0, cooldown;
    bool coupFait, colle;                                                         // colle : coup déclenché par un contact (touche des deux côtés)
    const float Laisse = 1.6f;                                                    // il quitte sa ronde d'au plus 1,6 m
    string clip;
    Vector3 R = Vector3.left;
    readonly Dictionary<Proto25DPlayer, Vector3> avant = new Dictionary<Proto25DPlayer, Vector3>();
    static ParticleSystem poof;

    public bool Ko => state == S.Ko;

    // ---- présentation dans le survol des égouts (02/01/2027) : trois rats accourent et donnent un coup de tuyau chacun leur tour ----
    static readonly List<ToyRatSoldat> tous = new List<ToyRatSoldat>();
    int place = -1; float apT; int apCoup;
    public static void Presenter(bool oui, float x)
    {
        foreach (var r in tous) if (r && r.place >= 0) { r.place = -1; r.Revivre(); }
        if (!oui) return;
        var l = tous.FindAll(r => r && r.isActiveAndEnabled && r.state != S.Ko);
        l.Sort((a, b) => Mathf.Abs(a.x0 - x).CompareTo(Mathf.Abs(b.x0 - x)));
        for (int i = 0; i < 3 && i < l.Count; i++) { l[i].place = i; l[i].apT = 0f; l[i].apCoup = 0; l[i].apX = x + new[] { 0f, -0.4f, 0.4f }[i]; }
    }
    float apX;
    void Presentation(float dt)
    {
        apT += dt; float arrive = 0.7f + place * 0.15f, k = Mathf.Clamp01(apT / arrive);
        float s = apX + (1f - k) * 0.9f, y = floorY;
        if (Physics.Raycast(new Vector3(-s, -7.1f, laneZ), Vector3.down, out var h, 1f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) y = h.point.y;
        transform.position = new Vector3(-s, y, laneZ);
        Vector3 cam = Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0] ? -Proto25DPlayer.All[0].depth : Vector3.forward;
        if (pivot) pivot.rotation = Quaternion.LookRotation(k < 1f ? -R : cam * 0.8f - R * 0.5f, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);
        if (k < 1f) { Play("NormalRun", 0.05f, 1.2f); return; }
        float t1 = 1.1f + place * 0.45f, t2 = t1 + 1.35f;
        if (apCoup == 0 && apT > t1 || apCoup == 1 && apT > t2) { apCoup++; Rejouer("PipeAttack"); ToyAudio.Sfx("rat_couine", 0.35f, 1.2f, 0.1f); }
        else if (apCoup == 0 || apT > (apCoup == 1 ? t1 : t2) + 0.75f) Play("Idle", 0.15f);
    }

    void Start()
    {
        laneZ = transform.position.z; floorY = transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var h, 1f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) floorY = h.point.y;
        x0 = -transform.position.x;
        if (!anim) anim = GetComponentInChildren<Animator>();
        if (!pivot) pivot = transform.Find("Pivot");
        if (soldat) { vitesseRonde *= 1.3f; vitesseChasse *= 1.2f; porteeVue *= 1.2f; }
        facing = Random.value < 0.5f ? -1f : 1f;
        stateT = Random.value;
        ToyBoss.ResetAllEvent += Revivre; tous.Add(this);
        Revivre();
    }
    void OnDestroy() { ToyBoss.ResetAllEvent -= Revivre; tous.Remove(this); }

    void Revivre()
    {
        state = S.Ronde; stateT = 0f; cooldown = 0.5f;
        transform.position = new Vector3(-x0, floorY, laneZ);
        if (pivot) { pivot.gameObject.SetActive(true); pivot.localScale = Vector3.one * Mathf.Abs(pivot.localScale.x); }
        Play("Idle", 0f);
    }

    float Along(Vector3 p) => Vector3.Dot(p, R);
    void Play(string c, float fade = 0.12f, float vitesse = 1f)
    {
        if (!anim || !anim.runtimeAnimatorController || !anim.gameObject.activeInHierarchy) return;
        anim.speed = vitesse;
        if (c == clip) return;
        if (!anim.HasState(0, Animator.StringToHash(c))) c = "Idle";
        clip = c;
        if (fade <= 0f) anim.Play(c, 0, 0f); else anim.CrossFadeInFixedTime(c, fade);
    }
    void Rejouer(string c, float fade = 0.06f) { clip = null; Play(c, fade); }

    void Update()
    {
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) R = Proto25DPlayer.All[0].right;
        float dt = Time.deltaTime; stateT += dt;
        if (place >= 0) { Presentation(Mathf.Min(Time.unscaledDeltaTime, 0.05f)); return; }
        if (state == S.Ko) { Mourir(dt); return; }
        if (ToyScreens.InLobby || !ToyScreens.InGame || ToyBoss.CinematicPlaying || Proto25DPlayer.Frozen) { Play("Idle"); Pose(); return; }
        cooldown -= dt;

        var cible = Cible(out float da);
        switch (state)
        {
            case S.Ronde:
                if (cible && cooldown <= 0f) { state = S.Chasse; stateT = 0f; ToyGrosMessages.Cri("!", transform.position + Vector3.up * (hauteurTete + 0.08f), new Color(1f, .3f, .2f)); break; }
                {
                    float s = Along(transform.position);
                    if (s >= x0 + ronde) facing = -1f; else if (s <= x0 - ronde) facing = 1f;
                    Avancer(facing, vitesseRonde, dt, x0 - ronde, x0 + ronde); Play("NormalRun", 0.2f, 0.6f);
                }
                break;
            case S.Chasse:
                if (!cible || stateT > 7f) { state = S.Ronde; stateT = 0f; cooldown = 1f; break; }
                facing = Mathf.Sign(da == 0f ? facing : da);
                if (Mathf.Abs(da) < porteeCoup) { state = S.Annonce; stateT = 0f; Play("Idle", 0.1f, 1.8f); break; }
                if (Avancer(facing, vitesseChasse, dt, x0 - ronde - Laisse, x0 + ronde + Laisse)) Play("NormalRun", 0.12f, 1.15f);
                else { facing = Mathf.Sign(da == 0f ? facing : da); Play("Idle", 0.12f, 1.5f); }        // bloqué : il le guette
                break;
            case S.Annonce:
                if (cible && Mathf.Abs(da) > 0.02f) facing = Mathf.Sign(da);
                if (stateT > (soldat ? 0.25f : 0.35f)) Frapper(false);
                break;
            case S.Coup:
                if (!coupFait && !colle) Avancer(facing, 0.5f, dt, x0 - ronde - Laisse, x0 + ronde + Laisse);    // un pas en avant avec le coup
                if (!coupFait && stateT > 0.3f)                                     // le tuyau touche le sol à 0,30 s dans le clip
                {
                    coupFait = true; float sens = facing;                        // Blesser retourne le rat : on garde le sens du coup
                    foreach (var p in Proto25DPlayer.All)
                    {
                        if (!p) continue;
                        float d = Along(p.transform.position) - Along(transform.position), dy = p.transform.position.y - floorY;
                        if ((colle || d * sens > -0.04f) && Mathf.Abs(d) < porteeCoup + 0.06f && dy < hauteurTete + 0.1f) Blesser(p, "un coup de tuyau");
                    }
                }
                if (stateT > 0.75f && state == S.Coup) { state = S.Chasse; stateT = 0f; cooldown = 0.6f; }
                break;
            case S.Recul:                                                        // il vient de toucher : il s'écarte pour laisser repartir le jouet
                if (stateT < 0.45f) break;                                       // il finit son geste avant de s'écarter
                if (fuite != 0f) { facing = fuite; fuite = 0f; }
                Avancer(facing, vitesseChasse, dt, x0 - ronde - Laisse, x0 + ronde + Laisse); Play("NormalRun", 0.12f, 1f);
                if (stateT > 1.8f) { state = S.Ronde; stateT = 0f; cooldown = 0.8f; }
                break;
        }
        Contacts();
        Pose();
        foreach (var p in Proto25DPlayer.All) if (p) avant[p] = new Vector3(p.transform.position.y - floorY, p.Velocity.y, p.IsGrounded ? 0f : 1f);
    }

    Proto25DPlayer Cible(out float da)
    {
        da = 0f; Proto25DPlayer best = null; float bd = porteeVue; var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p)) || p.Invulnerable) continue;
            float d = Along(p.transform.position) - Along(transform.position), dy = p.transform.position.y - floorY;
            if (Mathf.Abs(d) < bd && dy > -0.15f && dy < 0.6f && !Physics.Linecast(transform.position + Vector3.up * 0.3f, new Vector3(p.transform.position.x, floorY + 0.3f, laneZ), Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) { bd = Mathf.Abs(d); best = p; da = d; }
        }
        return best;
    }

    void Frapper(bool contact) { state = S.Coup; stateT = 0f; coupFait = false; colle = contact; Rejouer("PipeAttack"); }
    float fuite;

    /// Avance d'un pas ; faux (et demi-tour) s'il est au bord, devant un mur, ou au bout de sa laisse.
    bool Avancer(float dir, float v, float dt, float a, float b)
    {
        float s = Along(transform.position), ns = Mathf.Clamp(s + dir * v * dt, a, b);
        if (Mathf.Abs(ns - s) < 1e-6f && dt > 0f) return false;
        if (Physics.Raycast(new Vector3(-s, floorY + 0.08f, laneZ), R * dir, rayon + 0.06f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) { facing = -dir; return false; }   // mur, caisse
        // pas de chute : il s'arrête au bord de son sol
        Vector3 devant = new Vector3(-(ns + dir * 0.06f), floorY + 0.1f, laneZ);
        if (!Physics.Raycast(devant, Vector3.down, 0.25f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) { facing = -dir; return false; }
        // ni sous une passerelle basse : on doit toujours pouvoir lui sauter sur la tête
        if (Couvert(devant + Vector3.up * 0.15f)) { facing = -dir; return false; }
        transform.position = new Vector3(-ns, floorY, laneZ); return true;
    }

    /// Plafond à moins de 0,45 m au-dessus de sa tête (passerelle, grille) : un jouet ne pourrait pas lui sauter dessus.
    public static bool Couvert(Vector3 tete) => Physics.Raycast(tete, Vector3.up, 0.45f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);

    void Contacts()
    {
        var party = ToyPartyManager.Instance; float me = Along(transform.position);
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            Vector3 q = p.transform.position; float da = Along(q) - me, dy = q.y - floorY;
            if (Mathf.Abs(da) > rayon + 0.08f) continue;
            // saut sur la tête : vu en l'air et au-dessus juste avant, ou qui tombe dessus maintenant
            bool dessus = (avant.TryGetValue(p, out var a) && a.z > 0.5f && a.y < 0.05f && a.x > hauteurTete * 0.6f && dy <= hauteurTete + 0.12f)
                          || (!p.IsGrounded && p.Velocity.y < -0.05f && dy > hauteurTete * 0.55f && dy < hauteurTete + 0.1f);
            if (dessus) { Ecrase(p); return; }
            if (dy < hauteurTete * 0.8f && Mathf.Abs(da) < rayon + 0.04f && !p.Invulnerable && state != S.Coup && state != S.Recul)
            { if (da != 0f) facing = Mathf.Sign(da); Frapper(true); }               // touché de côté : il frappe tout de suite
        }
    }

    void Blesser(Proto25DPlayer p, string quoi)
    {
        if (p.Invulnerable) return;
        float d = Along(p.transform.position) - Along(transform.position);
        fuite = d == 0f ? -facing : -Mathf.Sign(d); state = S.Recul; stateT = 0f;      // il recule à l'opposé du jouet
        ToyPartyManager.HurtByDanger(p, quoi);
    }

    void Ecrase(Proto25DPlayer p)
    {
        state = S.Ko; stateT = 0f;
        p.Rebondir(0.8f);
        ToyAudio.Sfx("ecrase", 0.9f); ToyAudio.Sfx("rat_couine", 0.8f, 1.3f, 0.1f);
        ToyCameraManager.Shake(transform.position, 0.006f);
        ToyGrosMessages.Cri("PAF !", transform.position + Vector3.up * (hauteurTete + 0.05f), new Color(1f, .8f, .2f));
        Poof(transform.position + Vector3.up * 0.08f);
    }

    void Mourir(float dt)
    {
        // aplati (façon Mario), puis il disparaît dans un nuage
        if (!pivot) return;
        float k = Mathf.Clamp01(stateT / 0.12f);
        float s0 = Mathf.Abs(pivot.localScale.x);
        pivot.localScale = new Vector3(s0, s0 * Mathf.Lerp(1f, 0.25f, k), s0);
        if (anim) anim.speed = 0f;
        if (stateT > 0.6f && pivot.gameObject.activeSelf) { Poof(transform.position + Vector3.up * 0.05f); pivot.gameObject.SetActive(false); }
    }

    void Pose()
    {
        if (!pivot || state == S.Ko) return;
        pivot.rotation = Quaternion.LookRotation(R * facing, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);
    }

    static void Poof(Vector3 pos)
    {
        if (!poof)
        {
            var go = new GameObject("Fx_Poof_Rats"); poof = go.AddComponent<ParticleSystem>();
            var m = poof.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); m.startColor = new Color(0.8f, 0.78f, 0.75f, 0.9f); m.loop = false; m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -0.05f;
            var em = poof.emission; em.rateOverTime = 0f;
            var sh = poof.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.04f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.material = new Material(Shader.Find("Sprites/Default"));
        }
        poof.transform.position = pos; poof.Emit(18);
    }
}
