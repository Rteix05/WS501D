using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

/*
 Manettes : une interface commune pour la borne / le clavier (LocalController) et les téléphones (PhoneController).
 OutPhones se connecte au serveur-manettes (dépôt WS501D) qui relaie les téléphones en WebSocket.
*/

// ---------- Commandes ----------
public static class OutInput
{
    public const float DeadZone = 0.2f;
    public static float Axis(int p, string axis)
    {
        float v = Input.GetAxisRaw($"P{p}_{axis}");
        return Mathf.Abs(v) < DeadZone ? 0f : v;
    }
}

public abstract class OutController
{
    public abstract float X { get; }
    public abstract float Y { get; }
    public abstract bool Button(int b);   // b = 1, 2 ou 3
    public abstract bool Down(int b);
    public abstract bool Up(int b);
    public virtual bool AnyDown => Down(1) || Down(2) || Down(3);
    public virtual string Name => "";
    public virtual bool IsPhone => false;
    public virtual bool IsBot => false;
    public virtual void Buzz(int ms, string text = null) { }
    public virtual void SetSlot(int player, Color color, string text = null) { }
}

// Borne d'arcade ou clavier (axes et boutons de l'Anatidae Toolkit)
public class LocalController : OutController
{
    readonly int p;
    public LocalController(int p) { this.p = p; }
    public override float X => OutInput.Axis(p, "Horizontal");
    public override float Y => OutInput.Axis(p, "Vertical");
    public override bool Button(int b) => Input.GetButton($"P{p}_B{b}");
    public override bool Down(int b) => Input.GetButtonDown($"P{p}_B{b}");
    public override bool Up(int b) => Input.GetButtonUp($"P{p}_B{b}");
    public override bool AnyDown
    {
        get {
            for (int b = 1; b <= 6; b++) if (Input.GetButtonDown($"P{p}_B{b}")) return true;
            return Input.GetButtonDown($"P{p}_Start");
        }
    }
    public override string Name => "J" + p;
}

// Téléphone : état reçu par le réseau, avec mémorisation des appuis entre deux frames
public class PhoneController : OutController
{
    public readonly int Id;
    readonly string name;
    float x, y; int bits, downBits, upBits;
    public bool Connected = true;

    public PhoneController(int id, string name) { Id = id; this.name = name; }
    public override float X => x;
    // Bouton GLISSE du téléphone (bit 8) = joystick vers le bas
    public override float Y => (bits & 8) != 0 ? -1f : y;
    public override bool Button(int b) => (bits & Bit(b)) != 0;
    public override bool Down(int b) => (downBits & Bit(b)) != 0;
    public override bool Up(int b) => (upBits & Bit(b)) != 0;
    public override string Name => name;
    public override bool IsPhone => true;
    static int Bit(int b) => 1 << (b - 1);

    public void Receive(float nx, float ny, int nb)
    {
        x = Mathf.Abs(nx) < OutInput.DeadZone ? 0 : Mathf.Clamp(nx, -1, 1);
        y = Mathf.Abs(ny) < OutInput.DeadZone ? 0 : Mathf.Clamp(ny, -1, 1);
        downBits |= nb & ~bits;
        upBits |= bits & ~nb;
        bits = nb;
        if (nb != 0 || nx != 0 || ny != 0) MenuManager.NotifyActivity();   // un téléphone actif = pas de retour au menu
    }

    public void EndFrame() { downBits = 0; upBits = 0; }
    public void Release() { bits = 0; x = y = 0; }

    public override void Buzz(int ms, string text = null) => OutPhones.Send(new OutPhones.Msg { t = "buzz", id = Id, ms = ms, text = text });
    public override void SetSlot(int player, Color color, string text = null) =>
        OutPhones.Send(new OutPhones.Msg { t = "slot", id = Id, player = player, color = "#" + ColorUtility.ToHtmlStringRGB(color), text = text });
}

// ---------- Connexion au serveur-manettes ----------
[DefaultExecutionOrder(-100)]   // reçoit les messages avant que les joueurs lisent leurs commandes
public class OutPhones : MonoBehaviour
{
    // Serveur-manettes (dépôt WS501D/serveur-manettes, lancé avec npm start sur le même PC)
    public static string ServerHost = "localhost:8080";
    /// Relais en ligne (bêta sur https) : wss:// et https:// au lieu de ws:// et http://.
    public static bool Secure;
    static string Ws => Secure ? "wss" : "ws";
    static string Http => Secure ? "https" : "http";

    [Serializable]
    public class Msg
    {
        public string t, code, url, name, color, text, msg, c, v;   // c, v : commande d'un écran de la manette (proto 2,5D)
        public int id, b, player, ms;
        public float x, y;
    }

    public static OutPhones Instance { get; private set; }
    public static string RoomCode { get; private set; }
    public static string RoomUrl { get; private set; }
    public static Texture2D Qr { get; private set; }
    public static bool Online => Instance != null && Instance.IsOpen();
    public readonly Dictionary<int, PhoneController> Phones = new();
    public event Action<PhoneController> Joined, Left;
    /// Commande d'un écran de la manette (choix du jouet, prêt, pause…) : id du téléphone, commande, valeur.
    public event Action<int, string, string> Command;

