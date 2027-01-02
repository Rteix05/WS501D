/*
 Détails d'ambiance (Adam, scène Lumières, 10/12/2026). À côté de ToyAmbiance, sur « Lumieres_Ambiance ».
   • Rais de lumière : un faisceau doux (3 plans croisés, additifs) devant chaque lumière de fenêtre
     (spots dont le nom contient Aube / Fenetre / Lune / Porte) ;
   • Poussières : de petits grains qui flottent lentement dans chaque rai ;
   • Sondes de réflexion : une par pièce (boîte du décor Map_*), calculée au lancement :
     les sols et objets brillants reflètent la pièce au lieu d'un ciel par défaut ;
   • Feu : les lumières du feu (Feu / Braises / Cheminee) vacillent, en Play.
 Tout est créé à la volée (rien n'est enregistré dans les scènes), aussi en aperçu dans l'éditeur sauf le feu.
*/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(ToyAmbiance))]
public class ToyAmbianceDetails : MonoBehaviour
{
    public Shader shaderRai;

    [Header("Rais de lumière")]
    public bool rais = true;
    [Range(0f, 0.8f)] public float raisForce = 0.32f;
    public float raisLongueurMax = 3.2f;
    public float raisLargeur = 0.6f;
    [Tooltip("Mots du nom des lumières qui donnent un rai")] public string[] raisSources = { "Aube", "Fenetre", "Lune", "Porte" };

    [Header("Poussières dans la lumière")]
    public bool poussieres = true;
    public float poussieresParRai = 14f;
    [Range(0f, 1f)] public float poussieresForce = 0.8f;

    [Header("Reflets")]
    public bool sondes = true;
    [Range(16, 256)] public int sondesResolution = 64;   // 64 suffit pour des reflets doux ; moins d'à-coup au lancement
    [Range(0f, 1.5f)] public float sondesIntensite = 0.85f;

    [Header("Ciel du dehors (derrière les fenêtres)")]
    [Tooltip("Les plans « Dehors_Ciel » sont arrivés de Blender en blanc pur (dégradé non exporté) : on leur rend un ciel d'aube")]
    public bool cielAube = true;
    [Range(0f, 2f)] public float cielLumiere = 0.62f;
    public Color cielHorizon = new Color(1f, 0.55f, 0.22f), cielMilieu = new Color(0.95f, 0.38f, 0.46f), cielHaut = new Color(0.16f, 0.2f, 0.52f);

    [Tooltip("Les matériaux de verre sont arrivés en « opaque » (leur transparence était ignorée : vitres blanches). On les rend transparents (copie, sans toucher aux fichiers)")]
    public bool vitresTransparentes = true;

    [Header("Feu")]
    public bool feu = true;
    [Range(0f, 0.6f)] public float feuVacillement = 0.22f;
    [Tooltip("Flammes en particules sur les bûches (les flammes de Blender ne sont pas exportées)")] public bool flammes = true;
    [Range(0.2f, 3f)] public float flammesTaille = 2f;
    [Range(0f, 2.5f)] public float flammesForce = 0.95f;

    readonly List<GameObject> crees = new List<GameObject>();
    readonly List<(Light l, float i, float seed)> feux = new List<(Light, float, float)>();
    Material matRai, matGrain, matFlamme;
    Texture2D texRai, texGrain, texFlamme, texCiel;
    readonly List<Renderer> ciels = new List<Renderer>();
    readonly List<(Renderer r, Material[] mats, ShadowCastingMode sh)> vitres = new List<(Renderer, Material[], ShadowCastingMode)>();
    readonly Dictionary<Material, Material> copiesVerre = new Dictionary<Material, Material>();
    bool construit; int nbPieces; float prochaineRecherche;

    void OnEnable() { construit = false; }
    void OnDisable() { Detruire(); }

