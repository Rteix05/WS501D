/*
 Prototype 2,5D — pilote automatique de test.
 Démarre si PlayerPrefs "Proto25D_Autopilot" = 1 (posé par Proto25DBuilder.AutopilotTest), ou avec la touche P.
 Il « joue » comme un joueur : court vers la droite, saute devant un obstacle, glisse sous un plafond bas,
 s'accroche au grappin quand un point est à portée. Il écrit sa progression et ses blocages dans
 <projet>/Proto25D_Autopilot/autopilot.log et prend des captures de la caméra de jeu.
 L'abscisse notée est le X de Blender (le long du couloir), en mètres.
*/
using System.IO;
using System.Text;
using UnityEngine;

public class Proto25DAutopilot : MonoBehaviour
{
    public Proto25DPlayer player;
    public static bool Active;
    public static bool Bench;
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
        logT += Time.deltaTime; if (logT > 0.5f) { logT = 0; Write($"{t:F1};{a:F2};{p.y:F2};{State()}"); }
        shotT += Time.deltaTime; if (shotT > 2.0f) { shotT = 0; Shot("t"); }
        bool arrived = a > 59.2f;                       // bout du salon (maison complète, rework du 26/11/2026)
        if (arrived || t > 600f || stuckCount > 12) Finish(arrived ? "ARRIVÉE" : (t > 90f ? "TEMPS ÉCOULÉ" : "ABANDON (bloqué)"));
    }
    string State() => player.GetComponent<Rigidbody>().linearVelocity.magnitude < 0.05f ? "arrêt" : "ok";

    void Finish(string why)
    {
        Write($"{t:F1};{Along():F2};{player.transform.position.y:F2};{why}");
        Write($"# meilleure avancée : x = {best:F2} m ; blocages : {stuckCount} ; durée : {t:F1} s");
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
