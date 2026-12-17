/*
 Prototype 2,5D — pilote automatique de test.
 Démarre si PlayerPrefs "Proto25D_Autopilot" = 1 (posé par Proto25DBuilder.AutopilotTest), ou avec la touche P.
 Il « joue » comme un joueur : court vers la droite, saute devant un obstacle, glisse sous un plafond bas,
 s'accroche au grappin quand un point est à portée. Il écrit sa progression et ses blocages dans
 <projet>/Proto25D_Autopilot/autopilot.log et prend des captures de la caméra de jeu.
 L'abscisse notée est le X de Blender (le long du couloir), en mètres.

 27/11/2026 — mode ROUTE au rez-de-chaussée : arrivé au pied de l'escalier (x ≥ 15,3), le bot suit les routes
 principales vérifiées dans blender/niveaux/rework_layout.py (couloir inférieur, cuisine, salon), étape par étape :
   j saut long (par-dessus un danger) · m marcher · s sauter (double saut si besoin) · c se laisser tomber · g grappin · l lanceur · v levier · gl glissade.
 Chaque étape a un temps max. En cas d'échec, il note « ÉCHEC » (+ capture), puis se replace au point visé
 (« coup de pouce ») pour tester la suite : le log liste ainsi TOUS les passages qui posent problème.
*/
using System.IO;
using System.Text;
using UnityEngine;

public class Proto25DAutopilot : MonoBehaviour
{
    public Proto25DPlayer player;
    public static bool Active;
    public static bool Bench;
    /// Banc de mesure : « haut » maintenu (course murale).
    public static bool Up;
    public static float X; public static bool Jump, JumpHold, Down, Grapple;

    float t, logT, shotT, stuckT, lastAlong, best, hookT, cooldownT; int shot, stuckCount; bool started;
    Transform hook, cooldownHook;
    readonly StringBuilder log = new StringBuilder(); string dir;

    void Start()
    {
        if (PlayerPrefs.GetInt("Proto25D_Autopilot", 0) == 1) { PlayerPrefs.SetInt("Proto25D_Autopilot", 0); PlayerPrefs.Save(); Begin(); }
    }
    void Begin()
    {
        Active = true; started = true;
        dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Proto25D_Autopilot");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        lastAlong = best = Along();
        log.AppendLine("t(s);x(m);hauteur(m);etat");
    }
    float Along() => Vector3.Dot(player.transform.position, player.right);

    void Update()
    {
        if (!started && Input.GetKeyDown(KeyCode.P)) Begin();
        if (!Active || Bench) return;          // le banc de mesure (ToyTuningBench) pilote lui-même les entrées
        t += Time.deltaTime;
        var p = player.transform.position; Vector3 r = player.right;
        float h = player.height;
        int mask = Proto25DPlayer.SolidMask;
        X = 1; Jump = false; Down = false;
        if (!routeOn && Along() >= 15.3f && p.y < FloorY + 0.3f) StartRoute();
        if (routeOn) { RouteUpdate(); Tail(); return; }
        bool foot = Physics.Raycast(p + Vector3.up * 0.03f, r, 0.10f, mask, QueryTriggerInteraction.Ignore)
                 || Physics.Raycast(p + Vector3.up * 0.10f, r, 0.10f, mask, QueryTriggerInteraction.Ignore);
        bool head = Physics.Raycast(p + Vector3.up * (h * 0.85f), r, 0.20f, mask, QueryTriggerInteraction.Ignore);
        bool lowFree = !Physics.Raycast(p + Vector3.up * 0.03f, r, 0.20f, mask, QueryTriggerInteraction.Ignore);
        // bord de plateforme en hauteur : on saute pour aller plus loin (comme un joueur)
        bool groundHere = Physics.Raycast(p + Vector3.up * 0.05f, Vector3.down, 0.10f, mask, QueryTriggerInteraction.Ignore);
        bool groundAhead = Physics.Raycast(p + r * 0.07f + Vector3.up * 0.05f, Vector3.down, 0.14f, mask, QueryTriggerInteraction.Ignore);
        bool ledge = groundHere && !groundAhead && p.y > 0.15f && p.y > -0.05f;
        if (head && lowFree) Down = true; else if (foot || ledge) Jump = true;
        JumpHold = foot || Jump;
        // grappin : on s'accroche à un point devant / au-dessus, on lâche une fois passé devant
        // (en avançant) ou au bout de 1,8 s ; pas de nouvel accrochage au même point pendant 2 s
        if (hook)
        {
            float past = Vector3.Dot(p - hook.position, r);
            hookT += Time.deltaTime;
            var hv = player.GetComponent<Rigidbody>().linearVelocity;
            bool release = (past > 0.12f && Vector3.Dot(hv, r) > 0 && hv.y > 0.45f) || hookT > 3.0f;   // lâcher franchement en remontant
            if (release) { cooldownHook = hook; cooldownT = 2f; hook = null; }
        }
        else if (player.grapplePoints != null)
        {
            cooldownT -= Time.deltaTime; if (cooldownT <= 0) cooldownHook = null;
            foreach (var g in player.grapplePoints)
            {
                if (!g || g == cooldownHook) continue;
                Vector3 d = g.position - p; float along = Vector3.Dot(d, r);
                if (d.magnitude < player.grappleRange * 0.95f && along > 0.05f && d.y > 0.25f) { hook = g; hookT = 0; break; }
            }
        }
        Grapple = hook != null;

        float a = Along(); best = Mathf.Max(best, a);
        if (Mathf.Abs(a - lastAlong) < 0.02f) stuckT += Time.deltaTime; else { stuckT = 0; lastAlong = a; }
        if (stuckT > 1.2f)
        {
            Jump = true; JumpHold = true;
            if (stuckT < 1.4f) { Write($"{t:F1};{a:F2};{p.y:F2};BLOQUÉ"); Shot("bloque"); stuckCount++; stuckT = 1.4f; }
            if (stuckT > 4f) { X = -1; if (stuckT > 4.6f) stuckT = 0; }   // recule pour reprendre de l'élan
        }
        Tail();
    }

