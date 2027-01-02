/*
 ToyPanique — coups de panique toutes les 15 s (18/12/2026).

 Toutes les 15 secondes de jeu (le chrono « avant l'aube » de ToyHud), l'écran bat comme un cœur : contours rouges sur
 les quatre bords (même rouge que le GAME OVER), et un message qui claque sous le chrono (« DÉPÊCHE-TOI ! »,
 « LE TEMPS PASSE ! »…) avec le temps restant. Dans la dernière minute, c'est plus fort et plus rouge.
 Rien quand le chrono est arrêté (lobby, démo, cinématiques, survol de la map) ni pendant un écran de défaite.
 Effets « pulse » sur chaque battement : volume de post-process URP (vignette rouge, aberration chromatique, légère
 déformation de l'objectif), petite secousse de la caméra, et le chrono du HUD qui grossit et rougit (Battement).
*/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(85)]
public class ToyPanique : MonoBehaviour
{
    public static float Intervalle = 15f;
    const float Duree = 2.0f;

    static ToyPanique inst;
    int dernier = 0; float t = -1f; string msg = ""; int n;
    float restant;
    /// 0..1 : force du battement en cours (lu par le HUD pour faire battre le chrono).
    public static float Battement { get; private set; }
    Volume vol; Vignette vig; ChromaticAberration ca; LensDistortion ld;

    // 01/01/2027 : messages d'après le lore validé (docs/LORE-PROPOSITION.md), selon le chapitre et le moment
    static readonly string[] MessagesMaison = { "DÉPÊCHE-TOI !", "SUIS LES CLÉS DE HULO !", "L'AUBE ARRIVE !", "HULO A BESOIN DE TOI !", "TIC TAC, TIC TAC…", "PLUS VITE !" };
    static readonly string[] MessagesMaisonFin = { "VITE !!", "L'AUBE SE LÈVE !", "COURS !!", "HULO VA PARTIR !" };
    static readonly string[] MessagesRue = { "LE CAMION S'ÉLOIGNE !", "HULO EST DEDANS !", "NE LE PERDS PAS !", "PLUS VITE !" };
    static readonly string[] MessagesEgouts = { "HULO APPELLE !", "ILS ARRIVENT !", "LES RATS T'ONT ENTENDU !", "PLUS VITE !", "ILS VONT LE DÉMONTER !", "TIC TAC, TIC TAC…" };
    static readonly string[] MessagesEgoutsFin = { "VITE !!", "HULO PANIQUE !", "COURS !!", "L'AUBE SE LÈVE !" };
    static readonly string[] MessagesLibres = { "SORTEZ D'ICI !", "EMMÈNE HULO !", "FILEZ !", "PLUS VITE !" };

    static string[] Liste(bool fin)
    {
        var c2 = ToyChapitre2.Instance;
        if (c2 && c2.phase == ToyChapitre2.Phase.Liberes) return MessagesLibres;
        if (c2 && c2.phase == ToyChapitre2.Phase.Rue) return MessagesRue;
        if (c2 && (c2.phase == ToyChapitre2.Phase.Egouts || c2.phase == ToyChapitre2.Phase.Chute)) return fin ? MessagesEgoutsFin : MessagesEgouts;
        return fin ? MessagesMaisonFin : MessagesMaison;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyPanique").AddComponent<ToyPanique>();
        DontDestroyOnLoad(inst.gameObject);
        inst.CreerVolume();
    }

