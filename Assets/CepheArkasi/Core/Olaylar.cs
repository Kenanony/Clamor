using System;
using System.Collections.Generic;

namespace CepheArkasi.Core
{
    public enum OlayTuru { KopruBaskini, YanlisIstihbarat, AniFirtina, TrenArizasi, Sabotaj, KomurDamari, Gonulluler, TelsizCozuldu, KonvoyVuruldu, FabrikaYangini, MuhimmatSandigi, YaraliTreni }

    /// <summary>Oyuncuya telgrafla bildirilen olay. Yer, Bolge ya da Yapi verilmişse görüntü orada oluşur.</summary>
    public sealed class OlayBilgi { public OlayTuru Tur; public string Baslik, Metin; public bool Iyi, Secimli; public Nokta? Yer; public int Bolge = -1; public YapiTuru? Yapi; public float Saat; }

    /// <summary>Savaş sürerken arada bir gelen beklenmedik olaylar: kötü, iyi ve seçimli.</summary>
    public sealed partial class Mac
    {
        public event Action<OlayBilgi> OlayOldu;
        /// <summary>Cevap bekleyen seçimli olay; süresi dolarsa "hayır" sayılır.</summary>
        public OlayBilgi BekleyenSecim { get; private set; }
        public float SecimKalanSaat { get; private set; }
        public float TrenArizaSaat { get; private set; }
        public float KomurDamariSaat { get; private set; }
        public float YanginSaat { get; private set; }
        public YapiTuru YananYapi { get; private set; }
        public float FirtinaKalanSaat { get; private set; }

        Random olayZari; float olaySaati = -1f, sahteSaati, aciklamaSaati; int olaySayisi, ustUsteKotu; HavaDurumu firtinaOncesi; Rapor sahte; readonly HashSet<OlayTuru> olanlar = new HashSet<OlayTuru>();

        static bool IyiMi(OlayTuru t) => t == OlayTuru.KomurDamari || t == OlayTuru.Gonulluler || t == OlayTuru.TelsizCozuldu || t == OlayTuru.MuhimmatSandigi || t == OlayTuru.YaraliTreni;
        int OlaySiniri => Ayar.Zorluk == Zorluk.Kolay ? 4 : Ayar.Zorluk == Zorluk.Normal ? 5 : 6;
        float Zar(float a, float b) => a + (b - a) * (float)olayZari.NextDouble();

        void OlayAdimi(float dh)
        {
            // Süren etkiler
            if (TrenArizaSaat > 0f && (TrenArizaSaat -= dh) <= 0f) { TrenArizaSaat = 0f; Bildir("Tren yeniden yolda"); }
            if (KomurDamariSaat > 0f && (KomurDamariSaat -= dh) <= 0f) { KomurDamariSaat = 0f; Bildir("Zengin kömür damarı bitti"); }
            if (YanginSaat > 0f && (YanginSaat -= dh) <= 0f) { YanginSaat = 0f; Bildir(YapiAdi(YananYapi) + ": yangın söndü, üretim sürüyor"); }
            if (BekleyenSecim != null && (SecimKalanSaat -= dh) <= 0f) OlaySec(false);
            if (sahteSaati > 0f && (sahteSaati -= dh) <= 0f) SahteRapor();
            if (aciklamaSaati > 0f && (aciklamaSaati -= dh) <= 0f) SahteCikti();

            if (!Ayar.RastgeleOlay) return;
            if (olayZari == null) olayZari = new Random(rastgele.Next());
            if (olaySaati < 0f) olaySaati = Ayar.Cikarma ? Zar(0.7f, 1.4f) : Zar(1.5f, 3f);
            if ((olaySaati -= dh) > 0f || BekleyenSecim != null) return;
            olaySaati = Ayar.Cikarma ? Zar(1.2f, 2.2f) : Zar(2.2f, 3.8f); if (olaySayisi >= OlaySiniri) return;
            var aday = new List<OlayTuru>(); var agir = new List<float>(); float t = 0f;
            foreach (OlayTuru o in Enum.GetValues(typeof(OlayTuru)))
            {
                if (olanlar.Contains(o) || OlayEngeli(o) != null || !IyiMi(o) && ustUsteKotu >= 2) continue;
                float a = IyiMi(o) ? (Ayar.Zorluk == Zorluk.Kolay ? 1.4f : Ayar.Zorluk == Zorluk.Zor ? 0.7f : 1f) : 1f; aday.Add(o); agir.Add(a); t += a;
            }
            if (aday.Count == 0) return; float z = Zar(0f, t); int s = 0; while (s < aday.Count - 1 && (z -= agir[s]) > 0f) s++;
            OlayTetikle(aday[s]);
        }

