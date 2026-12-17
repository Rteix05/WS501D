/*
 Banc de mesure du game feel (outil de test, aucun effet sur le jeu).
 Lancé par Anatidae > Tuning > Mesurer (ou ToyTuningOps.RunBench) : en Play, une arène isolée est construite loin
 du niveau, Cosmo y est piloté par des entrées scriptées (canal du pilote automatique), et chaque test mesure
 des grandeurs objectives. Résultat : <projet>/Proto25D_Tuning/Mesures/<étiquette>.json, puis sortie du Play.
*/
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class ToyTuningBench : MonoBehaviour
{
    public const string PrefKey = "ToyTuningBench_Label";
    public static string OutDir => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Proto25D_Tuning", "Mesures");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        string label = PlayerPrefs.GetString(PrefKey, "");
        if (string.IsNullOrEmpty(label)) return;
        PlayerPrefs.DeleteKey(PrefKey); PlayerPrefs.Save();
        new GameObject("ToyTuningBench").AddComponent<ToyTuningBench>().label = label;
    }

    public string label = "mesure";
    Proto25DPlayer p; Rigidbody rb;
    Vector3 O, R, D;                               // origine de l'arène, axe de course, profondeur
    Transform anchor;
    readonly SortedDictionary<string, float> m = new SortedDictionary<string, float>();

    IEnumerator Start()
    {
        yield return null;
        p = Proto25DPlayer.All.Count > 0 ? Proto25DPlayer.All[0] : null;
        if (!p) { Debug.LogError("[Banc] pas de joueur"); yield break; }
        rb = p.GetComponent<Rigidbody>();
        foreach (var b in FindObjectsByType<ToyPartyManager>(FindObjectsSortMode.None)) b.enabled = false;
        foreach (var b in FindObjectsByType<Proto25DDoor>(FindObjectsSortMode.None)) b.enabled = false;
        R = p.right; D = p.depth;
        O = new Vector3(0, 40f, 0) + D * 30f;        // loin des pièces
        BuildArena();
        Proto25DAutopilot.Active = true; Proto25DAutopilot.Bench = true;

        yield return Ground();
        yield return Jumps();
        yield return AirControl();
        yield return Fall();
        yield return Slide();
        yield return FlowTests();
        yield return Grapple();
        yield return Zoya();
        yield return Castle();
        yield return Traps();

        Proto25DAutopilot.Bench = false; Proto25DAutopilot.Active = false;
        Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ------------------------------------------------------------------ arène
    void BuildArena()
    {
        var root = new GameObject("Banc_Arene").transform;
        Box(root, "Sol", O + R * 10f - Vector3.up * 0.1f, 40f, 0.2f);
        Box(root, "Rebord_076", O + R * 30.5f + Vector3.up * 0.38f, 3f, 0.76f);     // rebord de 0,76 m (hauteur du bureau)
        anchor = new GameObject("Ancre_Banc").transform; anchor.SetParent(root);
        p.grapplePoints = new[] { anchor };
    }
    void Box(Transform parent, string n, Vector3 c, float along, float h)
    {
        var g = new GameObject(n); g.transform.SetParent(parent); g.transform.position = c;
        // l'axe X local de la boîte suit l'axe de course R
        g.transform.rotation = Quaternion.LookRotation(Vector3.Cross(R, Vector3.up), Vector3.up);
        g.AddComponent<BoxCollider>().size = new Vector3(along, h, 1f);
    }

    // ------------------------------------------------------------------ outils
    float Vx => Vector3.Dot(rb.linearVelocity, R);
    float Along => Vector3.Dot(p.transform.position - O, R);
    float H => p.transform.position.y - O.y;
    static void In(float x = 0, bool hold = false, bool down = false, bool grapple = false)
    { Proto25DAutopilot.X = x; Proto25DAutopilot.JumpHold = hold; Proto25DAutopilot.Down = down; Proto25DAutopilot.Grapple = grapple; Proto25DAutopilot.Jump = false; }
    IEnumerator Press() { p.BenchPressJump(); yield break; }      // au pas physique : reproductible
    IEnumerator Place(float along, float h = 0.002f)
    {
        In(); p.TeleportTo(O + R * along + Vector3.up * h, false);
        for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
    }
    IEnumerator Settle(float seconds) { float t = 0; while (t < seconds) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); } }
    IEnumerator RunUp(float along, float seconds) { yield return Place(along); In(1); yield return Settle(seconds); }
    void SetBoost(float t) { var f = typeof(Proto25DPlayer).GetField("boostTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f?.SetValue(p, t); }

    // ------------------------------------------------------------------ 1. sol
    IEnumerator Ground()
    {
        yield return Place(0.5f);
        In(1); float t = 0, a95 = -1; float x0 = Along;
        while (t < 2f) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); if (a95 < 0 && Vx >= 0.95f * p.runSpeed) { a95 = t; m["sol_distance_acceleration_m"] = Along - x0; } }
        m["sol_temps_vitesse_max_s"] = a95; m["sol_vitesse_max_ms"] = Vx;
        // arrêt
        In(0); t = 0; float xs = Along; float stop = -1;
        while (t < 2f) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); if (stop < 0 && Mathf.Abs(Vx) < 0.02f) { stop = t; break; } }
        m["sol_temps_arret_s"] = stop; m["sol_distance_arret_m"] = Along - xs;
        // demi-tour
        yield return RunUp(0.5f, 1.2f);
        In(-1); t = 0; float zero = -1, back = -1;
        while (t < 2f) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); if (zero < 0 && Vx <= 0) zero = t; if (back < 0 && Vx <= -0.95f * p.runSpeed) { back = t; break; } }
        m["sol_demi_tour_arret_s"] = zero; m["sol_demi_tour_complet_s"] = back;
    }

    // ------------------------------------------------------------------ 2-3. sauts
    IEnumerator JumpMeasure(string key, bool hold, float runSeconds, bool sprint, bool dbl)
    {
        if (runSeconds > 0) { yield return RunUp(1f, runSeconds); if (sprint) { SetBoost(5f); yield return Settle(1.2f); } }
        else yield return Place(1f);
        float y0 = H, xTake = Along, t = 0, apexT = 0, apex = 0; bool left = false; bool usedDbl = false;
        In(runSeconds > 0 ? 1 : 0, hold);
        yield return Press();
        while (t < 3f)
        {
            t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            if (sprint) SetBoost(5f);
            if (!p.IsGrounded) left = true;
            if (H - y0 > apex) { apex = H - y0; apexT = t; }
            if (dbl && !usedDbl && left && rb.linearVelocity.y <= 0f) { usedDbl = true; yield return Press(); }
            if (left && p.IsGrounded) break;
        }
        m[key + "_hauteur_m"] = apex; m[key + "_montee_s"] = apexT; m[key + "_descente_s"] = t - apexT; m[key + "_vol_s"] = t;
        if (runSeconds > 0) m[key + "_portee_m"] = Along - xTake;
        In(); yield return Settle(0.4f);
    }
    IEnumerator Jumps()
    {
        yield return JumpMeasure("saut_maintenu", true, 0, false, false);
        yield return JumpMeasure("saut_court", false, 0, false, false);
        yield return JumpMeasure("saut_course", true, 1.2f, false, false);
        yield return JumpMeasure("saut_sprint", true, 1.2f, true, false);
        yield return JumpMeasure("double_saut", true, 0, false, true);
    }

    // ------------------------------------------------------------------ 2. contrôle en l'air
    IEnumerator AirControl()
    {
        yield return RunUp(1f, 1.2f);
        In(1, true); yield return Press();
        yield return Settle(0.05f);
        float v0 = Vx; In(-1, true);
        yield return Settle(0.3f);
        m["air_variation_vitesse_0_3s_ms"] = v0 - Vx;
        In(); yield return Settle(0.8f);
    }

    // ------------------------------------------------------------------ 5. chute / réception
    IEnumerator Fall()
    {
        yield return Place(29.4f, 0.762f);                // sur le rebord de 0,76 m
        In(-1); float t = 0, minVy = 0; bool left = false;
        while (t < 4f)
        {
            t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            minVy = Mathf.Min(minVy, rb.linearVelocity.y);
            if (!p.IsGrounded) left = true;
            if (left && p.IsGrounded && H < 0.05f) break;
        }
        m["chute_076_vitesse_impact_ms"] = -minVy; m["chute_076_duree_s"] = t; m["chute_076_retard_reception_s"] = Mathf.Max(0, p.LandLag);
        In(); yield return Settle(0.5f);
    }

    // ------------------------------------------------------------------ 5. glissade
    IEnumerator Slide()
    {
        yield return RunUp(1f, 1.2f);
        float x0 = Along, t = 0; In(1, false, true);
        yield return new WaitForFixedUpdate();
        bool started = false;
        while (t < 3f) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); if (p.IsSliding) started = true; else if (started) break; }
        m["glissade_duree_s"] = started ? t : -1; m["glissade_distance_m"] = Along - x0;
        In(); yield return Settle(0.6f);
    }

    // ------------------------------------------------------------------ 5b. flow façon Mirror's Edge (si flowMovement)
    IEnumerator FlowTests()
    {
        var root = GameObject.Find("Banc_Arene").transform;
        Box(root, "Flow_Marche", O + R * 15.5f + Vector3.up * 0.015f, 1.0f, 0.03f);
        Box(root, "Flow_Obstacle", O + R * 18.15f + Vector3.up * 0.04f, 0.3f, 0.08f);
        Box(root, "Flow_Mur", O + R * 21.05f + Vector3.up * 0.6f, 0.1f, 1.2f);
        float dt = Time.fixedDeltaTime;
        // a) marche de 3 cm à vitesse de course
        yield return RunUp(13.6f, 1.2f);
        float v0 = Vx, vmin = 99, t = 0, hmax = 0; while (t < 3f && Along < 16.3f) { t += dt; yield return new WaitForFixedUpdate(); vmin = Mathf.Min(vmin, Vx); hmax = Mathf.Max(hmax, H); }
        m["flow_marche_3cm_franchie"] = Along >= 16.3f ? 1 : 0; m["flow_marche_vitesse_gardee"] = vmin / Mathf.Max(0.01f, v0);
        // b) obstacle de 8 cm au sprint
        yield return RunUp(16.4f, 0.5f); SetBoost(5f); t = 0; while (t < 1.2f && Along < 17.7f) { t += dt; SetBoost(5f); yield return new WaitForFixedUpdate(); }
        v0 = Vx; vmin = 99; t = 0;
        while (t < 3f && Along < 18.7f) { t += dt; SetBoost(5f); yield return new WaitForFixedUpdate(); vmin = Mathf.Min(vmin, Vx); }
        m["flow_obstacle_8cm_franchi"] = Along >= 18.7f ? 1 : 0; m["flow_obstacle_vitesse_gardee"] = vmin / Mathf.Max(0.01f, v0);
        In(); yield return Settle(0.4f);
        // c) course murale : sprint, saut à 0,35 m du mur, on pousse contre le mur
        yield return RunUp(19.0f, 0.4f); SetBoost(5f);
        while (Along < 20.62f) { SetBoost(5f); yield return new WaitForFixedUpdate(); }
        float y0 = H; In(1, true); yield return Press(); t = 0; hmax = 0; bool ran = false;
        while (t < 1.5f) { t += dt; yield return new WaitForFixedUpdate(); hmax = Mathf.Max(hmax, H - y0); ran |= p.IsWallRunning; if (t > 0.2f && p.IsGrounded) break; }
        m["flow_mur_hauteur_max_m"] = hmax; m["flow_mur_course_declenchee"] = ran ? 1 : 0;
        In(); yield return Settle(0.5f);
        // c2) ↑ maintenu à l'arrêt face au mur : course murale directe
        yield return Place(20.92f); In(1); yield return Settle(0.15f); In(0);
        y0 = H; Proto25DAutopilot.Up = true; t = 0; hmax = 0; ran = false;
        while (t < 1.2f) { t += dt; yield return new WaitForFixedUpdate(); hmax = Mathf.Max(hmax, H - y0); ran |= p.IsWallRunning; if (t > 0.3f && p.IsGrounded) break; }
        Proto25DAutopilot.Up = false;
        m["flow_mur_haut_hauteur_max_m"] = hmax; m["flow_mur_haut_declenchee"] = ran ? 1 : 0;
        In(); yield return Settle(0.5f);
        // d) chute de 0,76 m avec ↓ maintenu : glissade à l'atterrissage
        yield return Place(29.4f, 0.762f);
        In(-1, false, false); t = 0; while (t < 0.5f && p.IsGrounded) { t += dt; yield return new WaitForFixedUpdate(); }
        In(-1, false, true); float vs = 0, xl = 0; bool landed = false, slid = false; t = 0;
        while (t < 3f) { t += dt; yield return new WaitForFixedUpdate(); if (!landed && p.IsGrounded) { landed = true; xl = Along; } if (landed) { slid |= p.IsSliding; vs = Mathf.Max(vs, Mathf.Abs(Vx)); if (slid && !p.IsSliding) break; } }
        m["flow_chute_glissade"] = slid ? 1 : 0; m["flow_chute_glissade_vitesse_ms"] = vs; m["flow_chute_glissade_distance_m"] = Mathf.Abs(Along - xl);
        In(); yield return Settle(0.5f);
        // e) élan après un boost : boost fini, on continue à courir -> temps pour retomber à la vitesse de course
        yield return RunUp(1f, 0.4f); SetBoost(5f); yield return Settle(1.0f);
        SetBoost(0f); t = 0; float back = -1;
        while (t < 3f) { t += dt; yield return new WaitForFixedUpdate(); if (back < 0 && Vx <= p.runSpeed * 1.05f) { back = t; break; } }
        m["flow_elan_apres_boost_s"] = back;
        In(); yield return Settle(0.4f);
    }

    // ------------------------------------------------------------------ 4. grappin
    IEnumerator Grapple()
    {
        yield return RunUp(4f, 1.2f);
        anchor.position = O + R * (Along + 0.55f) + Vector3.up * 0.62f;
        float t = 0, vmax = 0, tTaut = -1, devMax = 0, x0 = Along;
        In(1, false, false, true);
        var line = p.rope;
        while (t < 2.0f)
        {
            t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            if (!p.IsGrappling) continue;
            vmax = Mathf.Max(vmax, rb.linearVelocity.magnitude);
            float ropeLen = Vector3.Distance(p.transform.position + Vector3.up * p.height * 0.7f, anchor.position);
            if (tTaut < 0 && rb.linearVelocity.y < 0.05f && t > 0.15f) tTaut = t;
            if (line && line.positionCount > 2)
            {
                Vector3 a = line.GetPosition(0), b = line.GetPosition(line.positionCount - 1);
                for (int i = 1; i < line.positionCount - 1; i++)
                    devMax = Mathf.Max(devMax, Vector3.Cross(b - a, line.GetPosition(i) - a).magnitude / Mathf.Max(1e-4f, (b - a).magnitude));
            }
            // lâcher en remontant, une fois passé devant l'ancre
            if (Vector3.Dot(p.transform.position - anchor.position, R) > 0.12f && rb.linearVelocity.y > 0f) break;
        }
        m["grappin_accroche"] = p.IsGrappling || t < 2f ? 1 : 0;
        m["grappin_temps_avant_balancement_s"] = tTaut;
        m["grappin_vitesse_max_ms"] = vmax;
        m["grappin_courbure_max_m"] = devMax;
        m["grappin_duree_balancement_s"] = t;
        // lâcher et projection
        float xr = Along, y0 = H, apex = 0; In(1, false, false, false); t = 0; bool left = false;
        while (t < 3f)
        {
            t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            apex = Mathf.Max(apex, H - y0);
            if (!p.IsGrounded) left = true;
            if (left && p.IsGrounded) break;
        }
        m["grappin_projection_portee_m"] = Along - xr; m["grappin_projection_hauteur_m"] = apex;
        m["grappin_parcours_total_m"] = Along - x0;
        In(); yield return Settle(0.3f);
    }

    // ------------------------------------------------------------------ 6b. grappin façon Zoya (si grappleZoya)
    // accroche visée, pendule libre (oscille, sans poussée), enroulement, lâcher qui garde la vitesse, tir raté qui rebondit
    IEnumerator Zoya()
    {
        if (!p.ZoyaMode) yield break;
        float dt = Time.fixedDeltaTime;
        // a) accroche en l'air : ancre à 0,52 m, 55° au-dessus de l'horizontale (direction de visée par défaut)
        anchor.position = O + R * 6f + Vector3.up * 1.6f;
        Vector3 handOff = Vector3.up * p.height * 0.7f;
        p.TeleportTo(anchor.position - R * 0.30f - Vector3.up * 0.43f - handOff, false);
        In(0, false, false, true);
        float t = 0; while (t < 0.6f && !p.IsGrappling) { t += dt; yield return new WaitForFixedUpdate(); }
        m["zoya_accroche"] = p.IsGrappling ? 1 : 0;
        if (!p.IsGrappling) { In(); yield break; }
        // b) pendule libre (grappin tenu, aucune autre entrée) : inversions de sens et amplitude
        int flips = 0; float last = 0, ampA = 0, ampB = 0, rope0 = p.RopeLength, slackMax = 0, periodT = -1, firstFlipT = -1;
        t = 0;
        while (t < 4f)
        {
            t += dt; yield return new WaitForFixedUpdate();
            float vx = Vx; if (Mathf.Abs(vx) > 0.03f) { if (last != 0 && Mathf.Sign(vx) != Mathf.Sign(last)) { flips++; if (flips == 1) firstFlipT = t; else if (flips == 3) periodT = t - firstFlipT; } last = vx; }
            slackMax = Mathf.Max(slackMax, Mathf.Abs(Vector3.Distance(p.HandPoint, anchor.position) - p.RopeLength));
            float rel = Mathf.Abs(Vector3.Dot(p.transform.position - anchor.position, R));
            if (t < 2f) ampA = Mathf.Max(ampA, rel); else ampB = Mathf.Max(ampB, rel);
        }
        m["zoya_pendule_inversions"] = flips;                  // >= 3 : ça oscille librement
        m["zoya_pendule_amplitude_debut_m"] = ampA;
        m["zoya_pendule_amplitude_fin_m"] = ampB;              // proche du début : peu d'amortissement
        m["zoya_corde_longueur_m"] = rope0;
        m["zoya_corde_ecart_max_m"] = slackMax;              // rigidité : ~0 = corde rigide
        m["zoya_pendule_periode_s"] = periodT;               // aller-retour complet
        // c) enroulement (↑ 0,5 s) puis déroulement (↓ 0,3 s)
        In(0, true, false, true); yield return Settle(0.5f);
        m["zoya_enroulement_m"] = rope0 - p.RopeLength;
        float r1 = p.RopeLength;
        In(0, false, true, true); yield return Settle(0.3f);
        m["zoya_deroulement_m"] = p.RopeLength - r1;
        // d) lâcher au creux de l'arc (vitesse max) : la vitesse doit être gardée
        In(1, false, false, true); yield return Settle(1.0f);
        In(0, false, false, true);
        float prevSpeed = 0; t = 0;
        while (t < 2f)
        {
            t += dt; yield return new WaitForFixedUpdate();
            float sp = rb.linearVelocity.magnitude;
            if (sp < prevSpeed - 0.002f && prevSpeed > 0.3f) break;   // on vient de passer le creux
            prevSpeed = sp;
        }
        Vector3 vBefore = rb.linearVelocity;
        In(); yield return new WaitForFixedUpdate();
        Vector3 vAfter = rb.linearVelocity;
        m["zoya_lacher_vitesse_avant_ms"] = vBefore.magnitude;
        m["zoya_lacher_rapport_vitesse"] = vAfter.magnitude / Mathf.Max(1e-4f, vBefore.magnitude);   // ~1
        m["zoya_lacher_ecart_direction_deg"] = Vector3.Angle(vBefore, vAfter);                      // ~0
        t = 0; while (t < 3f && !p.IsGrounded) { t += dt; yield return new WaitForFixedUpdate(); }
        // e) tir raté : le seul point accrochable est derrière (hors du cône) -> le crochet part, rebondit, n'accroche pas
        yield return Place(10f);
        anchor.position = O + R * 9.4f + Vector3.up * 0.5f;
        bool missed = false; System.Action<Vector3, bool> onMiss = (pt, hit) => missed = true;
        p.GrappleMissed += onMiss;
        bool fired = false, grabbed = false;
        In(0, false, false, true); t = 0;
        while (t < 1f) { t += dt; yield return new WaitForFixedUpdate(); fired |= p.IsFiring; grabbed |= p.IsGrappling; }
        p.GrappleMissed -= onMiss;
        m["zoya_rate_lance"] = fired ? 1 : 0; m["zoya_rate_rebondit"] = missed ? 1 : 0; m["zoya_rate_accroche_par_erreur"] = grabbed ? 1 : 0;
        In(); yield return Settle(0.3f);
    }

    // ------------------------------------------------------------------ niveau : pièges signalés en jeu (10/12/2026)
    // Cosmo est posé dans le creux, puis un « joueur simple » court vers la droite, saute devant un mur et refait un saut
    // en l'air (double saut) : on mesure s'il en sort sans grappin.
    IEnumerator Traps()
    {
        yield return Trap("piege_lit_chaise", 4.00f, 0.16f, 0.38f, 4.58f, 0.70f);        // poche du cartable -> dessus du bureau
        yield return Trap("piege_barriere", 11.40f, 0.01f, 2.15f, 12.20f, -5f);          // creux du couloir -> palier de l'escalier
        yield return Stairs("escalier_course", false);
        yield return Stairs("escalier_boost", true);
    }
    // descente de l'escalier du couloir (marches de 0,25 x 0,20 de X 12,30 à 15,33) : passe-t-on à travers ?
    IEnumerator Stairs(string key, bool boost)
    {
        p.TeleportTo(R * 12.20f + Vector3.up * 0.02f + D * 2.15f, false);
        In(); for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
        float t = 0, worst = 0, vmax = 0; int jumps = 0;
        while (t < 4f)
        {
            In(1, false);
            if (boost) SetBoost(0.5f);
            if (p.IsGrounded && t > 0.3f && jumps < 3 && (int)(t / 0.9f) > jumps) { jumps++; yield return Press(); }   // quelques sauts en descendant
            t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate();
            Vector3 pos = p.transform.position; float a = Vector3.Dot(pos, R);
            vmax = Mathf.Max(vmax, rb.linearVelocity.magnitude);
            if (a > 12.35f && a < 15.30f)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((a - 12.30f) / 0.25f), 0, 11);
                float surf = -0.20f * (k + 1);                 // dessus de la marche sous Cosmo
                worst = Mathf.Max(worst, surf - pos.y);        // > 0,05 : il est passé sous la marche
            }
        }
        m[key + "_enfoncement_max_m"] = worst;
        m[key + "_vitesse_max_ms"] = vmax;
        m[key + "_arrivee_y"] = p.transform.position.y;
        m[key + "_arrivee_x"] = Vector3.Dot(p.transform.position, R);
        In(); yield return Settle(0.2f);
    }
    IEnumerator Trap(string key, float a, float y, float d, float goalA, float goalY)
    {
        p.TeleportTo(R * a + Vector3.up * y + D * d, false);
        In(); for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
        float t = 0, dt = Time.fixedDeltaTime, air = 0, aMax = -99, yMax = -99; bool ok = false, second = false;
        while (t < 8f && !ok)
        {
            Vector3 pos = p.transform.position; float al = Vector3.Dot(pos, R);
            bool wall = Physics.Raycast(pos + Vector3.up * 0.05f, R, 0.12f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);
            In(1, true);
            if (p.IsGrounded) { air = 0; second = false; if (wall) yield return Press(); }
            else { air += dt; if (!second && air > 0.22f && rb.linearVelocity.y < 0.15f) { second = true; yield return Press(); } }
            t += dt; yield return new WaitForFixedUpdate();
            ok = al >= goalA && pos.y >= goalY; aMax = Mathf.Max(aMax, al); yMax = Mathf.Max(yMax, pos.y);
        }
        m[key + "_sorti"] = ok ? 1 : 0; m[key + "_temps_s"] = ok ? t : -1; m[key + "_avancee_max"] = aMax; m[key + "_hauteur_max"] = yMax;
        In(); yield return Settle(0.2f);
    }

    // ------------------------------------------------------------------ niveau : château de la chambre (x Blender 0,9 -> 1,6)
    // brique (0,12 m) -> palier (0,41 m, 10 cm de large) -> sommet (0,63 m). Stratégie de joueur simple, 3 essais de départ.
    IEnumerator Castle()
    {
        // repère : X Blender du point de départ (bac) = 0,30 m, échelle 1 le long de R
        float aSpawn = Vector3.Dot(p.spawn, R), lane = Vector3.Dot(p.spawn, D);
        Vector3 At(float xb) { Vector3 q = R * (aSpawn + xb - 0.30f) + D * lane; q.y = 0.25f;
            return Physics.Raycast(q, Vector3.down, out var h, 6f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore) ? h.point + Vector3.up * 0.002f : q; }
        float Xb() => Vector3.Dot(p.transform.position, R) - aSpawn + 0.30f;
        // route réelle (relevée sur le pilote) : on passe SOUS le château en glissade, au niveau du sol
        int ok = 0; float best = 0;
        foreach (float start in new[] { 1.23f, 1.26f, 1.29f })     // sol libre entre la brique et l'arche (x 1,36)
        {
            In(); p.TeleportTo(At(start), false);
            for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
            In(1, false, true);                                 // on court et on maintient « bas » : la glissade part dès 0,25 m/s
            float t = 0;
            float far = 0; var cap = p.GetComponent<CapsuleCollider>();
            while (t < 2.5f)
            {
                t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); far = Mathf.Max(far, Xb());
            }
            best = Mathf.Max(best, far); if (far > 1.75f) ok++;
        }
        m["niveau_sous_chateau_reussites_sur_3"] = ok; m["niveau_sous_chateau_x_max_m"] = best;
        In();
    }

    // ------------------------------------------------------------------ export
    void Save()
    {
        Directory.CreateDirectory(OutDir);
        var sb = new StringBuilder("{\n  \"etiquette\": \"" + label + "\",\n  \"date\": \"" + System.DateTime.Now.ToString("s") + "\"");
        foreach (var kv in m) sb.Append(",\n  \"" + kv.Key + "\": " + kv.Value.ToString("0.000", CultureInfo.InvariantCulture));
        sb.Append("\n}\n");
        File.WriteAllText(Path.Combine(OutDir, label + ".json"), sb.ToString());
        Debug.Log("[Banc] mesures écrites : " + label);
    }
}
