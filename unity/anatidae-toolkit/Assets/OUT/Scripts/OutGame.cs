using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Anatidae;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 OUT! — version lite de SpeedRunners (voir GAMEPLAY.md et docs/UI.md).
 Squelette de l'exercice 2 : attract mode (image fixe) au lancement, plein écran 1920x1080,
 retour à l'accueil Anatidae après 30 s sans action, sortie par appui long sur le bouton blanc
 (géré par le prefab AnatidaeInterface / MenuManager).

 Joueurs : jusqu'à 4, avec n'importe quel mélange de borne/clavier (J1, J2) et de téléphones
 (QR code → serveur-manettes). Sur la borne MMI, le cahier des charges limite à 2 joueurs ;
 les téléphones visent la plateforme « télé du hall ».

 Règles :
 - 1 joueur : la caméra avance de plus en plus vite, score = distance (m) avant de sortir de l'écran.
 - 2 à 4 joueurs : la caméra suit le leader, celui qui sort de l'écran est OUT!, l'écran rétrécit
   à chaque élimination et au bout d'un moment ; le dernier en course gagne la manche, 3 manches gagnantes.
*/
[DefaultExecutionOrder(-50)]   // les bots décident avant que les joueurs lisent leurs commandes
public class OutGame : MonoBehaviour
{
    // COURSE : 2 à 4 coureurs, les places vides sont prises par des bots.
    // CONTRE LA MONTRE : seul, un tour du circuit le plus vite possible, sans élimination.
    enum Mode { Race, TimeTrial }
    Mode mode = Mode.Race;
    bool fillWithBots = true;   // course : combler les places vides avec des bots (B2 dans la sélection)
    bool CanStart => mode == Mode.TimeTrial || fillWithBots || slots.Count(s => s != null) >= 2;
    float finalTime;
    readonly List<BotController> bots = new();
    TextMeshProUGUI selectMode;
    enum State { Attract, Select, Countdown, Play, RoundEnd, MatchEnd, Scores }

    // Réglages
    const float ExerciseAfkTime = 30f;   // exercice « squelette » : 30 s (cahier des charges final : 60 s)
    const int MaxPlayers = 4, WinsNeeded = 3;
    const float StartOrtho = 17f;         // hauteur de vue / 2 (en unités) : carte V5, couloirs plus hauts → on voit le fond
    const float MaxZoomOut = 2f;          // la caméra peut dézoomer jusqu'à 2 fois pour garder tout le monde (comme SpeedRunners)
    const float OutGrace = 2f;            // comme SpeedRunners : 2 s hors cadre pour revenir, sinon OUT
    // Rétrécissement façon SpeedRunners : une bordure rouge se referme (la caméra garde son zoom).
    // playArea = part de l'écran encore jouable (1 = tout l'écran)
    float playArea = 1f, playAreaTarget = 1f;
    RectTransform[] shrinkBands;
    readonly Dictionary<int, RectTransform> edgeMarkers = new();
    float viewOrtho = StartOrtho;
    Vector2 camVel, smoothFwd = Vector2.right; float zoomVel;
    OutPlayer camLeader;   // leader suivi par la caméra (change seulement avec une vraie avance)
    readonly HashSet<OutPlayer> framed = new();                 // joueurs que la caméra garde à l'écran
    readonly Dictionary<OutPlayer, float> offTime = new();      // temps passé hors cadre
    const float ShrinkDelayVersus = 15f, ShrinkDelaySolo = 25f;
    const float ShrinkPerElimination = .1f;   // (plus utilisé : l'écran ne rétrécit plus)
    const float GameSpeed = .75f;              // course ralentie de 25 % (Time.timeScale pendant la partie) : mêmes sauts, même carte
    const float SelectCountdown = 30f;   // laisse le temps de scanner le QR code (repart à zéro à chaque arrivée)

    State state; float stateTime;
    Camera cam;
    OutLevel level;
    OutPhones phones;
    Transform bg; float bgCursor;
    OutDesert desert;              // fond désert en parallaxe (carte V5)
    readonly List<OutPlayer> players = new();
    readonly OutController[] slots = new OutController[MaxPlayers];
    readonly LocalController[] locals = { new LocalController(1), new LocalController(2) };
    readonly int[] wins = new int[MaxPlayers];
    readonly int[] matchDistance = new int[MaxPlayers];
    int round, finalScore, winner = -1, scoresPhase;
    float roundTime, camX, camY, ortho, danger, lastJoin, ignoreUntil;
    OutMap map;                    // circuit de la page « Map » du Figma
    // Skin de chaque place (gauche/droite dans la sélection pour changer)
    readonly OutSkinId[] slotSkin = { OutSkinId.Jordan, OutSkinId.Jamal, OutSkinId.Mamie, OutSkinId.Nitro };
    readonly Dictionary<OutController, int> lastXDir = new();
    Vector2 guide; float guideProgress;   // guide de caméra (vitesse minimale le long du circuit)
    bool Solo => players.Count == 1;

    // UI
    RectTransform attractUI, selectUI, hudUI, overlayUI, resultsUI, attractQr;
    RawImage attractQrImage;
    TextMeshProUGUI attractBar, attractRoom, selectTimer, banner, distanceText, recordText, dangerMark;
    Image vignette;
    RectTransform outPanel, centerTitle;
    readonly SelectSlot[] selectSlots = new SelectSlot[MaxPlayers];
    readonly Card[] cards = new Card[MaxPlayers];
    TextMeshProUGUI resultsTitle, resultsBody, resultsSkin, resultsRecords;
    OutVictory victory;
    OutPortraits portraits;
    OutAttract attract;
    OutScores scores;   // saisie du nom + tableau des records (style B4)
    RectTransform attractLogo, attractPress;
    // Mini-dialogue de victoire (portrait + bulle qui s'écrit lettre par lettre)
    RectTransform dialog, victoryBubble;
    RawImage dialogPortrait;
    Image dialogFrame;
    TextMeshProUGUI dialogName, dialogText, victoryBubbleText;
    string dialogFull, victoryFull; float dialogStart, victoryStart;

    class Card
    {
        public RectTransform root;
        public Image outline; public GameObject dangerTag;
        public TextMeshProUGUI name, skin;
        public RawImage portrait;
        public Image[] boost = new Image[4]; public Image[] dots = new Image[3];
        public GameObject crates, hook, shield;
    }

    class SelectSlot
    {
        public RectTransform panel;
        public TextMeshProUGUI status, who;
        public RawImage qr, portrait;
    }

    // ---------- Initialisation ----------
    void Awake()
    {
        Application.targetFrameRate = 60;
        MenuManager.AfkTime = ExerciseAfkTime;
        MenuManager.HeldQuitTime = 1.5f;
        HighscoreManager.GameName = "out";

        cam = Camera.main;
        cam.orthographic = true;
        cam.backgroundColor = OutArt.Yellow;
        cam.clearFlags = CameraClearFlags.SolidColor;

        level = new GameObject("Niveau").AddComponent<OutLevel>();
        victory = new GameObject("Victoire").AddComponent<OutVictory>();
        portraits = new GameObject("Portraits").AddComponent<OutPortraits>();
        attract = new GameObject("Accueil").AddComponent<OutAttract>();
        map = OutMap.Load(null);
        bg = new GameObject("Décor").transform;
        desert = OutDesert.Create();
        if (desert != null) desert.gameObject.SetActive(false);
        new GameObject("Effets").AddComponent<OutFx>();
        phones = new GameObject("Manettes téléphone").AddComponent<OutPhones>();
        phones.Joined += OnPhoneJoined;
        phones.Left += OnPhoneLeft;

        BuildUI();
        SetState(State.Attract);
    }

