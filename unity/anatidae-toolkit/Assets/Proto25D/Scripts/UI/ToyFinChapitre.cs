/*
 ToyFinChapitre — bilan de fin du chapitre 1 et passage au chapitre 2 (31/12/2026, maquette « 6a », validée par Rafael).

 Ouvert par ToyChapitre2 quand le jouet de tête arrive au début de la rue (en venant de la maison) : le jeu s'arrête,
 l'écran montre le bilan du chapitre (secondes avant l'aube, clés, boss, score du chapitre), la carte « À SUIVRE ·
 CHAPITRE 2 · LA DÉCHETTERIE » et la frise des 12 pièces. CONTINUER (B1, ou seul au bout de 5 s) lance la poursuite ;
 ÉCRAN TITRE (gauche puis B1) ramène au lobby. Le temps restant du chapitre 1 compte dans le score final (SecondesChap1).
*/
using UnityEngine;
using static ToyHudKit;

[DefaultExecutionOrder(92)]
public class ToyFinChapitre : MonoBehaviour
{
    static ToyFinChapitre inst;
    public static bool Visible => inst && inst.ouvert;
    /// Secondes « avant l'aube » qui restaient à la fin du chapitre 1 (ajoutées au score final ; 0 si départ au chapitre 2).
    public static int SecondesChap1;
    public static int ClesChap1;

