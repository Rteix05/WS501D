/*
 ToyScreens — les écrans qui manquaient autour du HUD (11/12/2026), dans le même style que ToyHud (cartes violettes à
 ombre dure, bande d'accent, texte détouré, IMGUI à l'échelle 1920×1080) :
 • TITRE (refait le 17/12/2026 dans le style de la manette téléphone de Mathis) : vrai logo OUT!, fond rendu de la chambre,
   menu en pilules dégradées (SOLO, À DEUX, OUT! VERSUS, TUTORIEL, SCORES), carte « manette téléphone » avec le QR ;
   navigation borne, clavier (ZQSD / flèches + Entrée / Espace) et souris (survol + clic) sur tous les écrans ;
 • PERSOS (lobby façon Fortnite, 17/12/2026) : les vrais jouets sur un socle lumineux, cadrés de près et tournés vers
   la caméra ; étiquette, flèches et rangée des persos autour de chacun, gros bouton PRÊT en bas à droite ;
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

public partial class ToyScreens : MonoBehaviour
{
    public enum Screen { Titre, Persos, Jeu, Pause, Fin, Nom, Scores }
    public static Screen Current = Screen.Titre;
    public static bool InGame => Current == Screen.Jeu || !instance || !instance.started;
    /// Au rechargement de la scène (Recommencer, game over de Ginger) : on repart directement en jeu.
    public static bool SkipTitle;
    /// 31/12/2026 : relance directe (rejouer le chapitre, recommencer) : on garde le nombre de joueurs et le mode.
    public static int RelanceJoueurs = 1; public static ToyPartyManager.Mode RelanceMode = ToyPartyManager.Mode.Solo;
    public static void MemoriserJoueurs() { var pm = ToyPartyManager.Instance; RelanceJoueurs = Proto25DPlayer.All.Count; if (pm) RelanceMode = pm.mode; }
    static bool demoNext, demoDirect;
    static ToyScreens instance;

    [Tooltip("X Blender du bout du jardin (fin de partie)")] public float xArrivee = 75.0f;
    [Tooltip("Secondes sans toucher à rien avant le retour au menu")] public float inactivite = 60f;

    static readonly Color Panel = new Color(.13f, .11f, .24f, .93f), Edge = new Color(.38f, .33f, .6f, 1f), Gold = new Color(1f, .8f, .2f),
        Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .3f, .38f), Dim = new Color(.28f, .26f, .4f), Pink = new Color(1f, .3f, .62f), Lilac = new Color(.82f, .78f, 1f);
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(1f, .55f, .1f), new Color(.2f, .78f, .4f) };
    static readonly string[] Menu = { "SOLO", "À DEUX (COOP)", "OUT! VERSUS", "TUTORIEL", "MEILLEURS SCORES" };
    static readonly string[] MenuSub = { "fuis le carton des dons avant l'aube", "deux jouets, un seul fil de remontage", "le dernier dans le cadre gagne", "apprends les gestes dans la chambre", "les 10 meilleurs de la borne" };
    static readonly string[] MenuTag = { "1P", "2P", "VS", "?", "TOP" };
    // dégradés des boutons de la manette (index.html : gold, teal, red, lilac, orange)
    static readonly string[,] MenuGrad = { { "#ffe27a", "#ffb21f" }, { "#6fe3d0", "#1f9f98" }, { "#ff8a9c", "#ff3d5e" }, { "#c9b6ff", "#7a5be0" }, { "#ffb36b", "#ff7a1f" } };
    static readonly bool[] MenuDarkText = { true, false, false, false, true };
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
    // ---- écran d'accueil (avant le lobby) : au démarrage, après le bouton blanc et après 60 s sans rien toucher au lobby
    static bool accueilDemande = true;
    bool accueil; float accueilAt, accueilFin = -99f;
    public static bool Accueil => instance && instance.accueil && Current == Screen.Titre;
    void FermerAccueil() { accueil = false; accueilFin = Time.unscaledTime; shown = Time.unscaledTime; idle = 0f; }
    void OuvrirAccueil() { accueil = true; accueilAt = Time.unscaledTime; idle = 0f; ToyCinematiqueIntro.Finie = () => { accueilAt = Time.unscaledTime; shown = Time.unscaledTime; }; ToyCinematiqueIntro.Jouer(); }   // la cinématique d'accroche d'abord

    void Begin()
    {
        started = true;
        bool demo = demoNext; demoNext = false;
        ToyDemo.Active = demo;
        if (demo) { SkipTitle = false; bool direct = demoDirect; demoDirect = false; Go(direct ? Screen.Jeu : Screen.Persos); }   // tuto : on choisit son jouet (sauf « refaire le tuto »)
        else if (SkipTitle)
        {
            SkipTitle = false;
            var pm = ToyPartyManager.Instance;
            if (pm && RelanceJoueurs > 1) { pm.EnsurePlayer2(); pm.ClearBanner(); pm.mode = RelanceMode == ToyPartyManager.Mode.Solo ? ToyPartyManager.Mode.Coop : RelanceMode; }
            else if (pm) pm.mode = RelanceMode;
            Go(Screen.Jeu); ToyIntroPartie.Lancer();
        }
        else Go(Screen.Titre);
    }

    void OnDestroy() { if (instance == this) { instance = null; Proto25DPlayer.Frozen = false; Time.timeScale = 1f; } }

    void Go(Screen s)
    {
        Current = s; shown = Time.unscaledTime; idle = 0; modeMenu = false;
        Proto25DPlayer.Frozen = s != Screen.Jeu;
        Time.timeScale = s == Screen.Pause ? 0f : 1f;
        ToyPhones.ShowQr = false;                                          // titre : carte « manette téléphone » ; choix du jouet : case vide de J2
        if (s == Screen.Persos || s == Screen.Titre) { ready[0] = ready[1] = false; }
        if (s == Screen.Titre && accueilDemande) { accueilDemande = false; OuvrirAccueil(); }
        if (s != Screen.Titre) accueil = false;
        if (s == Screen.Titre) { var pm = ToyPartyManager.Instance; lobbyMode = !PlayerOf(1) ? 0 : pm && pm.mode == ToyPartyManager.Mode.OutVersus ? 2 : 1; }
        if (s == Screen.Scores || s == Screen.Fin || s == Screen.Titre) StartCoroutine(Fetch());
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
    int StepXAny() { int a = stepX(0), b = stepX(1); return a != 0 ? a : b; }
    int StepYAny() { int a = stepY(0), b = stepY(1); return a != 0 ? a : b; }
    bool AnyInput() => Input.anyKey || mouseMoved || Proto25DAutopilot.Active || Mathf.Abs(PX(0)) > .2f || Mathf.Abs(PY(0)) > .2f || Mathf.Abs(PX(1)) > .2f || Mathf.Abs(PY(1)) > .2f;

    void Update()
    {
        if (!instance) instance = this;                                     // référence statique perdue (rechargement) : on la reprend
        if (!started) { if (Proto25DPlayer.All.Count == 0) return; Begin(); }
        // bouton blanc : retour au menu de la borne
        if (Input.GetKeyDown(KeyCode.Escape)) { QuitToBorne(); return; }
        ReadMouse();
        Lobby();
        Podium();                                                           // victoire : podium à l'arrivée (ToyScreensPodium.cs)
        // pendant ce qu'on regarde sans jouer (survol de la map, cinématiques, écrans de défaite), l'inactivité ne compte pas
        bool spectacle = ToyIntroPartie.EnCours || ToyBoss.CinematicPlaying || ToyRoomTransition.Playing || ToyEcransDefaite.Actif || ToyCineVideo.EnCours || ToyFinPartie.Visible;
        idle = AnyInput() || spectacle ? 0f : idle + Time.unscaledDeltaTime;
        if (idle > inactivite && Current != Screen.Titre) { QuitToBorne(); return; }
        if (idle > inactivite && Current == Screen.Titre && !accueil && !modeMenu) OuvrirAccueil();   // lobby abandonné : retour à l'accueil (cinématique comprise)
        if (Time.unscaledTime - shown < .25f) { Remember(); return; }      // pas de double appui au changement d'écran

        switch (Current)
        {
            case Screen.Titre:
                if (accueil && ToyCinematiqueIntro.EnCours) { if (Ok(0) || Ok(1) || StartDown() || Input.GetMouseButtonDown(0)) ToyCinematiqueIntro.Passer(); }
                else if (accueil) { if (Ok(0) || Ok(1) || StartDown() || Clicked(700)) FermerAccueil(); }
                else UpdateLobby();
                break;
            case Screen.Persos:
                for (int i = 0; i < 2; i++)
                {
                    var p = PlayerOf(i); if (!p) continue;
                    int dx = stepX(i);
                    if (Clicked(300 + i * 20)) dx = -1; if (Clicked(301 + i * 20)) dx = 1;
                    if (dx != 0 && !ready[i]) { var sk = Skin(p); sk.Next(dx); }
                    for (int j = 0; j < ToySkin.Count; j++) if (Clicked(303 + i * 20 + j) && !ready[i] && !ToySkin.Locked(j)) { var sk = Skin(p); sk.Apply(j); sk.Save(); }
                    if (Ok(i) || (Clicked(302 + i * 20) && !ready[i])) ready[i] = true;
                    else if (Clicked(302 + i * 20) && ready[i]) ready[i] = false;
                    if (i == 0 && Clicked(390)) { ToyDemo.Active = false; Go(Screen.Titre); return; }
                    if (Back(i)) { if (ready[i]) ready[i] = false; else if (i == 0) { ToyDemo.Active = false; Go(Screen.Titre); return; } }
                }
                bool all = true; foreach (var p in Proto25DPlayer.All) if (p.playerIndex < 2 && !ready[p.playerIndex]) all = false;
                if (all) { Go(Screen.Jeu); ToyPartyManager.Notify("C'EST PARTI !"); }
                break;
            case Screen.Jeu:
                if (ToyEcransDefaite.Actif || ToyFinChapitre.Visible || ToyCineVideo.EnCours || ToyFinPartie.Visible) break;   // game over ou bilan du chapitre : ils lisent les boutons eux-mêmes
                if (StartDown()) { Go(Screen.Pause); sel = 0; break; }
                CheckEnd();
                break;
            case Screen.Pause:
                for (int i = 0; i < 3; i++) if (Hover(200 + i)) sel = i;
                sel = (sel - StepYAny() + 3) % 3;
                if (Ok(0) || Ok(1) || Clicked(200 + sel))                    // Entrée valide le choix (avant, elle reprenait toujours la partie)
                {
                    if (sel == 0) Go(Screen.Jeu);
                    else if (sel == 1) Reload(false);
                    else { Time.timeScale = 1f; Reload(true); }
                }
                else if (StartDown() || Back(0)) Go(Screen.Jeu);
                break;
            case Screen.Fin:
                if (Ok(0) || Ok(1) || StartDown() || click) FinNext();
                break;
            case Screen.Nom:
                if (sending) break;
                for (int i = 0; i < 3; i++) if (Clicked(500 + i)) nameCur = i;
                int dyN = StepYAny(); if (Clicked(510)) dyN = 1; if (Clicked(511)) dyN = -1;
                nameIdx[nameCur] = (nameIdx[nameCur] + dyN + Chars.Length) % Chars.Length;
                if (Clicked(520)) { StartCoroutine(Send()); break; }
                int sx = StepXAny();
                if (sx > 0 || Ok(0) || Ok(1))
                {
                    if (nameCur < 2) nameCur++;
                    else if (Ok(0) || Ok(1)) StartCoroutine(Send());
                }
                if (sx < 0 || Back(0)) nameCur = Mathf.Max(0, nameCur - 1);
                break;
            case Screen.Scores:
                if (Ok(0) || Ok(1) || Back(0) || StartDown() || click) ScoresNext();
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
        if (accueil && Current == Screen.Titre && ToyCinematiqueIntro.EnCours) { ToyCinematiqueIntro.Passer(); return; }
        if (accueil && Current == Screen.Titre) { FermerAccueil(); if (c == "ready" || c == "go") return; }   // une touche du téléphone ouvre le lobby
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
                if (Current == Screen.Titre)                                   // lobby : le téléphone se dit prêt ; tous prêts = départ
                {
                    if (i == 1 && !PlayerOf(1)) { if (lobbyMode == 3) break; SetMode(1); }
                    if (i < 2) ready[i] = true;
                    bool tous = true; foreach (var pl in Proto25DPlayer.All) if (pl && pl.playerIndex < 2 && !ready[pl.playerIndex]) tous = false;
                    if (tous) PlayFromLobby();
                    break;
                }
                if (Current == Screen.Persos && i < 2) ready[i] = true;
                break;
            case "go":     // « touche pour partir » : on lance sans attendre les retardataires
                if (Current == Screen.Persos && ready[i]) { ready[0] = ready[1] = true; }
                if (Current == Screen.Titre) PlayFromLobby();
                break;
            case "pause": if (Current == Screen.Jeu && !ToyCineVideo.EnCours && !ToyFinPartie.Visible) { Go(Screen.Pause); sel = 0; } break;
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

    // ------------------------------------------------------------------ souris
    // Chaque écran déclare ses zones cliquables pendant le dessin (Hot) ; Update s'en sert à l'image suivante.
    readonly List<KeyValuePair<Rect, int>> hot = new List<KeyValuePair<Rect, int>>(), hotNext = new List<KeyValuePair<Rect, int>>();
    Vector3 lastMouse; bool mouseMoved, click; float mouseAt = -99f; int over = -1;
    void Hot(Rect r, int id) { if (Event.current.type == EventType.Repaint) hotNext.Add(new KeyValuePair<Rect, int>(r, id)); }
    void ReadMouse()
    {
        var mp = Input.mousePosition; mouseMoved = (mp - lastMouse).sqrMagnitude > 4f; lastMouse = mp;
        click = Input.GetMouseButtonDown(0);
        if (mouseMoved || click) mouseAt = Time.unscaledTime;
        float k = UnityEngine.Screen.height / 1080f; var v = new Vector2(mp.x / k, (UnityEngine.Screen.height - mp.y) / k);
        over = -1; for (int i = hot.Count - 1; i >= 0; i--) if (hot[i].Key.Contains(v)) { over = hot[i].Value; break; }
        bool menu = Current != Screen.Jeu;
        Cursor.visible = menu && Time.unscaledTime - mouseAt < 4f;        // sur la borne (sans souris) le curseur reste caché
        if (!menu || Time.unscaledTime - mouseAt > 4f) over = -1;
    }
    bool Hover(int id) => over == id && (mouseMoved || click);
    bool Clicked(int id) => click && over == id;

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
        if (ToyDemo.Active || ToyBoss.CinematicPlaying || ToyRoomTransition.Playing || ToyFinPartie.Visible) return;
        float lead = float.MinValue; foreach (var p in Proto25DPlayer.All) lead = Mathf.Max(lead, -p.transform.position.x);
        float fin = GameObject.Find("Map_JD_Jardin") ? xArrivee : 59.3f;   // sans le jardin, la sortie est au bout du salon
        bool arrived = lead >= fin, dawn = ToyHud.Remaining <= 0f;
        if (ToyChapitre2.Present) { arrived = ToyChapitre2.Termine; if (ToyChapitre2.Instance.DansLaRue) dawn = false; }   // chapitre 2 : la partie finit à la sortie des égouts
        if (!arrived && !dawn) return;
        won = arrived; remaining = ToyHud.Remaining;
        keys = 0; foreach (var k in ToyKey.Count.Values) keys += k.got;
        score = Mathf.RoundToInt(remaining) * 10 + keys * 250 + (won ? 1000 : 0);
        if (ToyChapitre2.Present) score += ToyFinChapitre.SecondesChap1 * 10;   // 31/12/2026 : le temps gardé au chapitre 1 compte aussi
        if (won && ToyChapitre2.Present)
        {   // épilogue (déjà vu après la vidéo du Rat King, ou joué ici), écran de fin du jeu, puis le podium (02/01/2027)
            int sec = Mathf.RoundToInt(remaining) + ToyFinChapitre.SecondesChap1;
            System.Action ecran = () => ToyFinPartie.Ouvrir(score, sec, () => Go(Screen.Fin));
            if (ToyChapitre2.Instance.epilogueVu) ecran(); else ToyCineVideo.Jouer("cine10", ecran);
            return;
        }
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
    // accès pour le tutoriel (ToyDemo) : valider, axes des deux joueurs, refaire le tuto, lancer la vraie partie
    public static bool Retour() => instance && (instance.Back(0) || instance.Back(1));
    /// Fin de partie tout de suite (après la vidéo de fin), sans repasser par le jeu.
    public static void VerifierFin() { if (instance && Current == Screen.Jeu) instance.CheckEnd(); }
    public static bool Confirm() => instance && (instance.Ok(0) || instance.Ok(1));
    public static float AxisX(int i) => instance ? instance.PX(i) : 0f;
    public static float AxisY(int i) => instance ? instance.PY(i) : 0f;
    public static void TutoAgain() { if (!instance) return; demoNext = true; demoDirect = true; instance.Reload(false); }
    /// Fin du tuto, « C'EST PARTI ! » : la vraie partie commence là où le tuto s'arrête (porte de la chambre, vers le couloir),
    /// sans recharger la scène. Le chrono n'a pas tourné pendant le tuto : il part de son plein temps.
    public static void PlayAfterTuto()
    {
        if (!instance) return;
        ToyDemo.Active = false;
        var pm = ToyPartyManager.Instance; if (pm && pm.mode == ToyPartyManager.Mode.OutVersus) pm.mode = ToyPartyManager.Mode.Solo;
        instance.Go(Screen.Jeu);
        ToyPartyManager.Notify("C'EST PARTI !");
    }
    void Reload(bool toTitle)
    {
        ToyIntroPartie.Charger();                                          // écran de chargement pendant le rechargement
        SkipTitle = !toTitle; if (!toTitle) MemoriserJoueurs(); ToyRoomTransition.ResetSeen(); ToyBoss.ResetIntros();   // nouvelle partie : passages et apparitions des boss se rejouent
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
        if (Current == Screen.Titre) { if (!accueil) OuvrirAccueil(); return; }
        accueilDemande = true;
        Reload(true);
#endif
    }

    // ------------------------------------------------------------------ dessin (style ToyHud)
    GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        string k = size + "|" + c + "|" + a;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = a, wordWrap = false, clipping = TextClipping.Overflow }; s.normal.textColor = s.hover.textColor = c; styles[k] = s; }
        return s;
    }
    static void Box(Rect r, Color fill, float radius, Color edge, float bw = 3f)
    {
        fill *= GUI.color; edge *= GUI.color;                               // DrawTexture avec couleur ignore GUI.color : on applique les fondus ici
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
        var m = GUI.matrix; Rot(angle, r.center);
        Box(new Rect(r.x + 4, r.y + 7, r.width, r.height), new Color(0, 0, 0, .4f), r.height / 2, Color.clear, 0);
        Box(r, fill, r.height / 2, Color.white, 6);
        Outlined(r, s, size, Color.white);
        GUI.matrix = m;
    }
    /// Autocollant avec la police Bungee (écran de fin).
    void StickerF(Rect r, string s, int size, Color fill, float angle)
    {
        var m = GUI.matrix; Rot(angle, r.center);
        Box(new Rect(r.x + 4, r.y + 7, r.width, r.height), new Color(0, 0, 0, .4f), r.height / 2, Color.clear, 0);
        Box(r, fill, r.height / 2, Color.white, 6);
        OutF(new Rect(r.x, r.y + 2, r.width, r.height), s, fBungee, size, Color.white, 3f);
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
    void Hint(float W, string s) { var r = new Rect(W / 2 - 560, 1080 - 76, 1120, 50); Box(r, Glass, 25, GlassEdge, 2); if (fMono) Mono(r, s, 20, Muted); else Txt(r, s, 21, Lilac); }

    void OnGUI()
    {
        if (!started) return;
        float k = UnityEngine.Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = UnityEngine.Screen.width / k;
        if (Current == Screen.Jeu) { LoadKit(); DrawBullesEmote(Time.unscaledTime, k); GUI.matrix = m0; return; }   // nom de l'emote en cours
        GUI.depth = -10;
        float t = Time.unscaledTime;
        if (Event.current.type == EventType.Repaint) hotNext.Clear();
        LoadKit();
        switch (Current)
        {
            case Screen.Titre:
                if (accueil) { if (!ToyCinematiqueIntro.EnCours) DrawAccueil(W, t, 1f); }
                else { DrawLobby(W, t); float f = (t - accueilFin) / .3f; if (f < 1f) DrawAccueil(W, t, 1f - Ease(f)); }   // l'accueil s'efface, le lobby arrive
                break;
            case Screen.Persos: DrawPersos(W, t); break;
            case Screen.Pause: DrawPause(W, t); break;
            case Screen.Fin: DrawFin(W, t); break;
            case Screen.Nom: DrawNom(W, t); break;
            case Screen.Scores: DrawScores(W, t); break;
        }
        if (Event.current.type == EventType.Repaint) { hot.Clear(); hot.AddRange(hotNext); }
        GUI.matrix = m0;
    }

    // ------------------------------------------------------------------ kit graphique de la manette téléphone (index.html de Mathis)
    static readonly Color Ink = C("#14101f"), Cream = C("#fff8ec"), Muted = C("#b9b3d0"), BrownInk = C("#4a2600"),
        Glass = new Color(.08f, .06f, .18f, .62f), GlassHi = new Color(.16f, .13f, .32f, .78f), GlassEdge = new Color(1, 1, 1, .22f);
    static Font fBungee, fMono, fArchivo, fMarker;
    static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
    static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
    static void LoadKit()
    {
        if (fBungee) return;
        fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold");
        fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); fMarker = Resources.Load<Font>("UI/Polices/PermanentMarker");
    }
    static Texture2D Img(string path) { if (!tex.TryGetValue(path, out var t) || !t) { t = Resources.Load<Texture2D>(path); tex[path] = t; } return t; }
    static Texture2D Grad(Color top, Color bottom)
    {
        string k = "g" + top + bottom;
        if (!tex.TryGetValue(k, out var t) || !t)
        {
            t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
            t.Apply(); tex[k] = t;
        }
        return t;
    }
    static void GBox(Rect r, Color top, Color bottom, float radius, Color edge, float bw = 0f)
    {
        var R = new Vector4(radius, radius, radius, radius); edge *= GUI.color;
        GUI.DrawTexture(r, Grad(top, bottom), ScaleMode.StretchToFill, true, 0, GUI.color, Vector4.zero, R);
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), R);
    }
    static void Shadow(Rect r, float radius, float dy = 10f, float a = .45f) => Box(new Rect(r.x + 2, r.y + dy, r.width, r.height), new Color(0, 0, 0, a), radius, Color.clear, 0);
    // rotation / échelle autour d'un point en coordonnées 1920×1080 (GUIUtility.*AroundPivot attend des pixels d'écran)
    static void Rot(float deg, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.Translate(-(Vector3)p);
    static void Sca(Vector2 k, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(k.x, k.y, 1)) * Matrix4x4.Translate(-(Vector3)p);

    GUIStyle StF(Font f, int size, Color c, TextAnchor a, bool wrap = false)
    {
        string k = (f ? f.name : "-") + "|" + size + "|" + c + "|" + a + "|" + wrap;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (!f) s.fontStyle = FontStyle.Bold;
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c;   // sinon le survol de la souris éclaircit le texte
            styles[k] = s;
        }
        return s;
    }
    void TF(Rect r, string s, Font f, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool shadow = false, bool wrap = false)
    {
        if (shadow) GUI.Label(new Rect(r.x, r.y + 3, r.width, r.height), s, StF(f, size, new Color(Ink.r, Ink.g, Ink.b, .45f), a, wrap));
        GUI.Label(r, s, StF(f, size, c, a, wrap));
    }
    void Mono(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter) => TF(r, s, fMono, size, c, a);
    void OutF(Rect r, string s, Font f, int size, Color c, float w = 4f, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var st = StF(f, size, Ink, a);
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * w, r.y + Mathf.Sin(an) * w, r.width, r.height), s, st); }
        GUI.Label(new Rect(r.x, r.y + w * .9f, r.width, r.height), s, st);
        GUI.Label(r, s, StF(f, size, c, a));
    }

    /// Bouton de menu façon manette : pilule dégradée quand il est choisi, verre sombre sinon (pastille de couleur à gauche).
    void MenuButton(Rect b, string title, string sub, bool on, int grad, string tag, float t, int hotId)
    {
        Hot(b, hotId);
        bool hov = over == hotId && !on;
        Color top = C(MenuGrad[grad, 0]), bot = C(MenuGrad[grad, 1]);
        float rad = b.height / 2;
        var m = GUI.matrix; Sca(Vector2.one * (on ? 1f + .018f * Mathf.Sin(t * 5f) : 1f), b.center);
        if (on)
        {
            Box(new Rect(b.x - 9, b.y - 9, b.width + 18, b.height + 18), new Color(1, 1, 1, .16f), rad + 9, new Color(1, 1, 1, .9f), 3);
            Shadow(b, rad, 9, .55f);
            GBox(b, top, bot, rad, Ink, 5);
            Box(new Rect(b.x + rad * .6f, b.y + 9, b.width - rad * 1.2f, b.height * .24f), new Color(1, 1, 1, .3f), b.height * .12f, Color.clear, 0);
        }
        else
        {
            Shadow(b, rad, 6, .3f);
            Box(b, hov ? GlassHi : Glass, rad, hov ? new Color(1, 1, 1, .55f) : GlassEdge, 2);
        }
        Color txt = on && MenuDarkText[grad] ? BrownInk : Cream;
        float x = b.x + 40;
        if (tag != null)
        {
            float d = b.height - 40; var c = new Rect(b.x + 20, b.center.y - d / 2, d, d);
            if (on) { Box(c, Ink, d / 2, Color.clear, 0); TF(c, tag, fBungee, tag.Length > 2 ? 22 : 28, top); }
            else { GBox(c, top, bot, d / 2, Ink, 3); TF(c, tag, fBungee, tag.Length > 2 ? 22 : 28, MenuDarkText[grad] ? BrownInk : Cream); }
            x = c.xMax + 24;
        }
        float w = b.xMax - x - (on ? 90 : 40);
        if (sub != null)
        {
            TF(new Rect(x, b.y + b.height * .14f, w, b.height * .42f), title, fBungee, on ? 38 : 32, on ? txt : Cream, TextAnchor.MiddleLeft, on && !MenuDarkText[grad]);
            TF(new Rect(x, b.y + b.height * .56f, w, b.height * .3f), sub, fArchivo, 21, on ? new Color(txt.r, txt.g, txt.b, .85f) : Muted, TextAnchor.MiddleLeft);
        }
        else if (tag != null) TF(new Rect(x, b.y, w, b.height), title, fBungee, on ? 38 : 32, on ? txt : Cream, TextAnchor.MiddleLeft, on && !MenuDarkText[grad]);
        else TF(b, title, fBungee, on ? 40 : 32, on ? txt : Cream, TextAnchor.MiddleCenter, on && !MenuDarkText[grad]);
        if (on && (tag != null || sub != null)) TF(new Rect(b.xMax - 84 + 6 * Mathf.Sin(t * 7f), b.y - 4, 60, b.height), "›", fBungee, 72, txt);
        GUI.matrix = m;
    }

    void BackButton(Rect r, float t)
    {
        Hot(r, 390); bool hov = over == 390;
        Shadow(r, r.height / 2, 6, .3f);
        Box(r, hov ? GlassHi : Glass, r.height / 2, hov ? new Color(1, 1, 1, .55f) : GlassEdge, 2);
        TF(new Rect(r.x + 18, r.y, 40, r.height), "◀", null, 24, Cream);
        TF(new Rect(r.x + 54, r.y, r.width - 66, r.height), "RETOUR", fBungee, 24, Cream);
    }

    /// Barre d'aide du bas : touches en capuchons crème (comme les boutons de la manette) + ce qu'elles font.
    void Keys(float W, string[] kv)
    {
        float h = 50, gap = 30, total = 40;
        var ws = new float[kv.Length];
        for (int i = 0; i < kv.Length; i++)
        {
            bool key = i % 2 == 0; Font f = key ? (IsAscii(kv[i]) ? fMono : null) : fArchivo;
            ws[i] = StF(f, key ? 18 : 20, Color.white, TextAnchor.MiddleLeft).CalcSize(new GUIContent(kv[i])).x + (key ? 26 : 0);
            total += ws[i] + (key ? 10 : (i < kv.Length - 1 ? gap : 0));
        }
        var r = new Rect(W / 2 - total / 2, 1080 - 78, total, h);
        Box(r, Glass, h / 2, GlassEdge, 2);
        float x = r.x + 20;
        for (int i = 0; i < kv.Length; i++)
        {
            bool key = i % 2 == 0;
            if (key)
            {
                var k = new Rect(x, r.y + 9, ws[i], h - 18);
                Box(new Rect(k.x, k.y + 3, k.width, k.height), new Color(0, 0, 0, .45f), 9, Color.clear, 0);
                GBox(k, Color.white, C("#e8dfd2"), 9, Ink, 2);
                TF(k, kv[i], IsAscii(kv[i]) ? fMono : null, 18, Ink);
                x += ws[i] + 10;
            }
            else { TF(new Rect(x, r.y, ws[i], h), kv[i], fArchivo, 20, Muted, TextAnchor.MiddleLeft); x += ws[i] + gap; }
        }
    }
    static bool IsAscii(string s) { foreach (char c in s) if (c > 127) return false; return true; }

    void Portrait(Rect r, string id, Color ring)
    {
        Box(r, new Color(.14f, .12f, .26f), r.width / 2, ring, 5);
        var img = Img("UI/Tuto/tete-" + id);
        if (img) GUI.DrawTexture(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), img, ScaleMode.ScaleToFit);
    }

    // ------------------------------------------------------------------ écran titre
    // ------------------------------------------------------------------ lobby (choix du jouet, façon Fortnite, 17/12/2026)
    // Les vrais jouets de la chambre posent sur un socle lumineux à leur couleur, tournés vers la caméra, qui les cadre de près.
    // Autour d'eux : étiquette de nom, flèches, rangée des persos ; en bas à droite le gros bouton PRÊT.

    // Lobby dans le SALON, façon Fortnite (17/12/2026) : c'est aussi l'écran titre. Les jouets sont posés sur des socles
    // lumineux devant le canapé (J1 au centre, J2 à sa gauche), Ginger se promène derrière eux. Une place libre garde
    // son socle vide, avec le QR au-dessus. Au départ, les jouets reviennent à leur point de départ dans la chambre.
    public static bool InLobby;
    [Tooltip("Lobby : place du J1 dans le salon (X et Y Blender, hauteur du sol)")]
    public Vector3 lobbySalon = new Vector3(48.55f, 0.55f, -2.60f);
    [Tooltip("Lobby : écart entre les deux socles (m)")] public float lobbyEcart = .24f;
    readonly bool[] lobbyMoved = new bool[2]; bool lobbyCam;
    readonly GameObject[] socles = new GameObject[2]; readonly Material[] socleGlow = new Material[2];
    const float SocleH = .03f;
    GameObject cat; Animator catAnim; float catDir = 1f, catPause, catX = 47.8f; string catClip;
    int lobbyMode; bool phone2Was;
    bool modeMenu; int modeSel; float modeMenuAt;                       // menu déroulant du mode de jeu (clic sur la carte MODE DE JEU)
    static readonly int[] ModeOrdre = { 0, 1, 2, 3 };                     // SOLO, COOP, OUT! VERSUS, TUTORIEL
    static readonly string[] ModeImage = { "UI/Chargement/chargement_salon", "UI/Chargement/chargement_escalier", "UI/Chargement/chargement_aspirateur", "UI/Chargement/chargement_chambre" };
    static readonly string[] ModeJoueurs = { "1 JOUEUR", "2 JOUEURS", "2 JOUEURS", "1 JOUEUR" };
    static readonly string[] ModeDescription = {
        "Toi seul contre la nuit. Fuis le carton des dons et traverse les six pièces de la maison avant l'aube : ramasse les clés, échappe à Ginger et à Aspiro. Si tu traînes, le fil de remontage te ramène… et te coûte un cœur.",
        "Deux jouets, un seul fil de remontage. Avancez ensemble : celui qui traîne est ramené auprès de l'autre. Entraidez-vous pour les clés et les boss, et sortez de la maison avant l'aube.",
        "La course à deux façon OUT! : la caméra suit le premier jouet. Sors du cadre et c'est OUT ! Le dernier jouet encore à l'écran gagne la manche.",
        "Apprends les gestes dans la chambre : courir, sauter, glisser, grimper, grappin… Sept étapes validées par le geste, puis tu pars directement dans le couloir." };
    static readonly string[] ModeInfos = { "6 PIÈCES · 5:00 AVANT L'AUBE · 3 CŒURS", "6 PIÈCES · COOPÉRATION · FIL PARTAGÉ", "ÉLIMINATION · CAMÉRA SUR LE LEADER", "7 ÉTAPES · ENVIRON 2 MIN" };
    bool ModeBloque(int m) => PlayerOf(1) && (m == 0 || m == 3);            // à deux : pas de mode solo
    static readonly string[] HeadIds = { "clic", "kwak", "cosmo", "banane" };

    Vector3 SlotPos(int i, Proto25DPlayer refP)
    {
        Vector3 spot = new Vector3(-lobbySalon.x, lobbySalon.z, -lobbySalon.y);
        Vector3 R = refP ? refP.right : Vector3.left;
        return spot - R * (i == 0 ? 0f : lobbyEcart);                     // J2 à gauche du J1 : la droite reste au mode et à JOUER
    }

    void Lobby()
    {
        bool on = (Current == Screen.Titre || Current == Screen.Persos) && started;
        InLobby = on;
        var a = PlayerOf(0);
        for (int i = 0; i < 2; i++)
        {
            var p = PlayerOf(i);
            if (!p) lobbyMoved[i] = false;
            else if (on)
            {
                if (!lobbyMoved[i])
                {
                    lobbyMoved[i] = true; var rb = p.GetComponent<Rigidbody>();
                    if (rb) { if (!rb.isKinematic) rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }   // pas de collisions hors du couloir de jeu : on le tient
                }
                Vector3 q = SlotPos(i, a) + Vector3.up * SocleH;
                if ((p.transform.position - q).sqrMagnitude > 1e-6f) p.TeleportTo(q, false);
            }
            else if (lobbyMoved[i])
            {
                lobbyMoved[i] = false; var rb = p.GetComponent<Rigidbody>(); if (rb) rb.isKinematic = false;
                p.TeleportTo(p.spawn, true); ToyCameraBlender34.Warped();
            }
            if (p) p.lobbyYaw = on ? 110f + 8f * Mathf.Sin(Time.unscaledTime * .8f + i) : float.NaN;   // face caméra, léger balancement

            if (on && a)
            {
                if (!socles[i]) socles[i] = MakeSocle(i);
                socles[i].transform.position = SlotPos(i, a);
                Color col = p ? PlayerCol[i] : new Color(.78f, .74f, 1f);
                float k = p ? (ready[i] ? 1.6f : 1f) : lobbyMode == 3 ? .03f : .12f + .08f * Mathf.Sin(Time.unscaledTime * 2.5f);
                if (socleGlow[i]) { socleGlow[i].SetColor("_BaseColor", col); socleGlow[i].SetColor("_EmissionColor", col * k); }
            }
            else if (socles[i]) { Destroy(socles[i]); socles[i] = null; }
        }
        if (on) Cat(); else if (cat) { Destroy(cat); cat = null; }

        if (on && a)
        {
            Vector3 D = a.depth, c = SlotPos(0, a) - a.right * (lobbyEcart * .2f);
            Vector3 focus = c + Vector3.up * .11f + D * .3f;
            Vector3 pos = c + Vector3.up * .2f - D * .82f;
            ToyCameraBlender34.CinePos = pos; ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus - pos, Vector3.up);
            ToyCameraBlender34.CineFov = 34f; ToyCameraBlender34.CineWeight = 1f;   // coupe franche (entrée et sortie)
            lobbyCam = true;
        }
        else if (lobbyCam) { lobbyCam = false; ToyCameraBlender34.CineWeight = 0f; }
    }

    // Socle façon Fortnite : base sombre, liseré et disque lumineux à la couleur du joueur
    GameObject MakeSocle(int i)
    {
        var root = new GameObject("Lobby_Socle_J" + (i + 1));
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        Material M(Color c, float metal, float smooth, bool glow)
        {
            var m = new Material(sh); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); }
            return m;
        }
        void Part(string n, float r, float h, float y, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localScale = new Vector3(r * 2f, h / 2f, r * 2f); g.transform.localPosition = new Vector3(0, y + h / 2f, 0);
            var rd = g.GetComponent<Renderer>(); rd.sharedMaterial = m; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var dark = M(C("#2a2346"), .55f, .75f, false); var top = M(C("#3a3160"), .4f, .85f, false);
        var glow = M(Color.white, 0f, .9f, true); socleGlow[i] = glow;
        Part("Base", .1f, .012f, 0f, dark);
        Part("Liseré", .094f, .005f, .012f, glow);
        Part("Plateau", .088f, .011f, .017f, top);
        Part("Disque", .07f, .003f, .027f, glow);
        return root;
    }

    // Ginger en fond : marche derrière les jouets, s'arrête (toilette, regarde autour), repart dans l'autre sens
    void Cat()
    {
        if (!cat)
        {
            ToyBoss src = null; foreach (var bo in ToyBoss.All) if (bo && bo.kind == ToyBoss.Kind.Chat && bo.anim) src = bo;
            if (!src) return;
            var o = src.anim.gameObject; cat = Instantiate(o); cat.name = "Lobby_Ginger"; cat.SetActive(true);
            cat.transform.localScale = o.transform.lossyScale;
            foreach (var c in cat.GetComponentsInChildren<Collider>()) Destroy(c);
            catAnim = cat.GetComponent<Animator>(); if (catAnim) { catAnim.applyRootMotion = false; catAnim.speed = 1f; }
            catClip = null; catPause = 0f;
        }
        float dt = Time.unscaledDeltaTime;
        if (catPause > 0f)
        {
            catPause -= dt; if (catPause <= 0f) catDir = -catDir;
        }
        else
        {
            catX += catDir * .22f * dt;
            if ((catDir > 0 && catX > lobbySalon.x + .85f) || (catDir < 0 && catX < lobbySalon.x - 1.0f)) { catPause = Random.Range(2.5f, 5f); CatPlay(Random.value < .5f ? "Groom" : "LookAround"); }
            else CatPlay("Walk");
        }
        cat.transform.position = new Vector3(-catX, lobbySalon.z, -(lobbySalon.y + .85f));
        var walk = new Vector3(-catDir, 0, 0);
        cat.transform.rotation = Quaternion.Slerp(cat.transform.rotation, Quaternion.LookRotation(catPause > 0f ? new Vector3(0, 0, 1) : walk) * Quaternion.Euler(0, catYaw, 0), 1 - Mathf.Exp(-6f * dt));
    }
    [Tooltip("Lobby : correction d'orientation du modèle de Ginger")] public float catYaw = 180f;   // le modèle de Ginger regarde vers -Z
    void CatPlay(string clip) { if (catClip == clip || !catAnim) return; catClip = clip; catAnim.CrossFadeInFixedTime(clip, .2f); }

    // ------------------------------------------------------------------ lobby : mode de jeu, départ
    void SetMode(int m)
    {
        var pm = ToyPartyManager.Instance; lobbyMode = m; if (!pm) return;
        if (m == 0 || m == 3)                                               // solo et tutoriel : pas de J2
        {
            var p2 = PlayerOf(1); if (p2) { Proto25DPlayer.All.Remove(p2); Destroy(p2.gameObject); }
            pm.mode = ToyPartyManager.Mode.Solo;
        }
        else
        {
            bool had = PlayerOf(1); pm.EnsurePlayer2(); if (!had) pm.ClearBanner();
            pm.mode = m == 1 ? ToyPartyManager.Mode.Coop : ToyPartyManager.Mode.OutVersus;
        }
    }

    void PlayFromLobby()
    {
        if (!started) return;                                                // jouets pas encore là : Begin() repasserait au lobby juste après le départ
        var pm = ToyPartyManager.Instance;
        if (PlayerOf(1) && (lobbyMode == 0 || lobbyMode == 3)) lobbyMode = 1;   // plusieurs joueurs : jamais de mode solo (SOLO, TUTO)
        if (lobbyMode == 3) { if (pm) pm.mode = ToyPartyManager.Mode.Solo; demoNext = true; demoDirect = true; Reload(false); return; }   // tuto avec le jouet choisi
        if (pm) pm.mode = lobbyMode == 0 ? ToyPartyManager.Mode.Solo : lobbyMode == 1 ? ToyPartyManager.Mode.Coop : ToyPartyManager.Mode.OutVersus;
        Go(Screen.Jeu); ToyIntroPartie.Lancer();                          // chargement, survol de la map (arrivée → départ), puis 3, 2, 1
    }

    void OuvrirMenuMode() { modeMenu = true; modeSel = lobbyMode; modeMenuAt = Time.unscaledTime; }

    // écran des modes ouvert (grille 2×2 façon Fortnite) : flèches / souris pour choisir, B1 ou VALIDER pour lancer ce mode, B2 ou RETOUR pour fermer
    void UpdateMenuMode()
    {
        int k = System.Array.IndexOf(ModeOrdre, modeSel); if (k < 0) k = 0;
        int dx = stepX(0) != 0 ? stepX(0) : stepX(1), dy = -StepYAny();
        if (dx != 0) k = (k % 2 == 0) == (dx > 0) ? k + (dx > 0 ? 1 : -1) : k;   // colonnes 0/1
        if (dy != 0) k = (k + 2 * (dy > 0 ? 1 : -1) + 4) % 4;                     // lignes
        modeSel = ModeOrdre[Mathf.Clamp(k, 0, ModeOrdre.Length - 1)];
        for (int i = 0; i < ModeOrdre.Length; i++)
        {
            int m = ModeOrdre[i];
            if (Hover(640 + m)) modeSel = m;
            if (Clicked(640 + m)) { if (modeSel == m && !ModeBloque(m)) { SetMode(m); modeMenu = false; return; } modeSel = m; }
        }
        if ((Ok(0) || Clicked(648)) && !ModeBloque(modeSel)) { SetMode(modeSel); modeMenu = false; return; }
        if (Back(0) || Clicked(647)) modeMenu = false;
    }

    void UpdateLobby()
    {
        if (modeMenu) { UpdateMenuMode(); return; }
        for (int i = 0; i < 2; i++)
        {
            var p = PlayerOf(i); if (!p) continue;
            int dx = stepX(i);
            if (Clicked(300 + i * 20)) dx = -1; if (Clicked(301 + i * 20)) dx = 1;
            if (dx != 0) { var sk = Skin(p); sk.Next(dx); }
            for (int j = 0; j < ToySkin.Count; j++) if (Clicked(303 + i * 20 + j) && !ToySkin.Locked(j)) { var sk = Skin(p); sk.Apply(j); sk.Save(); }
        }
        if (ToyChapitre2.Present && (Clicked(614) || Input.GetKeyDown(KeyCode.C))) ToyChapitre2.DepartAuChapitre2 = !ToyChapitre2.DepartAuChapitre2;   // chapitre 2 (29/12/2026)
        if (Clicked(612) || stepY(0) != 0) { OuvrirMenuMode(); return; }   // clic sur la carte ou ▲▼ : écran des modes
        // J2 rejoint : B1 du J2 (pavé 1), clic sur la place libre, ou un 2e téléphone qui se connecte
        bool ph2 = ToyPhones.Slots[1] != null && ToyPhones.Slots[1].Connected;
        if (!PlayerOf(1) && lobbyMode != 3 && (Ok(1) || Clicked(630) || (ph2 && !phone2Was))) SetMode(1);   // pas de J2 dans le tuto
        if (PlayerOf(1) && (lobbyMode == 0 || lobbyMode == 3)) lobbyMode = 1;   // un J2 est là (F2…) : l'écran affiche COOP, pas SOLO
        // J2 quitte le lobby : B2 de J2 (pavé 2), ou son téléphone se déconnecte → retour en solo
        if (PlayerOf(1) && (Back(1) || (phone2Was && !ph2))) { SetMode(0); ToyPartyManager.Notify("J2 A QUITTÉ — SOLO"); }
        phone2Was = ph2;
        if (Clicked(601) || Back(0)) { won = false; remaining = 1; Go(Screen.Scores); return; }
        if (Ok(0) || StartDown() || Clicked(620)) PlayFromLobby();
    }

    void DrawLobby(float W, float t)
    {
        float ox = (W - 1920) / 2, a = Ease((t - shown) * 2.2f);
        GUI.DrawTexture(new Rect(-10, 0, W + 20, 240), Grad(new Color(Ink.r, Ink.g, Ink.b, .85f), new Color(Ink.r, Ink.g, Ink.b, 0)));
        GUI.DrawTexture(new Rect(-10, 660, W + 20, 430), Grad(new Color(Ink.r, Ink.g, Ink.b, 0), new Color(Ink.r, Ink.g, Ink.b, .88f)));

        // ---- barre du haut : logo, onglets, manettes
        var logo = Img("UI/Menu/logo-out");
        if (logo) { float lh = 150, lw = lh * logo.width / logo.height; GUI.DrawTexture(new Rect(ox + 26, 6 - (1 - a) * 80, lw, lh), logo); }
        string[] tabs = { "JOUER", "SCORES" }; float tw = 220, gap = 12, tx = W / 2 - (tabs.Length * tw + (tabs.Length - 1) * gap) / 2;
        for (int k = 0; k < tabs.Length; k++)
        {
            var r = new Rect(tx + k * (tw + gap), 36 - (1 - a) * 80, tw, 58); bool hv = over == 600 + k;
            if (k == 0) { Shadow(r, 29, 6, .35f); GBox(r, C("#ffe27a"), C("#ffb21f"), 29, Ink, 4); TF(r, tabs[k], fBungee, 26, BrownInk); }
            else { Box(r, hv ? GlassHi : Glass, 29, hv ? Gold : GlassEdge, hv ? 3 : 2); TF(r, tabs[k], fBungee, 24, hv ? Cream : Muted); }
            Hot(r, 600 + k);
        }
        var cr = new Rect(ox + 1880 - 290, 36 - (1 - a) * 80, 290, 58); Box(cr, Glass, 29, GlassEdge, 2);
        int nPh = ToyPhones.Connected; bool online = OutPhones.Online;
        Box(new Rect(cr.x + 18, cr.y + 21, 16, 16), online ? (nPh > 0 ? Teal : Gold) : Red, 8, Color.clear, 0);
        Mono(new Rect(cr.x + 46, cr.y, cr.width - 60, cr.height), online ? "MANETTES " + nPh + "/2" : "MANETTES HORS LIGNE", 18, Cream, TextAnchor.MiddleLeft);

        // ---- panneau gauche : la nuit de Clic
        var lp = new Rect(ox + 36 - (1 - a) * 520, 190, 360, 380);
        Shadow(lp, 26, 8, .45f); Box(lp, new Color(.08f, .06f, .18f, .9f), 26, GlassEdge, 2);
        var hd = new Rect(lp.x, lp.y, lp.width, 74); GBox(hd, C("#c9b6ff"), C("#7a5be0"), 26, Color.clear);
        TF(new Rect(hd.x + 26, hd.y, hd.width - 52, hd.height), "LA NUIT DE CLIC", fBungee, 28, Cream, TextAnchor.MiddleLeft, true);
        Mono(new Rect(lp.x + 26, lp.y + 88, 300, 24), "MISSION", 17, Gold, TextAnchor.MiddleLeft);
        TF(new Rect(lp.x + 26, lp.y + 112, lp.width - 52, 84), "Fuis le carton des dons et traverse toute la maison avant l'aube.", fArchivo, 21, Cream, TextAnchor.UpperLeft, false, true);
        string top = "—";
        var hs = Anatidae.HighscoreManager.Highscores;
        if (Anatidae.HighscoreManager.HasFetchedHighscores && hs != null && hs.Count > 0) top = hs[0].name + "  " + hs[0].score.ToString("N0");
        string[,] rows = { { "PIÈCES", "6" }, { "AVANT L'AUBE", "5:00" }, { "RECORD", top } };
        for (int k = 0; k < 3; k++)
        {
            var rr = new Rect(lp.x + 20, lp.y + 212 + k * 54, lp.width - 40, 46); Box(rr, new Color(1, 1, 1, .05f), 23, GlassEdge, 1);
            Mono(new Rect(rr.x + 20, rr.y, 200, rr.height), rows[k, 0], 17, Muted, TextAnchor.MiddleLeft);
            TF(new Rect(rr.x + 150, rr.y, rr.width - 170, rr.height), rows[k, 1], fBungee, 22, k == 2 ? Gold : Cream, TextAnchor.MiddleRight);
        }

        // ---- autour des socles : étiquettes, rangées de persos, place libre avec QR
        var a0 = PlayerOf(0);
        for (int i = 0; i < 2; i++)
        {
            var p = PlayerOf(i); Vector3 sp = SlotPos(i, a0);
            if (!p)
            {
                if (!a0) continue;
                var over2 = Proj(sp + Vector3.up * .2f); if (!over2.HasValue) continue;
                if (lobbyMode == 3)
                {
                    var lk = new Rect(over2.Value.x - 120, over2.Value.y - 130, 240, 150);
                    Box(lk, new Color(.08f, .06f, .18f, .75f), 28, GlassEdge, 2);
                    TF(new Rect(lk.x, lk.y + 18, lk.width, 50), "TUTORIEL", fBungee, 26, Muted);
                    Mono(new Rect(lk.x + 10, lk.y + 72, lk.width - 20, 50), "EN SOLO UNIQUEMENT", 16, Gold);
                    continue;
                }
                bool qr = OutPhones.Online && OutPhones.Qr;
                var card = new Rect(over2.Value.x - 120, over2.Value.y - (qr ? 250 : 150) + 6 * Mathf.Sin(t * 2f), 240, qr ? 310 : 200);
                bool hv = over == 630;
                Shadow(card, 28, 8, .45f); Box(card, new Color(.08f, .06f, .18f, .9f), 28, hv ? Gold : GlassEdge, hv ? 4 : 2);
                if (qr)
                {
                    var q = new Rect(card.center.x - 90, card.y + 16, 180, 180); Box(q, Color.white, 16, Gold, 4);
                    GUI.DrawTexture(new Rect(q.x + 10, q.y + 10, q.width - 20, q.height - 20), OutPhones.Qr);
                    TF(new Rect(card.x, card.y + 204, card.width, 40), "+ J2", fBungee, 30, Cream);
                    Mono(new Rect(card.x, card.y + 248, card.width, 40), "SCANNE POUR JOUER", 16, Gold);
                }
                else
                {
                    TF(new Rect(card.x, card.y + 20, card.width, 80), "+", fBungee, 70, Muted);
                    TF(new Rect(card.x, card.y + 100, card.width, 40), "J2", fBungee, 30, Cream);
                    Mono(new Rect(card.x + 10, card.y + 140, card.width - 20, 40), "PAVÉ 1 OU CLIC", 16, Gold);
                }
                Hot(card, 630);
                continue;
            }
            var sk = Skin(p); string nom = sk.Nom;
            var head = Proj(p.transform.position + Vector3.up * (p.height + .03f));
            var foot = Proj(sp);
            if (!head.HasValue || !foot.HasValue) continue;
            // étiquette façon Fortnite : nom + état
            float tw2 = 110 + nom.Length * 24; var tag = new Rect(head.Value.x - tw2 / 2, head.Value.y - 96, tw2, 58);
            Shadow(tag, 29, 6, .4f); Box(tag, new Color(.08f, .06f, .18f, .9f), 29, PlayerCol[i], 4);
            var chip = new Rect(tag.x + 8, tag.y + 8, 56, 42); Box(chip, PlayerCol[i], 21, Ink, 3); TF(chip, "J" + (i + 1), fBungee, 22, Cream);
            TF(new Rect(chip.xMax + 10, tag.y, tag.width - 80, tag.height), nom.ToUpper(), fBungee, 28, Cream, TextAnchor.MiddleLeft, true);
            Mono(new Rect(tag.x, tag.yMax + 2, tag.width, 24), ready[i] ? "PRÊT ✓" : i == 0 ? "CHEF DE GROUPE" : "DANS LE GROUPE", 15, ready[i] ? Teal : Gold);
            // rangée des persos sous le socle, avec ◀ ▶
            int nb = ToySkin.Count; float hsz = 58, hg = 10, rx = foot.Value.x - (nb * hsz + (nb - 1) * hg) / 2, ry = foot.Value.y + 34;
            var row = new Rect(rx - 14, ry - 10, nb * hsz + (nb - 1) * hg + 28, hsz + 20); Box(row, Glass, (hsz + 20) / 2, GlassEdge, 2);
            for (int j = 0; j < nb; j++)
            {
                var hr = new Rect(rx + j * (hsz + hg), ry, hsz, hsz); bool cur = j == sk.index || (sk.index < 0 && ToySkin.List.persos[j].nom == "Cosmo");
                int id = 303 + i * 20 + j; bool hv = over == id;
                if (cur) Box(new Rect(hr.x - 5, hr.y - 5, hr.width + 10, hr.height + 10), Color.clear, (hsz + 10) / 2, Gold, 4);
                Portrait(hr, HeadIds[HeadOf(ToySkin.List.persos[j].nom)], cur ? PlayerCol[i] : hv ? Gold : Edge);
                if (ToySkin.Locked(j)) { Box(hr, new Color(.08f, .06f, .16f, .7f), hsz / 2, Color.clear, 0); Mono(hr, "BIENTÔT", 11, Gold); }
                Hot(hr, id);
            }
            for (int sd = 0; sd < 2; sd++)
            {
                int id = 300 + sd + i * 20; bool hv = over == id;
                var ar = new Rect(sd == 0 ? row.x - 62 : row.xMax + 8, row.y + (row.height - 54) / 2, 54, 54);
                Shadow(ar, 27, 5, .35f); Box(ar, hv ? GlassHi : Glass, 27, hv ? Gold : GlassEdge, hv ? 4 : 2);
                TF(ar, sd == 0 ? "◀" : "▶", null, 26, hv ? Cream : Gold);
                Hot(ar, id);
            }
        }

        // ---- bas droite : mode de jeu + JOUER
        float sx = (1 - a) * 640;
        var mc = new Rect(ox + 1880 - 560 + sx, 748, 560, 104);
        Shadow(mc, 26, 8, .45f); Box(mc, new Color(.08f, .06f, .18f, .92f), 26, over == 612 ? Gold : GlassEdge, 2);
        Mono(new Rect(mc.x + 24, mc.y - 30, 300, 26), "MODE DE JEU", 17, Gold, TextAnchor.MiddleLeft);
        if (PlayerOf(1)) Mono(new Rect(mc.xMax - 344, mc.y - 30, 320, 26), "À 2 : PAS DE SOLO · J2 B2 = QUITTER", 14, Muted, TextAnchor.MiddleRight);
        var mt = new Rect(mc.x + 24, mc.y + 22, 60, 60); GBox(mt, C(MenuGrad[lobbyMode, 0]), C(MenuGrad[lobbyMode, 1]), 30, Ink, 3);
        TF(mt, MenuTag[lobbyMode], fBungee, 20, MenuDarkText[lobbyMode] ? BrownInk : Cream);
        TF(new Rect(mt.xMax + 16, mc.y + 14, 300, 44), Menu[lobbyMode], fBungee, 28, Cream, TextAnchor.MiddleLeft, true);
        TF(new Rect(mt.xMax + 16, mc.y + 56, 320, 30), MenuSub[lobbyMode], fArchivo, 18, Muted, TextAnchor.MiddleLeft);
        Hot(mc, 612);
        if (ToyChapitre2.Present && lobbyMode != 3)
        {
            // chapitre de départ : 1 = la maison (puis la suite), 2 = directement dans la rue
            bool c2 = ToyChapitre2.DepartAuChapitre2; var cc = new Rect(mc.x, mc.y - 96, mc.width, 54); bool ch = over == 614;
            Box(cc, new Color(.08f, .06f, .18f, .92f), 22, ch ? Gold : GlassEdge, 2);
            TF(new Rect(cc.x + 20, cc.y, 150, cc.height), "CHAPITRE", fBungee, 18, Gold, TextAnchor.MiddleLeft);
            TF(new Rect(cc.x + 170, cc.y, cc.width - 230, cc.height), c2 ? "2 · LA DÉCHETTERIE" : "1 · LA MAISON", fBungee, 22, Cream, TextAnchor.MiddleLeft);
            Mono(new Rect(cc.xMax - 70, cc.y, 56, cc.height), "C", 16, Muted, TextAnchor.MiddleRight);
            Hot(cc, 614);
        }
        TF(new Rect(mc.xMax - 70, mc.y, 50, mc.height), "▼", null, 22, over == 612 ? Cream : Gold);   // la carte s'ouvre en menu
        var go = new Rect(mc.x, mc.yMax + 16, mc.width, 128); bool gh = over == 620;
        float pul = 1f + .025f * Mathf.Sin(t * 4f) + (gh ? .03f : 0f); var m0 = GUI.matrix; Sca(new Vector2(pul, pul), go.center);
        Shadow(go, 26, 10, .5f); GBox(go, C("#ffe27a"), C("#ffb21f"), 26, Ink, 5);
        GBox(new Rect(go.x + 12, go.y + 10, go.width - 24, 30), new Color(1, 1, 1, .45f), new Color(1, 1, 1, 0), 15, Color.clear);
        TF(new Rect(go.x, go.y + 6, go.width, 84), "JOUER", fBungee, 66, BrownInk);
        Mono(new Rect(go.x, go.y + 86, go.width, 28), lobbyMode == 3 ? "TUTO · 1 JOUEUR" : lobbyMode == 0 ? "1 JOUEUR" : PlayerOf(1) ? "2 JOUEURS" : "EN ATTENTE DE J2…", 16, BrownInk);
        GUI.matrix = m0; Hot(go, 620);

        if (modeMenu) { DrawMenuMode(mc, t); Keys(W, new[] { "◀▶▲▼", "choisir", "B1", "valider", "B2", "retour", "SOURIS", "cliquer" }); }
        else Keys(W, new[] { "◀▶", "jouet", "▲▼", "modes", "B1", "jouer", "B2", "scores", "SOURIS", "cliquer" });
    }

    // écran des modes façon Fortnite : vignettes illustrées à gauche, détail du mode à droite
    void DrawMenuMode(Rect mc, float t)
    {
        float W = UnityEngine.Screen.width / (UnityEngine.Screen.height / 1080f), ox = (W - 1920) / 2;
        float u = Mathf.Clamp01((Time.unscaledTime - modeMenuAt) / 0.25f), e = Ease(u);
        GUI.DrawTexture(new Rect(-10, -10, W + 20, 1100), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .12f, .94f * u), Vector4.zero, Vector4.zero);
        Hot(new Rect(-10, -10, W + 20, 1100), 646);                         // fond : capte la souris (rien dessous ne réagit)
        float sl = (1f - e) * 60f;
        TF(new Rect(ox + 80, 58 - sl, 900, 80), "CHOISIS TON MODE", fBungee, 58, Gold, TextAnchor.MiddleLeft);
        Mono(new Rect(ox + 84, 128 - sl, 900, 30), PlayerOf(1) ? "À 2 JOUEURS : SOLO ET TUTORIEL INDISPONIBLES (J2 : B2 POUR QUITTER)" : "UN SEUL JOUEUR : TOUS LES MODES · À 2, LE J2 REJOINT EN SCANNANT LE QR", 16, Muted, TextAnchor.MiddleLeft);

        // ---- grille 2×2
        float tw = 560, th = 330, gap = 26, gx = ox + 80, gy = 190;
        for (int i = 0; i < ModeOrdre.Length; i++)
        {
            int m = ModeOrdre[i]; bool off = ModeBloque(m), sel = m == modeSel, cur = m == lobbyMode, hv = over == 640 + m;
            float d = Ease((Time.unscaledTime - modeMenuAt - i * .05f) / .25f);
            var r = new Rect(gx + (i % 2) * (tw + gap), gy + (i / 2) * (th + gap) + (1f - d) * 50f, tw, th);
            var m0 = GUI.matrix; if (sel) Sca(new Vector2(1.03f, 1.03f), r.center);
            Shadow(r, 18, 10, .5f);
            var img = Img(ModeImage[m]);
            GUI.color = new Color(1, 1, 1, d);
            if (img) GUI.DrawTexture(r, img, ScaleMode.ScaleAndCrop, false, 0, off ? new Color(.35f, .33f, .45f, d) : new Color(1, 1, 1, d), 0, 18);
            else Box(r, Glass, 18, Color.clear, 0);
            GUI.DrawTexture(new Rect(r.x, r.y + r.height * .45f, r.width, r.height * .55f), Grad(new Color(.05f, .03f, .12f, 0), new Color(.05f, .03f, .12f, .92f)), ScaleMode.StretchToFill, true, 0, Color.white, 0, 18);
            GUI.color = Color.white;
            Box(r, Color.clear, 18, sel ? Gold : hv ? Cream : new Color(1, 1, 1, .25f), sel ? 5 : hv ? 3 : 2);
            // pastille du mode + nom + joueurs
            var tg = new Rect(r.x + 20, r.yMax - 84, 60, 60);
            if (off) Box(tg, Dim, 30, Ink, 3); else GBox(tg, C(MenuGrad[m, 0]), C(MenuGrad[m, 1]), 30, Ink, 3);
            TF(tg, MenuTag[m], fBungee, 20, MenuDarkText[m] && !off ? BrownInk : Cream);
            OutF(new Rect(tg.xMax + 16, r.yMax - 92, 440, 50), Menu[m], fBungee, 34, off ? Muted : Cream, 3f, TextAnchor.MiddleLeft);
            Mono(new Rect(tg.xMax + 18, r.yMax - 44, 300, 24), ModeJoueurs[m], 15, off ? Muted : Gold, TextAnchor.MiddleLeft);
            if (cur) { var ch = new Rect(r.xMax - 126, r.y + 16, 110, 34); Box(ch, Teal, 17, Ink, 3); TF(ch, "ACTUEL", fBungee, 16, Ink); }
            if (off) { var ch = new Rect(r.x + 16, r.y + 16, 220, 34); Box(ch, Red, 17, Ink, 3); TF(ch, "PAS À DEUX", fBungee, 16, Cream); }
            GUI.matrix = m0;
            Hot(r, 640 + m);
        }

        // ---- panneau de détail
        int ms = modeSel; bool bloque = ModeBloque(ms);
        var pr = new Rect(ox + 1920 - 80 - 580 + (1f - e) * 120f, 190, 580, 2 * th + gap);
        Shadow(pr, 22, 12, .5f); Box(pr, new Color(.09f, .07f, .2f, .96f), 22, GlassEdge, 2);
        var im = Img(ModeImage[ms]);
        var ir = new Rect(pr.x + 2, pr.y + 2, pr.width - 4, 200);
        if (im) GUI.DrawTexture(ir, im, ScaleMode.ScaleAndCrop, false, 0, Color.white, Vector4.zero, new Vector4(20, 20, 0, 0));
        GUI.DrawTexture(new Rect(ir.x, ir.y + 100, ir.width, 100), Grad(new Color(.09f, .07f, .2f, 0), new Color(.09f, .07f, .2f, 1)));
        OutF(new Rect(pr.x + 30, pr.y + 160, pr.width - 60, 70), Menu[ms], fBungee, 46, Cream, 4f, TextAnchor.MiddleLeft);
        var pj = new Rect(pr.x + 30, pr.y + 236, 170, 34);
        GBox(pj, C(MenuGrad[ms, 0]), C(MenuGrad[ms, 1]), 17, Ink, 2); TF(pj, ModeJoueurs[ms], fBungee, 16, MenuDarkText[ms] ? BrownInk : Cream);
        TF(new Rect(pr.x + 30, pr.y + 290, pr.width - 60, 200), ModeDescription[ms], fArchivo, 22, new Color(.88f, .86f, 1f), TextAnchor.UpperLeft, false, true);
        Box(new Rect(pr.x + 30, pr.y + 492, pr.width - 60, 2), new Color(1, 1, 1, .12f), 1, Color.clear, 0);
        Mono(new Rect(pr.x + 30, pr.y + 504, pr.width - 60, 26), ModeInfos[ms], 15, Gold, TextAnchor.MiddleLeft);
        if (bloque) Mono(new Rect(pr.x + 30, pr.y + 532, pr.width - 60, 26), "INDISPONIBLE À DEUX : LE J2 DOIT D'ABORD QUITTER (B2)", 14, Red, TextAnchor.MiddleLeft);
        // boutons
        var bv = new Rect(pr.x + 30, pr.yMax - 110, pr.width - 60, 84); bool hvv = over == 648;
        if (bloque) { Box(bv, Dim, 22, Ink, 4); TF(bv, "INDISPONIBLE", fBungee, 34, Muted); }
        else
        {
            float pul = 1f + .02f * Mathf.Sin(t * 4f) + (hvv ? .03f : 0f); var m1 = GUI.matrix; Sca(new Vector2(pul, pul), bv.center);
            Shadow(bv, 22, 8, .45f); GBox(bv, C("#ffe27a"), C("#ffb21f"), 22, Ink, 4); TF(bv, "VALIDER", fBungee, 40, BrownInk);
            GUI.matrix = m1;
        }
        Hot(bv, 648);
        var bb = new Rect(pr.x, pr.yMax + 20, 200, 54); bool hvb = over == 647;
        Box(bb, hvb ? GlassHi : Glass, 27, hvb ? Gold : GlassEdge, hvb ? 3 : 2); TF(bb, "◀  RETOUR", fBungee, 20, hvb ? Cream : Muted);
        Hot(bb, 647);
    }

    // ------------------------------------------------------------------ écran d'accueil : logo, accroche, JOUER (la scène 3D du lobby reste derrière)
    void DrawAccueil(float W, float t, float k)
    {
        float ox = (W - 1920) / 2, a = t - accueilAt, o = 1f - k;            // o : 0 → 1 quand l'accueil part
        bool actif = k >= 1f;
        GUI.color = new Color(1, 1, 1, k);
        GUI.DrawTexture(new Rect(-10, -10, W + 20, 1100), Grad(new Color(.04f, .02f, .1f, .25f), new Color(.04f, .02f, .1f, .6f)));
        // voile à gauche, qui s'estompe vers le jouet (dégradé horizontal en bandes)
        GUI.DrawTexture(new Rect(-10, -10, ox + 700, 1100), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .14f, .62f * k), 0, 0);
        for (int b = 0; b < 40; b++) { float f = 1f - (b + .5f) / 40f; GUI.DrawTexture(new Rect(ox + 690 + b * 15, -10, 16, 1100), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .14f, .62f * f * f * k), 0, 0); }
        // étincelles dorées qui montent (poussière dans la lumière de l'aube)
        for (int i = 0; i < 34; i++)
        {
            float sx = Mathf.Repeat(i * 0.6180339f, 1f) * W, sp = 18f + 22f * Mathf.Repeat(i * 0.37f, 1f);
            float sy = 1100f - Mathf.Repeat(t * sp + i * 97f, 1200f), sz = 3f + 5f * Mathf.Repeat(i * 0.73f, 1f);
            float tw = .35f + .35f * Mathf.Sin(t * 3f + i);
            Box(new Rect(sx + Mathf.Sin(t * .7f + i) * 14f, sy, sz, sz), new Color(1f, .82f, .35f, tw), sz / 2, Color.clear, 0);
        }
        // logo : arrive en rebondissant, puis respire
        var logo = Img("UI/Menu/logo-out");
        float le = BackOut(Mathf.Clamp01(a / .7f)), lh = 300f * (0.6f + 0.4f * le), lw = logo ? lh * logo.width / logo.height : 0f;
        float lx = ox + 130, ly = 120 - o * 120f;
        if (logo)
        {
            var m0 = GUI.matrix; float rot = Mathf.Sin(t * 1.3f) * 2f * le;
            GUIUtility.RotateAroundPivot(rot, new Vector2(lx + lw / 2, ly + lh / 2));
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(a / .25f) * k);
            GUI.DrawTexture(new Rect(lx, ly, lw, lh), logo); GUI.color = new Color(1, 1, 1, k); GUI.matrix = m0;
        }
        // titre et accroche
        float te = Ease((a - .45f) / .5f), tx = ox + 150 - (1f - te) * 80f - o * 160f;
        var cap = new Rect(tx, 470, 300, 40);
        if (te > 0f)
        {
            Box(cap, Gold, 20, Ink, 3); TF(cap, "LA NUIT DE CLIC", fBungee, 20, BrownInk);
            OutF(new Rect(tx, 520, 900, 80), "AVANT L'AUBE.", fBungee, 66, Cream, 5f, TextAnchor.MiddleLeft);
            TF(new Rect(tx + 4, 606, 760, 90), "Un jouet mécanique, une maison endormie et le carton des dons qui l'attend.\nRemonte ta clé et file avant le lever du jour !", fArchivo, 24, new Color(.88f, .86f, 1f), TextAnchor.UpperLeft, false, true);
        }
        // bouton JOUER
        float be = BackOut(Mathf.Clamp01((a - .8f) / .45f));
        var go = new Rect(ox + 150 - o * 160f, 730, 560, 140); bool hv = actif && over == 700;
        if (be > 0f)
        {
            float pul = Mathf.Max(.01f, be * (1f + .035f * Mathf.Sin(t * 4.5f) + (hv ? .04f : 0f))); var m1 = GUI.matrix; Sca(new Vector2(pul, pul), go.center);
            Shadow(go, 30, 12, .5f); GBox(go, C("#ffe27a"), C("#ffb21f"), 30, Ink, 6);
            GBox(new Rect(go.x + 14, go.y + 12, go.width - 28, 34), new Color(1, 1, 1, .45f), new Color(1, 1, 1, 0), 17, Color.clear);
            TF(new Rect(go.x, go.y + 8, go.width, 96), "JOUER", fBungee, 80, BrownInk);
            Mono(new Rect(go.x, go.y + 98, go.width, 30), "B1 · ENTRÉE · CLIC", 16, BrownInk);
            GUI.matrix = m1;
            if (actif) Hot(go, 700);
        }
        // invitation qui clignote + bas d'écran
        if (a > 1.4f && k > .5f)
        {
            float bl = .45f + .55f * Mathf.Abs(Mathf.Sin(t * 2.2f));
            Mono(new Rect(ox + 150, 892, 700, 30), "▶  APPUIE SUR B1 OU TOUCHE TON TÉLÉPHONE", 18, new Color(Gold.r, Gold.g, Gold.b, bl), TextAnchor.MiddleLeft);
        }
        Mono(new Rect(ox + 40, 1036, 700, 26), "SAÉ WS501D · MMI TROYES · 2026", 14, new Color(Muted.r, Muted.g, Muted.b, k), TextAnchor.MiddleLeft);
        Mono(new Rect(ox + 1880 - 400, 1036, 400, 26), "VERSION BÊTA", 14, new Color(Muted.r, Muted.g, Muted.b, k), TextAnchor.MiddleRight);
        GUI.color = Color.white;
    }
    static float BackOut(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2); }

    Vector2? Proj(Vector3 w)
    {
        var cam = Camera.main; if (!cam) return null;
        var sp = cam.WorldToScreenPoint(w); if (sp.z <= 0) return null;
        float k = UnityEngine.Screen.height / 1080f; return new Vector2(sp.x / k, (UnityEngine.Screen.height - sp.y) / k);
    }

    void DrawPersos(float W, float t)
    {
        float ox = (W - 1920) / 2, a = Ease((t - shown) * 2.5f);
        // vignette : haut et bas assombris, le centre (les jouets) reste clair
        GUI.DrawTexture(new Rect(-10, 0, W + 20, 260), Grad(new Color(Ink.r, Ink.g, Ink.b, .75f), new Color(Ink.r, Ink.g, Ink.b, 0)));
        GUI.DrawTexture(new Rect(-10, 700, W + 20, 390), Grad(new Color(Ink.r, Ink.g, Ink.b, 0), new Color(Ink.r, Ink.g, Ink.b, .85f)));

        // en-tête : retour, mode, titre
        BackButton(new Rect(ox + 40, 40, 200, 64), t);
        var pm = ToyPartyManager.Instance;
        string mode = !pm ? "SOLO" : pm.mode == ToyPartyManager.Mode.Coop ? "COOP · À DEUX" : pm.mode == ToyPartyManager.Mode.OutVersus ? "OUT! VERSUS" : ToyDemo.Active ? "TUTORIEL" : "SOLO";
        Mono(new Rect(ox + 270, 40, 600, 26), "LOBBY · " + mode, 20, Gold, TextAnchor.MiddleLeft);
        TF(new Rect(ox + 270, 62, 900, 56), "CHOISIS TON JOUET", fBungee, 46, Cream, TextAnchor.MiddleLeft, true);

        // groupe (en haut à droite) : J1, J2
        int nPl = 0; foreach (var pp in Proto25DPlayer.All) if (pp && pp.playerIndex < 2) nPl++;
        bool coop = pm && pm.mode != ToyPartyManager.Mode.Solo;
        for (int i = 0; i < (coop ? 2 : 1); i++)
        {
            var p = PlayerOf(i); var r = new Rect(ox + 1880 - (coop ? 2 - i : 1) * 236, 40, 220, 76);
            Box(r, Glass, 38, ready[i] ? Teal : GlassEdge, ready[i] ? 3 : 2);
            if (p) Portrait(new Rect(r.x + 8, r.y + 8, 60, 60), HeadIds[HeadOf(Skin(p).Nom)], PlayerCol[i]);
            else { Box(new Rect(r.x + 8, r.y + 8, 60, 60), new Color(1, 1, 1, .08f), 30, GlassEdge, 2); TF(new Rect(r.x + 8, r.y + 8, 60, 60), "+", fBungee, 34, Muted); }
            TF(new Rect(r.x + 80, r.y + 10, 130, 30), "J" + (i + 1), fBungee, 24, Cream, TextAnchor.MiddleLeft);
            Mono(new Rect(r.x + 80, r.y + 40, 136, 24), !p ? "LIBRE" : ready[i] ? "PRÊT" : "CHOISIT…", 16, !p ? Muted : ready[i] ? Teal : Gold, TextAnchor.MiddleLeft);
        }

        // autour de chaque jouet : étiquette, flèches, rangée des persos
        for (int i = 0; i < 2; i++)
        {
            var p = PlayerOf(i); if (!p) continue;
            var sk = Skin(p); string nom = sk.Nom;
            var head = Proj(p.transform.position + Vector3.up * (p.height + .035f));
            var feet = Proj(p.transform.position);
            var mid = Proj(p.transform.position + Vector3.up * (p.height * .5f));
            if (!head.HasValue || !feet.HasValue || !mid.HasValue) continue;
            float bob = ready[i] ? 0 : 4 * Mathf.Sin(t * 3f + i);
            // étiquette du nom (au-dessus de la tête)
            float tw = 120 + nom.Length * 26; var tag = new Rect(head.Value.x - tw / 2, head.Value.y - 92 + bob, tw, 66);
            Shadow(tag, 33, 6, .4f); Box(tag, new Color(.08f, .06f, .18f, .9f), 33, PlayerCol[i], 4);
            var chip = new Rect(tag.x + 10, tag.y + 10, 64, 46); Box(chip, PlayerCol[i], 23, Ink, 3); TF(chip, "J" + (i + 1), fBungee, 24, Cream);
            TF(new Rect(chip.xMax + 10, tag.y, tag.width - 92, tag.height), nom.ToUpper(), fBungee, 32, Cream, TextAnchor.MiddleLeft, true);
            if (ready[i])
            {
                var rr = new Rect(head.Value.x - 80, tag.y - 40, 160, 36); var m = GUI.matrix; Rot(-4f, rr.center);
                Box(rr, Teal, 18, Ink, 3); TF(rr, "PRÊT ✓", null, 20, Ink); GUI.matrix = m;
            }
            // rangée des persos sous le jouet
            int nb = ToySkin.Count; float hs = coop ? 60 : 72, gap = coop ? 10 : 14, rx = feet.Value.x - (nb * hs + (nb - 1) * gap) / 2, ry = Mathf.Min(feet.Value.y + 40, 1080 - 210);
            var row = new Rect(rx - 16, ry - 12, nb * hs + (nb - 1) * gap + 32, hs + 24); Box(row, Glass, (hs + 24) / 2, GlassEdge, 2);
            for (int j = 0; j < nb; j++)
            {
                var hr = new Rect(rx + j * (hs + gap), ry, hs, hs); bool cur = j == sk.index || (sk.index < 0 && ToySkin.List.persos[j].nom == "Cosmo");
                int id = 303 + i * 20 + j; bool hv = over == id;
                if (cur) Box(new Rect(hr.x - 6, hr.y - 6, hr.width + 12, hr.height + 12), Color.clear, (hs + 12) / 2, Gold, 4);
                Portrait(hr, HeadIds[HeadOf(ToySkin.List.persos[j].nom)], cur ? PlayerCol[i] : hv ? Gold : Edge);
                if (ToySkin.Locked(j)) { Box(hr, new Color(.08f, .06f, .16f, .7f), hs / 2, Color.clear, 0); Mono(hr, "BIENTÔT", 12, Gold); }
                Hot(hr, id);
            }
            if (!ready[i])
                for (int sd = 0; sd < 2; sd++)
                {
                    int id = 300 + sd + i * 20; bool hv = over == id; float wig = 5 * Mathf.Abs(Mathf.Sin(t * 6f));
                    var ar = new Rect(sd == 0 ? row.x - 74 - wig : row.xMax + 10 + wig, row.y + (row.height - 64) / 2, 64, 64);
                    Shadow(ar, 32, 5, .35f); Box(ar, hv ? GlassHi : Glass, 32, hv ? Gold : GlassEdge, hv ? 4 : 2);
                    TF(ar, sd == 0 ? "◀" : "▶", null, 30, hv ? Cream : Gold);
                    Hot(ar, id);
                }
        }

        // J2 absent en coop / versus : place libre façon Fortnite, avec le QR
        if (coop && !PlayerOf(1))
        {
            var r = new Rect(ox + 1380, 300, 440, 420); Box(r, Glass, 40, GlassEdge, 2);
            TF(new Rect(r.x, r.y + 20, r.width, 60), "+ J2", fBungee, 44, Muted);
            if (OutPhones.Online && OutPhones.Qr)
            {
                var q = new Rect(r.center.x - 120, r.y + 90, 240, 240); Box(q, Color.white, 20, Gold, 5);
                GUI.DrawTexture(new Rect(q.x + 14, q.y + 14, q.width - 28, q.height - 28), OutPhones.Qr);
                TF(new Rect(r.x, r.y + 344, r.width, 34), "SCANNE POUR REJOINDRE", fBungee, 22, Cream);
            }
            else TF(new Rect(r.x + 30, r.y + 150, r.width - 60, 120), "Un deuxième joueur peut rejoindre avec le pavé numérique ou un téléphone.", fArchivo, 22, Muted, TextAnchor.MiddleCenter, false, true);
        }

        // bouton PRÊT (J1), en bas à droite
        var go = new Rect(ox + 1880 - 460 + (1 - a) * 500, 1080 - 210, 460, 112);
        if (!ready[0]) MenuButton(go, "PRÊT !", null, true, 0, null, t, 302);
        else
        {
            Hot(go, 302); Shadow(go, 56, 8, .4f); GBox(go, C("#6fe3d0"), C("#1f9f98"), 56, Ink, 5);
            bool wait = false; foreach (var pp in Proto25DPlayer.All) if (pp && pp.playerIndex < 2 && !ready[pp.playerIndex]) wait = true;
            TF(new Rect(go.x, go.y + 14, go.width, 54), "PRÊT", fBungee, 40, Cream, TextAnchor.MiddleCenter, true);
            TF(new Rect(go.x, go.y + 66, go.width, 30), wait ? "en attente de J2…" : "c'est parti !", fArchivo, 21, Cream);
        }
        Keys(W, new[] { "◀▶", "changer", "B1", "prêt", "B2", "retour", "SOURIS", "cliquer" });
    }

    void DrawPause(float W, float t)
    {
        Shade(.62f);
        float ox = (W - 1920) / 2, a = Ease((t - shown) * 4f);
        var r = new Rect(ox + 600, 170, 720, 660);
        var m = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.9f, 1f, a), r.center);
        Shadow(r, 56, 14); Box(r, new Color(.11f, .09f, .2f, .96f), 56, Ink, 5);
        Box(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), Color.clear, 50, new Color(1, 1, 1, .12f), 2);
        Mono(new Rect(r.x, r.y + 42, r.width, 30), "LE TEMPS EST ARRÊTÉ", 22, Muted);
        OutF(new Rect(r.x, r.y + 76, r.width, 110), "PAUSE", fBungee, 96, Cream, 6);
        string[] it = { "REPRENDRE", "RECOMMENCER", "ÉCRAN TITRE" };
        int[] g = { 0, 4, 2 };
        for (int i = 0; i < 3; i++)
        {
            var b = new Rect(r.x + 70, r.y + 236 + i * 128, r.width - 140, 104);
            MenuButton(b, it[i], null, i == sel, g[i], null, t, 200 + i);
        }
        GUI.matrix = m;
        Keys(W, new[] { "▲▼", "choisir", "ENTRÉE", "valider", "START", "reprendre", "SOURIS", "cliquer" });
    }

    void DrawFin(float W, float t)
    {
        if (PodiumVisible) { DrawFinPodium(W, t); return; }
        Shade(.55f);
        float a = Mathf.Clamp01((t - shown) * 2f);
        var big = new Rect(W / 2 - 700, 90, 1400, 170);
        var m = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(1.6f, 1f, a), big.center);
        OutF(big, won ? "DEHORS !" : "L'AUBE EST LÀ…", fBungee, won ? 140 : 100, won ? Gold : Red, 7f);
        GUI.matrix = m;
        StickerF(new Rect(W / 2 - 300, 270, 600, 70), won ? "LA MAISON EST DERRIÈRE TOI" : "LE CARTON DES DONS T'ATTEND", 24, won ? Teal : Pink, -3f);
        var r = new Rect(W / 2 - 380, 390, 760, 420); Card(r, Gold, 44);
        string[] lab = { "SECONDES AVANT L'AUBE", "CLÉS RAMASSÉES", won ? "SORTIE DE LA MAISON" : "SORTIE" };
        string[] val = { $"{Mathf.RoundToInt(remaining)} × 10", $"{keys} × 250", won ? "+ 1 000" : "—" };
        for (int i = 0; i < 3; i++)
        {
            TF(new Rect(r.x + 50, r.y + 40 + i * 64, 420, 50), lab[i], fMono, 24, Lilac, TextAnchor.MiddleLeft);
            OutF(new Rect(r.x + 400, r.y + 40 + i * 64, 310, 50), val[i], fBungee, 30, Color.white, 3f, TextAnchor.MiddleRight);
        }
        Box(new Rect(r.x + 50, r.y + 250, r.width - 100, 6), Edge, 3, Color.clear, 0);
        int shownScore = Mathf.RoundToInt(score * Mathf.Clamp01((t - shown - .4f) / 1.2f));
        OutF(new Rect(r.x + 50, r.y + 280, 300, 100), "SCORE", fBungee, 34, Gold, 3f, TextAnchor.MiddleLeft);
        OutF(new Rect(r.x + 300, r.y + 270, 410, 120), shownScore.ToString("N0"), fBungee, 76, Gold, 5f, TextAnchor.MiddleRight);
        DrawRecapCles(new Vector2(W / 2 - 380 - 36 - 390, 390), t);        // bilan des clés à gauche de la carte (ToyScreensPodium)
        if (t - shown > 1.5f) Hint(W, "B1 : continuer");
    }

    void DrawNom(float W, float t)
    {
        Shade(.6f);
        var tr = new Rect(W / 2 - 420, 120, 840, 110); Card(tr, Gold, 44);
        OutF(tr, "NOUVEAU RECORD !", fBungee, 58, Gold, 4f);
        TF(new Rect(W / 2 - 400, 250, 800, 40), "Entre ton nom pour la borne : " + score.ToString("N0") + " points", fMono, 24, Lilac, TextAnchor.MiddleCenter, true);
        for (int i = 0; i < 3; i++)
        {
            bool on = i == nameCur; float bob = on ? 6 * Mathf.Sin(t * 6f) : 0;
            var r = new Rect(W / 2 - 330 + i * 230, 400 + bob, 200, 260); Card(r, on ? Gold : Edge, 40); Hot(r, 500 + i);
            Outlined(r, Chars[nameIdx[i]].ToString(), 170, on ? Color.white : Lilac, TextAnchor.MiddleCenter, 5);
            if (on) { Outlined(new Rect(r.x, r.y - 70, r.width, 60), "▲", 50, Gold); Outlined(new Rect(r.x, r.yMax + 10, r.width, 60), "▼", 50, Gold); Hot(new Rect(r.x, r.y - 80, r.width, 76), 510); Hot(new Rect(r.x, r.yMax + 4, r.width, 76), 511); }
        }
        if (sending) StickerF(new Rect(W / 2 - 200, 760, 400, 70), "ENVOI…", 30, Teal, 0);
        else MenuButton(new Rect(W / 2 - 200, 770, 400, 84), "VALIDER", null, over == 520, 0, null, t, 520);
        Hint(W, "HAUT / BAS : lettre     DROITE ou B1 : suivante     B1 sur la 3e : valider");
    }

    void DrawScores(float W, float t)
    {
        Shade(.65f);
        var tr = new Rect(W / 2 - 420, 50, 840, 110); Card(tr, Gold, 44);
        OutF(tr, "MEILLEURS SCORES", fBungee, 58, Gold, 4f);
        var r = new Rect(W / 2 - 460, 200, 920, 740); Card(r, Teal, 44);
        var list = Anatidae.HighscoreManager.Highscores;
        if (!Anatidae.HighscoreManager.HasFetchedHighscores || list == null || list.Count == 0)
            TF(new Rect(r.x + 40, r.y + 290, r.width - 80, 80), Anatidae.HighscoreManager.HasFetchedHighscores ? "Aucun score pour l'instant : à toi de jouer !" : "Borne injoignable (serveur Anatidae sur localhost:3000)", fMono, 24, Lilac, TextAnchor.MiddleCenter, false, true);
        else
            for (int i = 0; i < Mathf.Min(10, list.Count); i++)
            {
                var e = list[i]; bool me = !string.IsNullOrEmpty(savedName) && e.name == savedName && e.score == score;
                var row = new Rect(r.x + 50, r.y + 40 + i * 66, r.width - 100, 58);
                if (me) Box(row, new Color(1f, .8f, .2f, .18f), 29, Gold, 3);
                Color c = i == 0 ? Gold : i < 3 ? Color.white : Lilac;
                OutF(new Rect(row.x + 20, row.y, 80, row.height), (i + 1) + ".", fBungee, 30, c, 3f, TextAnchor.MiddleLeft);
                OutF(new Rect(row.x + 130, row.y, 300, row.height), e.name, fBungee, 34, c, 3f, TextAnchor.MiddleLeft);
                OutF(new Rect(row.x + 400, row.y, row.width - 430, row.height), e.score.ToString("N0"), fBungee, 34, c, 3f, TextAnchor.MiddleRight);
            }
        Hint(W, "B1 : continuer");
    }
}
