namespace CepheArkasi.Core
{
    public enum ItmeAsamasi { KendiHatti, KarsiKiyi, DusmanDeposu }

    /// <summary>Savunmada ön ve geri siper; çıkarmada taarruz ve ele geçen siperde tutunma.</summary>
    public enum Mevzi { On, Geri }

    /// <summary>Bir cephe bölgesinin durumu.</summary>
    public sealed class Bolge
    {
        public string Ad;
        /// <summary>Sınıflara göre birlik sayısı (Sinif sırasıyla).</summary>
        public readonly int[] Askerler = new int[Core.Askerler.SinifSayisi];
        public Millet Millet;
        public bool Cikarma;
        public int Birlik { get { int n = 0; foreach (int a in Askerler) n += a; return n; } }
        public readonly int[] Tanklar = new int[2];
        public int TankSayisi => Tanklar[0] + Tanklar[1];
        /// <summary>Piyade ve tank birliklerinin toplamı.</summary>
        public int Kuvvet => Birlik + TankSayisi;
        public int Siper;
        public int Kamyon;
        public float Dayaniklilik = 100f;

        public int DusmanBirlik;
        public int DusmanTank;
        public int DusmanKuvvet => DusmanBirlik + DusmanTank;
        internal float DusmanKayipSayaci, TankAviSayaci, ItmeKayip;

        /// <summary>İtme emri verildiyse gidilen aşama; verilmediyse KendiHatti.</summary>
        public ItmeAsamasi Itme = ItmeAsamasi.KendiHatti;
        public float ItmeIlerleme;

        public Mevzi Mevzi;
        /// <summary>0'dan büyükse birlikler siper değiştiriyor.</summary>
        public float MevziSaat;
        /// <summary>Bombalanan düşman bu süre boyunca zayıftır.</summary>
        public float SersemSaat;
        /// <summary>Çıkarmada savunanın bizi gördüğü süre; yeterince uzayınca takviye yollar.</summary>
        public float GorulenSaat; public bool FarkEdildi;

        /// <summary>Siperlerin yıkılan payı, 0-1: bizimki ve düşmanınki. Yıkılan siper korumaz.</summary>
        public float SiperHasari, DusmanSiperHasari;
        /// <summary>0'dan büyükse gemiden inen birlik yolda; bu bölgede savaş başlamadı.</summary>
        public float InisSaat;

        public float GelenYuk;
        public float Carpan = 1f;

        public bool Itiyor => Itme != ItmeAsamasi.KendiHatti;

        public float GerekenYuk(Ayar a)
        {
            float birim = Itme == ItmeAsamasi.KarsiKiyi ? a.KarsiKiyiYuk
                        : Itme == ItmeAsamasi.DusmanDeposu ? a.DusmanDeposuYuk : 1f;
            float y = 0f;
            for (int i = 0; i < Askerler.Length; i++) y += Askerler[i] * Core.Askerler.Bilgi(Millet, (Sinif)i).Yuk;
            for (int i = 0; i < 2; i++) y += Tanklar[i] * Core.Tanklar.Bilgi(Millet, (TankTuru)i).Yuk;
            return y * birim;
        }

        public bool ZirhliDusman => DusmanTank > 0;

        /// <summary>Askerlerin ikmal çarpanından önceki gücü.</summary>
        public float AskerGucu(bool taarruz)
        {
            float g = 0f;
            for (int i = 0; i < Askerler.Length; i++)
            {
                if (Askerler[i] == 0) continue;
                var b = Core.Askerler.Bilgi(Millet, (Sinif)i);
                g += Askerler[i] * ((taarruz ? b.Taarruz : b.Savunma + (Siper > 0 ? b.SiperEk * (1f - SiperHasari) : 0f)) + (ZirhliDusman ? b.Zirh : 0f));
            }
            for (int i = 0; i < 2; i++) { var t = Core.Tanklar.Bilgi(Millet, (TankTuru)i); g += Tanklar[i] * ((taarruz ? t.Taarruz : t.Savunma) + (ZirhliDusman ? Core.Tanklar.ZirhaEk : 0f)); }
            return g;
        }

        /// <summary>Siper yerinden kalkmadığı için itme sırasında sayılmaz.</summary>
        public float Guc => (AskerGucu(Itiyor || Cikarma) + (Itiyor ? 0f : Siper * (1f - SiperHasari))) * Carpan * (MevziSaat > 0f ? 0.7f : 1f);

        /// <summary>Kayıp en kalabalık sınıftan verilir; eşitlikte tüfekliden.</summary>
        internal void Eksilt()
        {
            int en = 0;
            for (int i = 1; i < Askerler.Length; i++) if (Askerler[i] > Askerler[en]) en = i;
            if (Askerler[en] > 0) Askerler[en]--; else if (Tanklar[0] > 0) Tanklar[0]--; else if (Tanklar[1] > 0) Tanklar[1]--;
        }

        internal void Bosalt() { for (int i = 0; i < Askerler.Length; i++) Askerler[i] = 0; Tanklar[0] = Tanklar[1] = 0; }
    }
}
