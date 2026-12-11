/*
 Anatidae > Proto 2,5D > 8. Lumières confortables
 Corrige l'éclairage de la scène ouverte (Proto25D_Couloir), qui faisait mal aux yeux (27/11/2026) :
   • ~60 lumières temps réel, la plupart à intensité 3 alors que Cosmo mesure 0,15 m : taches brûlées partout ;
   • couleurs très saturées (magenta, violet, cyan) qui teintent tout le décor ;
   • pas de tonemapping : les zones claires saturaient en blanc / orange fluo, et le bloom les faisait baver ;
   • émissifs (LED, écrans) jusqu'à ×4 : flous lumineux trop forts ;
   • profondeur de champ Bokeh f/4,5 : tout flou sauf ~12 cm autour du jouet, premier plan compris (aspect « gras »).
 Les mêmes règles sont appliquées par « 2. Construire la scène » (BuildLights) et « 6. Caméra » (Volume),
 donc une reconstruction garde ces réglages. Relancer ce menu ne cumule pas : intensités recalculées depuis les noms, couleurs désaturées une seule fois.
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Proto25DLighting
{
    // ---- réglages (à retoucher ici si c'est trop sombre / trop clair)
    // (v2 : depuis le Forward+, toutes les lumières touchent chaque surface : valeurs divisées par ~2)
    public const float LampMax = 0.6f;        // lampes, suspensions, lanternes
    public const float WindowMax = 0.5f;      // aube, lune, fenêtres, portes
    public const float AmbianceMax = 0.15f;   // grandes lumières de teinte (Ambiance, indigo) ; v3 : le soleil et l'ambiant de ToyAmbiance font ce travail
    public const float FillIntensity = 0.1f;  // remplissages / plafonds
    public const float AccentMax = 0.12f;     // LED, veilleuses, écrans (v3 : plus faibles mais plus larges = plus de « ronds » sur les murs)
    public const float AccentRange = 1.6f;    // portée minimale des petites lumières : la tache s'étale au lieu de faire un cercle net
    public const float SpotSoft = 0.1f;       // angle intérieur des spots = 10 % de l'angle : bord du cône très doux
    public const string SunName = "Lumieres_Soleil";
    public static readonly string[] Retirees = { "Veilleuse_Etoile" };   // lumières jugées bizarres : éteintes
    public const float Desaturate = 0.3f;     // 0 = couleur d'origine, 1 = blanc
    public const float EmissionMax = 1.0f;    // plafond des émissifs (avant : jusqu'à 4) : sous le seuil du bloom
    public static readonly Color Ambient = new Color(0.20f, 0.19f, 0.27f);   // l'ambiant porte la lisibilité, les lampes ne font que des accents

    public const string Marker = "Lumieres_Confort_OK";

    static bool Has(string n, params string[] keys) => keys.Any(n.Contains);

    // ---- énergie Blender (03/12/2026) : avant, l'intensité ne dépendait que du nom, donc baisser une lumière
    // dans Blender ne changeait rien dans Unity. On lit maintenant l'énergie exportée (Map/*_info.json) :
    // intensité = plafond de la catégorie × √(énergie / énergie de référence), entre 15 % et 100 % du plafond.
    [System.Serializable] class LInfo { public string name; public float energy; }
    [System.Serializable] class MInfo { public LInfo[] lights; }
    static Dictionary<string, float> energies;
    static float Energy(string n)
    {
        if (energies == null)
        {
            energies = new Dictionary<string, float>();
            foreach (var f in Directory.GetFiles("Assets/Proto25D/Map", "*_info.json"))
            {
                var mi = JsonUtility.FromJson<MInfo>(File.ReadAllText(f));
                if (mi?.lights != null) foreach (var l in mi.lights) energies[l.name] = l.energy;
            }
        }
        return energies.TryGetValue(n, out var e) ? e : -1f;
    }
    static float Scale(string n, float reference)
    {
        float e = Energy(n);
        return e < 0 ? 1f : Mathf.Clamp(Mathf.Sqrt(e / reference), 0.15f, 1f);
    }

    /// Intensité « confort » d'une lumière, d'après son nom et sa portée (idempotent : relancer ne cumule pas).
    public static void Tune(Light lt, bool recolor)
    {
        string n = lt.name;
        if (Has(n, Retirees)) { lt.enabled = false; return; }   // retirées à la demande (10/12/2026)
        if (lt.type == LightType.Directional)
        {
            if (n == SunName) return;                      // piloté par ToyAmbiance
            lt.intensity = Mathf.Min(lt.intensity, 0.35f);
        }
        else if (Has(n, "Remplissage", "Plafond"))
            lt.intensity = FillIntensity * Scale(n, 40f);
        else if (Has(n, "Lampe", "Lanterne", "Suspension", "Lampadaire") && !Has(n, "LED", "Torche"))
            lt.intensity = LampMax * Scale(n, 45f);       // une lampe reste une lampe, même petite (sa portée suit l'énergie)
        else if (lt.range < 2f || Has(n, "LED", "Veilleuse", "Veille", "Station", "Telephone", "MicroOndes", "Plaques", "Torche", "Guirlande", "Applique"))
            lt.intensity = AccentMax * Scale(n, 5f);
        else if (Has(n, "Ambiance"))
            lt.intensity = AmbianceMax * Scale(n, 220f);
        else if (Has(n, "Aube", "Lune", "Fenetre", "Porte", "Chaud", "Cuisine_Derriere"))
            lt.intensity = WindowMax * Scale(n, 100f);
        else
            lt.intensity = LampMax * Scale(n, 45f);

        if (recolor)
        {
            // couleurs moins agressives : on rapproche de la luminance, sans perdre la teinte
            Color c = lt.color;
            float l = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            lt.color = Color.Lerp(c, new Color(l, l, l) * 1.4f, Desaturate);
        }
        // v3 (10/12/2026) : plus de cercles nets sur les murs et le sol
        if (lt.type == LightType.Spot)
        {
            if (lt.spotAngle < 45f) lt.spotAngle = 75f;     // fins pinceaux (baies vitrées) : un faisceau large et doux
            lt.innerSpotAngle = lt.spotAngle * SpotSoft;
        }
        if (lt.type != LightType.Directional && lt.range < AccentRange) lt.range = AccentRange;
        // ombres douces seulement pour les lumières principales (les petites ombres sautillent)
        // et pas d'ombre sur les lumières ponctuelles (6 cartes d'ombre chacune : l'atlas en avait 25 → ombres floues qui scintillent)
        if (lt.type == LightType.Point || (lt.type == LightType.Spot && lt.intensity < LampMax)) lt.shadows = LightShadows.None;
        lt.renderMode = LightRenderMode.Auto;
    }

    public static float EmissionScale(float strength) => Mathf.Clamp(strength * 0.2f, 0.5f, EmissionMax);

    public static void TuneVolume(VolumeProfile prof)
    {
        T Get<T>() where T : VolumeComponent
        {
            if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(c, prof); }
            return c;
        }
        var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.Neutral);
        var bloom = Get<Bloom>(); bloom.threshold.Override(1.5f); bloom.intensity.Override(0.12f); bloom.scatter.Override(0.4f);
        // profondeur de champ : plus de Bokeh (flou « gras » partout, premier plan compris) ; flou gaussien léger, loin derrière seulement
        var dof = Get<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(2.5f); dof.gaussianEnd.Override(8f); dof.gaussianMaxRadius.Override(0.5f); dof.highQualitySampling.Override(true);
        var vig = Get<Vignette>(); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
        EditorUtility.SetDirty(prof);
    }

    [MenuItem("Anatidae/Proto 2,5D/8. Lumières confortables")]
    public static void Apply()
    {
        energies = null;                                   // relit les _info.json (map réexportée)
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Ambient;

        // marqueur : la désaturation des couleurs n'est faite qu'une fois
        bool recolor = GameObject.Find(Marker) == null;
        if (recolor) { var mk = new GameObject(Marker) { tag = "EditorOnly" }; Undo.RegisterCreatedObjectUndo(mk, "Lumières confortables"); }
        int n = 0;
        foreach (var lt in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(lt, "Lumières confortables");
            Tune(lt, recolor);
            EditorUtility.SetDirty(lt); n++;
        }

        // émissifs des matériaux de la map
        int m = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Proto25D/Map/Materiaux" }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!mat || !mat.IsKeywordEnabled("_EMISSION") || !mat.HasProperty("_EmissionColor")) continue;
            Color e = mat.GetColor("_EmissionColor");
            float mx = e.maxColorComponent;
            if (mx <= EmissionMax) continue;
            mat.SetColor("_EmissionColor", e * (EmissionMax / mx));
            EditorUtility.SetDirty(mat); m++;
        }

        foreach (var vol in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (vol.sharedProfile) TuneVolume(vol.sharedProfile);

        // grading HDR (le Forward+ est réglé dans OUT_URP_Renderer.asset)
        var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (urp) { urp.colorGradingMode = ColorGradingMode.HighDynamicRange; EditorUtility.SetDirty(urp); }

        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        foreach (var lt in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) EditorSceneManager.MarkSceneDirty(lt.gameObject.scene);
        EditorSceneManager.SaveOpenScenes(); // scènes additives : enregistre aussi niveau/lumières
        Debug.Log($"[Proto25D] Lumières confortables : {n} lumières, {m} matériaux émissifs, tonemapping Neutral.");
    }

    // ---- 10/12/2026 (Adam) : ambiance par pièce, rangée dans la scène Lumières uniquement
    [MenuItem("Anatidae/Proto 2,5D/10. Ambiance par pièce (scène Lumières)")]
    public static void AddAmbiance()
    {
        var scene = EditorSceneManager.GetSceneByPath(Proto25DSceneSplit.LightScene);
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogError("[Ambiance] Ouvre d'abord les 3 scènes (menu « Ouvrir les 3 scènes »)."); return; }
        ToyAmbiance amb = null;
        foreach (var root in scene.GetRootGameObjects()) { amb = root.GetComponentInChildren<ToyAmbiance>(true); if (amb) break; }
        if (!amb)
        {
            var go = new GameObject("Lumieres_Ambiance");
            Undo.RegisterCreatedObjectUndo(go, "Ambiance par pièce");
            EditorSceneManager.MoveGameObjectToScene(go, scene);
            amb = go.AddComponent<ToyAmbiance>();
        }
        else
        {   // remet tous les réglages par défaut (sans supprimer le composant : ToyAmbianceDetails en dépend)
            Undo.RecordObject(amb, "Ambiance par pièce");
            var tmp = new GameObject("tmp_ambiance") { hideFlags = HideFlags.HideAndDontSave };
            var neuf = tmp.AddComponent<ToyAmbiance>();
            var soleilGarde = amb.soleil;
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(neuf), amb);
            amb.soleil = soleilGarde;
            Object.DestroyImmediate(tmp);
        }
        // doublons éventuels (ancienne version du menu)
        foreach (var extra in amb.gameObject.GetComponents<ToyAmbiance>()) if (extra != amb) Undo.DestroyObjectImmediate(extra);
        amb.pieces = ToyAmbiance.ParDefaut();
        AddMissingRoomLights(false);   // pièces arrivées après le découpage (jardin…) : leurs lumières dans la scène Lumières

        // lumières de la scène Lumières : bords doux, petites lumières étalées
        int n = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var lt in root.GetComponentsInChildren<Light>(true))
            {
                Undo.RecordObject(lt, "Ambiance par pièce");
                if (lt.type == LightType.Directional && lt.name != SunName) { lt.enabled = false; continue; }   // anciennes « lune » et « ambiance » : remplacées par le soleil
                Tune(lt, false); EditorUtility.SetDirty(lt); n++;
            }

        // soleil : une seule directionnelle, avec ombres douces, qui entre par les fenêtres
        Light sun = null;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == SunName) sun = root.GetComponent<Light>();
        if (!sun)
        {
            var sgo = new GameObject(SunName);
            Undo.RegisterCreatedObjectUndo(sgo, "Ambiance par pièce");
            EditorSceneManager.MoveGameObjectToScene(sgo, scene);
            sun = sgo.AddComponent<Light>();
        }
        sun.type = LightType.Directional;
        sun.color = amb.pieces[3].soleil; sun.intensity = amb.pieces[3].soleilForce;
        sun.transform.rotation = Quaternion.Euler(amb.pieces[3].soleilHauteur, 180f + amb.pieces[3].soleilCap, 0f);
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.2f;
        sun.renderMode = LightRenderMode.ForcePixel;
        var sunData = sun.GetComponent<UniversalAdditionalLightData>() ?? sun.gameObject.AddComponent<UniversalAdditionalLightData>();
        sunData.softShadowQuality = SoftShadowQuality.Low;   // ombres douces les moins chères (borne WebGL)
        amb.soleil = sun;
        var det = amb.GetComponent<ToyAmbianceDetails>();
        if (!det) det = Undo.AddComponent<ToyAmbianceDetails>(amb.gameObject);
        else
        {   // valeurs par défaut des détails aussi (rais, poussières, reflets, feu)
            Undo.RecordObject(det, "Ambiance par pièce");
            var tmp2 = new GameObject("tmp_details") { hideFlags = HideFlags.HideAndDontSave };
            tmp2.AddComponent<ToyAmbiance>(); var neuf2 = tmp2.AddComponent<ToyAmbianceDetails>();
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(neuf2), det);
            Object.DestroyImmediate(tmp2);
        }
        det.shaderRai = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Proto25D/Scripts/Lumieres/RaiLumiere.shader");
        EditorUtility.SetDirty(det);
        EditorUtility.SetDirty(sun);
        EditorUtility.SetDirty(amb);
        Debug.Log($"[Ambiance] {n} lumières adoucies, soleil « {SunName} » prêt.");
        AddSsao();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Ambiance] {amb.pieces.Count} pièces réglées sur « {amb.name} » (scène Lumières). Play pour voir.");
    }


    // ---- 10/12/2026 (Adam) : occlusion ambiante (SSAO) : coins, dessous des meubles et contacts au sol plus sombres
    // (effet « maquette »). Ajoutée au renderer URP du projet (OUT_URP_Renderer), une seule fois. Réglée à l'échelle des jouets.
    public const float SsaoIntensity = 0.9f, SsaoRadius = 0.18f, SsaoDirect = 0.35f;

    [MenuItem("Anatidae/Proto 2,5D/11. Occlusion ambiante (SSAO)")]
    public static void AddSsao()
    {
        var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (!urp) { Debug.LogError("[SSAO] pas d'asset URP"); return; }
        var list = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(urp) as ScriptableRendererData[];
        var data = list != null && list.Length > 0 ? list[0] : null;
        if (!data) { Debug.LogError("[SSAO] renderer URP introuvable"); return; }
        var type = typeof(ScriptableRendererFeature).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
        if (type == null) { Debug.LogError("[SSAO] type introuvable dans cette version d'URP"); return; }
        var feat = data.rendererFeatures.FirstOrDefault(f => f && f.GetType() == type);
        if (!feat)
        {
            feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            feat.name = "Occlusion ambiante (SSAO)";
            AssetDatabase.AddObjectToAsset(feat, data);
            data.rendererFeatures.Add(feat);
            var mapF = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (mapF?.GetValue(data) is List<long> map && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id)) map.Add(id);
        }
        // réglages (champ privé m_Settings)
        var sf = type.GetField("m_Settings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var st = sf?.GetValue(feat);
        if (st != null)
        {
            void Set(string f, object v) { var fi = st.GetType().GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); if (fi != null) fi.SetValue(st, System.Convert.ChangeType(v, fi.FieldType)); }
            Set("Intensity", SsaoIntensity); Set("Radius", SsaoRadius); Set("DirectLightingStrength", SsaoDirect);
            // pleine résolution + flou de qualité : sinon taches de « bruit » sur les murs (10/12/2026)
            Set("Downsample", false);
            void SetEnum(string f, string v) { var fi = st.GetType().GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); if (fi != null && fi.FieldType.IsEnum && System.Enum.IsDefined(fi.FieldType, v)) fi.SetValue(st, System.Enum.Parse(fi.FieldType, v)); }
            SetEnum("Samples", "Medium"); SetEnum("BlurQuality", "High"); SetEnum("AOMethod", "InterleavedGradient");
            Set("AfterOpaque", false);
            sf.SetValue(feat, st);
        }
        feat.SetActive(true);
        EditorUtility.SetDirty(feat); EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SSAO] occlusion ambiante active sur {data.name} (intensité {SsaoIntensity}, rayon {SsaoRadius} m).");
    }

    // ---- 11/12/2026 (Adam) : lumières d'une pièce ajoutée après le découpage des scènes (ex. le jardin de Rahman).
    // Les lumières des pièces vivent dans la scène Lumières (objet « Lumieres »). Quand une pièce arrive dans la scène Niveau,
    // ses lumières (Map/<pièce>_info.json) n'y sont pas : ce menu crée celles qui manquent (mêmes règles que BuildLights),
    // puis les adoucit comme les autres (Tune). Ne touche pas aux lumières déjà présentes : relançable sans risque.
    [System.Serializable] class LFull { public string name, type; public float[] pos, dir, color; public float energy, spot; }
    [System.Serializable] class MFull { public LFull[] lights; }

    [MenuItem("Anatidae/Proto 2,5D/12. Lumières des pièces ajoutées (scène Lumières)")]
    public static void AddMissingRoomLights() => AddMissingRoomLights(true);

    public static int AddMissingRoomLights(bool save)
    {
        var scene = EditorSceneManager.GetSceneByPath(Proto25DSceneSplit.LightScene);
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogError("[Lumières] Ouvre d'abord les 3 scènes."); return 0; }
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Lumieres");
        if (!root) { root = new GameObject("Lumieres"); EditorSceneManager.MoveGameObjectToScene(root, scene); Undo.RegisterCreatedObjectUndo(root, "Lumières des pièces"); }
        var have = new HashSet<string>(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).Select(l => l.name));
        energies = null;
        int n = 0;
        foreach (var f in Directory.GetFiles("Assets/Proto25D/Map", "*_info.json"))
        {
            var room = Path.GetFileName(f).Replace("_info.json", "");
            var mi = JsonUtility.FromJson<MFull>(File.ReadAllText(f));
            if (mi?.lights == null || mi.lights.All(l => have.Contains(l.name))) continue;
            // repère Blender -> Unity : objets REF_ du décor (scène Niveau), sinon la convention de la maison (x -> -x, y -> -z, z -> y)
            Vector3 O = Vector3.zero, AX = Vector3.left, AY = Vector3.back, AZ = Vector3.up;
            var map = GameObject.Find("Map_" + room);
            if (map)
            {
                var ts = map.GetComponentsInChildren<Transform>(true);
                Transform F(string k) => ts.FirstOrDefault(t => t.name == k);
                if (F("REF_O") && F("REF_X") && F("REF_Y") && F("REF_Z") && (F("REF_X").position - F("REF_O").position).sqrMagnitude > 0.01f)
                { O = F("REF_O").position; AX = F("REF_X").position - O; AY = F("REF_Y").position - O; AZ = F("REF_Z").position - O; }
            }
            else Debug.LogWarning($"[Lumières] Map_{room} absent de la scène : repère par défaut utilisé.");
            foreach (var l in mi.lights)
            {
                if (have.Contains(l.name)) continue;
                var go = new GameObject(l.name); Undo.RegisterCreatedObjectUndo(go, "Lumières des pièces");
                go.transform.SetParent(root.transform, true);
                go.transform.position = O + AX * l.pos[0] + AY * l.pos[1] + AZ * l.pos[2];
                var dir = (AX * l.dir[0] + AY * l.dir[1] + AZ * l.dir[2]).normalized;
                go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.forward : Vector3.up);
                var lt = go.AddComponent<Light>();
                lt.color = new Color(l.color[0], l.color[1], l.color[2]);
                bool fill = l.name.Contains("Remplissage") || l.name.Contains("Plafond");
                switch (l.type)
                {
                    case "SPOT": lt.type = LightType.Spot; lt.spotAngle = Mathf.Clamp(l.spot, 20, 150); break;
                    case "AREA": lt.type = fill ? LightType.Point : LightType.Spot; lt.spotAngle = 130; break;
                    case "SUN": lt.type = LightType.Directional; break;
                    default: lt.type = LightType.Point; break;
                }
                lt.range = fill ? 4.5f : Mathf.Clamp(0.6f + Mathf.Sqrt(l.energy) * 0.45f, 0.9f, 5f);
                Tune(lt, true);
                n++; have.Add(l.name);
            }
            Debug.Log($"[Lumières] {room} : lumières ajoutées à la scène Lumières.");
        }
        if (n > 0 && save) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        Debug.Log($"[Lumières] {n} lumière(s) ajoutée(s).");
        return n;
    }
}
