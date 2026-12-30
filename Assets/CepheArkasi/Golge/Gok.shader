Shader "CepheArkasi/Gok"
{
    // İki HDRI arasında yumuşak geçiş yapan gökyüzü.
    Properties { [NoScaleOffset] _A("HDRI A", Cube) = "grey" {} [NoScaleOffset] _B("HDRI B", Cube) = "grey" {} _Gecis("Geçiş", Range(0,1)) = 0 _Aci("Dönüş", Float) = 0 _Isik("Parlaklık", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_A); SAMPLER(sampler_A); TEXTURECUBE(_B); SAMPLER(sampler_B); float _Gecis, _Aci, _Isik;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); float s, c; sincos(radians(-_Aci), s, c); o.d = float3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c); return o; }
            half4 frag(V i) : SV_Target { return half4(lerp(SAMPLE_TEXTURECUBE_LOD(_A, sampler_A, i.d, 0).rgb, SAMPLE_TEXTURECUBE_LOD(_B, sampler_B, i.d, 0).rgb, _Gecis) * _Isik, 1); }
            ENDHLSL
        }
    }
}
