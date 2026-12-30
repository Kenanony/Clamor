using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum RaporTuru { HavaFotografi = 20, Telsiz = 12, Ajan = 6 }

    public sealed class Rapor
    {
        public RaporTuru Tur;
        public int Bolge;
        public bool Yanlis;
        public bool Dogrulandi;
    }

    /// <summary>Düşman planını kurar ve oyuncuya raporlar üretir.</summary>
    public sealed class Istihbarat
    {
        public readonly List<Rapor> Raporlar = new List<Rapor>();
        public readonly float[] Olasilik;

        Istihbarat(int bolgeSayisi)
        {
            Olasilik = new float[bolgeSayisi];
            for (int i = 0; i < bolgeSayisi; i++) Olasilik[i] = 100f / bolgeSayisi;
        }

        /// <summary>
        /// plan[i], i bölgesine gelecek düşman birliğidir. Doğru raporlar birlik gelen bir bölgeyi,
        /// yanlış rapor hiç birlik gelmeyen bir bölgeyi gösterir.
        /// </summary>
        public static Istihbarat Uret(int[] plan, int raporSayisi, bool biriYanlis, Random r)
        {
            var sonuc = new Istihbarat(plan.Length);
            int toplam = 0;
            var bos = new List<int>();
            for (int i = 0; i < plan.Length; i++) { toplam += plan[i]; if (plan[i] == 0) bos.Add(i); }

            var turler = new[] { RaporTuru.HavaFotografi, RaporTuru.Telsiz, RaporTuru.Telsiz, RaporTuru.Ajan, RaporTuru.Ajan };
            int yanlisSira = biriYanlis && bos.Count > 0 ? r.Next(raporSayisi) : -1;
            for (int k = 0; k < raporSayisi; k++)
            {
                var rapor = new Rapor { Tur = turler[k % turler.Length], Yanlis = k == yanlisSira };
                if (rapor.Yanlis) rapor.Bolge = bos[r.Next(bos.Count)];
                else
                {
                    int zar = r.Next(toplam);
                    for (int i = 0; i < plan.Length; i++) { zar -= plan[i]; if (zar < 0) { rapor.Bolge = i; break; } }
                }
                sonuc.Raporlar.Add(rapor);
            }
            sonuc.Hesapla();
            return sonuc;
        }

        /// <summary>Keşif uçuşunun getirdiği doğru rapor.</summary>
        public void Ekle(int[] plan, Random r)
        {
            int toplam = 0;
            foreach (int p in plan) toplam += p;
            int zar = r.Next(Math.Max(1, toplam)), bolge = 0;
            for (int i = 0; i < plan.Length; i++) { zar -= plan[i]; if (zar < 0) { bolge = i; break; } }
            Raporlar.Add(new Rapor { Tur = RaporTuru.HavaFotografi, Bolge = bolge, Dogrulandi = true });
            Hesapla();
        }

        /// <summary>Doğrulamada yanlış çıkan rapor hesaptan düşer.</summary>
        public void Hesapla()
        {
            int n = Olasilik.Length;
            for (int i = 0; i < n; i++) Olasilik[i] = 100f / n;
            foreach (var rapor in Raporlar)
            {
                if (rapor.Dogrulandi && rapor.Yanlis) continue;
                float artis = (int)rapor.Tur;
                for (int i = 0; i < n; i++) Olasilik[i] += i == rapor.Bolge ? artis : -artis / (n - 1);
            }
            float toplam = 0f;
            for (int i = 0; i < n; i++) { if (Olasilik[i] < 1f) Olasilik[i] = 1f; toplam += Olasilik[i]; }
            for (int i = 0; i < n; i++) Olasilik[i] *= 100f / toplam;
        }
    }
}