    void Tail()
    {
        var p = player.transform.position; float a = Along(); best = Mathf.Max(best, a);
        logT += Time.deltaTime; if (logT > 0.5f) { logT = 0; Write($"{t:F1};{a:F2};{p.y:F2};{State()}{(routeOn ? ";" + StepName(step) : "")}"); }
        shotT += Time.deltaTime; if (shotT > (routeOn ? 4f : 2f)) { shotT = 0; Shot("t"); }
        bool arrived = a > 59.2f || (routeOn && step >= route.Length);   // bout du salon (maison complète, rework du 26/11/2026)
        if (arrived || t > 900f || (!routeOn && stuckCount > 12)) Finish(arrived ? "ARRIVÉE" : (t > 90f ? "TEMPS ÉCOULÉ" : "ABANDON (bloqué)"));
    }

    // =====================================================================================================
    // Mode ROUTE (rez-de-chaussée). Données copiées de blender/niveaux/rework_layout.py (chemins « 1. Principal »).
    // Écart volontaire : le « verre » (0,54) sur la table basse n'existe pas dans Rework_Gameplay.json -> on reste sur la table (0,44).
    // Chaque étape = (x Blender, h au-dessus du sol du rez-de-chaussée, mouvement pour ARRIVER à ce point).
    const float FloorY = -2.6f;                 // sol du rez-de-chaussée en Y Unity (Rework_Gameplay.json : "floor")
    struct Step
    {
        public float x, h; public string mv, room;
        public Step(string room, float x, float h, string mv) { this.room = room; this.x = x; this.h = h; this.mv = mv; }
    }
    static Step[] Room(string room, params object[] v)
    {
        var a = new Step[v.Length / 3];
        for (int i = 0; i < a.Length; i++) a[i] = new Step(room, System.Convert.ToSingle(v[i * 3]), System.Convert.ToSingle(v[i * 3 + 1]), (string)v[i * 3 + 2]);
        return a;
    }
    static Step[] Concat(params Step[][] parts)
    {
        var l = new System.Collections.Generic.List<Step>(); foreach (var p in parts) l.AddRange(p); return l.ToArray();
    }
    static readonly Step[] route = Concat(
        Room("COULOIR",
            15.5, 0.0, "m", 17.9, 0.0, "m", 18.0, 0.22, "s", 18.35, 0.44, "s", 19.6, 0.44, "m",
            19.85, 0.50, "s", 20.2, 0.62, "s", 20.9, 0.62, "m", 21.15, 0.80, "s", 22.4, 0.80, "m",
            22.7, 0.62, "c", 23.2, 0.84, "s", 23.7, 1.06, "s", 24.2, 1.28, "s", 24.7, 1.50, "s",
            24.3, 1.72, "s", 18.45, 1.72, "m", 18.50, 2.45, "g", 18.8, 2.20, "c", 27.35, 2.20, "m",
            27.90, 2.45, "g", 28.2, 1.30, "c", 28.6, 1.30, "m", 28.95, 1.05, "v", 28.95, 0.0, "c",
            29.1, 0.0, "m"),
        Room("CUISINE",
            29.2, 0.0, "m", 29.75, 0.0, "m", 29.92, 0.12, "s", 30.25, 0.30, "s", 30.62, 0.46, "s",
            30.75, 0.58, "s", 31.0, 0.755, "s", 31.85, 0.755, "m", 32.30, 0.90, "s", 32.45, 0.90, "m",
            32.57, 1.12, "s", 32.64, 1.12, "m", 32.89, 1.08, "s", 32.98, 1.08, "m", 33.3, 0.90, "c",
            33.85, 0.90, "m", 33.95, 1.05, "s", 34.12, 1.05, "m", 34.39, 1.50, "g", 35.15, 0.90, "c",
            35.35, 0.90, "m", 35.50, 1.11, "s", 37.6, 0.90, "l", 40.75, 0.90, "m", 40.95, 1.12, "s",
            41.2, 1.12, "m", 41.36, 1.34, "s", 41.05, 1.55, "s", 36.65, 1.55, "m", 36.45, 1.95, "g",
            36.95, 2.20, "l", 42.55, 2.20, "m", 42.8, 1.80, "c", 43.25, 1.80, "m", 43.40, 1.00, "v",
            43.40, 0.0, "c", 43.6, 0.0, "m"),
        Room("SALON",
            43.7, 0.0, "m", 44.05, 0.0, "m", 44.16, 0.08, "s", 44.36, 0.16, "s", 44.88, 0.13, "s",
            45.0, 0.13, "m", 45.3, 0.35, "s", 45.65, 0.35, "m", 45.9, 0.44, "s", 46.45, 0.44, "m",
            46.65, 0.44, "m", 46.7, 0.44, "m", 46.95, 0.42, "c", 47.15, 0.42, "m", 47.5, 0.64, "s",
            47.7, 0.86, "s", 49.45, 0.86, "m", 49.6, 0.64, "c", 49.85, 0.56, "c", 50.4, 0.50, "c",
            51.5, 0.50, "m", 52.35, 0.08, "c", 52.55, 0.08, "m", 53.75, 0.08, "j", 54.40, 0.08, "m", 54.60, 0.20, "s", 54.78, 0.38, "s",
            54.88, 0.57, "s", 55.02, 0.76, "s", 55.14, 0.95, "s", 55.28, 1.14, "s", 55.40, 1.33, "s",
            55.52, 1.52, "s", 55.66, 1.71, "s", 55.85, 1.90, "s", 55.45, 2.10, "s", 47.65, 2.10, "m",
            47.70, 2.45, "g", 48.0, 2.75, "l", 57.55, 2.75, "m", 58.5, 1.30, "c", 59.0, 1.30, "m",
            59.40, 1.05, "v", 59.40, 0.0, "c", 59.6, 0.0, "m"));

