Shader "CepheArkasi/Duman"
{
    // Kare kare akan, güneşle aydınlanan yumuşak parçacık. Dokuda RG normal, B ısı, A yoğunluk.
    Properties { _BaseMap("Kareler", 2D) = "white" {} _Isi("Ateş parlaklığı", Float) = 0 _Yumusak("Yumuşaklık (m)", Float) = 3 _Sade("Sade benek", Float) = 0 [HideInInspector] _Src("", Float) = 5 [HideInInspector] _Dst("", Float) = 10 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Ortak.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float _Isi, _Yumusak, _Sade, _Src, _Dst; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 u : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 u : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.c = i.c; o.u = i.u; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.u); if (_Sade > 0.5) t = half4(0.5, 0.5, 1, t.a); half a = t.a * i.c.a;
                float2 s = GetNormalizedScreenSpaceUV(i.cs); float z = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams), k = i.cs.w; a *= saturate((z - k) / _Yumusak); clip(a - 0.003);
                float3 sag = UNITY_MATRIX_V[0].xyz, yuk = UNITY_MATRIX_V[1].xyz, on = UNITY_MATRIX_V[2].xyz; float2 q = t.xy * 2 - 1; float3 n = normalize(sag * q.x + yuk * q.y + on * sqrt(saturate(1 - dot(q, q)) + 0.05));
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); half g = saturate(dot(n, l.direction) * 0.6 + 0.4), gec = pow(saturate(dot(-GetWorldSpaceNormalizeViewDir(i.w), l.direction)), 6) * (1 - t.a) * 1.5;
                half3 r = i.c.rgb * (l.color * lerp(0.45, 1, l.shadowAttenuation) * (g * 0.62 + gec) + SampleSH(n) * 0.9);
                // Isı: koyu kırmızıdan beyaz-sarıya; 1'in üstündeki değer bloom'u besler.
                half h = _Sade > 0.5 ? 1 : t.b; half3 at = i.c.rgb * lerp(half3(1, 0.17, 0.02), half3(1, 0.70, 0.30), saturate(h * 1.2)) * pow(h, 1.5) * _Isi; if (_Isi > 0.01 && _Dst < 2) r = at; else r += at;
                return half4(r, a);
            }
            ENDHLSL
        }
    }
}
