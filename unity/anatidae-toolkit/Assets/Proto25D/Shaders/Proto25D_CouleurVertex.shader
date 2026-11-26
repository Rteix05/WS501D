// Prototype 2,5D — Cosmo : couleur prise dans les couleurs de vertex (export glTF -> FBX), éclairage PBR d'URP.
// Version URP (26/11/2026). Passes : silhouette à travers le décor, éclairage, ombres, profondeur (pour le flou de profondeur).
Shader "Proto25D/CouleurVertex"
{
    Properties
    {
        _Color ("Teinte", Color) = (1,1,1,1)
        _Glossiness ("Brillance", Range(0,1)) = 0.3
        _Rim ("Liseré de lumière", Range(0,2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }

        // silhouette : visible à travers le décor quand Cosmo est caché derrière un meuble
        Pass
        {
            Name "Silhouette"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Glossiness; half _Rim; CBUFFER_END
            float4 vert (float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 frag () : SV_Target { return half4(1.0, 0.82, 0.25, 0.55); }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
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
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Glossiness; half _Rim; CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half fog : TEXCOORD2; half4 c : COLOR; };
            V vert (A i)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.ws = p.positionWS; o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c; o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            half4 frag (V i) : SV_Target
            {
                InputData d = (InputData)0;
                d.positionWS = i.ws; d.normalWS = normalize(i.n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = i.c.rgb * _Color.rgb; s.smoothness = _Glossiness; s.occlusion = 1; s.alpha = 1;
                half rim = 1.0 - saturate(dot(d.viewDirectionWS, d.normalWS));
                s.emission = i.c.rgb * pow(rim, 3) * _Rim * 0.5;          // aide à détacher le perso du fond sombre
                half4 col = UniversalFragmentPBR(d, s);
                col.rgb = MixFog(col.rgb, i.fog);
                return col;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
