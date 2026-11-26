// Proto 2,5D — décor du premier plan rendu « troué » (dither) quand il passe entre la caméra et un jouet.
// Même éclairage que URP Lit (couleur, texture, brillance, métal, émission) + découpe en trame de Bayer 4×4.
// _Fade : 1 = opaque, 0 = invisible. Piloté par ToyOcclusionFader (selon la distance à la caméra).
// Équivalent Shader Graph : Screen Position -> Dither (node) -> comparé à _Fade -> Alpha Clip Threshold.
Shader "Proto25D/LitDither"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Couleur", Color) = (1,1,1,1)
        _Smoothness ("Brillance", Range(0,1)) = 0.4
        _Metallic ("Métal", Range(0,1)) = 0
        [HDR] _EmissionColor ("Émission", Color) = (0,0,0,1)
        _EmissionMap ("Texture d'émission", 2D) = "white" {}
        _Fade ("Opacité (trame)", Range(0,1)) = 1
    }
    SubShader
    {
        // file Transparent + ZWrite Off : rendu APRÈS la copie de la profondeur, donc ignoré par la profondeur de champ
        // (sinon la trame du premier plan « attire » le flou sur le jouet qu'elle laisse voir)
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness; half _Metallic; half4 _EmissionColor; float4 _EmissionMap_ST; half _Fade;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half fog : TEXCOORD3; };
            V vert (A i)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.ws = p.positionWS; o.n = TransformObjectToWorldNormal(i.n);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            // trame de Bayer 4×4 : seuil différent pour chaque pixel d'un carré de 4×4
            half Bayer4(float2 px)
            {
                const half m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                uint2 q = uint2(px) % 4;
                return (m[q.y * 4 + q.x] + 0.5h) / 16.0h;
            }
            half4 frag (V i) : SV_Target
            {
                clip(_Fade - Bayer4(i.cs.xy));
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                InputData d = (InputData)0;
                d.positionWS = i.ws; d.normalWS = normalize(i.n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = tex.rgb; s.smoothness = _Smoothness; s.metallic = _Metallic; s.occlusion = 1; s.alpha = 1;
                s.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                half4 col = UniversalFragmentPBR(d, s);
                col.rgb = MixFog(col.rgb, i.fog);
                return col;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