    bool routeOn, grappleAttached, jumpedThisStep, doubleDone;
    int step, okSteps, failSteps, assists;
    float stepT, stepMax, noProgT, lastDist, jumpCool;
    readonly System.Collections.Generic.List<string> failures = new System.Collections.Generic.List<string>();
    Rigidbody prb;

    static string Mv(string mv)
    {
        switch (mv) { case "m": return "marcher"; case "s": return "sauter"; case "c": return "tomber"; case "g": return "grappin";
                      case "l": return "lanceur"; case "v": return "levier"; case "gl": return "glisser"; case "j": return "saut long"; default: return mv; }
    }
    string StepName(int i) => i < route.Length ? $"{route[i].room} {i + 1}/{route.Length} {Mv(route[i].mv)} -> ({route[i].x:F2} ; {route[i].h:F2})" : "fin";
    float H => player.transform.position.y - FloorY;
    Vector3 World(float x, float hh) { var p = player.transform.position; p += player.right * (x - Along()); p.y = FloorY + hh; return p; }

    void StartRoute()
    {
        routeOn = true; hook = null;
        prb = player.GetComponent<Rigidbody>();
        step = Nearest(0, route.Length);       // normalement l'étape 1 (pied de l'escalier)
        Write($"# MODE ROUTE (rez-de-chaussée) : départ à l'étape {StepName(step)}");
        BeginStep();
    }
    int Nearest(int from, int to)
    {
        int bestI = from; float bd = float.MaxValue; float a = Along(), hh = H;
        for (int i = from; i < to; i++) { float d = Mathf.Abs(route[i].x - a) + 2f * Mathf.Abs(route[i].h - hh); if (d < bd) { bd = d; bestI = i; } }
        return bestI;
    }
    void BeginStep()
    {
        stepT = 0; noProgT = 0; jumpedThisStep = false; doubleDone = false; grappleAttached = false; jumpCool = 0;
        if (step >= route.Length) return;
        var s = route[step]; var prev = step > 0 ? route[step - 1] : s;
        float dist = Mathf.Abs(s.x - prev.x) + Mathf.Abs(s.h - prev.h);
        stepMax = 2.5f + dist / 0.25f + (s.mv == "g" ? 4f : 0f) + (s.mv == "l" ? 2f : 0f);
        lastDist = float.MaxValue;
    }
    void NextStep(bool ok, string why = "")
    {
        var s = route[step];
        if (ok) { okSteps++; Write($"{t:F1};{Along():F2};{player.transform.position.y:F2};OK étape {StepName(step)} ({stepT:F1} s)"); }
        else
        {
            failSteps++;
            string msg = $"ÉCHEC étape {StepName(step)} : {why} ; le bot est en ({Along():F2} ; {H:F2})";
            failures.Add(msg); Write($"{t:F1};{Along():F2};{player.transform.position.y:F2};{msg}"); Shot($"echec{step + 1:00}");
            // coup de pouce : on se place au point visé pour tester la suite
            int target = step;
            if (s.mv == "g" && step + 1 < route.Length) target = step + 1;     // grappin raté : on va à l'atterrissage
            if (prb) prb.linearVelocity = Vector3.zero;
            player.TeleportTo(World(route[target].x, route[target].h + 0.02f), false); assists++;
            step = target;
        }
        Grapple = false; step++; BeginStep();
    }

