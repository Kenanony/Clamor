Shader "CepheArkasi/Su"
{
    Properties { _Harita("Su dokusu", 2D) = "white" {} _Harita2("Durgunluk, kıyı uzaklığı, gürültü", 2D) = "black" {} _Kopuk("Köpük", 2D) = "black" {} _Kabarti("Su normali", 2D) = "bump" {} _Dalga("Dalga", Range(0,2)) = 1 }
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
            TEXTURE2D(_Harita); SAMPLER(sampler_Harita); TEXTURE2D(_Kabarti); SAMPLER(sampler_Kabarti); TEXTURE2D(_Harita2); SAMPLER(sampler_Harita2); TEXTURE2D(_Kopuk); SAMPLER(sampler_Kopuk);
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

            // Sekiz yönlü dalga. Genlik ve evre yer yer değişir: dalgalar gruplar hâlinde gelir, aynı desen tekrar etmez.
            static const float4 D[8] = { float4(0.86, 0.51, 0.115, 1.02), float4(0.62, 0.78, 0.175, 1.31), float4(0.98, 0.17, 0.262, 1.60), float4(0.31, 0.95, 0.40, 1.98), float4(0.92, -0.39, 0.60, 2.43), float4(0.70, 0.71, 0.88, 2.94), float4(-0.22, 0.975, 1.27, 3.53), float4(0.995, 0.10, 1.83, 4.24) };
            static const float G[8] = { 0.21, 0.155, 0.115, 0.078, 0.050, 0.033, 0.021, 0.013 };
            float3 Gurultu(float2 p, float lod) { return SAMPLE_TEXTURE2D_LOD(_Kopuk, sampler_Kopuk, p, lod).rgb; }
            float3 Dalga(float2 p, float g, out float3 n, out float kir)
            {
                float t = _Time.y; float a1 = Gurultu(p * 0.0021 + t * 0.0011, 3).b, a2 = Gurultu(p.yx * 0.0047 - t * 0.0017, 3).b, a3 = Gurultu(p * 0.0093 + 0.4, 3).b; p += (float2(a2, a3) - 0.5) * 26;
                float3 o = 0; n = float3(0, 1, 0); kir = 0; float w[8] = { a1, a2, 1 - a1, a3, 1 - a2, a1, 1 - a3, a2 };
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float k = G[i] * (0.25 + 1.6 * w[i]), f = dot(D[i].xy, p) * D[i].z + t * D[i].w + w[(i + 3) % 8] * 9, s, c; sincos(f, s, c);
                    float q = s * 0.5 + 0.5; o.y += (q * q * 1.6 - 0.6) * k; o.xz += D[i].xy * c * k * 0.75; n.xz -= D[i].xy * c * k * D[i].z * (0.55 + q * 1.1); kir += q * q * k * D[i].z;
                }
                n.xz *= g; kir *= g; return o * g;
            }
            // Dalganın yerel gücü: durgun göl düz, nehir kıpırtılı, açık deniz tam; kıyıya yaklaşınca sönümlenir.
            float Guc(float2 u, float a, out float4 h) { h = SAMPLE_TEXTURE2D_LOD(_Harita2, sampler_Harita2, u, 0); return (1 - smoothstep(0.35, 0.85, h.r)) * smoothstep(0.35, 0.95, a) * lerp(0.35, 1, smoothstep(0.05, 0.75, h.g)); }

            [domain("tri")] V domain(F f, OutputPatch<K, 3> p, float3 t : SV_DomainLocation)
            {
                V o; o.w = p[0].w * t.x + p[1].w * t.y + p[2].w * t.z; o.u = p[0].u * t.x + p[1].u * t.y + p[2].u * t.z; float a = SAMPLE_TEXTURE2D_LOD(_Harita, sampler_Harita, o.u, 0).a; float4 h; float yer = Guc(o.u, a, h), kir;
                float g = _Dalga * yer * (1 + _CepheRuzgar.z * 0.7) * (1 - smoothstep(600, 1300, distance(o.w, _WorldSpaceCameraPos))); float3 d = Dalga(o.w.xz, g, o.n, kir); o.w += d; o.t = d.y; o.cs = TransformWorldToHClip(o.w); return o;
            }

            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Harita, sampler_Harita, i.u); clip(c.a - 0.004); float uz = distance(_WorldSpaceCameraPos, i.w), t = _Time.y; float2 p = i.w.xz; float4 h; float yer = Guc(i.u, c.a, h), gol = smoothstep(0.82, 0.97, h.r), nehir = smoothstep(0.35, 0.7, h.r) * (1 - gol), ruz = _CepheRuzgar.z;
                float3 n0; float kir; Dalga(p, _Dalga * yer * (1 + ruz * 0.7), n0, kir);
                // Üç ölçekte çırpıntı; büyük ölçekli gürültüyle bükülür ki uzaktan döşeme görünmesin.
                float2 bk = (SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.0033 + t * 0.0009).bb - 0.5) * 0.35; float2 q1 = p * 0.021 + bk, q2 = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) * 0.063 - bk, q3 = float2(p.x * 0.5 + p.y * 0.866, -p.x * 0.866 + p.y * 0.5) * 0.19;
                float2 e = (SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, q1 + t * float2(0.009, 0.006)).xy - 0.5) * 1.1 + (SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, q2 - t * float2(0.016, 0.021)).xy - 0.5) + (SAMPLE_TEXTURE2D(_Kabarti, sampler_Kabarti, q3 + t * float2(0.034, -0.028)).xy - 0.5) * 0.7 * saturate(1.4 - uz / 260);
                // Rüzgâr lekeleri: suyun bir yeri parlak ve düz, bir yeri pürüzlü.
                float leke = smoothstep(0.32, 0.68, SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.0014 + t * float2(0.0016, 0.0011)).b); float g = lerp(0.10, 0.27, leke) * (1 + ruz * 0.5) * saturate(_Dalga + 0.35); g = lerp(g, 0.075, nehir); g = lerp(g, 0.012 + ruz * 0.018, gol);
                float3 n = normalize(n0 + float3(e.x, 0, e.y) * g * lerp(1, 0.35, saturate(uz / 1100)));
                float3 b = normalize(_WorldSpaceCameraPos - i.w); Light l = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1)); float gl = lerp(0.35, 1, l.shadowAttenuation);
                float fr = 0.02 + 0.98 * pow(1 - saturate(dot(n, b)), 5); fr *= lerp(1, 0.72, saturate(uz / 1400) * (1 - gol)); float3 yv = reflect(-b, n); yv.y = abs(yv.y) + 0.02; float gs, gc; sincos(-_GokAci, gs, gc); yv.xz = float2(yv.x * gc + yv.z * gs, yv.z * gc - yv.x * gs); half3 gok = GlossyEnvironmentReflection(yv, lerp(0.10 + 0.25 * leke, 0.04, gol), 1) * 0.74;
                // Derinlikle kararan gövde rengi; sırtta güneş suyun içinden geçer, durgun göl daha koyu ve berraktır.
                half3 isik = l.color * saturate(l.direction.y) * 0.40 * gl + SampleSH(float3(0, 1, 0)) * 0.55; half3 r = c.rgb * lerp(1, half3(0.62, 0.74, 0.80), saturate(h.g * 0.9) * (1 - h.r)) * lerp(1, 0.72, gol) * lerp(0.88, 1.12, SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.0027).b) * isik;
                float sac = pow(saturate(dot(b, -normalize(l.direction + n * 0.35)) * 0.5 + 0.5), 2); r += half3(0.02, 0.13, 0.115) * l.color * saturate(i.t * 1.6 + 0.1) * gl * (0.18 + 0.5 * sac) * yer;
                r = lerp(r, gok, saturate(fr)); float hz = max(0, dot(n, normalize(l.direction + b))); r += l.color * (pow(hz, 520) * 4.2 + pow(hz, 90) * 0.10) * gl;

                // ---- Köpük: kırılan sırtlar, rüzgâr çizgileri, kıyıya vuran dalga. Hepsi gürültüyle doğar ve dağılır.
                float3 k1 = SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.052 + e * 0.03 + t * 0.004).rgb, k2 = SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, float2(p.y, -p.x) * 0.021 + bk - t * 0.003).rgb; float bol = SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.0061 + float2(t * 0.0042, -t * 0.0031)).b, bol2 = SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p.yx * 0.0137 - t * 0.0053).b;
                float dok = saturate(k1.r * 0.75 + k2.r * 0.55 + (k1.g - 0.5) * 0.7), esik = lerp(0.335, 0.215, saturate(ruz * 0.7)) + (0.5 - bol) * 0.30 + (0.5 - bol2) * 0.14;
                float sirt = smoothstep(esik, esik + 0.09, kir) * smoothstep(0.30, 0.75, dok + kir * 0.6); float iz = smoothstep(esik - 0.10, esik + 0.05, kir) * smoothstep(0.62, 1.0, dok) * 0.38;
                float kiy = h.g * 40, vur = 0; { float3 kg = SAMPLE_TEXTURE2D(_Kopuk, sampler_Kopuk, p * 0.012).rgb; float f = kiy * 0.62 + t * 0.55 + kg.b * 3.2 + bol2 * 2.2; float bant = pow(saturate(sin(f) * 0.5 + 0.5), 7); vur = bant * smoothstep(8 + 5 * bol, 1.2, kiy) * smoothstep(0.42, 0.85, dok + 0.22 * bant) * smoothstep(0.38, 0.60, bol2 * 0.6 + kg.b * 0.4) + smoothstep(2.6 + 1.6 * sin(t * 0.55 + kg.b * 14), 0.2, kiy) * smoothstep(0.35, 0.75, dok) * 0.8; vur *= 1 - smoothstep(0.2, 0.6, h.r); }
                float kop = saturate(sirt * 0.85 + iz * yer + vur) * saturate(_Dalga) * lerp(1, 0.55, saturate(uz / 900));
                half3 kr = (l.color * 0.62 * gl * saturate(n.y * 0.6 + dot(n, l.direction) * 0.5) + SampleSH(n) * 0.75) * half3(0.92, 0.96, 0.97); r = lerp(r, kr, kop * (0.72 + 0.28 * k1.g));
                float ort = lerp(c.a, saturate(c.a * 1.06), 1 - gol); return half4(r, saturate(ort + fr * 0.5 + kop));
            }
            ENDHLSL
        }
    }
}
