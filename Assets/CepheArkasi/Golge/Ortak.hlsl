#ifndef CEPHE_ORTAK
#define CEPHE_ORTAK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Bütün sahne için GrafikYoneticisi tarafından verilir.
float4 _CepheRuzgar;   // xy yön, z güç, w zaman
float _GokAci;         // HDRI dönüşü
float _CepheIslak;     // 0 kuru, 1 sırılsıklam
float _CepheMozaik;    // en çok bölünme; 0 kapalı
float3 _LightDirection;

float Rast(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

/// Işık: güneş, gölge, ek ışıklar, gök yansıması ve ambient occlusion birlikte.
half4 CepheIsik(float3 w, float4 cs, half3 n, half3 renk, half puruzsuz, half metal, half ao)
{
    InputData d = (InputData)0; SurfaceData s = (SurfaceData)0;
    d.positionWS = w; d.positionCS = cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(w);
    d.shadowCoord = TransformWorldToShadowCoord(w); d.bakedGI = SampleSH(n); d.shadowMask = half4(1, 1, 1, 1);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    s.albedo = renk; s.smoothness = puruzsuz; s.metallic = metal; s.occlusion = ao; s.alpha = 1; s.normalTS = half3(0, 0, 1);
    return UniversalFragmentPBR(d, s);
}

float4 GolgeKonumu(float3 w, float3 n)
{
    float4 p = TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection));
    return ApplyShadowClamping(p);
}

/// Kenar başına bölünme: iki uçtan aynı sonuç çıkar, bu yüzden parçalar arasında yarık oluşmaz.
float Bol(float3 a, float3 b, float hedef, float uzak)
{
    if (_CepheMozaik < 1.5) return 1;
    float3 o = (a + b) * 0.5; float u = distance(o, _WorldSpaceCameraPos); if (u > uzak) return 1;
    float t = distance(a, b) / max(hedef * u, 0.001); return clamp(lerp(t, 1, smoothstep(uzak * 0.6, uzak, u)), 1, _CepheMozaik);
}
#endif