    void RouteUpdate()
    {
        JumpHold = false; Grapple = false; X = 0;
        if (step >= route.Length) return;
        if (!player.controllable) { stepT = 0; return; }           // rappel par le fil / passage de porte en cours
        if (prb == null) prb = player.GetComponent<Rigidbody>();
        var s = route[step]; var prev = step > 0 ? route[step - 1] : s;
        float a = Along(), hh = H, dx = s.x - a, dh = s.h - hh;
        Vector3 v = prb ? prb.linearVelocity : Vector3.zero; float vx = Vector3.Dot(v, player.right);
        stepT += Time.deltaTime; jumpCool -= Time.deltaTime;

        // ramené en arrière (aspirateur, chute, rappel) : le bot est loin du TRAJET de l'étape (segment précédent -> visé),
        // pas seulement loin de la cible (une longue marche sur une étagère est normale) ; on reprend à l'étape la plus proche
        if (s.mv != "g" && s.mv != "l" && OffSegment(prev, s, a, hh) > 0.8f)
        {
            int j = Nearest(0, step + 1);
            if (j != step) { Write($"{t:F1};{a:F2};{player.transform.position.y:F2};# ramené en arrière : reprise à l'étape {StepName(j)}"); step = j; BeginStep(); return; }
        }
        if (stepT > stepMax) { NextStep(false, $"pas atteint en {stepMax:F0} s"); return; }

        // pas de progrès : sert aux marches (petit saut pour passer un rebord, comme un joueur)
        float dist = Mathf.Abs(dx) + Mathf.Abs(dh);
        if (dist < lastDist - 0.01f) { lastDist = dist; noProgT = 0; } else noProgT += Time.deltaTime;

        // sol devant (dans le sens de la cible) : sert à prendre l'élan jusqu'au bord sans tomber
        var pos = player.transform.position;
        bool groundAhead = Physics.Raycast(pos + player.right * Mathf.Sign(dx) * 0.07f + Vector3.up * 0.05f, Vector3.down, 0.14f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);

        switch (s.mv)
        {
            case "m": case "gl": case "c":
            {
                X = Mathf.Clamp(dx * 6f, -1f, 1f); if (Mathf.Abs(X) < 0.2f && Mathf.Abs(dx) > 0.03f) X = 0.2f * Mathf.Sign(dx);
                if (s.mv == "gl") Down = true;
                if (s.mv != "c" && noProgT > 0.5f && player.IsGrounded && jumpCool <= 0) { Jump = true; JumpHold = true; jumpCool = 0.6f; jumpedThisStep = true; doubleDone = false; }
                // obstacle plus haut qu'un saut (vase, rebord) : double saut au sommet, comme un joueur
                if (s.mv != "c" && jumpedThisStep && !doubleDone && !player.IsGrounded && v.y <= 0.05f) { Jump = true; JumpHold = true; doubleDone = true; }
                // grande chute avec beaucoup d'écart horizontal (entrait -> étagère) : on saute au bord, double saut au sommet
                if (s.mv == "c" && dh < -0.5f && Mathf.Abs(dx) > 0.35f)
                {
                    if (player.IsGrounded && !groundAhead && !jumpedThisStep) { Jump = true; jumpedThisStep = true; }
                    JumpHold = jumpedThisStep && v.y > 0f;
                    if (jumpedThisStep && !doubleDone && !player.IsGrounded && v.y <= 0.05f) { Jump = true; doubleDone = true; }
                    X = Mathf.Sign(dx);
                }
                bool reached = Mathf.Abs(dx) < (s.mv == "c" ? 0.2f : 0.06f) && Mathf.Abs(dh) < 0.1f && player.IsGrounded;
                if (reached) NextStep(true);
                break;
            }
            case "s": case "j":
            {
                // saut : départ immédiat, contrôle en l'air proportionnel, double saut au sommet s'il manque de la hauteur
                X = Mathf.Clamp(dx * 7f, -1f, 1f);
                // long saut : on avance d'abord jusqu'au bord de la plateforme (sans tomber), puis on saute
                bool runUp = s.mv == "s" && !jumpedThisStep && player.IsGrounded && Mathf.Abs(dx) > 0.24f && groundAhead;
                // saut long (braises) : élan à pleine vitesse, appel à ~0,63 m de l'arrivée, avant les braises (53,2) : les pieds doivent être levés en arrivant au-dessus (portée d'un saut + double saut en course)
                if (s.mv == "j" && !jumpedThisStep && player.IsGrounded && Mathf.Abs(dx) > 0.63f) runUp = true;
                if (!runUp && !jumpedThisStep && player.IsGrounded && jumpCool <= 0) { Jump = true; jumpedThisStep = true; jumpCool = 0.25f; }
                JumpHold = jumpedThisStep && !player.IsGrounded && (s.mv == "j" ? v.y > 0f : hh < s.h + 0.1f);   // saut long : bouton tenu toute la montée (saut le plus long)
                // double saut au sommet s'il manque de la hauteur, ou un peu de hauteur ET encore de la distance
                if (s.mv == "j") X = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : 0f;     // saut long (braises) : pleine vitesse
                bool shortH = s.mv == "j" || hh < s.h + 0.02f || (hh < s.h + 0.12f && Mathf.Abs(dx) > 0.1f);
                if (jumpedThisStep && !doubleDone && !player.IsGrounded && v.y <= 0.05f && shortH) { Jump = true; doubleDone = true; }
                // retombé sans atteindre : on réessaie (le temps max finit par trancher)
                if (jumpedThisStep && player.IsGrounded && jumpCool <= 0 && dh > 0.06f) { jumpedThisStep = false; doubleDone = false; }
                if (player.IsGrounded && Mathf.Abs(dx) < 0.14f && Mathf.Abs(dh) < 0.07f) NextStep(true);
                break;
            }
            case "g":
            {
                var next = step + 1 < route.Length ? route[step + 1] : s;
                float dir = Mathf.Sign(s.x - prev.x); if (dir == 0) dir = Mathf.Sign(next.x - s.x); if (dir == 0) dir = 1;
                if (!player.IsGrappling)
                {
                    if (grappleAttached) { NextStep(true); break; }          // lâché : l'étape suivante gère l'atterrissage
                    float ahead = (s.x - a) * dir;
                    if (ahead > 0.25f) X = dir;                                // on s'approche de l'ancre
                    else if (ahead < 0.06f) X = -dir;                          // trop près ou dépassée : on recule
                    else { X = dir * 0.12f; Grapple = true; }                  // à bonne distance : on lance la toile
                }
                else
                {
                    grappleAttached = true; Grapple = true;
                    float ndx = next.x - a;
                    X = Mathf.Clamp(ndx * 4f, -1f, 1f);
                    JumpHold = hh < next.h + 0.12f;                            // on grimpe le long de la corde
                    bool toward = vx * Mathf.Sign(ndx) > 0.05f;
                    bool above = hh > next.h + 0.04f;
                    bool drop = next.h < s.h - 0.6f;                           // atterrissage bien plus bas (armoire, étagère)
                    // atterrissage PLUS HAUT que l'ancre (poêle -> étagère haute, rotin -> entrait) : on lâche en remontant
                    // vers la cible, le « pop » du lâcher fait le reste
                    bool fling = next.h > s.h - 0.1f && toward && v.y > 0.25f && hh > next.h - 0.35f && Mathf.Abs(ndx) < 0.5f;
                    if (fling || (drop && Mathf.Abs(ndx) < 0.15f) || (above && (Mathf.Abs(ndx) < 0.3f || (toward && Mathf.Abs(ndx) < 0.6f))) || stepT > stepMax - 0.5f)
                        Grapple = false;                                       // on lâche
                }
                break;
            }
            case "l":
            {
                // lanceur : on attend le « POP » sur le lanceur, puis on guide l'atterrissage ; après un grappin, simple atterrissage
                if (prev.mv == "g")
                {
                    X = Mathf.Clamp(dx * 5f, -1f, 1f);
                    if (!doubleDone && !player.IsGrounded && v.y <= 0.05f && hh < s.h + 0.05f) { Jump = true; JumpHold = true; doubleDone = true; }
                }
                else X = player.IsGrounded && Mathf.Abs(vx) < 0.05f && Mathf.Abs(dx) > 0.5f ? 0f : Mathf.Clamp(dx * 3f, -1f, 1f);
                if (player.IsGrounded && Mathf.Abs(dx) < 0.3f && Mathf.Abs(dh) < 0.1f) NextStep(true);
                break;
            }
            case "v":
            {
                X = Mathf.Clamp(dx * 6f, -1f, 1f);
                if (dh > 0.05f && player.IsGrounded && jumpCool <= 0) { Jump = true; JumpHold = true; jumpCool = 0.5f; }
                var lever = NearestLever(World(s.x, s.h));
                if (lever && lever.Used) NextStep(true);
                else if (!lever && Mathf.Abs(dx) < 0.08f && Mathf.Abs(dh) < 0.12f) NextStep(true);
                break;
            }
            default: NextStep(true); break;
        }
    }
    static float OffSegment(Step p0, Step p1, float x, float h)
    {
        Vector2 a = new Vector2(p0.x, p0.h), b = new Vector2(p1.x, p1.h), q = new Vector2(x, h), ab = b - a;
        float k = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(q, a + ab * k);
    }
    ToyLever NearestLever(Vector3 w)
    {
        ToyLever bestL = null; float bd = 0.4f;
        foreach (var l in FindObjectsByType<ToyLever>(FindObjectsSortMode.None)) { float d = Vector3.Distance(l.transform.position, w); if (d < bd) { bd = d; bestL = l; } }
        return bestL;
    }
    string State() => player.GetComponent<Rigidbody>().linearVelocity.magnitude < 0.05f ? "arrêt" : "ok";

    void Finish(string why)
    {
        Write($"{t:F1};{Along():F2};{player.transform.position.y:F2};{why}");
        Write($"# meilleure avancée : x = {best:F2} m ; blocages : {stuckCount} ; durée : {t:F1} s");
        if (routeOn)
        {
            Write($"# ROUTE rez-de-chaussée : {okSteps} étapes réussies, {failSteps} échecs (coups de pouce : {assists}) sur {route.Length}");
            foreach (var m in failures) Write("#   " + m);
        }
        Shot("fin");
        Active = false;
#if UNITY_EDITOR
        if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(0); else UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void Write(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(dir, "autopilot.log"), log.ToString()); }
    void Shot(string tag)
    {
        var cam = Camera.main; if (!cam) return;
        var rt = new RenderTexture(960, 540, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, $"{shot++:00}_{tag}_x{Along():F1}.png"), tex.EncodeToPNG());
        cam.targetTexture = prev; RenderTexture.active = null; Destroy(rt); Destroy(tex);
    }
}