        /// <summary>İkinci saldırıdan önceki arada ya sahte bir rapor gelir ya da düşman telsizi çözülür; bazen hiçbiri.</summary>
        void AraOlayi()
        {
            if (!Ayar.RastgeleOlay) return; if (olayZari == null) olayZari = new Random(rastgele.Next()); float z = Zar(0f, 1f);
            if (z < 0.5f && !olanlar.Contains(OlayTuru.YanlisIstihbarat)) sahteSaati = 0.4f; else if (z < 0.8f && !olanlar.Contains(OlayTuru.TelsizCozuldu)) OlayTetikle(OlayTuru.TelsizCozuldu);
        }

        /// <summary>Olayın şu anda neden olamayacağı; olabiliyorsa boş.</summary>
        public string OlayEngeli(OlayTuru t)
        {
            if (Durum != MacDurumu.Savas) return "savaş yok"; bool savunma = !Ayar.Cikarma;
            switch (t)
            {
                case OlayTuru.KopruBaskini: return !HatTamam || Raylar.Count == 0 ? "hat yok" : !UcakKalkabilir ? "uçak kalkamaz" : Evre == SaldiriEvresi.Ara ? "ara" : Dalgalar.Count > 0 ? "başka dalga var" : null;
                case OlayTuru.YanlisIstihbarat: return savunma ? (Evre != SaldiriEvresi.Ara || EvreSaati > Ayar.AraSaat - 2f ? "yalnız arada" : null) : EnKalabalik(true) < 0 ? "birlik yok" : null;
                case OlayTuru.AniFirtina: return Hava == HavaDurumu.Firtina ? "zaten fırtına" : null;
                case OlayTuru.TrenArizasi: case OlayTuru.YaraliTreni: return !HatTamam || TrenYuku <= 0f ? "tren yürümüyor" : null;
                case OlayTuru.Sabotaj: return !HatTamam || SabotajYeri() == null ? "hat yok" : null;
                case OlayTuru.KomurDamari: return KomurGeliri <= 0f ? "maden çalışmıyor" : null;
                case OlayTuru.TelsizCozuldu: return savunma ? (Evre != SaldiriEvresi.Ara ? "yalnız arada" : null) : IkinciHat ? "ikinci hat" : null;
                case OlayTuru.KonvoyVuruldu: return KamyonSayisi == 0 ? "kamyon yok" : null;
                case OlayTuru.FabrikaYangini: return CalisanHane() == null ? "üretim yok" : null;
                default: return null;
            }
        }

        RayKesimi SabotajYeri() { RayKesimi e = null; float u = 0f; foreach (var r in Raylar) if (!r.Kopru && !r.Kopuk && r.Uzunluk > u) { u = r.Uzunluk; e = r; } return e; }
        Uretimhane CalisanHane() { foreach (var h in Haneler) if (h.Sira.Count > 0 && Bul(h.Tur) != null) return h; return null; }
        int EnKalabalik(bool bizim) { int e = -1, n = 0; for (int i = 0; i < Bolgeler.Length; i++) { int k = bizim ? Bolgeler[i].Kuvvet : Bolgeler[i].DusmanKuvvet; if (k > n) { n = k; e = i; } } return e; }

        void OlayBildir(OlayTuru t, string baslik, string metin, Nokta? yer = null, int bolge = -1, YapiTuru? yapi = null, bool? iyi = null, bool secimli = false)
        {
            var b = new OlayBilgi { Tur = t, Baslik = baslik, Metin = metin, Iyi = iyi ?? IyiMi(t), Yer = yer, Bolge = bolge, Yapi = yapi, Saat = Saat, Secimli = secimli }; if (secimli) { BekleyenSecim = b; SecimKalanSaat = Ayar.OlaySecimSaat; }
            Bildir(baslik + ": " + metin); OlayOldu?.Invoke(b);
        }

