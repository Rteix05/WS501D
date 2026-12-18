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

    // ---------------------------------------------------------------- persos jouables (ToySkin)
    bool skinsStarted;
    static ToySkin SkinOf(Proto25DPlayer p) { var s = p.GetComponent<ToySkin>(); return s ? s : p.gameObject.AddComponent<ToySkin>(); }
    void StartSkins()
    {
        skinsStarted = true;
        if (ToySkin.Count == 0) return;
        foreach (var p in Proto25DPlayer.All) if (p) SkinOf(p).Apply(ToySkin.Saved(p.playerIndex, p.playerIndex == 0 ? ToySkin.IndexOf("Cosmo") : ToySkin.IndexOf("DuckBot")));
    }
    void CycleSkin(int playerIndex)
    {
        if (ToySkin.Count == 0) { Banner("Pas de liste de persos (menu 9)"); return; }
        foreach (var p in Proto25DPlayer.All)
            if (p && p.playerIndex == playerIndex) { var sk = SkinOf(p); sk.Next(); Banner($"J{playerIndex + 1} : {sk.Nom.ToUpper()}"); }
    }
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
        if (!skinsStarted) StartSkins();
        if (Input.GetKeyDown(KeyCode.F2)) TogglePlayer2();
        if (Input.GetKeyDown(KeyCode.F4)) CycleSkin(0);
        if (Input.GetKeyDown(KeyCode.F5)) CycleSkin(1);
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
            if (ToyScreens.InLobby) { offTime[p] = 0f; continue; }          // lobby dans le salon : ni hors cadre ni chute

            // caméra 3/4 : sortie par le bord arrière (selon le sens du parcours) ou le bas ; sinon : n'importe quel bord
            Vector3 chest = p.transform.position + Vector3.up * 0.07f;
            bool visible = ToyCameraBlender34.Leader ? !ToyCameraBlender34.IsOutOfFrame(chest, screenMargin, p == leader) : (cm == null || cm.IsOnScreen(chest, screenMargin));
            bool fell = p.transform.position.y < p.GroundY - 1.2f;
            offTime[p] = visible && !fell ? 0f : (offTime.TryGetValue(p, out var t) ? t : 0f) + Time.deltaTime;
            float grace = mode == Mode.OutVersus ? outGrace : leashGrace;
            // le jouet de tête n'est jamais OUT!… sauf si la caméra défile seule (façon SpeedRunners) et qu'il traîne
            if (offTime[p] < grace || (mode == Mode.OutVersus && p == leader && !fell && !ToyCameraBlender34.Scrolling)) continue;
            offTime[p] = 0f;
            if (mode == Mode.OutVersus) StartCoroutine(Out(p));
            else Hurt(p, leader);
        }
        bannerT -= Time.deltaTime;
    }

    /// Jouet en jeu : ni OUT!, ni K.O., ni en train d'être ramené par le fil (lu par la caméra 3/4).
    public bool InPlay(Proto25DPlayer p) => !outPlayers.Contains(p) && !busy.Contains(p);

    public string ModeName => mode == Mode.Solo ? "SOLO" : mode == Mode.Coop ? "COOP" : "OUT! (VERSUS)";

    /// Jouet le plus avancé dans le sens du couloir de jeu.
    Proto25DPlayer Leader()
    {
        var cl = ToyCameraBlender34.Leader;                 // caméra 3/4 : même jouet de tête qu'elle (gère le demi-tour)
        if (cl && InPlay(cl)) return cl;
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
            // défilement (solo / coop seul en jeu) : retour à un endroit sûr DANS le cadre
            Vector3 to = leader && leader != p ? SafeSpotBehind(leader, p) : ToyCameraBlender34.Scrolling ? SafeSpotInFrame(p) : SafeSpotNear(p.spawn, p);
            StartCoroutine(Leash(p, leader && leader != p ? leader.transform : null, to, 0f));
            return;
        }
        if (mode == Mode.Solo) { p.hp = p.maxHp; ToyCameraBlender34.NewRound(); ToyBoss.ResetAll(); StartCoroutine(Leash(p, null, p.spawn, 0f)); Banner("RETOUR AU POINT DE REPRISE"); return; }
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
        yield return Leash(p, l ? l.transform : null, l ? SafeSpotBehind(l, p) : p.spawn, 0f);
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

    // ---------------------------------------------------------------- points de retour sûrs (11/12/2026)
    // Le fil ne doit jamais déposer un jouet là où il ne peut pas bouger (dessus de meuble fermé, interstice, dans un objet).
    // 1) « miettes » : positions où un jouet s'est réellement tenu au sol (relevées en continu) ;
    // 2) sinon un point vérifié : sol plat, capsule libre, de la place pour bouger d'un côté, de la hauteur pour sauter ;
    // 3) sinon le dernier sol sûr du jouet.
    [Header("Fil de remontage : points sûrs")]
    [Tooltip("Intervalle de relevé des positions sûres (s)")] public float crumbInterval = 0.2f;
    [Tooltip("Nombre de positions sûres gardées")] public int crumbMax = 800;
    [Tooltip("Marge intérieure du cadre pour un point de retour (fraction d'écran)")] public float frameInset = 0.12f;
    readonly List<Vector3> crumbs = new List<Vector3>();
    float crumbT;
    readonly Collider[] overlap = new Collider[16];

    void LateUpdate()
    {
        crumbT -= Time.deltaTime; if (crumbT > 0f) return; crumbT = crumbInterval;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!InPlay(p) || !p.IsGrounded || !p.controllable) continue;
            Vector3 f = p.transform.position;
            if (crumbs.Count > 0 && (crumbs[crumbs.Count - 1] - f).sqrMagnitude < 0.05f * 0.05f) continue;
            if (!Standable(f, p)) continue;
            crumbs.Add(f); if (crumbs.Count > crumbMax) crumbs.RemoveAt(0);
        }
    }

    bool CapsuleFree(Vector3 feet, Proto25DPlayer p)
    {
        float r = p.radius * 0.95f, h = p.height;
        Vector3 a = feet + Vector3.up * (r + 0.004f), b = feet + Vector3.up * Mathf.Max(r + 0.005f, h - r);
        int n = Physics.OverlapCapsuleNonAlloc(a, b, r, overlap, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (overlap[i] && !overlap[i].GetComponentInParent<Proto25DPlayer>()) return false;
        return true;
    }

    /// On peut s'y tenir ET en repartir : capsule libre, place sur un côté au moins, hauteur pour sauter.
    bool Standable(Vector3 feet, Proto25DPlayer p)
    {
        if (!CapsuleFree(feet, p)) return false;
        bool side = CapsuleFree(feet + p.right * 0.09f + Vector3.up * 0.01f, p) || CapsuleFree(feet - p.right * 0.09f + Vector3.up * 0.01f, p);
        return side && CapsuleFree(feet + Vector3.up * 0.10f, p);
    }

    /// Sol praticable sous ce point (plat, vérifié), ou null.
    Vector3? GroundAt(Vector3 p0, Proto25DPlayer p, float above = 0.35f, float depth = 1.4f)
    {
        var hits = Physics.RaycastAll(p0 + Vector3.up * above, Vector3.down, depth, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<Proto25DPlayer>()) continue;
            if (h.normal.y < 0.75f) return null;                                // pente trop forte / bord
            Vector3 f = h.point + Vector3.up * 0.01f;
            return Standable(f, p) ? f : (Vector3?)null;
        }
        return null;
    }

    static bool WellInFrame(Vector3 world, float inset)
    {
        var cam = Camera.main; if (!cam) return false;
        var v = cam.WorldToViewportPoint(world + Vector3.up * 0.07f);
        return v.z > 0.1f && v.x > inset && v.x < 1f - inset && v.y > inset && v.y < 1f - inset;
    }

    /// Point de retour dans le cadre de la caméra 3/4 (défilement) : la position sûre la plus avancée bien dans le cadre.
    Vector3 SafeSpotInFrame(Proto25DPlayer p)
    {
        float dir = ToyCameraBlender34.Dir; Vector3 best = Vector3.zero; float bestA = float.MinValue; bool found = false;
        for (int i = crumbs.Count - 1; i >= 0; i--)
        {
            var c = crumbs[i];
            if (!WellInFrame(c, frameInset) || !CapsuleFree(c, p)) continue;
            float a = Vector3.Dot(c, p.right) * dir;
            if (a > bestA) { bestA = a; best = c; found = true; }
        }
        if (found) return best;
        var fp = ToyCameraBlender34.FramePoint;
        if (fp.HasValue)
            for (int k = 0; k <= 20; k++)
            {
                float off = (k % 2 == 1 ? 1f : -1f) * ((k + 1) / 2) * 0.08f;    // 0, +0,08, -0,08, +0,16…
                var g = GroundAt(fp.Value + p.right * off, p, 0.6f, 2.0f);
                if (g.HasValue && WellInFrame(g.Value, frameInset * 0.5f)) return g.Value;
            }
        return p.LastSafe;
    }

    /// Juste derrière le jouet de tête (coop) : point vérifié, sinon une position sûre proche de lui, sinon sa position.
    Vector3 SafeSpotBehind(Proto25DPlayer leader, Proto25DPlayer p)
    {
        Vector3 lp = leader.transform.position; float back = -leader.Facing;
        foreach (float d in new[] { 0.22f, 0.15f, 0.30f, 0.10f, 0.40f })
        {
            var g = GroundAt(lp + leader.right * back * d, p);
            if (g.HasValue && Mathf.Abs(g.Value.y - lp.y) < 0.25f) return g.Value;
        }
        Vector3 best = lp; float bd = float.MaxValue;
        foreach (var c in crumbs) { float d = (c - lp).sqrMagnitude; if (d > 0.0025f && d < bd && CapsuleFree(c, p)) { bd = d; best = c; } }
        return bd < 0.6f * 0.6f ? best : lp;
    }

    Vector3 SafeSpotNear(Vector3 pos, Proto25DPlayer p)
    {
        var g = GroundAt(pos, p);
        return g ?? pos;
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
        outPlayers.Clear(); busy.Clear(); offTime.Clear(); crumbs.Clear();
        foreach (Transform c in transform) if (c.name == "Fil_de_remontage") Destroy(c.gameObject);
        int i = 0;
        foreach (var p in Proto25DPlayer.All)
        {
            var rb = p.GetComponent<Rigidbody>(); rb.isKinematic = false;
            SetVisible(p, true); p.controllable = true; p.hp = p.maxHp;
            p.TeleportTo(p.spawn - p.right * 0.12f * i++, false);
        }
        if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped();
        ToyCameraBlender34.NewRound(); ToyBoss.ResetAll();
    }

    static void SetVisible(Proto25DPlayer p, bool on)
    {
        foreach (var r in p.GetComponentsInChildren<Renderer>()) if (!(r is LineRenderer)) r.enabled = on;
    }

    // ---------------------------------------------------------------- debug : joueur 2
    /// Ajoute J2 s'il n'existe pas (un 2e téléphone rejoint, ou J2 appuie sur un bouton à l'écran titre).
    public void EnsurePlayer2() { if (Proto25DPlayer.All.Count < 2) TogglePlayer2(); }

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
        // le J2 porte son propre perso (par défaut un autre que celui du J1)
        if (ToySkin.Count > 0)
        {
            var s1 = SkinOf(p1); int def = (s1.index < 0 ? ToySkin.IndexOf("Cosmo") : s1.index) + 1;
            int want = ToySkin.Saved(1, def % ToySkin.Count); if (want == s1.index) want = def;
            var s2 = SkinOf(p2n); s2.index = s1.index; s2.Apply(want);
        }
        mode = Mode.Coop; Banner("J2 REJOINT — COOP (F3 : changer de mode)");
    }

    void Banner(string s) { banner = s; bannerT = 2.2f; }
    public void ClearBanner() { bannerT = 0f; }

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
        GUI.Label(new Rect(16, y, 600, 28), $"Mode : {ModeName}   (F2 : J2, F3 : mode, F4/F5 : perso J1/J2)", st); y += 26;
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
