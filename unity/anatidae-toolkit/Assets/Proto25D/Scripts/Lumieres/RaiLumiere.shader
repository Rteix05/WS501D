// Rais de lumière et poussières (Adam, 10/12/2026) : additif, sans écriture de profondeur, double face.
// Fondu quand la caméra est tout près (pas de grand voile devant l'objectif) et selon le brouillard.
Shader "Proto25D/RaiLumiere"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Couleur", Color) = (1, 0.8, 0.6, 0.15)
        _NearFade ("Fondu près de la caméra (m)", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _NearFade;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; float dist : TEXCOORD1; float fog : TEXCOORD2; };

            V vert (A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(w);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.col = i.col;
                o.dist = distance(w, GetCameraPositionWS());
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half a = t.a * _Color.a * i.col.a * saturate(i.dist / max(_NearFade, 1e-3));
                half3 c = t.rgb * _Color.rgb * i.col.rgb * a;
                c = MixFogColor(c, half3(0, 0, 0), i.fog);   // additif : le brouillard l'éteint
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
