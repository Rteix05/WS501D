/*
 ToyPartyManager — règles de la partie selon le mode, et sort des jouets qui sortent du cadre.

 • SOLO / COOP (les 4 niveaux de la maison) : chaque jouet a des points de vie. Sortir du cadre (chute, retard)
   coûte 1 PV : le jouet est ramené par son FIL DE REMONTAGE (rappel diégétique) juste derrière le jouet de tête.
   À 0 PV : en solo, retour au dernier point de reprise avec tous ses PV ; en coop, le jouet est K.O. quelques
   secondes puis revient par le fil. Si tous les jouets sont K.O., tout le monde repart du point de reprise.
 • OUT! (versus façon SpeedRunners) : la caméra suit le jouet de tête ; celui qui sort de l'écran est OUT!
   Le dernier en jeu gagne la manche.

 Debug : F2 ajoute / retire le joueur 2, F3 change de mode.
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToyPartyManager : MonoBehaviour
{
    public enum Mode { Solo, Coop, OutVersus }
    public Mode mode = Mode.Solo;

    [Header("Sortie du cadre")]
    [Tooltip("Temps hors cadre avant le rappel (solo / coop)")] public float leashGrace = 0.8f;
    [Tooltip("Temps hors cadre avant OUT! (versus)")] public float outGrace = 0.12f;
    [Tooltip("Marge d'écran (fraction) tolérée avant de compter comme sorti")] public float screenMargin = 0.03f;

    [Header("Fil de remontage")]
    public float leashTime = 0.75f;
    public float leashArc = 0.35f;
    public Material leashMaterial;
    public float coopKoTime = 3f;

    public static ToyPartyManager Instance { get; private set; }
    void Awake() { Instance = this; }
    /// Message court en haut de l'écran (levier, clé, nom de la pièce…).
    public static void Notify(string s) { if (Instance) Instance.Banner(s); }
    /// Un danger du décor touche un jouet : -1 PV et retour par le fil au dernier sol sûr (versus : OUT!).
    public static void HurtByDanger(Proto25DPlayer p, string what)
    {
        var m = Instance; if (!m || m.busy.Contains(p) || m.outPlayers.Contains(p)) return;
        if (m.mode == Mode.OutVersus) { m.StartCoroutine(m.Out(p)); return; }
        m.Banner("AÏE ! " + what);
        p.hp--;
        if (p.hp > 0) { m.StartCoroutine(m.Leash(p, null, p.LastSafe, 0.15f)); return; }
        m.Hurt(p, null, true);
    }

    readonly Dictionary<Proto25DPlayer, float> offTime = new Dictionary<Proto25DPlayer, float>();
    readonly HashSet<Proto25DPlayer> busy = new HashSet<Proto25DPlayer>(), outPlayers = new HashSet<Proto25DPlayer>();
    string banner; float bannerT;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2)) TogglePlayer2();
        if (Input.GetKeyDown(KeyCode.F3)) { mode = (Mode)(((int)mode + 1) % 3); if (mode == Mode.Solo && Proto25DPlayer.All.Count > 1) mode = Mode.Coop; ResetRound(); Banner("MODE : " + ModeName); }
        if (mode == Mode.Solo && Proto25DPlayer.All.Count > 1) mode = Mode.Coop;

        var cm = ToyCameraManager.Instance;
        var leader = Leader();
        foreach (var p in Proto25DPlayer.All)
        {
            // poids de cadrage : en versus la caméra suit le leader seul ; un jouet K.O. / OUT! n'est plus cadré
            float w = outPlayers.Contains(p) || busy.Contains(p) ? 0f : (mode == Mode.OutVersus ? (p == leader ? 1f : 0f) : 1f);
            if (cm) cm.SetPlayerWeight(p, w);
            if (busy.Contains(p) || outPlayers.Contains(p)) continue;

            bool visible = cm == null || cm.IsOnScreen(p.transform.position + Vector3.up * 0.07f, screenMargin);
            bool fell = p.transform.position.y < p.GroundY - 1.2f;
            offTime[p] = visible && !fell ? 0f : (offTime.TryGetValue(p, out var t) ? t : 0f) + Time.deltaTime;
            float grace = mode == Mode.OutVersus ? outGrace : leashGrace;
            if (offTime[p] < grace || (mode == Mode.OutVersus && p == leader && !fell)) continue;
            offTime[p] = 0f;
            if (mode == Mode.OutVersus) StartCoroutine(Out(p));
            else Hurt(p, leader);
        }
        bannerT -= Time.deltaTime;
    }

    public string ModeName => mode == Mode.Solo ? "SOLO" : mode == Mode.Coop ? "COOP" : "OUT! (VERSUS)";

    /// Jouet le plus avancé dans le sens du couloir de jeu.
    Proto25DPlayer Leader()
    {
        Proto25DPlayer best = null; float bp = float.MinValue;
        foreach (var p in Proto25DPlayer.All)
        {
            if (outPlayers.Contains(p) || busy.Contains(p)) continue;
            float a = Vector3.Dot(p.transform.position, p.right);
            if (a > bp) { bp = a; best = p; }
        }
        return best;
    }

    // ---------------------------------------------------------------- solo / coop
    void Hurt(Proto25DPlayer p, Proto25DPlayer leader, bool alreadyDamaged = false)
    {
        if (!alreadyDamaged) p.hp--;
        if (p.hp > 0)
        {
            Vector3 to = leader && leader != p ? SafeSpotBehind(leader) : SafeSpotNear(p.spawn);
            StartCoroutine(Leash(p, leader && leader != p ? leader.transform : null, to, 0f));
            return;
        }
        if (mode == Mode.Solo) { p.hp = p.maxHp; StartCoroutine(Leash(p, null, p.spawn, 0f)); Banner("RETOUR AU POINT DE REPRISE"); return; }
        // coop : K.O., puis retour par le fil derrière le jouet de tête
        bool allKo = true;
        foreach (var q in Proto25DPlayer.All) if (q != p && !busy.Contains(q) && q.hp > 0) allKo = false;
        if (allKo) { ResetRound(); Banner("TOUS K.O. — ON REPART"); return; }
        StartCoroutine(KoThenReturn(p));
    }

    IEnumerator KoThenReturn(Proto25DPlayer p)
    {
        busy.Add(p); p.controllable = false; p.AnimKO(true);
        Banner($"J{p.playerIndex + 1} K.O. !");
        yield return new WaitForSeconds(1.2f);              // on le voit pleurer avant qu'il disparaisse
        SetVisible(p, false); p.AnimKO(false);
        yield return new WaitForSeconds(coopKoTime);
        busy.Remove(p);
        var l = Leader();
        p.hp = p.maxHp;
        SetVisible(p, true);
        yield return Leash(p, l ? l.transform : null, l ? SafeSpotBehind(l) : p.spawn, 0f);
    }

    /// Rappel par le fil de remontage : le jouet est tiré en arc jusqu'au point sûr, un fil doré le relie au jouet de tête.
    IEnumerator Leash(Proto25DPlayer p, Transform from, Vector3 to, float delay)
    {
        busy.Add(p); p.controllable = false; p.AnimHurt();
        var rb = p.GetComponent<Rigidbody>(); rb.linearVelocity = Vector3.zero; rb.isKinematic = true;
        var line = new GameObject("Fil_de_remontage").AddComponent<LineRenderer>();
        line.positionCount = 12; line.startWidth = 0.008f; line.endWidth = 0.004f;
        if (leashMaterial) line.sharedMaterial = leashMaterial;
        line.startColor = line.endColor = new Color(1f, 0.78f, 0.2f);
        Vector3 a = p.transform.position;
        Vector3 ctrl = Vector3.Lerp(a, to, 0.5f) + Vector3.up * (leashArc + 0.3f * Vector3.Distance(a, to) * 0.2f);
        yield return new WaitForSeconds(delay);
        for (float t = 0; t < 1f; t += Time.deltaTime / leashTime)
        {
            float u = t * t * (3 - 2 * t);                                     // Ease In Out
            Vector3 pos = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * ctrl + u * u * to;
            rb.MovePosition(pos); p.transform.position = pos;
            Vector3 hook = from ? from.position + Vector3.up * 0.1f : to + Vector3.up * 0.6f;
            for (int i = 0; i < 12; i++)
            {
                float k = i / 11f;
                Vector3 q = Vector3.Lerp(hook, pos + Vector3.up * 0.09f, k);
                q += Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.05f * (1 - u);          // le fil se tend à mesure qu'on tire
                q += p.depth * Mathf.Sin(k * 12f - Time.time * 30f) * 0.006f * (1 - u); // vibration du fil
                line.SetPosition(i, q);
            }
            yield return null;
        }
        Destroy(line.gameObject);
        rb.isKinematic = false;
        p.TeleportTo(to, false);
        p.controllable = true;
        busy.Remove(p); offTime[p] = 0f;
        if (ToyCameraManager.Instance && from == null) ToyCameraManager.Instance.OnPlayersWarped();
    }

    Vector3 SafeSpotBehind(Proto25DPlayer leader)
    {
        Vector3 back = leader.transform.position - leader.right * leader.Facing * 0.22f;
        return SafeSpotNear(back, leader.transform.position);
    }
    Vector3 SafeSpotNear(Vector3 p, Vector3? fallback = null)
    {
        if (Physics.Raycast(p + Vector3.up * 0.35f, Vector3.down, out var hit, 1.2f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.01f;
        return fallback ?? p;
    }

    // ---------------------------------------------------------------- versus
    IEnumerator Out(Proto25DPlayer p)
    {
        outPlayers.Add(p); p.controllable = false; SetVisible(p, false);
        p.GetComponent<Rigidbody>().isKinematic = true;
        Banner($"J{p.playerIndex + 1} : OUT!");
        int left = 0; Proto25DPlayer last = null;
        foreach (var q in Proto25DPlayer.All) if (!outPlayers.Contains(q)) { left++; last = q; }
        if (left <= 1)
        {
            yield return new WaitForSeconds(0.6f);
            Banner(last ? $"VICTOIRE J{last.playerIndex + 1} !" : "MANCHE NULLE");
            yield return new WaitForSeconds(2.5f);
            ResetRound();
        }
    }

    public void ResetRound()
    {
        StopAllCoroutines();
        outPlayers.Clear(); busy.Clear(); offTime.Clear();
        foreach (Transform c in transform) if (c.name == "Fil_de_remontage") Destroy(c.gameObject);
        int i = 0;
        foreach (var p in Proto25DPlayer.All)
        {
            var rb = p.GetComponent<Rigidbody>(); rb.isKinematic = false;
            SetVisible(p, true); p.controllable = true; p.hp = p.maxHp;
            p.TeleportTo(p.spawn - p.right * 0.12f * i++, false);
        }
        if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped();
    }

    static void SetVisible(Proto25DPlayer p, bool on)
    {
        foreach (var r in p.GetComponentsInChildren<Renderer>()) if (!(r is LineRenderer)) r.enabled = on;
    }

    // ---------------------------------------------------------------- debug : joueur 2
    public void TogglePlayer2()
    {
        if (Proto25DPlayer.All.Count > 1)
        {
            var p2 = Proto25DPlayer.All[Proto25DPlayer.All.Count - 1];
            Destroy(p2.gameObject); mode = Mode.Solo; Banner("SOLO"); return;
        }
        var p1 = Proto25DPlayer.All.Count > 0 ? Proto25DPlayer.All[0] : null; if (!p1) return;
        var go = Instantiate(p1.gameObject, p1.transform.position - p1.right * 0.15f, p1.transform.rotation);
        go.name = "Cosmo_Joueur_J2";
        foreach (var ap in go.GetComponents<Proto25DAutopilot>()) Destroy(ap);
        var p2n = go.GetComponent<Proto25DPlayer>(); p2n.playerIndex = 1; p2n.spawn = p1.spawn - p1.right * 0.12f;
        // teinte du J2 pour le distinguer
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            foreach (var m in r.materials) if (m.HasProperty("_Color") && m.shader.name == "Proto25D/CouleurVertex") m.SetColor("_Color", new Color(0.75f, 1f, 0.8f));
        mode = Mode.Coop; Banner("J2 REJOINT — COOP (F3 : changer de mode)");
    }

    void Banner(string s) { banner = s; bannerT = 2.2f; }

    public bool IsOut(Proto25DPlayer p) => outPlayers.Contains(p);

    /// Interface des menus : cache cet affichage (et le HUD) pendant que l'écran titre ou la pause est ouvert.
    public static bool MasquerHud;
    void OnGUI()
    {
        if (MasquerHud) return;
        if (!ToyHud.Active) DebugHud();
        DrawBanner();
    }

    void DebugHud()
    {
        var st = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        int y = 40;
        GUI.Label(new Rect(16, y, 600, 28), $"Mode : {ModeName}   (F2 : J2, F3 : mode)", st); y += 26;
        foreach (var p in Proto25DPlayer.All)
        {
            string hearts = mode == Mode.OutVersus ? (outPlayers.Contains(p) ? "OUT!" : "en jeu") : new string('♥', Mathf.Max(0, p.hp)) + new string('·', Mathf.Max(0, p.maxHp - p.hp));
            GUI.Label(new Rect(16, y, 600, 28), $"J{p.playerIndex + 1}  {hearts}", st); y += 24;
        }
        foreach (var kv in ToyKey.Count)
        { GUI.Label(new Rect(16, y, 600, 28), $"Clés {kv.Key} : {kv.Value.got}/{kv.Value.total}", st); y += 24; }
    }

    void DrawBanner()
    {
        if (bannerT > 0)
        {
            var b = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(1, 0.85f, 0.2f, Mathf.Clamp01(bannerT * 2));
            GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 80), banner, b);
            GUI.color = Color.white;
        }
    }
}
