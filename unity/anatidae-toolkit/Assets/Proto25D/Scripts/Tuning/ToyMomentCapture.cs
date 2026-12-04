/*
 ToyMomentCapture — outil de test (04/12/2026) : prend des captures d'écran aux moments forts du jeu
 (accroche et lâcher du grappin, réception, saut, glissade, boost), avec un petit délai pour voir l'effet.
 Ajouté à la main (ou par script) sur un Proto25DPlayer pendant le Play ; écrit dans <projet>/Proto25D_Autopilot/moments/.
 Aucun effet sur le jeu.
*/
using System.Collections;
using System.IO;
using UnityEngine;

public class ToyMomentCapture : MonoBehaviour
{
    public Proto25DPlayer player;
    public int maxShots = 24;
    public float minGap = 0.6f;
    int n; float last = -9f; string dir; bool wasSliding;

    void Start()
    {
        if (!player) player = GetComponent<Proto25DPlayer>();
        dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Proto25D_Autopilot", "moments");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        player.GrappleFired += _ => Shot("lancer", 0.06f);
        player.GrappleAttached += _ => Shot("accroche", 0.12f);
        player.GrappleReleased += _ => Shot("lacher", 0.15f);
        player.Landed += i => { if (i > 0.8f) Shot("reception", 0.05f); };
        player.Jumped += d => { if (d) Shot("double", 0.12f); };
        player.Boosted += () => Shot("boost", 0.2f);
    }
    void Update()
    {
        if (player.IsSliding && !wasSliding) Shot("glissade", 0.25f);
        wasSliding = player.IsSliding;
    }
    void Shot(string what, float delay)
    {
        if (n >= maxShots || Time.unscaledTime - last < minGap) return;
        last = Time.unscaledTime; StartCoroutine(Take(what, delay));
    }
    IEnumerator Take(string what, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        string f = Path.Combine(dir, $"{n:00}_{what}_x{Vector3.Dot(player.transform.position, player.right):F1}.png");
        n++;
        ScreenCapture.CaptureScreenshot(f);
    }
}
