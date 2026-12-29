/*
 ToyFilRemontage — visuel et message du FIL DE REMONTAGE (20/12/2026). Aucun effet sur la physique :
 ToyPartyManager.Leash déplace le jouet et appelle Dessiner() à chaque image.

 • Câble : deux brins dorés torsadés (cordelette), contour encre pour qu'il se lise sur tous les décors,
   lueur additive où des « perles » de lumière filent vers la clé (le fil s'enroule).
 • Lancer : le fil part de la clé et file jusqu'au jouet, il pend et vibre, puis se tend pendant le tirage.
 • Clé de remontage dorée (Resources/Cles/Cle_Remontage) au bout du fil : elle tourne comme si elle enroulait le fil.
 • Arrivée : le fil claque et disparaît, anneau doré et étincelles autour du jouet.
 • Message au-dessus du jouet : pastille « TROP LENT ! » / « CHUTE ! » / « AÏE ! » + sous-titre (le danger ou
   « LE FIL TE RAMÈNE »), rangée de cœurs où le cœur perdu saute et tombe, « -1 » qui monte.
*/
using System.Collections.Generic;
using UnityEngine;

public class ToyFilRemontage : MonoBehaviour
{
    public static readonly List<ToyFilRemontage> Actifs = new List<ToyFilRemontage>();

    static readonly Color Or = new Color(1f, .8f, .2f), OrSombre = new Color(.86f, .5f, .07f), OrClair = new Color(1f, .95f, .7f);
    static readonly Color Encre = new Color(.08f, .05f, .14f), Creme = new Color(1f, .97f, .92f);
    static readonly Color Rouge = new Color(.95f, .2f, .25f), Orange = new Color(1f, .55f, .12f);
    const int N = 36;

    Proto25DPlayer p; string raison, sousTitre; bool danger; int hpApres, hpMax; bool perdu;
    float t0, finT = -1f; Vector3 finAt; Vector3 depth;
    LineRenderer contour, brinA, brinB, lueur;
    Transform cle; float cleSpin, clePop;

    static Material matLigne, matLueur; static GameObject modeleCle; static bool modeleCherche;

    /// raison null : pas de message (retour au point de reprise, déjà annoncé par les écrans de défaite).
    public static ToyFilRemontage Creer(Proto25DPlayer p, Transform parent, string raison, string sousTitre, bool danger, bool perdu, Material mat)
    {
        var go = new GameObject("Fil_de_remontage"); go.layer = 2;
        if (parent) go.transform.SetParent(parent, false);
        var f = go.AddComponent<ToyFilRemontage>();
        f.p = p; f.raison = raison; f.sousTitre = sousTitre; f.danger = danger; f.perdu = perdu;
        f.hpApres = Mathf.Max(0, p.hp); f.hpMax = Mathf.Max(1, p.maxHp); f.t0 = Time.time; f.depth = p.depth;
        if (!matLigne) matLigne = mat ? mat : new Material(Shader.Find("Sprites/Default"));
        if (!matLueur)
        {
            var sh = Shader.Find("Proto25D/RaiLumiere");
            matLueur = sh ? new Material(sh) : new Material(matLigne);
            if (sh) { matLueur.SetColor("_Color", Color.white); matLueur.SetFloat("_NearFade", 0f); }
        }
        f.contour = f.Ligne("Fil_Contour", matLigne, 0.016f);
        f.lueur = f.Ligne("Fil_Lueur", matLueur, 0.04f);
        f.brinB = f.Ligne("Fil_BrinB", matLigne, 0.0058f);
        f.brinA = f.Ligne("Fil_BrinA", matLigne, 0.0058f);
        f.contour.startColor = f.contour.endColor = Encre;
        f.brinA.startColor = f.brinA.endColor = Or;
        f.brinB.startColor = f.brinB.endColor = OrSombre;
        f.contour.sortingOrder = 0; f.lueur.sortingOrder = 1; f.brinB.sortingOrder = 2; f.brinA.sortingOrder = 3;
        f.CreerCle();
        Actifs.Add(f);
        return f;
    }

    LineRenderer Ligne(string n, Material m, float w)
    {
        var go = new GameObject(n); go.layer = 2; go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = m; lr.useWorldSpace = true; lr.positionCount = N; lr.widthMultiplier = w;
        lr.numCapVertices = 3; lr.numCornerVertices = 2; lr.alignment = LineAlignment.View;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }

