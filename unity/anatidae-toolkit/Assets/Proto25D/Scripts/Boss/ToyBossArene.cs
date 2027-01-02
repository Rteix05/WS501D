// Arènes de boss (24/12/2026) : on ne sort pas de la cuisine sans avoir vaincu Ginger, ni du salon sans avoir vaincu Aspiro.
//
// - Un mur invisible (collider) ferme la sortie de la pièce tant que le boss n'est pas K.O. ; une barrière rayée jaune et noir
//   apparaît quand un jouet s'en approche, avec un rappel (« BATS GINGER POUR SORTIR ! »). Un jouet qui y arrive sans avoir
//   réveillé le boss (passé par les étagères) le réveille.
// - Quand le boss tombe K.O. : cinématique de K.O. (ralenti, flash, gros plan, étoiles qui tournent, « K.O. ! »), puis la caméra
//   montre la barrière qui saute (« LA VOIE EST LIBRE ! ») et rend la main.
// - Donne à ToyAudio la musique de boss à jouer (MusiqueBoss).
// Rien n'est posé dans les scènes : l'objet se crée tout seul au lancement. Pas en démo ni en mode OUT!.
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(80)]
public class ToyBossArene : MonoBehaviour
{
    class Arene
    {
        public string nom, conseil; public float x;                 // X (Blender) de la sortie de la pièce
        public GameObject mur; public Transform visuel; public Material mat;
        public float alpha, saute = -1f, proche = -9f; public bool vaincuVu, ouvert;
        public float sol = -2.6f;                                   // sol de la pièce (Unity y) : la maison, ou les égouts (29/12/2026)
    }

    static ToyBossArene inst;
    readonly Arene cuisine = new Arene { nom = "GINGER", x = 43.35f, conseil = "Saute-lui sur la tête, ou glisse-lui dessus par derrière !" };
    readonly Arene salon = new Arene { nom = "ASPIRO", x = 59.40f, conseil = "Saute sur son bouton jaune, ou glisse-lui dans le dos !" };
    // 29/12/2026 : repaire des égouts (chapitre 2) : la barrière garde la cage des jouets tant que le rat motard n'est pas K.O.
    // 01/01/2027 : une arène par rat boss (Rat King, RAZOR, BRUISER et leurs versions affaiblies), X de sortie donné par le boss
    readonly System.Collections.Generic.Dictionary<ToyRatBoss, Arene> rats = new System.Collections.Generic.Dictionary<ToyRatBoss, Arene>();
    ToyBoss ginger; ToyAspirateurBoss aspiro; float cherche;
    static Texture2D rayures, etoile;

