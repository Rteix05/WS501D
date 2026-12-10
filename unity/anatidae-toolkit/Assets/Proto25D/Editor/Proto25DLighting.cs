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
    public const float AmbianceMax = 0.3f;    // grandes lumières de teinte (Ambiance, indigo)
    public const float FillIntensity = 0.2f;  // remplissages / plafonds
    public const float AccentMax = 0.25f;     // LED, veilleuses, écrans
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
        if (lt.type == LightType.Directional)
            lt.intensity = Mathf.Min(lt.intensity, 0.35f);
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

}