    void Update()
    {
        // 29/12/2026 : une pièce arrivée après coup (scène du chapitre 2, chargée en asynchrone) : on reconstruit (sondes de reflets)
        if (construit && Time.unscaledTime >= prochaineRecherche)
        {
            prochaineRecherche = Time.unscaledTime + 2f;
            var amb = GetComponent<ToyAmbiance>(); int n = 0;
            if (amb && amb.pieces != null) foreach (var p in amb.pieces) if (GameObject.Find(p.decor)) n++;
            if (n > nbPieces) construit = false;
        }
        if (!construit) Construire();
        if (Application.isPlaying && feu)
            foreach (var f in feux)
            {
                if (!f.l) continue;
                float t = Time.time * 7f + f.seed;
                float n = Mathf.PerlinNoise(t, f.seed) * 0.7f + Mathf.PerlinNoise(t * 2.7f, f.seed + 3f) * 0.3f;
                f.l.intensity = f.i * (1f + (n - 0.5f) * 2f * feuVacillement);
            }
    }

    // ------------------------------------------------------------------ construction
    void Construire()
    {
        var amb = GetComponent<ToyAmbiance>();
        if (!amb || amb.pieces == null || amb.pieces.Count == 0) return;
        var boites = new List<Bounds>();
        foreach (var p in amb.pieces)
        {
            var go = GameObject.Find(p.decor);
            if (!go) continue;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            boites.Add(b);
        }
        if (boites.Count == 0) return;      // scène Niveau pas encore chargée : on réessaiera
        nbPieces = boites.Count;
        Detruire();
        construit = true;
        if (!shaderRai) shaderRai = Shader.Find("Proto25D/RaiLumiere");
        if (shaderRai)
        {
            texRai = TextureRai(); texGrain = TextureGrain();
            matRai = new Material(shaderRai) { hideFlags = HideFlags.DontSave, mainTexture = texRai };
            matGrain = new Material(shaderRai) { hideFlags = HideFlags.DontSave, mainTexture = texGrain };
            matGrain.SetFloat("_NearFade", 0.15f);
        }

        // lumières de la scène Lumières (même scène que ce composant)
        var lumieres = new List<Light>();
        foreach (var root in gameObject.scene.GetRootGameObjects()) lumieres.AddRange(root.GetComponentsInChildren<Light>(false));

        foreach (var l in lumieres)
        {
            if (!l.enabled) continue;
            string n = l.name;
            if (feu && (n.Contains("Feu") || n.Contains("Braises") || n.Contains("Cheminee"))) feux.Add((l, l.intensity, Random.value * 100f));
            if (!rais || !matRai || l.type != LightType.Spot) continue;
            bool src = false; foreach (var k in raisSources) if (n.Contains(k)) { src = true; break; }
            if (!src) continue;
            // seulement si la lumière est près d'une pièce (certaines « baies » sont loin dehors)
            bool proche = false; foreach (var b in boites) { var e = b; e.Expand(3f); if (e.Contains(l.transform.position)) { proche = true; break; } }
            if (!proche) continue;
            CreerRai(l);
        }

        if (cielAube) CielsAube();
        if (vitresTransparentes && Application.isPlaying) Vitres();   // en jeu seulement : rien ne doit finir enregistré dans la scène Niveau

        if (sondes)
            foreach (var b in boites) CreerSonde(b);

        if (feu && flammes && shaderRai)
        {
            texFlamme = TextureFlamme();
            matFlamme = new Material(shaderRai) { hideFlags = HideFlags.DontSave, mainTexture = texFlamme };
            matFlamme.SetFloat("_NearFade", 0.15f);
            matFlamme.SetColor("_Color", new Color(1f, 1f, 1f, flammesForce));
            // un foyer par groupe de bûches (« Feu_Buche » dans le décor)
            Bounds? foyer = null;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.name.Contains("Feu_Buche")) { if (foyer == null) foyer = r.bounds; else { var b = foyer.Value; b.Encapsulate(r.bounds); foyer = b; } }
            if (foyer != null) CreerFeu(foyer.Value);
        }
    }

    void CielsAube()
    {
        texCiel = new Texture2D(4, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, name = "CielAube" };
        var px = new Color[4 * 64];
        for (int y = 0; y < 64; y++)
        {
            float v = y / 63f;
            // la fenêtre ne montre que le bas du panneau (≈ 25-65 %) : tout le dégradé est resserré dans cette bande
            Color c = v < 0.28f ? cielHorizon
                    : v < 0.45f ? Color.Lerp(cielHorizon, cielMilieu, (v - 0.28f) / 0.17f)
                    : v < 0.68f ? Color.Lerp(cielMilieu, cielHaut, (v - 0.45f) / 0.23f) : cielHaut;
            for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
        }
        texCiel.SetPixels(px); texCiel.Apply(false, false);
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.name.Contains("Dehors_Ciel")) continue;
            var m = r.sharedMaterial; if (!m || !m.HasProperty("_EmissionColor")) continue;
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetTexture("_EmissionMap", texCiel);
            mpb.SetTexture("_BaseMap", texCiel);
            mpb.SetColor("_BaseColor", Color.black);
            mpb.SetColor("_EmissionColor", Color.white * cielLumiere);
            r.SetPropertyBlock(mpb);
            if (Application.isPlaying) r.shadowCastingMode = ShadowCastingMode.Off;
            ciels.Add(r);
        }
    }

    static bool EstVerre(Material m) =>
        m && m.HasProperty("_Surface") && m.GetFloat("_Surface") < 0.5f && m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").a < 0.6f
        && (m.name.Contains("Verre") || m.name.Contains("Vitre") || m.name.Contains("Glass"));

    Material CopieTransparente(Material m)
    {
        if (copiesVerre.TryGetValue(m, out var c)) return c;
        c = new Material(m) { name = m.name + " (transparent)", hideFlags = HideFlags.DontSave };
        c.SetFloat("_Surface", 1f); c.SetFloat("_Blend", 0f);
        c.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); c.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        c.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); c.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        c.SetFloat("_ZWrite", 0f);
        c.SetOverrideTag("RenderType", "Transparent");
        c.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        c.renderQueue = (int)RenderQueue.Transparent;
        var col = c.GetColor("_BaseColor"); col.a = Mathf.Min(col.a, 0.18f); c.SetColor("_BaseColor", col);
        if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", 0.85f);   // petit reflet de vitre
        copiesVerre[m] = c;
        return c;
    }

    void Vitres()
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            var mats = r.sharedMaterials; bool touche = false;
            for (int i = 0; i < mats.Length; i++) if (EstVerre(mats[i])) { touche = true; break; }
            if (!touche) continue;
            vitres.Add((r, mats, r.shadowCastingMode));
            var neu = (Material[])mats.Clone();
            for (int i = 0; i < neu.Length; i++) if (EstVerre(neu[i])) neu[i] = CopieTransparente(neu[i]);
            r.sharedMaterials = neu;
            r.shadowCastingMode = ShadowCastingMode.Off;   // la lumière de l'aube passe à travers
        }
    }

    void CreerFeu(Bounds b)
    {
        var go = new GameObject("Feu_Flammes") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(b.center.x, b.max.y - 0.06f, b.center.z + 0.03f);
        crees.Add(go);
        float k = flammesTaille;

        // flammes : langues qui montent, se resserrent et passent du jaune au rouge
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 2f; main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.13f * k, 0.24f * k);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var em = ps.emission; em.rateOverTime = 80f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(b.size.x * 0.75f, 0.02f, b.size.z * 0.5f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f); vel.y = new ParticleSystem.MinMaxCurve(0.28f * k, 0.5f * k); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.12f * k; noise.frequency = 2.2f; noise.scrollSpeed = 1.5f; noise.damping = true;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.62f, 0.15f), 0.35f),
                          new GradientColorKey(new Color(0.95f, 0.25f, 0.05f), 0.75f), new GradientColorKey(new Color(0.5f, 0.06f, 0.02f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = matFlamme; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.renderMode = ParticleSystemRenderMode.Billboard; r.sortingFudge = -1f;
        ps.Play();

        // étincelles qui s'envolent
        var go2 = new GameObject("Feu_Etincelles") { hideFlags = HideFlags.DontSave };
        go2.transform.SetParent(go.transform, false);
        var ps2 = go2.AddComponent<ParticleSystem>();
        ps2.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m2 = ps2.main;
        m2.duration = 3f; m2.loop = true; m2.prewarm = true; m2.playOnAwake = true;
        m2.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        m2.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
        m2.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.018f);
        m2.startColor = new Color(1f, 0.7f, 0.3f, 1f);
        m2.gravityModifier = -0.02f;
        m2.simulationSpace = ParticleSystemSimulationSpace.World;
        m2.maxParticles = 30;
        var em2 = ps2.emission; em2.rateOverTime = 10f;
        var sh2 = ps2.shape; sh2.shapeType = ParticleSystemShapeType.Cone; sh2.angle = 18f; sh2.radius = b.size.x * 0.3f; sh2.rotation = new Vector3(-90f, 0f, 0f);
        var n2 = ps2.noise; n2.enabled = true; n2.strength = 0.25f; n2.frequency = 1.5f;
        var c2 = ps2.colorOverLifetime; c2.enabled = true;
        var g2 = new Gradient();
        g2.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        c2.color = g2;
        var r2 = go2.GetComponent<ParticleSystemRenderer>();
        r2.sharedMaterial = matGrain ? matGrain : matFlamme; r2.shadowCastingMode = ShadowCastingMode.Off; r2.receiveShadows = false;
        ps2.Play();
    }

    void CreerRai(Light l)
    {
        float L = Mathf.Clamp(l.range * 0.75f, 1f, raisLongueurMax);
        float ang = Mathf.Min(l.spotAngle, 70f) * 0.5f * Mathf.Deg2Rad;
        float w0 = raisLargeur, w1 = raisLargeur + Mathf.Tan(ang) * L * 0.55f;
        var go = new GameObject("Rai_" + l.name) { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(l.transform.position, l.transform.rotation);
        go.AddComponent<MeshFilter>().sharedMesh = MeshRai(w0, w1, L);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = matRai;
        mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var mpb = new MaterialPropertyBlock();
        Color c = l.color; c.a = raisForce;
        mpb.SetColor("_Color", c);
        mr.SetPropertyBlock(mpb);
        crees.Add(go);

        if (poussieres && matGrain) CreerPoussieres(go.transform, l.color, (w0 + w1) * 0.5f, L);
    }

    // 3 plans croisés autour de l'axe Z (direction du spot), du plus étroit (fenêtre) au plus large
    static Mesh MeshRai(float w0, float w1, float L)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int k = 0; k < 3; k++)
        {
            float a = k * Mathf.PI / 3f;
            var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            int b = v.Count;
            v.Add(-d * w0 * 0.5f); v.Add(d * w0 * 0.5f);
            v.Add(-d * w1 * 0.5f + Vector3.forward * L); v.Add(d * w1 * 0.5f + Vector3.forward * L);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
            t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
        }
        var m = new Mesh { name = "Rai", hideFlags = HideFlags.DontSave };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    void CreerPoussieres(Transform rai, Color c, float largeur, float L)
    {
        var go = new GameObject("Poussieres") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(rai, false);
        go.transform.localPosition = Vector3.forward * L * 0.5f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 8f; main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
        main.startColor = new Color(Mathf.Lerp(c.r, 1f, 0.5f), Mathf.Lerp(c.g, 1f, 0.5f), Mathf.Lerp(c.b, 1f, 0.5f), poussieresForce);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 64;
        main.playOnAwake = true;
        var em = ps.emission; em.rateOverTime = poussieresParRai / 7f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(largeur, largeur, L * 0.9f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f); vel.y = new ParticleSystem.MinMaxCurve(-0.006f, 0.008f); vel.z = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.015f; noise.frequency = 0.4f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = matGrain; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        ps.Play();
    }

    void CreerSonde(Bounds b)
    {
        var go = new GameObject("Sonde_Reflets") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(b.center.x, b.min.y + Mathf.Min(1.2f, b.size.y * 0.4f), b.center.z);
        var p = go.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        p.resolution = sondesResolution;
        p.boxProjection = true;
        p.size = b.size + new Vector3(0.1f, 0.1f, 0.1f);
        p.center = b.center - go.transform.position;
        p.blendDistance = 0.6f;
        p.intensity = sondesIntensite;
        p.hdr = true;
        p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = new Color(0.1f, 0.09f, 0.14f);
        p.nearClipPlane = 0.05f; p.farClipPlane = Mathf.Max(b.size.x, b.size.z) + 2f;
        p.RenderProbe();
        crees.Add(go);
    }

    // ------------------------------------------------------------------ textures
    static Texture2D TextureRai()
    {
        const int W = 64, H = 128;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, name = "Rai" };
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (W - 1f) * 2f - 1f, v = y / (H - 1f);
                float travers = Mathf.Exp(-u * u * 4.5f);                       // bords très doux
                float long_ = Mathf.SmoothStep(0f, 1f, v / 0.12f) * Mathf.Pow(1f - v, 1.6f);   // naît à la fenêtre, s'éteint au loin
                px[y * W + x] = new Color(1f, 1f, 1f, travers * long_);
            }
        t.SetPixels(px); t.Apply(false, false);
        return t;
    }

    // langue de flamme : large et dense en bas, pointue et douce en haut
    static Texture2D TextureFlamme()
    {
        const int W = 32, H = 64;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, name = "Flamme" };
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (W - 1f) * 2f - 1f, v = y / (H - 1f);
                float largeur = Mathf.Lerp(0.85f, 0.08f, Mathf.Pow(v, 0.8f));
                float travers = Mathf.Exp(-(u * u) / (largeur * largeur) * 2.2f);
                float long_ = Mathf.SmoothStep(0f, 1f, v / 0.18f) * Mathf.Pow(1f - v, 0.9f);
                px[y * W + x] = new Color(1f, 1f, 1f, travers * long_);
            }
        t.SetPixels(px); t.Apply(false, false);
        return t;
    }

    static Texture2D TextureGrain()
    {
        const int S = 32;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, name = "Grain" };
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x / (S - 1f) * 2f - 1f, dy = y / (S - 1f) * 2f - 1f;
                px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Exp(-(dx * dx + dy * dy) * 5f));
            }
        t.SetPixels(px); t.Apply(false, false);
        return t;
    }

    void Detruire()
    {
        foreach (var f in feux) if (f.l) f.l.intensity = f.i;
        feux.Clear();
        foreach (var v in vitres) if (v.r) { v.r.sharedMaterials = v.mats; v.r.shadowCastingMode = v.sh; }
        vitres.Clear();
        foreach (var c in copiesVerre.Values) if (c) DestroyImmediate(c);
        copiesVerre.Clear();
        foreach (var r in ciels) if (r) { r.SetPropertyBlock(null); if (Application.isPlaying) r.shadowCastingMode = ShadowCastingMode.On; }
        ciels.Clear();
        if (texCiel) DestroyImmediate(texCiel);
        foreach (var go in crees) if (go)
        {
            var mf = go.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) DestroyImmediate(mf.sharedMesh);
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
        crees.Clear();
        for (int c = transform.childCount - 1; c >= 0; c--)
        {
            var ch = transform.GetChild(c).gameObject;
            if (ch.name.StartsWith("Rai_") || ch.name.StartsWith("Sonde_") || ch.name.StartsWith("Feu_")) { if (Application.isPlaying) Destroy(ch); else DestroyImmediate(ch); }
        }
        if (matRai) DestroyImmediate(matRai); if (matGrain) DestroyImmediate(matGrain);
        if (texRai) DestroyImmediate(texRai); if (texGrain) DestroyImmediate(texGrain);
        if (matFlamme) DestroyImmediate(matFlamme); if (texFlamme) DestroyImmediate(texFlamme);
        construit = false;
    }
}