    void Update()
    {
        var hud = ToyHud.Instance;
        bool enJeu = hud && ToyScreens.InGame && !ToyScreens.InLobby && !ToyDemo.Active && !ToyBoss.CinematicPlaying && !ToyIntroPartie.EnCours;
        float ecoule = hud ? hud.totalSeconds - ToyHud.Remaining : 0f;
        int k = Mathf.FloorToInt(ecoule / Intervalle);
        if (!hud || ecoule < 1f) { dernier = 0; t = -1f; return; }                // nouvelle partie : on repart de zéro
        if (k > dernier)
        {
            dernier = k;
            if (enJeu && ToyHud.Remaining > 0f && !ToyEcransDefaite.Actif)
            {
                restant = ToyHud.Remaining; t = 0f;
                var liste = Liste(restant <= 60f); msg = liste[n++ % liste.Length];
                // les téléphones vibrent en boum-boum (motif joué par la page de la manette)
                foreach (var pc in ToyPhones.Slots) if (pc != null && pc.Connected) pc.Buzz(restant <= 60f ? 700 : 420, restant <= 60f ? "panique-fin" : "panique");
            }
        }
        float t0 = t;
        if (t >= 0f) { t += Time.deltaTime; if (t >= Duree || !enJeu || ToyEcransDefaite.Actif) t = -1f; }
        Battement = t >= 0f ? Pulse(t) : Mathf.MoveTowards(Battement, 0f, Time.deltaTime * 4f);
        // une petite secousse sur chacun des deux battements
        if (t >= 0f && ((t0 < 0.12f && t >= 0.12f) || (t0 < 0.42f && t >= 0.42f)))
        {
            Vector3 c = Vector3.zero; int nb = 0; foreach (var p in Proto25DPlayer.All) if (p) { c += p.transform.position; nb++; }
            if (nb > 0) ToyCameraManager.Shake(c / nb, restant <= 60f ? 0.006f : 0.004f);
        }
        if (vol)
        {
            float fin = restant <= 60f ? 1f : 0.75f;
            vol.weight = Battement;
            vig.intensity.value = 0.55f * fin; ca.intensity.value = 1f * fin; ld.intensity.value = -0.22f * fin;
        }
    }

    /// Battement de cœur : boum-boum, puis ça retombe doucement (0..1).
    static float Pulse(float t)
    {
        float b1 = Mathf.Exp(-Mathf.Pow((t - 0.12f) / 0.10f, 2)), b2 = Mathf.Exp(-Mathf.Pow((t - 0.42f) / 0.12f, 2));
        float tenue = Mathf.Clamp01(1f - (t - 0.5f) / (Duree - 0.5f));
        return Mathf.Max(Mathf.Max(b1, b2 * 0.85f), 0.3f * tenue);
    }

