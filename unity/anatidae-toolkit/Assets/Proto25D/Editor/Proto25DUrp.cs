/*
 Passage du projet en URP (26/11/2026).
   Menu : Anatidae > Proto 2,5D > 0. Passer en URP
   1. crée Assets/Settings/URP/OUT_URP.asset (+ renderer) et l'assigne au projet (Graphics + tous les niveaux de qualité) ;
   2. convertit tous les matériaux « Standard » du projet en « Universal Render Pipeline/Lit »
      (couleur, texture, brillance, métal, normal map, émission, transparence).
 Le builder (Proto25DBuilder) appelle ToUrpLit() sur les matériaux qu'il crée, pour rester en URP à chaque reconstruction.
 Sauvegarde d'avant migration : Desktop/anatidae-toolkit_sauvegarde_avant_URP_2026-11-26.zip
*/
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Proto25DUrp
{
    const string Dir = "Assets/Settings/URP";
    const string AssetPath = Dir + "/OUT_URP.asset";

    [MenuItem("Anatidae/Proto 2,5D/0. Passer en URP")]
    public static void Migrate()
    {
        var asset = EnsurePipelineAsset();
        GraphicsSettings.defaultRenderPipeline = asset;
        int cur = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
        QualitySettings.SetQualityLevel(cur, false);
        int n = ConvertAllMaterials();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Proto25D] URP actif ({AssetPath}), {n} matériaux convertis.");
    }

    public static UniversalRenderPipelineAsset EnsurePipelineAsset()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
        if (asset) return asset;
        Directory.CreateDirectory(Dir);
        // l'API publique ne crée pas le renderer avec ses ressources (post-traitement) : on passe par la méthode interne d'URP
        var createRenderer = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        var data = (ScriptableRendererData)createRenderer.Invoke(null, new object[] { AssetPath, RendererType.UniversalRenderer, true, "Renderer" });
        asset = UniversalRenderPipelineAsset.Create(data);
        AssetDatabase.CreateAsset(asset, AssetPath);

        // réglages pensés pour la borne (WebGL 2, 1920×1080) et l'échelle du jeu (perso de 0,15 m)
        var so = new SerializedObject(asset);
        void Set(string prop, System.Action<SerializedProperty> f) { var p = so.FindProperty(prop); if (p != null) f(p); else Debug.LogWarning("[Proto25D] URP : propriété absente " + prop); }
        Set("m_SupportsHDR", p => p.boolValue = true);                    // émissifs (LED, yeux) + bloom
        Set("m_MSAA", p => p.intValue = 2);
        Set("m_RenderScale", p => p.floatValue = 1f);
        Set("m_MainLightRenderingMode", p => p.intValue = 1);             // par pixel
        Set("m_MainLightShadowsSupported", p => p.boolValue = true);
        Set("m_MainLightShadowmapResolution", p => p.intValue = 2048);
        Set("m_AdditionalLightsRenderingMode", p => p.intValue = 1);      // par pixel (lampes, appliques)
        Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 8);
        Set("m_AdditionalLightShadowsSupported", p => p.boolValue = true);
        Set("m_AdditionalLightsShadowmapResolution", p => p.intValue = 2048);
        Set("m_ShadowDistance", p => p.floatValue = 8f);                  // la scène est petite : ombres nettes
        Set("m_ShadowCascadeCount", p => p.intValue = 2);
        Set("m_SoftShadowsSupported", p => p.boolValue = true);
        Set("m_SupportsCameraDepthTexture", p => p.boolValue = true);     // profondeur de champ (Bokeh) + occlusion du premier plan
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    public static int ConvertAllMaterials()
    {
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (m && m.shader && (m.shader.name == "Standard" || m.shader.name == "Standard (Specular setup)")) { ToUrpLit(m); EditorUtility.SetDirty(m); n++; }
        }
        return n;
    }

    /// Convertit un matériau Standard (Built-in) en URP Lit en gardant son aspect.
    public static void ToUrpLit(Material m)
    {
        if (!m || !m.shader || !m.shader.name.StartsWith("Standard")) return;
        Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        Vector2 tile = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one, off = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
        float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f, metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null; float bumpScale = m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 1f;
        bool emis = m.IsKeywordEnabled("_EMISSION"); Color ec = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        Texture et = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
        float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f, cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;
        var gi = m.globalIlluminationFlags;

        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", col); m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tile); m.SetTextureOffset("_BaseMap", off);
        m.SetFloat("_Smoothness", gloss); m.SetFloat("_Metallic", metal);
        m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", bumpScale);
        m.SetColor("_EmissionColor", emis ? ec : Color.black); m.SetTexture("_EmissionMap", et);
        if (emis) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags = emis ? MaterialGlobalIlluminationFlags.None : gi;
        // 0 opaque, 1 découpe, 2 fondu, 3 transparent (verre) -> Surface / Blend d'URP
        m.SetFloat("_Surface", mode >= 2 ? 1 : 0);
        m.SetFloat("_Blend", mode == 3 ? 1 : 0);                           // 0 alpha, 1 prémultiplié (verre)
        m.SetFloat("_AlphaClip", mode == 1 ? 1 : 0); m.SetFloat("_Cutoff", cutoff);
        m.renderQueue = -1;
        BaseShaderGUI.SetMaterialKeywords(m, null, null);                  // mots-clés, blend, ZWrite, file de rendu
    }
}
