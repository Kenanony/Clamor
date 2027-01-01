using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum TankTuru { Orta, Agir }
    public enum UcakTuru { Avci, Bombaci }
    public enum VagonYuku { Cephane, Parca, Malzeme }

    /// <summary>Bir milletin tankı. Güç değerleri tüfekli birliğiyle aynı ölçektedir.</summary>
    public sealed class TankBilgi { public string Ad, Arti, Eksi; public float Savunma, Taarruz, Yuk, Uretim, Celik, Yol; }

    public static class Tanklar
    {
        /// <summary>Bizim tankımızın düşman tankına karşı ek gücü.</summary>
        public const float ZirhaEk = 0.75f;
        static readonly TankBilgi[][] tablo =
        {
            new[]
            {
                new TankBilgi { Ad = "Somua S35", Savunma = 2.2f, Taarruz = 3f, Yuk = 1.5f, Uretim = 6f, Celik = 3f, Yol = 0.8f, Arti = "Hızlı ve iyi zırhlı", Eksi = "Kulede tek kişi, siperde orta karar" },
                new TankBilgi { Ad = "Char B1 bis", Savunma = 4f, Taarruz = 3f, Yuk = 3f, Uretim = 10f, Celik = 5f, Yol = 1.6f, Arti = "Kalın zırh, siperde kale gibi", Eksi = "Çok yakıt yakar, yavaş" },
            },
            new[]
            {
                new TankBilgi { Ad = "Cromwell", Savunma = 2f, Taarruz = 3.2f, Yuk = 1.5f, Uretim = 6f, Celik = 3f, Yol = 0.6f, Arti = "En hızlı tank, taarruzda güçlü", Eksi = "Siperde orta karar" },
                new TankBilgi { Ad = "Churchill", Savunma = 4.2f, Taarruz = 2.6f, Yuk = 2.5f, Uretim = 10f, Celik = 5f, Yol = 1.8f, Arti = "Kalın zırh, savunmada güçlü", Eksi = "Çok yavaş, taarruzda zayıf" },
            },
            new[]
            {
                new TankBilgi { Ad = "T-34/85", Savunma = 2.5f, Taarruz = 3.4f, Yuk = 1.25f, Uretim = 5f, Celik = 3f, Yol = 0.8f, Arti = "Ucuz, az yakar, taarruzda güçlü", Eksi = "Zırhı ağır tank kadar değil" },
                new TankBilgi { Ad = "IS-2", Savunma = 3.6f, Taarruz = 4.4f, Yuk = 2.5f, Uretim = 10f, Celik = 5f, Yol = 1.5f, Arti = "Oyundaki en ağır taarruz", Eksi = "Pahalı ve yavaş" },
            },
            new[]
            {
                new TankBilgi { Ad = "Panzer IV", Savunma = 2.6f, Taarruz = 2.8f, Yuk = 1.5f, Uretim = 6f, Celik = 3f, Yol = 0.8f, Arti = "Dengeli, iyi top", Eksi = "Yan zırhı ince" },
                new TankBilgi { Ad = "Tiger I", Savunma = 4.6f, Taarruz = 3.8f, Yuk = 3.5f, Uretim = 12f, Celik = 6f, Yol = 1.8f, Arti = "Oyundaki en güçlü savunma tankı", Eksi = "En pahalısı, çok yakıt yakar, yavaş" },
            },
        };
        public static TankBilgi Bilgi(Millet m, TankTuru t) => tablo[(int)m][(int)t];
    }

    /// <summary>Üretim sırasındaki tek iş. Tur; kışlada Sinif, tank fabrikasında TankTuru, uçak fabrikasında UcakTuru sırasıdır.</summary>
    public sealed class Siparis { public int Tur; public float Gereken, Biriken; public float Oran => Gereken <= 0f ? 1f : Math.Min(1f, Biriken / Gereken); }

    /// <summary>Kışla, tank fabrikası ya da uçak fabrikası.</summary>
    public sealed class Uretimhane
    {
        public YapiTuru Tur;
        public readonly List<Siparis> Sira = new List<Siparis>();
        /// <summary>Çıkan birliğin gideceği bölge; -1 yedekte bekler.</summary>
        public int Toplanma = -1;
        public int Uretilen;
    }

    /// <summary>Trenin bir vagonu. Cephanede Hedef -1 bütün cephe ya da bölge sırası, parçada üretim binasının türüdür.</summary>
    public sealed class Vagon { public VagonYuku Yuk = VagonYuku.Cephane; public int Hedef = -1; }

    /// <summary>Yoldaki birlik. Kaynak ya da hedef -1 ise yedektir.</summary>
    public sealed class Nakil { public bool Kosarak; public int Kaynak, Hedef; public Sinif Sinif; public int Tank = -1; public float KalanSaat, ToplamSaat; public float Oran => ToplamSaat <= 0f ? 1f : 1f - Math.Max(0f, KalanSaat) / ToplamSaat; }

    public sealed class Bombaci { public int Hedef = -1; public float KalanSaat; public bool Hazir => Hedef < 0 && KalanSaat <= 0f; }

    public sealed partial class Mac
    {
        public readonly int[] Yedek = new int[Askerler.SinifSayisi];
        public readonly int[] YedekTank = new int[2];
        public readonly Uretimhane[] Haneler = { new Uretimhane { Tur = YapiTuru.Kisla }, new Uretimhane { Tur = YapiTuru.TankFabrikasi }, new Uretimhane { Tur = YapiTuru.UcakFabrikasi } };
        public readonly Vagon[] Vagonlar = { new Vagon(), new Vagon(), new Vagon(), new Vagon() };
        public readonly List<Nakil> Nakiller = new List<Nakil>();
        public readonly List<Bombaci> Bombacilar = new List<Bombaci>();
        /// <summary>Üretim bitti: bina türü ve ürün sırası.</summary>
        public event Action<YapiTuru, int> Uretildi;
        public event Action<int> BombaVurdu;
        public event Action<int> TankVuruldu;

        public static bool UretimBinasi(YapiTuru t) => t >= YapiTuru.Kisla;
        public Uretimhane Hane(YapiTuru t) => Haneler[(int)t - (int)YapiTuru.Kisla];
        public int UzmanSiniri => Ayar.UzmanSiniri + (Bul(YapiTuru.Kisla) != null ? Ayar.KislaUzman : 0);

        // ---------------- Tren ----------------

        public float VagonPayi => TrenYuku / Vagonlar.Length;

        public bool VagonEmri(int vagon, VagonYuku yuk, int hedef = -1)
        {
            if (Bitti || vagon < 0 || vagon >= Vagonlar.Length) return false;
            if (yuk == VagonYuku.Parca && (hedef < (int)YapiTuru.Kisla || Bul((YapiTuru)hedef) == null)) return false;
            if (yuk == VagonYuku.Cephane && hedef >= Bolgeler.Length) return false;
            Vagonlar[vagon].Yuk = yuk; Vagonlar[vagon].Hedef = yuk == VagonYuku.Malzeme ? -1 : hedef;
            return true;
        }

        /// <summary>Hedefi kalmayan vagon kendiliğinden bütün cepheye döner.</summary>
        void VagonlariDuzelt()
        {
            foreach (var v in Vagonlar)
                if (v.Yuk == VagonYuku.Parca && Bul((YapiTuru)v.Hedef) == null || v.Yuk == VagonYuku.Cephane && v.Hedef >= Bolgeler.Length) { v.Yuk = VagonYuku.Cephane; v.Hedef = -1; }
        }

        float VagonToplami(VagonYuku y, int hedef) { float t = 0f; foreach (var v in Vagonlar) if (v.Yuk == y && v.Hedef == hedef) t += VagonPayi; return t; }

        /// <summary>Raya yakın bina vagonun yükünü tam alır, uzaktaki yarıdan biraz fazlasını.</summary>
        public bool RayaYakin(YapiTuru t)
        {
            var y = Bul(t); if (y == null) return false;
            foreach (var r in Raylar)
            {
                float dx = r.B.X - r.A.X, dz = r.B.Z - r.A.Z, u = dx * dx + dz * dz, k = u < 0.01f ? 0f : Math.Max(0f, Math.Min(1f, ((y.Yer.X - r.A.X) * dx + (y.Yer.Z - r.A.Z) * dz) / u));
                if (new Nokta(r.A.X + dx * k, r.A.Z + dz * k).Uzaklik(y.Yer) <= 70f) return true;
            }
            return false;
        }

        // ---------------- Üretim ----------------

        /// <summary>Binanın saatte işlediği yük: kendi atölyesi ve ona ayrılan vagonlar.</summary>
        public float UretimHizi(YapiTuru t) => Bul(t) == null || YanginSaat > 0f && YananYapi == t ? 0f : Ayar.TabanUretim + VagonToplami(VagonYuku.Parca, (int)t) * (RayaYakin(t) ? 1f : 0.6f);

        public void UretimBedeli(YapiTuru t, int tur, out float yuk, out float celik)
        {
            celik = 0f;
            if (t == YapiTuru.Kisla) yuk = (Sinif)tur == Sinif.Tufekli ? Ayar.TufekliUretim : Ayar.UzmanUretim;
            else if (t == YapiTuru.TankFabrikasi) { var b = Tanklar.Bilgi(Ayar.Millet, (TankTuru)tur); yuk = b.Uretim; celik = b.Celik; }
            else { yuk = (UcakTuru)tur == UcakTuru.Avci ? Ayar.AvciUretim : Ayar.BombaciUretim; celik = (UcakTuru)tur == UcakTuru.Avci ? Ayar.AvciCelik : Ayar.BombaciCelik; }
        }

        /// <summary>Neden sipariş verilemediğini söyler; verilebiliyorsa null.</summary>
        public string UretimEngeli(YapiTuru t, int tur)
        {
            if (Bitti) return "Maç bitti";
            if (Bul(t) == null) return "Önce binayı kur";
            var h = Hane(t); if (h.Sira.Count >= 5) return "Sıra dolu";
            UretimBedeli(t, tur, out _, out float c); if (Celik < c) return $"{c:0} çelik gerekiyor";
            if (t == YapiTuru.Kisla && tur > 0) { int n = SinifSayisi((Sinif)tur); foreach (var s in h.Sira) if (s.Tur == tur) n++; if (n >= UzmanSiniri) return $"Bu sınıftan en çok {UzmanSiniri} birlik"; }
            if (t == YapiTuru.UcakFabrikasi)
            {
                int n = 0; foreach (var s in h.Sira) if (s.Tur == tur) n++;
                if ((UcakTuru)tur == UcakTuru.Bombaci && Bombacilar.Count + n >= Ayar.BombaciSiniri) return $"En çok {Ayar.BombaciSiniri} bombardıman uçağı";
                if ((UcakTuru)tur == UcakTuru.Avci) { int u = n; foreach (var f in Filolar) u += f.Ucak; if (u >= Ayar.FiloSiniri * Ayar.FiloUcak) return "Bütün filolar dolu"; }
            }
            return null;
        }

        public bool UretimEkle(YapiTuru t, int tur)
        {
            if (UretimEngeli(t, tur) != null) return false;
            UretimBedeli(t, tur, out float y, out float c); Celik -= c;
            Hane(t).Sira.Add(new Siparis { Tur = tur, Gereken = y });
            return true;
        }

        public bool UretimIptal(YapiTuru t, int sira)
        {
            var h = Hane(t); if (Bitti || sira < 0 || sira >= h.Sira.Count) return false;
            UretimBedeli(t, h.Sira[sira].Tur, out _, out float c); Celik += c; h.Sira.RemoveAt(sira);
            return true;
        }

        void UretimAdimi(float dh)
        {
            foreach (var h in Haneler)
            {
                if (h.Sira.Count == 0 || Bul(h.Tur) == null) continue;
                var s = h.Sira[0]; s.Biriken += UretimHizi(h.Tur) * dh;
                if (s.Biriken < s.Gereken) continue;
                h.Sira.RemoveAt(0); h.Uretilen++;
                if (h.Sira.Count > 0) h.Sira[0].Biriken += s.Biriken - s.Gereken;
                if (h.Tur == YapiTuru.Kisla)
                {
                    Yedek[s.Tur]++; Bildir("Kışla: " + Askerler.Bilgi(Ayar.Millet, (Sinif)s.Tur).Ad + " birliği hazır");
                    if (h.Toplanma >= 0 && h.Toplanma < Bolgeler.Length) Tasi(-1, h.Toplanma, (Sinif)s.Tur);
                }
                else if (h.Tur == YapiTuru.TankFabrikasi)
                {
                    YedekTank[s.Tur]++; Bildir("Tank fabrikası: " + Tanklar.Bilgi(Ayar.Millet, (TankTuru)s.Tur).Ad + " hazır");
                    if (h.Toplanma >= 0 && h.Toplanma < Bolgeler.Length) TankTasi(-1, h.Toplanma, (TankTuru)s.Tur);
                }
                else if ((UcakTuru)s.Tur == UcakTuru.Bombaci) { Bombacilar.Add(new Bombaci()); Bildir("Bombardıman uçağı göreve hazır"); }
                else
                {
                    Filo en = null; foreach (var f in Filolar) if (f.Ucak < Ayar.FiloUcak && (en == null || f.Ucak > en.Ucak)) en = f;
                    if (en == null && Filolar.Count < Ayar.FiloSiniri) Filolar.Add(en = new Filo());
                    if (en != null) en.Ucak++; Bildir("Yeni avcı uçağı filoya katıldı");
                }
                Uretildi?.Invoke(h.Tur, s.Tur);
            }
        }

        // ---------------- Nakil ----------------

        public int BosKamyon { get { int n = Ayar.NakliyeKamyonu; foreach (var k in Nakiller) if (k.Tank < 0 && !k.Kosarak) n--; return n; } }

        public float TasimaSaati(int kaynak, int hedef, float yol)
        {
            float d = kaynak < 0 || hedef < 0 ? 1.5f : Math.Abs(kaynak - hedef);
            return Ayar.KaydirmaSaat * (0.5f + 0.2f * d) * yol * YolSuresi(kaynak, hedef);
        }

        int Yolda(int hedef, bool tank) { int n = 0; foreach (var k in Nakiller) if (k.Hedef == hedef && k.Tank >= 0 == tank) n++; return n; }

        public string TasimaEngeli(int kaynak, int hedef, bool tank)
        {
            if (Bitti) return "Maç bitti";
            if (kaynak == hedef) return "Zaten burada";
            if (kaynak >= 0 && Bolgeler[kaynak].Itiyor) return "Taarruzdaki birlik ayrılamaz";
            if (hedef >= 0 && !tank && Bolgeler[hedef].Birlik + Yolda(hedef, false) >= Ayar.BolgeBirlikSiniri) return Bolgeler[hedef].Ad + " dolu";
            if (hedef >= 0 && tank && Bolgeler[hedef].TankSayisi + Yolda(hedef, true) >= Ayar.BolgeTankSiniri) return Bolgeler[hedef].Ad + ": tank yeri dolu";
            if (!tank && Durum == MacDurumu.Savas && BosKamyon <= 0) return Ayar.Cikarma ? "Boş çıkarma teknesi yok" : "Boş nakliye kamyonu yok";
            return null;
        }

        /// <summary>Bir birliği herhangi bir bölgeden herhangi bir bölgeye kamyonla taşır; -1 yedektir. Planlamada anında olur.</summary>
        public bool Tasi(int kaynak, int hedef, Sinif s)
        {
            if (TasimaEngeli(kaynak, hedef, false) != null) return false;
            var a = kaynak < 0 ? Yedek : Bolgeler[kaynak].Askerler; if (a[(int)s] <= 0) return false;
            a[(int)s]--;
            if (PlanlamaVar) { (hedef < 0 ? Yedek : Bolgeler[hedef].Askerler)[(int)s]++; return true; }
            float t = TasimaSaati(kaynak, hedef, Askerler.Bilgi(Ayar.Millet, s).Yol); Nakiller.Add(new Nakil { Kaynak = kaynak, Hedef = hedef, Sinif = s, KalanSaat = t, ToplamSaat = t });
            return true;
        }

        public bool TankTasi(int kaynak, int hedef, TankTuru t)
        {
            if (TasimaEngeli(kaynak, hedef, true) != null) return false;
            var a = kaynak < 0 ? YedekTank : Bolgeler[kaynak].Tanklar; if (a[(int)t] <= 0) return false;
            a[(int)t]--;
            if (PlanlamaVar) { (hedef < 0 ? YedekTank : Bolgeler[hedef].Tanklar)[(int)t]++; return true; }
            float u = TasimaSaati(kaynak, hedef, Tanklar.Bilgi(Ayar.Millet, t).Yol); Nakiller.Add(new Nakil { Kaynak = kaynak, Hedef = hedef, Tank = (int)t, KalanSaat = u, ToplamSaat = u });
            return true;
        }

        void NakilAdimi(float dh)
        {
            for (int i = Nakiller.Count - 1; i >= 0; i--)
            {
                var n = Nakiller[i]; n.KalanSaat -= dh; if (n.KalanSaat > 0f) continue;
                Nakiller.RemoveAt(i);
                if (n.Tank >= 0) (n.Hedef < 0 ? YedekTank : Bolgeler[n.Hedef].Tanklar)[n.Tank]++;
                else (n.Hedef < 0 ? Yedek : Bolgeler[n.Hedef].Askerler)[(int)n.Sinif]++;
                if (n.Hedef >= 0) Bildir(Bolgeler[n.Hedef].Ad + ": " + (n.Tank >= 0 ? Tanklar.Bilgi(Ayar.Millet, (TankTuru)n.Tank).Ad : Askerler.Bilgi(Ayar.Millet, n.Sinif).Ad) + " vardı");
            }
        }

        /// <summary>Cephe hattı değişince yoldakiler yedeğe döner.</summary>
        void YoldakileriTopla()
        {
            foreach (var n in Nakiller) if (n.Tank >= 0) YedekTank[n.Tank]++; else Yedek[(int)n.Sinif]++;
            Nakiller.Clear();
        }

        // ---------------- Bombardıman uçağı ----------------

        public bool BombaAt(int bolge)
        {
            if (Durum != MacDurumu.Savas || !UcakKalkabilir || Bolgeler[bolge].DusmanKuvvet <= 0 || !Ayar.Cikarma && Evre == SaldiriEvresi.Ara) return false;
            foreach (var b in Bombacilar) if (b.Hazir) { b.Hedef = bolge; b.KalanSaat = Ayar.BombaUcusSaat; Bildir("Bombardıman uçağı kalktı: " + Bolgeler[bolge].Ad); return true; }
            return false;
        }

        public int HazirBombaci { get { int n = 0; foreach (var b in Bombacilar) if (b.Hazir) n++; return n; } }

        void BombaciAdimi(float dh)
        {
            for (int i = Bombacilar.Count - 1; i >= 0; i--)
            {
                var u = Bombacilar[i]; if (u.KalanSaat > 0f) u.KalanSaat -= dh;
                if (u.Hedef < 0 || u.KalanSaat > 0f) continue;
                int h = u.Hedef; u.Hedef = -1; u.KalanSaat = Ayar.BombaBakimSaat;
                if (h < Bolgeler.Length)
                {
                    var b = Bolgeler[h];
                    int tank = 0, birlik = 0;
                    for (int v = 0; v < Ayar.BombaVurus; v++) if (b.DusmanTank > 0 && tank == 0) { b.DusmanTank--; tank++; TankVuruldu?.Invoke(h); } else if (b.DusmanBirlik > 0) { b.DusmanBirlik--; birlik++; }
                    b.SersemSaat = Ayar.SersemSaat; b.DusmanSiperHasari = Math.Min(1f, b.DusmanSiperHasari + Ayar.SiperYikim);
                    Bildir(b.Ad + " bombalandı: " + (tank > 0 ? "1 tank" : "") + (tank > 0 && birlik > 0 ? " ve " : "") + (birlik > 0 ? birlik + " birlik" : "") + (tank + birlik > 0 ? " yok edildi" : "düşman dağıldı"));
                    BombaVurdu?.Invoke(h);
                }
                if (rastgele.NextDouble() < Ayar.BombaciKayip) { Bombacilar.RemoveAt(i); Bildir("Bombardıman uçağı geri dönemedi"); }
            }
        }

        /// <summary>Tanksavar ve tanklar düşman tankını avlar; yoksa tanka karşı piyade çaresizdir.</summary>
        void TankAvi(Bolge b, float dh)
        {
            if (b.DusmanTank <= 0) { b.TankAviSayaci = 0f; return; }
            float n = (b.Askerler[(int)Sinif.Tanksavar] + b.TankSayisi) * b.Carpan; if (n <= 0f) return;
            b.TankAviSayaci += n * dh / Ayar.TankAviSaat; if (b.TankAviSayaci < 1f) return;
            b.TankAviSayaci -= 1f; b.DusmanTank--; Bildir(b.Ad + ": düşman tankı imha edildi"); TankVuruldu?.Invoke(Array.IndexOf(Bolgeler, b));
        }
    }
}
