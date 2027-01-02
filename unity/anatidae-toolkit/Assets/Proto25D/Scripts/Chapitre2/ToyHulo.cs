/*
 ToyHulo — la présence de Hulo, le hibou-veilleuse, pendant le chapitre 2 (01/01/2027, lore validé : docs/LORE-PROPOSITION.md).
   • dans la rue : il hulule depuis le camion poubelle (toutes les 9 à 13 s) ;
   • à la chute : hululement de panique quand son carton tombe dans la bouche d'égout ;
   • dans les égouts : il hulule de son carton, au fond du repaire, de plus en plus fort à mesure qu'on s'en approche
     (boussole sonore) ; quand le Rat King est réveillé, il panique (toutes les 5 s) et le hibou joue son clip PANIC ;
   • libéré : un hululement de joie, puis il se tait.
 Chaque hululement affiche une bulle « HOU-HOU… » à l'endroit de Hulo (ou au bord de l'écran, avec une flèche, s'il est hors champ).
 Sons synthétisés dans ToyAudioRat.cs (hulo_hulule, hulo_panique, hulo_joie) ; un vrai fichier dans Resources/Audio/ les remplace.
 Rien n'est posé dans les scènes : l'objet se crée tout seul. Pas en démo, ni dans le tutoriel, ni en mode OUT!.
*/
using UnityEngine;

[DefaultExecutionOrder(90)]
public class ToyHulo : MonoBehaviour
{
    static ToyHulo inst;
    float prochain = 4f, bulleT = -9f, bulleForce;
    string bulle = ""; bool reveilPrec;
    Vector3 source;
    ToyChapitre2.Phase phasePrec = ToyChapitre2.Phase.Maison;
    ToyCartonJouets carton; float cherche;

