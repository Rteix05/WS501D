/*
 ToyScreens — PODIUM DE VICTOIRE (25/12/2026).

 Quand les jouets sortent de la maison (écran de fin gagné), un podium à trois marches se construit là où ils sont
 arrivés : marche 1 au centre (or), 2 à gauche (argent), 3 à droite (bronze). Les jouets y montent dans l'ordre
 d'arrivée et dansent (emote « Gangnam ») ; les places restantes reviennent aux boss vaincus, en petit et boudeurs :
 Ginger fait sa toilette, Aspiro est posé de travers, yeux éteints. Confettis, projecteurs, caméra qui tourne doucement.
 Le podium reste en fond pendant le nom et le top 10, puis tout disparaît au rechargement de la scène.

 26/12 : pendant le podium, les clés pas ramassées et les flaques proches sont cachées (elles flottaient devant les
 marches ou faisaient une tache sombre devant la caméra). Bilan des clés
 (DrawRecapCles) sur l'écran de fin, avec ou sans podium : pièce par pièce, clés ramassées et oubliées, + 250 par clé.
*/
using System.Collections.Generic;
using UnityEngine;

public partial class ToyScreens
{
    [Header("Podium de victoire (25/12/2026)")]
    [Tooltip("Écart entre les marches (m)")] public float podiumEcart = .21f;
    [Tooltip("Hauteur des marches 1, 2, 3 (m)")] public Vector3 podiumHauteurs = new Vector3(.13f, .09f, .06f);
    [Tooltip("Recul de la caméra (m)")] public float podiumRecul = 1.05f;

    class Place { public string nom; public Color col; public Proto25DPlayer joueur; public GameObject boss; public bool estBoss; public Quaternion modeleRot = Quaternion.identity; }
    GameObject podium; ParticleSystem confettis;
    readonly Place[] places = new Place[3];
    Vector3 podiumCentre, podR = Vector3.left, podD = Vector3.back; float podiumT;
    bool podiumCam;
    readonly List<GameObject> clesCachees = new List<GameObject>();
    readonly List<Renderer> decorCache = new List<Renderer>();
    static readonly string[] SallesCles = { "LA CHAMBRE", "LE COULOIR", "LE COULOIR D'EN BAS", "LA CUISINE", "LE SALON", "LE JARDIN",
        "LA RUE", "LE COLLECTEUR", "LA STATION DE POMPAGE", "LA DÉCHARGE", "LA GRANDE CITERNE", "LE TERRITOIRE DU RAT KING" };   // = ToyHud.RoomName (pièces à clés)
    static readonly string[] SallesCourt = { "CHAMBRE", "COULOIR", "EN BAS", "CUISINE", "SALON", "JARDIN", "RUE", "COLLECTEUR", "POMPES", "DÉCHARGE", "CITERNE", "TERRITOIRE" };

    bool PodiumVisible => podium && won && Current == Screen.Fin;
    bool PodiumVoulu => started && won && (Current == Screen.Fin || Current == Screen.Nom || Current == Screen.Scores);

