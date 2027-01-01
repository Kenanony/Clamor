namespace CepheArkasi.Core
{
    public enum Millet { Fransa, Ingiltere, Sscb, Almanya }
    public enum Zorluk { Kolay, Normal, Zor }

    /// <summary>Tasarım dokümanındaki sayılar. Denge değişiklikleri yalnızca burada yapılır.</summary>
    public sealed class Ayar
    {
        // Senaryo
        public string Harita = "sedan";
        public Millet Millet = Millet.Fransa;
        public Zorluk Zorluk = Zorluk.Normal;
        /// <summary>Oyuncu savunmuyor, kıyıya çıkıyor.</summary>
        public bool Cikarma;
        public string[] Bolgeler = SedanBolgeleri;
        public string[] IkinciHat = { "Chéhéry", "Bulson", "Haraucourt" };

        // Zaman
        public float SaatSaniye = 40f;
        public float DurdurmaSaniye = 160f;
        public float IlkSaldiriSaat = 10f;
        public float AraSaat = 4f;
        public float IkinciSaldiriSaat = 6f;

        // Bütçeler
        public int AskerPuani = 10;
        public int IkmalPuani = 8;
        public int HavaPuani = 4;
        public int CekilmeAskerPuani = 2;
        public int CekilmeIkmalPuani = 2;

        // Asker
        public int BolgeBirlikSiniri = 5;
        public int BolgeSiperSiniri = 2;
        /// <summary>Makineli, hücum ve tanksavar sınıflarının her birinden en çok kaç birlik kurulabilir.</summary>
        public int UzmanSiniri = 2;
        public int ToplamBirlikSiniri = 99;
        public int DogrulamaSiniri = 3;
        public int UcretsizDogrulama = 0;
        public float KaydirmaSaat = 1f;
        public int HazirSiper = 0;
        public int HazirSiperBolgesi = 3;
        public int IkinciHatEkBirlik = 0;

        // Üretim: bedeller yük birimidir
        public float TabanUretim = 1.2f;
        public float TufekliUretim = 3f, UzmanUretim = 4.5f, AvciUretim = 6f, BombaciUretim = 10f;
        public float AvciCelik = 2f, BombaciCelik = 5f;
        public int KislaUzman = 2;
        public int BaslangicTank = 1, BaslangicAgirTank = 0;
        public int BolgeTankSiniri = 3;
        public int NakliyeKamyonu = 3;
        public int BombaciSiniri = 3;
        public float BombaUcusSaat = 0.4f, BombaBakimSaat = 1.5f;
        public double BombaciKayip = 0.12;
        /// <summary>Bir bombardıman seferinin yok ettiği birlik; vurulan cephede düşman bir süre sersemler.</summary>
        public int BombaVurus = 2;
        public float SersemSaat = 0.6f, SersemGuc = 1.5f;
        /// <summary>Cepheyi koruyan filonun yer taarruzu: koruma başına düşen düşman gücü.</summary>
        public float YerTaarruzu = 0.8f;
        public float TankAviSaat = 3f;
        public float EnAzCarpan = 0.5f;

        // Rastgele olaylar; testlerde kapalı, oyunda açık
        public bool RastgeleOlay = false;
        public float OlaySecimSaat = 0.7f, OlayBaskinUyari = 0.35f;

        // İkmal
        public int VardiyaBedeli = 2;
        public int VardiyaSiniri = 2;
        public float VardiyaKomur = 3f;
        public float KomurYuk = 2f;
        public float VardiyaGecikmeSaat = 1f;
        public int KamyonSiniri = 4;
        public float KamyonYuk = 2f;
        public float IkinciHatKamyonYuk = 3f;
        public float KopruOnarimSaat = 3f;
        public float EkipliKopruOnarimSaat = 2f;

        // İnşaat: bedeller çelik ve kereste birimiyledir, ray bedeli 100 metre içindir
        public float BaslangicCelik = 40f;
        public float BaslangicKereste = 42f;
        public float MalzemeSiniri = 90f;
        /// <summary>Hiç vagon ayrılmasa da saatte gelen çelik ve kereste.</summary>
        public float DepoMalzeme = 0.5f;
        public float MadenCelik = 4f, MadenKereste = 6f;
        public float FabrikaCelik = 6f, FabrikaKereste = 4f;
        public float IstasyonCelik = 1f, IstasyonKereste = 3f;
        public float RayCelik = 1.6f, RayKereste = 1.6f;
        /// <summary>100 metre asfaltın bedeli; toprak ve asfalt yolda süre ile kamyon verimi çarpanları.</summary>
        public float AsfaltCelik = 1.2f, AsfaltKereste = 0.8f, ToprakSure = 1.15f, AsfaltSure = 0.6f, ToprakVerim = 0.95f, AsfaltVerim = 1.4f;
        public float KopruCelik = 14f;
        public float YatakYaricapi = 30f;
        public float YapiBaglanti = 30f;
        public float RayBaglanti = 6f;
        public float IstasyonMenzil = 110f;
        /// <summary>100 metrelik hatta saatte taşınan yük; hat uzadıkça orantılı azalır.</summary>
        public float TrenKapasite = 48f;
        public float TrenEnCok = 14f;
        public float KomurCelik = 0.8f, KomurKereste = 0.8f;

        // Cephe
        public float HasarKatsayisi = 7f;
        public float DusmanKayipSaat = 1f;
        public float ItmeAsamaSaat = 1f;
        public float KarsiKiyiYuk = 1.5f;
        public float DusmanDeposuYuk = 2f;
        public float CikarmaKayipSaat = 1.5f;
        /// <summary>Çıkarmada savunana bu kadar saatte bir geriden taze birlik gelir; 0 ise gelmez.</summary>
        public float SavunanTakviye = 5f;
        /// <summary>Gemiden inen birliğin mevzisine yürüyüp savaşa girmesi.</summary>
        public float InisSaat = 1f;
        /// <summary>Üstün düşmana karşı süren taarruzun bir birlik kaybetme süresi.</summary>
        public float ItmeKayipSaat = 0.8f;
        /// <summary>Bir bombanın siperi yıkma payı ve yıkılan siperin saatlik onarımı.</summary>
        public float SiperYikim = 0.5f, SiperOnarim = 0.08f;

        // Düşman
        public int AnaSaldiri = 6;
        public int IkinciKol = 3;
        public int Sasirtma = 1;
        public int IkinciSaldiri = 6;
        /// <summary>Düşman tankı kaç birlik gücündedir.</summary>
        public float DusmanTankGucu = 1.3f;
        public int AnaTank = 2, YanTank = 1;
        public bool YanlisRapor = true;

        // Çekilme
        public float PlanliKurtulma = 0.75f;
        public float BozgunKurtulma = 0.5f;

        // Hava
        public int FiloSiniri = 3;
        public int FiloBedeli = 3;
        public int FiloUcak = 4;
        public int FiloBaslangicUcak = 4;
        public int UcaksavarSiniri = 2;
        public int DusmanUcakSiniri = 8;
        public int DalgaUcak = 3;
        public int IlkSaldiriDalga = 4;
        public int IkinciSaldiriDalga = 2;
        public float DalgaUyariSaat = 0.5f;
        public float FiloYakit = 1f;
        public float BakimSaat = 2f;
        public int BaskinUcak = 3;
        public int BaskinKayip = 2;
        public float BaskinSaat = 1f;
        public float BaskinEtkiSaat = 3f;
        public int BaskinGuc = 2;
        public int SaldirganKayip = 1;
        public int PuskurtmeKayip = 2;

        // Mevzi ve hızlı çekilme
        public float MevziSaat = 0.2f;
        /// <summary>Geri siperde hattın yıpranması ve çıkarmada birlik kaybı bu kadar yavaşlar.</summary>
        public float GeriSiperHasar = 0.5f, SiperKayipYavas = 3f;
        public float HizliCekilmeSaat = 0.35f, HizliKurtulma = 0.85f;

        // Savunan yapay zeka: çıkarmayı fark etme, birlik kaydırma aralığı ve yolda geçen süre
        public float FarkEtmeSaat = 0.35f, SavunmaKaydirma = 0.6f, SavunmaYol = 0.4f;
        public int SavunmaYigilma = 1;

        // Hava durumu
        public bool HavaDegisir = true;
        public float HavaSuresi = 4f;
        public float TahminYanilma = 0.30f;
        public float OyuncuTahminYanilma = 0.20f;

        public static readonly string[] SedanBolgeleri = { "Donchery", "Glaire", "Sedan", "Wadelincourt", "Bazeilles" };

        public static readonly string[] Haritalar = { "sedan", "kent", "kerc", "normandiya" };

        /// <summary>Bölüm 0-3: Sedan, Manş kıyısı, Kerç, Normandiya.</summary>
        public static Ayar Bolum(int sira, Zorluk zorluk)
        {
            var a = new Ayar { Harita = Haritalar[sira], Zorluk = zorluk };
            switch (sira)
            {
                case 0:
                    a.Millet = Millet.Fransa;
                    a.HavaDegisir = false;   // ilk bölümde hava hep açık
                    a.IkinciSaldiri = 5; a.IlkSaldiriDalga = 3;
                    break;
                case 1:
                    a.Millet = Millet.Ingiltere;
                    a.Bolgeler = new[] { "Dover", "Folkestone", "Dymchurch", "Rye", "Pevensey" };
                    a.IkinciHat = new[] { "Alkham", "Appledore", "Winchelsea" };
                    break;
                case 2:
                    a.Millet = Millet.Sscb;
                    a.Cikarma = true;
                    a.IstasyonMenzil = 330f;   // yük iskeleden gemiyle devam eder
                    a.Bolgeler = new[] { "Eltigen", "Kamış-Burun", "Kerç Limanı", "Opasnoye", "Yenikale" };
                    a.IkinciHat = new[] { "Kamış-Burun sırtı", "Mitridat", "Acımuşkay" };
                    a.AnaSaldiri = 7; a.IkinciKol = 5; a.Sasirtma = 3; a.YanTank = 2;
                    break;
                default:
                    a.Millet = Millet.Almanya;
                    a.Bolgeler = new[] { "Utah", "Omaha", "Gold", "Juno", "Sword" };
                    a.IkinciHat = new[] { "Carentan", "Bayeux", "Caen" };
                    break;
            }
            a.MilletiUygula();
            a.ZorluguUygula();
            return a;
        }

        void MilletiUygula()
        {
            switch (Millet)
            {
                case Millet.Fransa:
                    HazirSiper = 2; KaydirmaSaat = 1.4f; BakimSaat = 1f; FiloBaslangicUcak = 3;
                    break;
                case Millet.Ingiltere:
                    UcretsizDogrulama = 1; ToplamBirlikSiniri = 8; PuskurtmeKayip = 3; BaskinUcak = 4;
                    break;
                case Millet.Sscb:
                    IkinciHatEkBirlik = 3; KopruOnarimSaat += 1f; EkipliKopruOnarimSaat += 1f; AvciUretim = 4.5f; SaldirganKayip = 2;
                    break;
                default:
                    KaydirmaSaat = 0.7f; KamyonYuk = 1.5f; IkinciHatKamyonYuk = 2.5f; BaskinGuc = 3; FiloYakit = 2f;
                    break;
            }
        }

        void ZorluguUygula()
        {
            if (Zorluk == Zorluk.Normal) IkinciSaldiri++;
            if (Zorluk == Zorluk.Kolay) { 
                AskerPuani += 4; IkmalPuani += 4; HavaPuani += 2; AnaSaldiri -= 2; IkinciSaldiri -= 2; IkinciKol--; AnaTank = 1; YanTank = 0; DusmanTankGucu = 1f; YanlisRapor = false;
                BaslangicCelik += 25f; BaslangicKereste += 23f; BaslangicTank += 1; TabanUretim = 2.2f; NakliyeKamyonu = 5; DepoMalzeme = 1f; EnAzCarpan = 0.75f;
                HasarKatsayisi = 4.5f; IlkSaldiriDalga = 2; IkinciSaldiriDalga = 1; DusmanUcakSiniri = 5; CikarmaKayipSaat = 3f; DurdurmaSaniye = 900f; ToplamBirlikSiniri = 99; BombaciKayip = 0.05; SavunanTakviye = 0f; FarkEtmeSaat = 0.9f; SavunmaKaydirma = 1.4f; SavunmaYol = 0.7f; SavunmaYigilma = 0;
            }
            else if (Zorluk == Zorluk.Zor) { SavunanTakviye = 2.5f; AnaTank = 3; DusmanTankGucu = 1.35f; TabanUretim = 0.8f; IkmalPuani--; AnaSaldiri++; IkinciSaldiri += 2; DusmanUcakSiniri = 10; FarkEtmeSaat = 0.2f; SavunmaKaydirma = 0.4f; SavunmaYol = 0.3f; SavunmaYigilma = 2; }
        }
    }
}