        /// <summary>Olayı hemen başlatır; olamıyorsa hiçbir şey yapmaz.</summary>
        public bool OlayTetikle(OlayTuru t)
        {
            if (OlayEngeli(t) != null) return false; if (olayZari == null) olayZari = new Random(rastgele.Next());
            olanlar.Add(t); olaySayisi++; ustUsteKotu = IyiMi(t) ? 0 : ustUsteKotu + 1;
            switch (t)
            {
                case OlayTuru.KopruBaskini:
                {
                    Dalgalar.Add(new Dalga { Hedef = Hedef.Kopru, KalanSaat = Ayar.OlayBaskinUyari }); var r = ZayifKesim(); bool k = r != null && r.Kopru;
                    OlayBildir(t, k ? "Köprüye baskın" : "Demiryoluna baskın", (k ? "Düşman uçakları tren köprüsüne dalıyor. " : "Düşman uçakları raya dalıyor. ") + (KorumaBul(Hedef.Kopru) >= 2 ? "Uçaksavarlar hazır bekliyor." : "Koruyan yeterli uçaksavar ya da avcı yok.")); break;
                }
                case OlayTuru.YanlisIstihbarat:
                    if (!Ayar.Cikarma) { olanlar.Remove(t); olaySayisi--; sahteSaati = 0f; SahteRapor(); break; }
                    { int i = EnKalabalik(true); int ek = Ayar.Zorluk == Zorluk.Zor ? 2 : 1; Bolgeler[i].DusmanBirlik += ek; OlayBildir(t, "Yanlış istihbarat", $"{Bolgeler[i].Ad} için gelen rapor eksikmiş. Savunmada {ek} birlik daha var.", null, i); }
                    break;
                case OlayTuru.AniFirtina:
                    firtinaOncesi = Hava; Hava = HavaDurumu.Firtina; FirtinaKalanSaat = Zar(1.4f, 2.2f); OlayBildir(t, "Ani fırtına", $"Fırtına yaklaşık {FirtinaKalanSaat:0.0} saat sürecek. Uçak kalkamaz, onarım durur, yollar çamura döner."); break;
                case OlayTuru.TrenArizasi:
                    TrenArizaSaat = KopruEkibi ? 0.5f : 1f; OlayBildir(t, "Lokomotif arızalandı", KopruEkibi ? "Onarım ekibin yakında, tren yarım saatte yola çıkar." : "Tren 1 saat kımıldayamaz. Onarım ekibin olsaydı yarısı sürerdi."); break;
                case OlayTuru.Sabotaj:
                {
                    var r = SabotajYeri(); r.OnarimSaat = KopruEkibi ? 0.8f : 1.5f; HattiHesapla(); OlayBildir(t, "Sabotaj", $"Rayın altına konan patlayıcı hattı kopardı. Onarım {r.OnarimSaat:0.0} saat sürer.", new Nokta((r.A.X + r.B.X) / 2f, (r.A.Z + r.B.Z) / 2f)); break;
                }
                case OlayTuru.KomurDamari: KomurDamariSaat = 3f; OlayBildir(t, "Zengin kömür damarı", "Madenciler kalın bir damar buldu. 3 saat boyunca yarı yarıya daha çok kömür çıkar.", null, -1, YapiTuru.Maden); break;
                case OlayTuru.Gonulluler: Yedek[(int)Sinif.Tufekli]++; OlayBildir(t, "Gönüllüler geldi", Askerler.Bilgi(Ayar.Millet, Sinif.Tufekli).Ad + " birliği yedeğe katıldı. İstediğin cepheye yollayabilirsin."); break;
                case OlayTuru.TelsizCozuldu:
                    if (!Ayar.Cikarma) { int i = EnKalabalik(false); Istihbarat.Raporlar.Add(new Rapor { Tur = RaporTuru.HavaFotografi, Bolge = i, Dogrulandi = true }); Istihbarat.Hesapla(); OlayBildir(t, "Düşman telsizi çözüldü", $"Kesin bilgi: ikinci saldırı {Bolgeler[i].Ad} cephesine gelecek. Birliklerini oraya kaydır.", null, i); }
                    else { int e = 0; for (int i = 1; i < Bolgeler.Length; i++) if (EtkinDusman(Bolgeler[i]) < EtkinDusman(Bolgeler[e])) e = i; OlayBildir(t, "Düşman telsizi çözüldü", $"Savunmanın en zayıf yeri şu anda {Bolgeler[e].Ad}.", null, e); }
                    break;
                case OlayTuru.KonvoyVuruldu:
                {
                    int i = olayZari.Next(Bolgeler.Length); while (Bolgeler[i].Kamyon == 0) i = (i + 1) % Bolgeler.Length; Bolgeler[i].Kamyon--; OlayBildir(t, Ayar.Cikarma ? "Yük gemisi vuruldu" : "Konvoy vuruldu", $"{Bolgeler[i].Ad} yolundaki {(Ayar.Cikarma ? "yük gemisi battı" : "kamyon kolu dağıtıldı")}. İkmal puanın varsa yenisini yollayabilirsin.", null, i); break;
                }
                case OlayTuru.FabrikaYangini: YananYapi = CalisanHane().Tur; YanginSaat = 1f; OlayBildir(t, "Yangın", YapiAdi(YananYapi) + " alev aldı. Üretim 1 saat durdu.", null, -1, YananYapi); break;
                case OlayTuru.MuhimmatSandigi: Celik += 6f; Kereste += 6f; OlayBildir(t, "Terk edilmiş depo", "Devriye eski bir depo buldu: 6 çelik ve 6 kereste."); break;
                case OlayTuru.YaraliTreni: OlayBildir(t, "Yaralı treni geçmek istiyor", "Yol verirsen ikmal 45 dakika durur ama iyileşen askerlerden bir birlik yedeğine katılır.", null, -1, null, true, true); break;
            }
            return true;
        }