    void Podium()
    {
        ToyIconeCle.Preparer();                                              // icône du bilan des clés (hors OnGUI)
        if (!PodiumVoulu) { if (podium) FermerPodium(); return; }
        if (!podium) OuvrirPodium();
        if (!podium) return;
        podiumT += Time.unscaledDeltaTime;

        // les jouets restent sur leur marche et dansent, tournés vers la caméra
        for (int i = 0; i < 3; i++)
        {
            var pl = places[i]; if (pl == null) continue;
            Vector3 top = Marche(i) + Vector3.up * Hauteur(i);
            if (pl.joueur)
            {
                var p = pl.joueur;
                if ((p.transform.position - top).sqrMagnitude > 1e-6f) p.TeleportTo(top, false);
                p.lobbyYaw = 100f + 10f * Mathf.Sin(Time.unscaledTime * 1.3f + i);
                p.celebre = true;
            }
            else if (pl.boss)
            {
                float sx = i == 1 ? -1f : 1f;
                pl.boss.transform.position = top;
                if (pl.nom == "ASPIRO") pl.boss.transform.rotation = Quaternion.AngleAxis(9f + 2f * Mathf.Sin(Time.unscaledTime * 2f), podD) * Quaternion.LookRotation(-podD - podR * .45f * sx, Vector3.up) * pl.modeleRot;   // de travers, il boude
                else pl.boss.transform.rotation = Quaternion.LookRotation(-podD + podR * .35f * sx, Vector3.up) * Quaternion.Euler(0, catYaw, 0);
            }
        }

        // caméra : face au podium, elle tourne doucement autour
        float a = Mathf.Sin(podiumT * .35f) * 10f, intro = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(podiumT / 1.6f));
        Vector3 focus = podiumCentre + Vector3.up * (.19f - .02f * intro);
        Vector3 off = Quaternion.AngleAxis(a, Vector3.up) * (-podD * Mathf.Lerp(podiumRecul * .6f, podiumRecul, intro) + Vector3.up * Mathf.Lerp(.05f, .16f, intro));
        Vector3 pos = focus + off;
        ToyCameraBlender34.CinePos = pos; ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus - pos, Vector3.up);
        ToyCameraBlender34.CineFov = 36f; ToyCameraBlender34.CineWeight = 1f; podiumCam = true;
    }

    Vector3 Marche(int i) => podiumCentre + podR * (i == 0 ? 0f : i == 1 ? -podiumEcart : podiumEcart);
    float Hauteur(int i) => i == 0 ? podiumHauteurs.x : i == 1 ? podiumHauteurs.y : podiumHauteurs.z;

    void OuvrirPodium()
    {
        var joueurs = new List<Proto25DPlayer>();
        foreach (var p in Proto25DPlayer.All) if (p) joueurs.Add(p);
        if (joueurs.Count == 0) return;
        podR = joueurs[0].right; podD = joueurs[0].depth;
        joueurs.Sort((x, y) => Vector3.Dot(y.transform.position, podR).CompareTo(Vector3.Dot(x.transform.position, podR)));   // premier arrivé = 1re marche

        // sol sous le premier arrivé : le podium se pose là, dans le couloir de jeu
        Vector3 lead = joueurs[0].transform.position, sol = lead;
        if (Physics.Raycast(lead + Vector3.up * .4f, Vector3.down, out var h, 3f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore)) sol = h.point;
        podiumCentre = sol; podiumT = 0f;

        // qui monte où : les jouets dans l'ordre d'arrivée, puis les boss vaincus
        for (int i = 0; i < 3; i++) places[i] = null;
        int n = 0;
        foreach (var p in joueurs)
        {
            if (n >= 3) break;
            var rb = p.GetComponent<Rigidbody>(); if (rb) { if (!rb.isKinematic) rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
            places[n++] = new Place { joueur = p, nom = "J" + (p.playerIndex + 1) + " · " + Skin(p).Nom.ToUpperInvariant(), col = PlayerCol[Mathf.Clamp(p.playerIndex, 0, 3)] };
        }
        ToyBoss ginger = null; foreach (var b in ToyBoss.All) if (b && b.kind == ToyBoss.Kind.Chat && b.anim) ginger = b;
        var asp = ToyAspirateurBoss.Inst;
        if (n < 3 && ginger && ginger.Vaincu) places[n++] = new Place { estBoss = true, nom = "GINGER", col = Lilac, boss = CloneGinger(ginger) };
        if (n < 3 && asp && asp.Vaincu && asp.modele) places[n++] = new Place { estBoss = true, nom = "ASPIRO", col = Lilac, boss = CloneAspiro(asp), modeleRot = asp.pivot ? Quaternion.Inverse(asp.pivot.rotation) * asp.modele.rotation : Quaternion.identity };

        // le podium : trois marches sombres, bandeau or / argent / bronze, liseré lumineux
        podium = new GameObject("Podium_Victoire");
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        Material M(Color c, float metal, float smooth, float glow)
        {
            var m = new Material(sh); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (glow > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * glow); }
            return m;
        }
        var corps = M(C("#2a2346"), .3f, .7f, 0f);
        Color[] metal = { C("#ffc83a"), C("#d9dcef"), C("#e08a4a") };
        Quaternion rot = Quaternion.LookRotation(podD, Vector3.up);
        for (int i = 0; i < 3; i++)
        {
            float hh = Hauteur(i), w = podiumEcart - .006f, d = .17f;
            Cube("Marche_" + (i + 1), Marche(i) + Vector3.up * (hh - .012f) * .5f, rot, new Vector3(w, hh - .012f, d), corps);
            Cube("Bandeau_" + (i + 1), Marche(i) + Vector3.up * (hh - .006f), rot, new Vector3(w + .004f, .012f, d + .004f), M(metal[i], .85f, .85f, .25f));
            Cube("Lisere_" + (i + 1), Marche(i) + Vector3.up * .004f - podD * (d * .5f + .001f), rot, new Vector3(w, .006f, .003f), M(metal[i], 0f, .9f, 1.6f));
        }
        Cube("Tapis", podiumCentre + Vector3.up * .0015f, rot, new Vector3(podiumEcart * 3f + .12f, .003f, .32f), M(C("#8e1446"), 0f, .25f, 0f));

        // projecteurs : deux spots chauds de face, un contre-jour lilas
        Spot(podiumCentre - podD * .9f + Vector3.up * .9f - podR * .5f, new Color(1f, .9f, .75f), 1.1f);
        Spot(podiumCentre - podD * .9f + Vector3.up * .9f + podR * .5f, new Color(1f, .85f, .7f), 1.1f);
        var back = new GameObject("Contre_Jour").AddComponent<Light>(); back.transform.SetParent(podium.transform, false);
        back.transform.position = podiumCentre + podD * .35f + Vector3.up * .45f; back.type = LightType.Point; back.color = new Color(.75f, .6f, 1f); back.range = 1.2f; back.intensity = .7f; back.shadows = LightShadows.None;

        confettis = Confettis(podiumCentre + Vector3.up * .75f);
        Proto25DPlayer.Frozen = true;

        // les clés oubliées du jardin flotteraient devant les marches : on les cache le temps du podium
        clesCachees.Clear();
        foreach (var k in ToyKey.Tous) if (k && !k.Prise && k.gameObject.activeSelf) { k.gameObject.SetActive(false); clesCachees.Add(k.gameObject); }
        // flaques du jardin devant la caméra : vues de près, elles font une grosse tache sombre en bas de l'écran
        decorCache.Clear();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.enabled && r.name.StartsWith("JD_Flaque") && r.bounds.SqrDistance(podiumCentre) < 1.5f * 1.5f) { r.enabled = false; decorCache.Add(r); }
        CacherRats();
    }

    /// Chapitre 2 : les rats (et le Rat King K.O.) trop près des marches sont cachés le temps du podium.
    void CacherRats()
    {
        void C(Transform o) { if (o && (o.position - podiumCentre).sqrMagnitude < 1.3f * 1.3f) foreach (var r in o.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; decorCache.Add(r); } }
        foreach (var q in Object.FindObjectsByType<ToyRatSoldat>(FindObjectsSortMode.None)) C(q.transform);
        foreach (var q in ToyRatBoss.Tous) if (q) C(q.transform);
    }

    void FermerPodium()
    {
        for (int i = 0; i < 3; i++)
        {
            var pl = places[i]; if (pl == null) continue;
            if (pl.joueur) { pl.joueur.celebre = false; pl.joueur.lobbyYaw = float.NaN; var rb = pl.joueur.GetComponent<Rigidbody>(); if (rb) rb.isKinematic = false; }
            if (pl.boss) Destroy(pl.boss);
            places[i] = null;
        }
        if (podium) Destroy(podium); podium = null; confettis = null;
        foreach (var g in clesCachees) if (g) g.SetActive(true);
        clesCachees.Clear();
        foreach (var r in decorCache) if (r) r.enabled = true;
        decorCache.Clear();
        if (podiumCam) { podiumCam = false; ToyCameraBlender34.CineWeight = 0f; }
    }

    void Cube(string nom, Vector3 pos, Quaternion rot, Vector3 taille, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = nom; Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(podium.transform, false); g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = taille;
        g.GetComponent<Renderer>().sharedMaterial = m;
    }

    void Spot(Vector3 pos, Color c, float intensite)
    {
        var l = new GameObject("Projecteur").AddComponent<Light>(); l.transform.SetParent(podium.transform, false);
        l.transform.position = pos; l.transform.rotation = Quaternion.LookRotation(podiumCentre + Vector3.up * .12f - pos, Vector3.up);
        l.type = LightType.Spot; l.spotAngle = 38f; l.innerSpotAngle = 20f; l.range = 2.4f; l.color = c; l.intensity = intensite; l.shadows = LightShadows.Soft;
    }

    GameObject CloneGinger(ToyBoss g)
    {
        var o = g.anim.gameObject; var c = Instantiate(o); c.name = "Podium_Ginger"; c.SetActive(true);
        c.transform.localScale = o.transform.lossyScale * .5f;
        foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
        var an = c.GetComponent<Animator>(); if (an) { an.applyRootMotion = false; an.speed = 1f; an.CrossFadeInFixedTime("Groom", .1f); }
        return c;
    }

    GameObject CloneAspiro(ToyAspirateurBoss a)
    {
        var c = Instantiate(a.modele.gameObject); c.name = "Podium_Aspiro"; c.SetActive(true);
        c.transform.localScale = a.modele.lossyScale * .5f;
        foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
        foreach (var r in c.GetComponentsInChildren<Renderer>())                                   // yeux éteints : hors service
        {
            var ms = r.materials;
            foreach (var m in ms) if (m && (m.name.Contains("GlowRed") || m.name.Contains("EyeCore") || m.name.Contains("Glow"))) { m.SetColor("_EmissionColor", Color.black); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(.15f, .05f, .05f)); }
            r.materials = ms;
        }
        return c;
    }

    ParticleSystem Confettis(Vector3 pos)
    {
        var go = new GameObject("Confettis"); go.transform.SetParent(podium.transform, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(90, 0, 0));
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = true; m.startLifetime = 3.2f; m.startSpeed = new ParticleSystem.MinMaxCurve(.05f, .35f);
        m.startSize3D = true; m.startSizeX = new ParticleSystem.MinMaxCurve(.010f, .016f); m.startSizeY = new ParticleSystem.MinMaxCurve(.005f, .008f); m.startSizeZ = 1f;
        m.startRotation3D = true; m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        m.gravityModifier = .035f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 900; m.useUnscaledTime = true;
        var g = new Gradient(); g.mode = GradientMode.Fixed;
        g.SetKeys(new[] { new GradientColorKey(C("#ff3d6e"), .2f), new GradientColorKey(C("#ffc83a"), .4f), new GradientColorKey(C("#22d3c5"), .6f), new GradientColorKey(C("#7c5cff"), .8f), new GradientColorKey(C("#fff8ec"), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        var e = ps.emission; e.rateOverTime = 70f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 160) });
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(podiumEcart * 4.5f, .5f, .05f);
        var rol = ps.rotationOverLifetime; rol.enabled = true; rol.separateAxes = true; rol.x = new ParticleSystem.MinMaxCurve(-6f, 6f); rol.y = new ParticleSystem.MinMaxCurve(-6f, 6f); rol.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        var no = ps.noise; no.enabled = true; no.strength = .08f; no.frequency = .8f;
        var rd = go.GetComponent<ParticleSystemRenderer>();
        rd.renderMode = ParticleSystemRenderMode.Mesh; rd.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Cull", 0f); rd.sharedMaterial = mat; rd.alignment = ParticleSystemRenderSpace.Local;
        ps.Play();
        return ps;
    }

    // ------------------------------------------------------------------ écran : titre, étiquettes au-dessus des marches, score
    void DrawFinPodium(float W, float t)
    {
        var cam = Camera.main; float k = UnityEngine.Screen.height / 1080f;
        float a = Mathf.Clamp01((t - shown) * 2f);
        // léger voile en haut et en bas seulement : le podium reste bien visible
        GUI.DrawTexture(new Rect(-10, -10, 4000, 300), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.05f, .03f, .12f, .55f), 0, 0);
        var big = new Rect(W / 2 - 700, 26, 1400, 140);
        var m0 = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(1.6f, 1f, a), big.center);
        bool fin2 = ToyChapitre2.Present;                                   // 31/12/2026 : fin du chapitre 2 = fin de la partie
        OutF(big, fin2 ? "LIBRES !" : "DEHORS !", fBungee, 116, Gold, 7f);
        GUI.matrix = m0;
        if (fin2) StickerF(new Rect(W / 2 - 360, 158, 720, 56), "CHAPITRE 2 TERMINÉ · HULO EST SAUVÉ", 22, Teal, -3f);
        else StickerF(new Rect(W / 2 - 280, 158, 560, 56), "LA MAISON EST DERRIÈRE TOI", 22, Teal, -3f);

        // étiquettes : numéro sur la marche, nom au-dessus de la tête
        if (cam)
        {
            for (int i = 0; i < 3; i++)
            {
                float apparait = Mathf.Clamp01((podiumT - .5f - (2 - i) * .35f) / .3f);   // 3e, puis 2e, puis 1er
                if (apparait <= 0f) continue;
                Vector3 face = Marche(i) + Vector3.up * Hauteur(i) * .45f - podD * .09f;
                Vector2 f = Gui(cam, face, k);
                if (f.x > -500) OutF(new Rect(f.x - 80, f.y - 60, 160, 120), (i + 1).ToString(), fBungee, Mathf.RoundToInt(i == 0 ? 92 : 74), i == 0 ? Gold : i == 1 ? Cream : C("#ffb27a"), 6f);
                var pl = places[i]; if (pl == null) continue;
                Vector2 tete = Gui(cam, Marche(i) + Vector3.up * (Hauteur(i) + (pl.estBoss ? .13f : .19f)), k);
                if (tete.x < -500) continue;
                float hb = pl.estBoss ? 74 : 54;
                var r = new Rect(tete.x - 160, tete.y - hb + 14 - 10 * Mathf.Sin(t * 3f + i), 320, hb);
                var mm = GUI.matrix; Sca(Vector2.one * Mathf.Lerp(.4f, 1f, Ease(apparait)), r.center);
                Box(r, new Color(.08f, .06f, .18f, .9f), 27, pl.col, 4);
                TF(new Rect(r.x, r.y + 2, r.width, 50), pl.nom, fBungee, pl.estBoss ? 22 : 26, pl.estBoss ? Muted : Cream);
                if (pl.estBoss) TF(new Rect(r.x, r.y + 40, r.width, 26), "VAINCU", fMono, 17, Red);
                else if (pl.joueur && pl.joueur.EmoteNom != "")                // emote en cours, à changer (29/12/2026)
                {
                    var p = pl.joueur; bool plusieurs = p.EmoteCount > 1;
                    float pop = 1f + .25f * Mathf.Clamp01(1f - (t - p.EmoteNomT) * 4f);
                    var re = new Rect(r.center.x - 130, r.yMax + 6, 260, 34);
                    var me = GUI.matrix; Sca(Vector2.one * pop, re.center);
                    Box(re, new Color(.05f, .03f, .12f, .8f), 17, pl.col, 2);
                    TF(re, plusieurs ? "<  " + p.EmoteNom + "  >" : p.EmoteNom, fMono, 17, Gold);
                    GUI.matrix = me;
                }
                GUI.matrix = mm;
            }
        }

        // score : carte compacte en bas
        var c = new Rect(W / 2 - 520, 1080 - 205, 1040, 124); Card(c, Gold, 40);
        string[] lab = { "AVANT L'AUBE", "CLÉS", "SORTIE" };
        int secondes = Mathf.RoundToInt(remaining) + (ToyChapitre2.Present ? ToyFinChapitre.SecondesChap1 : 0);   // les 2 chapitres
        string[] val = { $"{secondes} s × 10", $"{keys} × 250", "+ 1 000" };
        for (int i = 0; i < 3; i++)
        {
            TF(new Rect(c.x + 40 + i * 200, c.y + 16, 190, 34), lab[i], fMono, 18, Lilac, TextAnchor.MiddleLeft);
            OutF(new Rect(c.x + 40 + i * 200, c.y + 50, 190, 56), val[i], fBungee, 24, Color.white, 3f, TextAnchor.MiddleLeft);
        }
        int shownScore = Mathf.RoundToInt(score * Mathf.Clamp01((t - shown - .4f) / 1.2f));
        OutF(new Rect(c.x + 640, c.y + 22, 360, 96), shownScore.ToString("N0"), fBungee, 68, Gold, 5f, TextAnchor.MiddleRight);
        TF(new Rect(c.x + 650, c.y + 16, 200, 34), "SCORE", fMono, 18, Gold, TextAnchor.MiddleLeft);
        DrawRecapCles(new Vector2(36, 250), t);
        bool emotes = false; foreach (var pl in places) if (pl != null && pl.joueur && pl.joueur.EmoteCount > 1) emotes = true;
        if (t - shown > 1.5f) Hint(W, emotes ? "B1 : continuer     ·     GAUCHE / DROITE ou B3 : changer d'emote" : "B1 : continuer");
    }

    // ------------------------------------------------------------------ en partie : nom de l'emote au-dessus du jouet (29/12/2026)
    void DrawBullesEmote(float t, float k)
    {
        var cam = Camera.main; if (!cam) return;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || !p.IsEmoting || p.celebre || p.EmoteNom == "") continue;
            float age = t - p.EmoteNomT; if (age > 2.2f) continue;
            Vector2 h = Gui(cam, p.transform.position + Vector3.up * (p.height + .07f), k);
            if (h.x < -500) continue;
            float pop = Ease(Mathf.Clamp01(age * 6f)) * Mathf.Clamp01((2.2f - age) * 4f);
            bool plusieurs = p.EmoteCount > 1;
            var r = new Rect(h.x - 150, h.y - 64 - 12 * Ease(Mathf.Clamp01(age * 3f)), 300, plusieurs ? 62 : 44);
            var m = GUI.matrix; Sca(Vector2.one * Mathf.Max(.01f, pop), new Vector2(r.center.x, r.yMax));
            Box(r, new Color(.08f, .06f, .18f, .9f), 22, p.playerIndex == 1 ? Teal : Gold, 3);
            TF(new Rect(r.x, r.y + 3, r.width, 38), p.EmoteNom, fBungee, 22, Cream);
            if (plusieurs) TF(new Rect(r.x, r.y + 36, r.width, 22), (p.EmoteIndex + 1) + " / " + p.EmoteCount + "  ·  encore = suivante", fMono, 14, Lilac);
            GUI.matrix = m;
        }
    }

    // ------------------------------------------------------------------ bilan des clés : ramassées / oubliées, pièce par pièce
    void DrawRecapCles(Vector2 o, float t)
    {
        int got = 0, total = 0, lignes = 0;
        for (int i = 0; i < SallesCles.Length; i++)
            if (ToyKey.Count.TryGetValue(SallesCles[i], out var kc) && kc.total > 0) { got += kc.got; total += kc.total; lignes++; }
        if (total == 0) return;
        float a = Mathf.Clamp01((t - shown - .3f) * 3f); if (a <= 0f) return;
        float w = 390, lh = 58, h = 112 + lignes * lh + 50;
        var m0 = GUI.matrix; Sca(new Vector2(Mathf.Lerp(.85f, 1f, Ease(a)), Mathf.Lerp(.85f, 1f, Ease(a))), new Vector2(o.x, o.y));
        var r = new Rect(o.x, o.y, w, h); Card(r, got == total ? Teal : Gold, 30);
        OutF(new Rect(r.x + 26, r.y + 14, 200, 50), "CLÉS", fBungee, 34, Gold, 3f, TextAnchor.MiddleLeft);
        OutF(new Rect(r.xMax - 226, r.y + 14, 200, 50), got + " / " + total, fBungee, 32, got == total ? Teal : Color.white, 3f, TextAnchor.MiddleRight);
        TF(new Rect(r.x + 26, r.y + 64, w - 52, 30), "+ 250 points par clé ramassée", fMono, 17, Lilac, TextAnchor.MiddleLeft);
        var tex = ToyIconeCle.Get(); int n = 0;
        for (int i = 0; i < SallesCles.Length; i++)
        {
            if (!ToyKey.Count.TryGetValue(SallesCles[i], out var kc) || kc.total <= 0) continue;
            float ra = Mathf.Clamp01((t - shown - .45f - n * .12f) * 4f);
            var row = new Rect(r.x + 18, r.y + 104 + n * lh, w - 36, lh - 8); n++;
            if (ra <= 0f) continue;
            Box(row, new Color(.05f, .03f, .12f, .55f * ra), (lh - 8) / 2, Color.clear, 0);
            TF(new Rect(row.x + 16, row.y, 120, row.height), SallesCourt[i], fMono, 18, kc.got == kc.total ? Teal : Cream, TextAnchor.MiddleLeft);
            for (int j = 0; j < kc.total; j++)
            {
                bool pris = j < kc.got; float s = 40, cx = row.x + 150 + j * 46, cy = row.center.y;
                if (!pris) Box(new Rect(cx - 17, cy - 17, 34, 34), new Color(.05f, .03f, .12f, .8f * ra), 17, new Color(Dim.r, Dim.g, Dim.b, ra), 2);
                if (tex) { GUI.color = new Color(1, 1, 1, (pris ? 1f : .22f) * ra); GUI.DrawTexture(new Rect(cx - s / 2, cy - s / 2, s, s), tex, ScaleMode.ScaleToFit, true); GUI.color = Color.white; }
                else Box(new Rect(cx - 11, cy - 11, 22, 22), pris ? Gold : new Color(Dim.r, Dim.g, Dim.b, ra), 11, Ink, 2);
            }
            OutF(new Rect(row.xMax - 110, row.y, 96, row.height), kc.got > 0 ? "+" + (kc.got * 250) : "0", fBungee, 20, kc.got > 0 ? Gold : Muted, 2.5f, TextAnchor.MiddleRight);
        }
        int oubli = total - got;
        TF(new Rect(r.x + 26, r.yMax - 50, w - 52, 36), oubli == 0 ? "AUCUNE OUBLIÉE !" : oubli == 1 ? "1 CLÉ OUBLIÉE" : oubli + " CLÉS OUBLIÉES", fMono, 18, oubli == 0 ? Teal : C("#ff8a94"), TextAnchor.MiddleLeft);
        OutF(new Rect(r.xMax - 226, r.yMax - 52, 200, 40), "+" + (got * 250).ToString("N0"), fBungee, 24, Gold, 3f, TextAnchor.MiddleRight);
        GUI.matrix = m0;
    }

    static Vector2 Gui(Camera cam, Vector3 w, float k)
    {
        Vector3 s = cam.WorldToScreenPoint(w);
        if (s.z <= 0f) return new Vector2(-9999, -9999);
        return new Vector2(s.x / k, (UnityEngine.Screen.height - s.y) / k);
    }
}
