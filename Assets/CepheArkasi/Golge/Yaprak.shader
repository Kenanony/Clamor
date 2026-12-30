Shader "CepheArkasi/Yaprak"
{
    // Ağaç yaprağı: rüzgârda sallanır, arkadan gelen güneşi geçirir, tacın içi karanlık kalır.
    Properties { [MainTexture] _BaseMap("Yaprak", 2D) = "white" {} [MainColor] _BaseColor("Renk", Color) = (1,1,1,1) _Cutoff("Kesme", Range(0,1)) = 0.45 _Boy("Taç boyu", Float) = 10 }
    HLSLINCLUDE
    #pragma target 3.5
    #pragma multi_compile_instancing
    #include "Ortak.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor; float _Cutoff, _Boy; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct V { float4 cs : SV_POSITION; float2 u : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; half2 k : TEXCOORD3; };
    float3 Salla(float3 w, float3 kok, float boy, float2 u)
    {
        float t = _CepheRuzgar.w, f = dot(kok.xz, float2(0.13, 0.09)), y = saturate((w.y - kok.y) / max(boy, 0.5));
        float s = (sin(t * 1.1 + f) * 0.6 + sin(t * 2.3 + f * 1.7) * 0.3 + 0.5) * y * y * 0.035 * boy; float k = sin(t * 6.1 + dot(w, float3(1.3, 2.1, 1.7))) * 0.05 * (u.x + u.y - 1);
        w.xz += _CepheRuzgar.xy * s * _CepheRuzgar.z; w += k * _CepheRuzgar.z * float3(0.6, 0.8, 0.5); return w;
    }
    V Yap(A i)
    {
        V o; UNITY_SETUP_INSTANCE_ID(i); float3 kok = TransformObjectToWorld(float3(0, 0, 0)); o.w = Salla(TransformObjectToWorld(i.p.xyz), kok, _Boy, i.u); o.n = TransformObjectToWorldNormal(i.n); o.u = i.u;
        float y = saturate((o.w.y - kok.y) / max(_Boy, 0.5)), r = length(o.w.xz - kok.xz) / max(_Boy * 0.36, 0.3); o.k = half2(lerp(0.30, 1, saturate(max(r, y * 1.15 - 0.12))), 0.86 + 0.28 * Rast(floor(kok.xz) * 0.037)); o.cs = 0; return o;
    }
    void Kes(float2 u) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, u).a - _Cutoff); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" } Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            V vert(A i) { V o = Yap(i); o.cs = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.u) * _BaseColor; clip(t.a - _Cutoff); half3 c = t.rgb * i.k.y * lerp(1, 0.72, _CepheIslak);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1)); float3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.w);
                half ao = i.k.x; half g = saturate(dot(n, l.direction) * 0.82 + 0.18); half gec = pow(saturate(dot(v, -normalize(l.direction + n * 0.35))), 4) * 0.9 + 0.12;
                half3 r = c * l.color * l.shadowAttenuation * (g * lerp(0.55, 1, ao) + half3(0.9, 1.05, 0.45) * gec * ao) + c * SampleSH(n) * ao;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs)); r *= f.indirectAmbientOcclusion;
                #endif
                r += l.color * l.shadowAttenuation * pow(saturate(dot(n, normalize(l.direction + v))), 24) * lerp(0.05, 0.22, _CepheIslak) * ao; return half4(r, 1);
            }
            ENDHLSL
        }
        Pass { Tags { "LightMode"="ShadowCaster" } ColorMask 0 HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment f
            V vert(A i) { V o = Yap(i); o.cs = GolgeKonumu(o.w, o.n); return o; }
            half4 f(V i) : SV_Target { Kes(i.u); return 0; }
            ENDHLSL }
        Pass { Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment f
            V vert(A i) { V o = Yap(i); o.cs = TransformWorldToHClip(o.w); return o; }
            half4 f(V i) : SV_Target { Kes(i.u); return i.cs.z; }
            ENDHLSL }
        Pass { Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment f
            V vert(A i) { V o = Yap(i); o.cs = TransformWorldToHClip(o.w); return o; }
            half4 f(V i) : SV_Target { Kes(i.u); return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