        /// <summary>Seçimli olaya cevap.</summary>
        public void OlaySec(bool evet)
        {
            if (BekleyenSecim == null) return; BekleyenSecim = null; SecimKalanSaat = 0f;
            if (evet) { TrenArizaSaat = Math.Max(TrenArizaSaat, 0.75f); Yedek[(int)Sinif.Tufekli]++; Bildir("Yaralı treni geçti, iyileşen birlik yedeğe katıldı"); } else Bildir("Yaralı treni bekletildi, ikmal aksamadı");
        }

        /// <summary>Düşmanın uydurduğu rapor: gerçek gibi görünür, 1,4 saat sonra yalan olduğu anlaşılır.</summary>
        void SahteRapor()
        {
            if (Evre != SaldiriEvresi.Ara || Durum != MacDurumu.Savas) return; var bos = new List<int>(); for (int i = 0; i < Bolgeler.Length; i++) if (Bolgeler[i].DusmanKuvvet == 0) bos.Add(i); if (bos.Count == 0) return;
            sahte = new Rapor { Tur = RaporTuru.HavaFotografi, Bolge = bos[olayZari.Next(bos.Count)], Yanlis = true }; Istihbarat.Raporlar.Add(sahte); Istihbarat.Hesapla(); aciklamaSaati = 1.4f; Bildir("Yeni hava fotoğrafı: düşman " + Bolgeler[sahte.Bolge].Ad + " karşısında toplanıyor");
        }
        void SahteCikti()
        {
            if (sahte == null || Durum != MacDurumu.Savas || Evre != SaldiriEvresi.Ara) { sahte = null; return; }
            olanlar.Add(OlayTuru.YanlisIstihbarat); olaySayisi++; ustUsteKotu++; sahte.Dogrulandi = true; Istihbarat.Hesapla(); int i = sahte.Bolge; sahte = null;
            OlayBildir(OlayTuru.YanlisIstihbarat, "Yanlış istihbarat", $"{Bolgeler[i].Ad} için gelen hava fotoğrafı düşmanın aldatmacasıymış. Oraya birlik kaydırdıysan geri çağır.", null, i);
        }

        /// <summary>Ani fırtına sürerken olağan hava akışı bekler.</summary>
        bool FirtinaSuruyor(float dh)
        {
            if (FirtinaKalanSaat <= 0f) return false; FirtinaKalanSaat -= dh; if (FirtinaKalanSaat > 0f) return true;
            FirtinaKalanSaat = 0f; Hava = firtinaOncesi; Bildir("Fırtına dindi: " + HavaAdi(Hava)); return false;
        }
    }
}