    const float XRepaire = 230.3f, XEntree = 100f;   // carton de Hulo (X Blender) et entrée des égouts

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyHulo").AddComponent<ToyHulo>();
        DontDestroyOnLoad(inst.gameObject);
    }

    static bool EnPartie()
    {
        if (!ToyScreens.InGame || ToyScreens.InLobby || ToyDemo.Active || ToyIntroPartie.EnCours || ToyEcransDefaite.Actif) return false;
        var pm = ToyPartyManager.Instance;
        return !(pm && pm.mode == ToyPartyManager.Mode.OutVersus);
    }

    static float Lead() { float m = float.MinValue; foreach (var p in Proto25DPlayer.All) if (p) m = Mathf.Max(m, -p.transform.position.x); return m; }

    void Update()
    {
        var c2 = ToyChapitre2.Instance;
        if (!c2 || !EnPartie()) { if (c2) phasePrec = c2.phase; return; }
        if (!carton && Time.unscaledTime > cherche) { cherche = Time.unscaledTime + 1f; carton = FindFirstObjectByType<ToyCartonJouets>(); }
        var phase = c2.phase;

        // changements de phase : chute du carton, libération
        if (phase != phasePrec)
        {
            if (phase == ToyChapitre2.Phase.Chute) Hululer("hulo_panique", 0.8f, "HOU-HOU-HOU !", c2.rapt ? new Vector3(-c2.xBouche, c2.departRue.y - 0.1f, c2.departRue.z) : Camion(c2), 1f);   // la vidéo a montré les rats : il appelle depuis la bouche d'égout
            if (phase == ToyChapitre2.Phase.Liberes) Hululer("hulo_joie", 1f, "HOU-HOUUU !", Carton(), 1f);
            if (phase == ToyChapitre2.Phase.Egouts) prochain = Time.time + 6f;
            if (phase == ToyChapitre2.Phase.Rue) prochain = Time.time + 5f;
            phasePrec = phase;
        }
        // le Rat King vient de se réveiller : Hulo panique aussitôt (sans attendre la fin du délai calme, jusqu'à 20 s)
        var rk = ToyRatBoss.Inst; bool reveil = phase == ToyChapitre2.Phase.Egouts && rk && rk.Reveille && !rk.Vaincu;
        if (reveil && !reveilPrec) prochain = Mathf.Min(prochain, Time.time + 1f);
        reveilPrec = reveil;
        if (ToyBoss.CinematicPlaying || Proto25DPlayer.Frozen || Time.time < prochain) return;

        switch (phase)
        {
            case ToyChapitre2.Phase.Rue:
                Hululer("hulo_hulule", 0.45f, "HOU-HOU…", Camion(c2), 0.6f);
                prochain = Time.time + Random.Range(9f, 13f);
                break;
            case ToyChapitre2.Phase.Egouts:
            {
                var roi = ToyRatBoss.Inst;
                bool panique = roi && roi.Reveille && !roi.Vaincu;
                float proche = Mathf.Clamp01((Lead() - XEntree) / (XRepaire - 4f - XEntree));
                if (panique)
                {
                    Hululer("hulo_panique", 0.9f, "HOU-HOU-HOU !", Carton(), 1f);
                    if (carton && carton.hibou && !carton.Ouvert) carton.hibou.CrossFadeInFixedTime("PANIC", 0.15f);
                    prochain = Time.time + 5f;
                }
                else
                {
                    Hululer("hulo_hulule", Mathf.Lerp(0.18f, 0.85f, proche * proche), proche > 0.85f ? "HOU-HOU !" : "hou-hou…", Carton(), Mathf.Lerp(0.55f, 1f, proche));
                    if (carton && carton.hibou && !carton.Ouvert) carton.hibou.CrossFadeInFixedTime("CRYING_IN_BOX", 0.3f);
                    prochain = Time.time + Mathf.Lerp(20f, 12f, proche);
                }
                break;
            }
        }
    }

    Vector3 Camion(ToyChapitre2 c2) => c2.camion && c2.camion.visuel ? c2.camion.visuel.position + Vector3.up * 1.2f : Centre() + Vector3.left * 3f;
    Vector3 Carton() => carton ? carton.transform.position + Vector3.up * 0.35f : new Vector3(-XRepaire, -7.1f, -2.15f);
    static Vector3 Centre() { Vector3 c = Vector3.zero; int n = 0; foreach (var p in Proto25DPlayer.All) if (p) { c += p.transform.position; n++; } return n > 0 ? c / n : Vector3.zero; }

    void Hululer(string son, float volume, string texte, Vector3 ou, float force)
    {
        ToyAudio.Sfx(son, volume, 1f, 0.03f);
        bulle = texte; bulleT = Time.time; source = ou; bulleForce = force;
    }

    // ------------------------------------------------------------------ bulle « HOU-HOU… »
    void OnGUI()
    {
        float u = Time.time - bulleT;
        if (u > 2.4f || !Camera.main || ToyPartyManager.MasquerHud || !EnPartie()) return;
        float k = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        float W = Screen.width / k, H = 1080f;
        Vector3 sp = Camera.main.WorldToScreenPoint(source);
        bool derriere = sp.z < 0f;
        Vector2 p = new Vector2(sp.x / k, H - sp.y / k);
        if (derriere) p = new Vector2(W - p.x, H - p.y);
        const float marge = 130f, margeHaut = 250f;                            // sous les cœurs et le chrono
        bool hors = derriere || p.x < marge || p.x > W - marge || p.y < margeHaut || p.y > H - marge;
        Vector2 q = new Vector2(Mathf.Clamp(p.x, marge, W - marge), Mathf.Clamp(p.y, margeHaut, H - marge));
        float a = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((2.4f - u) * 2.5f);
        float s = (0.75f + 0.35f * bulleForce) * (1f + 0.15f * Mathf.Exp(-u * 8f)) * (1f + 0.03f * Mathf.Sin(u * 30f));
        var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
        var mb = GUI.matrix; ToyHudKit.Sca(s, q);
        float w = bulle.Length * 17f + 44f;
        var r = new Rect(q.x - w / 2, q.y - 30, w, 52);
        ToyHudKit.Box(new Rect(r.x, r.y + 5, r.width, r.height), ToyHudKit.Ink, 26f);
        ToyHudKit.Box(r, ToyHudKit.Gold, 26f, ToyHudKit.Ink, 4f);
        GUI.Label(new Rect(r.x, r.y - 2, r.width, r.height), bulle, ToyHudKit.St(ToyHudKit.Bungee, 24, ToyHudKit.Ink));
        GUI.Label(new Rect(r.x - 60, r.y - 34, r.width + 120, 30), "HULO", ToyHudKit.St(ToyHudKit.Bungee, 16, ToyHudKit.Cream));
        GUI.matrix = mb;
        if (hors)
        {   // flèche vers Hulo
            Vector2 dir = (p - q).normalized; if (derriere || dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            ToyHudKit.Picto("right", q + dir * (w * s / 2 + 34f), 44f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, a);
        }
        GUI.color = old; GUI.matrix = m;
    }
}
