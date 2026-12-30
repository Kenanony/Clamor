using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CepheArkasi.Oyun
{
    /// <summary>Oyunun kendi görüntü ayarını yükler, projenin ortak ayarına dokunmaz. Kalite: 0 düşük, 1 orta, 2 yüksek.</summary>
    public sealed class GoruntuAyari : MonoBehaviour
    {
        public static readonly string[] Adlar = { "Düşük", "Orta", "Yüksek" };
        static int sv = -1;
        public static int Seviye { get { if (sv < 0) sv = PlayerPrefs.GetInt("clamor_grafik", 2); return sv; } set { sv = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("clamor_grafik", sv); degisti = true; } }
        static bool degisti;
        /// <summary>Denemede kaliteyi oyuncunun ayarını değiştirmeden seçer.</summary>
        public static void Gecici(int s) { sv = Mathf.Clamp(s, 0, 2); degisti = true; }

        RenderPipelineAsset eski; UniversalRenderPipelineAsset kopya; CepheKamerasi k;

        void OnEnable()
        {
            eski = QualitySettings.renderPipeline; var o = GetComponent<OyunYoneticisi>(); var a = o != null && o.varliklar.goruntu != null ? o.varliklar.goruntu : GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (a == null) return;
            kopya = Instantiate(a); kopya.name = a.name + " (oyun)"; Uygula(); QualitySettings.renderPipeline = kopya;
        }

        void Uygula()
        {
            degisti = false; int s = Seviye; kopya.mainLightShadowmapResolution = s == 0 ? 2048 : 4096; kopya.shadowCascadeCount = s == 0 ? 2 : 4; kopya.cascade2Split = 0.3f; kopya.cascade4Split = new Vector3(0.09f, 0.24f, 0.52f);
            kopya.shadowDepthBias = 1f; kopya.shadowNormalBias = 0.6f; kopya.renderScale = s == 0 ? 0.85f : 1f; Shader.SetGlobalFloat("_CepheMozaik", s == 0 ? 0f : s == 1 ? 7f : 15f);
            Ozellik("ScreenSpaceAmbientOcclusion", s > 0);
        }

        void Ozellik(string ad, bool acik) { foreach (var d in kopya.rendererDataList) if (d != null) foreach (var f in d.rendererFeatures) if (f != null && f.GetType().Name == ad) f.SetActive(acik); }

        void OnDisable() { if (kopya == null) return; Ozellik("ScreenSpaceAmbientOcclusion", true); QualitySettings.renderPipeline = eski; Destroy(kopya); }

        void LateUpdate()
        {
            if (kopya == null) return; if (degisti) Uygula(); if (k == null) k = FindAnyObjectByType<CepheKamerasi>(); if (k == null) return;
            float u = Mathf.Clamp(k.transform.position.y * 2.6f + 170f, 240f, 2000f); if (Mathf.Abs(kopya.shadowDistance - u) > 15f) kopya.shadowDistance = u;
        }
    }
}
