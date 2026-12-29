/*
 ToyDemo — niveau tutoriel (17/12/2026, d'après les écrans T1 à T7 de la page Figma « Interface - Mathys »).
 On le lance depuis l'écran titre (« DÉMO : APPRENDRE À JOUER »), après le choix du jouet. Il se joue dans la chambre.
   T1  Accueil : carte « NIVEAU 1 · TUTORIEL », le jouet choisi se présente, COMMENCER (B1 ou SAUT sur le téléphone).
   T2…T6  Étapes : barre de dialogue en bas (tête du jouet, texte, mini manette avec le bouton à presser), pastille
       « ÉTAPE n / 6 » sous le chrono, repères dessinés autour du jouet (cercle pointillé, chevrons, trajectoire, crochet).
       Une étape est validée quand on fait vraiment le geste : courir, double saut, glissade, grappin accroché puis lâché,
       lire l'écran (bulles sur les vies, le chrono et les clés), puis aller jusqu'à la porte.
   T7  Fin : « TUTO TERMINÉ ! », gestes cochés, C'EST PARTI ! (vraie partie en solo) ou REFAIRE LE TUTO.
 Le compte à rebours est arrêté pendant le tuto (ToyHud affiche « --:-- · CHRONO EN PAUSE · TUTO »).
 Polices (libres, voir Resources/UI/Polices/LICENCES.txt) : Bungee, Space Mono, Archivo, Permanent Marker.
*/
using System.Collections.Generic;
using UnityEngine;

public class ToyDemo : MonoBehaviour
{
    public static bool Active;
    /// Accueil ou écran de fin affichés : le HUD se cache, les jouets sont à l'arrêt.
    public static bool Overlay => Active && inst && inst.phase != Phase.Etapes && ToyScreens.InGame;
    /// Bouton à mettre en avant sur la manette du téléphone : "dir", "saut", "glisse", "grappin" ou "".
    public static string Highlight => !Active || !inst ? "" : inst.phase != Phase.Etapes ? "saut" : inst.Bouton();
    string Bouton()
    {
        if (step >= Steps.Length) return "";
        if (step == S_GRAPPIN) { var l = Lead(); return l && (l.AimTarget || l.IsGrappling) ? "grappin" : "dir"; }
        return Steps[step].bouton;
    }
    static ToyDemo inst;

    [Tooltip("Nom du niveau affiché par le tuto")] public string niveau = "LA CHAMBRE";
    [Tooltip("X Blender de fin du tuto : sur le tapis du couloir, une fois la cinématique de passage finie")] public float xFin = 8.3f;
    [Tooltip("Secondes de l'étape « lire l'écran » avant de passer seule")] public float dureeEcran = 7f;

    class Step { public string titre, sous, bouton, borne, tel; }
    // {…} = mot mis en avant (jaune). borne = joystick et boutons de la borne / clavier ; tel = manette du téléphone.
    static readonly Step[] Steps =
    {
        new Step { titre = "COURIR",      sous = "JOYSTICK",         bouton = "dir",
                   borne = "Pousse le {joystick} vers la droite pour courir.",
                   tel   = "Appuie sur {▶} pour courir vers la droite." },
        new Step { titre = "SAUTER",      sous = "SAUT ×2",          bouton = "saut",
                   borne = "Appuie sur {SAUT} (B1) pour sauter. Appuie encore en l'air : {double saut} !",
                   tel   = "Appuie sur {SAUT} pour sauter. Appuie encore en l'air : {double saut} !" },
        new Step { titre = "GLISSER",     sous = "SOUS LES MEUBLES", bouton = "glisse",
                   borne = "En courant, tire le joystick vers le {BAS} : tu {glisses} sous les meubles et les obstacles bas.",
                   tel   = "Appuie sur {GLISSADE} pour te faufiler sous les meubles et les obstacles bas." },
        new Step { titre = "T'ACCROCHER", sous = "GRAPPIN",          bouton = "grappin",
                   borne = "Maintiens {GRAPPIN} (B2) pour t'accrocher au crochet, puis {relâche} pour te lancer !",
                   tel   = "Maintiens {GRAPPIN} pour t'accrocher au crochet, puis {relâche} pour te lancer !" },
        new Step { titre = "GRIMPER",     sous = "TOUT UN MUR",      bouton = "grimper",
                   borne = "Contre un {mur}, maintiens {GRIMPER} (C) : tu {montes tout le mur} et tu te {hisses} en haut !",
                   tel   = "Contre un {mur}, maintiens {GRIMPER} : tu {montes tout le mur} et tu te {hisses} en haut ! {GLISSE} pour redescendre." },
        new Step { titre = "L'ÉCRAN",     sous = "VIES, CHRONO, CLÉS", bouton = "",
                   borne = "Plus de cœur ? Le {fil de remontage} te ramène au dernier point de passage. Pas de panique !",
                   tel   = "Plus de cœur ? Le {fil de remontage} te ramène au dernier point de passage. Pas de panique !" },
        new Step { titre = "LA PORTE",    sous = "",                 bouton = "dir",
                   borne = "Bravo ! Fonce jusqu'à la {porte} au bout de la chambre : elle mène au couloir.",
                   tel   = "Bravo ! Fonce jusqu'à la {porte} au bout de la chambre : elle mène au couloir." },
    };

