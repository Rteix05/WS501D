/*
 ToyFinPartie — écran de fin du jeu (02/01/2027, demande de Rafael) : cinématique 10 → « HULO EST SAUVÉ ! » → podium.

 Ouvert par ToyScreens.CheckEnd quand le chapitre 2 est gagné. Fond : la dernière image de la cinématique (ou la rue si elle
 n'a pas été montrée), assombrie. Bilan de l'aventure : temps avant l'aube, clés, boss, score. B1, ou 9 s : podium.
*/
using UnityEngine;
using static ToyHudKit;

[DefaultExecutionOrder(93)]
public class ToyFinPartie : MonoBehaviour
{
    static ToyFinPartie inst;
    public static bool Visible => inst && inst.ouvert;
    const float Attente = 9f;

    bool ouvert, comptee, blanc; float t; System.Action suite; Texture fond;
    int secondes, cles, clesTotal, boss, bossTotal, score;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyFinPartie").AddComponent<ToyFinPartie>();
        DontDestroyOnLoad(inst.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (inst && inst.ouvert && m == UnityEngine.SceneManagement.LoadSceneMode.Single) inst.Fermer(false); };
    }

    public static void Ouvrir(int score, int secondes, System.Action ensuite)
    {
        if (!inst) { ensuite?.Invoke(); return; }
        var f = inst; f.ouvert = true; f.comptee = false; f.t = 0f; f.suite = ensuite; f.score = score; f.secondes = secondes;
        f.fond = ToyCineVideo.DerniereMontree ? ToyCineVideo.Image : Resources.Load<Texture2D>("UI/Chargement/chargement_camion");
        f.blanc = ToyCineVideo.DerniereMontree && !ToyCineVideo.DernierePassee;   // la vidéo finit dans le blanc : l'écran en sort
        f.cles = f.clesTotal = f.boss = f.bossTotal = 0;
        foreach (var k in ToyKey.Count.Values) { f.cles += k.got; f.clesTotal += k.total; }
        foreach (var g in ToyBoss.All) if (g && g.kind == ToyBoss.Kind.Chat && g.combat) { f.bossTotal++; if (g.Vaincu) f.boss++; }
        var a = ToyAspirateurBoss.Inst; if (a && a.combat) { f.bossTotal++; if (a.Vaincu) f.boss++; }
        foreach (var r in ToyRatBoss.Tous) if (r && r.combat && r.cinematique) { f.bossTotal++; if (r.Vaincu) f.boss++; }    // pas les gardes affaiblis
        ToyAudio.CouperBoucles(); ToyAudio.MusiqueForcee = "musique_nappe"; ToyAudio.Sfx("hulo_joie", .8f, 1f, 0f);
        Figer(true);
    }

    static void Figer(bool on) { Proto25DPlayer.Frozen = on; ToyBoss.CinematicPlaying = on; }

    void Fermer(bool continuer)
    {
        ouvert = false; ToyAudio.MusiqueForcee = null; Figer(false);
        var s = suite; suite = null; if (continuer) s?.Invoke();
    }

    void Update()
    {
        if (!ouvert) return;
        if (!ToyScreens.InGame) { Fermer(false); return; }                       // retour au menu (bouton blanc)
        Figer(true); t += Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (t > 2.6f && !comptee) { comptee = true; ToyAudio.Sfx("cle", .9f, 1.2f, 0f); }
        if (t < 1.2f) return;                                                    // pas de double appui en sortant de la vidéo
        if (ToyScreens.Confirm() || Input.GetMouseButtonDown(0)) { if (t < 2.6f) t = 2.6f; else Fermer(true); }      // premier appui : le score s'affiche en entier
        else if (t > Attente) Fermer(true);
    }

    void OnGUI()
    {
        if (!ouvert || Event.current.type != EventType.Repaint) return;
        GUI.depth = -94;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc; var plein = new Rect(0, 0, W, 1080);
        GUI.color = Color.white; GUI.DrawTexture(plein, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Color.black, 0, 0);
        if (fond) GUI.DrawTexture(plein, fond, ScaleMode.ScaleAndCrop, false);
        float e = Ease(t / .5f);
        Box(plein, A(Nuit, .55f * e), 0f);

        // titre
        GUI.color = new Color(1, 1, 1, e);
        var c = new Vector2(W / 2, 210);
        for (int i = 0; i < 12; i++)                                             // rayons dorés qui tournent derrière le titre
        {
            var mr = GUI.matrix; Rot(i * 30f + t * 8f, c); Box(new Rect(c.x - 16, c.y - 560, 32, 480), A(Gold, .07f * e), 16f); GUI.matrix = mr;
        }
        Etiquette(new Rect(W / 2 - 150, 74, 300, 40), "FIN DE L'AVENTURE", 20, Ink, Gold);
        var m = GUI.matrix; Sca(Mathf.Max(.01f, Back(t / .45f)), c); Rot(-2f, c);
        Texte(new Rect(0, 130, W, 160), "HULO EST SAUVÉ !", 118, Gold, 14f);
        GUI.matrix = m;
        GUI.Label(new Rect(W / 2 - 620, 322, 1240, 90), "L'aube se lève, et le camion est reparti sans lui.\nAvec Hulo, tous les jouets rentrent à la maison.",
                  St(Archivo, 33, A(Cream, Mathf.Clamp01((t - .5f) * 2f)), TextAnchor.MiddleCenter, true));

        // bilan
        GUI.color = Color.white;
        string[] ic = { "sun", "key", "crown" }, lab = { "SECONDES AVANT L'AUBE", "CLÉS RAMASSÉES", "BOSS VAINCUS" };
        string[] val = { secondes.ToString(), cles + "/" + clesTotal, boss + "/" + bossTotal };
        for (int i = 0; i < 3; i++)
        {
            float u = Back((t - .8f - i * .18f) / .3f); if (u <= 0f) continue;
            var r = new Rect(W / 2 - 600 + i * 410, 470, 380, 210); var mc = GUI.matrix; Sca(u, r.center);
            StickerCreme(r, 28f); Picto(ic[i], new Vector2(r.x + 82, r.y + 86), 88f);
            GUI.Label(new Rect(r.x + 130, r.y + 30, 224, 110), val[i], St(Bungee, 54, Ink));
            GUI.Label(new Rect(r.x, r.y + 146, r.width, 40), lab[i], St(MonoF, 19, Hex("#5B4D82")));
            GUI.matrix = mc;
        }
        float k = Mathf.Clamp01((t - 1.4f) / 1.2f);
        if (k > 0f)
        {
            Picto("star", new Vector2(W / 2 - 330, 786), 92f, Mathf.Sin(t * 2f) * 8f);
            GUI.Label(new Rect(W / 2 - 270, 736, 300, 100), "SCORE FINAL", St(Bungee, 36, Cream, TextAnchor.MiddleLeft));
            Texte(new Rect(W / 2 + 20, 726, 400, 120), Mathf.RoundToInt(score * k).ToString(), 88, Gold, 11f, TextAnchor.MiddleLeft);
        }
        if (t > 2.6f) Etiquette(new Rect(W / 2 - 190, 900, 380, 50), "B1 : VOIR LE PODIUM", 24, Cream, A(Ink, .8f));
        GUI.Label(new Rect(0, 1002, W, 40), "OUT!  ·  UN JEU DES ÉTUDIANTS DE MMI TROYES  ·  MERCI D'AVOIR JOUÉ", St(MonoF, 20, A(Cream, .75f * e)));
        if (blanc && t < .7f) Box(plein, new Color(1f, 1f, 1f, 1f - t / .7f), 0f);
        GUI.color = Color.white; GUI.matrix = m0;
    }
}
