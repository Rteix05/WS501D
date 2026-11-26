/*
 Prototype 2,5D — scénarios de test (pilotés depuis l'éditeur / MCP) :
   Proto25DTestRunner.Run("doublejump") ou Run("grappin_chambre") / Run("grappin_barriere")
 Joue des entrées scriptées, note l'état du perso toutes les 0,05 s et prend des captures de la
 caméra de jeu. Résultats : <projet>/Proto25D_Tests/<scenario>/ (log.txt + images).
*/
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

public class Proto25DTestRunner : MonoBehaviour
{
    public static string LastResult = "";
    Proto25DPlayer p; string dir; readonly StringBuilder log = new StringBuilder(); int shot;

    public static void Run(string scenario)
    {
        var go = new GameObject("TestRunner_" + scenario);
        var r = go.AddComponent<Proto25DTestRunner>();
        r.StartCoroutine(r.Scenario(scenario));
    }

    IEnumerator Scenario(string name)
    {
        LastResult = "en cours : " + name;
        p = FindFirstObjectByType<Proto25DPlayer>();
        var ap = p.GetComponent<Proto25DAutopilot>(); if (ap) ap.enabled = false;
        dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Proto25D_Tests", name);
        Directory.CreateDirectory(dir); foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        Proto25DAutopilot.Active = true; Reset();
        var cam = FindFirstObjectByType<Proto25DCamera>();

        if (name == "doublejump")
        {
            p.TeleportTo(new Vector3(-11.6f, 0.02f, -2.15f), false); if (cam) cam.Snap();
            yield return Wait(0.6f, 0.1f);
            Press(true); yield return Frames(2); Press(false);            // saut
            yield return Wait(0.18f, 0.05f);
            Press(true); yield return Frames(2); Press(false);            // double saut
            yield return Wait(1.2f, 0.06f);
        }
        else if (name == "grappin_chambre")
        {
            // depuis l'oreiller du lit, vers l'avion du mobile, lâcher en remontant
            p.TeleportTo(new Vector3(-3.70f, 0.76f, -0.38f), false); if (cam) cam.Snap();
            yield return Wait(0.4f, 0.1f);
            Proto25DAutopilot.X = 1; yield return Wait(0.15f, 0.05f);
            Proto25DAutopilot.Grapple = true;
            var rb2 = p.GetComponent<Rigidbody>(); float t2 = 0, n2 = 0;
            while (t2 < 2.5f)
            {
                bool shot = t2 >= n2; if (shot) n2 += 0.07f; Sample(shot);
                if (Vector3.Dot(p.transform.position, p.right) > 4.35f && rb2.linearVelocity.y > 0.15f) break;
                yield return null; t2 += Time.deltaTime;
            }
            Proto25DAutopilot.Grapple = false; yield return Wait(1.2f, 0.07f);
            Proto25DAutopilot.X = 0; yield return Wait(0.4f, 0.1f);
        }
        else if (name == "grappin_barriere")
        {
            // depuis le haut du range-chaussures, vers le chargeur, grimper, lâcher en avançant
            p.TeleportTo(new Vector3(-11.05f, 0.62f, -2.15f), false); if (cam) cam.Snap();
            yield return Wait(0.4f, 0.1f);
            Proto25DAutopilot.X = 1; yield return Wait(0.1f, 0.05f);
            Proto25DAutopilot.Grapple = true;
            // on se balance ; on lâche en remontant, une fois passé le creux (comme un joueur)
            var rb = p.GetComponent<Rigidbody>(); float tt = 0, ns = 0;
            while (tt < 2.5f)
            {
                bool shot = tt >= ns; if (shot) ns += 0.07f; Sample(shot);
                float x = Vector3.Dot(p.transform.position, p.right);
                if (x > 11.75f && rb.linearVelocity.y > 0.15f) break;
                yield return null; tt += Time.deltaTime;
            }
            Proto25DAutopilot.Grapple = false; yield return Wait(1.4f, 0.07f);
            Proto25DAutopilot.X = 0; yield return Wait(0.3f, 0.1f);
        }
        Reset(); Proto25DAutopilot.Active = false;
        File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString());
        LastResult = "fini : " + dir;
        Destroy(gameObject);
    }

    static void Reset() { Proto25DAutopilot.X = 0; Proto25DAutopilot.Jump = false; Proto25DAutopilot.JumpHold = false; Proto25DAutopilot.Down = false; Proto25DAutopilot.Grapple = false; }
    static void Press(bool on) { Proto25DAutopilot.Jump = on; Proto25DAutopilot.JumpHold = on; }
    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { Sample(false); yield return null; } }

    IEnumerator Wait(float seconds, float shotEvery)
    {
        float t = 0, ns = 0;
        while (t < seconds)
        {
            bool takeShot = t >= ns; if (takeShot) ns += shotEvery;
            Sample(takeShot);
            yield return null; t += Time.deltaTime;
        }
    }

    void Sample(bool takeShot)
    {
        var tp = typeof(Proto25DPlayer); var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        string cur = (string)tp.GetField("current", fl).GetValue(p);
        bool g = (bool)tp.GetField("grounded", fl).GetValue(p);
        bool gr = (bool)tp.GetField("grappling", fl).GetValue(p);
        float rope = (float)tp.GetField("ropeLen", fl).GetValue(p);
        var rb = p.GetComponent<Rigidbody>();
        var sb = new StringBuilder();
        foreach (AnimationState s in p.anim) if (p.anim.IsPlaying(s.name) && s.weight > 0.05f) sb.Append($"{s.name}:{s.weight:F2}@{s.time:F2} ");
        string line = $"{Time.time:F2}  x={Vector3.Dot(p.transform.position, p.right):F2} y={p.transform.position.y:F2}  v=({Vector3.Dot(rb.linearVelocity, p.right):F2},{rb.linearVelocity.y:F2})  sol={(g ? 1 : 0)} grap={(gr ? 1 : 0)} corde={rope:F2}  anim={cur}  [{sb}]";
        if (takeShot) { string f = $"{shot++:000}.png"; Shot(f); line += "  -> " + f; }
        log.AppendLine(line);
    }

    void Shot(string file)
    {
        var cam = Camera.main; if (!cam) return;
        var rt = new RenderTexture(640, 360, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
        cam.targetTexture = prev; RenderTexture.active = null; Destroy(rt); Destroy(tex);
    }
}