    // numéros des étapes (17/12 : GRIMPER ajoutée après le grappin)
    const int S_COURIR = 0, S_SAUT = 1, S_GLISSE = 2, S_GRAPPIN = 3, S_GRIMPE = 4, S_ECRAN = 5, S_PORTE = 6;
    enum Phase { Accueil, Etapes, Fin }
    Phase phase; int step; float stepAt, doneAt = -1f, phaseAt, startX, startY, hurtAt = -9f; int lastHp = -1;
    readonly bool[] done = new bool[7];
    bool sawDouble, wasGrappling, sawClimb; int sel; float prevNav;
    readonly HashSet<Proto25DPlayer> hooked = new HashSet<Proto25DPlayer>();

    // ------------------------------------------------------------------ couleurs de la maquette
    static readonly Color Ink = C("#14101f"), Panel = C("#2a2444", .95f), Dark = C("#1c1830"), Cream = C("#fff8ec"), Muted = C("#b9b3d0"),
        Gold = C("#ffc81f"), Teal = C("#4fd8c4"), Lilac = C("#a58bff"), Red = C("#ff3b3b"), Marker = C("#ff3da8"), Orange = C("#ff8a2b"), BtnInk = C("#2a1600");
    static readonly Color[] PlayerCol = { C("#ff3b3b"), C("#4f8df5"), C("#ff8a3d"), C("#45c06a") };
    static Color C(string hex, float a = 1f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<ToyDemo>()) return;
        var d = new GameObject("OUT_Demo").AddComponent<ToyDemo>(); DontDestroyOnLoad(d.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (d && m == UnityEngine.SceneManagement.LoadSceneMode.Single) d.ResetTuto(); };
    }
    void Awake() { inst = this; ResetTuto(); }

    void ResetTuto()
    {
        phase = Phase.Accueil; phaseAt = Time.unscaledTime; step = 0; doneAt = -1f; hurtAt = -9f; lastHp = -1; sel = 0;
        sawDouble = wasGrappling = false; hooked.Clear(); for (int i = 0; i < done.Length; i++) done[i] = false;
    }

    static Proto25DPlayer Lead() { Proto25DPlayer l = null; foreach (var p in Proto25DPlayer.All) if (p && (!l || -p.transform.position.x > -l.transform.position.x)) l = p; return l; }
    static float BX(Proto25DPlayer p) => -p.transform.position.x;   // X Blender (la chambre va vers les X Blender croissants)

    // ------------------------------------------------------------------ logique
    void Update()
    {
        if (!Active || !ToyScreens.InGame) return;
        var l = Lead(); if (!l) return;
        foreach (var p in Proto25DPlayer.All) if (p && hooked.Add(p)) { p.Jumped += dbl => { if (dbl) sawDouble = true; }; p.WallRan += () => sawClimb = true; p.Mantled += () => sawClimb = true; }

        if (phase != Phase.Etapes) { Proto25DPlayer.Frozen = true; Menu(); return; }
        if (ToyRoomTransition.Playing) return;                       // passage chambre > couloir : on regarde la cinématique

        if (lastHp >= 0 && l.hp < lastHp) hurtAt = Time.time;
        lastHp = l.hp;

        if (BX(l) > xFin) { done[S_PORTE] = true; Enter(Phase.Fin); return; }   // la porte : fin du tuto, même si on a sauté des étapes

        if (doneAt > 0) { if (Time.time - doneAt > 1.1f) { doneAt = -1f; step++; StartStep(l); } return; }
        bool ok = false;
        bool grappling = false; foreach (var p in Proto25DPlayer.All) if (p && p.IsGrappling) grappling = true;
        switch (step)
        {
            case S_COURIR: ok = BX(l) - startX > 0.45f; break;
            case S_SAUT: ok = sawDouble; break;
            case S_GLISSE: foreach (var p in Proto25DPlayer.All) if (p && p.IsSliding) ok = true; break;
            case S_GRAPPIN: ok = wasGrappling && !grappling; break;
            case S_GRIMPE:   // course murale, hissage, zone de grimpe… ou monté d'au moins 30 cm sur un meuble
                foreach (var p in Proto25DPlayer.All) if (p && (p.climbZone || p.IsClimbing || p.IsWallRunning || (p.IsGrounded && p.transform.position.y - startY > 0.3f))) sawClimb = true;
                ok = sawClimb; break;
            case S_ECRAN: ok = Time.time - stepAt > dureeEcran || (Time.time - stepAt > 1.5f && ToyScreens.Confirm()); break;
        }
        if (step == S_GRAPPIN && grappling) wasGrappling = true;
        if (ok && step < S_PORTE) { done[step] = true; doneAt = Time.time; }
    }

    void StartStep(Proto25DPlayer l) { stepAt = Time.time; startX = BX(l); startY = l.transform.position.y; sawDouble = false; wasGrappling = false; sawClimb = false; }

    void Enter(Phase ph)
    {
        phase = ph; phaseAt = Time.unscaledTime; sel = 0;
        if (ph == Phase.Etapes) { Proto25DPlayer.Frozen = false; var l = Lead(); if (l) StartStep(l); lastHp = l ? l.hp : -1; }
        else Proto25DPlayer.Frozen = true;
    }

    void Menu()
    {
        if (Time.unscaledTime - phaseAt < 0.7f) return;                  // laisse retomber le bouton qui a ouvert l'écran
        float nav = 0f; for (int i = 0; i < 2; i++) { nav += ToyScreens.AxisX(i) + ToyScreens.AxisY(i); }
        if (phase == Phase.Fin && Mathf.Abs(nav) > .5f && Mathf.Abs(prevNav) <= .5f) sel = 1 - sel;
        prevNav = nav;
        if (!ToyScreens.Confirm()) return;
        if (phase == Phase.Accueil) Enter(Phase.Etapes);
        else if (sel == 0) ToyScreens.PlayAfterTuto();
        else ToyScreens.TutoAgain();
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fMono, fArchivo, fMarker; static Texture2D icoGrappin;
    static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    float W, ox;   // largeur virtuelle (hauteur 1080) et décalage pour centrer une maquette de 1920

    static Texture2D Img(string path) { if (!tex.TryGetValue(path, out var t)) { t = Resources.Load<Texture2D>(path); tex[path] = t; } return t; }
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

    GUIStyle St(Font f, int size, Color c, TextAnchor a, bool wrap = false)
    {
        string k = (f ? f.name : "-") + size + c + a + wrap;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (!f) s.fontStyle = FontStyle.Bold;
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }
    void T(Rect r, string s, Font f, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool wrap = false) => GUI.Label(r, s, St(f, size, c, a, wrap));
    void Out(Rect r, string s, Font f, int size, Color c, float w = 4f, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var st = St(f, size, Ink, a);
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * w, r.y + Mathf.Sin(an) * w, r.width, r.height), s, st); }
        GUI.Label(new Rect(r.x, r.y + w * .9f, r.width, r.height), s, st);
        GUI.Label(r, s, St(f, size, c, a));
    }
    static void Box(Rect r, Color fill, float radius, Color edge, float bw = 0f)
    {
        var R = new Vector4(radius, radius, radius, radius);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, Vector4.zero, R);
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), R);
    }
    static void GBox(Rect r, Color top, Color bottom, float radius, Color edge, float bw = 0f, float alpha = 1f)
    {
        var R = new Vector4(radius, radius, radius, radius);
        GUI.DrawTexture(r, Grad(top, bottom), ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, alpha), Vector4.zero, R);
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(edge.r, edge.g, edge.b, edge.a * alpha), new Vector4(bw, bw, bw, bw), R);
    }
    static void Shadow(Rect r, float radius, float dy = 10f, float a = .45f) => Box(new Rect(r.x + 2, r.y + dy, r.width, r.height), new Color(0, 0, 0, a), radius, Color.clear);
    static void Card(Rect r, float radius = 40f, float alpha = .95f) { Shadow(r, radius); Box(r, new Color(Panel.r, Panel.g, Panel.b, alpha), radius, Ink, 4f); }

    static string Rich(string s, Color hl) => s.Replace("{", "<color=#" + ColorUtility.ToHtmlStringRGB(hl) + ">").Replace("}", "</color>");

    // rotation / échelle autour d'un point en coordonnées 1920×1080 (GUIUtility.*AroundPivot attend des pixels d'écran)
    static void Rot(float deg, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.Translate(-(Vector3)p);
    static void Sca(Vector2 k, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(k.x, k.y, 1)) * Matrix4x4.Translate(-(Vector3)p);

    static void Dot(Vector2 c, float d, Color col) => Box(new Rect(c.x - d / 2, c.y - d / 2, d, d), col, d / 2, Color.clear);
    static void DashCircle(Vector2 c, float r, Color col, float spin, int n = 22, float thick = 9f)
    {
        var m = GUI.matrix; float len = 2 * Mathf.PI * r / n * .55f;
        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)n) * 360f + spin; var p = c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
            GUI.matrix = m; Rot(a + 90f, p);
            Box(new Rect(p.x - len / 2 - 2, p.y - thick / 2 - 2, len + 4, thick + 4), Ink, thick / 2 + 2, Color.clear);
            Box(new Rect(p.x - len / 2, p.y - thick / 2, len, thick), col, thick / 2, Color.clear);
        }
        GUI.matrix = m;
    }
    void Chevrons(Vector2 at, Color col, float t)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Repeat(t * 1.6f - i * .33f, 1f);
            var c = new Color(col.r, col.g, col.b, .35f + .65f * (1f - a));
            Out(new Rect(at.x + i * 62 - 30, at.y - 40, 60, 80), "›", fBungee, 96, c, 4f);
        }
    }
    void Tag(Vector2 at, string s, Color col, float rot = -7f, int size = 56)
    {
        var m = GUI.matrix; var r = new Rect(at.x, at.y, 520, 90); Rot(rot, new Vector2(r.x, r.center.y));
        Out(r, s, fMarker, size, col, 4f, TextAnchor.MiddleLeft); GUI.matrix = m;
    }

    Vector2? ToScreen(Vector3 w)
    {
        var cam = Camera.main; if (!cam) return null;
        var sp = cam.WorldToScreenPoint(w); if (sp.z <= 0) return null;
        float k = Screen.height / 1080f; return new Vector2(sp.x / k, (Screen.height - sp.y) / k);
    }

    static string PersoId(Proto25DPlayer p) => ToyPhones.PersoId(p);
    static string Nom(string id) => id == "kwak" ? "Kwak" : id == "banane" ? "Banane" : id == "cosmo" ? "Cosmo" : "Clic";
    static bool OnPhone(int player) => player < ToyPhones.Slots.Length && ToyPhones.Slots[player] != null && ToyPhones.Slots[player].Connected;

    void OnGUI()
    {
        if (!Active || !ToyScreens.InGame || ToyRoomTransition.Playing) return;
        if (!fBungee)
        {
            fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold");
            fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); fMarker = Resources.Load<Font>("UI/Polices/PermanentMarker");
            icoGrappin = Resources.Load<Texture2D>("UI/Tuto/ico-grappin");
        }
        GUI.depth = -20;
        float k = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        W = Screen.width / k; ox = (W - 1920f) / 2f;
        var l = Lead();
        if (l)
        {
            if (phase == Phase.Accueil) DrawAccueil(l);
            else if (phase == Phase.Fin) DrawFin(l);
            else DrawEtape(l);
        }
        GUI.matrix = m0;
    }

    // ---------------- T1 : accueil
    void Portrait(Rect r, string id, float rot)
    {
        var m = GUI.matrix; Rot(rot, r.center);
        Shadow(r, 40, 14);
        GBox(r, C("#7a1d2e"), C("#3a0f1c"), 40, Red, 14f);
        var img = Img("UI/Tuto/portrait-" + id);
        if (img) GUI.DrawTexture(new Rect(r.x + 30, r.y + 26, r.width - 60, r.height - 46), img, ScaleMode.ScaleToFit);
        GUI.matrix = m;
    }
    void Pill(Rect r, Color fill, Color edge, float bw = 3f) => Box(r, fill, r.height / 2, edge, bw);
    void GoldButton(Rect r, string s, int size, bool cream = false, bool selected = true)
    {
        float pulse = selected ? 1f + .025f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
        var m = GUI.matrix; Sca(Vector2.one * pulse, r.center);
        if (selected) Box(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), new Color(1, 1, 1, .22f), r.height / 2 + 10, Color.white, 4f);
        Shadow(r, r.height / 2, 12, .55f);
        if (cream) GBox(r, Cream, C("#e9dcc6"), r.height / 2, Ink, 6f); else GBox(r, C("#ffe27a"), C("#ffb21f"), r.height / 2, Ink, 6f);
        Box(new Rect(r.x + 24, r.y + 10, r.width - 48, r.height * .28f), new Color(1, 1, 1, .35f), r.height * .14f, Color.clear);
        T(r, s, fBungee, size, cream ? Ink : BtnInk);
        GUI.matrix = m;
    }

    void DrawAccueil(Proto25DPlayer l)
    {
        float a = Mathf.Clamp01((Time.unscaledTime - phaseAt) * 3f);
        Box(new Rect(0, 0, W, 1080), new Color(Ink.r, Ink.g, Ink.b, .6f * a), 0, Color.clear);
        var m = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.85f, 1f, Mathf.SmoothStep(0, 1, a)), new Vector2(W / 2, 540));
        string id = PersoId(l);
        Portrait(new Rect(ox + 100, 236, 500, 660), id, -4f);

        var c = new Rect(ox + 700, 150, 1110, 780); Card(c, 56, .97f);
        float cx = c.center.x;
        Pill(new Rect(cx - 80, 196, 160, 50), Dark, Ink); T(new Rect(cx - 80, 196, 160, 50), "NIVEAU 1", fMono, 22, Gold);
        Out(new Rect(c.x, 262, c.width, 120), niveau, fBungee, niveau.Length > 12 ? 84 : 100, Cream, 6f);
        {
            var tr = new Rect(cx - 200, 396, 400, 92); var mm = GUI.matrix; Rot(-2.5f, tr.center);
            Shadow(tr, 46, 8, .5f); GBox(tr, C("#ffe27a"), C("#ffb21f"), 46, Ink, 6f); T(tr, "TUTORIEL", fBungee, 54, BtnInk); GUI.matrix = mm;
        }
        T(new Rect(c.x + 70, 536, c.width - 140, 100), "Salut ! Moi, c'est " + Nom(id) + ". Je t'apprends à courir,\nsauter, glisser, t'accrocher et grimper avant l'aube.", fArchivo, 36, Cream);
        string[] chips = { "COURIR", "SAUTER", "GLISSER", "GRAPPIN", "GRIMPER" }; Color[] dots = { Cream, Gold, Teal, Lilac, Orange };
        float[] cw = { 176, 178, 188, 188, 188 }; float tot = 0; foreach (var w in cw) tot += w + 14; float x = cx - (tot - 14) / 2;
        for (int i = 0; i < chips.Length; i++)
        {
            var r = new Rect(x, 652, cw[i], 60); Pill(r, Dark, Ink); Dot(new Vector2(r.x + 30, r.center.y), 18, dots[i]);
            T(new Rect(r.x + 48, r.y, r.width - 56, r.height), chips[i], fMono, 22, Cream); x += cw[i] + 14;
        }
        GoldButton(new Rect(cx - 315, 736, 630, 112), "COMMENCER", 52);
        T(new Rect(c.x, 868, c.width, 40), OnPhone(l.playerIndex) ? "TOUCHE SAUT SUR TON TÉLÉPHONE POUR CONTINUER" : "APPUIE SUR SAUT (B1) POUR CONTINUER", fMono, 18, Muted);
        GUI.matrix = m;
    }

    // ---------------- T2 à T6 : étapes
    void DrawEtape(Proto25DPlayer l)
    {
        float t = Time.time;
        // pastille « ÉTAPE n / 6 » sous le chrono
        float spw = 236 + Steps.Length * 30; var sp = new Rect(W / 2 - spw / 2, 154, spw, 50); Shadow(sp, 25, 6); Pill(sp, Panel, Ink, 3f);
        T(new Rect(sp.x + 26, sp.y, 170, sp.height), "ÉTAPE " + (step + 1) + " / " + Steps.Length, fMono, 20, Cream, TextAnchor.MiddleLeft);
        for (int i = 0; i < Steps.Length; i++)
        {
            bool cur = i == step && !done[i];
            Dot(new Vector2(sp.x + 202 + i * 30, sp.center.y), cur ? 22 : 20, Ink);
            Dot(new Vector2(sp.x + 202 + i * 30, sp.center.y), cur ? 16 : 15, done[i] ? Gold : cur ? Cream : Dark);
        }

        // repères autour du jouet
        var pp = ToScreen(l.transform.position + Vector3.up * (l.height * .55f));
        if (pp.HasValue && doneAt < 0)
        {
            var p = pp.Value; float d = 1f;   // sens de la course à l'écran : vers les X Blender croissants
            var ahead = ToScreen(l.transform.position + Vector3.left * 0.5f); if (ahead.HasValue) d = Mathf.Sign(ahead.Value.x - p.x + 0.001f);
            switch (step)
            {
                case S_COURIR:
                    DashCircle(p, 130, Gold, t * 25f); Chevrons(new Vector2(p.x + d * 190 - (d < 0 ? 124 : 0), p.y), Gold, t);
                    Tag(new Vector2(p.x + d * 230 - (d < 0 ? 200 : 0), p.y - 150), "à toi !", Marker); break;
                case S_SAUT:
                    for (int i = 1; i <= 18; i++)
                    {
                        float u = i / 18f; var q = new Vector2(p.x + d * u * 380, p.y - 4 * 230 * u * (1 - u) * 1.15f + u * 40);
                        float pulse = Mathf.Repeat(t * 1.2f - u, 1f) < .12f ? 15 : 11; Dot(q, pulse + 4, Ink); Dot(q, pulse, Gold);
                    }
                    DashCircle(new Vector2(p.x + d * 380, p.y + 40), 48, Gold, t * 40f, 12, 7f);
                    Tag(new Vector2(p.x + d * 60 - (d < 0 ? 240 : 0), p.y - 300), "saut ×2 !", Marker); break;
                case S_GLISSE:
                    DashCircle(p, 130, Teal, t * 25f); Chevrons(new Vector2(p.x + d * 190 - (d < 0 ? 124 : 0), p.y + 20), Teal, t);
                    Tag(new Vector2(p.x + d * 200 - (d < 0 ? 420 : 0), p.y - 90), "sous les meubles", Teal, -5f, 48); break;
                case S_GRAPPIN: DrawGrappleHint(l, p, d, t); break;
                case S_GRIMPE:
                {
                    DashCircle(p, 120, Orange, t * 25f);
                    var mv = GUI.matrix; var at = new Vector2(p.x + d * 150, p.y - 60); Rot(-90f, at);   // chevrons vers le haut, devant le jouet
                    Chevrons(at, Orange, t); GUI.matrix = mv;
                    Tag(new Vector2(p.x + d * 220 - (d < 0 ? 300 : 0), p.y - 200), "au mur, grimpe !", Orange, -6f, 50); break;
                }
                case S_PORTE:
                    Chevrons(new Vector2(p.x + d * 150 - (d < 0 ? 124 : 0), p.y), Gold, t);
                    Tag(new Vector2(p.x + d * 150 - (d < 0 ? 240 : 0), p.y - 130), "la porte !", Marker); break;
            }
        }
        if (step == S_ECRAN) DrawCallouts();
        if (doneAt > 0 && pp.HasValue)
        {
            float u = Mathf.Clamp01((Time.time - doneAt) / .25f);
            var r = new Rect(pp.Value.x - 160, pp.Value.y - 260, 420, 100); var mm = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.4f, 1f, u), r.center);
            Tag(new Vector2(r.x, r.y), "bravo !", Gold, -8f, 72); GUI.matrix = mm;
        }

        // barre de dialogue
        var b = new Rect(W / 2 - 810, 830, 1620, 210); Shadow(b, 56, 12, .5f); Box(b, new Color(Panel.r, Panel.g, Panel.b, .97f), 56, Ink, 5f);
        string id = PersoId(l); var col = PlayerCol[Mathf.Clamp(l.playerIndex, 0, 3)];
        var hr = new Rect(b.x + 38, b.y + 30, 150, 150); Box(hr, Ink, 75, Ink); Box(new Rect(hr.x + 3, hr.y + 3, hr.width - 6, hr.height - 6), col, 72, Color.clear);
        var head = Img("UI/Tuto/tete-" + id); if (head) GUI.DrawTexture(new Rect(hr.x + 9, hr.y + 9, hr.width - 18, hr.height - 18), head, ScaleMode.ScaleAndCrop, true, 0, Color.white, Vector4.zero, new Vector4(66, 66, 66, 66));
        string nom = Nom(id).ToUpperInvariant(); float tw = 34 + nom.Length * 20;
        var tg = new Rect(b.x + 224, b.y + 22, tw, 38); Pill(tg, Red, Ink, 3f); T(tg, nom, fBungee, 24, Cream);
        bool hurt = Time.time - hurtAt < 3f; bool hasPad = !hurt && step != S_ECRAN && doneAt < 0 && Steps[step].bouton != "";
        string txt = hurt ? "Aïe ! Un danger t'a touché : tu perds un {cœur}. Le {fil de remontage} te remet en piste."
                   : doneAt > 0 ? "{Bien joué !} " + (step + 1 < Steps.Length ? "On passe à la suite…" : "")
                   : step == S_GRAPPIN ? GrappleText(l) : OnPhone(l.playerIndex) ? Steps[step].tel : Steps[step].borne;
        T(new Rect(b.x + 224, b.y + 70, hasPad ? 960 : step == S_ECRAN && !hurt ? 1040 : 1320, 120), Rich(txt, Gold), fArchivo, 44, Cream, TextAnchor.UpperLeft, true);
        if (hasPad) MiniManette(new Vector2(b.x + 1224, b.y + 19.5f), Bouton(), t);
        else if (step == S_ECRAN && !hurt && doneAt < 0)
        {
            float f = Mathf.Clamp01((Time.time - stepAt) / dureeEcran);
            T(new Rect(b.xMax - 330, b.y + 70, 290, 70), OnPhone(l.playerIndex) ? "SAUT > SUITE" : "B1 > SUITE", fMono, 22, Muted, TextAnchor.MiddleRight);
            Box(new Rect(b.x + 60, b.yMax - 22, b.width - 120, 8), Dark, 4, Clear0);
            Box(new Rect(b.x + 60, b.yMax - 22, (b.width - 120) * f, 8), Gold, 4, Clear0);
        }
    }
    static readonly Color Clear0 = Color.clear;

    // Étape grappin. Les points d'ancrage s'affichent tout seuls : le jeu (ToyGrappleFx) pose un anneau rouge qui pulse
    // sur le crochet que GRAPPIN attraperait maintenant (Proto25DPlayer.AimTarget). Le tuto l'explique en trois temps.
    string GrappleText(Proto25DPlayer l)
    {
        string b = OnPhone(l.playerIndex) ? "{GRAPPIN}" : "{GRAPPIN} (B2)";
        if (l.IsGrappling) return "Tu es accroché ! Balance-toi… puis {relâche} " + b + " pour t'envoler !";
        if (l.AimTarget) return "{Anneau rouge} : point d'ancrage à portée ! Maintiens " + b + " pour t'accrocher.";
        return "Un {anneau rouge} apparaît tout seul sur les {points d'ancrage} à portée. Avance !";
    }

    void DrawGrappleHint(Proto25DPlayer l, Vector2 p, float d, float t)
    {
        if (l.IsGrappling) { Tag(new Vector2(p.x + d * 90 - (d < 0 ? 200 : 0), p.y - 170), "lâche !", Gold, -8f, 64); return; }
        Transform target = l.AimTarget; bool inRange = target;
        if (!target && l.grapplePoints != null)                               // pas encore à portée : le prochain crochet devant
        {
            float best = 3.5f; float x0 = BX(l);
            foreach (var g in l.grapplePoints) { if (!g) continue; float dx = -g.position.x - x0; if (dx > -0.3f && dx < best) { best = dx; target = g; } }
        }
        var q = target ? ToScreen(target.position) : null;
        if (q.HasValue && q.Value.x > 40 && q.Value.x < W - 40 && q.Value.y > 40 && q.Value.y < 1040)
        {
            var e = q.Value; float dist = Vector2.Distance(p, e); int n = Mathf.Max(4, (int)(dist / 34f));
            Color c = inRange ? Red : Muted;
            for (int i = 1; i < n; i++) { float u = i / (float)n; var o = Vector2.Lerp(p, e, u); if (Vector2.Distance(o, e) < 75) continue; Dot(o, 14, Ink); Dot(o, 10, c); }
            bool above = e.y > 260;
            var at = new Vector2(e.x - 170, above ? e.y - 190 : e.y + 70);
            if (inRange)
            {   // l'anneau rouge du jeu est déjà là : on le montre du doigt
                float bob = 8f * Mathf.Sin(t * 6f);
                Out(new Rect(e.x - 30, (above ? e.y - 120 : e.y + 50) + bob, 60, 60), above ? "▼" : "▲", null, 44, Red, 3f);
                Tag(at, "point d'ancrage !", Red, -5f, 52);
            }
            else
            {   // pas encore à portée : cercle gris sur le prochain crochet
                DashCircle(e, 62, Muted, t * 20f, 14, 7f);
                Tag(at, "bientôt à portée…", Muted, -5f, 46);
                Chevrons(new Vector2(p.x + d * 150 - (d < 0 ? 124 : 0), p.y), Lilac, t);
            }
        }
        else
        {
            Chevrons(new Vector2(p.x + d * 150 - (d < 0 ? 124 : 0), p.y), Lilac, t);
            Tag(new Vector2(p.x + d * 150 - (d < 0 ? 380 : 0), p.y - 130), "un crochet plus loin", Lilac, -6f, 48);
        }
    }

    void Callout(Rect r, Vector2 tip, string titre, string texte, Color col)
    {
        Shadow(r, 26, 8);
        Box(new Rect(tip.x - 16, tip.y - 2, 32, 30), Ink, 6, Clear0);   // pointe (losange)
        var m = GUI.matrix; Rot(45f, new Vector2(tip.x, tip.y + 16)); Box(new Rect(tip.x - 13, tip.y + 3, 26, 26), col, 3, Clear0); GUI.matrix = m;
        Box(r, Panel, 26, col, 5f);
        T(new Rect(r.x + 26, r.y + 14, r.width - 40, 26), titre, fMono, 18, col, TextAnchor.MiddleLeft);
        T(new Rect(r.x + 26, r.y + 44, r.width - 44, r.height - 54), texte, fArchivo, 28, Cream, TextAnchor.UpperLeft, true);
    }
    void DrawCallouts()
    {
        float a = Mathf.Clamp01((Time.time - stepAt) * 3f); var m = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.7f, 1f, a), new Vector2(W / 2, 300));
        Callout(new Rect(44, 290, 480, 140), new Vector2(130, 264), "VIES", "Un danger te touche : tu perds un cœur.", Red);
        Callout(new Rect(W / 2 - 310, 290, 400, 110), new Vector2(W / 2 - 220, 264), "CHRONO", "Sors avant l'aube !", Muted);
        Callout(new Rect(W - 520, 290, 480, 140), new Vector2(W - 120, 264), "CLÉS", "Ramasse-les toutes pour battre ton record.", Gold);
        GUI.matrix = m;
    }

    // mini manette de la maquette (360 × 171) : le bouton de l'étape brille, les autres sont éteints
    void MiniManette(Vector2 o, string hl, float t)
    {
        var r = new Rect(o.x, o.y, 360, 171); Box(r, C("#1b1630"), 36, new Color(Muted.r, Muted.g, Muted.b, .6f), 3f);
        float glow = .5f + .5f * Mathf.Sin(t * 6f);
        System.Action<Rect, float, bool> Halo = (q, rad, on) => { if (on) Box(new Rect(q.x - 7, q.y - 7, q.width + 14, q.height + 14), new Color(1f, .85f, .3f, .25f + .35f * glow), rad + 7, Cream, 3f); };
        bool dir = hl == "dir", saut = hl == "saut", gl = hl == "glisse", gr = hl == "grappin";
        float off = .3f;
        // joystick ◀ ▶
        var j = new Rect(o.x + 19.8f, o.y + 84.6f, 135, 68.4f); Halo(j, 25, dir);
        Box(j, new Color(.06f, .05f, .1f, .85f), 25.2f, dir ? Cream : Clear0, dir ? 3f : 0f);
        foreach (var bx in new[] { 27f, 93.6f })
        {
            var q = new Rect(o.x + bx, o.y + 91.8f, 54, 54); float al = dir ? 1f : off;
            Box(q, new Color(Cream.r, Cream.g, Cream.b, al), 16.2f, Clear0);
            T(q, bx < 50 ? "◀" : "▶", null, 24, new Color(Ink.r, Ink.g, Ink.b, al));
        }
        var g = new Rect(o.x + 167.4f, o.y + 97.2f, 86.4f, 46.8f); Halo(g, 19.8f, gl);
        GBox(g, C("#6fe3d0"), C("#1f9f98"), 19.8f, gl ? Cream : Ink, gl ? 3f : 2f, gl ? 1f : off); T(g, "GLISSADE", fBungee, 12, new Color(Cream.r, Cream.g, Cream.b, gl ? 1f : off));
        var gp = new Rect(o.x + 205.2f, o.y + 23.4f, 133.2f, 48.6f); Halo(gp, 19.8f, gr);
        GBox(gp, C("#b49cff"), C("#7a5be0"), 19.8f, gr ? Cream : Ink, gr ? 3f : 2f, gr ? 1f : off); T(gp, "GRAPPIN", fBungee, 18, new Color(Cream.r, Cream.g, Cream.b, gr ? 1f : off));
        var s = new Rect(o.x + 266.4f, o.y + 75.6f, 79.2f, 79.2f); Halo(s, 27, saut);
        GBox(s, C("#ffe27a"), C("#ffb21f"), 27, saut ? Cream : Ink, saut ? 3f : 2f, saut ? 1f : off); T(s, "SAUT", fBungee, 20, new Color(BtnInk.r, BtnInk.g, BtnInk.b, saut ? 1f : off));
    }

    // ---------------- T7 : tuto terminé
    void DrawFin(Proto25DPlayer l)
    {
        float a = Mathf.Clamp01((Time.unscaledTime - phaseAt) * 3f);
        Box(new Rect(0, 0, W, 1080), new Color(Ink.r, Ink.g, Ink.b, .65f * a), 0, Clear0);
        var m = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.85f, 1f, Mathf.SmoothStep(0, 1, a)), new Vector2(W / 2, 540));
        Out(new Rect(0, 70, W, 160), "TUTO TERMINÉ !", fBungee, 120, Gold, 8f);
        T(new Rect(0, 250, W, 50), "Tu sais tout faire. Le couloir t'attend : file avant l'aube !", fArchivo, 34, Cream);
        Portrait(new Rect(ox + 116, 408, 360, 470), PersoId(l), -4f);
        Color[] cols = { Cream, Gold, Teal, Lilac, Orange };
        for (int i = 0; i <= S_GRIMPE; i++)
        {
            var r = new Rect(ox + 660, 330 + i * 104, 380, 92); Shadow(r, 48, 6); Pill(r, Panel, Ink, 4f);
            var cr = new Rect(r.x + 16, r.y + 18, 60, 60); Box(cr, Ink, 30, Ink);
            Box(new Rect(cr.x + 4, cr.y + 4, 52, 52), done[i] ? cols[i] : Dark, 26, Clear0);
            if (done[i]) T(cr, "✓", null, 34, Ink);
            T(new Rect(r.x + 92, r.y + 12, r.width - 100, 46), Steps[i].titre, fBungee, 34, done[i] ? Cream : Muted, TextAnchor.MiddleLeft);
            T(new Rect(r.x + 94, r.y + 58, r.width - 100, 24), done[i] ? Steps[i].sous : "À REVOIR", fMono, 14, done[i] ? Muted : Marker, TextAnchor.MiddleLeft);
        }
        GoldButton(new Rect(ox + 1265, 440, 565, 112), "C'EST PARTI !", 46, false, sel == 0);
        GoldButton(new Rect(ox + 1265, 580, 565, 112), "REFAIRE LE TUTO", 40, true, sel == 1);
        T(new Rect(ox + 1265, 720, 565, 40), OnPhone(l.playerIndex) ? "◀ ▶ CHOISIR  ·  SAUT VALIDER" : "JOYSTICK CHOISIR  ·  B1 VALIDER", fMono, 18, Muted);
        T(new Rect(0, 1000, W, 40), "NIVEAU 1 · " + niveau, fMono, 18, Muted);
        GUI.matrix = m;
    }
}
