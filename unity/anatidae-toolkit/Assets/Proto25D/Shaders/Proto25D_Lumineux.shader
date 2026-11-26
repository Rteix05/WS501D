// Prototype 2,5D — parties lumineuses de Cosmo (yeux, écran de poitrine) : non éclairé, couleur de vertex renforcée.
// Version URP (26/11/2026) : la valeur dépasse 1, le bloom HDR la fait briller.
Shader "Proto25D/Lumineux"
{
    Properties { _Intensite ("Intensité", Range(0.5,4)) = 1.6 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Lumineux"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Intensite; CBUFFER_END
            struct a2v { float4 v : POSITION; half4 c : COLOR; };
            struct v2f { float4 p : SV_POSITION; half4 c : COLOR; };
            v2f vert (a2v i) { v2f o; o.p = TransformObjectToHClip(i.v.xyz); o.c = i.c; return o; }
            half4 frag (v2f i) : SV_Target { return half4(i.c.rgb * _Intensite, 1); }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
