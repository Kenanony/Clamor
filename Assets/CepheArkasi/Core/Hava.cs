using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum FiloGorevi { Yerde, Devriye, Baskin, Bakim }
    public enum HavaDurumu { Acik, Yagmur, Sis, Firtina }

    /// <summary>Uçaksavar kurulabilen ve bombalanabilen yerler. Cephe bölgeleri Cephe + sıra numarasıdır.</summary>
    public static class Hedef
    {
        public const int Maden = 0, Depo = 1, Kopru = 2, Cephe = 3;
        public static string Ad(Mac m, int h) => h == Maden ? "Kömür madeni" : h == Depo ? "Ana depo" : h == Kopru ? "Demiryolu"
            : h - Cephe < m.Bolgeler.Length ? m.Bolgeler[h - Cephe].Ad : "Cephe";
    }

    public sealed class Filo
    {
        public int Ucak;
        public FiloGorevi Gorev = FiloGorevi.Yerde;
        public int Hedef;
        /// <summary>Temkinli filo kayıp vermez ama en çok 1 koruma sağlar.</summary>
        public bool Temkinli;
        public float KalanSaat;
        public bool Havada => Gorev == FiloGorevi.Devriye || Gorev == FiloGorevi.Baskin;
        public int Koruma => Ucak <= 0 ? 0 : Temkinli || Ucak < 3 ? 1 : 2;
    }

    public sealed class Dalga { public int Hedef; public float KalanSaat; public bool Birlikte; }

    public sealed partial class Mac
    {
        public readonly List<Filo> Filolar = new List<Filo>();
        public readonly List<Dalga> Dalgalar = new List<Dalga>();
        readonly Dictionary<int, int> ucaksavar = new Dictionary<int, int>();
        public int HavaPuani { get; private set; }
        public int DusmanUcak { get; private set; }
        /// <summary>Keşif uçuşu yapıldıysa oyuncu düşmanın uçak sayısını görür.</summary>
        public bool KesifYapildi { get; private set; }
        public int BaskinSayisi { get; private set; }
        public float DepoKapaliSaat { get; private set; }
        public float DepoYarimSaat { get; private set; }
        public float MadenKapaliSaat { get; private set; }
        public float DusmanZayifSaat { get; private set; }
        public float DusmanUretimSaat { get; private set; }

        public HavaDurumu Hava { get; private set; } = HavaDurumu.Acik;
        public HavaDurumu SiradakiHava { get; private set; } = HavaDurumu.Acik;
        public HavaDurumu Tahmin { get; private set; } = HavaDurumu.Acik;
        public bool TahminVar { get; private set; }
        public bool OyuncuTahminEtti { get; private set; }
        public float HavaKalanSaat { get; private set; }

        /// <summary>Hedef, koruma (0-2), vurulan güç oranı.</summary>
        public event Action<int, int, float> DalgaVurdu;
        public event Action<int> DusmanDeposuVuruldu;
        public event Action DalgaPuskurtuldu;

        int kalanDalga;
        float dalgaSaati;
        bool ciftDalgaYapildi;
        float ikinciSaldiriGecikme;

        public bool UcakKalkabilir => Hava == HavaDurumu.Acik || Hava == HavaDurumu.Yagmur;
        bool Islak => Hava == HavaDurumu.Yagmur || Hava == HavaDurumu.Firtina;

        void HavayiKur()
        {
            HavaPuani = Ayar.HavaPuani;
            DusmanUcak = Ayar.DusmanUcakSiniri;
            HavaKalanSaat = Ayar.HavaSuresi;
            SiradakiHava = HavaCek();
            DalgalariKur(Ayar.IlkSaldiriDalga);
        }

        void DalgalariKur(int sayi) { kalanDalga = sayi; dalgaSaati = 1f + (float)rastgele.NextDouble() * 1.2f; ciftDalgaYapildi = false; }

        // ---------------- Emirler ----------------

        public int Ucaksavar(int hedef) => ucaksavar.TryGetValue(hedef, out int n) ? n : 0;

        public bool UcaksavarKur(int hedef)
        {
            if (!PlanlamaVar || HavaPuani <= 0 || Ucaksavar(hedef) >= Ayar.UcaksavarSiniri) return false;
            HavaPuani--; ucaksavar[hedef] = Ucaksavar(hedef) + 1;
            return true;
        }

        public bool UcaksavarSok(int hedef)
        {
            if (!PlanlamaVar || Ucaksavar(hedef) <= 0) return false;
            HavaPuani++; ucaksavar[hedef] = Ucaksavar(hedef) - 1;
            return true;
        }

        public bool FiloAl()
        {
            if (Durum != MacDurumu.Planlama || Filolar.Count >= Ayar.FiloSiniri || HavaPuani < Ayar.FiloBedeli) return false;
            HavaPuani -= Ayar.FiloBedeli;
            Filolar.Add(new Filo { Ucak = Ayar.FiloBaslangicUcak });
            return true;
        }

        public bool FiloBirak(int sira)
        {
            if (Durum != MacDurumu.Planlama || sira >= Filolar.Count || Filolar[sira].Gorev == FiloGorevi.Bakim) return false;
            Filolar.RemoveAt(sira); HavaPuani += Ayar.FiloBedeli;
            return true;
        }

        public bool Devriye(int sira, int hedef)
        {
            var f = Filolar[sira];
            if (Bitti || f.Ucak <= 0 || f.Gorev == FiloGorevi.Baskin || f.Gorev == FiloGorevi.Bakim) return false;
            f.Gorev = FiloGorevi.Devriye; f.Hedef = hedef; f.KalanSaat = Durum == MacDurumu.Planlama ? 0f : 0.25f;
            return true;
        }

        public bool Indir(int sira)
        {
            var f = Filolar[sira];
            if (f.Gorev != FiloGorevi.Devriye) return false;
            f.Gorev = FiloGorevi.Yerde;
            return true;
        }

        public bool BaskinYapabilirMi(int sira)
        {
            var f = Filolar[sira];
            return Durum == MacDurumu.Savas && UcakKalkabilir && f.Ucak >= Ayar.BaskinUcak
                && (f.Gorev == FiloGorevi.Yerde || f.Gorev == FiloGorevi.Devriye);
        }

        public bool Baskin(int sira)
        {
            if (!BaskinYapabilirMi(sira)) return false;
            Filolar[sira].Gorev = FiloGorevi.Baskin; Filolar[sira].KalanSaat = Ayar.BaskinSaat;
            Bildir("Filo düşman deposuna kalktı");
            return true;
        }

        /// <summary>Savaş başlamadan bir ek ve doğru rapor getirir; filo ilk iki saat bakımdadır.</summary>
        public bool Kesif(int sira)
        {
            if (Durum != MacDurumu.Planlama || KesifYapildi || Filolar[sira].Gorev == FiloGorevi.Bakim) return false;
            KesifYapildi = true;
            Filolar[sira].Gorev = FiloGorevi.Bakim; Filolar[sira].KalanSaat = 2f;
            var plan = new int[Bolgeler.Length];
            for (int i = 0; i < plan.Length; i++) plan[i] = Bolgeler[i].DusmanBirlik;
            Istihbarat.Ekle(plan, rastgele);
            return true;
        }

        public bool HavaTahminEt(HavaDurumu secim)
        {
            if (!TahminVar || OyuncuTahminEtti || Durum != MacDurumu.Savas) return false;
            OyuncuTahminEtti = true;
            bool yanlis = rastgele.NextDouble() < Ayar.OyuncuTahminYanilma;
            Tahmin = yanlis ? BaskaHava(SiradakiHava) : SiradakiHava;
            Bildir("Ekip ölçümü tamamladı, son tahmin: " + HavaAdi(Tahmin));
            return true;
        }

        public static string HavaAdi(HavaDurumu h) => h == HavaDurumu.Acik ? "Açık" : h == HavaDurumu.Yagmur ? "Yağmur" : h == HavaDurumu.Sis ? "Sis" : "Fırtına";

        // ---------------- Hesap ----------------

        /// <summary>Uçakların ve üretimin saatte cepheden aldığı yük.</summary>
        public float HavaYuku
        {
            get
            {
                float y = 0f;
                foreach (var f in Filolar)
                {
                    if (f.Havada) y += Ayar.FiloYakit;
                    if (f.Gorev == FiloGorevi.Baskin) y += 2f;
                }
                return y;
            }
        }

        public int KorumaBul(int hedef)
        {
            int k = Ucaksavar(hedef);
            if (UcakKalkabilir)
                foreach (var f in Filolar) if (f.Gorev == FiloGorevi.Devriye && f.Hedef == hedef && f.KalanSaat <= 0f) k += f.Koruma;
            return k;
        }

        /// <summary>Hava durumu, depo baskını ve uçak üretimi düşmanın en güçlü kolunu zayıflatır.</summary>
        public float EtkinDusman(Bolge b)
        {
            if (b.DusmanKuvvet <= 0) return 0f;
            float g = b.DusmanBirlik + b.DusmanTank * Ayar.DusmanTankGucu;
            if (!Ayar.Cikarma && Islak) g -= 1f;
            if (b.SersemSaat > 0f) g -= Ayar.SersemGuc;
            g -= Ayar.YerTaarruzu * CepheUcagi(Array.IndexOf(Bolgeler, b));
            if (b == EnGuclu())
                g -= DusmanZayifSaat > 0f ? Ayar.BaskinGuc : DusmanUretimSaat > 0f ? 1f : 0f;
            return Math.Max(0f, g);
        }

        /// <summary>Bu cephenin üstünde devriye uçan avcıların koruma puanı; siperlere alçaktan dalarlar.</summary>
        public int CepheUcagi(int bolge)
        {
            int k = 0; if (bolge < 0 || !UcakKalkabilir) return 0;
            foreach (var f in Filolar) if (f.Gorev == FiloGorevi.Devriye && f.Hedef == Hedef.Cephe + bolge && f.KalanSaat <= 0f) k += f.Koruma;
            return k;
        }

        Bolge EnGuclu()
        {
            Bolge e = Bolgeler[0];
            foreach (var b in Bolgeler) if (b.DusmanKuvvet > e.DusmanKuvvet) e = b;
            return e;
        }

        HavaDurumu HavaCek()
        {
            double z = rastgele.NextDouble();
            return z < 0.42 ? HavaDurumu.Acik : z < 0.70 ? HavaDurumu.Yagmur : z < 0.88 ? HavaDurumu.Sis : HavaDurumu.Firtina;
        }

        HavaDurumu BaskaHava(HavaDurumu h)
        {
            HavaDurumu d;
            do d = (HavaDurumu)rastgele.Next(4); while (d == h);
            return d;
        }

        void HavaAdimi(float dh)
        {
            if (!FirtinaSuruyor(dh) && Ayar.HavaDegisir)
            {
                HavaKalanSaat -= dh;
                if (!TahminVar && HavaKalanSaat <= 1f)
                {
                    TahminVar = true; OyuncuTahminEtti = false;
                    Tahmin = rastgele.NextDouble() < Ayar.TahminYanilma ? BaskaHava(SiradakiHava) : SiradakiHava;
                    Bildir("Meteoroloji 1 saat sonrası için tahmin verdi: " + HavaAdi(Tahmin));
                }
                if (HavaKalanSaat <= 0f)
                {
                    var eski = Hava;
                    Hava = SiradakiHava; SiradakiHava = HavaCek(); HavaKalanSaat += Ayar.HavaSuresi; TahminVar = false;
                    if (Hava != eski) Bildir("Hava değişti: " + HavaAdi(Hava));
                }
            }

            if (MadenKapaliSaat > 0f) { MadenKapaliSaat -= dh; if (MadenKapaliSaat <= 0f) Bildir("Maden yeniden çalışıyor"); }
            if (DepoKapaliSaat > 0f) DepoKapaliSaat -= dh;
            if (DepoYarimSaat > 0f) DepoYarimSaat -= dh;
            if (DusmanZayifSaat > 0f) DusmanZayifSaat -= dh;

            // Düşman eksiğini üretimle kapatır; baskının etkisi sürerken üretemez.
            if (DusmanUretimSaat > 0f)
            {
                if (DusmanZayifSaat <= 0f) DusmanUretimSaat -= dh;
                if (DusmanUretimSaat <= 0f) DusmanUcak = Math.Min(Ayar.DusmanUcakSiniri, DusmanUcak + 2);
            }
            else if (DusmanUcak < 5 && DusmanZayifSaat <= 0f) DusmanUretimSaat = 2f;

            foreach (var f in Filolar)
            {
                if (f.KalanSaat > 0f) f.KalanSaat -= dh;
                if (f.KalanSaat > 0f) continue;
                if (f.Gorev == FiloGorevi.Baskin) BaskinSonucu(f);
                else if (f.Gorev == FiloGorevi.Bakim) f.Gorev = FiloGorevi.Yerde;
            }

            if (Evre != SaldiriEvresi.Ara) DalgaAdimi(dh);
        }

        void BaskinSonucu(Filo f)
        {
            f.Ucak = Math.Max(0, f.Ucak - Ayar.BaskinKayip);
            f.Gorev = FiloGorevi.Bakim; f.KalanSaat = Ayar.BakimSaat;
            DusmanZayifSaat = Ayar.BaskinEtkiSaat; BaskinSayisi++;
            if (BaskinSayisi <= 2) ikinciSaldiriGecikme += 2f;
            DusmanDeposuVuruldu?.Invoke(BaskinSayisi);
            Bildir("Düşman deposu vuruldu, ana kol zayıfladı");
        }

        void DalgaAdimi(float dh)
        {
            // Sis ve fırtınada dalga beklemede kalır.
            if (!UcakKalkabilir) return;
            for (int i = Dalgalar.Count - 1; i >= 0; i--)
            {
                Dalgalar[i].KalanSaat -= dh;
                if (Dalgalar[i].KalanSaat > 0f) continue;
                var d = Dalgalar[i]; Dalgalar.RemoveAt(i);
                DalgaCoz(d);
                if (Durum != MacDurumu.Savas) return;
            }
            if (kalanDalga <= 0) return;
            dalgaSaati -= dh;
            if (dalgaSaati > 0f) return;
            dalgaSaati = 1f + (float)rastgele.NextDouble() * 2f;
            kalanDalga--;
            if (DusmanUcak < Ayar.DalgaUcak) return;
            int ilk = HedefSec(-1);
            Dalgalar.Add(new Dalga { Hedef = ilk, KalanSaat = Ayar.DalgaUyariSaat });
            string ad = Hedef.Ad(this, ilk);
            if (!ciftDalgaYapildi && DusmanUcak >= 2 * Ayar.DalgaUcak && Evre == SaldiriEvresi.IlkSaldiri && kalanDalga <= 2)
            {
                ciftDalgaYapildi = true;
                int ikinci = HedefSec(ilk);
                Dalgalar.Add(new Dalga { Hedef = ikinci, KalanSaat = Ayar.DalgaUyariSaat, Birlikte = true });
                ad += " ve " + Hedef.Ad(this, ikinci);
            }
            Bildir("Bombardıman geliyor: " + ad);
        }

        int HedefSec(int haric)
        {
            var aday = new List<int>(); var agirlik = new List<double>();
            void Ekle(int h, double a) { if (h != haric) { aday.Add(h); agirlik.Add(KorumaBul(h) >= 2 ? a * 0.45 : a); } }
            Ekle(Hedef.Maden, Vardiyalar.Count > 0 && Bul(YapiTuru.Maden) != null ? 1.8 : 0.1);
            Ekle(Hedef.Depo, 1.6);
            if (HatTamam) Ekle(Hedef.Kopru, 1.2 + 2.0 * HatTehlikesi);
            for (int i = 0; i < Bolgeler.Length; i++) if (Bolgeler[i].DusmanKuvvet > 0 && Bolgeler[i].Kuvvet > 0) Ekle(Hedef.Cephe + i, 1.1);
            double t = 0; foreach (var a in agirlik) t += a;
            double z = rastgele.NextDouble() * t;
            for (int i = 0; i < aday.Count; i++) { z -= agirlik[i]; if (z <= 0) return aday[i]; }
            return aday[aday.Count - 1];
        }

        void DalgaCoz(Dalga d)
        {
            int k = KorumaBul(d.Hedef);
            DusmanUcak = Math.Max(0, DusmanUcak - (k <= 0 ? 0 : k == 1 ? 1 : Ayar.PuskurtmeKayip));
            bool topVar = Ucaksavar(d.Hedef) > 0;
            foreach (var f in Filolar)
            {
                if (f.Gorev != FiloGorevi.Devriye || f.Hedef != d.Hedef || f.KalanSaat > 0f) continue;
                if (!f.Temkinli && !topVar) f.Ucak = Math.Max(0, f.Ucak - Ayar.SaldirganKayip);
                f.Gorev = FiloGorevi.Bakim; f.KalanSaat = Ayar.BakimSaat;
            }
            float hasar = k <= 0 ? 1f : k == 1 ? 0.5f : 0f;
            string ad = Hedef.Ad(this, d.Hedef);
            if (hasar <= 0f) { Bildir(ad + ": bombardıman püskürtüldü"); DalgaPuskurtuldu?.Invoke(); }
            else if (d.Hedef == Hedef.Maden) { MadenKapaliSaat = 2f * hasar; Bildir("Maden vuruldu, kömür kesildi"); }
            else if (d.Hedef == Hedef.Depo) { if (hasar >= 1f) DepoKapaliSaat = 1f; else DepoYarimSaat = 1f; Bildir("Depo vuruldu, yük yanıyor"); }
            else if (d.Hedef == Hedef.Kopru) RayiVur(hasar);
            else if (d.Hedef - Hedef.Cephe < Bolgeler.Length)
            {
                var b = Bolgeler[d.Hedef - Hedef.Cephe];
                b.SiperHasari = Math.Min(1f, b.SiperHasari + Ayar.SiperYikim * hasar);
                if (Ayar.Cikarma) { if (hasar >= 1f && b.Kuvvet > 0) b.Eksilt(); Bildir(b.Ad + " bombalandı"); }
                else { b.Dayaniklilik -= 20f * hasar * (b.Mevzi == Mevzi.Geri ? 0.5f : 1f); Bildir(b.Ad + " bombalandı"); if (b.Dayaniklilik <= 0f) { b.Dayaniklilik = 0f; BolgeDustu(b); } }
            }
            DalgaVurdu?.Invoke(d.Hedef, k, hasar);
        }
    }
}
