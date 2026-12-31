using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    /// <summary>Savunanın bir cepheden öbürüne kaydırdığı birlik.</summary>
    public sealed class DusmanNakli { public int Kaynak, Hedef; public bool Tank; public float KalanSaat, ToplamSaat; public float Oran => ToplamSaat <= 0f ? 1f : 1f - Math.Max(0f, KalanSaat) / ToplamSaat; }

    /// <summary>Siper değiştirme, hızlı geri çekilme ve savunan yapay zekanın birlik kaydırması.</summary>
    public sealed partial class Mac
    {
        public readonly List<DusmanNakli> DusmanNakilleri = new List<DusmanNakli>();
        /// <summary>Bir cephe hızla boşaltıldı: bölge sırası.</summary>
        public event Action<int> HizliCekildi;

        // ---------------- Siper değiştirme ----------------

        public string MevziEngeli(int bolge)
        {
            var b = Bolgeler[bolge]; if (Durum != MacDurumu.Savas) return "Siper savaşta değiştirilir";
            return b.Kuvvet == 0 ? "Burada birlik yok" : b.Itiyor ? "Taarruzdaki birlik siper değiştiremez" : b.MevziSaat > 0f ? "Birlikler zaten siper değiştiriyor" : null;
        }

        /// <summary>Savunmada ön ve geri siper, çıkarmada taarruz ve siper arasında geçer.</summary>
        public bool MevziDegistir(int bolge)
        {
            if (MevziEngeli(bolge) != null) return false; var b = Bolgeler[bolge];
            b.Mevzi = b.Mevzi == Mevzi.On ? Mevzi.Geri : Mevzi.On; b.MevziSaat = Ayar.MevziSaat;
            Bildir(b.Ad + ": " + (Ayar.Cikarma ? b.Mevzi == Mevzi.Geri ? "birlikler sipere girdi" : "birlikler yeniden ilerliyor" : b.Mevzi == Mevzi.Geri ? "geri sipere geçildi" : "ön sipere dönüldü"));
            return true;
        }

        // ---------------- Hızlı geri çekilme ----------------

        public string HizliCekilmeEngeli(int bolge)
        {
            var b = Bolgeler[bolge]; return Durum != MacDurumu.Savas ? "Hızlı çekilme savaşta yapılır" : b.Kuvvet == 0 ? "Burada birlik yok" : null;
        }

        /// <summary>Çekilirken geride kalan artçı: ateş altındaki kalabalık cephe bir birlik kaybeder, geri siperden çekilen kaybetmez.</summary>
        public int CekilmeKaybi(int bolge) { var b = Bolgeler[bolge]; return b.Mevzi == Mevzi.On && b.Birlik >= 4 && EtkinDusman(b) > 0f && Evre != SaldiriEvresi.Ara ? 1 : 0; }

        /// <summary>Bir cephedeki bütün birlikler kamyon beklemeden koşarak yedeğe çekilir.</summary>
        public bool HizliCekil(int bolge)
        {
            if (HizliCekilmeEngeli(bolge) != null) return false; var b = Bolgeler[bolge]; int kayip = CekilmeKaybi(bolge);
            for (int i = 0; i < kayip; i++) b.Eksilt();
            b.Itme = ItmeAsamasi.KendiHatti; b.ItmeIlerleme = 0f; b.Mevzi = Mevzi.On; b.MevziSaat = 0f; float t = Ayar.HizliCekilmeSaat * (Islak ? 1.3f : 1f);
            for (int s = 0; s < b.Askerler.Length; s++) for (; b.Askerler[s] > 0; b.Askerler[s]--) Nakiller.Add(new Nakil { Kosarak = true, Kaynak = bolge, Hedef = -1, Sinif = (Sinif)s, KalanSaat = t, ToplamSaat = t });
            for (int s = 0; s < 2; s++) for (; b.Tanklar[s] > 0; b.Tanklar[s]--) Nakiller.Add(new Nakil { Kosarak = true, Kaynak = bolge, Hedef = -1, Tank = s, KalanSaat = t, ToplamSaat = t });
            Bildir(b.Ad + " hızla boşaltıldı" + (kayip > 0 ? ", artçı birlik kayıp" : "")); HizliCekildi?.Invoke(bolge);
            return true;
        }

        public string HizliHatEngeli => Durum != MacDurumu.Savas ? "Savaş sürmüyor" : Ayar.Cikarma ? "Çıkarmada cepheler tek tek çekilir" : !CekilmeHakki ? "Çekilme hakkı kullanıldı" : null;

        /// <summary>Bütün cephe durmadan ikinci hatta çekilir; birlikler düşmanın gücüne göre kendiliğinden yerleşir, savaş sürer.</summary>
        public bool HizliHatCekil()
        {
            if (HizliHatEngeli != null) return false;
            Cekil(Ayar.HizliKurtulma); var sira = new List<int>();
            for (int g = 0; g < 40; g++)
            {
                int en = -1; float ea = -999f;
                for (int i = 0; i < Bolgeler.Length; i++) { var b = Bolgeler[i]; if (b.Birlik >= Ayar.BolgeBirlikSiniri) continue; float a = EtkinDusman(b) + (b.DusmanKuvvet > 0 ? 0.5f : -5f) - b.AskerGucu(false); if (a > ea) { ea = a; en = i; } }
                if (en < 0) break;
                bool oldu = false; for (int s = 3; s >= 0 && !oldu; s--) if (Yedek[s] > 0) { Yedek[s]--; Bolgeler[en].Askerler[s]++; oldu = true; }
                if (!oldu && YerlesecekBirlik > 0) { YerlesecekBirlik--; Bolgeler[en].Askerler[0]++; oldu = true; }
                if (!oldu) break;
            }
            for (int s = 0; s < 2; s++) while (YedekTank[s] > 0) { int en = -1; for (int i = 0; i < Bolgeler.Length; i++) if (Bolgeler[i].TankSayisi < Ayar.BolgeTankSiniri && (en < 0 || EtkinDusman(Bolgeler[i]) - Bolgeler[i].AskerGucu(false) > EtkinDusman(Bolgeler[en]) - Bolgeler[en].AskerGucu(false))) en = i; if (en < 0) break; YedekTank[s]--; Bolgeler[en].Tanklar[s]++; }
            for (int g = 0; g < Ayar.KamyonSiniri && IkmalPuani > 0; g++) { int en = 0; for (int i = 1; i < Bolgeler.Length; i++) if (Bolgeler[i].Kuvvet - 2 * Bolgeler[i].Kamyon > Bolgeler[en].Kuvvet - 2 * Bolgeler[en].Kamyon) en = i; if (!KamyonEkle(en)) break; }
            SavasiBaslat(); Bildir("Hızlı çekilme: birlikler ikinci hatta mevzilendi"); HizliCekildi?.Invoke(-1);
            return true;
        }

        // ---------------- Savunan yapay zeka ----------------

        float savunmaSaati, takviyeSaati;
        int DusmanYolda(int hedef) { int n = 0; foreach (var d in DusmanNakilleri) if (d.Hedef == hedef) n++; return n; }

        /// <summary>Çıkarmada bütün kıyı, savunma bölümlerinde karşı taarruza uğrayan yer için: gör, en sakin yerden birlik kaydır.</summary>
        void SavunanYapayZeka(float dh)
        {
            for (int i = DusmanNakilleri.Count - 1; i >= 0; i--)
            {
                var d = DusmanNakilleri[i]; d.KalanSaat -= dh; if (d.KalanSaat > 0f) continue; DusmanNakilleri.RemoveAt(i);
                if (d.Hedef >= Bolgeler.Length) continue; if (d.Tank) Bolgeler[d.Hedef].DusmanTank++; else Bolgeler[d.Hedef].DusmanBirlik++;
                Bildir(Bolgeler[d.Hedef].Ad + ": düşmana " + (d.Tank ? "tank" : "birlik") + " takviyesi ulaştı");
            }
            if (!Ayar.Cikarma && Evre != SaldiriEvresi.IlkSaldiri) return;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                var b = Bolgeler[i]; bool tehdit = Ayar.Cikarma ? b.Kuvvet > 0 : b.Itiyor;
                if (!tehdit) { b.GorulenSaat = 0f; b.FarkEdildi = false; continue; }
                b.GorulenSaat += dh * (Hava == HavaDurumu.Sis ? 0.5f : 1f);
                if (!b.FarkEdildi && b.GorulenSaat >= Ayar.FarkEtmeSaat) { b.FarkEdildi = true; savunmaSaati = Math.Min(savunmaSaati, 0f); Bildir(b.Ad + ": düşman seni fark etti, takviye kaydırıyor"); }
            }
            // Uzayan çıkarmada savunana geriden taze birlik gelir, en çok sıkışan yere gider.
            if (Ayar.Cikarma && Ayar.SavunanTakviye > 0f && (takviyeSaati += dh) >= Ayar.SavunanTakviye)
            {
                takviyeSaati = 0f; int yer = -1; float a0 = -99f; for (int i = 0; i < Bolgeler.Length; i++) { var b = Bolgeler[i]; if (b.Kuvvet > 0 && b.Guc - EtkinDusman(b) > a0) { a0 = b.Guc - EtkinDusman(b); yer = i; } }
                if (yer >= 0) { DusmanNakilleri.Add(new DusmanNakli { Kaynak = yer == 0 ? 1 : yer - 1, Hedef = yer, KalanSaat = Ayar.SavunmaYol, ToplamSaat = Ayar.SavunmaYol }); Bildir(Bolgeler[yer].Ad + ": düşmana geriden taze birlik geliyor"); }
            }
            savunmaSaati -= dh; if (savunmaSaati > 0f) return;
            // En çok sıkışan yer: gücümüz savunanı ne kadar aşıyor.
            int hedef = -1; float en = -1.5f;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                var b = Bolgeler[i]; if (!b.FarkEdildi || b.DusmanBirlik + DusmanYolda(i) >= Ayar.AnaSaldiri + Ayar.SavunmaYigilma) continue;
                float acik = b.Guc - EtkinDusman(b) - DusmanYolda(i); if (acik > en) { en = acik; hedef = i; }
            }
            if (hedef < 0) return;
            int kaynak = -1; float bol = 0.5f;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                if (i == hedef) continue; var b = Bolgeler[i]; bool tehdit = Ayar.Cikarma ? b.Kuvvet > 0 : b.Itiyor || b.Kuvvet > 0 && b.DusmanBirlik < 3;
                float fazla = tehdit ? b.DusmanBirlik - (Ayar.Cikarma ? b.Guc : 2f) - 1.5f : b.DusmanBirlik; if (b.DusmanBirlik > 0 && fazla > bol) { bol = fazla; kaynak = i; }
            }
            savunmaSaati = Ayar.SavunmaKaydirma; if (kaynak < 0) return;
            float yol = Ayar.SavunmaYol * (0.7f + 0.3f * Math.Abs(kaynak - hedef)) * (Islak ? 1.3f : 1f); var k = Bolgeler[kaynak]; bool tank = k.DusmanTank > 0 && k.Kuvvet == 0 && Bolgeler[hedef].TankSayisi > Bolgeler[hedef].DusmanTank;
            if (tank) k.DusmanTank--; else k.DusmanBirlik--;
            DusmanNakilleri.Add(new DusmanNakli { Kaynak = kaynak, Hedef = hedef, Tank = tank, KalanSaat = yol, ToplamSaat = yol });
        }
    }
}
