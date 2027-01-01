using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum YapiTuru { Maden, Fabrika, Istasyon, Kisla, TankFabrikasi, UcakFabrikasi }

    /// <summary>Kural çekirdeği Unity'ye bağlı olmadığı için konumlar iki sayıdır: x doğu, z kuzey.</summary>
    public struct Nokta
    {
        public float X, Z;
        public Nokta(float x, float z) { X = x; Z = z; }
        public float Uzaklik(Nokta b) { float dx = X - b.X, dz = Z - b.Z; return (float)Math.Sqrt(dx * dx + dz * dz); }
    }

    public sealed class Yapi
    {
        public YapiTuru Tur;
        public Nokta Yer;
    }

    /// <summary>
    /// Döşenmiş bir ray kesimi. Uzunluk ve suyun üstünden geçen kısım haritadan ölçülür.
    /// </summary>
    public sealed class RayKesimi
    {
        public Nokta A, B;
        public float Uzunluk;
        public float KopruUzunlugu;
        /// <summary>0'dan büyükse kopuk; onarım sürüyor.</summary>
        public float OnarimSaat;
        public bool Kopru => KopruUzunlugu > 0f;
        public bool Kopuk => OnarimSaat > 0f;
    }

    public sealed partial class Mac
    {
        public readonly List<Yapi> Yapilar = new List<Yapi>();
        public readonly List<RayKesimi> Raylar = new List<RayKesimi>();
        public float Celik { get; private set; }
        public float Kereste { get; private set; }

        /// <summary>Cephe bölgelerinin haritadaki yeri; sahne kurulurken verilir.</summary>
        public Nokta[] BolgeYerleri { get; private set; } = new Nokta[0];
        public Nokta[] KomurYataklari { get; private set; } = new Nokta[0];

        public event Action HatDegisti;

        /// <summary>Maden, fabrika ve cephe istasyonu kesintisiz rayla bağlıysa doğru.</summary>
        public bool HatTamam { get; private set; }
        /// <summary>Hat eksiksiz döşendi mi; kopuk ray bunu bozmaz.</summary>
        public bool HatDosendi { get; private set; }
        /// <summary>Trenin gittiği yolun uzunluğu.</summary>
        public float HatUzunlugu { get; private set; }
        /// <summary>Trenin sırayla geçtiği noktalar: maden, fabrika, istasyon.</summary>
        public readonly List<Nokta> Guzergah = new List<Nokta>();

        Nokta[] ikinciYerler;

        public void HaritayiVer(Nokta[] bolgeler, Nokta[] yataklar, Nokta[] ikinci = null)
        {
            BolgeYerleri = bolgeler; KomurYataklari = yataklar; ikinciYerler = ikinci;
            HattiHesapla();
        }

        void InsaatiKur() { Celik = Ayar.BaslangicCelik; Kereste = Ayar.BaslangicKereste; }

        /// <summary>İkinci hatta geçince bölgelerin yeri değişir. Planlı çekilmede istasyon sökülür, bozgunda düşmana kalır.</summary>
        void IkinciHatYerleri(bool istasyonSok, bool geriVer)
        {
            if (ikinciYerler != null) BolgeYerleri = ikinciYerler;
            var i = Bul(YapiTuru.Istasyon);
            if (istasyonSok && i != null)
            {
                Yapilar.Remove(i);
                if (geriVer) { Celik += Ayar.IstasyonCelik; Kereste += Ayar.IstasyonKereste; }
                Bildir(geriVer ? "Cephe istasyonu söküldü, yenisini geriye kur" : "Cephe istasyonu kaybedildi, yenisini kur");
            }
            Celik = Math.Min(Ayar.MalzemeSiniri, Celik + 4f); Kereste = Math.Min(Ayar.MalzemeSiniri, Kereste + 4f);
            HattiHesapla();
        }

        public Yapi Bul(YapiTuru t)
        {
            foreach (var y in Yapilar) if (y.Tur == t) return y;
            return null;
        }

        public void YapiBedeli(YapiTuru t, out float celik, out float kereste)
        {
            switch (t)
            {
                case YapiTuru.Maden: celik = Ayar.MadenCelik; kereste = Ayar.MadenKereste; break;
                case YapiTuru.Fabrika: celik = Ayar.FabrikaCelik; kereste = Ayar.FabrikaKereste; break;
                case YapiTuru.Istasyon: celik = Ayar.IstasyonCelik; kereste = Ayar.IstasyonKereste; break;
                case YapiTuru.Kisla: celik = 2f; kereste = 5f; break;
                case YapiTuru.TankFabrikasi: celik = 6f; kereste = 4f; break;
                default: celik = 4f; kereste = 5f; break;
            }
        }

        public static string YapiAdi(YapiTuru t) => t == YapiTuru.Maden ? "Kömür madeni" : t == YapiTuru.Fabrika ? "Fabrika" : t == YapiTuru.Istasyon ? "Cephe istasyonu" : t == YapiTuru.Kisla ? "Kışla" : t == YapiTuru.TankFabrikasi ? "Tank fabrikası" : "Uçak fabrikası";

        /// <summary>Neden kurulamadığını söyler; kurulabiliyorsa null döner. Zeminin düzlüğünü harita denetler.</summary>
        public string YapiEngeli(YapiTuru t, Nokta yer)
        {
            if (Bitti) return "Maç bitti";
            if (t != YapiTuru.Istasyon && Bul(t) != null) return YapiAdi(t) + " zaten kurulu";
            YapiBedeli(t, out float c, out float k);
            if (Celik < c) return $"Çelik yetmiyor ({c:0})";
            if (Kereste < k) return $"Kereste yetmiyor ({k:0})";
            if (t == YapiTuru.Maden)
            {
                foreach (var y in KomurYataklari) if (y.Uzaklik(yer) <= Ayar.YatakYaricapi) return null;
                return "Maden yalnız kömür yatağına kurulur";
            }
            foreach (var y in Yapilar) if (y.Yer.Uzaklik(yer) < 32f) return "Başka yapıya çok yakın";
            return null;
        }

        public bool YapiKur(YapiTuru t, Nokta yer)
        {
            if (YapiEngeli(t, yer) != null) return false;
            YapiBedeli(t, out float c, out float k);
            var eski = t == YapiTuru.Istasyon ? Bul(t) : null;
            if (eski != null) Yapilar.Remove(eski);
            Celik -= c; Kereste -= k;
            Yapilar.Add(new Yapi { Tur = t, Yer = yer });
            HattiHesapla();
            return true;
        }

        /// <summary>Planlamada yıkmak malzemenin tamamını, savaşta yarısını geri verir.</summary>
        public bool YapiSok(YapiTuru t)
        {
            var y = Bul(t);
            if (y == null || Bitti) return false;
            YapiBedeli(t, out float c, out float k);
            float oran = PlanlamaVar ? 1f : 0.5f;
            Celik += c * oran; Kereste += k * oran;
            Yapilar.Remove(y);
            if (UretimBinasi(t)) { var h = Hane(t); while (h.Sira.Count > 0) UretimIptal(t, 0); }
            VagonlariDuzelt(); HattiHesapla();
            return true;
        }

        public void RayBedeli(float uzunluk, float kopru, out float celik, out float kereste)
        {
            celik = uzunluk * Ayar.RayCelik / 100f + kopru * Ayar.KopruCelik / 100f;
            kereste = uzunluk * Ayar.RayKereste / 100f;
        }

        public bool RayDose(Nokta a, Nokta b, float uzunluk, float kopru)
        {
            if (Bitti || uzunluk < 1f) return false;
            RayBedeli(uzunluk, kopru, out float c, out float k);
            if (Celik < c - 0.001f || Kereste < k - 0.001f) return false;
            Celik -= c; Kereste -= k;
            Raylar.Add(new RayKesimi { A = a, B = b, Uzunluk = uzunluk, KopruUzunlugu = kopru });
            HattiHesapla();
            return true;
        }

        public bool RaySok(RayKesimi r)
        {
            if (Bitti || !Raylar.Remove(r)) return false;
            RayBedeli(r.Uzunluk, r.KopruUzunlugu, out float c, out float k);
            float oran = PlanlamaVar ? 1f : 0.5f;
            Celik += c * oran; Kereste += k * oran;
            HattiHesapla();
            return true;
        }

        // ---------------- Hat hesabı ----------------

        /// <summary>En kısa ray yolunu bulur. Uçları birbirine yakın kesimler bağlı sayılır.</summary>
        List<Nokta> Yol(Nokta bas, Nokta son, bool kopukGec, out float uzunluk)
        {
            uzunluk = 0f;
            var n = new List<Nokta> { bas, son };
            var kenar = new List<(int a, int b, float u)>();
            int Dugum(Nokta p) { for (int i = 0; i < n.Count; i++) if (n[i].Uzaklik(p) <= (i < 2 ? Ayar.YapiBaglanti : Ayar.RayBaglanti)) return i; n.Add(p); return n.Count - 1; }
            foreach (var r in Raylar)
            {
                if (r.Kopuk && !kopukGec) continue;
                kenar.Add((Dugum(r.A), Dugum(r.B), r.Uzunluk));
            }
            if (bas.Uzaklik(son) <= Ayar.YapiBaglanti * 1.6f) kenar.Add((0, 1, bas.Uzaklik(son)));
            var d = new float[n.Count]; var onceki = new int[n.Count]; var bitti = new bool[n.Count];
            for (int i = 0; i < d.Length; i++) { d[i] = float.MaxValue; onceki[i] = -1; }
            d[0] = 0f;
            for (;;)
            {
                int s = -1;
                for (int i = 0; i < d.Length; i++) if (!bitti[i] && d[i] < float.MaxValue && (s < 0 || d[i] < d[s])) s = i;
                if (s < 0) return null;
                if (s == 1) break;
                bitti[s] = true;
                foreach (var (a, b, u) in kenar)
                {
                    int o = a == s ? b : b == s ? a : -1;
                    if (o >= 0 && d[s] + u < d[o]) { d[o] = d[s] + u; onceki[o] = s; }
                }
            }
            uzunluk = d[1];
            var yol = new List<Nokta>();
            for (int i = 1; i >= 0; i = onceki[i]) yol.Add(n[i]);
            yol.Reverse();
            return yol;
        }

        void HattiHesapla()
        {
            HatTamam = false; HatDosendi = false; HatUzunlugu = 0f; Guzergah.Clear();
            var m = Bul(YapiTuru.Maden); var f = Bul(YapiTuru.Fabrika); var i = Bul(YapiTuru.Istasyon);
            if (m != null && f != null && i != null)
            {
                foreach (bool kopuk in new[] { false, true })
                {
                    var y1 = Yol(m.Yer, f.Yer, kopuk, out float u1); var y2 = Yol(f.Yer, i.Yer, kopuk, out float u2);
                    if (y1 == null || y2 == null) continue;
                    HatDosendi = true; HatTamam = !kopuk; HatUzunlugu = u1 + u2;
                    Guzergah.AddRange(y1); for (int k = 1; k < y2.Count; k++) Guzergah.Add(y2[k]);
                    break;
                }
            }
            HatDegisti?.Invoke();
        }

        /// <summary>Kısa hatta tren daha çok sefer yapar. Saatte taşınabilecek en çok yük.</summary>
        public float TrenKapasitesi => HatUzunlugu <= 0f ? 0f : Math.Min(Ayar.TrenEnCok, Ayar.TrenKapasite * 100f / Math.Max(100f, HatUzunlugu));

        public float KomurGeliri
        {
            get
            {
                if (Bul(YapiTuru.Maden) == null || MadenKapaliSaat > 0f) return 0f;
                float y = 0f;
                foreach (var v in Vardiyalar) if (v.Calisiyor) y += Ayar.VardiyaKomur;
                return KomurDamariSaat > 0f ? y * 1.5f : y;
            }
        }

        /// <summary>İstasyona yakın bölge trenin yükünü tam alır; uzaktaki azını alır.</summary>
        public float IstasyonPayi(int bolge)
        {
            var i = Bul(YapiTuru.Istasyon);
            if (i == null || bolge >= BolgeYerleri.Length) return 0f;
            float d = i.Yer.Uzaklik(BolgeYerleri[bolge]);
            if (d <= Ayar.IstasyonMenzil) return 1f;
            if (d >= Ayar.IstasyonMenzil * 3f) return 0.25f;
            return 1f - 0.75f * (d - Ayar.IstasyonMenzil) / (Ayar.IstasyonMenzil * 2f);
        }

        void InsaatAdimi(float dh)
        {
            bool degisti = false;
            if (Hava != HavaDurumu.Firtina)
                foreach (var r in Raylar)
                    if (r.OnarimSaat > 0f)
                    {
                        r.OnarimSaat -= dh;
                        if (r.OnarimSaat <= 0f) { r.OnarimSaat = 0f; degisti = true; Bildir(r.Kopru ? "Tren köprüsü onarıldı" : "Ray onarıldı"); }
                    }
            if (degisti) HattiHesapla();
            // Malzeme vagonunun kömürü fabrikada çelik ve keresteye döner. Hat kurulana kadar depo az da olsa malzeme yollar.
            float u = (HatTamam ? VagonToplami(VagonYuku.Malzeme, -1) / Ayar.KomurYuk * Ayar.KomurCelik : 0f) * dh + Ayar.DepoMalzeme * dh;
            Celik = Math.Max(Celik, Math.Min(Ayar.MalzemeSiniri, Celik + u)); Kereste = Math.Max(Kereste, Math.Min(Ayar.MalzemeSiniri, Kereste + u));
        }

        /// <summary>Bombardımanın vuracağı kesim: varsa köprü, yoksa cepheye en yakın ray.</summary>
        public RayKesimi ZayifKesim()
        {
            RayKesimi e = null; float en = float.MaxValue;
            foreach (var r in Raylar)
            {
                if (r.Kopuk) continue;
                float d = 9999f;
                var orta = new Nokta((r.A.X + r.B.X) / 2f, (r.A.Z + r.B.Z) / 2f);
                foreach (var b in BolgeYerleri) d = Math.Min(d, b.Uzaklik(orta));
                if (r.Kopru) d -= 5000f;
                if (d < en) { en = d; e = r; }
            }
            return e;
        }

        /// <summary>Hattın cepheye en yakın yeri; yakınsa düşman topçusu ve uçağı onu daha çok seçer.</summary>
        public float HatTehlikesi
        {
            get
            {
                float en = 9999f;
                foreach (var r in Raylar) foreach (var b in BolgeYerleri) en = Math.Min(en, Math.Min(b.Uzaklik(r.A), b.Uzaklik(r.B)));
                return en >= 9999f ? 0f : Math.Max(0f, Math.Min(1f, (220f - en) / 160f));
            }
        }

        public void RayiVur(float hasar = 1f)
        {
            var r = ZayifKesim();
            if (r == null) return;
            float s = r.Kopru ? (KopruEkibi ? Ayar.EkipliKopruOnarimSaat : Ayar.KopruOnarimSaat) : (KopruEkibi ? 1f : 1.5f);
            if (hasar < 1f) s = Math.Min(s, 1f);
            if (Hava == HavaDurumu.Yagmur) s += 1f;
            r.OnarimSaat = s;
            HattiHesapla();
            Bildir(r.Kopru ? "Tren köprüsü yıkıldı, hat koptu" : "Ray vuruldu, hat koptu");
        }

        public float KopukKalanSaat { get { float e = 0f; foreach (var r in Raylar) e = Math.Max(e, r.OnarimSaat); return e; } }
    }
}
