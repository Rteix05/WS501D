/*
 ToyCinematiqueIntro — cinématique d'accroche avant l'écran d'accueil (20/12/2026).
 Inspirée des courts métrages « horreur-comédie » de Fortnitemares (poursuite de nuit, yeux rouges dans le noir,
 lumière qui grésille, jump scare final) : Aspiro et Ginger poursuivent Cosmo à travers la maison endormie.

 Jouée au démarrage du jeu et à chaque retour à l'accueil (bouton blanc, 60 s sans rien toucher au lobby).
   1. le salon, minuit            : deux yeux rouges s'allument sous le canapé          « MINUIT. »
   2. la cuisine                  : le pot de whey tremble                              « …ILS SE SONT RÉVEILLÉS. »
   3. le couloir d'en bas (côté)  : Cosmo détale, Ginger et Aspiro à ses trousses      « COSMO A UN PROBLÈME. »
   4. la cuisine (face, caméra qui recule devant Cosmo) : les deux poursuivants derrière lui  « DEUX PROBLÈMES. »
   5. gros plan sur Cosmo, Ginger bondit dans le champ (jump scare, secousse)          « COURS ! » puis flash blanc
 Cosmo, Ginger et Aspiro sont des DOUBLURES : copies des modèles (sans script, sans collision), créées le temps de la
 cinématique ; les vrais boss et le jouet du lobby ne bougent pas (le jouet et le chat du lobby sont masqués).
 B1 / Entrée / clic / un bouton du téléphone : passer (ToyScreens appelle Passer()).
 La caméra est pilotée par ToyCameraBlender34.Cine* (comme le survol de ToyIntroPartie), après la caméra du lobby.
 Coordonnées : X Blender le long du couloir (Unity x = −X), couloir de jeu z = −2,15 et sol y = −2,60 au rez-de-chaussée.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(150)]          // après ToyScreens (caméra du lobby), avant ToyCameraBlender34 (200)
public class ToyCinematiqueIntro : MonoBehaviour
{
    static ToyCinematiqueIntro inst;
    public static bool EnCours => inst && inst.joue;
    /// Fin de la cinématique (passée ou finie) : l'accueil relance l'arrivée de son logo.
    public static System.Action Finie;

    [Tooltip("Correction d'orientation du modèle de Cosmo (degrés)")] public float cosmoYaw = 0f;
    [Tooltip("Correction d'orientation du modèle de Ginger (degrés) : le modèle regarde vers -Z")] public float gingerYaw = 180f;

    const float Sol = -2.60f, Z = -1.75f;   // poursuite juste devant le couloir de jeu : dégagé de X 17 à 43,5 (sondé le 20/12)
    /// Hauteur du sol sous (X, z) : les doublures n'ont pas de collision, le rayon ne touche que le décor.
    static float SolA(float X, float z)
    {
        return Physics.Raycast(new Vector3(-X, -2.0f, z), Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : Sol;
    }
    static readonly float[] Durees = { 2.4f, 2.3f, 4.0f, 3.6f, 3.0f };
    static readonly string[] Titres = { "MINUIT.", "…ILS SE SONT RÉVEILLÉS.", "COSMO A UN PROBLÈME.", "DEUX PROBLÈMES.", "COURS !" };
    static readonly string[] Sous = { "Dans la maison, tout le monde dort.", "Aspiro sous le canapé. Ginger dans son pot.", "Un jouet tout seul, la nuit. Mauvaise idée.", "Et l'aube est encore loin.", "" };

    bool joue; float t; int plan = -1; float fin = -9f, shake;
    GameObject cosmo, ginger, aspiro; Animator cosmoAnim, gingerAnim; string gingerClip;
    readonly List<Renderer> caches = new List<Renderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("OUT_Cinematique_Intro").AddComponent<ToyCinematiqueIntro>();
        DontDestroyOnLoad(inst.gameObject);
    }

    /// Lance la cinématique (appelé par ToyScreens quand l'accueil s'ouvre).
    public static void Jouer() { if (inst) { inst.Nettoyer(); inst.joue = true; inst.t = 0f; inst.plan = -1; } }
    /// Passer : on coupe sur l'accueil.
    public static void Passer() { if (inst && inst.joue) inst.Arreter(); }

    static float Total { get { float d = 0f; foreach (var x in Durees) d += x; return d; } }

    float phCoeur = 1f, prochainSouffle; bool souffle, sautJoue;
    void Arreter()
    {
        ToyAudio.Boucle("aspiro_moteur", 0f);
        ToyAudio.Sfx(t >= Total ? "logo" : "whoosh", .8f, 1f, 0f);       // l'accord du logo (ou un souffle si on a passé)
        phCoeur = 1f; prochainSouffle = 0f;
        joue = false; fin = Time.unscaledTime; plan = -1;
        Nettoyer();
        Finie?.Invoke();
    }

    void Nettoyer()
    {
        ToyAspirateurBoss.Apercu = false;
        foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat) b.Apercu(false);
        if (cosmo) Destroy(cosmo); if (ginger) Destroy(ginger); if (aspiro) Destroy(aspiro);
        cosmo = ginger = aspiro = null; cosmoAnim = gingerAnim = null; gingerClip = null;
        foreach (var r in caches) if (r) r.enabled = true;
        caches.Clear();
    }
    void OnDestroy() { if (inst == this) Nettoyer(); }

    // ------------------------------------------------------------------ doublures
    static GameObject Doublure(GameObject src, string nom)
    {
        if (!src || src.GetComponent<Proto25DPlayer>() || src.GetComponent<ToyBoss>() || src.GetComponent<ToyAspirateurBoss>()) return null;   // jamais la racine d'un joueur ou d'un boss
        // copie sous un parent inactif : aucun script ne se réveille (Awake / OnEnable) avant d'être retiré
        var sas = new GameObject("sas"); sas.SetActive(false);
        var o = Instantiate(src, sas.transform); o.name = nom;
        foreach (var m in o.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(m);
        foreach (var j in o.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j);
        foreach (var c in o.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (var rb in o.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        // support : il porte l'échelle et l'orientation (l'Animator réécrit celles de la racine du modèle, comme sous Echelle_0.15m en jeu)
        var support = new GameObject(nom);
        support.transform.localScale = src.transform.lossyScale;
        o.transform.SetParent(support.transform, false);
        o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; o.transform.localScale = Vector3.one;
        Destroy(sas); o.SetActive(true);
        foreach (var a in o.GetComponentsInChildren<Animator>(true)) { a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        return support;
    }

    void CreerDoublures()
    {
        var p = Proto25DPlayer.All.Count > 0 ? Proto25DPlayer.All[0] : null;
        if (p && p.animator)
        {
            cosmo = Doublure(p.animator.gameObject, "Cine_Cosmo");
            if (cosmo) { cosmoAnim = cosmo.GetComponentInChildren<Animator>(); if (cosmoAnim) cosmoAnim.speed = 1f; }
        }
        foreach (var b in ToyBoss.All)
            if (b && b.kind == ToyBoss.Kind.Chat && b.anim) { ginger = Doublure(b.anim.gameObject, "Cine_Ginger"); if (ginger) gingerAnim = ginger.GetComponentInChildren<Animator>(); break; }
        var asp = FindFirstObjectByType<ToyAspirateurBoss>();
        if (asp && (asp.pivot || asp.modele))
        {
            aspiro = Doublure((asp.pivot ? asp.pivot : asp.modele).gameObject, "Cine_Aspiro");
            if (aspiro)
            {
                var l = new GameObject("Yeux").AddComponent<Light>(); l.transform.SetParent(aspiro.transform, false);
                l.transform.localPosition = new Vector3(0, .08f, .12f); l.type = LightType.Point; l.color = new Color(1f, .1f, .08f); l.range = .5f; l.intensity = 1.1f;
            }
        }
        // petits objets posés au sol entre la caméra et la poursuite (ballon, chaussures, skate…) : retirés du champ, comme sur un plateau
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            var b = r.bounds;
            if (b.center.x > -17f || b.center.x < -44f) continue;                          // couloir d'en bas et cuisine
            if (b.center.z < -1.62f || b.center.z > -0.3f || b.min.y > -2.15f || b.size.magnitude > 1.3f) continue;
            r.enabled = false; caches.Add(r);
        }
        // le jouet, ses socles et le chat du lobby ne doivent pas apparaître dans les plans
        foreach (var pl in Proto25DPlayer.All) if (pl) foreach (var r in pl.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; caches.Add(r); }
        foreach (var nom in new[] { "Lobby_Ginger", "Lobby_Socle_J1", "Lobby_Socle_J2" })
        { var g = GameObject.Find(nom); if (g) foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; caches.Add(r); } }
    }

    void Placer(GameObject o, float X, float y, float z, Vector3 dir, float yaw)
    {
        if (!o) return;
        o.SetActive(true);
        o.transform.position = new Vector3(-X, SolA(X, z) + (y - Sol), z);
        o.transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, yaw, 0);
    }
    void Masquer(GameObject o) { if (o && o.activeSelf) o.SetActive(false); }
    void GingerJoue(string clip) { if (!gingerAnim || gingerClip == clip) return; gingerClip = clip; gingerAnim.CrossFadeInFixedTime(clip, .15f); }

    // ------------------------------------------------------------------ mise en scène
    void LateUpdate()
    {
        if (!joue) return;
        if (ToyIntroPartie.EnCours || Proto25DPlayer.All.Count == 0) return;            // écran de chargement du lancement : on attend
        if (!ToyScreens.Accueil) { Arreter(); return; }
        if (!cosmo && !ginger && !aspiro) CreerDoublures();
        float dt = Time.unscaledDeltaTime;
        t += dt; shake = Mathf.Max(0f, shake - dt * 2.5f);
        if (t >= Total) { Arreter(); return; }

        float acc = 0f; int i = 0;
        for (; i < Durees.Length - 1; i++) { if (t < acc + Durees[i]) break; acc += Durees[i]; }
        float lt = t - acc, u = Mathf.Clamp01(lt / Durees[i]);
        if (i != plan)
        {
            plan = i; sautJoue = false;
            // sons du changement de plan
            if (i > 0) ToyAudio.Sfx("whoosh", i >= 2 ? .6f : .35f);
            if (i == 0) ToyAudio.Sfx("aspiro_reveil", .75f, 1f, 0f);
            if (i == 1) ToyAudio.Sfx("tremble", .85f, 1f, 0f);
            if (i == 4) ToyAudio.Sfx("montee", .8f, 1f, 0f);
            ToyAspirateurBoss.Apercu = i == 0;                                            // les yeux rouges sous le canapé
            foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat) b.Apercu(i == 1);   // le pot tremble
        }

        Vector3 L = Vector3.left;                                                         // sens de la fuite : vers le jardin (−x)
        Vector3 pos, vise; float fov; float vit = 0f;
        // Trajets bornés sur les zones LIBRES sondées le 20/12 (boîtes des maillages, pas seulement les collisions) :
        //   z = −1,75 : X 15,5 → 28,7 (couloir d'en bas) et X 32,0 → 42,5 (cuisine) ; entre les deux : cadre de porte (28,9) et table (31,0–31,8).
        //   caméra de face à z ≈ −1,45 : libre jusqu'à X 43,3. Rien ne traverse un meuble, ni les jouets ni la caméra.
        switch (i)
        {
            case 0: // salon : yeux rouges sous le canapé, lente poussée
                Masquer(cosmo); Masquer(ginger); Masquer(aspiro);
                pos = Vector3.Lerp(new Vector3(-48.0f, -2.02f, -0.35f), new Vector3(-48.3f, -2.16f, -0.95f), Ease(u));
                vise = new Vector3(-48.6f, -2.42f, -2.15f); fov = Mathf.Lerp(44f, 38f, u);
                break;
            case 1: // cuisine : le pot de whey tremble
                Masquer(cosmo); Masquer(ginger); Masquer(aspiro);
                pos = Vector3.Lerp(new Vector3(-40.0f, -1.20f, -0.55f), new Vector3(-40.3f, -1.30f, -1.10f), Ease(u));
                vise = new Vector3(-40.6f, -1.50f, -2.15f); fov = Mathf.Lerp(44f, 38f, u);
                break;
            case 2: // couloir d'en bas, vu de côté : Cosmo détale (X 20,3 → 27,9), Ginger puis Aspiro derrière (jamais avant X 18,4)
            {
                float cx = Mathf.Lerp(20.3f, 27.9f, u); vit = 7.6f / Durees[2];
                float gx = cx - Mathf.Lerp(1.2f, 0.55f, u), ax = cx - Mathf.Lerp(1.9f, 1.05f, u);
                PlacerCosmo(cx, L); Placer(ginger, gx, Sol, Z + .02f, L, gingerYaw); Placer(aspiro, ax, Sol, Z, L, 0f);
                float sy = SolA(cx, Z); pos = new Vector3(-(cx - .45f), sy + .2f, Z + .8f); vise = new Vector3(-(cx - .45f), sy + .1f, Z);
                fov = 46f;
                break;
            }
            case 3: // cuisine, de face : la caméra recule devant Cosmo (X 34,3 → 40,9), poursuivants jamais avant X 32,4
            {
                float cx = Mathf.Lerp(34.3f, 40.9f, u); vit = 6.6f / Durees[3];
                float gx = cx - Mathf.Lerp(1.1f, .6f, u), ax = cx - Mathf.Lerp(1.9f, 1.15f, u);
                PlacerCosmo(cx, L); Placer(ginger, gx, Sol, Z - .02f, L, gingerYaw); Placer(aspiro, ax, Sol, Z + .24f, L, 0f);   // côte à côte, sans s'emboîter
                float sy = SolA(cx, Z); pos = new Vector3(-(cx + .75f), sy + .17f, Z + .3f); vise = new Vector3(-(cx - .6f), sy + .12f, Z);
                fov = Mathf.Lerp(48f, 42f, u);
                break;
            }
            default: // gros plan (X 41,1 → 41,6), Cosmo face à nous, Ginger bondit dans le champ
            {
                float cx = Mathf.Lerp(41.1f, 41.6f, u); vit = 1.2f;
                PlacerCosmo(cx, L);
                float saut = Mathf.Clamp01((u - .45f) / .3f);
                float gx = cx - Mathf.Lerp(.9f, .15f, saut);
                Placer(ginger, gx, Sol + Mathf.Sin(saut * Mathf.PI) * .28f, Z + Mathf.Lerp(.05f, .18f, saut), L, gingerYaw);
                Masquer(aspiro);
                if (saut > 0f && !sautJoue) { sautJoue = true; shake = 1f; ToyAudio.Sfx("miaou", 1f, 1f, 0f); ToyAudio.Sfx("boum", 1f, 1f, 0f); }   // une seule fois
                float sy = SolA(cx, Z); pos = new Vector3(-(cx + .48f), sy + .15f, Z + .32f); vise = new Vector3(-(cx - .1f), sy + .11f, Z);
                fov = Mathf.Lerp(42f, 32f, u);
                break;
            }
        }
        // ambiance sonore : moteur d'Aspiro pendant la poursuite, halètements de Cosmo, cœur qui accélère (calé sur la vignette)
        ToyAudio.Boucle("aspiro_moteur", i == 2 ? .5f : i == 3 ? .7f : i == 4 ? .25f : 0f, i == 3 ? 1.08f : 1f);
        if (i >= 2 && t >= prochainSouffle) { ToyAudio.Sfx(souffle ? "halete" : "halete2", i == 4 ? .65f : .45f); souffle = !souffle; prochainSouffle = t + (i == 4 ? .22f : .28f); }
        {
            float bpm = Mathf.Lerp(80f, 190f, Mathf.Clamp01(t / Total)), ph = Mathf.Repeat(t * bpm / 60f, 1f);
            float fc = i == 0 ? .35f : i == 1 ? .5f : .85f;
            if (ph < phCoeur) ToyAudio.Sfx("coeur", fc, 1f, 0f);
            else if (phCoeur < .22f && ph >= .22f) ToyAudio.Sfx("coeur2", fc * .8f, 1f, 0f);
            phCoeur = ph;
        }
        // jambes qui moulinent : l'animation de course tourne plus vite que le déplacement (panique)
        if (cosmoAnim && cosmo && cosmo.activeSelf) { cosmoAnim.SetFloat("Speed", Mathf.Max(vit, 1.2f)); cosmoAnim.SetBool("Grounded", true); cosmoAnim.speed = i >= 2 ? 1.45f : 1f; }
        if (ginger && ginger.activeSelf) GingerJoue(i == 4 && u > .45f ? "ScratchAttack" : "Sprint");
        if (aspiro && aspiro.activeSelf)
        {   // Aspiro tangue et vibre en fonçant
            aspiro.transform.rotation *= Quaternion.Euler(Mathf.Sin(t * 22f) * 2.5f, 0, Mathf.Sin(t * 17f) * 2f);
        }

        // caméra à l'épaule pendant la poursuite, plus la secousse du bond de Ginger
        if (i >= 2)
        {
            float hk = i == 4 ? .006f : .011f;
            pos += new Vector3(Mathf.PerlinNoise(t * 3.1f, 1.7f) - .5f, Mathf.PerlinNoise(4.2f, t * 3.7f) - .5f, 0f) * hk * 2f;
            vise += new Vector3(Mathf.PerlinNoise(t * 2.3f, 8.1f) - .5f, Mathf.PerlinNoise(5.5f, t * 2.9f) - .5f, 0f) * hk * 3f;
        }
        if (shake > 0f) pos += new Vector3(Mathf.PerlinNoise(t * 40f, 0f) - .5f, Mathf.PerlinNoise(0f, t * 40f) - .5f, 0f) * .05f * shake;
        ToyCameraBlender34.CinePos = pos;
        ToyCameraBlender34.CineRot = Quaternion.LookRotation(vise - pos, Vector3.up) * Quaternion.Euler(0, 0, i >= 2 ? Mathf.Sin(t * 5.3f) * 1.6f : 0f);
        ToyCameraBlender34.CineFov = fov; ToyCameraBlender34.CineWeight = 1f;
        cosmoTete = cosmo && cosmo.activeSelf ? cosmo.transform.position + Vector3.up * .2f : (Vector3?)null;
    }

    Vector3? cosmoTete;
    /// Cosmo en panique : petits bonds, penché en avant, qui se retourne par moments vers ses poursuivants.
    void PlacerCosmo(float cx, Vector3 dir)
    {
        if (!cosmo) return;
        float hop = Mathf.Abs(Mathf.Sin(t * 15f)) * .03f;
        Placer(cosmo, cx, Sol + hop, Z, dir, cosmoYaw);
        float regard = Mathf.Max(0f, Mathf.Sin(t * 2.2f) - .55f) * 2.2f;                  // coups d'œil en arrière
        cosmo.transform.rotation *= Quaternion.Euler(12f + Mathf.Sin(t * 30f) * 4f, regard * 70f, Mathf.Sin(t * 15f) * 6f);
    }
    static float Ease(float x) => x * x * (3f - 2f * x);

    // ------------------------------------------------------------------ dessin
    static Font fBungee, fArchivo, fMono;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    static readonly Color Ink = new Color(.06f, .04f, .1f), Cream = new Color(1f, .97f, .92f), Gold = new Color(1f, .8f, .2f), Red = new Color(1f, .3f, .38f);

    GUIStyle St(Font f, int size, Color c, TextAnchor a)
    {
        string k = (f ? f.name : "-") + size + c + a;
        if (!styles.TryGetValue(k, out var s))
        {
            s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, clipping = TextClipping.Overflow, wordWrap = false, padding = new RectOffset() };
            s.normal.textColor = s.hover.textColor = c; styles[k] = s;
        }
        return s;
    }
    void Outline(Rect r, string s, GUIStyle st, Color c, Color o, float w)
    {
        var oc = st.normal.textColor; st.normal.textColor = st.hover.textColor = o;
        for (int a = 0; a < 8; a++) { float an = a * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(an) * w, r.y + Mathf.Sin(an) * w, r.width, r.height), s, st); }
        st.normal.textColor = st.hover.textColor = c; GUI.Label(r, s, st); st.normal.textColor = st.hover.textColor = oc;
    }
    static void Rect0(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);
    static Texture2D fondu;   // dégradé blanc opaque → transparent (vertical), pour la vignette du cœur
    static Texture2D Fondu()
    {
        if (fondu) return fondu;
        fondu = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) { float a = Mathf.Pow(y / 63f, 2.2f); fondu.SetPixel(0, y, new Color(1, 1, 1, a)); }
        fondu.Apply(); return fondu;
    }
    /// Battement de cœur : bords de l'écran rouges qui cognent (deux coups rapprochés), de plus en plus vite.
    void Coeur(float W, float force)
    {
        float bpm = Mathf.Lerp(80f, 190f, Mathf.Clamp01(t / Total)), ph = Mathf.Repeat(t * bpm / 60f, 1f);
        float coup = Mathf.Max(Mathf.Exp(-ph * 14f), .7f * Mathf.Exp(-Mathf.Max(0f, ph - .22f) * 14f) * (ph > .22f ? 1f : 0f));
        float a = force * (.28f + .55f * coup), e = 170f + 60f * coup;
        var c = new Color(.85f, .02f, .06f, a); var tex = Fondu(); var m = GUI.matrix;
        GUI.DrawTexture(new Rect(-10, -10, W + 20, e), tex, ScaleMode.StretchToFill, true, 0, c, 0, 0);                         // haut (opaque en haut)
        GUIUtility.RotateAroundPivot(180f, new Vector2(W / 2, 540)); GUI.DrawTexture(new Rect(-10, -10, W + 20, e), tex, ScaleMode.StretchToFill, true, 0, c, 0, 0); GUI.matrix = m;   // bas
        GUIUtility.RotateAroundPivot(-90f, new Vector2(0, 0)); GUI.DrawTexture(new Rect(-1090, -10, 1100, e), tex, ScaleMode.StretchToFill, true, 0, c, 0, 0); GUI.matrix = m;          // gauche
        GUIUtility.RotateAroundPivot(90f, new Vector2(W, 0)); GUI.DrawTexture(new Rect(W - 10, -10, 1100, e), tex, ScaleMode.StretchToFill, true, 0, c, 0, 0); GUI.matrix = m;          // droite
    }

    void OnGUI()
    {
        float sinceFin = Time.unscaledTime - fin;
        if (!joue && sinceFin > 0.6f) return;
        if (joue && (ToyIntroPartie.EnCours || Proto25DPlayer.All.Count == 0)) return;
        if (!fBungee) { fBungee = Resources.Load<Font>("UI/Polices/Bungee"); fArchivo = Resources.Load<Font>("UI/Polices/Archivo-Bold"); fMono = Resources.Load<Font>("UI/Polices/SpaceMono-Bold"); }
        float k = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k;
        GUI.depth = -40;

        if (!joue)
        {   // flash blanc de sortie : le logo de l'accueil arrive dessus
            float f = 1f - Mathf.Clamp01(sinceFin / 0.6f);
            Rect0(new Rect(-10, -10, W + 20, 1100), new Color(1f, .97f, .9f, f * f));
            GUI.matrix = m0; return;
        }

        float acc = 0f; int i = 0;
        for (; i < Durees.Length - 1; i++) { if (t < acc + Durees[i]) break; acc += Durees[i]; }
        float lt = t - acc, d = Durees[i], u = lt / d;

        // ambiance « la nuit, ça grésille » : voile sombre qui vacille, teinte rouge pendant la poursuite
        float flick = Mathf.PerlinNoise(t * 9f, 3.3f); flick = flick > .78f ? (flick - .78f) * 2.4f : 0f;
        Rect0(new Rect(-10, -10, W + 20, 1100), new Color(.02f, .01f, .05f, .16f + flick));
        if (i >= 2) Rect0(new Rect(-10, -10, W + 20, 1100), new Color(.7f, .05f, .08f, .025f + .025f * Mathf.Sin(t * 7f)));
        Coeur(W, i == 0 ? .35f : i == 1 ? .5f : 1f);
        if (i == 3 || i == 2)
        {   // lignes de vitesse qui filent du centre vers les bords
            var mc = GUI.matrix; Vector2 c0 = new Vector2(W / 2, 520);
            for (int s2 = 0; s2 < 28; s2++)
            {
                float ang = s2 * 360f / 28f + Mathf.Repeat(s2 * 47.3f, 9f), ph = Mathf.Repeat(t * 2.6f + s2 * .37f, 1f);
                float r0 = 380f + ph * 700f, len = 90f + 160f * ph;
                GUIUtility.RotateAroundPivot(ang, c0);
                Rect0(new Rect(c0.x + r0, c0.y - 1.5f, len, 3f), new Color(1f, .95f, .9f, .22f * (1f - ph) * (i == 3 ? 1f : .6f)));
                GUI.matrix = mc;
            }
        }

        // bandes cinéma
        float bars = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)) * 118f;
        Rect0(new Rect(-10, -10, W + 20, bars + 10), Color.black);
        Rect0(new Rect(-10, 1080 - bars, W + 20, bars + 10), Color.black);

        // coupes : noir rapide
        float noir = Mathf.Max(1f - Mathf.Clamp01(lt / 0.2f), Mathf.Clamp01((lt - (d - 0.14f)) / 0.14f));
        if (i == 0) noir = Mathf.Max(noir, 1f - Mathf.Clamp01(t / 1.0f));
        if (i == Durees.Length - 1) noir = 1f - Mathf.Clamp01(lt / 0.2f);
        if (noir > 0f) Rect0(new Rect(-10, -10, W + 20, 1100), new Color(0, 0, 0, noir));

        // horloge : de minuit vers l'aube, de plus en plus vite
        float h = Mathf.Pow(Mathf.Clamp01(t / Total), 1.6f) * 359f;
        int hh = Mathf.FloorToInt(h / 60f), mm = Mathf.FloorToInt(h % 60f);
        float tic = Mathf.Repeat(t, 1f) < 0.12f ? 1.08f : 1f;
        var cr = new Rect(70, bars + 26, 250, 66);
        var mk = GUI.matrix; GUIUtility.ScaleAroundPivot(new Vector2(tic, tic), cr.center);
        Color hc = hh >= 4 ? Red : Gold;
        GUI.DrawTexture(cr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(Ink.r, Ink.g, Ink.b, .78f), 0, 22);
        GUI.DrawTexture(cr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, hc, 3, 22);
        GUI.Label(new Rect(cr.x + 22, cr.y, 60, cr.height), "◷", St(null, 32, hc, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(cr.x + 68, cr.y + 2, 170, cr.height), hh.ToString("00") + ":" + mm.ToString("00"), St(fBungee, 38, Cream, TextAnchor.MiddleLeft));
        GUI.matrix = mk;
        GUI.Label(new Rect(W - 470, bars + 38, 400, 40), "B1 : PASSER  ▶▶", St(fMono, 18, new Color(1, 1, 1, .7f), TextAnchor.MiddleRight));

        // sous-titres
        bool final = i == Durees.Length - 1;
        float ta = Mathf.Clamp01((lt - 0.2f) / 0.2f) * (final ? 1f : 1f - Mathf.Clamp01((lt - (d - 0.3f)) / 0.2f));
        if (final) ta *= Mathf.Clamp01((u - .45f) / .08f);                                   // « COURS ! » claque avec le bond de Ginger
        if (ta > 0f)
        {
            string titre = Titres[i];
            int n = final ? titre.Length : Mathf.Clamp(Mathf.FloorToInt((lt - 0.2f) * 45f), 0, titre.Length);
            float pop = final ? Mathf.Lerp(2.2f, 1f, Mathf.Clamp01((u - .45f) / .12f)) : 1f + 0.08f * Mathf.Max(0f, 1f - (lt - 0.2f) * 4f);
            var tr = final ? new Rect(0, 360, W, 220) : new Rect(0, 1080 - bars - 186, W, 90);
            if (i >= 2) { tr.x += (Mathf.PerlinNoise(t * 25f, 2f) - .5f) * 10f; tr.y += (Mathf.PerlinNoise(7f, t * 25f) - .5f) * 8f; }
            var m1 = GUI.matrix; GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), tr.center);
            GUI.color = new Color(1, 1, 1, ta);
            Color tc = i == 0 ? Cream : Red;
            Outline(tr, titre.Substring(0, n), St(fBungee, final ? 160 : 62, tc, TextAnchor.MiddleCenter), tc, Ink, final ? 9f : 5f);
            GUI.matrix = m1;
            float sa = Mathf.Clamp01((lt - 0.8f) / 0.35f) * ta;
            if (!string.IsNullOrEmpty(Sous[i]) && sa > 0f)
            {
                GUI.color = new Color(1, 1, 1, sa);
                GUI.Label(new Rect(0, 1080 - bars - 98, W, 44), Sous[i], St(fArchivo, 30, new Color(.9f, .88f, 1f), TextAnchor.MiddleCenter));
            }
            GUI.color = Color.white;
        }
        // panique de Cosmo : « !! » qui tremble au-dessus de sa tête, gouttes de sueur qui giclent
        if (i >= 2 && cosmoTete.HasValue && Camera.main)
        {
            var sp = Camera.main.WorldToScreenPoint(cosmoTete.Value);
            if (sp.z > 0f)
            {
                Vector2 hp = new Vector2(sp.x / k, (Screen.height - sp.y) / k);
                float j = Mathf.PerlinNoise(t * 30f, 1f) - .5f, sz = i == 4 ? 86f : 58f, pul = 1f + .12f * Mathf.Abs(Mathf.Sin(t * 12f));
                var br = new Rect(hp.x - 60 + j * 10f, hp.y - sz * 1.05f, 120, sz * 1.2f);
                var mb = GUI.matrix; GUIUtility.ScaleAroundPivot(new Vector2(pul, pul), br.center); GUIUtility.RotateAroundPivot(j * 16f, br.center);
                Outline(br, "!!", St(fBungee, Mathf.RoundToInt(sz), Gold, TextAnchor.MiddleCenter), Gold, Ink, 4f);
                GUI.matrix = mb;
                for (int d2 = 0; d2 < 5; d2++)
                {
                    float ph = Mathf.Repeat(t * 1.8f + d2 * .21f, 1f), side = d2 % 2 == 0 ? -1f : 1f;
                    Vector2 g = hp + new Vector2(side * (24f + 90f * ph), -sz * .4f - 70f * ph + 160f * ph * ph);
                    float gs = (i == 4 ? 16f : 11f) * (1f - ph * .5f);
                    GUI.DrawTexture(new Rect(g.x - gs / 2, g.y - gs * .7f, gs, gs * 1.4f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.55f, .85f, 1f, .9f * (1f - ph)), 0, gs / 2);
                }
            }
        }
        GUI.matrix = m0;
    }
}
