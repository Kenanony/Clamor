Shader "CepheArkasi/Su"
{
    Properties { _Harita("Su dokusu", 2D) = "white" {} _Kabarti("Su normali", 2D) = "bump" {} _Dalga("Dalga", Range(0,2)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Su" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include "Ortak.hlsl"
            TEXTURE2D(_Harita); SAMPLER(sampler_Harita); TEXTURE2D(_Kabarti); SAMPLER(sampler_Kabarti);
            CBUFFER_START(UnityPerMaterial) float4 _Harita_ST; float _Dalga; CBUFFER_END
            struct A { float4 p : POSITION; float2 u : TEXCOORD0; };
            struct K { float3 w : INTERNALTESSPOS; float2 u : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 u : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float t : TEXCOORD3; };
            K vert(A i) { K o; o.w = TransformObjectToWorld(i.p.xyz); o.u = i.u; return o; }
            struct F { float e[3] : SV_TessFactor; float i : SV_InsideTessFactor; };
            float B(float3 a, float3 b) { float m = _CepheMozaik; if (m < 1.5) return 1; float u = distance((a + b) * 0.5, _WorldSpaceCameraPos); return clamp(distance(a, b) / max(0.006 * u, 0.45), 1, 32); }
            F sabit(InputPatch<K, 3> p) { F f; f.e[0] = B(p[1].w, p[2].w); f.e[1] = B(p[2].w, p[0].w); f.e[2] = B(p[0].w, p[1].w); f.i = (f.e[0] + f.e[1] + f.e[2]) / 3; return f; }
            [domain("tri")][partitioning("fractional_odd")][outputtopology("triangle_cw")][outputcontrolpoints(3)][patchconstantfunc("sabit")]
            K hull(InputPatch<K, 3> p, uint i : SV_OutputControlPointID) { return p[i]; }

            // Dört dalga üst üste: yükseklik ve eğim birlikte hesaplanır.
            float3 Dalga(float2 p, float g, out float3 n)
            {
                const float4 D[4] = { float4(0.86, 0.51, 0.16, 1.15), float4(-0.42, 0.91, 0.27, 1.55), float4(0.97, -0.24, 0.45, 2.1), float4(0.35, 0.94, 0.83, 2.9) }; const float G[4] = { 0.20, 0.11, 0.055, 0.028 };
                float3 o = 0; n = float3(0, 1, 0);
                for (int i = 0; i < 4; i++) { float f = dot(D[i].xy, p) * D[i].z + _Time.y * D[i].w, s, c; sincos(f, s, c); o.y += s * G[i]; o.xz += D[i].xy * c * G[i] * 0.7; n.xz -= D[i].xy * c * G[i] * D[i].z; }
                n.xz *= g; return o * g;
            }
            [domain("tri")] V domain(F f, OutputPatch<K, 3> p, float3 t : SV_DomainLocation)
            {
                V o; o.w = p[0].w * t.x + p[1].w * t.y + p[2].w * t.z; o.u = p[0].u * t.x + p[1].u * t.y + p[2].u * t.z; float a = SAMPLE_TEXTURE2D_LOD(_Harita, sampler_Harita, o.u, 0).a;
                float g = _Dalga * smoothstep(0.35, 0.95, a) * (1 + _CepheRuzgar.z * 0.6) * (1 - smoothstep(500, 1100, distance(o.w, _WorldSpaceCameraPos))); float3 d = Dalga(o.w.xz, g, o.n); o.w += d; o.t = d.y; o.cs = TransformWorldToHClip(o.w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Harita, sampler_Harita, i.u); clip(c.a - 0.004); float uz = distance(_WorldSpaceCameraPos, i.w), t = _Time.y;
                float2 p = i.w.xz; float2 e = (SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, p * 0.045 + t * float2(0.013, 0.008)).xy + SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, p * 0.13 - t * float2(0.021, 0.027)).yx + SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, p.yx * 0.011 + t * 0.004).xy * 0.8 - 1.4);
                float g = lerp(0.05, 0.17, saturate(_Dalga)) * (1 + _CepheRuzgar.z * 0.35); float3 n = normalize(i.n + float3(e.x, 0, e.y) * g * lerp(1, 0.45, saturate(uz / 900)));
                float3 b = normalize(_WorldSpaceCameraPos - i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1)); float gol = lerp(0.35, 1, l.shadowAttenuation);
                float fr = 0.02 + 0.98 * pow(1 - saturate(dot(n, b)), 5); float3 yv = reflect(-b, n); yv.y = abs(yv.y); float gs, gc; sincos(-_GokAci, gs, gc); yv.xz = float2(yv.x * gc + yv.z * gs, yv.z * gc - yv.x * gs); half3 gok = GlossyEnvironmentReflection(yv, 0.22, 1) * 0.72;
                // Dalga sırtında ışık suyun içinden geçer; tepe kırılınca köpük olur.
                half3 r = c.rgb * (l.color * saturate(l.direction.y) * 0.40 * gol + SampleSH(float3(0, 1, 0)) * 0.55); r += half3(0.03, 0.11, 0.10) * l.color * saturate(i.t * 2.2) * gol * 0.35;
                r = lerp(r, gok, saturate(fr)); float ps = pow(saturate(dot(n, normalize(l.direction + b))), 420); r += l.color * ps * 3.2 * gol;
                float kop = smoothstep(0.34, 0.56, i.t + e.x * 0.30) * saturate(_Dalga) * 0.42; r = lerp(r, (l.color * 0.5 * gol + 0.25) * 0.9, kop);
                return half4(r, saturate(c.a + fr * 0.5 + kop));
            }
            ENDHLSL
        }
    }
}
