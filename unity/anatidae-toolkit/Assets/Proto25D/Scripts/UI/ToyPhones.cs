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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        instance = new GameObject("Manettes_Telephone").AddComponent<ToyPhones>(); DontDestroyOnLoad(instance.gameObject);   // se branche dès qu'un jouet du proto existe
    }

    OutPhones hooked;
    void OnDisable() { if (hooked) { hooked.Joined -= OnJoined; hooked.Left -= OnLeft; hooked = null; } }

    void OnJoined(PhoneController pc)
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i] != null && Slots[i].Connected) continue;
            Slots[i] = pc;
            pc.SetSlot(i, SlotCol[i], "J" + (i + 1));
            pc.Buzz(120, "Tu es J" + (i + 1) + " !");
            if (i == 1 && ToyPartyManager.Instance) ToyPartyManager.Instance.EnsurePlayer2();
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
        if (hooked != OutPhones.Instance) { OnDisable(); hooked = OutPhones.Instance; hooked.Joined += OnJoined; hooked.Left += OnLeft; }
        // vibration quand le jouet du téléphone perd un point de vie
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || p.playerIndex > 1) continue;
            int i = p.playerIndex;
            if (lastHp[i] >= 0 && p.hp < lastHp[i] && Slots[i] != null) Slots[i].Buzz(250, "Aïe !");
            lastHp[i] = p.hp;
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
    static int Btn(string name) => name.EndsWith("_B1") ? 1 : name.EndsWith("_B2") ? 2 : name.EndsWith("_B3") ? 3 : 0;
    public static bool Button(string name) { var pc = Of(name); int b = Btn(name); return pc != null && b > 0 && pc.Button(b); }
    public static bool ButtonDown(string name) { var pc = Of(name); int b = Btn(name); return pc != null && b > 0 && pc.Down(b); }
    public static int Connected { get { int n = 0; foreach (var s in Slots) if (s != null && s.Connected) n++; return n; } }

    // ------------------------------------------------------------------ QR code (style du HUD)
    void OnGUI()
    {
        if (!ShowQr || Proto25DPlayer.All.Count == 0 || !OutPhones.Online || OutPhones.Qr == null || Connected >= Slots.Length) return;
        if (ToyBoss.CinematicPlaying) return;
        float k = Screen.height / 1080f;
        float w = 230 * k, h = 300 * k, x = Screen.width - w - 24 * k, y = Screen.height - h - 110 * k;
        var r = new Rect(x, y, w, h);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.14f, .12f, .26f, .92f), 0, 22 * k);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1f, .78f, .25f), 4 * k, 22 * k);
        float q = w - 40 * k;
        GUI.DrawTexture(new Rect(x + 20 * k, y + 20 * k, q, q), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 0, 10 * k);
        GUI.DrawTexture(new Rect(x + 26 * k, y + 26 * k, q - 12 * k, q - 12 * k), OutPhones.Qr);
        var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(19 * k), wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
        st.normal.textColor = Color.white;
        GUI.Label(new Rect(x + 8 * k, y + q + 28 * k, w - 16 * k, 56 * k), $"Joue avec ton téléphone\nJ{Connected + 1} : scanne-moi !", st);
    }
}
