/*
 ToyGrosMessages — gros messages en onomatopées et petits cris du jeu (31/12/2026, maquette « 2b · Gros messages »).

 - Gros(mot) : bulle d'explosion au centre (OUT!, …) qui surgit, rebondit, tremble avec la doublure rouge / sarcelle,
   puis s'efface. Secousse forte de la caméra (22 px ≈ ToyCameraManager.Shake 0,014) et vibration des téléphones.
 - Cri(mot, position) : petite bulle près de l'action, 0,6 s, jamais deux à la fois (AÏE !, CRAC !, VROUM !…).
 Le « VITE !! » (30 dernières secondes) est dessiné par ToyHud, le « GAME OVER » par ToyEcransDefaite.
 Les secousses suivent le réglage « secousses » (ToyGameSettings).
*/
using UnityEngine;
using static ToyHudKit;

[DefaultExecutionOrder(95)]
public class ToyGrosMessages : MonoBehaviour
{
    static ToyGrosMessages inst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyGrosMessages").AddComponent<ToyGrosMessages>();
        DontDestroyOnLoad(inst.gameObject);
    }

    string gros; Color grosFond, grosFond2, grosLettres; float grosT = -99f, grosDuree = 1.5f; int grosSeed;
    string cri; Color criFond, criLettres; Vector3 criMonde; bool criEcran; Vector2 criPos; float criT = -99f; int criSeed;

    /// Gros message au centre de l'écran (OUT!…), avec secousse forte.
    public static void Gros(string mot, Color fond, Color fond2, Color lettres, float duree = 1.5f, Vector3? choc = null)
    {
        if (!inst) return;
        inst.gros = mot; inst.grosFond = fond; inst.grosFond2 = fond2; inst.grosLettres = lettres; inst.grosDuree = duree;
        inst.grosT = Time.unscaledTime; inst.grosSeed = Random.Range(1, 999);
        if (ToyGameSettings.secousses) ToyCameraManager.Shake(choc ?? (Camera.main ? Camera.main.transform.position : Vector3.zero), 0.014f);
        foreach (var pc in ToyPhones.Slots) if (pc != null && pc.Connected) pc.Buzz(300, mot);   // le téléphone vibre aussi
    }
    public static void Out(Vector3? choc = null) => Gros("OUT!", Gold, Red, Cream, 1.5f, choc);

    /// Petit cri près d'un point du monde (jamais deux à la fois : le plus récent remplace l'autre).
    public static void Cri(string mot, Vector3 monde, Color fond, Color lettres = default)
    {
        if (!inst) return;
        if (Time.unscaledTime - inst.criT < .25f) return;                     // pas de mitraille
        inst.cri = mot; inst.criFond = fond; inst.criLettres = lettres.a > 0f ? lettres : Cream; inst.criMonde = monde; inst.criEcran = false;
        inst.criT = Time.unscaledTime; inst.criSeed = Random.Range(1, 999);
    }
    /// Petit cri à une position de l'écran (repère 1920×1080).
    public static void CriEcran(string mot, Vector2 pos, Color fond, Color lettres = default)
    {
        if (!inst) return;
        if (Time.unscaledTime - inst.criT < .25f) return;
        inst.cri = mot; inst.criFond = fond; inst.criLettres = lettres.a > 0f ? lettres : Cream; inst.criPos = pos; inst.criEcran = true;
        inst.criT = Time.unscaledTime; inst.criSeed = Random.Range(1, 999);
    }

    // ---- coups portés aux boss : « CRAC ! » sous la barre de vie (lu ici pour ne pas toucher aux scripts des boss)
    float dernierCoupBoss = -1f;
    void Update()
    {
        IBossBarre b = ToyBoss.Barre; if (b == null) b = ToyAspirateurBoss.Barre; if (b == null) b = ToyRatBoss.Barre;
        if (b == null) { dernierCoupBoss = -1f; return; }
        if (dernierCoupBoss >= 0f && b.DernierCoup > dernierCoupBoss + .05f && Time.time - b.DernierCoup < .2f)
            CriEcran(b.Vaincu ? "K.O. !" : "CRAC !", new Vector2(Screen.width / (Screen.height / 1080f) / 2f + 300f, 320f), Prune, Gold);
        dernierCoupBoss = b.DernierCoup;
    }

    void OnGUI()
    {
        bool g = gros != null && Time.unscaledTime - grosT < grosDuree, c = cri != null && Time.unscaledTime - criT < .7f;
        if (!g && !c) return;
        if (ToyPartyManager.MasquerHud) return;
        GUI.depth = -70;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;

        if (c)
        {
            float t = Time.unscaledTime - criT;
            Vector2 p = criPos;
            if (!criEcran)
            {
                var cam = Camera.main; if (cam) { var sp = cam.WorldToScreenPoint(criMonde); p = new Vector2(sp.x / sc, (Screen.height - sp.y) / sc - 150f); }
            }
            p.x = Mathf.Clamp(p.x, 170f, W - 170f); p.y = Mathf.Clamp(p.y, 130f, 950f);
            float k = Back(t / .18f) * (t > .5f ? 1f - (t - .5f) / .2f : 1f);
            var m = GUI.matrix; Sca(Mathf.Max(.01f, k), p);
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((.7f - t) / .2f));
            int size = cri.Length > 7 ? 40 : 50;
            Onomatopee(p + Tremble(t, .3f, 6f, criSeed), cri, size, criLettres, criFond, new Color(0, 0, 0, 0), Mathf.Max(260f, cri.Length * size * .9f), criSeed, (criSeed % 2 == 0 ? -7f : 6f), 0f, 9f);
            GUI.color = Color.white; GUI.matrix = m;
        }

        if (g)
        {
            float t = Time.unscaledTime - grosT;
            var p = new Vector2(W / 2f, 470f);
            // pop : 0,2 → 1,25 → 0,95 → 1 ; puis s'efface sur les 0,3 dernières secondes
            float k = t < .12f ? Mathf.Lerp(.2f, 1.25f, t / .12f) : t < .22f ? Mathf.Lerp(1.25f, .95f, (t - .12f) / .1f) : t < .3f ? Mathf.Lerp(.95f, 1f, (t - .22f) / .08f) : 1f;
            float a = Mathf.Clamp01((grosDuree - t) / .3f);
            // traits de vitesse autour
            GUI.color = new Color(1, 1, 1, a * .9f);
            var m = GUI.matrix;
            for (int i = 0; i < 18; i++)
            {
                GUI.matrix = m; Rot(i * 20f + grosSeed, p);
                float r0 = 330f + 40f * Mathf.Sin(i * 2.3f + grosSeed), L = 90f + 70f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                Box(new Rect(p.x + r0 - 4, p.y - 8, L + 8, 16), Ink, 8f);
                Box(new Rect(p.x + r0, p.y - 4, L, 8), grosFond, 4f);
            }
            GUI.matrix = m;
            Sca(k, p);
            float tr = t < .6f ? 10f * (1f - t / .6f) + 3f : 3f;
            Onomatopee(p + Tremble(t, .5f, 22f, grosSeed), gros, 170, grosLettres, grosFond, grosFond2, 820f, grosSeed, -4f + Mathf.Sin(t * 9f) * 1.5f, ToyGameSettings.secousses ? tr : 6f, 16f);
            GUI.matrix = m; GUI.color = Color.white;
        }
        GUI.matrix = m0;
    }
}
