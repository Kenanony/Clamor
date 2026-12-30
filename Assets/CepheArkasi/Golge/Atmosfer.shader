Shader "CepheArkasi/Atmosfer"
{
    // Atmosferik saçılma: mavi ışık (Rayleigh) her yöne, puslu ışık (Mie) güneş yönüne saçılır; pus vadide yoğundur.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Atmosfer"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _AtmGunes, _AtmRenk, _AtmGok, _AtmAyar; // yön; güneş rengi; gök rengi; x Rayleigh, y Mie, z pus tavanı (m), w açık mı
            float Kalinlik(float h0, float dy, float u, float H) { float k = dy / H; return exp(-max(h0, 0) / H) * (abs(k) > 1e-3 ? (1 - exp(-k)) / k : 1) * u; }
            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord); if (_AtmAyar.w < 0.5) return c;
                float z = SampleSceneDepth(i.texcoord); bool gok = z <= 1e-6; float3 w = ComputeWorldSpacePosition(i.texcoord, max(z, 1e-6), UNITY_MATRIX_I_VP); float3 g = _WorldSpaceCameraPos, d = w - g; float u = length(d); d /= u; if (gok) u = 9000;
                float r = Kalinlik(g.y, d.y * u, u, 900), m = Kalinlik(g.y, d.y * u, u, _AtmAyar.z);
                float3 br = float3(0.20, 0.45, 1.0) * _AtmAyar.x, bm = _AtmAyar.y * float3(0.96, 1.0, 1.06); float3 t = br * r + bm * m, gecen = exp(-t);
                float mu = dot(d, _AtmGunes.xyz), fr = 0.0597 * (1 + mu * mu), q = 0.72, fm = 0.0796 * (1 - q * q) / pow(1 + q * q - 2 * q * mu, 1.5);
                float3 sac = (_AtmRenk.rgb * (br * r * fr + bm * m * fm) * 6.5 + _AtmGok.rgb * (br * r * 0.8 + bm * m)) / max(t, 1e-6); if (gok) gecen = lerp(1, gecen, 0.55);
                return half4(c.rgb * gecen + sac * (1 - gecen), c.a);
            }
            ENDHLSL
        }
    }
}