    float retryAt;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void OutPhonesConnect(string url);
    [DllImport("__Internal")] static extern int OutPhonesIsOpen();
    [DllImport("__Internal")] static extern void OutPhonesSend(string msg);
    [DllImport("__Internal")] static extern string OutPhonesPoll();
    [DllImport("__Internal")] static extern string OutPhonesServer();
    void Connect(string url) => OutPhonesConnect(url);
    bool IsOpen() => OutPhonesIsOpen() == 1;
    void RawSend(string s) => OutPhonesSend(s);
    IEnumerable<string> Poll() { var s = OutPhonesPoll(); return string.IsNullOrEmpty(s) ? Array.Empty<string>() : s.Split('\n'); }
#else
    // Éditeur / PC : WebSocket .NET
    System.Net.WebSockets.ClientWebSocket socket;
    readonly ConcurrentQueue<string> inbox = new();
    void Connect(string url)
    {
        try { socket?.Dispose(); } catch { }
        socket = new System.Net.WebSockets.ClientWebSocket();
        var s = socket;
        _ = System.Threading.Tasks.Task.Run(async () => {
            try {
                await s.ConnectAsync(new Uri(url), System.Threading.CancellationToken.None);
                var buf = new byte[8192];
                var sb = new System.Text.StringBuilder();
                while (s.State == System.Net.WebSockets.WebSocketState.Open) {
                    var r = await s.ReceiveAsync(new ArraySegment<byte>(buf), System.Threading.CancellationToken.None);
                    if (r.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) break;
                    sb.Append(System.Text.Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (r.EndOfMessage) { inbox.Enqueue(sb.ToString()); sb.Clear(); }
                }
            } catch { }
        });
    }
    bool IsOpen() => socket != null && socket.State == System.Net.WebSockets.WebSocketState.Open;
    void RawSend(string s)
    {
        if (!IsOpen()) return;
        var bytes = System.Text.Encoding.UTF8.GetBytes(s);
        _ = socket.SendAsync(new ArraySegment<byte>(bytes), System.Net.WebSockets.WebSocketMessageType.Text, true, System.Threading.CancellationToken.None);
    }
    IEnumerable<string> Poll() { while (inbox.TryDequeue(out var m)) yield return m; }
    void OnDestroy() { try { socket?.Dispose(); } catch { } }
#endif

    void Awake()
    {
        Instance = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        // page en https (bêta en ligne) : relais hébergé donné par la page (window.outManettes), sinon le serveur local
        var online = OutPhonesServer();
        if (!string.IsNullOrEmpty(online)) { ServerHost = online; Secure = true; }
#endif
    }

    public static void Send(Msg m) { if (Instance != null) Instance.RawSend(JsonUtility.ToJson(m)); }
    /// Message JSON déjà prêt (ex. l'état du jeu envoyé au téléphone par ToyPhones).
    public static void SendJson(string json) { if (Instance != null) Instance.RawSend(json); }

    void Update()
    {
        if (!IsOpen() && Time.unscaledTime >= retryAt) {
            // (re)connexion toutes les 3 s : le jeu marche aussi sans serveur, juste sans téléphones
            retryAt = Time.unscaledTime + 3f;
            if (RoomCode != null) DropAll();
            RoomCode = null;
            Connect($"{Ws}://{ServerHost}/ws?role=host");
        }
        foreach (var raw in Poll()) Handle(raw);
    }

    void LateUpdate()
    {
        foreach (var p in Phones.Values) p.EndFrame();
    }

    void Handle(string raw)
    {
        Msg m;
        try { m = JsonUtility.FromJson<Msg>(raw); } catch { return; }
        switch (m.t) {
            case "room":
                RoomCode = m.code; RoomUrl = m.url;
                StartCoroutine(LoadQr());
                break;
            case "join":
                var pc = new PhoneController(m.id, m.name);
                Phones[m.id] = pc;
                Joined?.Invoke(pc);
                break;
            case "in":
                if (Phones.TryGetValue(m.id, out var c)) c.Receive(m.x, m.y, m.b);
                break;
            case "cmd":
                Command?.Invoke(m.id, m.c, m.v);
                break;
            case "leave":
                if (Phones.TryGetValue(m.id, out var l)) { l.Connected = false; l.Release(); Phones.Remove(m.id); Left?.Invoke(l); }
                break;
        }
    }

    void DropAll()
    {
        foreach (var p in Phones.Values) { p.Connected = false; p.Release(); Left?.Invoke(p); }
        Phones.Clear();
    }

    System.Collections.IEnumerator LoadQr()
    {
        string code = RoomCode;
        using var req = UnityWebRequestTexture.GetTexture($"{Http}://{ServerHost}/qr.png?r={code}");
        yield return req.SendWebRequest();
        if (req.result == UnityWebRequest.Result.Success && code == RoomCode) {
            Qr = DownloadHandlerTexture.GetContent(req);
            Qr.filterMode = FilterMode.Point;
        }
    }
}
