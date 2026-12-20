/*
 ToyPhones — manettes téléphone pour le proto 2,5D (11/12/2026).
 Reprend le serveur d'OUT! lite (dépôt : serveur-manettes/, « npm start », port 8080) et son client Unity OutPhones
 (Assets/OUT/Scripts/OutPhones.cs, WebSocket .NET dans l'éditeur, jslib en WebGL).
 • Le premier téléphone qui rejoint pilote J1, le second J2 (J2 est ajouté tout seul, mode coop).
 • Ses commandes passent par les mêmes entrées que la borne (P1_Horizontal, P1_B1…) : Proto25DPlayer et les écrans
   les lisent via ToyPhones.Axis / Button / ButtonDown. Joystick bas = glissade, B1 saut, B2 grappin, B3 boost.
 • Le téléphone vibre quand son jouet prend un coup, et affiche « J1 » ou « J2 » dans la couleur du joueur.
 • Tant qu'une place est libre et que le serveur répond, un QR code s'affiche en bas à droite.
 Sans serveur, rien ne change : le jeu se joue au clavier ou à la borne.
*/
using UnityEngine;

public class ToyPhones : MonoBehaviour
{
    public static readonly PhoneController[] Slots = new PhoneController[2];
    static readonly Color[] SlotCol = { new Color(1f, .42f, .52f), new Color(.30f, .78f, 1f) };
    public static bool ShowQr = true;
    static ToyPhones instance;
    readonly int[] lastHp = { -1, -1 };
    readonly Transform[] lastAim = new Transform[2]; readonly float[] aimBuzzAt = { -9f, -9f }; readonly bool[] wasGrap = new bool[2];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        instance = new GameObject("Manettes_Telephone").AddComponent<ToyPhones>(); DontDestroyOnLoad(instance.gameObject);   // se branche dès qu'un jouet du proto existe
    }

    OutPhones hooked;
    void OnDisable() { if (hooked) { hooked.Joined -= OnJoined; hooked.Left -= OnLeft; hooked.Command -= OnCommand; hooked = null; } }

    // commandes des écrans du téléphone (pick, ready, go, pause, resume, quit, next, name, son) -> ToyScreens
    void OnCommand(int id, string c, string v)
    {
        for (int i = 0; i < Slots.Length; i++)
            if (Slots[i] != null && Slots[i].Connected && Slots[i].Id == id) { ToyScreens.Phone(i, c, v); return; }
    }

    void OnJoined(PhoneController pc)
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i] != null && Slots[i].Connected) continue;
            Slots[i] = pc;
            pc.SetSlot(i, SlotCol[i], "J" + (i + 1));
            pc.Buzz(120, "Tu es J" + (i + 1) + " !");
            // J2 n'entre en jeu que par le lobby (mode COOP / OUT!) : pas pendant une partie solo, ni dans le dos du mode choisi
            if (i == 1 && ToyPartyManager.Instance && ToyScreens.Current == ToyScreens.Screen.Persos && ToyPartyManager.Instance.mode != ToyPartyManager.Mode.Solo) ToyPartyManager.Instance.EnsurePlayer2();
            ToyPartyManager.Notify($"{(string.IsNullOrEmpty(pc.Name) ? "Téléphone" : pc.Name.ToUpper())} REJOINT EN J{i + 1}");
            return;
        }
        pc.SetSlot(-1, Color.gray, "Complet");
    }
    void OnLeft(PhoneController pc)
    {
        for (int i = 0; i < Slots.Length; i++) if (Slots[i] == pc) Slots[i] = null;
    }

    void Update()
    {
        if (Proto25DPlayer.All.Count == 0) return;
        if (!OutPhones.Instance) gameObject.AddComponent<OutPhones>();
        if (hooked != OutPhones.Instance) { OnDisable(); hooked = OutPhones.Instance; hooked.Joined += OnJoined; hooked.Left += OnLeft; hooked.Command += OnCommand; }
        if (Time.unscaledTime >= nextState && OutPhones.Online) { nextState = Time.unscaledTime + 0.2f; SendStates(); }
        // vibration quand le jouet du téléphone perd un point de vie
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || p.playerIndex > 1) continue;
            int i = p.playerIndex;
            if (lastHp[i] >= 0 && p.hp < lastHp[i] && Slots[i] != null) Slots[i].Buzz(250, "Aïe !");
            lastHp[i] = p.hp;
            // grappin : petit tic quand une cible se verrouille, coup plus franc à l'accroche
            var aim = p.IsFiring || p.IsGrappling ? null : p.AimTarget;
            if (aim && aim != lastAim[i] && Time.unscaledTime - aimBuzzAt[i] > 0.5f && Slots[i] != null && Slots[i].Connected) { Slots[i].Buzz(25, "vise"); aimBuzzAt[i] = Time.unscaledTime; }
            lastAim[i] = aim;
            bool grap = p.IsGrappling && p.Anchor;
            if (grap && !wasGrap[i] && Slots[i] != null && Slots[i].Connected) Slots[i].Buzz(60, "accroche");
            wasGrap[i] = grap;
        }
    }

    // ------------------------------------------------------------------ état du jeu envoyé aux téléphones (5 fois par seconde)
    // { t:"state", id, s:"titre|persos|jeu|pause|fin|nom|scores", me:{perso,hp,max,ready}, time, total, keys, keysTotal,
    //   panic, players:[{j,perso,ready,hp,out}], score, win } — la page du téléphone en déduit l'écran à montrer.
    float nextState; ToyHud hud;
    public static string PersoId(Proto25DPlayer p)
    {
        var sk = p ? p.GetComponent<ToySkin>() : null;
        string n = (sk ? sk.Nom : "Cosmo").ToLowerInvariant();
        return n.Contains("clic") ? "clic" : n.Contains("duck") || n.Contains("kwak") ? "kwak" : n.Contains("banan") ? "banane" : "cosmo";
    }
    static string F(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    void SendStates()
    {
        if (!hud) hud = FindFirstObjectByType<ToyHud>();
        var pm = ToyPartyManager.Instance;
        string s = ToyScreens.Current.ToString().ToLowerInvariant();
        float total = hud ? hud.totalSeconds : 300f, rest = ToyHud.Remaining;
        int kg = 0, kt = 0; foreach (var k in ToyKey.Count.Values) { kg += k.got; kt += k.total; }
        // joueurs : en jeu d'abord, puis éliminés (ordre du classement de l'écran d'arrivée)
        var list = new System.Collections.Generic.List<Proto25DPlayer>();
        foreach (var p in Proto25DPlayer.All) if (p && p.playerIndex < Slots.Length) list.Add(p);
        bool Out(Proto25DPlayer p) => (pm && pm.IsOut(p)) || p.hp <= 0;
        list.Sort((a, b) => Out(a) != Out(b) ? (Out(a) ? 1 : -1) : a.playerIndex.CompareTo(b.playerIndex));
        var sb = new System.Text.StringBuilder("[");
        foreach (var p in list)
        {
            if (sb.Length > 1) sb.Append(',');
            sb.Append($"{{\"j\":{p.playerIndex},\"perso\":\"{PersoId(p)}\",\"ready\":{(ToyScreens.IsReady(p.playerIndex) ? "true" : "false")},\"hp\":{p.hp},\"out\":{(Out(p) ? "true" : "false")}}}");
        }
        string players = sb.Append(']').ToString();
        for (int i = 0; i < Slots.Length; i++)
        {
            var pc = Slots[i]; if (pc == null || !pc.Connected) continue;
            Proto25DPlayer me = null; foreach (var p in Proto25DPlayer.All) if (p && p.playerIndex == i) me = p;
            int hp = me ? me.hp : 0, max = me ? me.maxHp : 3;
            bool aimOn = me && !me.IsFiring && !me.IsGrappling && me.AimTarget;
            bool panic = rest < 60f || hp == 1;
            OutPhones.SendJson($"{{\"t\":\"state\",\"id\":{pc.Id},\"s\":\"{s}\",\"me\":{{\"perso\":\"{PersoId(me)}\",\"hp\":{hp},\"max\":{max},\"ready\":{(ToyScreens.IsReady(i) ? "true" : "false")}}}," +
                $"\"time\":{F(rest)},\"total\":{F(total)},\"keys\":{kg},\"keysTotal\":{kt},\"panic\":{(panic ? "true" : "false")},\"players\":{players},\"score\":{ToyScreens.Score},\"hl\":\"{ToyDemo.Highlight}\",\"win\":{(ToyScreens.Won ? "true" : "false")},\"aim\":{(aimOn ? "true" : "false")}}}");
        }
    }

    // ------------------------------------------------------------------ entrées (noms des axes de la borne)
    static PhoneController Of(string name)
    {
        if (name == null || name.Length < 3 || name[0] != 'P') return null;
        int i = name[1] - '1';
        return i >= 0 && i < Slots.Length && Slots[i] != null && Slots[i].Connected ? Slots[i] : null;
    }
    public static float Axis(string name)
    {
        var pc = Of(name); if (pc == null) return 0f;
        return name.EndsWith("Horizontal") ? pc.X : name.EndsWith("Vertical") ? pc.Y : 0f;
    }
    static int Btn(string name) => name.EndsWith("_B1") ? 1 : name.EndsWith("_B2") ? 2 : name.EndsWith("_B3") ? 3 : name.EndsWith("_B5") ? 5 : 0;   // B5 : GRIMPER (bit 16)
    public static bool Button(string name) { var pc = Of(name); int b = Btn(name); return pc != null && b > 0 && pc.Button(b); }
    public static bool ButtonDown(string name) { var pc = Of(name); int b = Btn(name); return pc != null && b > 0 && pc.Down(b); }
    public static int Connected { get { int n = 0; foreach (var s in Slots) if (s != null && s.Connected) n++; return n; } }

    // ------------------------------------------------------------------ QR code (style du HUD)
    void OnGUI()
    {
        // lobby : la carte J2 a déjà son QR ; celui-ci sert au J1 tant qu'aucun téléphone n'est connecté,
        // à gauche sous le panneau « La nuit de Clic » (en bas à droite, il passait derrière le choix du mode de jeu)
        bool lobby = ToyScreens.InLobby;
        if ((lobby ? Connected > 0 : !ShowQr) || Proto25DPlayer.All.Count == 0 || !OutPhones.Online || OutPhones.Qr == null || Connected >= Slots.Length) return;
        if (ToyBoss.CinematicPlaying || ToyIntroPartie.EnCours || ToyScreens.Accueil) return;   // accueil : le QR arrive avec le lobby
        float k = Screen.height / 1080f;
        float w = 230 * k, h = 300 * k, x = Screen.width - w - 24 * k, y = Screen.height - h - 110 * k;
        if (lobby) { x = ((Screen.width / k - 1920f) / 2f + 36f) * k; y = 596 * k; }
        var r = new Rect(x, y, w, h);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.14f, .12f, .26f, .92f), 0, 22 * k);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1f, .78f, .25f), 4 * k, 22 * k);
        float q = w - 40 * k;
        GUI.DrawTexture(new Rect(x + 20 * k, y + 20 * k, q, q), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 0, 10 * k);
        GUI.DrawTexture(new Rect(x + 26 * k, y + 26 * k, q - 12 * k, q - 12 * k), OutPhones.Qr);
        var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(16 * k), wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
        st.normal.textColor = Color.white;
        GUI.Label(new Rect(x + 8 * k, y + q + 26 * k, w - 16 * k, 56 * k), $"Joue avec\nton téléphone\nJ{Connected + 1} : scanne-moi !", st);
    }
}