    /// Volume de post-process global (priorité haute) : son poids suit le battement.
    void CreerVolume()
    {
        var go = new GameObject("ToyPanique_Volume"); DontDestroyOnLoad(go);
        vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50f; vol.weight = 0f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.hideFlags = HideFlags.HideAndDontSave; vol.sharedProfile = prof;
        vig = prof.Add<Vignette>(true); vig.color.Override(new Color(.9f, .05f, .12f)); vig.intensity.Override(0.55f); vig.smoothness.Override(0.75f); vig.rounded.Override(false);
        ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(1f);
        ld = prof.Add<LensDistortion>(true); ld.intensity.Override(-0.22f); ld.scale.Override(1f);
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fMono;
    static Texture2D haut, bas, gauche, droite;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static readonly Color Ink = new Color(.08f, .06f, .12f), Red = new Color(1f, .27f, .35f), Cream = new Color(1f, .97f, .92f);

    GUIStyle St(Font f, int size, Color c)
    {
        string k = (f ? f.name : "-") + size + c;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset() };
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }
    /// Dégradés blancs (opaque au bord, transparent vers le centre), teintés par GUI.color.
    static void Textures()
    {
        if (haut) return;
        haut = Tex(1, 64); bas = Tex(1, 64); gauche = Tex(64, 1); droite = Tex(64, 1);
        for (int i = 0; i < 64; i++)
        {
            var c = new Color(1, 1, 1, Mathf.Pow(1f - i / 63f, 1.8f));            // opaque au bord, transparent vers le centre
            haut.SetPixel(0, 63 - i, c); bas.SetPixel(0, i, c); gauche.SetPixel(i, 0, c); droite.SetPixel(63 - i, 0, c);
        }
        haut.Apply(); bas.Apply(); gauche.Apply(); droite.Apply();
    }
    static Texture2D Tex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
    static float Back(float x) { x = Mathf.Clamp01(x); float c = 1.7f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3) + c * Mathf.Pow(x - 1f, 2); }

    /// Le message de panique est à l'écran (le HUD cache alors son autocollant « VITE !! », au même endroit).
    public static bool MessageVisible => Time.unscaledTime - vuA < 0.15f;
    static float vuA = -9f;
    void OnGUI()
    {
        if (t < 0f || ToyPartyManager.MasquerHud) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); }
        Textures();
        GUI.depth = -40;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc;
        bool fin = restant <= 60f;

        // battement de cœur : boum-boum, puis ça retombe
        float b1 = Mathf.Exp(-Mathf.Pow((t - 0.12f) / 0.10f, 2)), b2 = Mathf.Exp(-Mathf.Pow((t - 0.42f) / 0.12f, 2));
        float tenue = Mathf.Clamp01(1f - (t - 0.5f) / (Duree - 0.5f));
        float pulse = Mathf.Max(Mathf.Max(b1, b2 * 0.85f), 0.45f * tenue) * (fin ? 1f : 0.8f);
        float ep = (fin ? 300f : 230f) * (0.75f + 0.25f * pulse);
        GUI.color = new Color(Red.r, Red.g, Red.b, (fin ? 1f : 0.85f) * pulse);
        GUI.DrawTexture(new Rect(0, 0, W, ep), haut);
        GUI.DrawTexture(new Rect(0, 1080 - ep, W, ep), bas);
        GUI.DrawTexture(new Rect(0, 0, ep, 1080), gauche);
        GUI.DrawTexture(new Rect(W - ep, 0, ep, 1080), droite);
        GUI.color = Color.white;

        // message qui claque sous le chrono, et le temps restant
        float a = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((Duree - t) / 0.35f);
        if (a > 0.05f) vuA = Time.unscaledTime;                              // le texte est lisible : le « VITE !! » du HUD s'efface
        float k = Back(t * 4f), shake = t < 0.5f ? Mathf.Sin(t * 95f) * 9f * (1f - t / 0.5f) : 0f;
        float haut2 = ToyPile.Y("panique", 158f);                            // sous le compteur de la rue ou la barre de boss
        var r = new Rect(0, haut2, W, 110); var c = new Vector2(W / 2, r.center.y);
        var m = GUI.matrix;
        GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, -3f), Vector3.one * Mathf.Lerp(2.2f, 1f, k) * (1f + 0.05f * b2)) * Matrix4x4.Translate(-(Vector3)c);
        var ombre = St(fBungee, fin ? 92 : 80, new Color(Ink.r, Ink.g, Ink.b, a));
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6f; GUI.Label(new Rect(r.x + shake + Mathf.Cos(an) * 6f, r.y + Mathf.Sin(an) * 6f, r.width, r.height), msg, ombre); }
        GUI.Label(new Rect(r.x + shake, r.y + 9f, r.width, r.height), msg, ombre);
        GUI.Label(new Rect(r.x + shake, r.y, r.width, r.height), msg, St(fBungee, fin ? 92 : 80, new Color(Red.r, Red.g, Red.b, a)));
        GUI.matrix = m;
        int mm = Mathf.FloorToInt(restant / 60f), ss = Mathf.FloorToInt(restant % 60f);
        string sous = "PLUS QUE " + mm + ":" + ss.ToString("00") + " AVANT L'AUBE";
        var sr = new Rect(W / 2 - 300, haut2 + 108, 600, 44);
        float sa = a * Mathf.Clamp01((t - 0.15f) * 6f);
        GUI.color = new Color(1, 1, 1, sa);
        // la couleur passée à DrawTexture ignore GUI.color : le fondu est mis dans les couleurs (sinon le fond reste seul à l'écran)
        GUI.DrawTexture(sr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(Ink.r, Ink.g, Ink.b, .85f * sa), Vector4.zero, new Vector4(22, 22, 22, 22));
        GUI.DrawTexture(sr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(Red.r, Red.g, Red.b, sa), new Vector4(3, 3, 3, 3), new Vector4(22, 22, 22, 22));
        GUI.Label(sr, sous, St(fMono, 22, Cream));
        GUI.color = Color.white; GUI.matrix = m0;
    }
}
