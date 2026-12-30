using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum Sinif { Tufekli, Makineli, Hucum, Tanksavar }

    /// <summary>Bir milletin bir asker sınıfı. Bütün değerler birlik başınadır; 1 sıradan bir tüfekli birliğidir.</summary>
    public sealed class SinifBilgi
    {
        public string Ad, Silah, Arti, Eksi;
        /// <summary>Siperdeki güç, ilerlerken ya da çıkarmadaki güç.</summary>
        public float Savunma, Taarruz;
        /// <summary>Karşıda zırhlı kol varsa eklenen güç.</summary>
        public float Zirh;
        /// <summary>Bölgede siper varsa eklenen savunma.</summary>
        public float SiperEk;
        /// <summary>Tam güçle savaşmak için gereken yükün katı.</summary>
        public float Yuk = 1f;
        /// <summary>Başka bölgeye geçiş süresinin katı.</summary>
        public float Yol = 1f;
    }

    public static class Askerler
    {
        public const int SinifSayisi = 4;
        public static readonly string[] KisaAd = { "Tüfekli", "Makineli", "Hücum", "Tanksavar" };

        // Core.Millet sırasıyla: Fransa 1940, İngiltere 1940, SSCB 1943, Almanya 1944
        static readonly SinifBilgi[][] tablo =
        {
            new[]
            {
                new SinifBilgi { Ad = "Fantassin", Silah = "MAS-36 tüfek", Savunma = 1f, Taarruz = 0.9f, SiperEk = 0.25f, Arti = "Siper varken daha dirençli", Eksi = "Taarruzda çekingen" },
                new SinifBilgi { Ad = "Hotchkiss ekibi", Silah = "8 mm Hotchkiss, üç ayaklı", Savunma = 1.6f, Taarruz = 0.4f, Yuk = 1.5f, Yol = 1.5f, Arti = "Savunmada çok güçlü", Eksi = "Ağır: yavaş taşınır, taarruza yaramaz" },
                new SinifBilgi { Ad = "Corps franc", Silah = "MAS-38 makineli tabanca", Savunma = 0.8f, Taarruz = 1.6f, Yuk = 1.25f, Yol = 0.5f, Arti = "Çabuk yer değiştirir, taarruzda güçlü", Eksi = "Siperde zayıf" },
                new SinifBilgi { Ad = "25 mm tanksavar", Silah = "25 mm Hotchkiss topu", Savunma = 0.5f, Taarruz = 0.3f, Zirh = 1.5f, Yuk = 1.5f, Yol = 1.5f, Arti = "Zırhlı kola karşı en etkili", Eksi = "Tank yoksa neredeyse etkisiz, yavaş" },
            },
            new[]
            {
                new SinifBilgi { Ad = "Tommy", Silah = "SMLE tüfek", Savunma = 1.1f, Taarruz = 0.9f, Arti = "Savunmada soğukkanlı", Eksi = "Taarruzda yavaş" },
                new SinifBilgi { Ad = "Bren ekibi", Silah = "Bren hafif makineli", Savunma = 1.4f, Taarruz = 1f, Yuk = 1.25f, Arti = "Hem savunur hem ilerler", Eksi = "Ağır makineli kadar güçlü değil" },
                new SinifBilgi { Ad = "Komando", Silah = "Thompson makineli tabanca", Savunma = 0.7f, Taarruz = 1.7f, Yol = 0.5f, Arti = "Az yükle çok güçlü taarruz, çabuk", Eksi = "Siperde en zayıf" },
                new SinifBilgi { Ad = "Boys ekibi", Silah = ".55 Boys tanksavar tüfeği", Savunma = 0.7f, Taarruz = 0.6f, Zirh = 0.9f, Arti = "Hafif, çabuk taşınır, az yük ister", Eksi = "Zırha etkisi sınırlı" },
            },
            new[]
            {
                new SinifBilgi { Ad = "Strelok", Silah = "Mosin-Nagant tüfek", Savunma = 0.85f, Taarruz = 0.95f, Yuk = 0.75f, Arti = "Az yükle savaşır", Eksi = "Tek başına biraz zayıf" },
                new SinifBilgi { Ad = "DP-27 ekibi", Silah = "DP-27 hafif makineli", Savunma = 1.25f, Taarruz = 1.1f, Yuk = 1f, Arti = "İlerlerken de ateş eder, az yük ister", Eksi = "Savunması ağır makineli kadar değil" },
                new SinifBilgi { Ad = "Zırhlı istihkâm", Silah = "PPSh-41, SN-42 göğüs zırhı", Savunma = 1f, Taarruz = 1.6f, Yuk = 1.25f, Yol = 1.5f, Arti = "Çelik zırhla güçlü taarruz, siperde de tutar", Eksi = "Zırh yavaşlatır" },
                new SinifBilgi { Ad = "PTRD ekibi", Silah = "14,5 mm PTRD tüfeği", Savunma = 0.6f, Taarruz = 0.6f, Zirh = 1f, Yuk = 0.75f, Arti = "Zırha karşı ucuz çözüm", Eksi = "Piyadeye karşı zayıf" },
            },
            new[]
            {
                new SinifBilgi { Ad = "Grenadier", Silah = "Kar98k tüfek", Savunma = 1f, Taarruz = 1f, Arti = "Dengeli", Eksi = "Öne çıkan bir yanı yok" },
                new SinifBilgi { Ad = "MG 42 ekibi", Silah = "MG 42, üç ayaklı", Savunma = 1.8f, Taarruz = 0.5f, Yuk = 2f, Yol = 1.5f, Arti = "Oyundaki en güçlü savunma", Eksi = "Cephaneyi iki kat yer, yavaş" },
                new SinifBilgi { Ad = "Sturmgrenadier", Silah = "StG 44", Savunma = 1.1f, Taarruz = 1.6f, Yuk = 1.5f, Arti = "Siperde de taarruzda da güçlü", Eksi = "Çok cephane ister" },
                new SinifBilgi { Ad = "Panzerfaust timi", Silah = "Panzerfaust", Savunma = 0.7f, Taarruz = 0.7f, Zirh = 1.3f, Yuk = 1.25f, Arti = "Yakından tank avlar, taşıması kolay", Eksi = "Piyadeye karşı zayıf" },
            },
        };

        public static SinifBilgi Bilgi(Millet m, Sinif s) => tablo[(int)m][(int)s];
        public static IReadOnlyList<SinifBilgi> Hepsi(Millet m) => tablo[(int)m];
    }
}
