using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Genel, müzik ve efekt sesi.</summary>
    public static class SesAyari
    {
        static readonly Dictionary<string, float> gecici = new Dictionary<string, float>();
        static float Al(string k, float v) => gecici.TryGetValue(k, out float d) ? d : gecici[k] = Mathf.Clamp01(PlayerPrefs.GetFloat(k, v));
        static void Ver(string k, float d) { gecici[k] = Mathf.Clamp01(d); if (!Oturum.KayitKapali) PlayerPrefs.SetFloat(k, gecici[k]); }
        public static float Genel { get => Al("clamor_ses", 0.8f); set { Ver("clamor_ses", value); Uygula(); } }
        public static float Muzik { get => Al("clamor_ses_muzik", 1f); set => Ver("clamor_ses_muzik", value); }
        public static float Efekt { get => Al("clamor_ses_efekt", 1f); set => Ver("clamor_ses_efekt", value); }
        public static void Uygula() => AudioListener.volume = Genel;
        public static void Varsayilan() { Genel = 0.8f; Muzik = Efekt = 1f; }
    }

    /// <summary>Ekran türü, boyutu, dikey eşitleme ve kare sınırı. Seçim kaydedilir, oyun açılırken uygulanır.</summary>
    public static class EkranAyari
    {
        public static readonly int[] Kareler = { 30, 60, 120, 0 };
        static bool yuklendi, tam, esit; static int en, boy, kare;
        static Vector2Int Masaustu => new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);

        static bool DenemeMi => Array.IndexOf(Environment.GetCommandLineArgs(), "-deneme") >= 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Basla() { yuklendi = false; if (DenemeMi || Application.isEditor) return; Yukle(); Boyutla(); Hizla(); }

        static void Yukle()
        {
            if (yuklendi) return; yuklendi = true; var m = Masaustu; tam = PlayerPrefs.GetInt("clamor_e_tam", 1) == 1; esit = PlayerPrefs.GetInt("clamor_e_esit", 1) == 1; kare = PlayerPrefs.GetInt("clamor_e_kare", 0); if (Array.IndexOf(Kareler, kare) < 0) kare = 0;
            en = PlayerPrefs.GetInt("clamor_e_en", m.x); boy = PlayerPrefs.GetInt("clamor_e_boy", m.y); if (en < 960 || boy < 540 || en > m.x || boy > m.y) { en = m.x; boy = m.y; }
        }
        static void Yaz() { if (Oturum.KayitKapali || Application.isEditor) return; PlayerPrefs.SetInt("clamor_e_tam", tam ? 1 : 0); PlayerPrefs.SetInt("clamor_e_esit", esit ? 1 : 0); PlayerPrefs.SetInt("clamor_e_kare", kare); PlayerPrefs.SetInt("clamor_e_en", en); PlayerPrefs.SetInt("clamor_e_boy", boy); PlayerPrefs.Save(); }
        // Editörde oyun penceresinin boyutu Unity'nindir, dokunulmaz.
        static void Boyutla() { if (!Application.isEditor) Screen.SetResolution(en, boy, tam ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); }
        static void Hizla() { if (Application.isEditor) return; QualitySettings.vSyncCount = esit ? 1 : 0; Application.targetFrameRate = kare == 0 ? -1 : kare; }

        public static bool TamEkran { get { Yukle(); return tam; } set { Yukle(); tam = value; if (!tam && en == Masaustu.x && boy == Masaustu.y) { var k = Boyutlar.FirstOrDefault(b => b.x < en && b.y < boy); if (k.x > 0) { en = k.x; boy = k.y; } } else if (tam) { en = Masaustu.x; boy = Masaustu.y; } Boyutla(); Yaz(); } }
        public static bool DikeyEsitleme { get { Yukle(); return esit; } set { Yukle(); esit = value; Hizla(); Yaz(); } }
        public static int Kare { get { Yukle(); return kare; } set { Yukle(); kare = value; Hizla(); Yaz(); } }
        public static Vector2Int Boyut { get { Yukle(); return new Vector2Int(en, boy); } set { Yukle(); en = value.x; boy = value.y; Boyutla(); Yaz(); } }
        public static void Varsayilan() { Yukle(); en = Masaustu.x; boy = Masaustu.y; tam = esit = true; kare = 0; Boyutla(); Hizla(); Yaz(); }

        /// <summary>Ekranın kendi boyutu ve ona sığan, oranı uygun bilinen boyutlar; büyükten küçüğe en çok sekiz tane.</summary>
        public static List<Vector2Int> Boyutlar
        {
            get
            {
                var m = Masaustu; float oran = (float)m.x / m.y; var l = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Concat(new[] { new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1366, 768), new Vector2Int(1280, 720) })
                    .Where(r => r.x <= m.x && r.y <= m.y && (r.x >= 1280 && r.y >= 720 || r.x == 1366) && (float)r.x / r.y > 1.5f).Distinct().OrderByDescending(r => r.x * r.y).ToList();
                var ayni = l.Where(r => Mathf.Abs((float)r.x / r.y - oran) < 0.03f || Mathf.Abs((float)r.x / r.y - 16f / 9f) < 0.03f).ToList(); ayni.Remove(m); ayni.Insert(0, m); return ayni.Take(8).ToList();
            }
        }
    }
}
