using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CepheArkasi.Oyun
{
    /// <summary>Oyunun kendi görüntü ayarını yükler, projenin ortak ayarına dokunmaz. Kalite: 0 düşük, 1 orta, 2 yüksek.</summary>
    public sealed class GoruntuAyari : MonoBehaviour
    {
        public static readonly string[] Adlar = { "Düşük", "Orta", "Yüksek" };
        static bool degisti, yuklendi, gecici; static int golge, ayrinti, kenar, olcek; static bool ortam;
        /// <summary>Çizim çözünürlüğü yüzdeleri.</summary>
        public static readonly int[] Olcekler = { 70, 85, 100 };

        static void Yukle()
        {
            if (yuklendi) return; yuklendi = true; int s = Mathf.Clamp(PlayerPrefs.GetInt("clamor_grafik", 2), 0, 2); Hazir(s);
            golge = Mathf.Clamp(PlayerPrefs.GetInt("clamor_g_golge", golge), 0, 2); ayrinti = Mathf.Clamp(PlayerPrefs.GetInt("clamor_g_ayrinti", ayrinti), 0, 2); kenar = Mathf.Clamp(PlayerPrefs.GetInt("clamor_g_kenar", kenar), 0, 2); olcek = Mathf.Clamp(PlayerPrefs.GetInt("clamor_g_olcek", olcek), 0, 2); ortam = PlayerPrefs.GetInt("clamor_g_ortam", ortam ? 1 : 0) == 1;
        }
        static void Hazir(int s) { golge = ayrinti = s; kenar = 2; olcek = s == 0 ? 1 : 2; ortam = s > 0; }
        static void Yaz() { degisti = true; if (gecici || Oturum.KayitKapali) return; PlayerPrefs.SetInt("clamor_g_golge", golge); PlayerPrefs.SetInt("clamor_g_ayrinti", ayrinti); PlayerPrefs.SetInt("clamor_g_kenar", kenar); PlayerPrefs.SetInt("clamor_g_olcek", olcek); PlayerPrefs.SetInt("clamor_g_ortam", ortam ? 1 : 0); PlayerPrefs.Save(); }

        public static int Golge { get { Yukle(); return golge; } set { Yukle(); golge = value; Yaz(); } }
        public static int Ayrinti { get { Yukle(); return ayrinti; } set { Yukle(); ayrinti = value; Yaz(); } }
        public static int Kenar { get { Yukle(); return kenar; } set { Yukle(); kenar = value; Yaz(); } }
        public static int Olcek { get { Yukle(); return olcek; } set { Yukle(); olcek = value; Yaz(); } }
        public static bool OrtamGolgesi { get { Yukle(); return ortam; } set { Yukle(); ortam = value; Yaz(); } }
        /// <summary>Hazır ayar; tek tek değiştirilmişse -1.</summary>
        public static int Seviye
        {
            get { Yukle(); for (int s = 0; s < 3; s++) if (golge == s && ayrinti == s && kenar == 2 && olcek == (s == 0 ? 1 : 2) && ortam == s > 0) return s; return -1; }
            set { Yukle(); Hazir(Mathf.Clamp(value, 0, 2)); Yaz(); }
        }
        /// <summary>Denemede kaliteyi oyuncunun ayarını değiştirmeden seçer.</summary>
        public static void Gecici(int s) { gecici = true; Seviye = s; }

        RenderPipelineAsset eski; UniversalRenderPipelineAsset kopya; CepheKamerasi k; bool kameraBekliyor;

        void OnEnable()
        {
            eski = QualitySettings.renderPipeline; var o = GetComponent<OyunYoneticisi>(); var a = o != null && o.varliklar.goruntu != null ? o.varliklar.goruntu : GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (a == null) return;
            kopya = Instantiate(a); kopya.name = a.name + " (oyun)"; Uygula(); QualitySettings.renderPipeline = kopya;
        }

        void Uygula()
        {
            Yukle(); degisti = false; kopya.mainLightShadowmapResolution = golge == 0 ? 2048 : 4096; kopya.shadowCascadeCount = golge == 2 ? 4 : 2; kopya.cascade2Split = 0.3f; kopya.cascade4Split = new Vector3(0.09f, 0.24f, 0.52f);
            kopya.shadowDepthBias = 1f; kopya.shadowNormalBias = 0.6f; kopya.renderScale = Olcekler[olcek] / 100f; Shader.SetGlobalFloat("_CepheMozaik", ayrinti == 0 ? 0f : ayrinti == 1 ? 7f : 15f);
            Ozellik("ScreenSpaceAmbientOcclusion", ortam); kameraBekliyor = true;
        }

        void Ozellik(string ad, bool acik) { foreach (var d in kopya.rendererDataList) if (d != null) foreach (var f in d.rendererFeatures) if (f != null && f.GetType().Name == ad) f.SetActive(acik); }

        void OnDisable() { if (kopya == null) return; Ozellik("ScreenSpaceAmbientOcclusion", true); QualitySettings.renderPipeline = eski; Destroy(kopya); }

        void LateUpdate()
        {
            if (kopya == null) return; if (degisti) Uygula(); if (k == null) k = FindAnyObjectByType<CepheKamerasi>(); if (k == null) return;
            if (kameraBekliyor) { kameraBekliyor = false; k.GetComponent<Camera>().GetUniversalAdditionalCameraData().antialiasing = kenar == 0 ? AntialiasingMode.None : kenar == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
            float u = Mathf.Clamp(k.transform.position.y * 2.6f + 170f, 240f, 2700f); if (Mathf.Abs(kopya.shadowDistance - u) > 15f) kopya.shadowDistance = u;
        }
    }
}