    void CreerCle()
    {
        if (!modeleCherche) { modeleCle = Resources.Load<GameObject>("Cles/Cle_Remontage"); modeleCherche = true; }
        if (!modeleCle) return;
        cle = new GameObject("Fil_Cle").transform; cle.SetParent(transform, false);
        var v = Instantiate(modeleCle, cle).transform;
        v.localPosition = Vector3.zero; v.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var an = v.GetComponent<Animation>(); if (an) { an.playAutomatically = false; an.Stop(); }
        foreach (var c in v.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var r in v.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        cle.localScale = Vector3.zero;
    }

    /// lance : 0 → 1 pendant que le fil file de la clé au jouet ; tire : 0 → 1 pendant le tirage (le fil se tend).
    public void Dessiner(Vector3 crochet, Vector3 jouet, float lance, float tire)
    {
        float dt = Time.deltaTime, t = Time.time;
        Vector3 bout = Vector3.Lerp(crochet, jouet, 1f - (1f - lance) * (1f - lance));          // pointe qui file vers le jouet
        Vector3 ab = bout - crochet; float L = ab.magnitude;
        Vector3 dir = L > 1e-4f ? ab / L : Vector3.down;
        Vector3 cote = Vector3.Cross(depth, dir).normalized; if (cote.sqrMagnitude < .5f) cote = Vector3.right;
        var cam = Camera.main;
        Vector3 versCam = cam ? (cam.transform.position - crochet).normalized : -depth;
        float mou = (1f - tire) * (lance < 1f ? .5f + .5f * lance : 1f);                         // pend au lancer, se tend en tirant
        float vib = lance < 1f ? 1f : Mathf.Lerp(1f, .25f, tire);
        float tours = Mathf.Max(3f, L * 30f);                                                    // ~ un tour tous les 3 cm
        float spin = t * 26f;                                                                    // la torsade défile vers la clé

        for (int i = 0; i < N; i++)
        {
            float k = i / (N - 1f), cloche = Mathf.Sin(k * Mathf.PI);
            Vector3 c = crochet + ab * k;
            c += Vector3.down * cloche * (0.03f + 0.05f * Mathf.Min(L, 1.5f)) * mou;
            c += cote * Mathf.Sin(k * 14f - t * 34f) * 0.0045f * vib * cloche;                    // le fil vibre
            float ph = k * tours * Mathf.PI * 2f + spin, rr = 0.0032f;
            Vector3 o = (cote * Mathf.Cos(ph) + depth * Mathf.Sin(ph)) * rr;
            contour.SetPosition(i, c - versCam * 0.002f);
            lueur.SetPosition(i, c - versCam * 0.001f);
            brinA.SetPosition(i, c + o);
            brinB.SetPosition(i, c - o);
        }
        contour.enabled = lueur.enabled = brinA.enabled = brinB.enabled = true;

        // perles de lumière qui filent du jouet vers la clé (le fil s'enroule)
        float g1 = 1f - Mathf.Repeat(t * 1.8f, 1f), g2 = 1f - Mathf.Repeat(t * 1.8f + .5f, 1f), bw = .07f;
        float fond = .22f + .25f * tire;
        var grad = new Gradient();
        var ak = new List<GradientAlphaKey> { new GradientAlphaKey(fond, 0f), new GradientAlphaKey(fond, 1f) };
        foreach (float g in new[] { g1, g2 })
        {
            if (g - bw < .01f || g + bw > .99f) continue;
            ak.Add(new GradientAlphaKey(fond, g - bw)); ak.Add(new GradientAlphaKey(1f, g)); ak.Add(new GradientAlphaKey(fond, g + bw));
        }
        ak.Sort((x, y) => x.time.CompareTo(y.time));
        grad.SetKeys(new[] { new GradientColorKey(Or, 0f), new GradientColorKey(OrClair, 1f) }, ak.ToArray());
        lueur.colorGradient = grad;
        lueur.widthMultiplier = 0.028f + 0.008f * Mathf.Sin(t * 12f);

        // largeur : un peu plus fine une fois tendue
        float w = Mathf.Lerp(0.0062f, 0.0048f, tire);
        brinA.widthMultiplier = brinB.widthMultiplier = w;
        contour.widthMultiplier = w * 2f + 0.0045f;

        // clé au bout du fil : apparaît en « pop », tourne de plus en plus vite pendant le tirage
        if (cle)
        {
            clePop = Mathf.MoveTowards(clePop, 1f, dt * 6f);
            float s = 0.065f / 0.14f * (clePop < 1f ? 1f + Mathf.Sin(clePop * Mathf.PI) * .5f : 1f) * clePop;
            cleSpin += dt * (240f + 900f * tire);
            cle.position = crochet + Vector3.up * 0.012f;
            Vector3 axe = cam ? -cam.transform.forward : -depth;
            cle.rotation = Quaternion.LookRotation(axe, Vector3.up) * Quaternion.Euler(0f, 0f, cleSpin);
            cle.localScale = Vector3.one * s;
        }
        finAt = jouet;
    }

    /// Le jouet est arrivé : le fil claque et disparaît (anneau doré au point d'arrivée, puis destruction).
    public void Finir()
    {
        finT = 0f;
        if (contour) contour.enabled = lueur.enabled = brinA.enabled = brinB.enabled = false;
        if (cle) cle.gameObject.SetActive(false);
        Destroy(gameObject, 0.6f);
    }

    void Update() { if (finT >= 0f) finT += Time.deltaTime; }
    void OnDestroy() { Actifs.Remove(this); }

    // ------------------------------------------------------------------ message au-dessus du jouet
    static Font fBungee, fMono;
    static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static GUIStyle St(Font f, int size, Color c)
    {
        string k = (f ? f.name : "-") + size + c;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, fontStyle = f ? FontStyle.Normal : FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset(), wordWrap = false }; s.normal.textColor = c; styles[k] = s; }
        return s;
    }
    static void Pave(Rect r, Color c, float rad) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
    static void Bord(Rect r, Color c, float ep, float rad) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, new Vector4(ep, ep, ep, ep), new Vector4(rad, rad, rad, rad));
    static void Anneau(Vector2 c, float r, float ep, Color col) => Bord(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), col, ep, r);
    static Color A(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    static void Contour(Rect r, string s, GUIStyle st, GUIStyle ombre, float ep)
    {
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * ep, r.y + Mathf.Sin(a) * ep, r.width, r.height), s, ombre); }
        GUI.Label(r, s, st);
    }
    static float BackOut(float x) { x = Mathf.Clamp01(x); float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !p) return;
        if (!ToyScreens.InGame || ToyPartyManager.MasquerHud || ToyBoss.CinematicPlaying) return;
        var cam = Camera.main; if (!cam) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); }
        GUI.depth = -40;
        float sc = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
        float W = Screen.width / sc, H = 1080f;
        float age = Time.time - t0;

        // arrivée : anneau doré + étincelles
        if (finT >= 0f && Ecran(cam, finAt + Vector3.up * 0.07f, sc, out Vector2 fp))
        {
            float u = Mathf.Clamp01(finT / 0.45f), e = 1f - (1f - u) * (1f - u);
            Anneau(fp, 24f + 80f * e, 12f * (1f - u), A(Or, 1f - u));
            Anneau(fp, 14f + 46f * e, 5f * (1f - u), A(Creme, 1f - u));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + .3f, d = 30f + 90f * e, s = 9f * (1f - u);
                Pave(new Rect(fp.x + Mathf.Cos(a) * d - s / 2, fp.y + Mathf.Sin(a) * d - s / 2, s, s), A(OrClair, 1f - u), s / 2);
            }
        }

        // message : pastille + sous-titre + cœurs, au-dessus du jouet (gardé dans l'écran)
        float vie = finT >= 0f ? 1f - Mathf.Clamp01((finT - 0.25f) / 0.3f) : 1f;
        if (!string.IsNullOrEmpty(raison) && vie > 0f && Ecran(cam, p.transform.position + Vector3.up * 0.2f, sc, out Vector2 sp))
        {
            Vector2 c = new Vector2(Mathf.Clamp(sp.x, 230f, W - 230f), Mathf.Clamp(sp.y - 70f, 200f, H - 260f));
            float pop = BackOut(age / 0.28f), wob = Mathf.Sin(age * 16f) * 4f * Mathf.Exp(-age * 3f);
            var mg = GUI.matrix;
            pop = Mathf.Max(pop, 0.01f); GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), c);
            GUIUtility.RotateAroundPivot(-4f + wob, c);
            Color fond = danger ? Rouge : Orange;
            var st = St(fBungee, 40, A(Creme, vie)); var om = St(fBungee, 40, A(Encre, vie));
            float tw = st.CalcSize(new GUIContent(raison)).x + 56f;
            var r = new Rect(c.x - tw / 2f, c.y - 34f, tw, 68f);
            Pave(new Rect(r.x + 4, r.y + 8, r.width, r.height), new Color(0, 0, 0, .35f * vie), 34);
            Pave(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), A(Encre, vie), 39);
            Pave(r, A(fond, vie), 34);
            Pave(new Rect(r.x + 10, r.y + 6, r.width - 20, r.height * .36f), new Color(1, 1, 1, .22f * vie), 14);   // reflet
            Contour(new Rect(r.x, r.y + 2, r.width, r.height), raison, st, om, 3f);
            GUI.matrix = mg;

            // sous-titre (danger ou explication du fil)
            if (!string.IsNullOrEmpty(sousTitre))
            {
                float sa = Mathf.Clamp01((age - 0.12f) / 0.2f) * vie;
                var ss = St(fBungee, 20, A(Or, sa)); var so = St(fBungee, 20, A(Encre, sa));
                float sw = ss.CalcSize(new GUIContent(sousTitre)).x + 30f;
                var sr = new Rect(c.x - sw / 2f, c.y + 40f, sw, 34f);
                Pave(sr, A(Encre, .88f * sa), 17);
                Bord(sr, A(Or, sa), 2f, 17);
                Contour(sr, sousTitre, ss, so, 1.5f);
            }

            // cœurs : le cœur perdu saute, tourne et tombe ; « -1 » qui monte
            if (perdu)
            {
                float hy = c.y + (string.IsNullOrEmpty(sousTitre) ? 52f : 92f), hs = 46f, gap = 6f;
                float x0 = c.x - (hpMax * hs + (hpMax - 1) * gap) / 2f;
                float ha = Mathf.Clamp01((age - 0.18f) / 0.15f) * vie;
                for (int i = 0; i < hpMax; i++)
                {
                    var hr = new Rect(x0 + i * (hs + gap), hy, hs, hs);
                    if (i < hpApres) { Contour(hr, "♥", St(null, 46, A(Rouge, ha)), St(null, 46, A(Encre, ha)), 2.5f); continue; }
                    if (i == hpApres)
                    {
                        float u = Mathf.Clamp01((age - 0.25f) / 0.7f);
                        float s = u < .2f ? 1f + u * 3f : 1.6f * (1f - (u - .2f) / .8f * .5f);
                        Vector2 hc = hr.center + new Vector2(u * 44f, -22f * Mathf.Sin(u * Mathf.PI) + 140f * u * u);   // petit saut puis chute
                        var mh = GUI.matrix; GUIUtility.RotateAroundPivot(u * 160f, hc); s = Mathf.Max(s, 0.01f); GUIUtility.ScaleAroundPivot(new Vector2(s, s), hc);
                        Contour(new Rect(hc.x - hs / 2, hc.y - hs / 2, hs, hs), "♥", St(null, 46, A(Rouge, ha * (1f - u))), St(null, 46, A(Encre, ha * (1f - u))), 2.5f);
                        GUI.matrix = mh;
                        Contour(hr, "♥", St(null, 36, A(new Color(.35f, .3f, .45f), ha * u)), St(null, 36, A(Encre, ha * u)), 2f);   // cœur vide qui reste
                        float ma = Mathf.Clamp01(1f - (age - 0.6f) / 0.5f) * ha;
                        Contour(new Rect(x0 + hpMax * (hs + gap) + 2f, hy + 6f - 16f * u, 60f, 34f), "-1", St(fBungee, 26, A(Rouge, ma)), St(fBungee, 26, A(Encre, ma)), 2f);
                        continue;
                    }
                    Contour(hr, "♥", St(null, 36, A(new Color(.35f, .3f, .45f), ha)), St(null, 36, A(Encre, ha)), 2f);
                }
            }
        }
        GUI.matrix = m0; GUI.color = Color.white;
    }

    static bool Ecran(Camera cam, Vector3 w, float sc, out Vector2 p)
    {
        Vector3 s = cam.WorldToScreenPoint(w);
        p = new Vector2(s.x / sc, (Screen.height - s.y) / sc);
        return s.z > 0f;
    }
}
