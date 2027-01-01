using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum MacDurumu { Planlama, Savas, IkinciHatPlanlama, Kazanildi, Kaybedildi }
    public enum SaldiriEvresi { IlkSaldiri, Ara, IkinciSaldiri }

    public sealed class Vardiya
    {
        /// <summary>0'dan büyükse vardiya açılıyor, kömür henüz gelmiyor.</summary>
        public float HazirlikSaat;
        public bool Calisiyor => HazirlikSaat <= 0f;
    }

    /// <summary>
    /// Bir maçın bütün kuralları. Unity'ye bağlı değildir; bu yüzden testlerde saniyeler içinde oynatılabilir.
    /// </summary>
    public sealed partial class Mac
    {
        public readonly Ayar Ayar;
        public Bolge[] Bolgeler { get; private set; }
        public Istihbarat Istihbarat { get; private set; }
        public MacDurumu Durum { get; private set; } = MacDurumu.Planlama;
        public SaldiriEvresi Evre { get; private set; } = SaldiriEvresi.IlkSaldiri;

        public int AskerPuani { get; private set; }
        public int IkmalPuani { get; private set; }
        public int DogrulamaSayisi { get; private set; }

        public readonly List<Vardiya> Vardiyalar = new List<Vardiya>();
        public bool KopruEkibi { get; private set; }

        public float Saat { get; private set; }
        public float EvreSaati { get; private set; }
        public float KalanDurdurma { get; private set; }
        public bool Durduruldu { get; private set; }

        public bool CekilmeHakki { get; private set; } = true;
        public bool IkinciHat { get; private set; }
        /// <summary>Maç karşı taarruzla, düşman deposu alınarak kazanıldı.</summary>
        public bool DepoAlindi { get; private set; }
        public int YerlesecekBirlik { get; private set; }

        /// <summary>Oyuncuya gösterilecek kısa olaylar.</summary>
        public event Action<string> Olay;

        readonly Random rastgele;
        readonly List<float> puanIadeleri = new List<float>();

        public Mac(Ayar ayar, int tohum, int[] dusmanPlani = null)
        {
            Ayar = ayar;
            rastgele = new Random(tohum);
            Bolgeler = Kur(ayar.Bolgeler);
            if (ayar.HazirSiper > 0) Bolgeler[ayar.HazirSiperBolgesi].Siper = ayar.HazirSiper;
            AskerPuani = ayar.AskerPuani;
            IkmalPuani = ayar.IkmalPuani;
            KalanDurdurma = ayar.DurdurmaSaniye; YedekTank[0] = ayar.BaslangicTank; YedekTank[1] = ayar.BaslangicAgirTank;
            HavayiKur(); InsaatiKur();
            PlaniUygula(dusmanPlani ?? PlanUret(ayar.AnaSaldiri, ayar.IkinciKol, ayar.Sasirtma), 5);
        }

        Bolge[] Kur(string[] adlar)
        {
            var b = new Bolge[adlar.Length];
            for (int i = 0; i < b.Length; i++) b[i] = new Bolge { Ad = adlar[i], Millet = Ayar.Millet, Cikarma = Ayar.Cikarma };
            return b;
        }

        int[] PlanUret(params int[] kollar)
        {
            var plan = new int[Bolgeler.Length];
            foreach (int kol in kollar)
            {
                int i;
                do i = rastgele.Next(plan.Length); while (plan[i] != 0);
                plan[i] = kol;
            }
            return plan;
        }

        void PlaniUygula(int[] plan, int raporSayisi)
        {
            int en = 0; foreach (int p in plan) en = Math.Max(en, p);
            bool ana = false;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                var b = Bolgeler[i]; b.DusmanBirlik = plan[i]; b.DusmanKayipSayaci = b.TankAviSayaci = 0f;
                b.DusmanTank = plan[i] == en && !ana ? Ayar.AnaTank : plan[i] >= 3 ? Ayar.YanTank : 0; if (plan[i] == en) ana = true;
            }
            // Kolayda raporlar ana kolu açıkça gösterir.
            if (!Ayar.YanlisRapor) { var p3 = new int[plan.Length]; for (int i = 0; i < p3.Length; i++) p3[i] = plan[i] * plan[i] * plan[i]; plan = p3; }
            Istihbarat = Istihbarat.Uret(plan, raporSayisi, raporSayisi >= 5 && Ayar.YanlisRapor, rastgele);
        }

        void Bildir(string metin) => Olay?.Invoke(metin);
        bool PlanlamaVar => Durum == MacDurumu.Planlama || Durum == MacDurumu.IkinciHatPlanlama;
        bool Bitti => Durum == MacDurumu.Kazanildi || Durum == MacDurumu.Kaybedildi;

        // ---------------- Planlama ----------------

        /// <summary>Uzman sınıfların (tüfekli dışındakiler) her birinden aynı anda en çok bu kadar birlik bulunabilir.</summary>
        public int SinifSayisi(Sinif s)
        {
            int n = 0;
            foreach (var k in Nakiller) if (k.Tank < 0 && k.Sinif == s) n++;
            foreach (var b in Bolgeler) n += b.Askerler[(int)s];
            n += Yedek[(int)s];
            return n;
        }

        public bool BirlikEkle(int bolge, Sinif sinif = Sinif.Tufekli)
        {
            var b = Bolgeler[bolge];
            if (sinif != Sinif.Tufekli && Yedek[(int)sinif] == 0 && SinifSayisi(sinif) >= UzmanSiniri) return false;
            if (!PlanlamaVar || b.Birlik >= Ayar.BolgeBirlikSiniri || (!IkinciHat && ToplamBirlik >= Ayar.ToplamBirlikSiniri)) return false;
            if (Yedek[(int)sinif] > 0) Yedek[(int)sinif]--;
            else if (YerlesecekBirlik > 0) YerlesecekBirlik--;
            else if (AskerPuani > 0) AskerPuani--;
            else return false;
            b.Askerler[(int)sinif]++;
            return true;
        }

        public int ToplamBirlik { get { int n = 0; foreach (var k in Nakiller) if (k.Tank < 0) n++; foreach (int y in Yedek) n += y; foreach (var b in Bolgeler) n += b.Birlik; return n; } }
        public int ToplamTank { get { int n = YedekTank[0] + YedekTank[1]; foreach (var k in Nakiller) if (k.Tank >= 0) n++; foreach (var b in Bolgeler) n += b.TankSayisi; return n; } }

        public bool TankEkle(int bolge, TankTuru t) => PlanlamaVar && TankTasi(-1, bolge, t);
        public bool TankCikar(int bolge, TankTuru t) => PlanlamaVar && TankTasi(bolge, -1, t);

        public bool BirlikCikar(int bolge, Sinif sinif = Sinif.Tufekli)
        {
            var b = Bolgeler[bolge];
            if (!PlanlamaVar || b.Askerler[(int)sinif] <= 0) return false;
            b.Askerler[(int)sinif]--;
            if (Durum == MacDurumu.IkinciHatPlanlama || yenidenCikarma) YerlesecekBirlik++; else AskerPuani++;
            return true;
        }

        public bool SiperEkle(int bolge)
        {
            var b = Bolgeler[bolge];
            if (!PlanlamaVar || AskerPuani <= 0 || b.Siper >= Ayar.BolgeSiperSiniri) return false;
            AskerPuani--; b.Siper++;
            return true;
        }

        public bool SiperCikar(int bolge)
        {
            var b = Bolgeler[bolge];
            int hazir = !IkinciHat && bolge == Ayar.HazirSiperBolgesi ? Ayar.HazirSiper : 0;
            if (!PlanlamaVar || b.Siper <= hazir) return false;
            AskerPuani++; b.Siper--;
            return true;
        }

        bool yenidenCikarma;

        public bool RaporDogrula(int sira)
        {
            bool ucretsiz = DogrulamaSayisi < Ayar.UcretsizDogrulama;
            if (Durum != MacDurumu.Planlama || (!ucretsiz && AskerPuani <= 0) || DogrulamaSayisi >= Ayar.DogrulamaSiniri) return false;
            var rapor = Istihbarat.Raporlar[sira];
            if (rapor.Dogrulandi) return false;
            if (!ucretsiz) AskerPuani--;
            DogrulamaSayisi++;
            rapor.Dogrulandi = true;
            Istihbarat.Hesapla();
            return true;
        }

        public void SavasiBaslat()
        {
            if (!PlanlamaVar) return;
            foreach (var v in Vardiyalar) if (Durum == MacDurumu.Planlama) v.HazirlikSaat = 0f;
            Durum = MacDurumu.Savas;
            Yedek[0] += YerlesecekBirlik;   // yerleştirilmeyen birlik yedekte bekler
            YerlesecekBirlik = 0; yenidenCikarma = false;
            if (Ayar.Cikarma && IkinciHat) foreach (var b in Bolgeler) if (b.Kuvvet > 0) b.InisSaat = Ayar.InisSaat;
            IkmaliDagit();
        }

        // ---------------- İkmal emirleri (savaşta da verilebilir) ----------------

        public int KamyonSayisi { get { int n = 0; foreach (var b in Bolgeler) n += b.Kamyon; return n; } }

        public bool KamyonEkle(int bolge)
        {
            if (Bitti || IkmalPuani <= 0 || KamyonSayisi >= Ayar.KamyonSiniri) return false;
            IkmalPuani--; Bolgeler[bolge].Kamyon++;
            return true;
        }

        /// <summary>Kamyon kolunu başka bölgeye yollar; puan harcamaz.</summary>
        public bool KamyonTasi(int kaynak, int hedef)
        {
            if (Bitti || kaynak == hedef || Bolgeler[kaynak].Kamyon <= 0) return false;
            Bolgeler[kaynak].Kamyon--; Bolgeler[hedef].Kamyon++;
            return true;
        }

        public bool KamyonCikar(int bolge)
        {
            if (!PlanlamaVar || Bolgeler[bolge].Kamyon <= 0) return false;
            Bolgeler[bolge].Kamyon--; IkmalPuani++;
            return true;
        }

        public bool VardiyaAc()
        {
            if (Bitti || Vardiyalar.Count >= Ayar.VardiyaSiniri || IkmalPuani < Ayar.VardiyaBedeli) return false;
            IkmalPuani -= Ayar.VardiyaBedeli;
            Vardiyalar.Add(new Vardiya { HazirlikSaat = Durum == MacDurumu.Planlama ? 0f : Ayar.VardiyaGecikmeSaat });
            return true;
        }

        public bool VardiyaKapat()
        {
            if (Bitti || Vardiyalar.Count == 0) return false;
            Vardiyalar.RemoveAt(Vardiyalar.Count - 1);
            if (PlanlamaVar) IkmalPuani += Ayar.VardiyaBedeli;
            else puanIadeleri.Add(Ayar.VardiyaGecikmeSaat);
            return true;
        }

        public bool KopruEkibiAl()
        {
            if (Bitti || KopruEkibi || IkmalPuani <= 0) return false;
            IkmalPuani--; KopruEkibi = true;
            return true;
        }

        // ---------------- Savaş emirleri ----------------

        /// <summary>Sınıf verilmezse önce tüfekli, o yoksa en kalabalık sınıf gider.</summary>
        public bool BirlikKaydir(int kaynak, int hedef, Sinif? istenen = null)
        {
            var a = Bolgeler[kaynak].Askerler; Sinif s = istenen ?? Sinif.Tufekli;
            if (istenen == null && a[0] == 0) for (int i = 0; i < a.Length; i++) if (a[i] > a[(int)s]) s = (Sinif)i;
            return Durum == MacDurumu.Savas && Tasi(kaynak, hedef, s);
        }

        public int YoldakiBirlik(int hedef) => Yolda(hedef, false) + Yolda(hedef, true);

        public bool ItebilirMi(int bolge)
        {
            var b = Bolgeler[bolge];
            return Durum == MacDurumu.Savas && !Ayar.Cikarma && Hava != HavaDurumu.Firtina && !IkinciHat && Evre == SaldiriEvresi.IlkSaldiri
                && !b.Itiyor && b.Mevzi == Mevzi.On && b.DusmanKuvvet > 0 && b.AskerGucu(true) * b.Carpan > EtkinDusman(b);
        }

        public bool ItmeyeBasla(int bolge)
        {
            if (!ItebilirMi(bolge)) return false;
            Bolgeler[bolge].Itme = ItmeAsamasi.KarsiKiyi;
            Bolgeler[bolge].ItmeIlerleme = 0f;
            Bildir(Bolgeler[bolge].Ad + ": karşı taarruz başladı");
            return true;
        }

        public bool GeriCekil()
        {
            if (Durum != MacDurumu.Savas || !CekilmeHakki) return false;
            if (Ayar.Cikarma) GemilereAl(); else Cekil(Ayar.PlanliKurtulma);
            return true;
        }

        /// <summary>Çıkarma yapan oyuncu birliklerini bir kez gemilere alıp başka kıyıyı dener; saat işlemeye devam eder.</summary>
        void GemilereAl()
        {
            CekilmeHakki = false;
            YoldakileriTopla(); int birlik = 0;
            foreach (var b in Bolgeler) { birlik += b.Birlik; YedekTank[0] += b.Tanklar[0]; YedekTank[1] += b.Tanklar[1]; b.Bosalt(); }
            YerlesecekBirlik = (int)Math.Floor(birlik * Ayar.PlanliKurtulma + 0.0001f);
            AskerPuani += Ayar.CekilmeAskerPuani;
            yenidenCikarma = true; Durum = MacDurumu.Planlama; Durduruldu = false;
            Bildir("Birlikler gemilere alındı, yeni kıyı seç");
        }

        /// <summary>Kıyı alındı: savunanın üç bölgelik ikinci hattı kaldı.</summary>
        void KiyiAlindi(Bolge b)
        {
            Bildir(b.Ad + " alındı. Birlikler gemilere bindi, ikinci hat için yeniden çıkacaklar");
            IkinciHat = true;
            DusmanNakilleri.Clear(); YoldakileriTopla(); int birlik = Ayar.IkinciHatEkBirlik, kamyon = KamyonSayisi;
            foreach (var q in Bolgeler) { birlik += q.Birlik; YedekTank[0] += q.Tanklar[0]; YedekTank[1] += q.Tanklar[1]; }
            Bolgeler = Kur(Ayar.IkinciHat);
            PlaniUygula(PlanUret(Ayar.AnaSaldiri, 3, 2), 3);
            YerlesecekBirlik = birlik;
            AskerPuani += Ayar.CekilmeAskerPuani;
            IkmalPuani += Ayar.CekilmeIkmalPuani + kamyon;
            Dalgalar.Clear(); CepheUcaksavarSok();
            IkinciHatYerleri(false, false); HaneleriSifirla();
            Durum = MacDurumu.IkinciHatPlanlama; Durduruldu = false;
        }

        void CepheUcaksavarSok()
        {
            for (int i = 0; i < 5; i++) { HavaPuani += Ucaksavar(Hedef.Cephe + i); ucaksavar.Remove(Hedef.Cephe + i); }
            foreach (var f in Filolar) if (f.Gorev == FiloGorevi.Devriye && f.Hedef >= Hedef.Cephe) f.Gorev = FiloGorevi.Yerde;
        }

        void Cekil(float kurtulma)
        {
            CekilmeHakki = false; IkinciHat = true;
            DusmanNakilleri.Clear(); YoldakileriTopla(); int birlik = 0, dusmanSol = 0, dusmanOrta = 0, dusmanSag = 0; var tank = new int[3]; var bizim = new int[2];
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                birlik += Bolgeler[i].Birlik; bizim[0] += Bolgeler[i].Tanklar[0]; bizim[1] += Bolgeler[i].Tanklar[1]; tank[i <= 1 ? 0 : i == 2 ? 1 : 2] += Bolgeler[i].DusmanTank;
                if (i <= 1) dusmanSol += Bolgeler[i].DusmanBirlik;
                else if (i == 2) dusmanOrta += Bolgeler[i].DusmanBirlik;
                else dusmanSag += Bolgeler[i].DusmanBirlik;
            }
            int kamyon = KamyonSayisi;
            Bolgeler = Kur(Ayar.IkinciHat);
            Dalgalar.Clear(); CepheUcaksavarSok();
            Bolgeler[0].DusmanBirlik = dusmanSol;
            Bolgeler[1].DusmanBirlik = dusmanOrta;
            Bolgeler[2].DusmanBirlik = dusmanSag;
            for (int i = 0; i < 3; i++) Bolgeler[i].DusmanTank = tank[i];
            for (int i = 0; i < 2; i++) YedekTank[i] += (int)Math.Ceiling(bizim[i] * kurtulma - 0.0001f);
            HaneleriSifirla();
            YerlesecekBirlik = (int)Math.Floor(birlik * kurtulma + 0.0001f) + Ayar.IkinciHatEkBirlik;
            AskerPuani += Ayar.CekilmeAskerPuani;
            IkmalPuani += Ayar.CekilmeIkmalPuani + kamyon;   // yollar baştan çizilir
            Durum = MacDurumu.IkinciHatPlanlama;
            Durduruldu = false;
            IkinciHatYerleri(true, kurtulma >= Ayar.PlanliKurtulma);
            Bildir(kurtulma >= Ayar.PlanliKurtulma ? "Planlı çekilme: ikinci hattı kur" : "Hat yarıldı: ikinci hattı kur");
        }

        void HaneleriSifirla() { foreach (var h in Haneler) h.Toplanma = -1; VagonlariDuzelt(); foreach (var v in Vagonlar) if (v.Yuk == VagonYuku.Cephane) v.Hedef = -1; foreach (var b in Bombacilar) b.Hedef = -1; }

        public bool DurdurmayiDegistir()
        {
            if (Durum != MacDurumu.Savas || (!Durduruldu && KalanDurdurma <= 0f)) return false;
            Durduruldu = !Durduruldu;
            return true;
        }

        // ---------------- Zaman ----------------

        /// <summary>Gerçek saniye cinsinden ilerletir. Uzun adımlar küçük parçalara bölünür.</summary>
        public void Ilerlet(float saniye)
        {
            if (Durum != MacDurumu.Savas) return;
            if (Durduruldu)
            {
                KalanDurdurma = Math.Max(0f, KalanDurdurma - saniye);
                if (KalanDurdurma <= 0f) Durduruldu = false;
                return;
            }
            float kalan = saniye / Ayar.SaatSaniye;
            while (kalan > 1e-6f && Durum == MacDurumu.Savas)
            {
                float adim = Math.Min(kalan, 0.02f);
                Adim(adim);
                kalan -= adim;
            }
        }

        void Adim(float dh)
        {
            Saat += dh; EvreSaati += dh;
            foreach (var v in Vardiyalar) if (v.HazirlikSaat > 0f) v.HazirlikSaat -= dh;
            foreach (var b in Bolgeler) { if (b.MevziSaat > 0f) b.MevziSaat -= dh; if (b.SersemSaat > 0f) b.SersemSaat -= dh; if (b.InisSaat > 0f) b.InisSaat -= dh; b.SiperHasari = Math.Max(0f, b.SiperHasari - Ayar.SiperOnarim * dh); b.DusmanSiperHasari = Math.Max(0f, b.DusmanSiperHasari - Ayar.SiperOnarim * dh); }
            for (int i = puanIadeleri.Count - 1; i >= 0; i--)
            {
                puanIadeleri[i] -= dh;
                if (puanIadeleri[i] <= 0f) { puanIadeleri.RemoveAt(i); IkmalPuani += Ayar.VardiyaBedeli; }
            }
            NakilAdimi(dh); UretimAdimi(dh); BombaciAdimi(dh);
            InsaatAdimi(dh);
            OlayAdimi(dh); HavaAdimi(dh);
            if (Durum != MacDurumu.Savas) return;

            IkmaliDagit();
            for (int i = 0; i < Bolgeler.Length && Durum == MacDurumu.Savas; i++) if (Evre != SaldiriEvresi.Ara || Bolgeler[i].Itiyor) Cephe(Bolgeler[i], dh);
            if (Durum == MacDurumu.Savas) SavunanYapayZeka(dh);
            if (Ayar.Cikarma && Durum == MacDurumu.Savas) CikarmaAdimi(dh);
            if (Durum == MacDurumu.Savas) EvreyiIlerlet();
        }

        /// <summary>Hat çalışıyorsa saatte cepheye varan yük: kömürün ve trenin izin verdiğinin küçüğü.</summary>
        public float TrenYuku => !HatTamam || TrenArizaSaat > 0f ? 0f : Math.Min(KomurGeliri * Ayar.KomurYuk, TrenKapasitesi);

        /// <summary>Önce kamyonlar kendi bölgesini doyurur, sonra tren kalan ihtiyacı orantılı paylaştırır.</summary>
        void IkmaliDagit()
        {
            float kamyonYuk = (IkinciHat ? Ayar.IkinciHatKamyonYuk : Ayar.KamyonYuk);
            float depo = DepoKapaliSaat > 0f ? 0f : DepoYarimSaat > 0f ? 0.5f : 1f;
            float tren = VagonToplami(VagonYuku.Cephane, -1) * depo, hava = HavaYuku;
            // Uçakların yakıtı önce trenden, yetmezse kamyonlardan kesilir.
            float trendenKesilen = Math.Min(tren, hava);
            tren -= trendenKesilen; hava -= trendenKesilen;
            float kamyonToplam = 0f; for (int i = 0; i < Bolgeler.Length; i++) if (Bolgeler[i].Kamyon > 0) kamyonToplam += Bolgeler[i].Kamyon * kamyonYuk * KamyonVerimi(i) * depo;
            float kamyonOran = kamyonToplam <= 0f ? 0f : Math.Max(0f, 1f - hava / kamyonToplam) * depo;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                var b = Bolgeler[i]; float gerek = b.GerekenYuk(Ayar);
                b.GelenYuk = b.Kamyon == 0 ? 0f : Math.Min(gerek, b.Kamyon * kamyonYuk * KamyonVerimi(i) * kamyonOran);
            }
            // Bir bölgeye ayrılan vagon önce orayı doyurur, artanı ortak yüke katılır.
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                float v = VagonToplami(VagonYuku.Cephane, i) * depo; if (v <= 0f) continue;
                float ac = Bolgeler[i].GerekenYuk(Ayar) - Bolgeler[i].GelenYuk, ver = Math.Min(ac, v * Math.Max(0.85f, IstasyonPayi(i)));
                Bolgeler[i].GelenYuk += ver; tren += Math.Max(0f, v - ver);
            }
            // Trenin yükü istasyona yakın bölgelere ağırlıkla dağılır, uzak bölge yolda kaybın kalanını alır.
            float agirlik = 0f;
            for (int i = 0; i < Bolgeler.Length; i++) agirlik += (Bolgeler[i].GerekenYuk(Ayar) - Bolgeler[i].GelenYuk) * IstasyonPayi(i);
            float oran = agirlik <= 0f ? 0f : tren / agirlik;
            for (int i = 0; i < Bolgeler.Length; i++)
            {
                var b = Bolgeler[i];
                float gerek = b.GerekenYuk(Ayar), pay = IstasyonPayi(i);
                b.GelenYuk += (gerek - b.GelenYuk) * Math.Min(pay, pay * oran);
                b.Carpan = Math.Max(Ayar.EnAzCarpan, CarpanBul(b.GelenYuk, gerek));
            }
        }

        public static float CarpanBul(float gelen, float gereken)
        {
            if (gereken <= 0f || gelen >= gereken - 0.001f) return 1f;
            return gelen >= gereken * 0.5f - 0.001f ? 0.75f : 0.5f;
        }

        /// <summary>Çıkarma: güçlü olan taraf kazanır; çıkan birlik erir ya da savunma hattı yıpranır.</summary>
        void CikarmaCephesi(Bolge b, float dh)
        {
            if (b.Kuvvet <= 0 || b.InisSaat > 0f) return;
            TankAvi(b, dh);
            float fark = b.Guc - EtkinDusman(b) - (1f - b.DusmanSiperHasari);   // savunanın sağlam siperi: +1
            if (b.DusmanKuvvet <= 0) fark = Math.Max(fark, 0.5f);   // boş siperi en küçük birlik bile alır
            // Ele geçen siperde tutunan birlik ilerlemez ama yavaş erir; savunan hattını biraz onarır.
            bool tutun = b.Mevzi == Mevzi.Geri; if (tutun && fark > 0f) { b.Dayaniklilik = Math.Min(100f, b.Dayaniklilik + 2f * dh); return; }
            if (fark > 0f)
            {
                b.Dayaniklilik -= Ayar.HasarKatsayisi * fark * dh * (Islak ? 0.75f : 1f);
                if (b.Dayaniklilik > 0f) return;
                b.Dayaniklilik = 0f;
                if (IkinciHat) { Durum = MacDurumu.Kazanildi; Bildir(b.Ad + " alındı, savunma çöktü"); }
                else KiyiAlindi(b);
            }
            else if (fark < 0f)
            {
                b.DusmanKayipSayaci += dh / (Ayar.CikarmaKayipSaat * (tutun ? Ayar.SiperKayipYavas : 1f));
                if (b.DusmanKayipSayaci < 1f) return;
                b.DusmanKayipSayaci -= 1f; b.Eksilt();
                Bildir(b.Ad + ": bir birlik kaybedildi");
            }
        }

        void CikarmaAdimi(float dh)
        {
            // Süre sınırı yok: tek birlik kalana kadar saldırı sürer.
            if (ToplamBirlik + ToplamTank == 0)
            {
                Durum = MacDurumu.Kaybedildi; Bildir("Kıyıda birlik kalmadı");
            }
        }

        void Cephe(Bolge b, float dh)
        {
            if (Ayar.Cikarma) { CikarmaCephesi(b, dh); return; }
            if (b.DusmanKuvvet <= 0 && !b.Itiyor) return;
            TankAvi(b, dh);
            float fark = EtkinDusman(b) - b.Guc;
            if (b.Itiyor)
            {
                if (fark >= 0f && b.DusmanKuvvet > 0)
                {
                    // Düşman üstünse taarruz durmaz, birlikler birer birer erir; hepsi biterse kırılır.
                    b.ItmeKayip += dh / Ayar.ItmeKayipSaat; if (b.ItmeKayip < 1f) return; b.ItmeKayip -= 1f; b.Eksilt(); Bildir(b.Ad + ": taarruzda bir birlik kaybedildi");
                    if (b.Kuvvet == 0) { b.Itme = ItmeAsamasi.KendiHatti; b.ItmeIlerleme = 0f; Bildir(b.Ad + ": taarruz eden birliklerin hepsi kayıp"); }
                    return;
                }
                b.ItmeIlerleme += dh / (Ayar.ItmeAsamaSaat * (Islak ? 2f : 1f));
                if (b.ItmeIlerleme >= 1f)
                {
                    b.ItmeIlerleme = 0f;
                    if (b.Itme == ItmeAsamasi.DusmanDeposu) { DepoAlindi = true; Durum = MacDurumu.Kazanildi; Bildir("Düşman deposu alındı, ikinci saldırı önlendi"); return; }
                    b.Itme = ItmeAsamasi.DusmanDeposu;
                    Bildir(b.Ad + ": karşı kıyı tutuldu");
                }
            }
            if (fark > 0f)
            {
                b.Dayaniklilik -= Ayar.HasarKatsayisi * fark * dh * (b.Mevzi == Mevzi.Geri ? Ayar.GeriSiperHasar : 1f);
                if (b.Dayaniklilik <= 0f) { b.Dayaniklilik = 0f; BolgeDustu(b); }
            }
            else if (fark < 0f && b.DusmanKuvvet > 0 && b.Mevzi == Mevzi.On)
            {
                b.DusmanKayipSayaci += dh / Ayar.DusmanKayipSaat;
                if (b.DusmanKayipSayaci >= 1f) { b.DusmanKayipSayaci -= 1f; if (b.DusmanBirlik > 0) b.DusmanBirlik--; else b.DusmanTank--; }
            }
        }

        void BolgeDustu(Bolge b)
        {
            Bildir(b.Ad + " düştü");
            if (CekilmeHakki) Cekil(Ayar.BozgunKurtulma);
            else Durum = MacDurumu.Kaybedildi;
        }

        void EvreyiIlerlet()
        {
            if (Ayar.Cikarma) return;
            if (Evre == SaldiriEvresi.IlkSaldiri && EvreSaati >= Ayar.IlkSaldiriSaat)
            {
                Evre = SaldiriEvresi.Ara; EvreSaati = 0f;
                PlaniUygula(PlanUret(Ayar.IkinciSaldiri), 2);
                Dalgalar.Clear();
                Bildir($"İlk saldırı durdu. {Ayar.AraSaat + ikinciSaldiriGecikme:0} saat sonra ikincisi gelecek"); AraOlayi();
            }
            else if (Evre == SaldiriEvresi.Ara && EvreSaati >= Ayar.AraSaat + ikinciSaldiriGecikme)
            {
                Evre = SaldiriEvresi.IkinciSaldiri; EvreSaati = 0f;
                DalgalariKur(Ayar.IkinciSaldiriDalga);
                Bildir("İkinci saldırı başladı");
            }
            else if (Evre == SaldiriEvresi.IkinciSaldiri && EvreSaati >= Ayar.IkinciSaldiriSaat)
            {
                Durum = MacDurumu.Kazanildi;
                Bildir("İki saldırı da durduruldu");
            }
        }
    }
}
