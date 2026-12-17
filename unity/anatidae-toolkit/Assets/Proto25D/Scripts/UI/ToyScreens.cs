/*
 ToyScreens — les écrans qui manquaient autour du HUD (11/12/2026), dans le même style que ToyHud (cartes violettes à
 ombre dure, bande d'accent, texte détouré, IMGUI à l'échelle 1920×1080) :
 • TITRE : logo OUT!, menu (SOLO, À DEUX, OUT! VERSUS, DÉMO, SCORES), QR des manettes téléphone ;
 • PERSOS : chaque joueur choisit son jouet (gauche / droite, aperçu en vrai dans la chambre), B1 = prêt ;
 • PAUSE (Start / Entrée / P) : reprendre, recommencer, écran titre ;
 • FIN : « LA MAISON EST DERRIÈRE TOI ! » (bout du jardin) ou « L'AUBE EST LÀ… » (compte à rebours fini), score ;
 • NOM : saisie arcade de 3 caractères, puis envoi à la borne (Anatidae HighscoreManager) ;
 • SCORES : top 10 de la borne.
 Bouton blanc (Échap) : retour au menu de la borne (WebGL) ou à l'écran titre (éditeur). 60 s sans rien toucher : pareil.
 Score = 10 points par seconde restante avant l'aube + 250 par clé ramassée (+ 1 000 si on atteint le bout du jardin).
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToyScreens : MonoBehaviour
{
    public enum Screen { Titre, Persos, Jeu, Pause, Fin, Nom, Scores }
    public static Screen Current = Screen.Titre;
    public static bool InGame => Current == Screen.Jeu || !instance || !instance.started;
    /// Au rechargement de la scène (Recommencer, game over de Ginger) : on repart directement en jeu.
    public static bool SkipTitle;
    static bool demoNext;
    static ToyScreens instance;

    [Tooltip("X Blender du bout du jardin (fin de partie)")] public float xArrivee = 75.0f;
    [Tooltip("Secondes sans toucher à rien avant le retour au menu")] public float inactivite = 60f;

    static readonly Color Panel = new Color(.13f, .11f, .24f, .93f), Edge = new Color(.38f, .33f, .6f, 1f), Gold = new Color(1f, .8f, .2f),
        Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .3f, .38f), Dim = new Color(.28f, .26f, .4f), Pink = new Color(1f, .3f, .62f), Lilac = new Color(.82f, .78f, 1f);
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(1f, .55f, .1f), new Color(.2f, .78f, .4f) };
    static readonly string[] Menu = { "SOLO", "À DEUX (COOP)", "OUT! VERSUS", "DÉMO : APPRENDRE À JOUER", "MEILLEURS SCORES" };
    static readonly string[] MenuSub = { "fuis le carton des dons avant l'aube", "deux jouets, un seul fil de remontage", "le dernier dans le cadre gagne", "la chambre, avec les explications", "les 10 meilleurs de la borne" };
    const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    int sel; readonly bool[] ready = new bool[2]; float idle; float shown; bool won; int score, keys; float remaining;
    readonly int[] nameIdx = new int[3]; int nameCur; bool sending; string savedName;
    readonly float[] prevX = new float[2], prevY = new float[2];
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    Texture2D[] heads;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        instance = new GameObject("OUT_Ecrans").AddComponent<ToyScreens>();   // il attend qu'un jouet du proto existe (rien dans les autres scènes)
        DontDestroyOnLoad(instance.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (instance && m == UnityEngine.SceneManagement.LoadSceneMode.Single) instance.started = false; };
    }

    bool started;
    void Begin()
    {
        started = true;
        bool demo = demoNext; demoNext = false;
        ToyDemo.Active = demo;
        if (demo) { SkipTitle = false; Go(Screen.Persos); }                   // démo : on choisit quand même son jouet
        else if (SkipTitle) { SkipTitle = false; Go(Screen.Jeu); }
        else Go(Screen.Titre);
    }

    void OnDestroy() { if (instance == this) { instance = null; Proto25DPlayer.Frozen = false; Time.timeScale = 1f; } }

    void Go(Screen s)
    {
        Current = s; shown = Time.unscaledTime; idle = 0;
        Proto25DPlayer.Frozen = s != Screen.Jeu;
        Time.timeScale = s == Screen.Pause ? 0f : 1f;
        ToyPhones.ShowQr = s == Screen.Titre;                              // au choix du jouet, le QR est dans la case vide de J2
        if (s == Screen.Persos || s == Screen.Titre) { ready[0] = ready[1] = false; }
        if (s == Screen.Scores || s == Screen.Fin) StartCoroutine(Fetch());
    }

    // ------------------------------------------------------------------ entrées (borne, clavier, téléphone)
    static float Ax(string n) { float v; try { v = Input.GetAxisRaw(n); } catch { v = 0; } float ph = ToyPhones.Axis(n); return Mathf.Abs(ph) > Mathf.Abs(v) ? ph : v; }
    static bool BD(string n) { bool v; try { v = Input.GetButtonDown(n); } catch { v = false; } return v || ToyPhones.ButtonDown(n); }
    float PX(int i)
    {
        float x = Ax(i == 0 ? "P1_Horizontal" : "P2_Horizontal");
        if (i == 0) { if (Input.GetKey(KeyCode.D)) x = 1; if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A)) x = -1; }
        if (i == 1 || Proto25DPlayer.All.Count < 2) { if (Input.GetKey(KeyCode.RightArrow)) x = 1; if (Input.GetKey(KeyCode.LeftArrow)) x = -1; }
        return x;
    }
    float PY(int i)
    {
        float y = Ax(i == 0 ? "P1_Vertical" : "P2_Vertical");
        if (i == 0) { if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W)) y = 1; if (Input.GetKey(KeyCode.S)) y = -1; }
        if (i == 1 || Proto25DPlayer.All.Count < 2) { if (Input.GetKey(KeyCode.UpArrow)) y = 1; if (Input.GetKey(KeyCode.DownArrow)) y = -1; }
        return y;
    }
    bool Ok(int i) => i == 0 ? (BD("P1_B1") || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                             : (BD("P2_B1") || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.KeypadEnter));
    bool Back(int i) => i == 0 ? (BD("P1_B2") || Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.Backspace)) : (BD("P2_B2") || Input.GetKeyDown(KeyCode.Keypad2));
    bool StartDown() => BD("P1_Start") || BD("P2_Start") || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.P);
    int stepX(int i) { float x = PX(i); int r = Mathf.Abs(x) > .5f && Mathf.Abs(prevX[i]) <= .5f ? (int)Mathf.Sign(x) : 0; return r; }
    int stepY(int i) { float y = PY(i); int r = Mathf.Abs(y) > .5f && Mathf.Abs(prevY[i]) <= .5f ? (int)Mathf.Sign(y) : 0; return r; }
    bool AnyInput() => Input.anyKey || Proto25DAutopilot.Active || Mathf.Abs(PX(0)) > .2f || Mathf.Abs(PY(0)) > .2f || Mathf.Abs(PX(1)) > .2f || Mathf.Abs(PY(1)) > .2f;

    void Update()
    {
        if (!started) { if (Proto25DPlayer.All.Count == 0) return; Begin(); }
        // bouton blanc : retour au menu de la borne
        if (Input.GetKeyDown(KeyCode.Escape)) { QuitToBorne(); return; }
        idle = AnyInput() ? 0f : idle + Time.unscaledDeltaTime;
        if (idle > inactivite && Current != Screen.Titre) { QuitToBorne(); return; }
        if (Time.unscaledTime - shown < .25f) { Remember(); return; }      // pas de double appui au changement d'écran

        switch (Current)
        {
            case Screen.Titre:
                sel = (sel - stepY(0) - stepY(1) + Menu.Length) % Menu.Length;
                if (Ok(0) || Ok(1) || StartDown()) Choose();
                break;
            case Screen.Persos:
                for (int i = 0; i < 2; i++)
                {
                    var p = PlayerOf(i); if (!p) continue;
                    int dx = stepX(i);
                    if (dx != 0 && !ready[i]) { var sk = Skin(p); sk.Next(dx); }
                    if (Ok(i)) ready[i] = true;
                    if (Back(i)) { if (ready[i]) ready[i] = false; else if (i == 0) { ToyDemo.Active = false; Go(Screen.Titre); return; } }
                }
                bool all = true; foreach (var p in Proto25DPlayer.All) if (p.playerIndex < 2 && !ready[p.playerIndex]) all = false;
                if (all) { Go(Screen.Jeu); ToyPartyManager.Notify("C'EST PARTI !"); }
                break;
            case Screen.Jeu:
                if (StartDown()) { Go(Screen.Pause); sel = 0; break; }
                CheckEnd();
                break;
            case Screen.Pause:
                sel = (sel - stepY(0) - stepY(1) + 3) % 3;
                if (StartDown() || Back(0)) { Go(Screen.Jeu); break; }
                if (Ok(0) || Ok(1))
                {
                    if (sel == 0) Go(Screen.Jeu);
                    else if (sel == 1) Reload(false);
                    else { Time.timeScale = 1f; Reload(true); }
                }
                break;
            case Screen.Fin:
                if (Ok(0) || Ok(1) || StartDown()) FinNext();
                break;
            case Screen.Nom:
                if (sending) break;
                nameIdx[nameCur] = (nameIdx[nameCur] + stepY(0) + stepY(1) + Chars.Length) % Chars.Length;
                int sx = stepX(0) + stepX(1);
                if (sx > 0 || Ok(0) || Ok(1))
                {
                    if (nameCur < 2) nameCur++;
                    else if (Ok(0) || Ok(1)) StartCoroutine(Send());
                }
                if (sx < 0 || Back(0)) nameCur = Mathf.Max(0, nameCur - 1);
                break;
            case Screen.Scores:
                if (Ok(0) || Ok(1) || Back(0) || StartDown()) ScoresNext();
                break;
        }
        Remember();
    }

    void FinNext()
    {
        if (Time.unscaledTime - shown <= 1.5f) return;
        if (score > 0 && IsTop(score)) { Go(Screen.Nom); nameCur = 0; }
        else Go(Screen.Scores);
    }
    void ScoresNext() { if (won || remaining <= 0) Reload(true); else Go(Screen.Titre); }

    // ------------------------------------------------------------------ manettes téléphone (écrans de Mathis, 17/12/2026)
    // Le téléphone affiche ses propres écrans (choix du jouet, attente, manette, pause, classement) d'après l'état du jeu
    // que ToyPhones lui envoie, et renvoie des commandes : on les traite ici comme des appuis de la borne.
    public static bool IsReady(int i) => instance && i >= 0 && i < 2 && instance.ready[i];
    public static bool Won => instance && instance.won;
    public static int Score => instance ? instance.score : 0;

    public static void Phone(int i, string c, string v) { if (instance && instance.started) instance.OnPhone(i, c, v); }
    void OnPhone(int i, string c, string v)
    {
        idle = 0f;
        var pm = ToyPartyManager.Instance;
        switch (c)
        {
            case "pick":   // choix du jouet (nom du perso de ToySkins)
                if ((Current == Screen.Titre || Current == Screen.Persos) && !ready[i] && PlayerOf(i) is Proto25DPlayer pp)
                {
                    int j = ToySkin.IndexOf(v);
                    if (j >= 0 && !ToySkin.Locked(j)) { var sk = Skin(pp); sk.Apply(j); sk.Save(); }
                }
                break;
            case "ready":  // depuis l'écran titre : solo, ou à deux si deux téléphones sont là
                if (Current == Screen.Titre)
                {
                    bool deux = ToyPhones.Connected >= 2;
                    if (pm) { if (deux) pm.EnsurePlayer2(); pm.mode = deux ? ToyPartyManager.Mode.Coop : ToyPartyManager.Mode.Solo; }
                    Go(Screen.Persos);
                }
                if (Current == Screen.Persos && i < 2) ready[i] = true;
                break;
            case "go":     // « touche pour partir » : on lance sans attendre les retardataires
                if (Current == Screen.Persos && ready[i]) { ready[0] = ready[1] = true; }
                break;
            case "pause": if (Current == Screen.Jeu) { Go(Screen.Pause); sel = 0; } break;
            case "resume": if (Current == Screen.Pause) Go(Screen.Jeu); break;
            case "quit": if (Current == Screen.Pause) { Time.timeScale = 1f; Reload(true); } break;
            case "next":
                if (Current == Screen.Fin) FinNext();
                else if (Current == Screen.Scores) ScoresNext();
                break;
            case "name":   // nom en 3 caractères tapé sur le téléphone
                if (Current == Screen.Nom && !sending && !string.IsNullOrEmpty(v))
                {
                    v = v.ToUpperInvariant();
                    for (int k = 0; k < 3; k++) { int ci = k < v.Length ? Chars.IndexOf(v[k]) : 0; nameIdx[k] = ci < 0 ? 0 : ci; }
                    StartCoroutine(Send());
                }
                break;
            case "son": AudioListener.volume = v == "0" ? 0f : ToyGameSettings.volume / 100f; break;
        }
    }

    void Remember() { for (int i = 0; i < 2; i++) { prevX[i] = PX(i); prevY[i] = PY(i); } }

    void Choose()
    {
        var pm = ToyPartyManager.Instance;
        switch (sel)
        {
            case 0: if (pm) pm.mode = ToyPartyManager.Mode.Solo; Go(Screen.Persos); break;
            case 1: if (pm) { pm.EnsurePlayer2(); pm.mode = ToyPartyManager.Mode.Coop; } Go(Screen.Persos); break;
            case 2: if (pm) { pm.EnsurePlayer2(); pm.mode = ToyPartyManager.Mode.OutVersus; } Go(Screen.Persos); break;
            case 3: demoNext = true; Reload(false); break;
            case 4: won = false; remaining = 1; Go(Screen.Scores); break;
        }
    }

    static Proto25DPlayer PlayerOf(int i) { foreach (var p in Proto25DPlayer.All) if (p && p.playerIndex == i) return p; return null; }
    static ToySkin Skin(Proto25DPlayer p) { var s = p.GetComponent<ToySkin>(); return s ? s : p.gameObject.AddComponent<ToySkin>(); }

    // ------------------------------------------------------------------ fin de partie et score
    void CheckEnd()
    {
        if (ToyDemo.Active || ToyBoss.CinematicPlaying) return;
        float lead = float.MinValue; foreach (var p in Proto25DPlayer.All) lead = Mathf.Max(lead, -p.transform.position.x);
        float fin = GameObject.Find("Map_JD_Jardin") ? xArrivee : 59.3f;   // sans le jardin, la sortie est au bout du salon
        bool arrived = lead >= fin, dawn = ToyHud.Remaining <= 0f;
        if (!arrived && !dawn) return;
        won = arrived; remaining = ToyHud.Remaining;
        keys = 0; foreach (var k in ToyKey.Count.Values) keys += k.got;
        score = Mathf.RoundToInt(remaining) * 10 + keys * 250 + (won ? 1000 : 0);
        Go(Screen.Fin);
    }

    static bool IsTop(int s)
    {
        if (!Anatidae.HighscoreManager.HasFetchedHighscores) return true;
        try { return Anatidae.HighscoreManager.IsHighscore(s); } catch { return true; }
    }

    IEnumerator Fetch() { yield return Anatidae.HighscoreManager.FetchHighscores(); }

    IEnumerator Send()
    {
        sending = true;
        savedName = ""; for (int i = 0; i < 3; i++) savedName += Chars[nameIdx[i]];
        Anatidae.HighscoreManager.PlayerName = savedName;
        yield return Anatidae.HighscoreManager.SetHighscore(savedName, score);
        sending = false; Go(Screen.Scores);
    }

    // ------------------------------------------------------------------ navigation
    public static void BackToTitle() { if (instance) instance.Reload(true); }
    void Reload(bool toTitle)
    {
        SkipTitle = !toTitle;
        Time.timeScale = 1f; Proto25DPlayer.Frozen = false; ToyBoss.CinematicPlaying = false; ToyCameraBlender34.CineWeight = 0f;
        ToyKey.Count.Clear();
        var pl = FindFirstObjectByType<Proto25DPlayer>(); var scene = pl ? pl.gameObject.scene : gameObject.scene;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BackToMenu();
#endif
    void QuitToBorne()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        BackToMenu();
#else
        if (Current == Screen.Titre) return;
        Reload(true);
#endif
    }

    // ------------------------------------------------------------------ dessin (style ToyHud)
    GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        string k = size + "|" + c + "|" + a;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = a, wordWrap = false, clipping = TextClipping.Overflow }; s.normal.textColor = c; styles[k] = s; }
        return s;
    }
    static void Box(Rect r, Color fill, float radius, Color edge, float bw = 3f)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, Vector4.zero, new Vector4(radius, radius, radius, radius));
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), new Vector4(radius, radius, radius, radius));
    }
    static void Card(Rect r, Color accent, float radius = 30f)
    {
        Box(new Rect(r.x + 5, r.y + 8, r.width, r.height), new Color(0, 0, 0, .38f), radius, Color.clear, 0);
        Box(r, Panel, radius, Edge, 4);
        Box(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height * .42f), new Color(1, 1, 1, .07f), radius * .8f, Color.clear, 0);
        Box(new Rect(r.x + radius, r.y + 6, r.width - 2 * radius, 5), accent, 2.5f, Color.clear, 0);
    }
    void Txt(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, St(size, new Color(0, 0, 0, .5f), a));
        GUI.Label(r, s, St(size, c, a));
    }
    void Outlined(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, float w = 3f)
    {
        var o = new Color(.06f, .04f, .14f, 1f);
        foreach (var d in new[] { new Vector2(-w, 0), new Vector2(w, 0), new Vector2(0, -w), new Vector2(0, w), new Vector2(-w, -w) * .7f, new Vector2(w, w) * .7f, new Vector2(-w, w) * .7f, new Vector2(w, -w) * .7f })
            GUI.Label(new Rect(r.x + d.x, r.y + d.y, r.width, r.height), s, St(size, o, a));
        GUI.Label(r, s, St(size, c, a));
    }
    void Sticker(Rect r, string s, int size, Color fill, float angle)
    {
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(angle, r.center);
        Box(new Rect(r.x + 4, r.y + 7, r.width, r.height), new Color(0, 0, 0, .4f), r.height / 2, Color.clear, 0);
        Box(r, fill, r.height / 2, Color.white, 6);
        Outlined(r, s, size, Color.white);
        GUI.matrix = m;
    }
    static int HeadOf(string nom)
    {
        nom = (nom ?? "").ToLowerInvariant();
        if (nom.Contains("clic")) return 0; if (nom.Contains("kwak") || nom.Contains("duck")) return 1; if (nom.Contains("banane") || nom.Contains("banana")) return 3; return 2;
    }
    void Head(Rect r, int i, Color ring)
    {
        if (heads == null) heads = new Texture2D[4];
        if (!heads[i]) heads[i] = Resources.Load<Texture2D>("UI/Head_" + i);
        float rad = r.width / 2, b = r.width * .08f;
        Box(r, new Color(.14f, .12f, .26f), rad, ring, b);
        if (heads[i]) GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b), heads[i], ScaleMode.ScaleAndCrop, true, 0, Color.white, Vector4.zero, new Vector4(rad, rad, rad, rad));
    }
    void Shade(float a) => GUI.DrawTexture(new Rect(-10, -10, 4000, 2000), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .12f, a), 0, 0);
    void Hint(float W, string s) { var r = new Rect(W / 2 - 520, 1080 - 70, 1040, 44); Box(r, new Color(.13f, .11f, .24f, .85f), 22, Edge, 3); Txt(r, s, 21, Lilac); }

    void OnGUI()
    {
        if (!started || Current == Screen.Jeu) return;
        float k = UnityEngine.Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = UnityEngine.Screen.width / k;
        GUI.depth = -10;
        float t = Time.unscaledTime;
        switch (Current)
        {
            case Screen.Titre: DrawTitle(W, t); break;
            case Screen.Persos: DrawPersos(W, t); break;
            case Screen.Pause: DrawPause(W, t); break;
            case Screen.Fin: DrawFin(W, t); break;
            case Screen.Nom: DrawNom(W, t); break;
            case Screen.Scores: DrawScores(W, t); break;
        }
        GUI.matrix = m0;
    }

    void Logo(Rect r, float t, int size)
    {
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(-4f + 1.5f * Mathf.Sin(t * 2f), r.center);
        GUIUtility.ScaleAroundPivot(Vector2.one * (1f + .03f * Mathf.Sin(t * 5f)), r.center);
        Outlined(new Rect(r.x + 6, r.y + 10, r.width, r.height), "OUT!", size, new Color(.06f, .04f, .14f), TextAnchor.MiddleCenter, 8);
        Outlined(r, "OUT!", size, Gold, TextAnchor.MiddleCenter, 8);
        GUI.matrix = m;
    }

    void DrawTitle(float W, float t)
    {
        Shade(.45f);
        Logo(new Rect(W / 2 - 500, 60, 1000, 260), t, 230);
        Sticker(new Rect(W / 2 + 140, 290, 380, 70), "PANIQUE MÉCANIQUE", 30, Pink, 5f);
        float y = 410;
        for (int i = 0; i < Menu.Length; i++)
        {
            bool on = i == sel;
            var r = new Rect(W / 2 - 330 + (on ? 0 : 20), y, on ? 660 : 620, on ? 96 : 76);
            Card(r, on ? Gold : Edge, on ? 40 : 32);
            Outlined(new Rect(r.x, r.y + (on ? 8 : 4), r.width, on ? 52 : 46), Menu[i], on ? 40 : 30, on ? Color.white : Lilac);
            if (on) Txt(new Rect(r.x, r.y + 56, r.width, 30), MenuSub[i], 20, Lilac);
            if (on) Outlined(new Rect(r.x - 70 + 6 * Mathf.Sin(t * 8f), r.y, 60, r.height), "▶", 44, Gold);
            y += on ? 112 : 90;
        }
        Hint(W, "HAUT / BAS : choisir     B1 : valider     bouton blanc : quitter");
        // les 4 jouets de la gamme, en bas à gauche
        for (int i = 0; i < 4; i++)
        {
            var hr = new Rect(40 + i * 96, 1080 - 210 + 8 * Mathf.Sin(t * 3f + i), 84, 84); Head(hr, i, PlayerCol[i]);
            if (ToySkin.EnTravaux.Length > 0 && i == 0)                     // Clic : jouable depuis le 17/12/2026
            {
                Box(hr, new Color(.08f, .06f, .16f, .7f), 42, Color.clear, 0);
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(-12f, hr.center);
                var tape = new Rect(hr.x - 20, hr.center.y - 13, hr.width + 40, 26); Box(tape, Gold, 6, new Color(.06f, .04f, .14f), 3); Txt(tape, "EN TRAVAUX", 14, new Color(.06f, .04f, .14f));
                GUI.matrix = m;
            }
        }
        Txt(new Rect(40, 1080 - 118, 460, 30), "Clic, Kwak, Cosmo et Agent Banane", 19, Lilac, TextAnchor.MiddleLeft);
    }

    void DrawPersos(float W, float t)
    {
        Shade(.18f);
        var tr = new Rect(W / 2 - 360, 30, 720, 100); Card(tr, Gold, 40);
        Outlined(tr, "CHOISIS TON JOUET", 52, Color.white);
        int n = 0; foreach (var p in Proto25DPlayer.All) if (p.playerIndex < 2) n++;
        for (int i = 0; i < 2; i++)
        {
            var p = PlayerOf(i);
            var r = new Rect(i == 0 ? 60 : W - 60 - 460, 220, 460, 560);
            if (!p)
            {
                Card(r, Dim, 40); Outlined(new Rect(r.x, r.y + 30, r.width, 60), "J2", 54, Dim);
                if (OutPhones.Online && OutPhones.Qr)
                {
                    var q = new Rect(r.center.x - 140, r.y + 110, 280, 280); Box(q, Color.white, 16, Gold, 5);
                    GUI.DrawTexture(new Rect(q.x + 14, q.y + 14, q.width - 28, q.height - 28), OutPhones.Qr);
                    Txt(new Rect(r.x, r.y + 410, r.width, 40), "Scanne avec ton téléphone", 24, Color.white);
                    Txt(new Rect(r.x, r.y + 450, r.width, 40), "pour rejoindre en J2", 22, Lilac);
                }
                else Txt(new Rect(r.x, r.y + 280, r.width, 40), "Choisis « À DEUX » pour jouer à deux", 20, Lilac);
                continue;
            }
            var sk = Skin(p); string nom = sk.Nom;
            Card(r, PlayerCol[i], 40);
            var tag = new Rect(r.x + 30, r.y + 26, 110, 40); Box(tag, PlayerCol[i], 20, Color.clear, 0); Txt(tag, "J" + (i + 1), 26, Color.white);
            float bob = ready[i] ? 0 : 6 * Mathf.Sin(t * 4f + i);
            Head(new Rect(r.center.x - 130, r.y + 90 + bob, 260, 260), HeadOf(nom), PlayerCol[i]);
            Outlined(new Rect(r.x, r.y + 370, r.width, 70), nom.ToUpper(), 48, Color.white);
            if (!ready[i])
            {
                Outlined(new Rect(r.x + 20 - 6 * Mathf.Abs(Mathf.Sin(t * 6f)), r.y + 200, 60, 80), "◀", 54, Gold);
                Outlined(new Rect(r.xMax - 80 + 6 * Mathf.Abs(Mathf.Sin(t * 6f)), r.y + 200, 60, 80), "▶", 54, Gold);
                Txt(new Rect(r.x, r.y + 450, r.width, 40), "GAUCHE / DROITE : changer", 22, Lilac);
                Txt(new Rect(r.x, r.y + 490, r.width, 40), "B1 : prêt !", 26, Gold);
            }
            else Sticker(new Rect(r.center.x - 130, r.y + 460, 260, 70), "PRÊT !", 40, Teal, -4f);
            // toute la gamme sous la carte : le jouet porté entouré, les persos en travaux grisés
            int nb = ToySkin.Count; float hs = 84, gap = 18, rx = r.center.x - (nb * hs + (nb - 1) * gap) / 2;
            for (int j = 0; j < nb; j++)
            {
                var hr = new Rect(rx + j * (hs + gap), r.yMax + 24, hs, hs); bool cur = j == sk.index || (sk.index < 0 && ToySkin.List.persos[j].nom == "Cosmo");
                if (cur) Box(new Rect(hr.x - 7, hr.y - 7, hr.width + 14, hr.height + 14), Color.clear, (hs + 14) / 2, Gold, 5);
                Head(hr, HeadOf(ToySkin.List.persos[j].nom), cur ? PlayerCol[i] : Edge);
                if (ToySkin.Locked(j))
                {
                    Box(hr, new Color(.08f, .06f, .16f, .7f), hs / 2, Color.clear, 0);
                    var m = GUI.matrix; GUIUtility.RotateAroundPivot(-12f, hr.center);
                    var tape = new Rect(hr.x - 22, hr.center.y - 14, hr.width + 44, 28);
                    Box(tape, Gold, 6, new Color(.06f, .04f, .14f), 3); Txt(tape, "EN TRAVAUX", 15, new Color(.06f, .04f, .14f));
                    GUI.matrix = m;
                }
            }
        }
        Hint(W, "Ton jouet t'attend dans la chambre, derrière ce menu     B2 : retour");
    }

    void DrawPause(float W, float t)
    {
        Shade(.6f);
        var r = new Rect(W / 2 - 340, 200, 680, 600); Card(r, Gold, 44);
        Outlined(new Rect(r.x, r.y + 30, r.width, 100), "PAUSE", 90, Gold, TextAnchor.MiddleCenter, 5);
        string[] it = { "REPRENDRE", "RECOMMENCER", "ÉCRAN TITRE" };
        for (int i = 0; i < 3; i++)
        {
            bool on = i == sel; var b = new Rect(r.x + 80, r.y + 180 + i * 120, r.width - 160, 96);
            Box(b, on ? new Color(.22f, .19f, .4f) : new Color(.16f, .14f, .3f), 40, on ? Gold : Edge, on ? 5 : 3);
            Outlined(b, it[i], on ? 42 : 34, on ? Color.white : Lilac);
        }
        Hint(W, "HAUT / BAS : choisir     B1 : valider     START : reprendre");
    }

    void DrawFin(float W, float t)
    {
        Shade(.55f);
        float a = Mathf.Clamp01((t - shown) * 2f);
        var big = new Rect(W / 2 - 700, 90, 1400, 170);
        var m = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Lerp(1.6f, 1f, a), big.center);
        Outlined(big, won ? "DEHORS !" : "L'AUBE EST LÀ…", won ? 150 : 110, won ? Gold : Red, TextAnchor.MiddleCenter, 7);
        GUI.matrix = m;
        Sticker(new Rect(W / 2 - 260, 270, 520, 70), won ? "LA MAISON EST DERRIÈRE TOI" : "LE CARTON DES DONS T'ATTEND", 26, won ? Teal : Pink, -3f);
        var r = new Rect(W / 2 - 380, 390, 760, 420); Card(r, Gold, 44);
        string[] lab = { "SECONDES AVANT L'AUBE", "CLÉS RAMASSÉES", won ? "SORTIE DE LA MAISON" : "SORTIE" };
        string[] val = { $"{Mathf.RoundToInt(remaining)} × 10", $"{keys} × 250", won ? "+ 1 000" : "—" };
        for (int i = 0; i < 3; i++)
        {
            Txt(new Rect(r.x + 50, r.y + 40 + i * 64, 420, 50), lab[i], 26, Lilac, TextAnchor.MiddleLeft);
            Outlined(new Rect(r.x + 400, r.y + 40 + i * 64, 310, 50), val[i], 32, Color.white, TextAnchor.MiddleRight);
        }
        Box(new Rect(r.x + 50, r.y + 250, r.width - 100, 6), Edge, 3, Color.clear, 0);
        int shownScore = Mathf.RoundToInt(score * Mathf.Clamp01((t - shown - .4f) / 1.2f));
        Txt(new Rect(r.x + 50, r.y + 280, 300, 100), "SCORE", 34, Gold, TextAnchor.MiddleLeft);
        Outlined(new Rect(r.x + 300, r.y + 270, 410, 120), shownScore.ToString("N0"), 84, Gold, TextAnchor.MiddleRight, 5);
        if (t - shown > 1.5f) Hint(W, "B1 : continuer");
    }

    void DrawNom(float W, float t)
    {
        Shade(.6f);
        var tr = new Rect(W / 2 - 420, 120, 840, 110); Card(tr, Gold, 44);
        Outlined(tr, "NOUVEAU RECORD !", 64, Gold, TextAnchor.MiddleCenter, 4);
        Txt(new Rect(W / 2 - 400, 250, 800, 40), "Entre ton nom pour la borne : " + score.ToString("N0") + " points", 26, Lilac);
        for (int i = 0; i < 3; i++)
        {
            bool on = i == nameCur; float bob = on ? 6 * Mathf.Sin(t * 6f) : 0;
            var r = new Rect(W / 2 - 330 + i * 230, 400 + bob, 200, 260); Card(r, on ? Gold : Edge, 40);
            Outlined(r, Chars[nameIdx[i]].ToString(), 170, on ? Color.white : Lilac, TextAnchor.MiddleCenter, 5);
            if (on) { Outlined(new Rect(r.x, r.y - 70, r.width, 60), "▲", 50, Gold); Outlined(new Rect(r.x, r.yMax + 10, r.width, 60), "▼", 50, Gold); }
        }
        if (sending) Sticker(new Rect(W / 2 - 200, 720, 400, 70), "ENVOI…", 34, Teal, 0);
        Hint(W, "HAUT / BAS : lettre     DROITE ou B1 : suivante     B1 sur la 3e : valider");
    }

    void DrawScores(float W, float t)
    {
        Shade(.65f);
        var tr = new Rect(W / 2 - 420, 50, 840, 110); Card(tr, Gold, 44);
        Outlined(tr, "MEILLEURS SCORES", 64, Gold, TextAnchor.MiddleCenter, 4);
        var r = new Rect(W / 2 - 460, 200, 920, 740); Card(r, Teal, 44);
        var list = Anatidae.HighscoreManager.Highscores;
        if (!Anatidae.HighscoreManager.HasFetchedHighscores || list == null || list.Count == 0)
            Txt(new Rect(r.x, r.y + 300, r.width, 60), Anatidae.HighscoreManager.HasFetchedHighscores ? "Aucun score pour l'instant : à toi de jouer !" : "Borne injoignable (serveur Anatidae sur localhost:3000)", 26, Lilac);
        else
            for (int i = 0; i < Mathf.Min(10, list.Count); i++)
            {
                var e = list[i]; bool me = !string.IsNullOrEmpty(savedName) && e.name == savedName && e.score == score;
                var row = new Rect(r.x + 50, r.y + 40 + i * 66, r.width - 100, 58);
                if (me) Box(row, new Color(1f, .8f, .2f, .18f), 29, Gold, 3);
                Color c = i == 0 ? Gold : i < 3 ? Color.white : Lilac;
                Outlined(new Rect(row.x + 20, row.y, 80, row.height), (i + 1) + ".", 34, c, TextAnchor.MiddleLeft);
                Outlined(new Rect(row.x + 130, row.y, 300, row.height), e.name, 38, c, TextAnchor.MiddleLeft);
                Outlined(new Rect(row.x + 400, row.y, row.width - 430, row.height), e.score.ToString("N0"), 38, c, TextAnchor.MiddleRight);
            }
        Hint(W, "B1 : continuer");
    }
}