    // Les écrans du prefab Anatidae (saisie du nom, highscores) sont actifs par défaut : on utilise les nôtres,
    // donc on les masque (le MenuManager, à la racine du prefab, reste actif : bouton blanc + inactivité)
    void HideAnatidaeScreens()
    {
        foreach (var n in FindObjectsByType<HighscoreNameInput>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            n.gameObject.SetActive(false);
        foreach (var u in FindObjectsByType<HighscoreUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            var screen = u.transform.parent != null ? u.transform.parent.gameObject : u.gameObject;   // objet « Highscore »
            if (screen.GetComponent<MenuManager>() == null) screen.SetActive(false);
            else u.gameObject.SetActive(false);
        }
    }

    void Start() => HideAnatidaeScreens();   // après l'Awake du prefab

    void SetState(State s)
    {
        HideAnatidaeScreens();
        state = s; stateTime = 0;
        if (s == State.Play) Time.timeScale = GameSpeed;          // la course tourne à 75 %
        else if (s is State.Countdown or State.Attract or State.Select or State.MatchEnd or State.Scores) Time.timeScale = 1f;
        attractUI.gameObject.SetActive(s == State.Attract);
        selectUI.gameObject.SetActive(s == State.Select);
        hudUI.gameObject.SetActive(s is State.Countdown or State.Play or State.RoundEnd);
        if (desert != null) desert.gameObject.SetActive(s is State.Countdown or State.Play or State.RoundEnd);   // seulement pendant la course
        resultsUI.gameObject.SetActive(s is State.MatchEnd);
        if (s != State.Attract && attract != null) attract.Hide();   // la scène d'accueil ne tourne que sur l'accueil
        if (s == State.Attract) {
            StartCoroutine(FetchScores());
            ClearWorld();
            // la caméra regarde la scène animée de l'accueil
            attract.Show();
            cam.transform.position = OutAttract.CameraPos;
            cam.orthographicSize = OutAttract.CameraSize;
            for (int i = 0; i < MaxPlayers; i++) slots[i] = null;
            foreach (var p in phones.Phones.Values) p.SetSlot(0, OutArt.Black, "Appuie sur un bouton pour jouer");
        }
    }

    IEnumerator FetchScores()
    {
        yield return null;   // laisse le prefab AnatidaeInterface s'initialiser
        yield return OutRecords.Fetch();   // meilleurs temps du contre-la-montre
        UpdateAttractBar();
        UpdateRecordsText();
    }

    // Top 5 des temps du contre-la-montre sur l'écran de victoire (+ le temps du joueur s'il y entre)
    void UpdateRecordsText()
    {
        var t = OutRecords.Times;
        var lines = new List<string>();
        if (t.Count == 0) lines.Add("PAS ENCORE DE RECORD");
        else for (int i = 0; i < Mathf.Min(5, t.Count); i++) lines.Add($"{i + 1}.  {t[i].name}   {OutRecords.Format(t[i].score)}");
        bool entersTop5 = Solo && finalTime > 0 && (t.Count < 5 || finalTime < t[4].score);
        if (entersTop5) lines.Add($"<color=#E63946>TON TEMPS : {OutRecords.Format(finalTime)}</color>");
        resultsRecords.text = string.Join("\n", lines);
    }

    // ---------- Téléphones ----------
    void OnPhoneJoined(PhoneController pc)
    {
        // Un téléphone qui scanne pendant le salon rejoint tout de suite (même à la place du joueur 1)
        if (state is State.Attract or State.Select) {
            if (state == State.Attract) SetState(State.Select);
            if (!TryJoin(pc)) pc.SetSlot(0, OutArt.Black, "Partie complète : tu joues à la prochaine !");
            else Punch(System.Array.IndexOf(slots, pc));
        }
        else pc.SetSlot(0, OutArt.Black, "Partie en cours : tu joues à la prochaine !");
    }

    void OnPhoneLeft(PhoneController pc)
    {
        // Dans le salon, la place se libère ; en partie, le joueur reste (sans commandes, il finira OUT!)
        if (state is State.Attract or State.Select)
            for (int i = 0; i < MaxPlayers; i++) if (slots[i] == pc) slots[i] = null;
    }

    IEnumerable<OutController> AllControllers()
    {
        foreach (var l in locals) yield return l;
        foreach (var p in phones.Phones.Values) yield return p;
    }

    // Un joueur appuie sur un bouton : il prend une place libre (J1/J2 de la borne gardent la leur si possible)
    bool TryJoin(OutController c)
    {
        if (slots.Contains(c)) return false;
        int pref = c == locals[0] ? 0 : c == locals[1] ? 1 : -1;
        int slot = pref >= 0 && slots[pref] == null ? pref : System.Array.IndexOf(slots, null);
        if (slot < 0) { c.Buzz(100); return false; }
        slots[slot] = c;
        lastJoin = stateTime;
        c.SetSlot(slot + 1, OutArt.PlayerColors[slot], "Prêt ! SAUT pour lancer la partie");
        c.Buzz(80);
        return true;
    }

    // ---------- Boucle ----------
    // ---------- Mini-dialogues ----------
    void ShowDialog(int slot, string line)
    {
        dialogFrame.color = OutArt.PlayerColors[slot];
        portraits.Set(slot, slotSkin[slot]);
        dialogPortrait.texture = portraits.Get(slot);
        dialogName.text = $"{PlayerName(slot)}  <size=70%>{OutSkins.Names[(int)slotSkin[slot]]}</size>";
        dialogFull = line; dialogStart = Time.unscaledTime;
        dialogText.text = "";
        dialog.gameObject.SetActive(true);
        dialog.localScale = Vector3.one * .6f;
    }

    // texte qui s'écrit lettre par lettre (35 lettres / s)
    static string Typed(string full, float since) =>
        string.IsNullOrEmpty(full) || since < 0 ? "" : full.Substring(0, Mathf.Min(full.Length, (int)(since * 35f)));

    void UpdateDialogs()
    {
        if (dialog.gameObject.activeSelf) {
            dialogText.text = Typed(dialogFull, Time.unscaledTime - dialogStart);
            dialog.localScale = Vector3.Lerp(dialog.localScale, Vector3.one, 12f * Time.unscaledDeltaTime);
            if (state != State.RoundEnd) dialog.gameObject.SetActive(false);
        }
        if (resultsUI.gameObject.activeSelf) victoryBubbleText.text = Typed(victoryFull, Time.unscaledTime - victoryStart);
    }

    void Update()
    {
        stateTime += Time.unscaledDeltaTime;
        foreach (var b in bots) b.Tick(Time.deltaTime);
        UpdateDialogs();
        switch (state) {
            case State.Attract: UpdateAttract(); break;
            case State.Select: UpdateSelect(); break;
            case State.Countdown: UpdateCountdown(); break;
            case State.Play: UpdatePlay(); break;
            case State.RoundEnd: if (stateTime > 3.8f) NextRoundOrEnd(); break;   // le temps de lire la réplique
            case State.MatchEnd: UpdateMatchEnd(); break;
            case State.Scores: UpdateScores(); break;
        }
    }

    void LateUpdate()
    {
        if (state is State.Countdown or State.Play or State.RoundEnd) UpdateCamera();
    }

    // ---------- Attract ----------
    void UpdateAttract()
    {
        attractBar.alpha = 1f;
        // le logo bat la mesure, le bouton clignote et pulse
        float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.1f)), 6f);
        attractLogo.localScale = Vector3.one * (1f + beat * .06f);
        attractPress.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 5f) * .04f);
        attractPress.gameObject.SetActive(Mathf.PingPong(Time.unscaledTime * 1.4f, 1f) > .25f);
        attractQr.gameObject.SetActive(OutPhones.Qr != null && OutPhones.Online);
        if (OutPhones.Qr != null) { attractQrImage.texture = OutPhones.Qr; attractRoom.text = "PARTIE " + OutPhones.RoomCode; }
        if (stateTime < .3f) return;
        // Un bouton ouvre la sélection sans prendre de place : les 4 cases restent libres pour scanner
        // (un téléphone déjà connecté, lui, rejoint directement)
        var phone = phones.Phones.Values.FirstOrDefault(p => p.AnyDown);
        if (phone != null) { SetState(State.Select); ignoreUntil = .4f; TryJoin(phone); return; }
        if (locals.Any(c => c.AnyDown)) { SetState(State.Select); lastJoin = 0; ignoreUntil = .4f; }
    }

    void UpdateAttractBar()
    {
        string record = OutRecords.Best != null ? $"RECORD CONTRE LA MONTRE : {OutRecords.Best}" : "PAS ENCORE DE RECORD";
        attractBar.text = $"<color=#FFE600>COURSE À 4 OU CONTRE LA MONTRE</color>      {record}      <color=#FFE600>APPUIE SUR UN BOUTON !</color>";
    }

    // ---------- Sélection ----------
    void UpdateSelect()
    {
        MenuManager.NotifyActivity();   // on attend des joueurs : pas de retour à l'accueil de la borne pendant la sélection
        if (stateTime > ignoreUntil)
            foreach (var c in AllControllers().ToList()) {
                if (!slots.Contains(c)) { if (c.AnyDown) { TryJoin(c); Punch(System.Array.IndexOf(slots, c)); } }
                else if (c.Down(1) && stateTime - lastJoin > .6f) {
                    if (CanStart) { StartMatch(); return; }
                    c.Buzz(150);   // pas assez de joueurs sans bots : le message en bas l'explique
                }
                else if (c.Down(3)) {   // B3 : changer de mode
                    mode = mode == Mode.Race ? Mode.TimeTrial : Mode.Race;
                    c.Buzz(40);
                }
                else if (c.Down(2) && mode == Mode.Race) {   // B2 : combler / ne pas combler avec des bots
                    fillWithBots = !fillWithBots;
                    c.Buzz(40);
                }
                else {
                    // gauche / droite : changer de personnage
                    int slot = System.Array.IndexOf(slots, c);
                    int dir = c.X > .5f ? 1 : c.X < -.5f ? -1 : 0;
                    lastXDir.TryGetValue(c, out int prev);
                    if (dir != 0 && dir != prev) {
                        slotSkin[slot] = (OutSkinId)(((int)slotSkin[slot] + dir + OutSkins.Count) % OutSkins.Count);
                        Punch(slot); c.Buzz(30);
                    }
                    lastXDir[c] = dir;
                }
            }
        int count = slots.Count(s => s != null);
        // personne n'a rejoint au bout du délai : retour à l'écran titre
        if (count == 0 && stateTime - lastJoin > SelectCountdown) { SetState(State.Attract); return; }

        for (int i = 0; i < MaxPlayers; i++) {
            var s = selectSlots[i];
            var c = slots[i];
            // inscrit : « PRÊT ! » + portrait du perso + son nom ; sinon : invitation + QR code
            // (en contre-la-montre, seul le premier inscrit court : les autres attendent leur tour)
            bool waits = c != null && mode == Mode.TimeTrial && i != System.Array.FindIndex(slots, x => x != null);
            s.status.text = c != null ? (waits ? "À TON TOUR\nAPRÈS" : "PRÊT !") : mode == Mode.Race && fillWithBots ? "BOT\nOU APPUIE" : "APPUIE SUR\nUN BOUTON";
            s.status.color = c != null ? OutArt.PlayerColors[i] : OutArt.Black;
            s.status.fontSize = c != null ? 64 : 52;
            s.status.rectTransform.anchoredPosition = new Vector2(0, c != null ? 120 : 70);
            var frame = s.portrait.transform.parent.gameObject;
            frame.SetActive(c != null);
            if (c != null) { portraits.Set(i, slotSkin[i]); s.portrait.texture = portraits.Get(i); s.portrait.gameObject.SetActive(true); }
            s.who.text = c == null ? "" : $"«  {OutSkins.Names[(int)slotSkin[i]]}  »\n<size=70%>{(c.IsPhone ? "TÉLÉPHONE" : "BORNE / CLAVIER")} · {c.Name}</size>";
            bool showQr = c == null && OutPhones.Qr != null && OutPhones.Online;
            s.qr.gameObject.SetActive(showQr);
            if (showQr) s.qr.texture = OutPhones.Qr;
            s.panel.localScale = Vector3.Lerp(s.panel.localScale, Vector3.one, 10f * Time.unscaledDeltaTime);
        }
        float left = SelectCountdown - (stateTime - lastJoin);
        string room = OutPhones.RoomCode != null ? $"  ·  PARTIE {OutPhones.RoomCode}" : "";
        selectMode.text = mode == Mode.Race
            ? $"<color=#FFE600>COURSE</color>  ·  BOTS : {(fillWithBots ? "<color=#2BB673>COMBLER</color>" : "<color=#E63946>NE PAS COMBLER</color>")}  ·  <color=#999999>B2 : BOTS   B3 : MODE</color>"
            : "<color=#FFE600>CONTRE LA MONTRE</color>  ·  1 TOUR, LE PLUS VITE POSSIBLE  ·  <color=#999999>B3 : MODE</color>";
        if (count == 0) selectTimer.text = "APPUIE SUR UN BOUTON OU SCANNE LE QR CODE POUR JOUER" + room;
        else if (!CanStart) { selectTimer.text = "<color=#E63946>IL FAUT 2 JOUEURS</color>  ·  OU B2 POUR COMBLER AVEC DES BOTS" + room; lastJoin = stateTime; }
        else selectTimer.text = $"DÉPART DANS {Mathf.CeilToInt(left)}  ·  SAUT (B1) POUR LANCER TOUT DE SUITE" + room;
        if (count > 0 && left <= 0 && CanStart) StartMatch();
    }

    void Punch(int slot) { if (slot >= 0) selectSlots[slot].panel.localScale = Vector3.one * 1.12f; }

    // ---------- Match ----------
    void StartMatch()
    {
        foreach (var p in players) if (p) Destroy(p.gameObject);
        players.Clear();
        bots.Clear();
        finalTime = 0;
        int first = System.Array.FindIndex(slots, s => s != null);
        for (int i = 0; i < MaxPlayers; i++) {
            wins[i] = 0; matchDistance[i] = 0;
            cards[i].root.gameObject.SetActive(false);
            if (mode == Mode.TimeTrial) { if (i != first) continue; }   // contre-la-montre : un seul coureur
            else if (slots[i] == null) {                              // course : un bot prend la place vide (si « combler »)
                if (!fillWithBots) continue;
                var bot = new BotController(OutSkins.Names[(int)slotSkin[i]]) { Map = map };
                slots[i] = bot; bots.Add(bot);
            }
            var player = OutPlayer.Create(i, slots[i], Vector2.zero, slotSkin[i]);
            if (slots[i] is BotController bc) bc.Player = player;
            players.Add(player);
            cards[i].root.gameObject.SetActive(true);
            cards[i].name.text = PlayerName(i) + $"  <size=60%><color=#777777>{OutSkins.Names[(int)slotSkin[i]]}</color></size>";
            portraits.Set(i, slotSkin[i]);
            cards[i].portrait.texture = portraits.Get(i);
            cards[i].portrait.gameObject.SetActive(true);
            slots[i].SetSlot(i + 1, OutArt.PlayerColors[i], "C'est parti !");
        }
        OutLevel.Solo = Solo;
        foreach (var p in players) p.FindTargetAhead = FindTargetAhead;
        for (int a = 0; a < players.Count; a++)
            for (int b = a + 1; b < players.Count; b++)
                Physics2D.IgnoreCollision(players[a].GetComponent<Collider2D>(), players[b].GetComponent<Collider2D>());
        distanceText.gameObject.SetActive(Solo);
        recordText.gameObject.SetActive(Solo);
        // les téléphones arrivés pendant la sélection sans appuyer attendront la prochaine partie
        foreach (var pc in phones.Phones.Values) if (!slots.Contains(pc)) pc.SetSlot(0, OutArt.Black, "Partie en cours : tu joues à la prochaine !");
        round = 0;
        StartRound();
    }

    void StartRound()
    {
        round++;
        roundTime = 0;
        OutFx.ClearAll();
        // Circuit fixe de la page « Map » du Figma : on remet les objets et on aligne les coureurs au départ
        level.BuildFromMap(map);
        ResetBackground();
        Vector2 start = map.Start;
        float x = 0;
        foreach (var p in players) { p.Respawn(start + new Vector2(x, .05f)); x += .9f; }
        ortho = StartOrtho;
        cam.orthographicSize = ortho;
        camX = start.x + 4f; camY = start.y + 2.5f;
        guide = start; guideProgress = 0;
        camVel = Vector2.zero; zoomVel = 0; smoothFwd = Vector2.right; offTime.Clear(); camLeader = null;
        playArea = playAreaTarget = 1f;
        Time.timeScale = 1;
        outPanel.gameObject.SetActive(false);
        SetState(State.Countdown);
    }

    void UpdateCountdown()
    {
        int n = 3 - Mathf.FloorToInt(stateTime / .8f);
        SetTitle(centerTitle, n > 0 ? n.ToString() : "GO !");
        centerTitle.gameObject.SetActive(true);
        centerTitle.localScale = Vector3.one * (1.4f - (stateTime % .8f) * .5f);
        banner.text = Solo ? "CONTRE LA MONTRE  ·  1 TOUR, LE PLUS VITE POSSIBLE" : $"MANCHE {round}  ·  {WinsNeeded} MANCHES GAGNANTES";
        if (n <= 0) {
            foreach (var p in players) p.Frozen = false;
            StartCoroutine(GoSweep());
            SetState(State.Play);
            StartCoroutine(HideAfter(centerTitle, .6f));
        }
        UpdateHud();
    }

    IEnumerator HideAfter(RectTransform rt, float t)
    {
        yield return new WaitForSecondsRealtime(t);
        if (state != State.Countdown) rt.gameObject.SetActive(false);
    }

    void UpdatePlay()
    {
        roundTime += Time.deltaTime;
        var alive = players.Where(p => p.Alive).ToList();
        if (alive.Count == 0) return;
        // Avancée de chacun le long du circuit (tours compris)
        foreach (var p in alive) { p.Progress = map.Unwrap(p.Progress, p.transform.position); p.MaxX = Mathf.Max(p.MaxX, p.Progress); }

        // Contre-la-montre : chrono, pas d'élimination ni de rétrécissement ; arrivée au bout d'un tour
        if (Solo) {
            var runner = alive[0];
            float pct = Mathf.Clamp01(runner.Progress / map.FinishLength) * 100f;
            banner.text = $"CHRONO  <color=#FFE600>{OutRecords.Format(roundTime)}</color>   ·   {pct:0} %";
            if (runner.Progress >= map.FinishLength) FinishTimeTrial(runner);
            UpdateHud();
            return;
        }

        // L'écran ne rétrécit plus (demande de l'équipe, 22/10) : seule la caméra qui suit le leader élimine
        playArea = playAreaTarget = 1f;
        banner.text = $"<color=#FFE600>MANCHE {round}</color>   3 MANCHES GAGNANTES";

        // Glissade dans un adversaire : il tombe
        foreach (var a in alive) foreach (var b in alive) {
            if (a == b || !a.Sliding || b.Sliding || b.Stunned) continue;
            Vector2 d = b.transform.position - a.transform.position;
            if (Mathf.Abs(d.x) < .9f && Mathf.Abs(d.y) < 1f) {
                b.Stun(.8f);
                a.Tackles++;
                b.Ctrl.Buzz(120);
                OutFx.Pop("TACLE !", b.transform.position + Vector3.up * 2.2f, OutArt.White, 1.8f);
            }
        }

        // Élimination : sorti de l'écran par n'importe quel bord (le circuit tourne dans tous les sens)
        // zone jouable = l'écran moins la bordure rouge du rétrécissement
        float halfW = cam.orthographicSize * cam.aspect * playArea, halfH = cam.orthographicSize * playArea;
        Vector2 center = new(camX, camY);
        Vector2 Off(OutPlayer p) => (Vector2)p.transform.position + Vector2.up * .7f - center;
        danger = 0;
        // OUT = hors de la zone jouable ET plus cadré par la caméra (elle n'a pas pu dézoomer assez pour le garder),
        // pendant plus de OutGrace secondes (2 s, comme SpeedRunners). On peut donc revenir après un saut raté.
        bool OffScreen(OutPlayer p) => Mathf.Abs(Off(p).x) > halfW + .4f || Mathf.Abs(Off(p).y) > halfH + .8f;
        foreach (var p in alive) {
            bool risk = !framed.Contains(p) && OffScreen(p);
            offTime.TryGetValue(p, out float t);
            if (risk && t == 0f) p.Ctrl.Buzz(200, "REVIENS !");   // avertissement sur le téléphone
            offTime[p] = risk ? t + Time.deltaTime : 0f;
        }
        var outs = alive.Where(p => offTime[p] > OutGrace).ToList();
        if (!Solo && outs.Count > 0 && outs.Count == alive.Count) {
            // tous les derniers sortent en même temps : égalité, on rejoue la manche
            foreach (var p in outs) { StartCoroutine(EdgeBurst(p)); p.Kill(); p.Ctrl.Buzz(400, "OUT!"); StartCoroutine(OutSequence(p, true)); }
            winner = -1; round--; SetState(State.RoundEnd); banner.text = "ÉGALITÉ : ON REJOUE LA MANCHE";
            return;
        }
        foreach (var p in outs) Eliminate(p);
        UpdateEdgeMarkers(center, halfW, halfH);
        foreach (var p in alive) {
            if (!p.Alive) continue;
            Vector2 off = Off(p);
            float edge = Mathf.Min(halfW - Mathf.Abs(off.x), halfH - Mathf.Abs(off.y));
            float dl = framed.Contains(p) ? 0f : Mathf.Clamp01(1f - edge / 3f);   // danger : plus cadré, près du bord
            danger = Mathf.Max(danger, dl);
            cards[p.Index].dangerTag.SetActive(dl > .2f);
            cards[p.Index].outline.color = dl > .2f ? OutArt.Red : OutArt.Black;
        }
        UpdateHud();
    }

    // Joueur hors de la zone jouable : son portrait au bord, de son côté, avec les secondes qui restent
    void UpdateEdgeMarkers(Vector2 center, float halfW, float halfH)
    {
        float screenHalfW = cam.orthographicSize * cam.aspect, screenHalfH = cam.orthographicSize;
        for (int i = 0; i < MaxPlayers; i++) {
            var m = edgeMarkers[i];
            var p = players.FirstOrDefault(x => x.Index == i);
            bool show = p != null && p.Alive && offTime.TryGetValue(p, out float t) && t > 0f;
            m.gameObject.SetActive(show);
            if (!show) continue;
            Vector2 d = (Vector2)p.transform.position + Vector2.up * .7f - center;
            // position à l'écran (0..1), ramenée juste à l'intérieur de la zone jouable
            float vx = .5f + d.x / (2f * screenHalfW), vy = .5f + d.y / (2f * screenHalfH);
            float ax = halfW / (2f * screenHalfW) - .045f, ay = halfH / (2f * screenHalfH) - .08f;
            vx = Mathf.Clamp(vx, .5f - ax, .5f + ax); vy = Mathf.Clamp(vy, .5f - ay, .5f + ay);
            m.anchoredPosition = new Vector2((vx - .5f) * 1920f, (vy - .5f) * 1080f);
            int left = Mathf.CeilToInt(OutGrace - offTime[p]);
            var txt = m.Find("Compte").GetComponent<TextMeshProUGUI>();
            txt.text = left.ToString();
            m.Find("Portrait").GetComponent<RawImage>().texture = portraits.Get(i);
            m.localScale = Vector3.one * (1f + Mathf.PingPong(Time.unscaledTime * 3f, .2f));   // clignote
        }
    }

    // Bordure rouge : épaisseur = la part de l'écran qui n'est plus jouable
    void UpdateShrinkBands()
    {
        float bw = (1f - playArea) * .5f * 1920f, bh = (1f - playArea) * .5f * 1080f;
        Vector2[] sizes = { new(bw, 1080), new(bw, 1080), new(1920, bh), new(1920, bh) };
        Vector2[] pos = { new(bw / 2, 0), new(-bw / 2, 0), new(0, -bh / 2), new(0, bh / 2) };
        Vector2[] lineSizes = { new(6, 1080), new(6, 1080), new(1920, 6), new(1920, 6) };
        Vector2[] linePos = { new(bw, 0), new(-bw, 0), new(0, -bh), new(0, bh) };
        bool on = playArea < .995f;
        for (int b = 0; b < 4; b++) {
            shrinkBands[b].gameObject.SetActive(on); shrinkBands[b + 4].gameObject.SetActive(on);
            shrinkBands[b].sizeDelta = sizes[b]; shrinkBands[b].anchoredPosition = pos[b];
            shrinkBands[b + 4].sizeDelta = lineSizes[b]; shrinkBands[b + 4].anchoredPosition = linePos[b];
        }
    }

    // Contre-la-montre : la ligne d'arrivée est franchie
    void FinishTimeTrial(OutPlayer runner)
    {
        finalTime = roundTime;
        finalScore = 0;
        winner = runner.Index;
        runner.Ctrl.Buzz(500, "ARRIVÉE !");
        OutFx.Shake(.5f);
        OutFx.Burst(runner.transform.position + Vector3.up, OutArt.Yellow, 24);
        SetTitle(centerTitle, "ARRIVÉE !");
        centerTitle.gameObject.SetActive(true);
        centerTitle.localScale = Vector3.one;
        bool record = OutRecords.Times.Count == 0 || finalTime < OutRecords.Times[0].score;
        banner.text = $"<color=#FFE600>{OutRecords.Format(finalTime)}</color>" + (record ? "   ·   <color=#E63946>NOUVEAU RECORD !</color>" : "");
        SetState(State.RoundEnd);
    }

    OutPlayer FindTargetAhead(OutPlayer me) =>
        players.Where(p => p != me && p.Alive && p.Progress > me.Progress + .5f)   // devant = plus loin sur le circuit
               .OrderBy(p => p.Progress).FirstOrDefault();

    void Eliminate(OutPlayer p)
    {
        // journal pour repérer les endroits où l'on meurt souvent (position en pixels de la capture Map du Figma)
        var leader = players.Where(x => x.Alive).OrderByDescending(x => x.Progress).FirstOrDefault();
        Vector2 px = new(p.transform.position.x / map.D.scale, (map.D.height - p.transform.position.y) / map.D.scale);
        Debug.Log($"[OUT] {PlayerName(p.Index)} éliminé · capture Map ≈ ({px.x:0}, {px.y:0}) px · avancée {p.Progress:0} m"
                  + (leader != null ? $" · leader à {leader.Progress:0} m ({leader.Progress - p.Progress:0} m devant)" : ""));
        StartCoroutine(EdgeBurst(p));
        p.Kill();
        p.Ctrl.Buzz(400, "OUT!");
        matchDistance[p.Index] += Mathf.RoundToInt(p.MaxX);
        // ralenti seulement si cette élimination termine la manche ; sinon la course continue sans ralentir
        bool roundEnds = Solo || players.Count(x => x.Alive) <= 1;
        StartCoroutine(OutSequence(p, roundEnds));
        var alive = players.Where(x => x.Alive).ToList();
        if (Solo) { finalScore = Mathf.RoundToInt(p.MaxX); winner = -1; SetState(State.RoundEnd); }
        else if (alive.Count == 1) {
            var w = alive[0];
            wins[w.Index]++;
            matchDistance[w.Index] += Mathf.RoundToInt(w.MaxX);
            winner = w.Index;
            w.Ctrl.Buzz(150, "MANCHE !");
            ShowDialog(w.Index, OutSkins.RandomRoundLine(slotSkin[w.Index]));
            WinnerBurst(w);
            SetState(State.RoundEnd);
            banner.text = $"<color=#FFE600>MANCHE POUR {PlayerName(w.Index)} !</color>";
        }
        // (plus de rétrécissement de l'écran à chaque élimination)
    }

    string PlayerName(int i) =>
        slots[i] == null ? $"JOUEUR {i + 1}"
        : slots[i].IsPhone ? slots[i].Name
        : slots[i].IsBot ? "BOT"
        : $"JOUEUR {i + 1}";

    // Comme SpeedRunners : à l'endroit où le joueur sort de l'écran, un cercle rouge puis une explosion en étoile
    IEnumerator EdgeBurst(OutPlayer p)
    {
        var C = new Vector2(.5f, .5f);
        Vector3 vp = cam.WorldToViewportPoint(p.transform.position + Vector3.up * .7f);
        var pos = new Vector2((Mathf.Clamp(vp.x, .04f, .96f) - .5f) * 1920f, (Mathf.Clamp(vp.y, .06f, .94f) - .5f) * 1080f);
        var root = OutArt.UIRect("Explosion bord", overlayUI, C, pos, new Vector2(10, 10));
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var ring = OutArt.UIImage("cercle", root, C, Vector2.zero, new Vector2(90, 90), OutArt.Red, OutArt.Circle).rectTransform;
        OutArt.UIImage("centre", ring, C, Vector2.zero, new Vector2(46, 46), OutArt.White, OutArt.Circle);
        var star = OutArt.UIRect("étoile", root, C, Vector2.zero, new Vector2(10, 10));
        for (int i = 0; i < 8; i++) {
            var spike = OutArt.UIImage("pointe", star, C, Vector2.zero, new Vector2(42, 150), i % 2 == 0 ? p.Color : OutArt.Black);
            spike.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
        }
        OutArt.UIImage("cœur", star, C, Vector2.zero, new Vector2(70, 70), OutArt.White, OutArt.Circle);
        star.gameObject.SetActive(false);

        float t = 0;
        while (t < .25f) { t += Time.unscaledDeltaTime; ring.localScale = Vector3.one * Mathf.Lerp(.3f, 1.4f, t / .25f); yield return null; }
        ring.gameObject.SetActive(false);
        star.gameObject.SetActive(true);
        t = 0;
        while (t < 1.3f) {
            t += Time.unscaledDeltaTime;
            star.localScale = Vector3.one * (t < .15f ? Mathf.Lerp(0, 1.25f, t / .15f) : Mathf.Lerp(1.25f, 1f, (t - .15f) * 4f));
            star.localRotation = Quaternion.Euler(0, 0, t * 60f);
            group.alpha = t < .9f ? 1f : Mathf.Lerp(1f, 0f, (t - .9f) / .4f);
            yield return null;
        }
        Destroy(root.gameObject);
    }

    // Départ : un grand faisceau lumineux balaie l'écran en diagonale (comme le « GO! » de SpeedRunners)
    IEnumerator GoSweep()
    {
        var band = OutArt.UIImage("Faisceau", overlayUI, new Vector2(.5f, .5f), new Vector2(-1700, 0), new Vector2(420, 2600), new Color(1, 1, 1, .85f));
        band.rectTransform.localRotation = Quaternion.Euler(0, 0, -28);
        OutArt.UIImage("bord", band.transform, new Vector2(.5f, .5f), new Vector2(230, 0), new Vector2(40, 2600), new Color(OutArt.Yellow.r, OutArt.Yellow.g, OutArt.Yellow.b, .9f));
        float t = 0;
        while (t < .45f) {
            t += Time.unscaledDeltaTime;
            band.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-1700f, 1700f, t / .45f), 0);
            yield return null;
        }
        Destroy(band.gameObject);
    }

    // Manche gagnée : éclat en étoile sur le gagnant (le dialogue s'affiche sur sa bande en bas)
    void WinnerBurst(OutPlayer w)
    {
        OutFx.Burst(w.transform.position + Vector3.up * .8f, w.Color, 30);
        OutFx.Burst(w.transform.position + Vector3.up * .8f, OutArt.Yellow, 20);
        OutFx.Shake(.4f);
    }

    // Élimination : case BD « OUT! ».
    // slowMo = la manche se termine : freeze frame 0,3 s puis ralenti (moment fort).
    // Sinon la course continue : juste le message, sans ralentir le jeu, en plus petit pour ne pas cacher l'action.
    IEnumerator OutSequence(OutPlayer p, bool slowMo)
    {
        OutFx.Shake(slowMo ? .8f : .35f);
        Vector3 sp = cam.WorldToViewportPoint(p.transform.position);
        var canvasRt = (RectTransform)outPanel.parent;
        float x = Mathf.Clamp(sp.x, .22f, .78f), y = Mathf.Clamp(sp.y, .3f, .7f);
        if (!slowMo) y = .78f;   // en haut, au-dessus de la course
        outPanel.anchoredPosition = new Vector2((x - .5f) * canvasRt.rect.width, (y - .5f) * canvasRt.rect.height);
        outPanel.GetComponentsInChildren<TextMeshProUGUI>().Last().text = Solo ? $"{Mathf.RoundToInt(p.MaxX)} M" : $"{PlayerName(p.Index)} ÉLIMINÉ !";
        outPanel.gameObject.SetActive(true);
        float size = slowMo ? 1f : .55f;
        outPanel.localScale = Vector3.one * .2f * size;
        if (slowMo) Time.timeScale = 0f;
        float t = 0;
        while (t < .3f) { t += Time.unscaledDeltaTime; outPanel.localScale = Vector3.one * Mathf.Lerp(.2f, 1.1f, t / .3f) * size; yield return null; }
        if (slowMo) Time.timeScale = .3f * GameSpeed;
        t = 0;
        while (t < .8f) { t += Time.unscaledDeltaTime; outPanel.localScale = Vector3.one * Mathf.Lerp(1.1f, 1f, t / .2f) * size; yield return null; }
        if (slowMo) Time.timeScale = GameSpeed;
        yield return new WaitForSecondsRealtime(slowMo ? 1f : .4f);
        outPanel.gameObject.SetActive(false);
    }

    void NextRoundOrEnd()
    {
        if (Solo) { EndMatch(); return; }
        if (winner >= 0 && wins[winner] >= WinsNeeded) { finalScore = matchDistance[winner]; EndMatch(); return; }
        StartRound();
    }

    // ---------- Fin de match + highscore Anatidae ----------
    void EndMatch()
    {
        Time.timeScale = 1;
        outPanel.gameObject.SetActive(false);
        centerTitle.gameObject.SetActive(false);
        if (Solo) {
            winner = players[0].Index;
            SetTitle((RectTransform)resultsTitle.transform.parent, OutRecords.Format(finalTime));
        } else {
            SetTitle((RectTransform)resultsTitle.transform.parent, $"{PlayerName(winner)} GAGNE !");
            slots[winner]?.Buzz(600, "VICTOIRE !");
        }
        resultsSkin.text = $"« {OutSkins.Names[(int)slotSkin[winner]]} »";

        // Classement du match : manches gagnées, puis distance
        int rank = 0;
        var ranking = players.OrderByDescending(p => wins[p.Index]).ThenByDescending(p => Solo ? finalScore : matchDistance[p.Index]);
        resultsBody.text = string.Join("\n", ranking.Select(p => {
            rank++;
            string hex = ColorUtility.ToHtmlStringRGB(p.Color);
            string stats = Solo
                ? $"TEMPS {OutRecords.Format(finalTime)}  ·  {p.ItemsUsed} OBJET{(p.ItemsUsed > 1 ? "S" : "")}"
                : $"{wins[p.Index]} MANCHE{(wins[p.Index] > 1 ? "S" : "")}  ·  {p.Tackles} TACLE{(p.Tackles > 1 ? "S" : "")}  ·  {p.BigAirs} GROS SAUT{(p.BigAirs > 1 ? "S" : "")}  ·  {p.SuperSpeeds} SUPER VITESSE{(p.SuperSpeeds > 1 ? "S" : "")}";
            return $"<color=#{hex}>{rank}.  {PlayerName(p.Index)}</color>  <size=70%>{OutSkins.Names[(int)slotSkin[p.Index]]}</size>\n<size=75%>{stats}</size>";
        }));
        UpdateRecordsText();

        // Podium : le skin du gagnant en grand, dans la moitié gauche de l'écran
        victory.Show(slotSkin[winner], OutArt.PlayerColors[winner]);
        dialog.gameObject.SetActive(false);
        victoryFull = OutSkins.WinLines[(int)slotSkin[winner]];
        victoryStart = Time.unscaledTime + .8f;   // la bulle commence après l'arrivée du podium
        victoryBubbleText.text = "";
        cam.transform.position = new Vector3(OutVictory.Spot.x + 4.6f, OutVictory.Spot.y + 3.6f, -10);
        cam.orthographicSize = 6.5f;
        SetState(State.MatchEnd);
        StartCoroutine(FetchScores());
    }

    void UpdateMatchEnd()
    {
        if (stateTime < 6f) return;   // écran de victoire
        var winCtrl = winner >= 0 ? slots[winner] : null;
        resultsUI.gameObject.SetActive(false);
        hudUI.gameObject.SetActive(false);
        ClearWorld();
        // Course : pas de record à enregistrer, retour à l'accueil
        if (!Solo || finalTime <= 0) { SetState(State.Attract); return; }

        // Contre-la-montre : le temps entre-t-il dans le top 10 de la borne ?
        bool canSave = OutRecords.Fetched && OutRecords.IsTop10(finalTime);
        if (canSave && winCtrl != null && winCtrl.IsPhone) {
            // le pseudo a déjà été saisi sur le téléphone : on enregistre directement
            StartCoroutine(SaveThenShow(winCtrl.Name.Replace('_', ' ').Trim().PadRight(3, '_'), finalTime));
            scoresPhase = 0;
        }
        else if (canSave) {
            // saisie du nom avec les commandes du joueur (nos écrans, à la place de ceux du prefab Anatidae)
            var c = winCtrl ?? locals[0];
            scores.BeginNameEntry(c, $"{PlayerName(winner)}  <size=70%>{OutSkins.Names[(int)slotSkin[winner]]}</size>", OutRecords.Format(finalTime),
                portraits.Get(winner), OutArt.PlayerColors[winner], HighscoreManager.PlayerName,
                name => { HighscoreManager.PlayerName = name; StartCoroutine(SaveThenShow(name, finalTime)); });
            scoresPhase = 0;
        }
        else { scoresPhase = 2; scores.ShowBoard(OutRecords.Times, null, 0); }
        state = State.Scores; stateTime = 0;
    }

    IEnumerator SaveThenShow(string name, float time)
    {
        yield return OutRecords.Send(name, time);   // envoie puis relit les records
        scores.ShowBoard(OutRecords.Times, name, (float)System.Math.Round(time, 2));
        scoresPhase = 2; stateTime = 0;
    }

    void UpdateScores()
    {
        if (scoresPhase != 2) return;   // 0 = saisie ou envoi en cours
        if (stateTime > 8f || (stateTime > 1.5f && AllControllers().Any(c => c.AnyDown))) {
            scores.HideAll();
            SetState(State.Attract);
        }
    }

    void ClearWorld()
    {
        foreach (var p in players) if (p) Destroy(p.gameObject);
        players.Clear();
        bots.Clear();
        level.Clear();
        OutFx.ClearAll();
        if (victory != null) victory.Hide();
        foreach (Transform c in bg) Destroy(c.gameObject);
        Time.timeScale = 1;
    }

    // ---------- Caméra : suit le leader le long du circuit, et garde à l'écran ceux qui sont à son niveau ----------
    void UpdateCamera()
    {
        var alive = players.Where(p => p.Alive).ToList();
        float dt = Time.deltaTime;
        float halfW = ortho * cam.aspect;
        if (alive.Count > 0 && state != State.Countdown) {
            // Suit le leader le long du circuit. Un « guide » avance à une vitesse minimale qui augmente :
            // si le leader traîne, la caméra suit le guide et il finit par sortir de l'écran.
            // Leader de la caméra, avec une marge : on ne change que si un autre a vraiment pris l'avantage (> 3 m).
            // Sinon, quand deux joueurs prennent deux chemins au même niveau, la caméra sautait de l'un à l'autre.
            var byProgress = alive.OrderByDescending(p => p.Progress).ToList();
            if (camLeader == null || !camLeader.Alive || byProgress[0].Progress > camLeader.Progress + 3f) camLeader = byProgress[0];
            var leader = camLeader;
            var ordered = new List<OutPlayer> { leader };
            ordered.AddRange(byProgress.Where(p => p != leader));
            Vector2 lp = leader.transform.position;
            Vector2 anchor = lp;   // ce que la caméra doit absolument montrer
            if (state == State.Play && !Solo) {   // en contre-la-montre, la caméra suit simplement le coureur
                float minSpeed = Mathf.Min(2f + roundTime * .03f, 7f);
                if (leader.Progress >= guideProgress) { guide = lp; guideProgress = leader.Progress; }
                else { guide = map.Advance(guide, minSpeed * dt); guideProgress += minSpeed * dt; anchor = guide; }
            }
            // direction « vers l'avant » lissée : pas d'à-coup dans les virages du circuit
            smoothFwd = Vector2.Lerp(smoothFwd, map.Forward(anchor), 1f - Mathf.Exp(-3f * dt)).normalized;
            Vector2 look = anchor + Vector2.up + smoothFwd * halfW * .2f;   // on voit un peu plus loin devant

            // Cadre le leader puis les autres dans l'ordre de la course, tant que ça tient dans le zoom maximum.
            // Ceux qui ne tiennent plus ne sont plus « cadrés » : s'ils sortent de l'écran, ils sont OUT.
            // La caméra reste centrée sur le joueur en tête (point « look »). Elle dézoome autour de lui
            // pour garder les autres, jusqu'au zoom maximum ; ceux qui restent trop loin ne sont plus cadrés.
            // (dans la zone jouable : la bordure rouge réduit ce que la caméra peut garder)
            float maxHalfH = ortho * MaxZoomOut * playArea - 1.5f, maxHalfW = ortho * MaxZoomOut * cam.aspect * playArea - 2f;
            // Plan large : on ajoute le leader puis les autres dans l'ordre de la course, tant que la boîte qui les
            // contient tous tient dans le zoom maximum (la caméra se place AU MILIEU, pas autour du seul leader).
            // Ceux qui ne tiennent plus ne sont plus « cadrés » : s'ils sortent de l'écran, ils sont OUT.
            framed.Clear();
            Vector2 min = look, max = look;
            foreach (var p in ordered) {
                Vector2 pp = (Vector2)p.transform.position + Vector2.up * .7f;
                Vector2 nmin = Vector2.Min(min, pp), nmax = Vector2.Max(max, pp);
                bool fits = (nmax.x - nmin.x) <= 2f * maxHalfW && (nmax.y - nmin.y) <= 2f * maxHalfH;
                if (fits || (p == leader && anchor == lp)) {   // le leader est toujours cadré (sauf si le guide le distance)
                    framed.Add(p);
                    min = nmin; max = nmax;
                }
            }
            // centre du groupe, un peu tiré vers le leader (comme SpeedRunners, le leader reste vers le bord avant)
            Vector2 center = Vector2.Lerp((min + max) / 2f, look, .25f);
            float needH = Mathf.Max(Mathf.Abs(max.y - center.y), Mathf.Abs(min.y - center.y));
            float needW = Mathf.Max(Mathf.Abs(max.x - center.x), Mathf.Abs(min.x - center.x));
            float need = Mathf.Max(needH + 2.5f, (needW + 3f) / cam.aspect) / playArea;
            viewOrtho = Mathf.Clamp(need, ortho, ortho * MaxZoomOut);
            Vector2 pos = Vector2.SmoothDamp(new Vector2(camX, camY), center, ref camVel, .2f, Mathf.Infinity, dt);
            camX = pos.x; camY = pos.y;
        }
        else { viewOrtho = ortho; framed.Clear(); foreach (var p in alive) framed.Add(p); }
        // dézoom rapide (on ne perd personne), rezoom lent (pas d'effet « pompe »)
        float zoomTime = viewOrtho > cam.orthographicSize ? .25f : .9f;
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, viewOrtho, ref zoomVel, zoomTime, Mathf.Infinity, Time.unscaledDeltaTime);
        Vector2 shake = Random.insideUnitCircle * OutFx.ShakeAmount;
        cam.transform.position = new Vector3(camX + shake.x, camY + shake.y, -10);
        UpdateBackground(halfW);
        UpdateShrinkBands();
        if (state != State.Play) foreach (var m in edgeMarkers.Values) m.gameObject.SetActive(false);
        vignette.color = new Color(OutArt.Red.r, OutArt.Red.g, OutArt.Red.b, danger * .75f);
        dangerMark.gameObject.SetActive(danger > .3f && Mathf.PingPong(Time.unscaledTime * 4f, 1f) > .3f);
    }

    // ---------- Décor : fond désert en parallaxe (OutDesert) ----------
    // L'ancienne ville rouge n'est plus créée quand le fond désert est disponible.
    void ResetBackground()
    {
        foreach (Transform c in bg) Destroy(c.gameObject);
        if (desert != null) return;
        bgCursor = -40f;
        float end = map.D.width * .5f + 40f;   // parallaxe 0,5 : la moitié de la largeur de la carte suffit
        while (bgCursor < end) {
            float w = Random.Range(3f, 7f), top = Random.Range(-1f, 6f);
            var b = OutArt.OutlinedBox("Immeuble", bg, new Vector2(bgCursor + w / 2f, top - 15f), new Vector2(w, 30f), OutArt.Red, -15, .12f, 0);
            for (float wy = top - 1.2f; wy > top - 8f; wy -= 1.4f)
                for (float wx = -w / 2f + .8f; wx < w / 2f - .5f; wx += 1.3f)
                    if (Random.value < .55f) OutArt.Box("fenêtre", b, new Vector2(wx, wy - (top - 15f)), new Vector2(.35f, .5f), OutArt.Black, -14);
            if (Random.value < .3f) {
                var dots = OutArt.SpriteObj("Trame", bg, OutArt.Halftone, new Vector2(bgCursor, Random.Range(4f, 9f)), Random.Range(1.2f, 2f), OutArt.Red, -20);
                dots.transform.rotation = Quaternion.Euler(0, 0, 180);
            }
            bgCursor += w + Random.Range(-.3f, .8f);
        }
    }

    void UpdateBackground(float halfW)
    {
        if (desert != null) desert.Follow(cam, camX);
        else bg.position = new Vector3(camX * .5f, camY * .75f, 0);
    }

    // ---------- HUD ----------
    void UpdateHud()
    {
        foreach (var p in players) {
            var c = cards[p.Index];
            for (int s = 0; s < 4; s++) c.boost[s].fillAmount = Mathf.Clamp01(p.Boost * 4f - s);
            for (int d = 0; d < 3; d++) c.dots[d].color = d < wins[p.Index] ? OutArt.Yellow : OutArt.White;
            c.crates.SetActive(p.Item == OutItem.Crates);
            c.hook.SetActive(p.Item == OutItem.GoldHook);
            c.shield.SetActive(p.Item == OutItem.Shield);
            if (!p.Alive) { c.dangerTag.SetActive(false); c.outline.color = OutArt.Black; }
            c.root.GetComponent<CanvasGroup>().alpha = p.Alive ? 1f : .45f;
        }
        if (Solo && players.Count > 0) {
            // chrono en grand en haut à droite, record de la borne en dessous
            distanceText.text = OutRecords.Format(state == State.RoundEnd || state == State.MatchEnd ? finalTime : roundTime);
            recordText.text = OutRecords.Best != null ? $"RECORD : {OutRecords.Best}" : "PREMIER RECORD À FAIRE !";
        }
    }

    // ---------- Construction de l'UI ----------
    void BuildUI()
    {
        var canvasGo = new GameObject("UI OUT!", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // sous l'interface Anatidae (saisie du nom, highscores)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var root = canvasGo.transform;
        var C = new Vector2(.5f, .5f);

        // Accueil : scène animée dans le monde (OutAttract) + logo, slogan, bouton, bandeau du bas et QR code
        attractUI = Stretch("Attract", root);
        attractLogo = OutArt.UITitle("OUT!", attractUI, new Vector2(.5f, 1), new Vector2(0, -235), 360, OutArt.White, OutArt.Red);
        attractLogo.localRotation = Quaternion.Euler(0, 0, -5f);
        var tagline = OutArt.UIPanel("Slogan", attractUI, new Vector2(.5f, 1), new Vector2(0, -470), new Vector2(860, 84), OutArt.Black, 0, 10);
        tagline.localRotation = Quaternion.Euler(0, 0, 2f);
        OutArt.UIText("COURS  ·  ACCROCHE-TOI  ·  ÉJECTE-LES", tagline, C, new Vector2(0, -2), new Vector2(840, 84), 62, OutArt.Yellow, true);
        attractPress = OutArt.UIPanel("Appuie", attractUI, new Vector2(.5f, 0), new Vector2(0, 165), new Vector2(760, 96), OutArt.Red, 7, 12);
        OutArt.UIText("APPUIE SUR UN BOUTON !", attractPress, C, new Vector2(0, -2), new Vector2(740, 96), 70, OutArt.White, true, .3f);
        OutArt.UIImage("Bandeau", attractUI, new Vector2(.5f, 0), new Vector2(0, 32), new Vector2(1920, 64), OutArt.Black);
        attractBar = OutArt.UIText("", attractUI, new Vector2(.5f, 0), new Vector2(0, 32), new Vector2(1900, 64), 38, OutArt.White, false);
        UpdateAttractBar();
        attractQr = OutArt.UIPanel("QR", attractUI, new Vector2(1, 0), new Vector2(-200, 330), new Vector2(300, 370), OutArt.White, 6, 12);
        attractQr.localRotation = Quaternion.Euler(0, 0, 3f);
        OutArt.UIText("JOUE AVEC\nTON TÉLÉPHONE !", attractQr, new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(290, 80), 38, OutArt.Black, true);
        attractQrImage = QrImage(attractQr, new Vector2(0, -10), 240);
        attractQrImage.gameObject.SetActive(true);   // QrImage() le crée masqué : ici c'est l'encadré entier qui s'affiche ou non
        attractRoom = OutArt.UIText("", attractQr, new Vector2(.5f, 0), new Vector2(0, 26), new Vector2(290, 40), 26, OutArt.Red, false);
        attractQr.gameObject.SetActive(false);

        // Sélection des joueurs : 4 cases BD
        selectUI = Stretch("Sélection", root);
        OutArt.UIImage("fond", selectUI, C, Vector2.zero, new Vector2(1920, 1080), OutArt.Yellow);
        var trame = OutArt.UIImage("trame", selectUI, new Vector2(1, 1), new Vector2(-300, -250), new Vector2(900, 900), OutArt.Red, OutArt.Halftone);
        trame.transform.rotation = Quaternion.Euler(0, 0, 180);
        OutArt.UITitle("QUI COURT ?", selectUI, new Vector2(.5f, 1), new Vector2(0, -115), 140, OutArt.White, OutArt.Red);
        for (int i = 0; i < MaxPlayers; i++) {
            var s = new SelectSlot();
            s.panel = OutArt.UIPanel("Case J" + (i + 1), selectUI, C, new Vector2(-705 + i * 470, 40), new Vector2(420, 470), OutArt.White, 8, 14);
            s.panel.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 1.5f : -1.5f);
            OutArt.UIImage("bandeau", s.panel, new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(420, 84), OutArt.PlayerColors[i]);
            OutArt.UIText($"JOUEUR {i + 1}", s.panel, new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(400, 84), 66, OutArt.White, true, .25f);
            s.status = OutArt.UIText("", s.panel, C, new Vector2(0, 70), new Vector2(400, 200), 52, OutArt.Black, true);
            s.qr = QrImage(s.panel, new Vector2(0, -105), 190);
            // portrait du perso choisi (contour noir)
            var frame = OutArt.UIPanel("Cadre portrait", s.panel, C, new Vector2(0, -50), new Vector2(210, 210), OutArt.Black, 6, 8);
            s.portrait = QrImage(frame, Vector2.zero, 210);
            s.portrait.gameObject.name = "Portrait";
            frame.gameObject.SetActive(false);
            s.who = OutArt.UIText("", s.panel, new Vector2(.5f, 0), new Vector2(0, 42), new Vector2(400, 70), 28, OutArt.Black, false);
            selectSlots[i] = s;
        }
        var legend = OutArt.UIPanel("Commandes", selectUI, new Vector2(.5f, 0), new Vector2(0, 165), new Vector2(1700, 70), OutArt.Black, 0, 10);
        OutArt.UIText("<color=#FFE600>B1</color> SAUT    <color=#FFE600>B2</color> GRAPPIN (MAINTENIR)    <color=#FFE600>B3</color> BOOST / OBJET    <color=#FFE600>BAS</color> GLISSADE    <color=#FFE600>« »</color> PERSO      <color=#999999>CLAVIER  J1 : ZQSD + F G H   J2 : FLÈCHES + PAVÉ 1 2 3</color>",
            legend, C, Vector2.zero, new Vector2(1680, 70), 28, OutArt.White, false);
        selectTimer = OutArt.UIText("", selectUI, new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(1800, 60), 48, OutArt.Black, true);
        var modePanel = OutArt.UIPanel("Mode", selectUI, new Vector2(.5f, 1), new Vector2(0, -232), new Vector2(1240, 56), OutArt.Black, 0, 8);
        selectMode = OutArt.UIText("", modePanel, C, Vector2.zero, new Vector2(1220, 56), 40, OutArt.White, true);

        // HUD en jeu
        hudUI = Stretch("HUD", root);
        vignette = OutArt.UIImage("Vignette danger", hudUI, new Vector2(0, .5f), new Vector2(260, 0), new Vector2(520, 1080), Color.clear, OutArt.GradientH);
        dangerMark = OutArt.UIText("!", hudUI, new Vector2(0, .5f), new Vector2(90, 0), new Vector2(160, 300), 260, OutArt.Yellow, true, .3f);
        for (int i = 0; i < MaxPlayers; i++) cards[i] = BuildCard(i);
        // Bordure rouge du rétrécissement (gauche, droite, haut, bas), avec un trait noir côté intérieur
        var red = new Color(OutArt.Red.r, OutArt.Red.g, OutArt.Red.b, .6f);
        shrinkBands = new RectTransform[8];
        Vector2[] anchors = { new(0, .5f), new(1, .5f), new(.5f, 1), new(.5f, 0) };
        for (int b = 0; b < 4; b++) {
            shrinkBands[b] = OutArt.UIImage("Bordure", hudUI, anchors[b], Vector2.zero, Vector2.zero, red).rectTransform;
            shrinkBands[b + 4] = OutArt.UIImage("Bord", hudUI, anchors[b], Vector2.zero, Vector2.zero, OutArt.Black).rectTransform;
        }
        foreach (var band in shrinkBands) band.SetAsFirstSibling();   // sous les cartes et le bandeau
        // Marqueurs « hors écran » : portrait + compte à rebours, posés au bord, du côté du joueur
        for (int i = 0; i < MaxPlayers; i++) {
            var m = OutArt.UIPanel("Hors écran J" + (i + 1), hudUI, new Vector2(.5f, .5f), Vector2.zero, new Vector2(96, 96), OutArt.PlayerColors[i], 6, 8);
            var markerImg = QrImage(m, Vector2.zero, 96);
            markerImg.gameObject.name = "Portrait";
            markerImg.gameObject.SetActive(true);
            OutArt.UIText("2", m, new Vector2(.5f, .5f), Vector2.zero, new Vector2(96, 96), 80, OutArt.White, true, .3f).gameObject.name = "Compte";
            m.gameObject.SetActive(false);
            edgeMarkers[i] = m;
        }

        var bannerPanel = OutArt.UIPanel("Bandeau", hudUI, new Vector2(.5f, 1), new Vector2(0, -175), new Vector2(980, 62), OutArt.Black, 0, 8);
        banner = OutArt.UIText("", bannerPanel, C, Vector2.zero, new Vector2(960, 62), 44, OutArt.White, true);
        distanceText = OutArt.UIText("0 M", hudUI, new Vector2(1, 1), new Vector2(-260, -70), new Vector2(480, 120), 110, OutArt.White, true, .3f);
        recordText = OutArt.UIText("", hudUI, new Vector2(1, 1), new Vector2(-260, -140), new Vector2(480, 40), 30, OutArt.Black, false);

        // Overlays : compte à rebours, case « OUT! »
        overlayUI = Stretch("Overlay", root);
        centerTitle = OutArt.UITitle("3", overlayUI, C, new Vector2(0, 40), 300, OutArt.White, OutArt.Red);
        centerTitle.gameObject.SetActive(false);
        outPanel = OutArt.UIPanel("Case OUT", overlayUI, C, Vector2.zero, new Vector2(640, 360), OutArt.White, 10, 18);
        outPanel.localRotation = Quaternion.Euler(0, 0, -6f);
        OutArt.UIImage("trame", outPanel, C, Vector2.zero, new Vector2(640, 360), new Color(OutArt.Red.r, OutArt.Red.g, OutArt.Red.b, .35f), OutArt.Halftone);
        OutArt.UITitle("OUT!", outPanel, C, new Vector2(0, 30), 250, OutArt.White, OutArt.Red);
        var tag = OutArt.UIPanel("Bandeau", outPanel, new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(560, 70), OutArt.Black, 0, 0);
        OutArt.UIText("JOUEUR 2 ÉLIMINÉ !", tag, C, Vector2.zero, new Vector2(540, 70), 50, OutArt.Yellow, true);
        outPanel.gameObject.SetActive(false);

        // Mini-dialogue de victoire de manche : portrait + nom + bulle (comme dans SpeedRunners)
        dialog = OutArt.UIRect("Dialogue", overlayUI, new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(1300, 230));
        // bande lumineuse pleine largeur derrière le dialogue (le « Winner! » de SpeedRunners, en version B4)
        OutArt.UIImage("Bande", dialog, new Vector2(.5f, .5f), new Vector2(0, -6), new Vector2(2400, 210), OutArt.Black);
        OutArt.UIImage("Bande lumière", dialog, new Vector2(.5f, .5f), new Vector2(0, -6), new Vector2(2400, 190), OutArt.White);
        OutArt.UIImage("Bande jaune", dialog, new Vector2(.5f, .5f), new Vector2(0, -6), new Vector2(2400, 70), OutArt.Yellow);
        OutArt.UIText("MANCHE !", dialog, new Vector2(1, .5f), new Vector2(150, -8), new Vector2(300, 200), 100, OutArt.Red, true, .25f)   // dans la marge droite
            .transform.localRotation = Quaternion.Euler(0, 0, 4);
        var pf = OutArt.UIPanel("Cadre", dialog, new Vector2(0, .5f), new Vector2(115, 0), new Vector2(220, 220), OutArt.Red, 8, 12);
        dialogFrame = pf.Find("fill").GetComponent<Image>();
        dialogPortrait = QrImage(pf, Vector2.zero, 200);
        dialogPortrait.gameObject.SetActive(true);
        var bubble = OutArt.UIPanel("Bulle", dialog, new Vector2(0, .5f), new Vector2(760, 10), new Vector2(980, 170), OutArt.White, 7, 12);
        var tail = OutArt.UIImage("Pointe", bubble, new Vector2(0, .5f), new Vector2(-14, -10), new Vector2(40, 40), OutArt.White);
        tail.transform.localRotation = Quaternion.Euler(0, 0, 45);
        dialogText = OutArt.UIText("", bubble, C, new Vector2(0, -6), new Vector2(930, 150), 46, OutArt.Black, true);
        dialogText.textWrappingMode = TextWrappingModes.Normal;
        var nameTag = OutArt.UIPanel("Nom", dialog, new Vector2(0, 1), new Vector2(420, -4), new Vector2(380, 56), OutArt.Black, 0, 6);
        nameTag.localRotation = Quaternion.Euler(0, 0, 2);
        dialogName = OutArt.UIText("", nameTag, C, Vector2.zero, new Vector2(370, 56), 40, OutArt.Yellow, true);
        dialog.gameObject.SetActive(false);

        // Écran de victoire : à gauche le podium (dans le monde, voir OutVictory), à droite la case BD des classements
        resultsUI = Stretch("Résultats", root);
        var resTitle = OutArt.UITitle("", resultsUI, new Vector2(0, 1), new Vector2(500, -105), 120, OutArt.White, OutArt.Red);
        resultsTitle = resTitle.GetComponentsInChildren<TextMeshProUGUI>()[0];
        resultsSkin = OutArt.UIText("", resultsUI, new Vector2(0, 1), new Vector2(500, -205), new Vector2(900, 70), 60, OutArt.Black, true);
        var res = OutArt.UIPanel("Case résultats", resultsUI, new Vector2(1, .5f), new Vector2(-470, -20), new Vector2(820, 900), OutArt.White, 10, 18);
        res.localRotation = Quaternion.Euler(0, 0, -1.5f);
        OutArt.UIText("CLASSEMENT DU MATCH", res, new Vector2(.5f, 1), new Vector2(0, -50), new Vector2(780, 60), 58, OutArt.Red, true);
        resultsBody = OutArt.UIText("", res, new Vector2(.5f, 1), new Vector2(0, -275), new Vector2(760, 360), 38, OutArt.Black, true, 0, TextAlignmentOptions.Top);
        OutArt.UIImage("séparation", res, new Vector2(.5f, 1), new Vector2(0, -478), new Vector2(720, 6), OutArt.Black);
        OutArt.UIText("MEILLEURS TEMPS (CONTRE LA MONTRE)", res, new Vector2(.5f, 1), new Vector2(0, -520), new Vector2(780, 60), 58, OutArt.Red, true);
        resultsRecords = OutArt.UIText("", res, new Vector2(.5f, 1), new Vector2(0, -715), new Vector2(760, 320), 40, OutArt.Black, true, 0, TextAlignmentOptions.Top);
        // bulle de la réplique de victoire, à droite de la tête du gagnant
        victoryBubble = OutArt.UIPanel("Bulle victoire", resultsUI, new Vector2(0, 0), new Vector2(860, 700), new Vector2(360, 150), OutArt.White, 6, 10);
        victoryBubble.localRotation = Quaternion.Euler(0, 0, 3);
        var vTail = OutArt.UIImage("Pointe", victoryBubble, new Vector2(0, .5f), new Vector2(-12, -20), new Vector2(36, 36), OutArt.White);
        vTail.transform.localRotation = Quaternion.Euler(0, 0, 45);
        victoryBubbleText = OutArt.UIText("", victoryBubble, C, Vector2.zero, new Vector2(330, 135), 34, OutArt.Black, true);
        victoryBubbleText.textWrappingMode = TextWrappingModes.Normal;

        // écrans de fin (saisie du nom, records) par-dessus le reste
        scores = new GameObject("Écrans de fin").AddComponent<OutScores>();
        scores.Build(root);

        hudUI.gameObject.SetActive(false);
        selectUI.gameObject.SetActive(false);
        resultsUI.gameObject.SetActive(false);
    }

    static RawImage QrImage(Transform parent, Vector2 pos, float size)
    {
        var qr = new GameObject("QR code", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        var rt = (RectTransform)qr.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(size, size);
        qr.raycastTarget = false;
        qr.gameObject.SetActive(false);
        return qr;
    }

    Card BuildCard(int i)
    {
        var c = new Card();
        var color = OutArt.PlayerColors[i];
        c.root = OutArt.UIPanel("Carte J" + (i + 1), hudUI, new Vector2(0, 1), new Vector2(255 + i * 470, -80), new Vector2(430, 112), OutArt.White, 6, 10);
        c.root.gameObject.AddComponent<CanvasGroup>();
        c.outline = c.root.Find("outline").GetComponent<Image>();
        var portrait = OutArt.UIPanel("portrait", c.root, new Vector2(0, .5f), new Vector2(60, 0), new Vector2(84, 84), color, 5, 0);
        c.portrait = QrImage(portrait, Vector2.zero, 84);   // portrait du skin (rempli au début du match)
        c.portrait.gameObject.name = "Portrait";
        OutArt.UIText("P" + (i + 1), portrait, new Vector2(0, 0), new Vector2(16, 12), new Vector2(40, 30), 26, OutArt.White, true, .3f);
        c.name = OutArt.UIText("JOUEUR " + (i + 1), c.root, new Vector2(0, 1), new Vector2(200, -28), new Vector2(170, 40), 30, OutArt.Black, false, 0, TextAlignmentOptions.Left);
        c.name.enableAutoSizing = true; c.name.fontSizeMin = 14; c.name.fontSizeMax = 30;   // nom + skin doivent tenir
        for (int s = 0; s < 4; s++) {
            var seg = OutArt.UIPanel("boost" + s, c.root, new Vector2(0, .5f), new Vector2(145 + s * 46, -2), new Vector2(40, 18), new Color(.85f, .85f, .85f), 3, 0);
            var fill = OutArt.UIImage("plein", seg, new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 18), color, OutArt.Square);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            c.boost[s] = fill;
        }
        OutArt.UIText("BOOST", c.root, new Vector2(0, 0), new Vector2(145, 24), new Vector2(80, 24), 18, OutArt.Black, false, 0, TextAlignmentOptions.Left);
        for (int d = 0; d < 3; d++) {
            OutArt.UIImage("contour", c.root, new Vector2(0, 0), new Vector2(230 + d * 30, 26), new Vector2(26, 26), OutArt.Black, OutArt.Circle);
            c.dots[d] = OutArt.UIImage("manche", c.root, new Vector2(0, 0), new Vector2(230 + d * 30, 26), new Vector2(18, 18), OutArt.White, OutArt.Circle);
        }
        var slot = OutArt.UIPanel("Objet", c.root, new Vector2(1, .5f), new Vector2(-52, 0), new Vector2(80, 80), OutArt.Yellow, 5, 0);
        c.crates = OutArt.UIPanel("caisse", slot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46), OutArt.White, 4, 0).gameObject;
        foreach (int r in new[] { 45, -45 }) {
            var bar = OutArt.UIImage("x", c.crates.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 6), OutArt.Black);
            bar.transform.localRotation = Quaternion.Euler(0, 0, r);
        }
        var hook = OutArt.UIText("J", slot, new Vector2(.5f, .5f), new Vector2(0, -4), new Vector2(80, 80), 74, OutArt.Hex("#FFC300"), true, .3f);
        hook.transform.localRotation = Quaternion.Euler(0, 0, -15);
        c.hook = hook.gameObject;
        var sh = OutArt.UIImage("bouclier contour", slot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 60), OutArt.Black, OutArt.Circle);
        OutArt.UIImage("bouclier", sh.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(48, 48), OutArt.Blue, OutArt.Circle);
        c.shield = sh.gameObject;
        var dtag = OutArt.UIPanel("DANGER", c.root, new Vector2(1, 0), new Vector2(-60, -18), new Vector2(150, 40), OutArt.Red, 4, 0);
        dtag.localRotation = Quaternion.Euler(0, 0, -6);
        OutArt.UIText("DANGER !", dtag, new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 40), 32, OutArt.White, true);
        c.dangerTag = dtag.gameObject;
        c.dangerTag.SetActive(false);
        c.root.gameObject.SetActive(false);
        return c;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Fill(rt);
        return rt;
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void SetTitle(RectTransform title, string text)
    {
        foreach (var t in title.GetComponentsInChildren<TextMeshProUGUI>(true)) t.text = text;
    }
}
