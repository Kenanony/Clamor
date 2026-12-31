Shader "CepheArkasi/Arazi"
{
    Properties
    {
        _Renk("Harita rengi", 2D) = "gray" {}
        _Ayrinti("Toprak, kum, kaya, kabartı gücü", 2D) = "black" {}
        _AO("Ambient occlusion", 2D) = "white" {}
        _Cim("Çim", 2D) = "gray" {}
        _Toprak("Toprak", 2D) = "gray" {}
        _Kum("Kum", 2D) = "gray" {}
        _Kaya("Kaya", 2D) = "gray" {}
        _Kabarti("Displacement yüksekliği", Range(0,1)) = 0.34
        _NormalGuc("Normal gücü", Range(0,2)) = 1
        [HideInInspector] _Control("", 2D) = "red" {}
        [HideInInspector] _Splat0("", 2D) = "white" {}
    }
    HLSLINCLUDE
    #pragma target 4.6
    #include "Ortak.hlsl"
    TEXTURE2D(_DuzMaske); SAMPLER(sampler_DuzMaske); TEXTURE2D(_CukurMaske); SAMPLER(sampler_CukurMaske);
    TEXTURE2D(_Renk); SAMPLER(sampler_Renk); TEXTURE2D(_Ayrinti); SAMPLER(sampler_Ayrinti); TEXTURE2D(_AO);
    TEXTURE2D(_Cim); SAMPLER(sampler_Cim); TEXTURE2D(_Toprak); TEXTURE2D(_Kum); TEXTURE2D(_Kaya);
    CBUFFER_START(UnityPerMaterial)
        float4 _Renk_ST; float _Kabarti, _NormalGuc;
    CBUFFER_END
    #define BOY_CIM 0.36
    #define BOY_TOPRAK 0.105
    #define BOY_KUM 0.14
    #define BOY_KAYA 0.085

    float2 HaritaUV(float3 w) { return (w.xz + float2(700, 420)) / float2(1400, 1120); }
    // Yerel yükseklik: sınıfların kabartma haritaları ağırlıkla karışır.
    float Yukseklik(float2 p, float4 a, float lod)
    {
        float c = saturate(1 - a.x - a.y - a.z);
        return c * SAMPLE_TEXTURE2D_LOD(_Cim, sampler_Cim, p * BOY_CIM, lod).b * 0.45 + a.x * SAMPLE_TEXTURE2D_LOD(_Toprak, sampler_Cim, p * BOY_TOPRAK, lod).b
             + a.y * SAMPLE_TEXTURE2D_LOD(_Kum, sampler_Cim, p * BOY_KUM, lod).b * 0.35 + a.z * SAMPLE_TEXTURE2D_LOD(_Kaya, sampler_Cim, p * BOY_KAYA, lod).b * 1.9;
    }

    struct A { float4 p : POSITION; float3 n : NORMAL; };
    struct K { float3 w : INTERNALTESSPOS; float3 n : NORMAL; };
    struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
    K vert(A i) { K o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }

    struct F { float e[3] : SV_TessFactor; float i : SV_InsideTessFactor; };
    F sabit(InputPatch<K, 3> p)
    {
        F f; f.e[0] = Bol(p[1].w, p[2].w, 0.0016, 260); f.e[1] = Bol(p[2].w, p[0].w, 0.0016, 260); f.e[2] = Bol(p[0].w, p[1].w, 0.0016, 260);
        f.i = (f.e[0] + f.e[1] + f.e[2]) / 3; return f;
    }
    [domain("tri")][partitioning("fractional_odd")][outputtopology("triangle_cw")][outputcontrolpoints(3)][patchconstantfunc("sabit")]
    K hull(InputPatch<K, 3> p, uint i : SV_OutputControlPointID) { return p[i]; }

    void Kaydir(inout float3 w, float3 n)
    {
        float u = distance(w, _WorldSpaceCameraPos), s = 1 - smoothstep(170, 255, u); if (s <= 0 || _CepheMozaik < 1.5) return;
        float4 a = SAMPLE_TEXTURE2D_LOD(_Ayrinti, sampler_Ayrinti, HaritaUV(w), 0);
        w.y += (Yukseklik(w.xz, a, saturate(u / 90) * 3) - 0.42) * _Kabarti * a.a * s * (1 - SAMPLE_TEXTURE2D_LOD(_DuzMaske, sampler_DuzMaske, HaritaUV(w), 0).r);
    }
    V Yap(K a, K b, K c, float3 t) { V o; o.w = a.w * t.x + b.w * t.y + c.w * t.z; o.n = normalize(a.n * t.x + b.n * t.y + c.n * t.z); Kaydir(o.w, o.n); o.cs = 0; return o; }
    [domain("tri")] V domain(F f, OutputPatch<K, 3> p, float3 t : SV_DomainLocation) { V o = Yap(p[0], p[1], p[2], t); o.cs = TransformWorldToHClip(o.w); return o; }
    [domain("tri")] V golgeDomain(F f, OutputPatch<K, 3> p, float3 t : SV_DomainLocation) { V o = Yap(p[0], p[1], p[2], t); o.cs = GolgeKonumu(o.w, o.n); return o; }

    float3 Ayrinti(float3 w, float3 n, float4 a, out half lum, out half yuk)
    {
        float c = saturate(1 - a.x - a.y - a.z); float2 p = w.xz;
        half4 t = c * SAMPLE_TEXTURE2D(_Cim, sampler_Cim, p * BOY_CIM); t += a.x * SAMPLE_TEXTURE2D(_Toprak, sampler_Cim, p * BOY_TOPRAK); t += a.y * SAMPLE_TEXTURE2D(_Kum, sampler_Cim, p * BOY_KUM);
        // Dik yamaçta kaya dokusu uzamasın diye yandan okunur.
        float2 kp = lerp(p, abs(n.x) > abs(n.z) ? w.zy : w.xy, step(0.42, 1 - n.y)); half4 k = SAMPLE_TEXTURE2D(_Kaya, sampler_Cim, kp * BOY_KAYA); t += a.z * k;
        // İkinci, büyük ölçek tekrarı kırar.
        half4 b = SAMPLE_TEXTURE2D(_Kaya, sampler_Cim, p.yx * 0.017 + 0.37); lum = t.a * 2 * lerp(1, 0.72 + 0.56 * b.b, 0.55); yuk = t.b;
        float2 d = (t.xy * 2 - 1) * _NormalGuc * lerp(0.35, 1, a.a) + (b.xy * 2 - 1) * 0.12;
        return normalize(n + float3(d.x, 0, d.y));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry-100" "RenderType"="Opaque" "TerrainCompatible"="True" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i) : SV_Target
            {
                float2 uv = HaritaUV(i.w); half3 c = SAMPLE_TEXTURE2D(_Renk, sampler_Renk, uv).rgb; float4 a = SAMPLE_TEXTURE2D(_Ayrinti, sampler_Ayrinti, uv); half ao = SAMPLE_TEXTURE2D(_AO, sampler_Ayrinti, uv).r;
                // Bomba çukuru: taze toprak ve is, çimin yerini alır.
                float2 ck = SAMPLE_TEXTURE2D(_CukurMaske, sampler_CukurMaske, uv).rg; ck = saturate(ck * (0.75 + 0.5 * SAMPLE_TEXTURE2D(_Toprak, sampler_Cim, i.w.xz * 0.23).b)); a = lerp(a, float4(1, 0, 0, 1), ck.g); c = lerp(c, half3(0.205, 0.150, 0.100), ck.g * 0.88); c *= 1 - 0.62 * ck.r * ck.r;
                half lum, yuk; float3 n = Ayrinti(i.w, normalize(i.n), a, lum, yuk);
                float u = distance(i.w, _WorldSpaceCameraPos), yakin = 1 - smoothstep(300, 900, u);
                c *= lerp(1, lum, lerp(0.35, 0.95, yakin)); ao *= lerp(1, saturate(0.55 + 0.65 * yuk), yakin * a.a);
                // Islak toprak koyulaşır, çukurlarda su birikir.
                float gol = _CepheIslak * smoothstep(0.42, 0.18, yuk + (1 - n.y) * 3) * a.x; half p = 0.10 + 0.10 * a.z + 0.06 * a.y;
                c *= lerp(1, 0.62, _CepheIslak * (1 - 0.4 * a.z)); p = lerp(p, 0.52, _CepheIslak * 0.8); p = lerp(p, 0.93, gol); n = normalize(lerp(n, float3(0, 1, 0), gol));
                return CepheIsik(i.w, i.cs, n, c, p, 0, ao);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma hull hull
            #pragma domain golgeDomain
            #pragma fragment bos
            half4 bos(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma fragment bos
            half4 bos(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma fragment nor
            half4 nor(V i) : SV_Target { float4 a = SAMPLE_TEXTURE2D(_Ayrinti, sampler_Ayrinti, HaritaUV(i.w)); half l, y; return half4(Ayrinti(i.w, normalize(i.n), a, l, y), 0); }
            ENDHLSL
        }
    }
    Dependency "BaseMapShader" = "CepheArkasi/Arazi"
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
