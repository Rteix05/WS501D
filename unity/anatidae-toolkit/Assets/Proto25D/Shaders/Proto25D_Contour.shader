// Prototype 2,5D — contour « inverted hull » de Cosmo. Les coques exportées ont déjà les normales retournées :
// on garde donc le tri normal (Cull Back), ce qui n'affiche que la face arrière de la coque autour du perso.
// Version URP (26/11/2026).
Shader "Proto25D/Contour"
{
    Properties { _Color ("Couleur", Color) = (0,0,0,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Back
        Pass
        {
            Name "Contour"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; CBUFFER_END
            float4 vert (float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 frag () : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