    /// Musique de boss voulue (null = pas de boss, "" = silence pendant le K.O.).
    public static string MusiqueBoss { get; private set; }
    public static bool KOEnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("OUT_ArenesBoss").AddComponent<ToyBossArene>();
        DontDestroyOnLoad(inst.gameObject);
    }

    static bool EnPartie()
    {
        if (ToyScreens.InLobby || ToyDemo.Active || ToyScreens.Current != ToyScreens.Screen.Jeu && ToyScreens.Current != ToyScreens.Screen.Pause) return false;
        var party = ToyPartyManager.Instance;
        return !(party && party.mode == ToyPartyManager.Mode.OutVersus);
    }

    void Update()
    {
        if (Time.unscaledTime > cherche || (!ginger && !aspiro && ToyRatBoss.Tous.Count == 0))
        {
            cherche = Time.unscaledTime + 1f;
            if (!ginger) foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat) ginger = b;
            if (!aspiro) aspiro = ToyAspirateurBoss.Inst;
        }
        bool partie = EnPartie();
        Gerer(cuisine, partie && ginger && ginger.combat, ginger ? ginger.Vaincu : false, ginger ? ginger.Reveille : false,
              ginger ? (System.Action)ginger.Reveiller : null, ginger ? ginger.transform : null);
        Gerer(salon, partie && aspiro && aspiro.combat, aspiro ? aspiro.Vaincu : false, aspiro ? aspiro.Reveille : false,
              aspiro ? (System.Action)aspiro.Reveiller : null, aspiro ? (aspiro.modele ? aspiro.modele : aspiro.transform) : null);
        foreach (var rb in ToyRatBoss.Tous)
        {
            if (!rb) continue;
            if (!rats.TryGetValue(rb, out var a))
                rats[rb] = a = new Arene { nom = rb.nomAffiche, x = rb.xSortieArene, sol = rb.transform.position.y, conseil = "Saute-lui sur la tête, ou glisse-lui dans le dos !" };
            if (partie && rb.combat && rb.Reveille && !rb.Vaincu) ToyCineVideo.Precharger(VideoKO(a));
            Gerer(a, partie && rb.combat, rb.Vaincu, rb.Reveille, rb.Reveiller, rb.transform);
        }

        // musique : celle du boss réveillé quand un jouet est dans sa pièce
        string m = null;
        if (KOEnCours) m = "";
        else if (partie)
        {
            if (ginger && ginger.Reveille && !ginger.Vaincu && JoueurEntre(29.0f, 43.6f)) m = "musique_boss_ginger";
            else if (aspiro && aspiro.Reveille && !aspiro.Vaincu && JoueurEntre(43.6f, 59.7f)) m = "musique_boss_aspiro";
            else foreach (var rb in ToyRatBoss.Tous)
                if (rb && rb.Reveille && !rb.Vaincu && JoueurEntre(rb.declencheur - 1f, rb.xSortieArene + 0.5f)) { m = "musique_boss_rat"; break; }
        }
        MusiqueBoss = m;
    }

    /// Vidéo de mise à terre d'un boss des égouts (null : aucune).
    static string VideoKO(Arene a) => a.nom.Contains("RAZOR") ? "cine_ko_razor" : a.nom.Contains("BRUISER") ? "cine_ko_bruiser" : a.nom.Contains("RAT KING") ? "cine_ko_ratking" : null;

    static bool JoueurEntre(float a, float b)
    {
        var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            float bx = -p.transform.position.x; if (bx >= a && bx <= b) return true;
        }
        return false;
    }

    void Gerer(Arene a, bool actif, bool vaincu, bool reveille, System.Action reveiller, Transform boss)
    {
        if (!actif) { if (a.mur) a.mur.SetActive(false); a.vaincuVu = vaincu; return; }
        if (!vaincu) { a.ouvert = false; a.saute = -1f; }
        if (vaincu && !a.vaincuVu) { if (!KOEnCours && boss) StartCoroutine(KO(a, boss)); else a.ouvert = true; }
        a.vaincuVu = vaincu;
        if (!a.mur) Construire(a);

        // le jouet le plus proche de la sortie
        float d = 99f, y = -2.4f; Proto25DPlayer pres = null; var party = ToyPartyManager.Instance;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (party && !party.InPlay(p))) continue;
            float dd = a.x - (-p.transform.position.x);
            if (dd > -0.5f && dd < d) { d = dd; y = p.transform.position.y; pres = p; }
        }
        bool ferme = !a.ouvert;
        a.mur.SetActive(ferme || a.saute >= 0f);
        a.mur.GetComponent<Collider>().enabled = ferme;
        if (ferme && pres && d < 0.35f && !reveille && reveiller != null) reveiller();
        float voulu = ferme ? Mathf.Clamp01(1f - (d - 0.15f) / 1.1f) : 0f;
        if (KOEnCours && ferme) voulu = 1f;                                          // la cinématique la montre
        a.alpha = Mathf.MoveTowards(a.alpha, voulu, Time.unscaledDeltaTime * 3f);
        if (pres && ferme && d < 0.3f) { a.proche = Time.unscaledTime; }

        // barrière visible : bande face à la caméra, rayures qui défilent ; elle saute à la fin du K.O.
        float s = 1f, al = a.alpha;
        if (a.saute >= 0f)
        {
            float u = Time.unscaledTime - a.saute; s = 1f + u * 2.5f; al = Mathf.Clamp01(1f - u / 0.45f);
            if (u > 0.5f) { a.saute = -1f; a.mur.SetActive(false); }
        }
        a.visuel.localScale = new Vector3(0.40f * s, 2.6f, 1f);
        a.visuel.position = new Vector3(-a.x, pres && d < 1.5f ? Mathf.Max(a.sol + 1.3f, y + 0.4f) : a.sol + 1.3f, -2.15f + 0.12f);   // du sol à 2,6 m, ou à hauteur du jouet qui arrive
        float pulse = KOEnCours ? 1f : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f);
        a.mat.color = new Color(1f, 1f, 1f, al * pulse);
        a.mat.mainTextureOffset = new Vector2(0f, -Time.unscaledTime * 0.8f);
        a.visuel.gameObject.SetActive(al > 0.01f);
    }

    void Construire(Arene a)
    {
        a.mur = new GameObject("MurBoss_" + a.nom);
        a.mur.transform.SetParent(transform, false);
        a.mur.transform.position = new Vector3(-a.x, a.sol + 3.05f, -2.15f);
        var bc = a.mur.AddComponent<BoxCollider>(); bc.size = new Vector3(0.12f, 6.2f, 1.1f);     // du sol (−2,6) au-dessus du plafond
        if (!rayures) rayures = FaireRayures();
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "Barriere"; q.transform.SetParent(a.mur.transform, false);
        a.mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = rayures, mainTextureScale = new Vector2(1f, 6.5f) };
        q.GetComponent<MeshRenderer>().sharedMaterial = a.mat;
        q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        a.visuel = q.transform;
    }

    static Texture2D FaireRayures()
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var c = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            bool jaune = ((x + y) / 16) % 2 == 0;                                         // rayures en biais jaune et noir
            bool bord = x < 5 || x > n - 6;                                                // montants blancs lumineux
            c[y * n + x] = bord ? new Color32(255, 250, 225, 255) : jaune ? new Color32(255, 200, 30, 235) : new Color32(30, 22, 34, 225);
        }
        t.SetPixels32(c); t.Apply(); return t;
    }

    // ------------------------------------------------------------------ cinématique de K.O.
    Arene koArene; Transform koBoss; float koT, flash, barres, titre, libre; Vector3 tete;
    IEnumerator KO(Arene a, Transform boss)
    {
        KOEnCours = true; koArene = a; koBoss = boss; koT = 0f;
        ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true;
        bool rat_ = a != cuisine && a != salon, chat = a == cuisine || rat_;                         // le rat : filmé comme Ginger (gros plan qui tourne)
        ToyAudio.Sfx("ko_impact", 1f, 1f, 0f);
        if (!rat_) ToyAudio.Sfx(a == cuisine ? "chat_ko" : "aspiro_panne", 1f, 1f, 0f);
        Vector3 R = Vector3.left, D = Vector3.forward * -1f;
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) { R = Proto25DPlayer.All[0].right; D = Proto25DPlayer.All[0].depth; }
        Vector3 cam = Vector3.zero; bool init = false; bool fanfare = false, sautee = false, tombe = false;
        const float total = 6.4f; bool video = false; string nomVideo = rat_ ? VideoKO(a) : null;
        flash = 1f;
        // Aspiro sous un meuble (canapé, meuble TV) : le coup l'éjecte vers l'endroit dégagé le plus proche, pour qu'on le voie
        Transform corps = chat ? null : (aspiro ? aspiro.transform : null);
        Vector3 depart = corps ? corps.position : Vector3.zero, arrivee = depart; float cote = 1f;
        if (corps)
        {
            float x0 = Vector3.Dot(depart, R), xl = PlaceLibre(depart, R);
            arrivee = depart + R * (xl - x0); cote = Mathf.Abs(xl - x0) > 0.01f ? Mathf.Sign(xl - x0) : (x0 < 49.75f ? 1f : -1f);
        }
        while (koT < total)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); koT += dt;          // un à-coup (chargement, WebGL) ne saute pas d'étape
            if (ToyScreens.Current != ToyScreens.Screen.Jeu && ToyScreens.Current != ToyScreens.Screen.Pause) break;   // game over, retour menu
            if (ToyChapitre2.Present && ToyChapitre2.Instance.epilogueVu) break;      // la partie est finie : l'écran de fin a pris la main
            if (ToyCineVideo.EnCours) { koT -= dt; Time.timeScale = 1f; yield return null; continue; }
            if (nomVideo != null && !video && koT > 1.2f)
            {   // le coup au ralenti et « K.O. ! », puis la vidéo de mise à terre ; vidéo absente : la séquence du jeu continue
                video = true; Time.timeScale = 1f; bool roi = nomVideo == "cine_ko_ratking";
                ToyCineVideo.Jouer(nomVideo, () =>
                {
                    if (!ToyCineVideo.DerniereMontree) { Reprendre(); return; }
                    flash = 0f;
                    if (roi) ToyCineVideo.Jouer("cine10", () => { if (ToyCineVideo.DerniereMontree) ToyChapitre2.FinirParVideo(); else { koT = 3.7f; Reprendre(); } }, !ToyCineVideo.DernierePassee);   // sans fondu, sauf si on a passé la première
                    else { koT = 3.7f; Reprendre(); }                                 // la caméra glisse vers la sortie, la barrière saute
                });
                if (ToyCineVideo.EnCours) { yield return null; continue; }
            }
            if (ToyScreens.Current == ToyScreens.Screen.Pause) { koT -= dt; yield return null; continue; }
            // ralenti au moment du coup, puis vitesse normale
            Time.timeScale = koT < 0.9f ? Mathf.Lerp(0.15f, 0.6f, koT / 0.9f) : 1f;
            flash = Mathf.Max(0f, flash - dt * 2.2f);

            if (corps) { float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(koT / 0.7f), 3f); corps.position = Vector3.Lerp(depart, arrivee, e); }
            Bounds bo = Encadrer(boss);
            float taille = Mathf.Clamp(bo.extents.magnitude, 0.08f, 0.5f);
            tete = bo.center + Vector3.up * bo.extents.y * 0.95f;
            Vector3 focus, pos; float fov;
            if (koT < 3.7f)
            {   // gros plan qui tourne lentement autour du boss, puis recule
                float u = koT / 3.7f, ang = Mathf.Lerp(-28f, 22f, Mathf.SmoothStep(0f, 1f, u));
                float dist = taille * Mathf.Lerp(2.6f, 4.2f, Mathf.SmoothStep(0f, 1f, u));
                focus = bo.center + Vector3.up * taille * 0.15f;
                Vector3 dir = Quaternion.AngleAxis(ang, Vector3.up) * (-D);
                if (!chat)
                {   // Aspiro est souvent sous un meuble : on le filme de côté, au ras du sol, le long du couloir de jeu (toujours dégagé)
                    dir = (Quaternion.AngleAxis(ang * 0.5f, Vector3.up) * (R * cote * 0.85f - D * 0.5f)).normalized;
                    dist = Mathf.Lerp(0.75f, 1.05f, Mathf.SmoothStep(0f, 1f, u));
                }
                pos = focus + dir * dist + Vector3.up * taille * (chat ? Mathf.Lerp(0.2f, 0.7f, u) : Mathf.Lerp(0.05f, 0.25f, u));   // Aspiro : caméra au ras du sol (il est sous les meubles)
                float sh = Mathf.Max(0f, 1f - koT / 0.8f) * taille * 0.08f;
                pos += new Vector3(Mathf.Sin(koT * 71f), Mathf.Sin(koT * 53f), 0f) * sh;
                fov = Mathf.Lerp(30f, 38f, u);
            }
            else
            {   // la caméra glisse vers la sortie : la barrière saute
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((koT - 3.7f) / 0.9f));
                float y = a.sol + 0.15f; foreach (var p in Proto25DPlayer.All) if (p) { y = p.transform.position.y; break; }
                Vector3 sortie = new Vector3(-a.x, Mathf.Min(y, a.sol + 1.0f) + 0.15f, -2.15f);
                focus = Vector3.Lerp(bo.center, sortie, u);
                pos = focus - D * Mathf.Lerp(taille * 4.2f, 1.5f, u) + Vector3.up * 0.25f - R * 0.25f * u;
                fov = 40f;
                if (koT > 4.7f && !sautee) { sautee = true; a.ouvert = true; a.saute = Time.unscaledTime; ToyAudio.Sfx("barriere", 1f, 1f, 0f); ToyCameraManager.Shake(sortie, 0.006f); }
            }
            if (a == cuisine && ginger)
            {   // Ginger s'effondre sur le flanc, avec un petit rebond
                float c = Mathf.Clamp01((koT - 1.1f) / 0.35f);
                ginger.KoBascule = c < 1f ? c * c : 1f + Mathf.Sin(Mathf.Clamp01((koT - 1.45f) / 0.3f) * Mathf.PI) * 0.08f;
                if (koT > 1.45f && !tombe) { tombe = true; ToyAudio.Sfx("coup_boss", 0.6f, 0.8f, 0f); }
            }
            if (koT > 1.0f && !fanfare) { fanfare = true; ToyAudio.Sfx("boss_vaincu", 0.95f, 1f, 0f); }
            cam = init ? Vector3.Lerp(cam, pos, 1f - Mathf.Exp(-dt * 7f)) : pos; init = true;
            ToyCameraBlender34.CinePos = cam;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus - cam, Vector3.up);
            ToyCameraBlender34.CineFov = fov;
            ToyCameraBlender34.CineWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(koT / 0.25f) * Mathf.Clamp01((total - koT) / 0.6f));
            barres = Mathf.Clamp01(koT / 0.3f) * Mathf.Clamp01((total - koT) / 0.4f);
            titre = Mathf.Clamp01((koT - 0.5f) / 0.25f) * Mathf.Clamp01((3.9f - koT) / 0.3f);
            libre = Mathf.Clamp01((koT - 4.8f) / 0.25f) * Mathf.Clamp01((total - 0.3f - koT) / 0.3f);
            yield return null;
        }
        Time.timeScale = ToyScreens.Current == ToyScreens.Screen.Pause ? 0f : 1f;
        a.ouvert = true;
        ToyCameraBlender34.CineWeight = 0f;
        ToyBoss.CinematicPlaying = false; Proto25DPlayer.Frozen = false;
        KOEnCours = false; koArene = null; barres = titre = libre = flash = 0f;
    }

    static void Reprendre() { ToyBoss.CinematicPlaying = true; Proto25DPlayer.Frozen = true; }   // le lecteur vidéo vient de rendre la main

    void OnDisable()
    {
        if (!KOEnCours) return;
        Time.timeScale = 1f; ToyCameraBlender34.CineWeight = 0f; ToyBoss.CinematicPlaying = false; Proto25DPlayer.Frozen = false; KOEnCours = false;
    }

    /// X (le long du couloir) le plus proche où rien ne surplombe le sol de moins de 30 cm.
    static float PlaceLibre(Vector3 p, Vector3 R)
    {
        float x0 = Vector3.Dot(p, R);
        for (int k = 0; k <= 40; k++)
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float x = x0 + sgn * k * 0.05f; Vector3 q = p + R * (x - x0) + Vector3.up * 0.02f;
                bool libre = true;
                foreach (var dz in new[] { -0.1f, 0f, 0.1f })
                    foreach (var h in Physics.RaycastAll(q + Vector3.forward * dz, Vector3.up, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                        if (!h.collider.GetComponentInParent<ToyAspirateurBoss>() && !h.collider.GetComponentInParent<Proto25DPlayer>() && !h.collider.name.StartsWith("MurBoss")) libre = false;
                if (libre) return k == 0 ? x : x + sgn * 0.12f;      // un peu plus loin : il fait 35 cm de large
                if (k == 0) break;
            }
        return x0;
    }

    static Bounds Encadrer(Transform t)
    {
        bool any = false; var b = new Bounds(t.position, Vector3.one * 0.1f);
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    // ------------------------------------------------------------------ affichage
    GUIStyle gros, moyen, petit;
    void OnGUI()
    {
        if (ToyCineVideo.EnCours) return;                                            // « K.O. ! » et bandes noires : pas par-dessus la vidéo
        float W = Screen.width, H = Screen.height;
        if (gros == null)
        {
            gros = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Resources.Load<Font>("UI/Polices/Bungee"), clipping = TextClipping.Overflow };
            moyen = new GUIStyle(gros); petit = new GUIStyle(gros) { font = Resources.Load<Font>("UI/Polices/Archivo-Bold") };
        }
        var old = GUI.color;
        // rappel devant la barrière
        foreach (var a in new[] { cuisine, salon })
        {
            if (KOEnCours || a.ouvert || Time.unscaledTime - a.proche > 0.6f || ToyBoss.CinematicPlaying) continue;
            float k = Mathf.Clamp01(1f - (Time.unscaledTime - a.proche) / 0.6f);
            moyen.fontSize = Mathf.RoundToInt(H * 0.05f); petit.fontSize = Mathf.RoundToInt(H * 0.028f);
            float wob = Mathf.Sin(Time.unscaledTime * 9f) * H * 0.004f;
            Rect r = new Rect(0, H * 0.30f + wob, W, H * 0.08f), r2 = new Rect(0, H * 0.375f, W, H * 0.05f);   // sous la barre de vie du boss
            string txt = "BATS " + a.nom + " POUR SORTIR !";
            GUI.color = new Color(0, 0, 0, 0.75f * k); GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), txt, moyen);
            GUI.color = new Color(1f, 0.82f, 0.2f, k); GUI.Label(r, txt, moyen);
            GUI.color = new Color(0, 0, 0, 0.7f * k); GUI.Label(new Rect(r2.x + 2, r2.y + 2, r2.width, r2.height), a.conseil, petit);
            GUI.color = new Color(1, 1, 1, k); GUI.Label(r2, a.conseil, petit);
        }
        if (!KOEnCours) { GUI.color = old; return; }

        float bh = H * 0.11f * barres;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, W, bh), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H - bh, W, bh), Texture2D.whiteTexture);
        if (flash > 0f) { GUI.color = new Color(1f, 1f, 1f, flash * 0.85f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); }

        // étoiles qui tournent autour de la tête du boss
        var cam = Camera.main;
        if (cam && koT > 0.4f && koT < 4.2f)
        {
            if (!etoile) etoile = FaireEtoile();
            Vector3 sp = cam.WorldToScreenPoint(tete);
            if (sp.z > 0f)
            {
                float rx = H * 0.13f, ry = H * 0.04f, sz = H * 0.07f, a0 = Time.unscaledTime * 4f;
                float kk = Mathf.Clamp01((koT - 0.4f) / 0.3f) * Mathf.Clamp01((4.2f - koT) / 0.3f);
                for (int i = 0; i < 5; i++)
                {
                    float an = a0 + i * Mathf.PI * 2f / 5f, depth = Mathf.Sin(an);
                    float x = sp.x + Mathf.Cos(an) * rx, y = H - sp.y - H * 0.04f + depth * ry;
                    float s = sz * (0.75f + 0.25f * depth);
                    GUI.color = new Color(1f, 0.85f + 0.15f * depth, 0.25f, kk * (0.7f + 0.3f * depth));
                    var m = GUI.matrix; GUIUtility.RotateAroundPivot(an * 60f, new Vector2(x, y));
                    GUI.DrawTexture(new Rect(x - s / 2, y - s / 2, s, s), etoile);
                    GUI.matrix = m;
                }
            }
        }
        if (titre > 0f)
        {
            float tampon = 1f + (1f - Mathf.Clamp01((koT - 0.5f) / 0.18f)) * 1.4f;            // « K.O. ! » arrive comme un tampon
            gros.fontSize = Mathf.RoundToInt(H * 0.16f * tampon); petit.fontSize = Mathf.RoundToInt(H * 0.04f);
            Rect r = new Rect(0, H * 0.115f, W, H * 0.2f), r2 = new Rect(0, H * 0.78f, W, H * 0.07f);
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(-6f, new Vector2(W / 2, H * 0.215f));
            GUI.color = new Color(0, 0, 0, 0.75f * titre); GUI.Label(new Rect(r.x + 6, r.y + 6, r.width, r.height), "K.O. !", gros);
            GUI.color = new Color(1f, 0.3f, 0.25f, titre); GUI.Label(r, "K.O. !", gros);
            GUI.matrix = m;
            string sous = koArene == cuisine ? "GINGER EST VAINCU !" : koArene != salon ? koArene.nom + " EST AU TAPIS !" : "ASPIRO EST HORS SERVICE !";
            GUI.color = new Color(0, 0, 0, 0.7f * titre); GUI.Label(new Rect(r2.x + 3, r2.y + 3, r2.width, r2.height), sous, petit);
            GUI.color = new Color(1f, 0.82f, 0.2f, titre); GUI.Label(r2, sous, petit);
        }
        if (libre > 0f)
        {
            moyen.fontSize = Mathf.RoundToInt(H * 0.075f);
            float slide = (1f - libre) * W * 0.05f;
            string voie = koArene != null && koArene.nom == "RAT KING" ? "LIBÈRE HULO ! >>" : "LA VOIE EST LIBRE ! >>";
            Rect r = new Rect(slide, H * 0.62f, W, H * 0.12f);
            GUI.color = new Color(0, 0, 0, 0.7f * libre); GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), voie, moyen);
            GUI.color = new Color(0.55f, 1f, 0.6f, libre); GUI.Label(r, voie, moyen);
        }
        GUI.color = old;
    }

    static Texture2D FaireEtoile()
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var c = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x - n / 2f + .5f) / (n / 2f), dy = (y - n / 2f + .5f) / (n / 2f);
            float r = Mathf.Sqrt(dx * dx + dy * dy), an = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
            float k = Mathf.Abs(Mathf.Repeat(an * 5f / (2f * Mathf.PI), 1f) - .5f) * 2f;      // 0 aux pointes, 1 aux creux
            float lim = Mathf.Lerp(0.95f, 0.42f, k);
            float a = Mathf.Clamp01((lim - r) * 18f);
            float ombre = Mathf.Clamp01((lim + .08f - r) * 18f);
            byte v = (byte)(r < lim - .12f ? 255 : 200);
            c[y * n + x] = a > 0f ? new Color32(255, 255, v, (byte)(a * 255)) : new Color32(60, 30, 0, (byte)(ombre * 200));
        }
        t.SetPixels32(c); t.Apply(); return t;
    }
}
