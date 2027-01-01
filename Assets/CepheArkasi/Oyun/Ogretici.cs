using System;
using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Adım adım öğretici. Her adım ne yapılacağını söyler, yerini gösterir ve yapılınca kendiliğinden ilerler. İstenince kapatılır.</summary>
    public sealed class Ogretici : MonoBehaviour
    {
        sealed class Adim { public string Baslik, Metin; public Func<bool> Bitti; public Func<Vector3?> Yer; public Func<VisualElement> Dugme; public bool Devam, Savasta; public float Uzaklik = 0f; }
        readonly List<Adim> adimlar = new List<Adim>(); int sira = -1; bool acik; float bekle, eskiHiz = 1f; bool durdurdu;
        OyunYoneticisi o; OyunArayuzu u; VisualElement kutu, cerceve; Label baslik, metin, sayac; Button devam; LineRenderer halka; Vector3 kamera; float kameraUzak; int nakilBas;
        public bool Acik => acik; public int Sira => sira; public int Toplam => adimlar.Count;
        Mac M => o.Mac;

        void Start() { o = GetComponent<OyunYoneticisi>(); u = GetComponent<OyunArayuzu>(); }

        public void Basla(bool v) { if (!v || acik) return; acik = true; Kur(); AdimlariYaz(); Ilerle(); }

        void Kur()
        {
            kutu = Stil.NotKagidi(u.Kok, 16f); var s = kutu.style; s.position = Position.Absolute; s.left = 372f; s.bottom = 76f; s.width = 470f;
            var b = Stil.Sira(kutu, Justify.SpaceBetween); sayac = Stil.Daktilo(b, "", 15f, Stil.Soluk); Stil.Dugme(b, "Öğreticiyi kapat", () => { Oturum.OgreticiAcik = false; Kapat(); o.Ses?.Cal("tik", 0.5f); }, 14f, null, "Ana menüden yeniden açılır");
            baslik = Stil.Bas(kutu, "", 27f, Stil.Kirmizi); baslik.style.marginTop = 4f; metin = Stil.Yaz(kutu, "", 18f); metin.style.marginTop = 6f; metin.enableRichText = true; devam = Stil.Dugme(kutu, "Devam", () => { o.Ses?.Cal("tik", 0.5f); Ilerle(); }, 20f, Stil.Kirmizi, null, "devam"); devam.style.marginTop = 10f; devam.style.height = 46f;
            cerceve = new VisualElement(); cerceve.pickingMode = PickingMode.Ignore; cerceve.style.position = Position.Absolute; Stil.Kose(cerceve, 7f); u.Kok.Add(cerceve); Stil.Goster(cerceve, false);
            halka = new GameObject("Öğretici halkası").AddComponent<LineRenderer>(); halka.transform.SetParent(transform, false); halka.loop = true; halka.positionCount = 56; halka.useWorldSpace = true; halka.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = new Material(o.varliklar.hayalet); m.SetColor("_BaseColor", new Color(0.35f, 1f, 0.45f, 0.95f)); halka.sharedMaterial = m; halka.enabled = false;
        }

        public void Kapat() { if (!acik) return; acik = false; Coz(); kutu.RemoveFromHierarchy(); cerceve.RemoveFromHierarchy(); if (halka != null) Destroy(halka.gameObject); }
        void Coz() { if (durdurdu) { o.Hiz = eskiHiz; durdurdu = false; } }

        int EnOlasi() { var q = M.Istihbarat.Olasilik; int e = 0; if (q.Length != M.Bolgeler.Length) return 0; for (int i = 1; i < q.Length; i++) if (M.Ayar.Cikarma ? q[i] < q[e] : q[i] > q[e]) e = i; return e; }
        Vector3? Bolge(int i) { o.Bolge(Mathf.Min(i, M.Bolgeler.Length - 1), out var y, out _); return y; }
        Vector3? Yapi(YapiTuru t) => M.Bul(t) != null ? o.Insaat.YapiMerkezi(t) : (Vector3?)null;
        VisualElement Arac(InsaatAraci a) => u.InsaAcik ? o.Insaat.Arac == a ? null : u.Araclar[a] : u.InsaDugmesi;
        bool Secili(SecimTuru t, int s = 0) => o.Secim.Tur == t && (t != SecimTuru.Yapi && t != SecimTuru.Bolge || o.Secim.Sira == s);

        void AdimlariYaz()
        {
            bool cik = M.Ayar.Cikarma; var kam = Camera.main.GetComponent<CepheKamerasi>(); kamera = kam.hedef; kameraUzak = kam.mesafe;
            void A(string b, string m, Func<bool> bitti, Func<Vector3?> yer = null, Func<VisualElement> dugme = null, bool devam = false, bool savasta = false, float uzaklik = 0f) => adimlar.Add(new Adim { Baslik = b, Metin = m, Bitti = bitti, Yer = yer, Dugme = dugme, Devam = devam, Savasta = savasta, Uzaklik = uzaklik });
            A("Haritayı gez", "<b>WASD</b> ile haritada gez, <b>fare tekerleğiyle</b> yaklaş. <b>Alt</b> tuşunu basılı tutup fareyle etrafına bak. Soldaki <b>küçük haritada</b> tıkladığın yere gidersin, <b>B</b> üssüne döner.", () => (kam.hedef - kamera).magnitude > 60f || Mathf.Abs(kam.mesafe - kameraUzak) > 160f);
            A("Kömür madeni", "Tren kömürle yürür. Alttaki <b>İNŞA ET</b> düğmesine bas, <b>Maden</b>'i seç, sonra yeşil halkadaki kömür yatağına tıkla.", () => M.Bul(YapiTuru.Maden) != null, () => o.Zemin(o.Harita.yatak[0].V), () => Arac(InsaatAraci.Maden), uzaklik: 520f);
            A("Fabrika", "<b>Fabrika</b>'yı seç ve madenin yakınına, düz bir yere kur. İmleç yeşilse yer uygundur. <b>R</b> tuşu binayı döndürür.", () => M.Bul(YapiTuru.Fabrika) != null, null, () => Arac(InsaatAraci.Fabrika));
            A("Cephe istasyonu", cik ? "<b>İstasyon</b>'u kendi kıyındaki iskelelerin yakınına kur. Tren yükü burada indirir." : "<b>İstasyon</b>'u cepheye yakın kur. Tren yükü burada indirir, yakın cepheler daha çok yük alır.", () => M.Bul(YapiTuru.Istasyon) != null, () => cik ? o.Zemin(0f, -190f) : Bolge(EnOlasi()) - new Vector3(0f, 0f, 80f), () => Arac(InsaatAraci.Istasyon), uzaklik: 620f);
            A("Rayı döşe", "<b>Ray döşe</b>'yi seç. Önce <b>madene</b>, sonra <b>fabrikaya</b> tıkla. Ardından fabrikadan <b>istasyona</b> git. Uzun yolu birkaç tıkla böl. Çizgi yeşilse döşenir.", () => M.HatTamam, () => !Bagli(YapiTuru.Maden) ? YapiYeri(YapiTuru.Maden) : !Bagli(YapiTuru.Fabrika) ? YapiYeri(YapiTuru.Fabrika) : YapiYeri(YapiTuru.Istasyon), () => Arac(InsaatAraci.Ray), uzaklik: 700f);
            A("Vardiya aç", "Hat hazır! Haritada neye tıklarsan onun paneli açılır. Şimdi <b>madene</b> tıkla ve <b>vardiya +</b> düğmesine bas.", () => M.Vardiyalar.Count > 0, () => Secili(SecimTuru.Yapi, (int)YapiTuru.Maden) ? null : Yapi(YapiTuru.Maden), () => Secili(SecimTuru.Yapi, (int)YapiTuru.Maden) ? u.Panel : null, uzaklik: 450f);
            A("Raporları oku", cik ? "<b>RAPORLAR</b>'ı aç. Cephe etiketindeki yüzde, savunmanın nerede toplandığını gösterir. Yüzdesi <b>düşük</b> kıyı zayıftır." : "<b>RAPORLAR</b>'ı aç. Cephe etiketindeki yüzde, düşmanın nereye saldıracağını gösterir. En <b>yüksek</b> yüzdeyi güçlendireceğiz.", () => u.RaporAcik, null, () => u.RaporDugmesi);
            A("Cepheyi seç", "Yeşil halkadaki cepheye tıkla. Sağda oradaki askerlerin <b>artısı</b> yeşil, <b>eksisi</b> kırmızı yazar.", () => Secili(SecimTuru.Bolge, EnOlasi()), () => Bolge(EnOlasi()), uzaklik: 620f);
            A("Askerleri yerleştir", cik ? "Bu kıyıya en az <b>4 birlik</b> koy. Çıkarmada <b>Hücum</b> sınıfı en güçlüsüdür: turuncu Taarruz çubuğuna bak." : "Bu cepheye en az <b>4 birlik</b> koy: <b>Tanksavar</b> tankları, <b>Makineli</b> piyadeyi durdurur, kalanı <b>Tüfekli</b> olsun.", () => M.Bolgeler[EnOlasi()].Birlik >= 4, () => Secili(SecimTuru.Bolge, EnOlasi()) ? null : Bolge(EnOlasi()), () => Secili(SecimTuru.Bolge, EnOlasi()) ? u.Panel : null);
            A("Tankını gönder", "Tanklar oyunun en güçlü birliğidir. Aynı paneldeki <b>TANKLAR</b> bölümünden yedekteki tankı bu cepheye koy.", () => M.Bolgeler.Any(b => b.TankSayisi > 0) || M.YedekTank.Sum() == 0, () => Secili(SecimTuru.Bolge, EnOlasi()) ? null : Bolge(EnOlasi()), () => Secili(SecimTuru.Bolge, EnOlasi()) ? u.Panel : null);
            if (!cik) A("Öbür cepheler", "Düşman başka yere de vurabilir. Kalan puanlarınla en az <b>iki cepheye daha</b> birlik koy.", () => M.Bolgeler.Count(b => b.Kuvvet > 0) >= 3 || M.AskerPuani == 0);
            A("Kışla kur", "<b>İNŞA ET</b>'ten <b>Kışla</b>'yı seç, rayın yakınına kur. Kışla savaş sürerken yeni asker yetiştirir.", () => M.Bul(YapiTuru.Kisla) != null, null, () => Arac(InsaatAraci.Kisla));
            A("Asker üret", "<b>Kışlaya</b> tıkla ve bir birlik için <b>Üret</b>'e bas. Üretim savaş başlayınca işler.", () => M.Hane(YapiTuru.Kisla).Sira.Count > 0, () => Secili(SecimTuru.Yapi, (int)YapiTuru.Kisla) ? null : Yapi(YapiTuru.Kisla), () => Secili(SecimTuru.Yapi, (int)YapiTuru.Kisla) ? u.Panel : null);
            A("Trene yük ver", "<b>Trene</b> ya da <b>fabrikaya</b> tıkla. Dört vagonun ne taşıyacağını sen seçersin. <b>Parça: Kışla</b> satırında <b>+</b>'ya bas.", () => M.Vagonlar.Any(v => v.Yuk == VagonYuku.Parca), () => Secili(SecimTuru.Tren) || Secili(SecimTuru.Yapi, (int)YapiTuru.Fabrika) ? null : Yapi(YapiTuru.Fabrika), () => Secili(SecimTuru.Tren) || Secili(SecimTuru.Yapi, (int)YapiTuru.Fabrika) ? u.Panel : null);
            A(cik ? "Çıkarmayı başlat" : "Savaşı başlat", "Hazırsın. Sağ alttaki kırmızı düğmeye bas. Savaşta <b>boşluk</b> tuşu oyunu durdurur.", () => M.Durum == MacDurumu.Savas, null, () => u.BaslatDugmesi);
            A("Etiketleri oku", "Oyun şimdi bekliyor. Cephe etiketinde ilk sayı <b>senin gücün</b>, ikincisi <b>düşmanın</b>. Yeşil çerçeve: tutuyorsun. Kırmızı çerçeve: yardım gerekiyor.", null, null, null, true, true);
            A("Birlik taşı", "Askeri her cepheden her cepheye kamyonla yollayabilirsin. Birliği olan bir cepheye tıkla, <b>Taşı</b>'ya bas, sonra <b>hedef cepheye</b> tıkla.", () => M.Nakiller.Count > nakilBas || M.Bolgeler.Count(b => b.Birlik > 0) == 0, null, () => o.Secim.Tur == SecimTuru.Bolge ? u.Panel : null, false, true);
            A("Hepsi bu", cik ? "Kıyıyı yarınca ikinci hat gelir. Üretmeye, taşımaya ve trenin yükünü değiştirmeye devam et. Tank fabrikası işini çok kolaylaştırır." : "İki saldırıyı durdurursan kazanırsın. Güçlü bir cephede <b>KARŞI TAARRUZ</b> ile düşman deposunu alıp erken de bitirebilirsin. Tank fabrikası işini çok kolaylaştırır.", null, null, null, true, true);
        }

        Vector3? YapiYeri(YapiTuru t) { var y = M.Bul(t); return y != null ? o.Zemin(y.Yer.X, y.Yer.Z) : (Vector3?)null; }
        bool Bagli(YapiTuru t) { var y = M.Bul(t); if (y == null) return false; int n = 0; foreach (var r in M.Raylar) { if (r.A.Uzaklik(y.Yer) < 12f) n++; if (r.B.Uzaklik(y.Yer) < 12f) n++; } return n >= (t == YapiTuru.Fabrika ? 2 : 1); }

        void Ilerle()
        {
            Coz(); sira++; bekle = 0.35f;
            // Oyuncunun kendiliğinden yaptığı adımlar atlanır.
            while (sira < adimlar.Count && adimlar[sira].Bitti != null && adimlar[sira].Bitti()) sira++;
            if (sira >= adimlar.Count) { Oturum.OgreticiAcik = false; Basarimlar.Ver("ogretici"); Kapat(); u.Uyar("Öğretici bitti. Ana menüden yeniden açabilirsin."); return; }
            var a = adimlar[sira]; sayac.text = $"ÖĞRETİCİ  {sira + 1}/{adimlar.Count}"; baslik.text = a.Baslik; metin.text = a.Metin; Stil.Goster(devam, a.Devam); nakilBas = M.Nakiller.Count; o.Ses?.Cal("uretildi", 0.4f);
            if (a.Savasta) { eskiHiz = Mathf.Max(1f, o.Hiz); o.Hiz = 0f; durdurdu = true; }
            if (a.Uzaklik > 0f && a.Yer != null && a.Yer() is Vector3 y) Camera.main.GetComponent<CepheKamerasi>().Git(y, a.Uzaklik);
        }

        void Update()
        {
            if (!acik || Pencere.Acik) return; bool bitti = M.Durum == MacDurumu.Kazanildi || M.Durum == MacDurumu.Kaybedildi; if (bitti || sira >= adimlar.Count) { Kapat(); return; }
            kutu.style.bottom = u.InsaAcik ? 218f : 76f;   // inşaat çubuğunu örtmesin
            var a = adimlar[sira]; if (a.Bitti != null && a.Bitti()) { bekle -= Time.unscaledDeltaTime; if (bekle <= 0f) { Ilerle(); return; } }
            var d = a.Dugme?.Invoke(); bool dv = d != null && d.panel != null && d.resolvedStyle.display != DisplayStyle.None; Stil.Goster(cerceve, dv); float nabiz = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
            if (dv) { var w = u.Kok.WorldToLocal(d.worldBound); cerceve.style.left = w.x - 5f; cerceve.style.top = w.y - 5f; cerceve.style.width = w.width + 10f; cerceve.style.height = w.height + 10f; Stil.Kenar(cerceve, new Color(1f, 0.74f, 0.20f, nabiz), 4f); cerceve.BringToFront(); }
            var y = a.Yer?.Invoke(); if (y is Vector3 p) Secim.Ciz(o, halka, p, 26f + 5f * Mathf.Sin(Time.unscaledTime * 4f)); else halka.enabled = false;
        }
    }
}
