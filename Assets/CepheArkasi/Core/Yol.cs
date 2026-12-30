using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    /// <summary>Haritadaki bir yol parçası. Toprak yol yavaştır ve yağmurda çamur olur; asfalt hızlıdır.</summary>
    public sealed class YolKesimi { public float Uzunluk; public bool Asfalt; }

    public sealed partial class Mac
    {
        public readonly List<YolKesimi> Yollar = new List<YolKesimi>();
        /// <summary>İki cephe arasındaki yolun asfalt payı (0-1); -1 depo ve yedektir. Haritayı bilen sahne verir.</summary>
        public Func<int, int, float> AsfaltPayi;
        public event Action YolDegisti;

        public void AsfaltBedeli(YolKesimi y, out float celik, out float kereste) { celik = y.Uzunluk / 100f * Ayar.AsfaltCelik; kereste = y.Uzunluk / 100f * Ayar.AsfaltKereste; }

        public string AsfaltEngeli(YolKesimi y)
        {
            if (Bitti) return "Maç bitti"; if (y.Asfalt) return "Burası zaten asfalt"; AsfaltBedeli(y, out float c, out float k);
            return Celik < c ? "Çelik yetmiyor" : Kereste < k ? "Kereste yetmiyor" : null;
        }

        public bool AsfaltDose(YolKesimi y)
        {
            if (AsfaltEngeli(y) != null) return false; AsfaltBedeli(y, out float c, out float k); Celik -= c; Kereste -= k; y.Asfalt = true; YolDegisti?.Invoke(); return true;
        }

        /// <summary>Yolculuk süresini çarpan: toprakta uzar, yağmurda daha da uzar, asfaltta kısalır.</summary>
        public float YolSuresi(int kaynak, int hedef)
        {
            if (AsfaltPayi == null) return Islak ? 1.3f : 1f; float a = AsfaltPayi(kaynak, hedef); return (1f - a) * Ayar.ToprakSure * (Islak ? 1.3f : 1f) + a * Ayar.AsfaltSure;
        }

        /// <summary>İkmal kamyonunun saatte taşıdığı yük, yolun durumuna göre artar ya da azalır.</summary>
        public float KamyonVerimi(int bolge)
        {
            if (AsfaltPayi == null) return Islak ? 0.5f : 1f; float a = AsfaltPayi(-1, bolge); return (1f - a) * Ayar.ToprakVerim * (Islak ? 0.5f : 1f) + a * Ayar.AsfaltVerim * (Islak ? 0.85f : 1f);
        }
    }
}
