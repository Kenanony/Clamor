Shader "CepheArkasi/Ot"
{
    // GPU instancing: her tutamın yeri, boyu ve rengi köşe gölgelendiricide hesaplanır; işlemciye yük binmez.
    Properties { _Renk("Harita rengi", 2D) = "gray" {} _Ayrinti("Sınıflar", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest-10" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include "Ortak.hlsl"
            TEXTURE2D(_Renk); SAMPLER(sampler_Renk); TEXTURE2D(_Ayrinti); SAMPLER(sampler_Ayrinti);
            TEXTURE2D(_OtYukseklik); SAMPLER(sampler_OtYukseklik); TEXTURE2D(_OtTemiz); SAMPLER(sampler_OtTemiz);
            CBUFFER_START(UnityPerMaterial) float4 _Renk_ST; CBUFFER_END
            float4 _OtMerkez;  // xz merkez, y aralık, w yarı kenar (hücre)
            struct A { float3 p : POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; uint id : SV_InstanceID; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; };
            float Yer(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_OtYukseklik, sampler_OtYukseklik, uv, 0).r * 2 * 92 - 12; }
            V vert(A i)
            {
                V o = (V)0; uint en = (uint)(_OtMerkez.w * 2); float2 h = float2(i.id % en, i.id / en) - _OtMerkez.w; float2 hc = floor(_OtMerkez.xz / _OtMerkez.y) + h;
                float r1 = Rast(hc * 0.0137 + 3.1), r2 = Rast(hc * 0.0193 + 7.7), r3 = Rast(hc * 0.0271 + 1.3); float2 p = (hc + float2(r1, r2)) * _OtMerkez.y;
                float2 uv = (p + float2(700, 420)) / float2(1400, 1120); float4 a = SAMPLE_TEXTURE2D_LOD(_Ayrinti, sampler_Ayrinti, uv, 0); half3 renk = SAMPLE_TEXTURE2D_LOD(_Renk, sampler_Renk, uv, 0).rgb;
                float y = Yer(uv), e = 1.4 / 1400, dx = Yer(uv + float2(e, 0)) - Yer(uv - float2(e, 0)), dz = Yer(uv + float2(0, e)) - Yer(uv - float2(0, e));
                float cim = saturate(1 - a.x - a.y - a.z), lum = dot(renk, 0.333), ekin = saturate((renk.r - renk.g * 0.99) * 9) * saturate((lum - 0.17) * 9) * a.x;
                float u = distance(float3(p.x, y, p.y), _WorldSpaceCameraPos), sinir = _OtMerkez.w * _OtMerkez.y; float2 md = abs(p - _OtMerkez.xz) / sinir; float kenar = 1 - smoothstep(0.72, 1.0, max(md.x, md.y));
                float var = max(cim, max(ekin, a.x * 0.22)) * a.a; float boy = (0.30 + 0.42 * r3) * lerp(0.75, 1.75, ekin) * kenar;
                if (r2 > var * 1.15 || y < 0.7 || uv.x < 0.002 || uv.y < 0.002 || uv.x > 0.998 || uv.y > 0.998 || boy < 0.05 || abs(dx) + abs(dz) > 3.4 || SAMPLE_TEXTURE2D_LOD(_OtTemiz, sampler_OtTemiz, uv, 0).r > 0.4) { o.cs = float4(0, 0, -10, 1); return o; }
                float s, c; sincos(r1 * 6.283, s, c); float3 q = i.p; q.xz = float2(q.x * c - q.z * s, q.x * s + q.z * c) * (0.8 + 0.5 * r3); q.y *= boy;
                // Rüzgâr dalgası tarlayı baştan başa geçer.
                float t = _CepheRuzgar.w; float d = sin(dot(p, _CepheRuzgar.xy) * 0.16 - t * 2.1) * 0.5 + 0.5, k = sin(t * 5.3 + r1 * 20) * 0.25; float egim = (0.10 + d * 0.42 + k * 0.2) * _CepheRuzgar.z * i.u.y * i.u.y * boy;
                q.xz += _CepheRuzgar.xy * egim; q.y -= egim * 0.35;
                o.w = float3(p.x, y - 0.03, p.y) + q; float3 yn = normalize(float3(-dx, 2.8, -dz)); float3 bn = i.n; bn.xz = float2(bn.x * c - bn.z * s, bn.x * s + bn.z * c); o.n = normalize(yn * 1.7 + bn * 0.55);
                half3 uc = lerp(renk * half3(1.30, 1.34, 1.0), renk * half3(1.42, 1.30, 0.95), ekin) * (0.85 + 0.4 * r3); o.c = half4(lerp(renk * 0.62, uc, i.u.y), i.u.y); o.cs = TransformWorldToHClip(o.w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1)); float3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.w);
                half3 c = i.c.rgb * lerp(1, 0.7, _CepheIslak); half g = saturate(dot(n, l.direction)); half gec = pow(saturate(dot(v, -l.direction)), 3) * 0.7 + 0.18;
                half3 r = c * (l.color * l.shadowAttenuation * (g + gec * i.c.a * 0.8) + SampleSH(n) * lerp(0.45, 1, i.c.a));
                return half4(r, 1);
            }
            ENDHLSL
        }
    }
}
