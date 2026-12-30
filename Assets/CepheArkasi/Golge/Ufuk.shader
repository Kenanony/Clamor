Shader "CepheArkasi/Ufuk"
{
    // Harita sınırının dışındaki uzak arazi: aynı harita aynalanarak ufka kadar sürer.
    Properties { _Renk("Harita rengi", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry-90" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Ortak.hlsl"
        TEXTURE2D(_Renk); SAMPLER(sampler_Renk);
        CBUFFER_START(UnityPerMaterial) float4 _Renk_ST; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 u : TEXCOORD2; };
        V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.u = i.u; o.cs = TransformWorldToHClip(o.w); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            half4 frag(V i) : SV_Target { half3 c = SAMPLE_TEXTURE2D(_Renk, sampler_Renk, i.u).rgb * lerp(1, 0.62, _CepheIslak); return CepheIsik(i.w, i.cs, normalize(i.n), c * 0.92, 0.1, 0, 1); }
            ENDHLSL
        }
        Pass { Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f(V i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
