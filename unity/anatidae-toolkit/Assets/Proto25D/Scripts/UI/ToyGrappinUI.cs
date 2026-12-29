/*
 ToyGrappinUI — viseur du grappin dessiné par-dessus l'écran (19/12/2026).

 • Cible à portée (Proto25DPlayer.AimTarget) : gros anneau doré qui pulse, 4 crochets qui tournent autour,
   étiquette « GRAPPIN » (« J1 GRAPPIN » / « J2 GRAPPIN » à deux). Nouvelle cible : le viseur se resserre d'un coup (« clac »).
 • Lancer : l'anneau se resserre sur le point ; accroche : éclair blanc qui s'ouvre et s'efface.
 • Cible hors du cadre (ou cachée sous le chrono, le bandeau de la pièce…) : flèche au bord de l'écran, tournée vers elle,
   avec la distance.
 • 20/12/2026 : couleurs du grappin ROUGE (comme la corde ; le doré reste aux clés et au fil de remontage),
   onomatopée « CLAC ! » en étoile à l'accroche, « TCHONG ! » gris quand le crochet rebondit sur une surface.
 Remplace l'anneau 3D de ToyGrappleFx pour la visée (trop fin, souvent caché par le HUD). Le crochet, la corde et les
 ondes de choc 3D restent. Retour téléphone (bouton GRAPPIN allumé, vibrations) : ToyPhones.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(120)]
public class ToyGrappinUI : MonoBehaviour
{
    public static bool Actif = true;
    static ToyGrappinUI inst;

    static readonly Color Gold = new Color(1f, .27f, .22f), Ink = new Color(.08f, .06f, .14f), Cream = new Color(1f, .97f, .92f);
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f) };

    class Etat { public Transform cible; public float pop = 1f, popV, flash = -1f, rate = -1f; public Vector3 flashAt, rateAt; public bool tirait; public Vector2 lisse; public bool lisseOk; public float rot; }
    static readonly Color Gris = new Color(.78f, .78f, .84f);
    readonly HashSet<Proto25DPlayer> abonnes = new HashSet<Proto25DPlayer>();
    readonly Etat[] etats = { new Etat(), new Etat() };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyGrappinUI").AddComponent<ToyGrappinUI>();
        DontDestroyOnLoad(inst.gameObject);
    }

    /// Le viseur est-il affiché en ce moment (sinon rien : menus, cinématiques, survol).
    public static bool Visible => Actif && ToyScreens.InGame && !ToyIntroPartie.EnCours && !ToyBoss.CinematicPlaying && !ToyPartyManager.MasquerHud && !ToyEcransDefaite.Actif && !ToyDemo.Overlay;

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || p.playerIndex > 1) continue;
            var e = etats[p.playerIndex];
            if (abonnes.Add(p)) { var pe = e; p.GrappleMissed += (pos, touche) => { if (touche) { pe.rate = 0f; pe.rateAt = pos; } }; }
            if (e.rate >= 0f) { e.rate += dt; if (e.rate > 0.55f) e.rate = -1f; }
            Transform aim = p.IsFiring || p.IsGrappling ? null : p.AimTarget;
            if (aim != e.cible) { e.cible = aim; if (aim) { e.pop = 1.9f; e.popV = 0f; e.lisseOk = false; } }
            e.popV += ((1f - e.pop) * 320f - e.popV * 17f) * dt; e.pop += e.popV * dt;
            bool accroche = p.IsGrappling && p.Anchor;
            if (accroche && e.tirait) { e.flash = 0f; e.flashAt = p.Anchor.position; e.rot = Random.Range(-14f, 14f); }
            e.tirait = p.IsFiring;
            if (e.flash >= 0f) { e.flash += dt; if (e.flash > 0.6f) e.flash = -1f; }
        }
    }

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fMono;
    static Texture2D fleche;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    GUIStyle St(Font f, int size, Color c)
    {
        string k = (f ? f.name : "-") + size + c;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset() }; s.normal.textColor = s.hover.textColor = c; styles[k] = s; }
        return s;
    }
    static void Fleche()
    {
        if (fleche) return;
        const int N = 64; fleche = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {   // triangle pointe vers la droite, bords adoucis
            float u = x / (N - 1f), v = Mathf.Abs(y / (N - 1f) - 0.5f) * 2f;
            float d = Mathf.Min((1f - u) - v * 0.92f, u - 0.05f);
            fleche.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(d * 30f)));
        }
        fleche.Apply();
    }
    static void Anneau(Vector2 c, float r, float ep, Color col)
    {
        var rr = new Rect(c.x - r, c.y - r, 2 * r, 2 * r);
        GUI.DrawTexture(rr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, col, new Vector4(ep, ep, ep, ep), new Vector4(r, r, r, r));
    }
    static void Pave(Rect r, Color c, float rad) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));

    void OnGUI()
    {
        if (!Visible || Event.current.type != EventType.Repaint) return;
        var cam = Camera.main; if (!cam) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); }
        Fleche();
        GUI.depth = -50;                                                         // au-dessus du HUD : jamais caché par le chrono
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc, H = 1080f;
        bool deux = Proto25DPlayer.All.Count > 1;
        float t = Time.time;

        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || p.playerIndex > 1 || !p.controllable && !p.IsFiring) continue;
            var e = etats[p.playerIndex];
            Color tag = deux ? PlayerCol[p.playerIndex] : Gold;

            // éclair d'accroche + « CLAC ! »
            if (e.flash >= 0f && Ecran(cam, e.flashAt, sc, out Vector2 fp))
            {
                float u = Mathf.Clamp01(e.flash / 0.4f);
                Anneau(fp, 30f + 90f * (1f - (1f - u) * (1f - u)), 10f * (1f - u), new Color(1f, .95f, .9f, 1f - u));
                // le crochet est souvent au ras du haut du cadre : le mot reste dans l'écran, sous le HUD
                Vector2 op = fp + new Vector2(0f, fp.y < 260f ? 70f : -62f);
                op.x = Mathf.Clamp(op.x, 120f, W - 120f); op.y = Mathf.Clamp(op.y, 210f, H - 220f);
                Onomatopee(op, "CLAC !", e.flash, 0.6f, tag, e.rot, 42);
            }
            // le crochet rebondit (grappin Zoya) : « TCHONG ! » gris
            if (e.rate >= 0f && Ecran(cam, e.rateAt, sc, out Vector2 rp))
                Onomatopee(new Vector2(Mathf.Clamp(rp.x, 120f, W - 120f), Mathf.Clamp(rp.y - 40f, 210f, H - 220f)), "TCHONG !", e.rate, 0.55f, Gris, 8f, 22);
            // lancer : l'anneau se resserre sur le point visé
            if (p.IsFiring && p.HookTarget && Ecran(cam, p.HookTarget.position, sc, out Vector2 hp) && Dedans(hp, W, H, 0f))
            {
                float k = 0.5f + 0.5f * Mathf.Sin(t * 40f);
                Anneau(hp, 26f, 6f, new Color(1f, .95f, .9f, .9f)); Anneau(hp, 40f + 4f * k, 3f, new Color(Gold.r, Gold.g, Gold.b, .7f));
                continue;
            }
            if (!e.cible) continue;

            Vector3 w = e.cible.position;
            bool devant = Ecran(cam, w, sc, out Vector2 sp);
            bool visible = devant && Dedans(sp, W, H, 4f) && !SousHud(sp, W);   // au ras du bord : le viseur reste (les crochets sont souvent en haut du cadre)
            if (visible)
            {
                if (!e.lisseOk) { e.lisse = sp; e.lisseOk = true; } else e.lisse = Vector2.Lerp(e.lisse, sp, 1f - Mathf.Exp(-Time.deltaTime * 30f));
                Viseur(e.lisse, e.pop, t, tag, deux ? "J" + (p.playerIndex + 1) + " GRAPPIN" : "GRAPPIN");
            }
            else
            {
                e.lisseOk = false;
                float dist = Vector3.Distance(p.HandPoint, w);
                HorsCadre(devant ? sp : new Vector2(W - sp.x, H - sp.y), W, H, tag, dist, t, e.pop);
            }
        }
        GUI.matrix = m0; GUI.color = Color.white;
    }

    /// Point du monde -> coordonnées IMGUI (1080 de haut). Faux s'il est derrière la caméra.
    static bool Ecran(Camera cam, Vector3 w, float sc, out Vector2 p)
    {
        Vector3 s = cam.WorldToScreenPoint(w);
        p = new Vector2(s.x / sc, (Screen.height - s.y) / sc);
        return s.z > 0f;
    }
    static bool Dedans(Vector2 p, float W, float H, float marge) => p.x > marge && p.x < W - marge && p.y > marge && p.y < H - marge;
    /// Zones du HUD (vies, chrono, bandeau de la pièce, barre de progression) : un point dessous compte comme hors cadre.
    static bool SousHud(Vector2 p, float W)
    {
        if (p.y < 150f && (p.x < 420f || Mathf.Abs(p.x - W / 2f) < 230f || p.x > W - 540f)) return true;
        if (p.y > 975f && Mathf.Abs(p.x - W / 2f) < 470f) return true;
        return false;
    }

    void Viseur(Vector2 c, float pop, float t, Color tag, string texte)
    {
        float pulse = 1f + 0.07f * Mathf.Sin(t * 7f);
        float r = 34f * pulse * Mathf.Clamp(pop, 0.75f, 2.2f);
        float a = Mathf.Clamp01(2.2f - pop);                                     // apparaît pendant qu'il se resserre
        // halo sombre (lisible sur tous les décors), anneau doré, point central
        Anneau(c, r + 7f, 14f, new Color(Ink.r, Ink.g, Ink.b, .55f * a));
        Anneau(c, r, 6f, new Color(Gold.r, Gold.g, Gold.b, a));
        Pave(new Rect(c.x - 5, c.y - 5, 10, 10), new Color(Cream.r, Cream.g, Cream.b, a), 5);
        // 4 crochets qui tournent autour
        var mg = GUI.matrix;
        float rot = t * 70f;
        for (int i = 0; i < 4; i++)
        {
            GUI.matrix = mg; GUIUtility.RotateAroundPivot(rot + i * 90f, c);
            var b = new Rect(c.x + r + 8f, c.y - 3f, 16f, 6f);
            Pave(new Rect(b.x - 1, b.y - 2, b.width + 2, b.height + 4), new Color(Ink.r, Ink.g, Ink.b, .6f * a), 4);
            Pave(b, new Color(Gold.r, Gold.g, Gold.b, a), 3);
        }
        GUI.matrix = mg;
        // étiquette
        float lw = texte.Length * 15f + 34f;
        var lr = new Rect(c.x - lw / 2f, c.y + r + 18f, lw, 34f);
        Pave(new Rect(lr.x, lr.y + 4, lr.width, lr.height), new Color(0, 0, 0, .35f * a), 17);
        Pave(lr, new Color(Ink.r, Ink.g, Ink.b, .9f * a), 17);
        GUI.DrawTexture(lr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(tag.r, tag.g, tag.b, a), new Vector4(3, 3, 3, 3), new Vector4(17, 17, 17, 17));
        GUI.Label(lr, texte, St(fBungee, 18, new Color(Cream.r, Cream.g, Cream.b, a)));
    }

    /// Onomatopée de BD : étoile à pointes derrière le mot, entrée en « pop », petit tremblement, sortie en fondu.
    void Onomatopee(Vector2 c, string mot, float age, float duree, Color fond, float rot, int taille)
    {
        float x = Mathf.Clamp01(age / 0.16f), pop = 1f + 2.70158f * Mathf.Pow(x - 1f, 3f) + 1.70158f * Mathf.Pow(x - 1f, 2f);
        float a = 1f - Mathf.Clamp01((age - duree * 0.6f) / (duree * 0.4f));
        if (a <= 0f) return;
        var mg = GUI.matrix;
        pop = Mathf.Max(pop, 0.01f); GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), c);
        GUIUtility.RotateAroundPivot(rot + Mathf.Sin(age * 50f) * 3f * (1f - x), c);
        var st = St(fBungee, taille, new Color(Cream.r, Cream.g, Cream.b, a));
        float tw = st.CalcSize(new GUIContent(mot)).x, R = tw * 0.5f + 22f;
        var m2 = GUI.matrix;
        for (int i = 0; i < 10; i++)
        {   // étoile : 10 losanges allongés en rayons, encre puis couleur
            GUI.matrix = m2; GUIUtility.RotateAroundPivot(i * 36f, c);
            float l = (i % 2 == 0 ? 1f : 0.72f) * R;
            Pave(new Rect(c.x - 8f, c.y - l - 4f, 16f, l + 8f), new Color(Ink.r, Ink.g, Ink.b, .9f * a), 8);
        }
        for (int i = 0; i < 10; i++)
        {
            GUI.matrix = m2; GUIUtility.RotateAroundPivot(i * 36f, c);
            float l = (i % 2 == 0 ? 1f : 0.72f) * R;
            Pave(new Rect(c.x - 5f, c.y - l, 10f, l), new Color(fond.r, fond.g, fond.b, a), 5);
        }
        GUI.matrix = m2;
        Pave(new Rect(c.x - tw / 2f - 14f, c.y - taille * 0.75f, tw + 28f, taille * 1.5f), new Color(fond.r, fond.g, fond.b, a), taille * 0.75f);
        var om = St(fBungee, taille, new Color(Ink.r, Ink.g, Ink.b, a));
        var r = new Rect(c.x - 200f, c.y - taille, 400f, taille * 2f);
        for (int i = 0; i < 8; i++) { float an = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * 3f, r.y + Mathf.Sin(an) * 3f, r.width, r.height), mot, om); }
        GUI.Label(r, mot, st);
        GUI.matrix = mg;
    }

    void HorsCadre(Vector2 sp, float W, float H, Color tag, float dist, float t, float pop)
    {
        Vector2 c = new Vector2(W / 2f, H / 2f), d = sp - c;
        if (d.sqrMagnitude < 1f) d = Vector2.up * -1f;
        // point sur le bord (marges : on reste sous le HUD du haut et au-dessus de la barre du bas)
        float mx = W / 2f - 70f, myHaut = H / 2f - 190f, myBas = H / 2f - 150f;
        float my = d.y < 0f ? myHaut : myBas;
        float k = Mathf.Min(mx / Mathf.Max(1e-3f, Mathf.Abs(d.x)), my / Mathf.Max(1e-3f, Mathf.Abs(d.y)));
        Vector2 b = c + d * k;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        float bob = 6f * Mathf.Sin(t * 8f), s = Mathf.Clamp(pop, 1f, 1.6f);
        Vector2 n = d.normalized;
        Vector2 pt = b + n * bob;
        // pastille + flèche
        Anneau(pt, 30f * s, 30f * s, new Color(Ink.r, Ink.g, Ink.b, .85f));
        Anneau(pt, 30f * s, 4f, tag);
        var mg = GUI.matrix; GUIUtility.RotateAroundPivot(ang, pt);
        GUI.color = tag; GUI.DrawTexture(new Rect(pt.x + 24f * s, pt.y - 18f * s, 34f * s, 36f * s), fleche); GUI.color = Color.white;
        GUI.matrix = mg;
        GUI.Label(new Rect(pt.x - 30, pt.y - 13, 60, 26), "G", St(fBungee, 24, Cream));
        GUI.Label(new Rect(pt.x - 60, pt.y + 34f * s, 120, 24), dist.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + " m", St(fMono, 18, Cream));
    }
}
