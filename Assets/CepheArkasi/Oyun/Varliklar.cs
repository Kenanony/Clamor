using System;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    [Serializable]
    public sealed class AskerVarligi { public GameObject model; public Texture2D portre; public int atis; public bool omuzdan; }

    [Serializable]
    public sealed class MilletVarligi { public AskerVarligi[] askerler; public GameObject tank, agirTank, kamyon, avci, bombardiman; }

    /// <summary>Oyunun kullandığı bütün modeller, malzemeler ve sesler.</summary>
    public sealed class Varliklar : ScriptableObject
    {
        public MilletVarligi[] milletler;   // Core.Millet sırasıyla, sonra düşman takımları: Almanya 1940, İngiltere 1944
        public GameObject maden, fabrika, istasyon, kisla, tankFabrikasi, ucakFabrikasi, lokomotif, tender, yukVagonu, komurVagonu, bot, cikarmaTeknesi, rampa, mavna, tankGemisi, tankRampasi, ucaksavar, top, top25, kumTorbasi, basamak;
        public Material duman, ates, rayDemiri, travers, balast, kopruDemiri, tas, hayalet, asfalt, levha, pist, siperToprak;
        public AudioClip[] sesler;

        [Header("Grafik")]
        public UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset goruntu;
        public Material gok, parlama, sade, molozMal;
        public Mesh moloz;
        public Texture2D bulutGolge;
        public Cubemap[] gokler;            // Core.HavaDurumu sırasıyla
        public Vector3[] gokYon; public Color[] gokRenk; public float gokKayma;

        public AudioClip Ses(string ad)
        {
            foreach (var s in sesler) if (s != null && s.name == ad) return s;
            return null;
        }
    }

    [Serializable] public struct HaritaNoktasi { public float x, y, z, aci; public string ad; public Vector3 V => new Vector3(x, y, z); }
    [Serializable] public sealed class HaritaYolu { public string tur; public float gen; public HaritaNoktasi[] nokta; }

    [Serializable]
    public sealed class HaritaVerisi
    {
        public string ad;
        public HaritaNoktasi[] cephe, ikinci, bolge, etiket, yatak;
        public HaritaNoktasi depo, meydan, dusmanDepo;
        public HaritaYolu[] rota, yol;
    }

    /// <summary>Sahneler arasında taşınan seçimler ve kayıtlı ilerleme.</summary>
    public static class Oturum
    {
        public static Core.Zorluk Zorluk = Core.Zorluk.Kolay;
        public static readonly string[] Baslik = { "SEDAN", "MANŞ KIYISI", "KERÇ", "NORMANDİYA" };
        public static readonly string[] Tarih = { "Mayıs 1940 · Fransa · Savunma", "Eylül 1940 · İngiltere · Savunma", "Kasım 1943 · SSCB · Çıkarma", "Haziran 1944 · Almanya · Savunma" };
        public static readonly string[] Brifing =
        {
            "Alman zırhlıları Meuse'e ulaştı. Nehir boyunca beş geçiş noktası var, hangisine yükleneceklerini kesin bilmiyoruz.\n\nCepheyi asker kadar demiryolu ayakta tutar: kömür yatağına maden kur, fabrikayı yerleştir, rayı cepheye kadar döşe.",
            "Fransa düştü. İstila mavnaları karşı kıyıda toplanıyor. Bu harekât gerçekte hiç yapılmadı; senaryo varsayımsaldır.\n\nRomney bataklığını askerî kanal çevreler: rayı kanalın üstünden geçirmek kısa ama pahalıdır.",
            "Bu kez kıyıya çıkan sensin. Raporlar savunmanın nerede güçlü olduğunu gösterir: zayıf kıyıyı bul, çık, ikinci hattı yar.\n\nYük iskeleden gemiyle geçer. Gerçek harekâtta ikmali kesilen Eltigen köprübaşı düşmüştü.",
            "Müttefik filosu ufukta. Beş kumsaldan hangisinin asıl hedef olduğu belirsiz.\n\nBu tarafı oynamak işgali haklı çıkarmaz: savunduğun ordu, Avrupa'yı işgal eden ve milyonlarca insanı öldüren Nazi rejiminin ordusuydu."
        };
        public static readonly string[] SonSoz =
        {
            "Gerçekte 13-15 Mayıs 1940'ta Meuse hattı yarıldı ve Fransa altı hafta içinde yenildi.",
            "Gerçekte Deniz Aslanı Harekâtı ertelendi ve hiç uygulanmadı.",
            "Gerçekte kuzeydeki Yenikale köprübaşı tutundu, güneydeki Eltigen düştü. Kerç 1944 baharında kurtarıldı.",
            "Gerçekte çıkarma başarıya ulaştı. Batı Avrupa Nazi işgalinden kurtuldu; toplama kamplarının ve soykırımın boyutu kurtuluşla birlikte bütünüyle ortaya çıktı."
        };

        /// <summary>Yalnız deneme çekimi: menüyü bu kadar bölüm bitmiş gibi gösterir.</summary>
        public static int DenemeAcik = -1;
        public static int AcikBolum { get => DenemeAcik >= 0 ? DenemeAcik : Mathf.Clamp(PlayerPrefs.GetInt("clamor_acik", 0), 0, 3); }
        /// <summary>Öğretici açık mı; oyuncu menüden ya da oyun içinden değiştirir.</summary>
        public static bool OgreticiAcik { get => PlayerPrefs.GetInt("clamor_ogretici", 1) == 1; set { if (KayitKapali) return; PlayerPrefs.SetInt("clamor_ogretici", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>Otomatik denemeler oyuncunun kaydına yazmaz.</summary>
        public static bool KayitKapali;
        public static void KaydiSil() { PlayerPrefs.DeleteKey("clamor_acik"); for (int i = 0; i < 4; i++) PlayerPrefs.DeleteKey("clamor_bitti" + i); Basarimlar.Sil(); PlayerPrefs.Save(); }
        public static void BolumuBitir(int i) { if (KayitKapali) return; if (i + 1 > PlayerPrefs.GetInt("clamor_acik", 0)) PlayerPrefs.SetInt("clamor_acik", i + 1); PlayerPrefs.SetInt("clamor_bitti" + i, 1 + (int)Zorluk); PlayerPrefs.Save(); }
        public static int Bitti(int i) => DenemeAcik >= 0 ? (i < DenemeAcik ? 2 : 0) : PlayerPrefs.GetInt("clamor_bitti" + i, 0);
    }
}