    bool ouvert; float t; int sel = 1; System.Action suite;
    int cles, clesTotal, boss, bossTotal, score; float prevX;
    Texture2D fondRue;
    const float Attente = 5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyFinChapitre").AddComponent<ToyFinChapitre>();
        DontDestroyOnLoad(inst.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (inst && m == UnityEngine.SceneManagement.LoadSceneMode.Single) { inst.ouvert = false; } };
    }

    /// Ouvre le bilan du chapitre 1 ; « ensuite » est appelé quand on continue.
    public static void Ouvrir(System.Action ensuite)
    {
        if (!inst) { ensuite?.Invoke(); return; }
        var f = inst; f.ouvert = true; f.t = 0f; f.sel = 1; f.suite = ensuite;
        f.cles = f.clesTotal = 0;
        foreach (var k in ToyKey.Tous)                                          // clés des pièces du chapitre 1 (prises ou non)
            if (k && ToyHud.ChapitreDe(k.room) == 1) { f.clesTotal++; if (k.Prise) f.cles++; }
        f.boss = 0; f.bossTotal = 0;
        var g = FindFirstObjectByType<ToyBoss>(); if (g) { f.bossTotal++; if (g.Vaincu) f.boss++; }
        var a = FindFirstObjectByType<ToyAspirateurBoss>(); if (a) { f.bossTotal++; if (a.Vaincu) f.boss++; }
        SecondesChap1 = Mathf.RoundToInt(ToyHud.Remaining); ClesChap1 = f.cles;
        f.score = SecondesChap1 * 10 + f.cles * 250;
        Proto25DPlayer.Frozen = true;
        ToyAudio.Sfx("cle", 0.9f, 1.2f, 0f);
    }

    void Fermer(bool continuer)
    {
        ouvert = false; Proto25DPlayer.Frozen = false;
        if (continuer) { var s = suite; suite = null; s?.Invoke(); }
        else ToyScreens.BackToTitle();
    }

    void Update()
    {
        if (!ouvert) return;
        t += Time.unscaledDeltaTime;
        if (!ToyScreens.InGame) { ouvert = false; Proto25DPlayer.Frozen = false; return; }
        if (t < .8f) return;                                                    // pas de double appui en arrivant
        float x = ToyScreens.AxisX(0) + ToyScreens.AxisX(1);
        if (Mathf.Abs(x) > .5f && Mathf.Abs(prevX) <= .5f) { sel = x < 0 ? 0 : 1; t = Mathf.Max(t, 1f); }
        prevX = x;
        if (ToyScreens.Confirm()) Fermer(sel == 1);
        else if (sel == 1 && t >= Attente + .8f) Fermer(true);
    }

    void OnGUI()
    {
        if (!ouvert) return;
        GUI.depth = -80;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc, a = Ease(t / .35f);
        GUI.color = new Color(1, 1, 1, a);

        // fond : le jeu figé assombri à gauche, la rue à droite, séparés par une bande jaune penchée
        Box(new Rect(0, 0, W, 1080), new Color(Ink.r, Ink.g, Ink.b, .62f), 0f);
        if (!fondRue) fondRue = Resources.Load<Texture2D>("UI/Chargement/chargement_camion");
        float split = W * .56f, slide = (1f - Ease(t / .5f)) * 900f;
        if (fondRue)
        {
            var m = GUI.matrix; Dep(new Vector2(slide, 0));
            var sh = Matrix4x4.identity; sh.m01 = -.21f;                             // biseau
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(split, 1080, 0)) * sh * Matrix4x4.Translate(new Vector3(-split, -1080, 0));
            GUI.DrawTexture(new Rect(split, 0, W - split + 260, 1080), fondRue, ScaleMode.ScaleAndCrop);
            Box(new Rect(split, 0, W - split + 260, 1080), new Color(Teal.r, Teal.g, Teal.b, .18f), 0f);
            Box(new Rect(split - 14, 0, 28, 1080), Ink, 0f); Box(new Rect(split - 5, 0, 10, 1080), Gold, 0f);
            GUI.matrix = m;
        }
        GUI.DrawTexture(new Rect(0, 0, W, 300), Grad(A(Ink, .8f), A(Ink, 0f)));

        // bilan (gauche)
        Picto("sun", new Vector2(150, 110), 100f, t * 20f);
        Etiquette(new Rect(220, 52, 250, 30), "CHAPITRE 1 TERMINÉ", 16, Ink, Gold);
        Texte(new Rect(220, 88, 900, 80), "SORTI DE LA MAISON !", 62, Cream, 9f, TextAnchor.MiddleLeft);
        var card = new Rect(90, 240, 660, 400);
        float ck = Back((t - .2f) * 3f); var mc = GUI.matrix; Sca(Mathf.Max(.01f, ck), card.center);
        StickerCreme(card, 30f);
        string[] ic = { "clock", "key", "crown" };
        string[] lab = { "SECONDES AVANT L'AUBE", "CLÉS RAMASSÉES", "BOSS VAINCUS" };
        string[] val = { SecondesChap1 + " × 10", cles + "/" + clesTotal + " × 250", boss + "/" + bossTotal };
        for (int i = 0; i < 3; i++)
        {
            float ry = card.y + 24 + i * 76;
            Picto(ic[i], new Vector2(card.x + 62, ry + 34), 52f);
            GUI.Label(new Rect(card.x + 104, ry, 300, 68), lab[i], St(MonoF, 16, A(Hex("#5B4D82"), GUI.color.a), TextAnchor.MiddleLeft));
            GUI.Label(new Rect(card.x + 330, ry, 296, 68), val[i], St(Bungee, 30, A(Ink, GUI.color.a), TextAnchor.MiddleRight));
            for (float dx = card.x + 30; dx < card.xMax - 30; dx += 16) Box(new Rect(dx, ry + 70, 8, 3), new Color(Ink.r, Ink.g, Ink.b, .18f), 1f);
        }
        Picto("star", new Vector2(card.x + 66, card.yMax - 72), 64f);
        GUI.Label(new Rect(card.x + 108, card.yMax - 104, 300, 64), "SCORE DU CHAPITRE", St(Bungee, 24, A(Hex("#C04A10"), GUI.color.a), TextAnchor.MiddleLeft));
        float compte = Mathf.Clamp01((t - .5f) / 1.2f);
        Texte(new Rect(card.x + 300, card.yMax - 116, 330, 90), Mathf.RoundToInt(score * compte).ToString(), 66, Gold, 9f, TextAnchor.MiddleRight);
        GUI.matrix = mc;

        // à suivre (droite)
        float rx = W - 90;
        var mr = GUI.matrix; Dep(new Vector2(slide * .6f, 0));
        Etiquette(new Rect(rx - 130, 70, 130, 30), "À SUIVRE", 16, Cream, Ink);
        var st = new Rect(rx - 640, 116, 640, 110); var ms = GUI.matrix; Rot(-3f, st.center);
        StickerSarcelle(st, 26f);
        Picto("truck", new Vector2(st.x + 70, st.center.y - 2), 80f);
        Texte(new Rect(st.x + 120, st.y - 4, st.width - 140, st.height), "CHAPITRE 2", 62, Cream, 10f);
        GUI.matrix = ms;
        Texte(new Rect(rx - 700, 240, 700, 70), "LA DÉCHETTERIE", 52, Gold, 9f, TextAnchor.MiddleRight);
        var mis = new Rect(rx - 580, 326, 580, 110);
        Box(mis, A(Ink, .9f), 18f, Ink, 4f);
        GUI.Label(new Rect(mis.x + 20, mis.y + 10, mis.width - 40, mis.height - 20), "Le carton de Hulo est parti dans le camion poubelle ! Rattrape-le dans la rue, sans sortir du cadre.", St(Archivo, 22, A(Cream, GUI.color.a), TextAnchor.MiddleLeft, true));

        // boutons
        var bt = new Rect(rx - 470, 500, 470, 100); var bh = new Rect(bt.x - 330, 510, 300, 82);
        if (sel == 1) Box(new Rect(bt.x - 9, bt.y - 9, bt.width + 18, bt.height + 18), Cream, 38f);
        StickerRouge(bt, 30f);
        Picto("play", new Vector2(bt.x + 56, bt.center.y), 52f);
        Texte(new Rect(bt.x + 90, bt.y - 4, 260, bt.height), "CONTINUER", 40, Cream, 8f);
        if (sel == 1)                                                            // anneau du compte à rebours
        {
            var rc = new Vector2(bt.xMax - 58, bt.center.y);
            Box(new Rect(rc.x - 38, rc.y - 38, 76, 76), Ink, 38f);
            float reste = Mathf.Clamp(Attente - Mathf.Max(0f, t - .8f), 0f, Attente);
            int seg = 24; for (int i = 0; i < seg; i++)
            {
                if (i / (float)seg > reste / Attente) break;
                var mm = GUI.matrix; Rot(i * 360f / seg, rc); Box(new Rect(rc.x - 4, rc.y - 34, 8, 12), Gold, 3f); GUI.matrix = mm;
            }
            GUI.Label(new Rect(rc.x - 38, rc.y - 38, 76, 76), Mathf.CeilToInt(reste).ToString(), St(Bungee, 34, A(Cream, GUI.color.a)));
        }
        if (sel == 0) Box(new Rect(bh.x - 9, bh.y - 9, bh.width + 18, bh.height + 18), Cream, 34f);
        StickerCreme(bh, 26f);
        Picto("home", new Vector2(bh.x + 46, bh.center.y), 42f);
        GUI.Label(new Rect(bh.x + 74, bh.y, bh.width - 84, bh.height - 4), "ÉCRAN TITRE", St(Bungee, 25, A(Ink, GUI.color.a)));
        Etiquette(new Rect(rx - 470, 626, 470, 30), sel == 1 ? "B1 : CONTINUER · LE SCORE CONTINUE" : "B1 : RETOUR AU LOBBY", 14, Cream, Ink);
        GUI.matrix = mr;

        // frise des 12 pièces
        var e = EtatsFrise(6, Etat.Prochaine);
        Frise(W / 2, 790, e);
        GUI.color = Color.white; GUI.matrix = m0;
    }
}
