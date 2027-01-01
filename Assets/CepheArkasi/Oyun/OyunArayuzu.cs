using System;
using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Oyun içi arayüz. Ekranda üst çubuk, cephe etiketleri ve alt düğmeler durur; ayrıntı yalnız haritada tıklanan şeyin panelinde açılır (SecimPaneli.cs).</summary>
    public sealed partial class OyunArayuzu : MonoBehaviour
    {
        public static bool FareArayuzde { get; private set; }
        static readonly Color Duz = Stil.Duz, Acikk = Stil.Pembe;
        OyunYoneticisi o; VisualElement kok; float yenile;
        Mac M => o.Mac;
        Secim S => o.Secim;
        bool Plan => M.Durum == MacDurumu.Planlama || M.Durum == MacDurumu.IkinciHatPlanlama;
        bool Bitti => M.Durum == MacDurumu.Kazanildi || M.Durum == MacDurumu.Kaybedildi;

        Label ipucu, bolumAdi, saat, hava, uyari, haber, imlec, hatDurumu; Button durdur, cekil, hizliCekil, hiz; VisualElement havaSimge, uyariKutu, haberKutu; readonly Dictionary<string, (VisualElement kutu, Label sayi)> cipler = new Dictionary<string, (VisualElement, Label)>(); VisualElement brifing, sonuc, tahminKutusu, insaSatiri, yanKutu, yanIc; Label yanBaslik;
        public Button BaslatDugmesi { get; private set; } public Button InsaDugmesi { get; private set; } public Button RaporDugmesi { get; private set; } Button gunlukDugmesi;
        public readonly Dictionary<InsaatAraci, Button> Araclar = new Dictionary<InsaatAraci, Button>();
        readonly List<Etiket> etiketler = new List<Etiket>(); bool brifingAcik = true; string yanTur = "", yanIz = ""; string uyariMetni = ""; float uyariSonu;
        public bool BrifingAcik => brifingAcik; public bool RaporAcik => yanTur == "rapor"; public bool InsaAcik => insaSatiri != null && insaSatiri.style.display != DisplayStyle.None;
        public VisualElement Kok => kok;

        sealed class Etiket { public Button e; public Label ad, guc; public VisualElement can, canZemin; public int i; }

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); kok = GetComponent<UIDocument>().rootVisualElement; kok.pickingMode = PickingMode.Ignore; kok.style.flexGrow = 1f;
            for (int i = 0; i < 5; i++) etiketler.Add(EtiketKur(i));
            UstCubuk(); MiniKur(); AltCubuk(); YanKutu(); BirlikKur(); PanelKur();
            imlec = Stil.Yaz(kok, "", 16f, true); var s = imlec.style; s.position = Position.Absolute; Stil.Yuzey(imlec, "celik_koyu", 14, 0.7f); Stil.Bosluk(imlec, 13f, 7f);
            ipucu = Stil.Yaz(kok, "", 15f); ipucu.AddToClassList("kagit"); s = ipucu.style; s.position = Position.Absolute; s.maxWidth = 390f; s.color = Stil.Ton(ipucu, Stil.Yazi); Stil.Yuzey(ipucu, "kart", 26, 0.75f); Stil.Bosluk(ipucu, 18f, 14f); Stil.Goster(ipucu, false);
            Brifing(); Yenile(); Basarimlar.BildirimKur(kok, () => o.Ses?.Cal("uretildi", 0.6f)); TelgrafKur();
        }

        public void AyarAc() => AyarMenusu.Ac(kok, () => Sahne.Ac("AnaMenu"));
        /// <summary>Esc önce elde olanı bırakır: araç, seçim, yan kutu, inşaat çubuğu. Hiçbiri yoksa ayarlar açılır.</summary>
        bool EscBos => o.Insaat.Arac == InsaatAraci.Yok && S.Tur == SecimTuru.Yok && S.Tasinan == null; bool escBosOnce = true;
        void EscTusu() { if (Pencere.Acik) Pencere.Kapat(); else if (!escBosOnce) return; else if (yanTur != "") YanKapat(); else if (InsaAcik) InsaAc(false); else AyarAc(); }

        // ---------------- Kurulum ----------------

        void UstCubuk()
        {
            var u = Stil.Kutu(kok, 6f); u.style.position = Position.Absolute; u.style.top = -4f; u.style.left = -4f; u.style.right = -4f; u.style.height = 76f; u.style.flexDirection = FlexDirection.Row; u.style.alignItems = Align.Center; Stil.Bosluk(u, 26f, 6f);
            var a = new VisualElement(); a.pickingMode = PickingMode.Ignore; a.style.width = 330f; a.style.flexShrink = 0f; u.Add(a); bolumAdi = Stil.Sablon(a, Oturum.Baslik[o.bolum], 26f); Stil.Golge(bolumAdi); saat = Stil.Daktilo(a, "", 16f, Stil.Sari); saat.style.marginTop = -2f; saat.style.whiteSpace = WhiteSpace.NoWrap;
            var hv = Stil.Yuva(u, 5f); hv.style.flexDirection = FlexDirection.Row; hv.style.alignItems = Align.Center; hv.style.height = 50f; hv.style.marginRight = 14f; havaSimge = Stil.Simge(hv, "acik", 28f, Stil.Sari); hava = Stil.Yaz(hv, "", 15f); hava.enableRichText = true; hava.style.marginLeft = 9f; Stil.IpucuBagla(hv, "Hava durumu. Yağmur toprak yolu yavaşlatır, siste ve fırtınada uçak kalkamaz.");
            var c = Stil.Sira(u); c.style.flexGrow = 1f;
            foreach (var (k, simge, ad, ip) in new[] { ("asker", "asker", "ASKER", "Asker puanı: planlamada birlik yerleştirir ve siper kazar"), ("hava", "ucaksavar", "HAVA", "Hava puanı: planlamada uçaksavar ve avcı filosu alır"), ("ikmal", "ikmal", "İKMAL", "İkmal puanı: vardiya, ikmal kamyonu ve onarım ekibi için"), ("celik", "celik", "ÇELİK", "Çelik: bina, ray, asfalt, tank ve uçak için"), ("kereste", "kereste", "KERESTE", "Kereste: bina, ray ve asfalt için") })
            {
                var y = Stil.Yuva(c, 5f); y.style.flexDirection = FlexDirection.Row; y.style.alignItems = Align.Center; y.style.height = 50f; y.style.marginRight = 7f; Stil.IpucuBagla(y, ip); Stil.Simge(y, simge, 26f, Stil.Soluk).style.marginRight = 9f; var i = new VisualElement(); i.pickingMode = PickingMode.Ignore; i.style.minWidth = 48f; y.Add(i);
                var say = Stil.Bas(i, "0", 23f, Stil.Sari); say.style.marginBottom = -5f; say.style.marginTop = -5f; Stil.Yaz(i, ad, 11f, true, Stil.Soluk).style.letterSpacing = 1f; cipler[k] = (y, say);
            }
            hiz = Stil.Dugme(u, "1x", () => { o.Hiz = o.Hiz >= 3f ? 1f : o.Hiz + 1f; Tik(); }, 17f, null, "Oyun hızı", "hiz");
            durdur = Stil.Dugme(u, "Durdur", () => { M.DurdurmayiDegistir(); Tik(); }, 17f, null, "Boşluk tuşu", "durdur");
            cekil = Stil.Dugme(u, "Geri çekil", () => { if (M.GeriCekil()) Tik(); }, 17f, Stil.Mavi, "Maç başına bir kez: birliklerinin dörtte üçüyle ikinci hatta geçersin, savaş durur ve yeniden dizilirsin", "cekil");
            hizliCekil = Stil.Dugme(u, "Hızlı çekil", () => { string e = M.HizliHatEngeli; if (e != null || !M.HizliHatCekil()) Hata(e); else { S.Temizle(); Tik(); } }, 17f, Stil.Kirmizi, "Aynı çekilme hakkıyla: bütün cephe savaş durmadan ikinci hatta koşar, birliklerin %85'i kurtulur ve kendiliğinden yerleşir", "kos");
            var mn = Stil.Dugme(u, "Menü", () => AyarAc(), 17f, null, "Ayarlar ve ana menü (Esc)", "ayar"); foreach (var x in new[] { hiz, durdur, cekil, hizliCekil, mn }) { x.style.height = 46f; x.style.flexShrink = 0f; }
            tahminKutusu = Stil.Kart(kok, 6f); tahminKutusu.style.position = Position.Absolute; tahminKutusu.style.top = 76f; tahminKutusu.style.left = 12f; tahminKutusu.style.flexDirection = FlexDirection.Row; tahminKutusu.style.alignItems = Align.Center; Stil.Daktilo(tahminKutusu, "Hava tahminin: ", 15f);
            foreach (HavaDurumu h in new[] { HavaDurumu.Acik, HavaDurumu.Yagmur, HavaDurumu.Sis, HavaDurumu.Firtina }) { var q = h; Stil.Dugme(tahminKutusu, Mac.HavaAdi(h), () => { M.HavaTahminEt(q); Tik(); }, 14f, null, "Haritadaki işaretleri oku: kendi tahminin yanılma payını %30'dan %20'ye indirir", HavaSimgesi(h)); }
            var orta = new VisualElement(); orta.pickingMode = PickingMode.Ignore; orta.style.position = Position.Absolute; orta.style.top = 82f; orta.style.left = 460f; orta.style.right = 500f; orta.style.alignItems = Align.Center; kok.Add(orta); ustOrta = orta;
            uyariKutu = Stil.KoyuKutu(orta, 8f); uyariKutu.pickingMode = PickingMode.Ignore; uyariKutu.style.marginBottom = 5f; uyari = Stil.Bas(uyariKutu, "", 23f, Stil.Sari); haberKutu = Stil.Kart(orta, 5f); haberKutu.pickingMode = PickingMode.Ignore; haber = Stil.Daktilo(haberKutu, "", 17f); foreach (var l in new[] { uyari, haber }) l.style.unityTextAlign = TextAnchor.MiddleCenter;
        }
        static string HavaSimgesi(HavaDurumu h) => h == HavaDurumu.Yagmur ? "yagmur" : h == HavaDurumu.Sis ? "sis" : h == HavaDurumu.Firtina ? "firtina" : "acik";

        void AltCubuk()
        {
            var u = new VisualElement(); u.pickingMode = PickingMode.Ignore; u.style.position = Position.Absolute; u.style.bottom = 12f; u.style.left = 364f; u.style.right = 0f; u.style.alignItems = Align.Center; kok.Add(u);
            insaSatiri = Stil.Kutu(u, 8f); insaSatiri.style.flexDirection = FlexDirection.Row; insaSatiri.style.marginBottom = 20f; Stil.Goster(insaSatiri, false);
            void A(InsaatAraci a, string m, string alt, string ip, string simge)
            {
                var d = Araclar[a] = Stil.Dugme(insaSatiri, "", () => { o.Insaat.Sec(a); S.Temizle(); Tik(); }, 16f, null, ip); d.style.width = 138f; d.style.height = 104f; d.style.flexDirection = FlexDirection.Column; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Stil.Bosluk(d, 4f, 5f);
                Stil.Simge(d, simge, 38f, Stil.Yazi).style.marginBottom = 3f; var l = Stil.Bas(d, m, 16f); Stil.Golge(l); l.style.letterSpacing = 0.5f; var g = Stil.Yaz(d, alt, 13f, false, new Color(0.88f, 0.80f, 0.60f)); foreach (var q in new[] { l, g }) q.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            string B(YapiTuru t) { M.YapiBedeli(t, out float c, out float k); return $"{c:0} çelik · {k:0} kereste"; }
            A(InsaatAraci.Maden, "Maden", B(YapiTuru.Maden), "Yalnız kömür yatağına kurulur. Trenin ve fabrikanın yakıtını çıkarır.", "maden"); A(InsaatAraci.Fabrika, "Fabrika", B(YapiTuru.Fabrika), "Kömürü trenin taşıyacağı yüke çevirir.", "fabrika"); A(InsaatAraci.Istasyon, "İstasyon", B(YapiTuru.Istasyon), "Trenin yükü indirdiği yer. Yakın cepheler yükü tam alır.", "istasyon"); A(InsaatAraci.Ray, "Ray döşe", "metreyle", "Yapıdan yapıya tıklayarak güzergâhı çiz: maden, fabrika, istasyon.", "tren");
            A(InsaatAraci.Asfalt, "Asfalt döşe", "yolu hızlandırır", "100 metresi 1,2 çelik ve 0,8 kereste. Toprak yolun üstüne tıkla ya da basılı tutup sürükle. Asfaltta kamyon ve tanklar çok daha hızlı gider, ikmal kamyonu daha çok yük taşır, yağmurdan etkilenmez.", "asfalt");
            A(InsaatAraci.Kisla, "Kışla", B(YapiTuru.Kisla), "Yeni asker birlikleri yetiştirir. Uzman sınıfların sınırını 2 artırır.", "kisla"); A(InsaatAraci.TankFabrikasi, "Tank fabrikası", B(YapiTuru.TankFabrikasi), "Orta ve ağır tank üretir.", "tankfab"); A(InsaatAraci.UcakFabrikasi, "Uçak fabrikası", B(YapiTuru.UcakFabrikasi), "Avcı ve bombardıman uçağı üretir.", "ucakfab"); A(InsaatAraci.Sok, "Sök", "malzeme döner", "Yapı ya da ray söker.", "sok");
            var s = Stil.Sira(u); s.style.marginRight = 360f; InsaDugmesi = Stil.Dugme(s, "İNŞA ET", () => { InsaAc(!InsaAcik); Tik(); }, 20f, null, null, "insa"); RaporDugmesi = Stil.Dugme(s, "RAPORLAR", () => { YanAc("rapor"); Tik(); }, 20f, null, null, "rapor"); gunlukDugmesi = Stil.Dugme(s, "GÜNLÜK", () => { YanAc("gunluk"); Tik(); }, 20f, null, null, "gunluk");
            foreach (var d in new[] { InsaDugmesi, RaporDugmesi, gunlukDugmesi }) { d.style.height = 54f; d.style.minWidth = 176f; }
            hatDurumu = Stil.Daktilo(s, "", 16f); hatDurumu.AddToClassList("kagit"); Stil.Yuzey(hatDurumu, "not", 34, 0.7f); Stil.Bosluk(hatDurumu, 20f, 14f); hatDurumu.style.marginLeft = 10f;
            BaslatDugmesi = Stil.Dugme(kok, "SAVAŞI BAŞLAT", () => { M.SavasiBaslat(); o.Insaat.Sec(InsaatAraci.Yok); InsaAc(false); YanKapat(); o.Ses?.Cal("basla"); panelNo = -1; Yenile(); }, 25f, Stil.Kirmizi, null, "cephe"); BaslatDugmesi.style.position = Position.Absolute; BaslatDugmesi.style.right = 16f; BaslatDugmesi.style.bottom = 12f; BaslatDugmesi.style.width = 350f; BaslatDugmesi.style.height = 70f; Stil.Harf(BaslatDugmesi, "Sablon");
        }

        public void InsaAc(bool v) { if (v && !InsaAcik) Stil.Ac(insaSatiri, 0f, 26f); else Stil.Goster(insaSatiri, v); if (!v && o.Insaat.Arac != InsaatAraci.Yok) o.Insaat.Sec(InsaatAraci.Yok); }

        void YanKutu()
        {
            yanKutu = Stil.Kagit(kok, 14f); yanKutu.style.position = Position.Absolute; yanKutu.style.left = 10f; yanKutu.style.top = 128f; yanKutu.style.width = 440f;
            var b = Stil.Sira(yanKutu, Justify.SpaceBetween); yanBaslik = Stil.Bas(b, "", 23f); Stil.Dugme(b, "", () => { YanKapat(); Tik(); }, 15f, null, null, "kapat"); Stil.Cizgi(yanKutu, 2f, 9f, 2f); yanIc = new VisualElement(); yanIc.pickingMode = PickingMode.Ignore; yanKutu.Add(yanIc); Stil.Goster(yanKutu, false);
        }
        public void YanAc(string t) { if (yanTur == t) { YanKapat(); return; } yanTur = t; yanIz = ""; Stil.Ac(yanKutu, -40f, 0f); Yenile(); }
        public void YanKapat() { yanTur = ""; Stil.Goster(yanKutu, false); }

        Etiket EtiketKur(int i)
        {
            var k = new Etiket { i = i }; var e = new Button(() => { if (S.Tasinan != null) S.Gonder(i); else S.Sec(SecimTuru.Bolge, i); }) { focusable = false, text = "" }; k.e = e; var s = e.style; s.position = Position.Absolute; s.width = 214f; e.AddToClassList("celik"); e.AddToClassList("etiket"); Stil.Yuzey(e, "celik_koyu", 14, 0.6f); Stil.Bosluk(e, 11f, 6f); s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0f; s.alignItems = Align.Stretch; s.flexDirection = FlexDirection.Column; Stil.Kose(e, 5f); Stil.Kenar(e, new Color(1f, 1f, 1f, 0.14f), 2f); kok.Add(e);
            k.ad = Stil.Bas(e, "", 17f); k.guc = Stil.Yaz(e, "", 14.5f); foreach (var l in new[] { k.ad, k.guc }) { l.style.unityTextAlign = TextAnchor.MiddleCenter; Stil.Golge(l); } k.guc.enableRichText = true; k.canZemin = Stil.Cubuk(e, 6f, out k.can); return k;
        }

        public void BrifingKapat() { brifing.RemoveFromHierarchy(); brifingAcik = false; Yenile(); }

        void Brifing()
        {
            brifing = new VisualElement(); var s = brifing.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0f; s.backgroundColor = new Color(0f, 0f, 0f, 0.55f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; kok.Add(brifing);
            var u = Stil.Kagit(brifing, 34f); u.style.width = 1240f; var ust = Stil.Sira(u, Justify.SpaceBetween); ust.style.alignItems = Align.FlexStart; var sol = new VisualElement(); sol.style.flexGrow = 1f; sol.style.flexBasis = 0f; sol.style.marginRight = 34f; ust.Add(sol);
            Stil.Daktilo(sol, $"HAREKÂT EMRİ No. {o.bolum + 1}", 18f, Stil.Soluk); Stil.Sablon(sol, Oturum.Baslik[o.bolum], 58f).style.marginTop = -4f; Stil.Daktilo(sol, Oturum.Tarih[o.bolum] + "  ·  zorluk: " + Oturum.Zorluk, 19f, Stil.Sari); Stil.Cizgi(sol, 8f, 12f, 2f); Stil.Daktilo(sol, Oturum.Brifing[o.bolum], 19f);
            var ft = new VisualElement(); ft.style.width = 380f; ft.style.flexShrink = 0f; ust.Add(ft); var fo = Stil.Resim(ft, "foto_" + Ayar.Haritalar[o.bolum], 372f, 250f, 1.6f, true); Stil.Kenar(fo, new Color(0.95f, 0.92f, 0.82f), 10f); fo.style.marginTop = 10f; var at = Stil.Resim(ft, "atas", 50f, 106f, -5f); at.style.position = Position.Absolute; at.style.left = 46f; at.style.top = -20f; Stil.Muhur(u, "d_gizli", 200f, 94f, -8f, 462f, 40f, 0.85f);
            AskerTanitimi(u);
            Stil.Yaz(u, "Haritada neye sol tıklarsan onun dosyası açılır: cephe, maden, fabrika, tren, havaalanı, depo.  Kamera: WASD ve tekerlek, Alt basılıyken fareyle etrafa bakılır, B üsse döner.", 16f, false, Stil.Soluk).style.marginTop = 12f;
            var a = Stil.Sira(u); a.style.marginTop = 14f;
            var b = Stil.Dugme(a, Oturum.OgreticiAcik ? "ÖĞRETİCİYLE BAŞLA" : "HARİTAYI AÇ", () => { BrifingKapat(); o.Ogretici.Basla(Oturum.OgreticiAcik); Tik(); }, 25f, Stil.Kirmizi, null, Oturum.OgreticiAcik ? "ogretici" : "cephe"); b.style.height = 60f; b.style.flexGrow = 1f;
            var t = Stil.Dugme(a, Oturum.OgreticiAcik ? "Öğreticisiz oyna" : "Öğreticiyi aç ve başla", () => { Oturum.OgreticiAcik = !Oturum.OgreticiAcik; BrifingKapat(); o.Ogretici.Basla(Oturum.OgreticiAcik); Tik(); }, 20f); t.style.height = 60f; t.style.width = 320f;
        }

        void AskerTanitimi(VisualElement k)
        {
            var s = Stil.Sira(k); s.style.marginTop = 14f; s.style.alignItems = Align.Stretch;
            for (int q = 0; q < 4; q++)
            {
                var b = Askerler.Bilgi(M.Ayar.Millet, (Sinif)q); var u = Stil.Kart(s, 9f); u.style.flexGrow = 1f; u.style.flexBasis = 0f; u.style.marginRight = q < 3 ? 4f : 0f;
                Rozet(Foto(u, o.Dost.askerler[q].portre, 0f, 128f), q, 40f); var ba = Stil.Bas(u, b.Ad, 20f); ba.style.marginTop = 6f; ba.style.letterSpacing = 0f; Stil.Yaz(u, b.Silah, 14f, false, Stil.Soluk); Artilar(u, b.Arti, b.Eksi, 15f); Degerler(u, b.Savunma, b.Taarruz, b.Zirh);
            }
        }

        /// <summary>Resmin köşesine sınıfın silahını basar.</summary>
        static void Rozet(VisualElement foto, int sinif, float boy) { var r = new VisualElement(); r.pickingMode = PickingMode.Ignore; var s = r.style; s.position = Position.Absolute; s.right = s.bottom = 0f; s.width = s.height = boy; s.backgroundColor = new Color(0.10f, 0.11f, 0.08f, 0.88f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; foto.Add(r); Stil.Simge(r, new[] { "s_tufek", "s_mg", "s_hucum", "s_at" }[sinif], boy * 0.84f, Stil.Sari); }

        /// <summary>Beyaz kenarlı, koyu fonlu vesikalık.</summary>
        static VisualElement Foto(VisualElement k, Texture t, float en, float boy) { var r = Resim(k, t, en, boy); r.style.backgroundColor = new Color(0.25f, 0.26f, 0.20f); Stil.Kenar(r, new Color(0.96f, 0.94f, 0.86f), 4f); return r; }

        static VisualElement Resim(VisualElement k, Texture t, float en, float boy)
        {
            var r = new VisualElement(); if (en > 0f) r.style.width = en; r.style.height = boy; r.style.flexShrink = 0f; r.pickingMode = PickingMode.Ignore; k.Add(r); if (t == null) return r;
            r.style.backgroundImage = t is RenderTexture rt ? new StyleBackground(Background.FromRenderTexture(rt)) : new StyleBackground((Texture2D)t); r.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); r.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat); r.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); r.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); return r;
        }

        /// <summary>Artısı yeşil, eksisi kırmızı iki satır.</summary>
        static void Artilar(VisualElement k, string arti, string eksi, float boy)
        {
            foreach (var (i, m, c) in new[] { ("+", arti, Stil.Yesil), ("−", eksi, Acikk) }) { var s = Stil.Sira(k); s.style.alignItems = Align.FlexStart; var l = Stil.Yaz(s, i, boy + 3f, true, c); l.style.width = 15f; l.style.flexShrink = 0f; l.style.marginTop = -2f; var y = Stil.Yaz(s, m, boy, false, c); y.style.flexShrink = 1f; }
        }

        /// <summary>Savunma, taarruz ve zırha karşı gücü yan yana çubuklarla gösterir.</summary>
        static void Degerler(VisualElement k, float sav, float taar, float zirh)
        {
            if (sav + taar + zirh <= 0f) return; var s = Stil.Sira(k); s.style.marginTop = 5f;
            foreach (var (ad, d, c) in new[] { ("Savunma", sav, new Color(0.20f, 0.34f, 0.46f)), ("Taarruz", taar, new Color(0.68f, 0.28f, 0.10f)), ("Tanka", zirh, new Color(0.42f, 0.38f, 0.14f)) })
            { var u = new VisualElement(); u.pickingMode = PickingMode.Ignore; u.style.flexGrow = 1f; u.style.flexBasis = 0f; u.style.marginRight = 6f; s.Add(u); Stil.Yaz(u, $"{ad} {d:0.#}", 12f, false, Stil.Soluk); Stil.Cubuk(u, 8f, out var b); b.style.width = Length.Percent(Mathf.Clamp(d / (sav > 1.9f || taar > 1.9f ? 4.6f : 1.8f) * 100f, 0f, 100f)); b.style.backgroundColor = c; }
        }

        void Sonuc()
        {
            if (sonuc != null) return; bool z = M.Durum == MacDurumu.Kazanildi;
            sonuc = new VisualElement(); var s = sonuc.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0f; s.backgroundColor = new Color(0f, 0f, 0f, 0.6f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; kok.Add(sonuc);
            var u = Stil.Kagit(sonuc, 40f); u.style.width = 900f; Stil.Daktilo(u, "HAREKÂT RAPORU", 19f, Stil.Soluk); Stil.Sablon(u, Oturum.Baslik[o.bolum], 54f).style.marginTop = -4f; Stil.Cizgi(u, 6f, 16f, 2f);
            var mh = Stil.Resim(u, z ? "d_zafer" : M.Ayar.Cikarma ? "d_durdu" : "d_dustu", 470f, 150f, -5f); mh.style.alignSelf = Align.Center; mh.style.marginTop = 8f; mh.style.marginBottom = 22f; mh.style.opacity = 0f; mh.style.scale = new Scale(new Vector3(2.2f, 2.2f, 1f)); mh.style.transitionProperty = new List<StylePropertyName> { "opacity", "scale" }; mh.style.transitionDuration = new List<TimeValue> { new TimeValue(260, TimeUnit.Millisecond) }; mh.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseInCubic) }; mh.schedule.Execute(() => { mh.style.opacity = 0.92f; mh.style.scale = new Scale(Vector3.one); }).StartingIn(350);
            Stil.Daktilo(u, o.Olaylar.Count > 0 ? o.Olaylar[0] : "", 19f, Stil.Sari).style.marginBottom = 12f; Stil.Daktilo(u, Oturum.SonSoz[o.bolum], 20f); var a = Stil.Sira(u); a.style.marginTop = 26f;
            if (z && o.bolum < 3) { var sb = Stil.Dugme(a, "SONRAKİ BÖLÜM", () => Sahne.Ac(Ayar.Haritalar[o.bolum + 1]), 23f, Stil.Kirmizi, null, "devam"); sb.style.flexGrow = 1f; sb.style.height = 58f; }
            foreach (var (m, h) in new[] { ("Yeniden oyna", SceneManager.GetActiveScene().name), ("Ana menü", "AnaMenu") }) { var q = Stil.Dugme(a, m, () => Sahne.Ac(h), 21f, !z && h != "AnaMenu" ? Stil.Kirmizi : (Color?)null); q.style.height = 58f; q.style.minWidth = 190f; }
        }

        // ---------------- Yenileme ----------------

        void Tik() { o.Ses?.Cal("tik", 0.5f); yenile = 0f; }
        void Hata(string neden = null) { o.Ses?.Cal("hata", 0.5f); if (neden != null) Uyar(neden); }
        /// <summary>Üst ortada birkaç saniye görünen kısa uyarı.</summary>
        public void Uyar(string m) { uyariMetni = m; uyariSonu = Time.unscaledTime + 3f; yenile = 0f; }

        void Update()
        {
            var f = Mouse.current; FareArayuzde = false;
            if (f != null && kok.panel != null)
            {
                Vector2 p = f.position.ReadValue(); p.y = Screen.height - p.y; Vector2 q = RuntimePanelUtils.ScreenToPanel(kok.panel, p); FareArayuzde = kok.panel.Pick(q) != null;
                bool insa = o.Insaat.Arac != InsaatAraci.Yok; string m = CepheKamerasi.SerbestBakis ? "" : insa ? o.Insaat.Aciklama : S.UstYazi; Stil.Goster(imlec, m.Length > 0 && !FareArayuzde && !brifingAcik); if (m.Length > 0) { imlec.text = m; imlec.style.left = q.x + 20f; imlec.style.top = q.y + 14f; imlec.style.color = !insa ? Stil.Yazi : o.Insaat.Uygun ? Stil.Yesil : new Color(1f, 0.55f, 0.45f); }
            }
            var ib = Stil.Ipucu; Stil.Goster(ipucu, ib != null && ib.panel != null);
            if (ib != null && ib.panel != null)
            {
                ipucu.text = ib.tooltip; ipucu.BringToFront(); var w = ib.worldBound; float bw = ipucu.resolvedStyle.width, bh = ipucu.resolvedStyle.height, kw = kok.resolvedStyle.width, kh = kok.resolvedStyle.height; if (float.IsNaN(bw)) { bw = 380f; bh = 60f; }
                bool panelde = panel.worldBound.Contains(w.center) || birlikKutu.worldBound.Contains(w.center); ipucu.style.left = Mathf.Clamp(panelde ? panel.worldBound.xMin - bw - 8f : w.xMax + 10f + bw > kw ? w.xMin - bw - 10f : w.xMax + 10f, 4f, Mathf.Max(4f, kw - bw - 4f)); ipucu.style.top = Mathf.Clamp(w.yMin - (w.yMin > kh * 0.8f ? bh + 6f : 0f), 4f, Mathf.Max(4f, kh - bh - 4f));
            }
            var k = Keyboard.current; if (k != null && k.escapeKey.wasPressedThisFrame) EscTusu(); if (k != null && !Pencere.Acik && k.spaceKey.wasPressedThisFrame && M.Durum == MacDurumu.Savas) M.DurdurmayiDegistir();
            yenile -= Time.unscaledDeltaTime; if (yenile <= 0f) { yenile = 0.12f; Yenile(); }
        }

        void LateUpdate()
        {
            escBosOnce = EscBos;
            var c = Camera.main; if (c == null || kok.panel == null) return; float gen = kok.resolvedStyle.width, yuk = kok.resolvedStyle.height;
            for (int i = 0; i < etiketler.Count; i++)
            {
                var k = etiketler[i]; bool var = i < M.Bolgeler.Length && !brifingAcik && sonuc == null && (o.Insaat.Arac == InsaatAraci.Yok || o.Insaat.Arac == InsaatAraci.Istasyon); Vector3 e = Vector3.zero;
                if (var) { o.Bolge(i, out var y, out _); e = c.WorldToScreenPoint(y + Vector3.up * 7f); var = e.z > 0f && e.x > -60f && e.x < Screen.width + 60f && e.y > 40f && e.y < Screen.height * 1.02f; }
                Stil.Goster(k.e, var); if (!var) continue;
                Vector2 p = RuntimePanelUtils.ScreenToPanel(kok.panel, new Vector2(e.x, Screen.height - e.y)); float h = k.e.resolvedStyle.height; if (float.IsNaN(h)) h = 54f;
                k.e.style.left = Mathf.Clamp(p.x - 107f, 8f, gen - 222f); k.e.style.top = Mathf.Clamp(p.y - h - 26f, 122f, yuk - 170f); k.e.style.opacity = CepheKamerasi.SerbestBakis ? 0.55f : 1f;
            }
        }

        static string R(string m, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{m}</color>";

        void Yenile()
        {
            bool savas = M.Durum == MacDurumu.Savas; if (Bitti) Sonuc();
            string evre = M.Durum == MacDurumu.Planlama ? "Planlama" : M.Durum == MacDurumu.IkinciHatPlanlama ? "İkinci hat planı" : M.Ayar.Cikarma ? $"Çıkarma · {M.Saat:0.0} saat · {M.ToplamBirlik + M.ToplamTank} birlik"
                : M.Evre == SaldiriEvresi.IlkSaldiri ? $"İlk saldırı {M.EvreSaati:0.0}/{M.Ayar.IlkSaldiriSaat:0} saat" : M.Evre == SaldiriEvresi.Ara ? $"Ara · {M.EvreSaati:0.0} saat" : $"İkinci saldırı {M.EvreSaati:0.0}/{M.Ayar.IkinciSaldiriSaat:0} saat";
            saat.text = evre; Stil.SimgeDegis(havaSimge, HavaSimgesi(M.Hava)); hava.text = Mac.HavaAdi(M.Hava) + (M.TahminVar ? $"\n<size=13><color=#b8b094>1 saat sonra: {Mac.HavaAdi(M.Tahmin)}?</color></size>" : ""); Stil.Goster(tahminKutusu, savas && M.TahminVar && !M.OyuncuTahminEtti);
            void C(string k, bool var, string d) { var c = cipler[k]; Stil.Goster(c.kutu, var); c.sayi.text = d; }
            C("asker", Plan, (M.AskerPuani + M.YerlesecekBirlik).ToString()); C("hava", Plan, M.HavaPuani.ToString()); C("ikmal", true, M.IkmalPuani.ToString()); C("celik", true, M.Celik.ToString("0")); C("kereste", true, M.Kereste.ToString("0"));
            hiz.text = o.Hiz <= 0f ? "Bekliyor" : $"{o.Hiz:0}x"; durdur.text = M.Durduruldu ? $"Devam ({M.KalanDurdurma:0} sn)" : $"Durdur ({M.KalanDurdurma:0} sn)"; durdur.SetEnabled(savas && (M.Durduruldu || M.KalanDurdurma > 0f)); Stil.Renk(durdur, M.Durduruldu ? Stil.Kirmizi : Duz); Stil.DugmeSimge(durdur, M.Durduruldu ? "devam" : "durdur");
            cekil.text = M.Ayar.Cikarma ? "Gemilere al" : "Geri çekil"; Stil.Goster(cekil, savas && M.CekilmeHakki); Stil.Goster(hizliCekil, savas && M.HizliHatEngeli == null); Stil.Goster(BaslatDugmesi, Plan && !brifingAcik); BaslatDugmesi.text = M.Durum == MacDurumu.IkinciHatPlanlama ? "İKİNCİ HATTI BAŞLAT" : M.Ayar.Cikarma ? "ÇIKARMAYI BAŞLAT" : "SAVAŞI BAŞLAT"; BaslatDugmesi.SetEnabled(M.Bolgeler.Any(b => b.Kuvvet > 0));
            string uy = Time.unscaledTime < uyariSonu ? uyariMetni : M.Durduruldu ? "DURDURULDU" : M.Dalgalar.Count > 0 ? "BOMBARDIMAN GELİYOR: " + string.Join(", ", M.Dalgalar.Select(d => Hedef.Ad(M, d.Hedef))) : ""; uyari.text = uy; Stil.Goster(uyariKutu, uy.Length > 0);
            bool hv = savas && Time.unscaledTime - o.SonOlayZamani < 6f && M.Dalgalar.Count == 0 && telgraf == null; haber.text = o.SonOlay; Stil.Goster(haberKutu, hv);
            BirlikYenile(); PaneliYerlestir(); Insaat(); Yan(savas); PanelYenile();
            for (int i = 0; i < M.Bolgeler.Length && i < etiketler.Count; i++) EtiketYenile(etiketler[i], M.Bolgeler[i], savas);
        }

        /// <summary>Bir cephede sizin gücünüz; planlamada ikmalin tam geleceği varsayılır.</summary>
        float BizimGuc(Bolge b) => b.Guc;
        float DusmanGucu(Bolge b) => M.EtkinDusman(b) + (M.Ayar.Cikarma ? 1f : 0f);
        bool DusmanGizli => !M.Ayar.Cikarma && (M.Hava == HavaDurumu.Sis || M.Evre == SaldiriEvresi.Ara);

        void EtiketYenile(Etiket k, Bolge b, bool savas)
        {
            bool cik = M.Ayar.Cikarma, secili = S != null && (S.Tur == SecimTuru.Bolge && S.Sira == k.i || S.Tasinan != null); k.ad.text = $"{k.i + 1} · {b.Ad}"; float g = BizimGuc(b), d = DusmanGucu(b); Color c = new Color(1f, 1f, 1f, 0.14f);
            if (savas)
            {
                if (DusmanGizli || b.DusmanKuvvet <= 0) k.guc.text = $"Gücün {g:0.0}" + (M.Hava == HavaDurumu.Sis ? " · sis" : b.DusmanKuvvet <= 0 ? " · düşman yok" : "");
                else { bool iyi = g >= d; bool ilgili = !cik || b.Kuvvet > 0; c = !ilgili ? c : iyi ? Stil.Yesil : new Color(0.90f, 0.30f, 0.22f); k.guc.text = $"{R($"{g:0.0}", iyi ? Stil.Yesil : Acikk)} — düşman {d:0.0}{(b.DusmanTank > 0 ? $" ({b.DusmanTank} tank)" : "")}"; }
            }
            else { bool ol = M.Istihbarat.Olasilik.Length == M.Bolgeler.Length && (M.Durum == MacDurumu.Planlama || cik); float yz = ol ? M.Istihbarat.Olasilik[k.i] : 0f; k.guc.text = (ol ? (cik ? "Savunma " : "Saldırı ") + R($"%{yz:0}", yz >= 30f ? Acikk : Stil.Yazi) + " · " : "") + $"{b.Birlik} birlik{(b.TankSayisi > 0 ? $", {b.TankSayisi} tank" : "")}"; }
            Stil.Kenar(k.e, secili ? Stil.Sari : c, 2f); Stil.Goster(k.canZemin, savas); k.can.style.width = Length.Percent(Mathf.Clamp(b.Dayaniklilik, 0f, 100f)); k.can.style.backgroundColor = cik ? new Color(0.85f, 0.38f, 0.3f) : b.Dayaniklilik > 50f ? Stil.Yesil : b.Dayaniklilik > 25f ? Stil.Sari : Stil.Kirmizi;
        }

        void Insaat()
        {
            var m = M.Bul(YapiTuru.Maden); var f = M.Bul(YapiTuru.Fabrika); var i = M.Bul(YapiTuru.Istasyon);
            foreach (var a in Araclar) { Stil.Renk(a.Value, o.Insaat.Arac == a.Key ? Stil.Kirmizi : Duz); a.Value.SetEnabled(!Bitti && !(a.Key == InsaatAraci.Maden && m != null || a.Key == InsaatAraci.Fabrika && f != null || a.Key == InsaatAraci.Kisla && M.Bul(YapiTuru.Kisla) != null || a.Key == InsaatAraci.TankFabrikasi && M.Bul(YapiTuru.TankFabrikasi) != null || a.Key == InsaatAraci.UcakFabrikasi && M.Bul(YapiTuru.UcakFabrikasi) != null)); }
            Stil.Renk(InsaDugmesi, InsaAcik ? Stil.Kirmizi : Duz); Stil.Renk(RaporDugmesi, yanTur == "rapor" ? Stil.Kirmizi : Duz); Stil.Renk(gunlukDugmesi, yanTur == "gunluk" ? Stil.Kirmizi : Duz);
            string d = M.HatTamam ? M.TrenArizaSaat > 0f ? $"Tren bekliyor · {M.TrenArizaSaat:0.0} saat" : M.YanginSaat > 0f ? $"{Mac.YapiAdi(M.YananYapi)} yanıyor · {M.YanginSaat:0.0} saat" : M.Vardiyalar.Count == 0 ? "Maden boş: madene tıkla, vardiya aç" : "" : M.HatDosendi ? $"Hat kopuk · onarım {M.KopukKalanSaat:0.0} saat" : m == null ? "Sıradaki: kömür yatağına maden" : f == null ? "Sıradaki: fabrika" : i == null ? "Sıradaki: cephe istasyonu" : "Sıradaki: üçünü rayla bağla";
            hatDurumu.text = d; Stil.Goster(hatDurumu, d.Length > 0 && !brifingAcik); hatDurumu.style.color = Stil.Ton(hatDurumu, M.HatDosendi && !M.HatTamam ? Acikk : Stil.Yazi);
        }

        void Yan(bool savas)
        {
            if (yanTur == "") return;
            if (yanTur == "rapor")
            {
                string iz = "p" + M.Durum + string.Join("", M.Istihbarat.Raporlar.Select(r => r.Dogrulandi ? "1" : "0")) + M.AskerPuani; if (iz == yanIz) return; yanIz = iz; yanIc.Clear(); yanBaslik.text = "İSTİHBARAT RAPORLARI";
                if (M.Istihbarat.Olasilik.Length == M.Bolgeler.Length) for (int i = 0; i < M.Istihbarat.Raporlar.Count; i++)
                {
                    var r = M.Istihbarat.Raporlar[i]; int q = i; var s = Stil.Sira(yanIc, Justify.SpaceBetween); s.style.marginBottom = 4f; string t = r.Tur == RaporTuru.HavaFotografi ? "Hava fotoğrafı" : r.Tur == RaporTuru.Telsiz ? "Telsiz" : "Ajan";
                    var l = Stil.Yaz(s, $"{t}: {M.Bolgeler[r.Bolge].Ad}" + (r.Dogrulandi ? r.Yanlis ? " · YANLIŞ" : " · DOĞRU" : ""), 16f, false, r.Dogrulandi ? r.Yanlis ? Acikk : Stil.Yesil : Stil.Yazi); l.style.flexShrink = 1f;
                    if (!r.Dogrulandi && M.Durum == MacDurumu.Planlama && M.Ayar.YanlisRapor) Stil.Dugme(s, "Doğrula", () => { if (!M.RaporDogrula(q)) Hata("Asker puanı ya da doğrulama hakkı yok"); else Tik(); }, 13f, null, "1 asker puanı");
                }
                Stil.Yaz(yanIc, (M.Ayar.Cikarma ? "Cephe etiketindeki yüzde savunmanın nerede toplandığını gösterir: düşük yüzde, zayıf kıyı." : "Cephe etiketindeki yüzde düşmanın nereye saldıracağını gösterir: en yükseğini güçlendir.") + (M.Ayar.YanlisRapor && !M.IkinciHat ? " Beş rapordan biri yanlıştır." : ""), 15f, false, Stil.Soluk).style.marginTop = 6f;
            }
            else
            {
                string iz = "s" + o.Olaylar.Count + (o.Olaylar.Count > 0 ? o.Olaylar[0] : ""); if (iz == yanIz) return; yanIz = iz; yanIc.Clear(); yanBaslik.text = "CEPHE GÜNLÜĞÜ";
                if (o.Olaylar.Count == 0) Stil.Yaz(yanIc, "Henüz olay yok.", 15f, false, Stil.Soluk);
                for (int i = 0; i < Mathf.Min(14, o.Olaylar.Count); i++) { var l = Stil.Yaz(yanIc, o.Olaylar[i], 15f, i == 0, i == 0 ? Stil.Yazi : Stil.Soluk); l.style.marginBottom = 4f; }
            }
        }
    }
}
