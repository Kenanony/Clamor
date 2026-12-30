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
        static readonly Color Duz = new Color(0.27f, 0.28f, 0.21f, 1f), Acikk = new Color(0.96f, 0.55f, 0.45f);
        OyunYoneticisi o; VisualElement kok; float yenile;
        Mac M => o.Mac;
        Secim S => o.Secim;
        bool Plan => M.Durum == MacDurumu.Planlama || M.Durum == MacDurumu.IkinciHatPlanlama;
        bool Bitti => M.Durum == MacDurumu.Kazanildi || M.Durum == MacDurumu.Kaybedildi;

        Label ipucu, saat, hava, butce, uyari, haber, imlec, hatDurumu; Button durdur, cekil, hizliCekil, hiz; VisualElement brifing, sonuc, tahminKutusu, insaSatiri, yanKutu, yanIc; Label yanBaslik;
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
            UstCubuk(); AltCubuk(); YanKutu(); PanelKur();
            imlec = Stil.Yaz(kok, "", 16f, true); var s = imlec.style; s.position = Position.Absolute; s.backgroundColor = Stil.Zemin; s.paddingLeft = s.paddingRight = 9f; s.paddingTop = s.paddingBottom = 5f; Stil.Kose(imlec, 4f);
            ipucu = Stil.Yaz(kok, "", 15f); s = ipucu.style; s.position = Position.Absolute; s.maxWidth = 380f; s.backgroundColor = new Color(0.05f, 0.055f, 0.04f, 0.97f); s.paddingLeft = s.paddingRight = 11f; s.paddingTop = s.paddingBottom = 8f; Stil.Kose(ipucu, 4f); Stil.Kenar(ipucu, new Color(1f, 1f, 1f, 0.16f), 1f); Stil.Goster(ipucu, false);
            Brifing(); Yenile();
        }

        // ---------------- Kurulum ----------------

        void UstCubuk()
        {
            var u = Stil.Kutu(kok, 6f); u.style.position = Position.Absolute; u.style.top = 10f; u.style.left = 12f; u.style.right = 12f; u.style.flexDirection = FlexDirection.Row; u.style.alignItems = Align.Center;
            var a = new VisualElement(); a.pickingMode = PickingMode.Ignore; a.style.width = 400f; u.Add(a); saat = Stil.Yaz(a, "", 20f, true); hava = Stil.Yaz(a, "", 14f, false, Stil.Soluk);
            butce = Stil.Yaz(u, "", 18f, true); butce.enableRichText = true; butce.style.flexGrow = 1f;
            hiz = Stil.Dugme(u, "1x", () => { o.Hiz = o.Hiz >= 3f ? 1f : o.Hiz + 1f; Tik(); }, 17f, null, "Oyun hızı");
            durdur = Stil.Dugme(u, "Durdur", () => { M.DurdurmayiDegistir(); Tik(); }, 17f, null, "Boşluk tuşu");
            cekil = Stil.Dugme(u, "Geri çekil", () => { if (M.GeriCekil()) Tik(); }, 17f, Stil.Mavi, "Maç başına bir kez: birliklerinin dörtte üçüyle ikinci hatta geçersin, savaş durur ve yeniden dizilirsin");
            hizliCekil = Stil.Dugme(u, "Hızlı çekil", () => { string e = M.HizliHatEngeli; if (e != null || !M.HizliHatCekil()) Hata(e); else { S.Temizle(); Tik(); } }, 17f, Stil.Kirmizi, "Aynı çekilme hakkıyla: bütün cephe savaş durmadan ikinci hatta koşar, birliklerin %85'i kurtulur ve kendiliğinden yerleşir");
            Stil.Dugme(u, "Menü", () => Sahne.Ac("AnaMenu"), 17f);
            tahminKutusu = Stil.Kutu(kok, 6f); tahminKutusu.style.position = Position.Absolute; tahminKutusu.style.top = 72f; tahminKutusu.style.left = 12f; tahminKutusu.style.flexDirection = FlexDirection.Row; tahminKutusu.style.alignItems = Align.Center; Stil.Yaz(tahminKutusu, "Hava tahminin:  ", 14f, false, Stil.Soluk);
            foreach (HavaDurumu h in new[] { HavaDurumu.Acik, HavaDurumu.Yagmur, HavaDurumu.Sis, HavaDurumu.Firtina }) { var q = h; Stil.Dugme(tahminKutusu, Mac.HavaAdi(h), () => { M.HavaTahminEt(q); Tik(); }, 13f, null, "Haritadaki işaretleri oku: kendi tahminin yanılma payını %30'dan %20'ye indirir"); }
            var orta = new VisualElement(); orta.pickingMode = PickingMode.Ignore; orta.style.position = Position.Absolute; orta.style.top = 74f; orta.style.left = 460f; orta.style.right = 460f; orta.style.alignItems = Align.Center; kok.Add(orta);
            uyari = Stil.Yaz(orta, "", 24f, true, Stil.Sari); haber = Stil.Yaz(orta, "", 17f); foreach (var l in new[] { uyari, haber }) { l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.backgroundColor = Stil.Zemin; l.style.paddingLeft = l.style.paddingRight = 14f; l.style.paddingTop = l.style.paddingBottom = 5f; l.style.marginBottom = 5f; Stil.Kose(l, 5f); }
        }

        void AltCubuk()
        {
            var u = new VisualElement(); u.pickingMode = PickingMode.Ignore; u.style.position = Position.Absolute; u.style.bottom = 14f; u.style.left = 0f; u.style.right = 0f; u.style.alignItems = Align.Center; kok.Add(u);
            insaSatiri = Stil.Kutu(u, 8f); insaSatiri.style.flexDirection = FlexDirection.Row; insaSatiri.style.alignItems = Align.Stretch; insaSatiri.style.marginBottom = 8f; insaSatiri.style.flexWrap = Wrap.Wrap; insaSatiri.style.justifyContent = Justify.Center; insaSatiri.style.maxWidth = 1500f; Stil.Goster(insaSatiri, false);
            void A(InsaatAraci a, string m, string alt, string ip) { var d = Araclar[a] = Stil.Dugme(insaSatiri, m + "\n<size=13><color=#b3ab94>" + alt + "</color></size>", () => { o.Insaat.Sec(a); S.Temizle(); Tik(); }, 16f, null, ip); d.enableRichText = true; d.style.minWidth = 118f; d.style.height = 52f; }
            string B(YapiTuru t) { M.YapiBedeli(t, out float c, out float k); return $"{c:0} çelik · {k:0} kereste"; }
            A(InsaatAraci.Maden, "Maden", B(YapiTuru.Maden), "Yalnız kömür yatağına kurulur. Trenin ve fabrikanın yakıtını çıkarır."); A(InsaatAraci.Fabrika, "Fabrika", B(YapiTuru.Fabrika), "Kömürü trenin taşıyacağı yüke çevirir."); A(InsaatAraci.Istasyon, "İstasyon", B(YapiTuru.Istasyon), "Trenin yükü indirdiği yer. Yakın cepheler yükü tam alır."); A(InsaatAraci.Ray, "Ray döşe", "metreyle", "Yapıdan yapıya tıklayarak güzergâhı çiz: maden, fabrika, istasyon.");
            A(InsaatAraci.Asfalt, "Asfalt döşe", "yolu hızlandırır", "100 metresi 1,2 çelik ve 0,8 kereste. Toprak yolun üstüne tıkla ya da basılı tutup sürükle. Asfaltta kamyon ve tanklar çok daha hızlı gider, ikmal kamyonu daha çok yük taşır, yağmurdan etkilenmez.");
            A(InsaatAraci.Kisla, "Kışla", B(YapiTuru.Kisla), "Yeni asker birlikleri yetiştirir. Uzman sınıfların sınırını 2 artırır."); A(InsaatAraci.TankFabrikasi, "Tank fabrikası", B(YapiTuru.TankFabrikasi), "Orta ve ağır tank üretir."); A(InsaatAraci.UcakFabrikasi, "Uçak fabrikası", B(YapiTuru.UcakFabrikasi), "Avcı ve bombardıman uçağı üretir."); A(InsaatAraci.Sok, "Sök", "malzeme döner", "Yapı ya da ray söker.");
            var s = Stil.Sira(u); InsaDugmesi = Stil.Dugme(s, "İNŞA ET", () => { InsaAc(!InsaAcik); Tik(); }, 20f); RaporDugmesi = Stil.Dugme(s, "RAPORLAR", () => { YanAc("rapor"); Tik(); }, 20f); gunlukDugmesi = Stil.Dugme(s, "GÜNLÜK", () => { YanAc("gunluk"); Tik(); }, 20f);
            foreach (var d in new[] { InsaDugmesi, RaporDugmesi, gunlukDugmesi }) { d.style.height = 46f; d.style.minWidth = 150f; }
            hatDurumu = Stil.Yaz(s, "", 15f, true); hatDurumu.style.marginLeft = 14f; hatDurumu.style.backgroundColor = Stil.Zemin; hatDurumu.style.paddingLeft = hatDurumu.style.paddingRight = 10f; hatDurumu.style.paddingTop = hatDurumu.style.paddingBottom = 6f; Stil.Kose(hatDurumu, 4f);
            BaslatDugmesi = Stil.Dugme(kok, "SAVAŞI BAŞLAT", () => { M.SavasiBaslat(); o.Insaat.Sec(InsaatAraci.Yok); InsaAc(false); YanKapat(); o.Ses?.Cal("basla"); panelNo = -1; Yenile(); }, 24f, Stil.Kirmizi); BaslatDugmesi.style.position = Position.Absolute; BaslatDugmesi.style.right = 14f; BaslatDugmesi.style.bottom = 14f; BaslatDugmesi.style.width = 300f; BaslatDugmesi.style.height = 60f;
        }

        public void InsaAc(bool v) { Stil.Goster(insaSatiri, v); if (!v && o.Insaat.Arac != InsaatAraci.Yok) o.Insaat.Sec(InsaatAraci.Yok); }

        void YanKutu()
        {
            yanKutu = Stil.Kutu(kok); yanKutu.style.position = Position.Absolute; yanKutu.style.left = 12f; yanKutu.style.top = 120f; yanKutu.style.width = 390f;
            var b = Stil.Sira(yanKutu, Justify.SpaceBetween); yanBaslik = Stil.Yaz(b, "", 19f, true, Stil.Sari); Stil.Dugme(b, "✕", () => { YanKapat(); Tik(); }, 15f); yanIc = new VisualElement(); yanIc.pickingMode = PickingMode.Ignore; yanKutu.Add(yanIc); Stil.Goster(yanKutu, false);
        }
        void YanAc(string t) { if (yanTur == t) { YanKapat(); return; } yanTur = t; yanIz = ""; Stil.Goster(yanKutu, true); Yenile(); }
        public void YanKapat() { yanTur = ""; Stil.Goster(yanKutu, false); }

        Etiket EtiketKur(int i)
        {
            var k = new Etiket { i = i }; var e = new Button(() => { if (S.Tasinan != null) S.Gonder(i); else S.Sec(SecimTuru.Bolge, i); }) { focusable = false, text = "" }; k.e = e; var s = e.style; s.position = Position.Absolute; s.width = 206f; s.backgroundColor = Stil.Zemin; s.paddingLeft = s.paddingRight = 8f; s.paddingTop = s.paddingBottom = 5f; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0f; s.alignItems = Align.Stretch; s.flexDirection = FlexDirection.Column; Stil.Kose(e, 5f); Stil.Kenar(e, new Color(1f, 1f, 1f, 0.14f), 2f); kok.Add(e);
            k.ad = Stil.Yaz(e, "", 16f, true); k.guc = Stil.Yaz(e, "", 14f); k.guc.enableRichText = true; k.canZemin = Stil.Cubuk(e, 6f, out k.can); return k;
        }

        public void BrifingKapat() { brifing.RemoveFromHierarchy(); brifingAcik = false; Yenile(); }

        void Brifing()
        {
            brifing = new VisualElement(); var s = brifing.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0f; s.backgroundColor = new Color(0f, 0f, 0f, 0.55f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; kok.Add(brifing);
            var u = Stil.Kutu(brifing, 30f); u.style.width = 1120f; Stil.Yaz(u, Oturum.Baslik[o.bolum], 40f, true); Stil.Yaz(u, Oturum.Tarih[o.bolum] + " · " + Oturum.Zorluk, 20f, false, Stil.Sari).style.marginBottom = 14f; Stil.Yaz(u, Oturum.Brifing[o.bolum], 20f);
            AskerTanitimi(u);
            Stil.Yaz(u, "Haritada neye sol tıklarsan onun paneli açılır: cephe, maden, fabrika, tren, havaalanı, depo.  Kamera: WASD ve tekerlek.", 16f, false, Stil.Soluk).style.marginTop = 14f;
            var a = Stil.Sira(u); a.style.marginTop = 16f;
            var b = Stil.Dugme(a, Oturum.OgreticiAcik ? "Öğreticiyle başla" : "Haritayı aç", () => { BrifingKapat(); o.Ogretici.Basla(Oturum.OgreticiAcik); Tik(); }, 24f, Stil.Kirmizi); b.style.height = 54f; b.style.flexGrow = 1f;
            var t = Stil.Dugme(a, Oturum.OgreticiAcik ? "Öğreticisiz oyna" : "Öğreticiyi aç ve başla", () => { Oturum.OgreticiAcik = !Oturum.OgreticiAcik; BrifingKapat(); o.Ogretici.Basla(Oturum.OgreticiAcik); Tik(); }, 20f); t.style.height = 54f; t.style.width = 300f;
        }

        void AskerTanitimi(VisualElement k)
        {
            var s = Stil.Sira(k); s.style.marginTop = 14f; s.style.alignItems = Align.Stretch;
            for (int q = 0; q < 4; q++)
            {
                var b = Askerler.Bilgi(M.Ayar.Millet, (Sinif)q); var u = Stil.Kutu(s, 8f); u.style.flexGrow = 1f; u.style.flexBasis = 0f; u.style.marginRight = q < 3 ? 8f : 0f; u.style.backgroundColor = Stil.Acik;
                Resim(u, o.Dost.askerler[q].portre, 0f, 130f); Stil.Yaz(u, b.Ad, 18f, true, Stil.Sari); Stil.Yaz(u, b.Silah, 14f, false, Stil.Soluk); Artilar(u, b.Arti, b.Eksi, 15f); Degerler(u, b.Savunma, b.Taarruz, b.Zirh);
            }
        }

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
            foreach (var (ad, d, c) in new[] { ("Savunma", sav, new Color(0.42f, 0.62f, 0.86f)), ("Taarruz", taar, new Color(0.90f, 0.52f, 0.30f)), ("Tanka", zirh, new Color(0.80f, 0.74f, 0.42f)) })
            { var u = new VisualElement(); u.pickingMode = PickingMode.Ignore; u.style.flexGrow = 1f; u.style.flexBasis = 0f; u.style.marginRight = 6f; s.Add(u); Stil.Yaz(u, $"{ad} {d:0.#}", 12f, false, Stil.Soluk); Stil.Cubuk(u, 6f, out var b); b.style.width = Length.Percent(Mathf.Clamp(d / (sav > 1.9f || taar > 1.9f ? 4.6f : 1.8f) * 100f, 0f, 100f)); b.style.backgroundColor = c; }
        }

        void Sonuc()
        {
            if (sonuc != null) return; bool z = M.Durum == MacDurumu.Kazanildi;
            sonuc = new VisualElement(); var s = sonuc.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0f; s.backgroundColor = new Color(0f, 0f, 0f, 0.6f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; kok.Add(sonuc);
            var u = Stil.Kutu(sonuc, 30f); u.style.width = 820f; Stil.Yaz(u, z ? "ZAFER" : M.Ayar.Cikarma ? "ÇIKARMA DURDU" : "HAT DÜŞTÜ", 58f, true, z ? Stil.Yesil : new Color(0.93f, 0.42f, 0.33f)); Stil.Yaz(u, o.Olaylar.Count > 0 ? o.Olaylar[0] : "", 20f, false, Stil.Soluk).style.marginBottom = 16f;
            Stil.Yaz(u, Oturum.SonSoz[o.bolum], 20f); var a = Stil.Sira(u); a.style.marginTop = 24f;
            if (z && o.bolum < 3) Stil.Dugme(a, "Sonraki bölüm", () => Sahne.Ac(Ayar.Haritalar[o.bolum + 1]), 22f, Stil.Kirmizi);
            Stil.Dugme(a, "Yeniden oyna", () => Sahne.Ac(SceneManager.GetActiveScene().name), 22f); Stil.Dugme(a, "Ana menü", () => Sahne.Ac("AnaMenu"), 22f);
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
                bool insa = o.Insaat.Arac != InsaatAraci.Yok; string m = insa ? o.Insaat.Aciklama : S.UstYazi; Stil.Goster(imlec, m.Length > 0 && !FareArayuzde && !brifingAcik); if (m.Length > 0) { imlec.text = m; imlec.style.left = q.x + 20f; imlec.style.top = q.y + 14f; imlec.style.color = !insa ? Stil.Yazi : o.Insaat.Uygun ? Stil.Yesil : new Color(1f, 0.55f, 0.45f); }
            }
            var ib = Stil.Ipucu; Stil.Goster(ipucu, ib != null && ib.panel != null);
            if (ib != null && ib.panel != null)
            {
                ipucu.text = ib.tooltip; ipucu.BringToFront(); var w = ib.worldBound; float bw = ipucu.resolvedStyle.width, bh = ipucu.resolvedStyle.height, kw = kok.resolvedStyle.width, kh = kok.resolvedStyle.height; if (float.IsNaN(bw)) { bw = 380f; bh = 60f; }
                bool panelde = panel.worldBound.Contains(w.center); ipucu.style.left = Mathf.Clamp(panelde ? panel.worldBound.xMin - bw - 8f : w.xMax + 10f + bw > kw ? w.xMin - bw - 10f : w.xMax + 10f, 4f, Mathf.Max(4f, kw - bw - 4f)); ipucu.style.top = Mathf.Clamp(w.yMin - (w.yMin > kh * 0.8f ? bh + 6f : 0f), 4f, Mathf.Max(4f, kh - bh - 4f));
            }
            var k = Keyboard.current; if (k != null && k.spaceKey.wasPressedThisFrame && M.Durum == MacDurumu.Savas) M.DurdurmayiDegistir();
            yenile -= Time.unscaledDeltaTime; if (yenile <= 0f) { yenile = 0.12f; Yenile(); }
        }

        void LateUpdate()
        {
            var c = Camera.main; if (c == null || kok.panel == null) return; float gen = kok.resolvedStyle.width, yuk = kok.resolvedStyle.height;
            for (int i = 0; i < etiketler.Count; i++)
            {
                var k = etiketler[i]; bool var = i < M.Bolgeler.Length && !brifingAcik && sonuc == null && (o.Insaat.Arac == InsaatAraci.Yok || o.Insaat.Arac == InsaatAraci.Istasyon); Vector3 e = Vector3.zero;
                if (var) { o.Bolge(i, out var y, out _); e = c.WorldToScreenPoint(y + Vector3.up * 7f); var = e.z > 0f && e.x > -60f && e.x < Screen.width + 60f && e.y > 40f && e.y < Screen.height * 1.02f; }
                Stil.Goster(k.e, var); if (!var) continue;
                Vector2 p = RuntimePanelUtils.ScreenToPanel(kok.panel, new Vector2(e.x, Screen.height - e.y)); float h = k.e.resolvedStyle.height; if (float.IsNaN(h)) h = 54f;
                k.e.style.left = Mathf.Clamp(p.x - 103f, 8f, gen - 214f); k.e.style.top = Mathf.Clamp(p.y - h - 26f, 122f, yuk - 170f);
            }
        }

        static string R(string m, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{m}</color>";

        void Yenile()
        {
            bool savas = M.Durum == MacDurumu.Savas; if (Bitti) Sonuc();
            string evre = M.Durum == MacDurumu.Planlama ? "Planlama" : M.Durum == MacDurumu.IkinciHatPlanlama ? "İkinci hat planı" : M.Ayar.Cikarma ? $"Çıkarma · kalan {Mathf.Max(0f, M.Ayar.CikarmaSuresi - M.Saat):0.0} saat"
                : M.Evre == SaldiriEvresi.IlkSaldiri ? $"İlk saldırı {M.EvreSaati:0.0}/{M.Ayar.IlkSaldiriSaat:0} saat" : M.Evre == SaldiriEvresi.Ara ? $"Ara · {M.EvreSaati:0.0} saat" : $"İkinci saldırı {M.EvreSaati:0.0}/{M.Ayar.IkinciSaldiriSaat:0} saat";
            saat.text = Oturum.Baslik[o.bolum] + " · " + evre; hava.text = "Hava: " + Mac.HavaAdi(M.Hava) + (M.TahminVar ? $" · 1 saat sonra: {Mac.HavaAdi(M.Tahmin)}?" : ""); Stil.Goster(tahminKutusu, savas && M.TahminVar && !M.OyuncuTahminEtti);
            string Y(string a, string d) => $"{a} {R(d, Stil.Sari)}  ·  ";
            butce.text = (Plan ? Y("Asker puanı", (M.AskerPuani + M.YerlesecekBirlik).ToString()) : "") + (Plan ? Y("Hava puanı", M.HavaPuani.ToString()) : "") + Y("İkmal puanı", M.IkmalPuani.ToString()) + Y("Çelik", M.Celik.ToString("0")) + $"Kereste {R(M.Kereste.ToString("0"), Stil.Sari)}";
            hiz.text = o.Hiz <= 0f ? "Bekliyor" : $"{o.Hiz:0}x"; durdur.text = M.Durduruldu ? $"Devam ({M.KalanDurdurma:0} sn)" : $"Durdur ({M.KalanDurdurma:0} sn)"; durdur.SetEnabled(savas && (M.Durduruldu || M.KalanDurdurma > 0f)); Stil.Renk(durdur, M.Durduruldu ? Stil.Kirmizi : Duz);
            cekil.text = M.Ayar.Cikarma ? "Gemilere al" : "Geri çekil"; Stil.Goster(cekil, savas && M.CekilmeHakki); Stil.Goster(hizliCekil, savas && M.HizliHatEngeli == null); Stil.Goster(BaslatDugmesi, Plan && !brifingAcik); BaslatDugmesi.text = M.Durum == MacDurumu.IkinciHatPlanlama ? "İKİNCİ HATTI BAŞLAT" : M.Ayar.Cikarma ? "ÇIKARMAYI BAŞLAT" : "SAVAŞI BAŞLAT"; BaslatDugmesi.SetEnabled(M.Bolgeler.Any(b => b.Kuvvet > 0));
            string uy = Time.unscaledTime < uyariSonu ? uyariMetni : M.Durduruldu ? "DURDURULDU" : M.Dalgalar.Count > 0 ? "BOMBARDIMAN GELİYOR: " + string.Join(", ", M.Dalgalar.Select(d => Hedef.Ad(M, d.Hedef))) : ""; uyari.text = uy; Stil.Goster(uyari, uy.Length > 0);
            bool hv = savas && Time.unscaledTime - o.SonOlayZamani < 6f && M.Dalgalar.Count == 0; haber.text = o.SonOlay; Stil.Goster(haber, hv);
            Insaat(); Yan(savas); PanelYenile();
            for (int i = 0; i < M.Bolgeler.Length && i < etiketler.Count; i++) EtiketYenile(etiketler[i], M.Bolgeler[i], savas);
        }

        /// <summary>Bir cephede sizin gücünüz; planlamada ikmalin tam geleceği varsayılır.</summary>
        float BizimGuc(Bolge b) => b.Guc;
        float DusmanGucu(Bolge b) => M.EtkinDusman(b) + (M.Ayar.Cikarma ? 1f : 0f);
        bool DusmanGizli => !M.Ayar.Cikarma && (M.Hava == HavaDurumu.Sis || M.Evre == SaldiriEvresi.Ara);

        void EtiketYenile(Etiket k, Bolge b, bool savas)
        {
            bool cik = M.Ayar.Cikarma, secili = S != null && (S.Tur == SecimTuru.Bolge && S.Sira == k.i || S.Tasinan != null); k.ad.text = b.Ad; float g = BizimGuc(b), d = DusmanGucu(b); Color c = new Color(1f, 1f, 1f, 0.14f);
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
            string d = M.HatTamam ? M.Vardiyalar.Count == 0 ? "Maden boş: madene tıkla, vardiya aç" : "" : M.HatDosendi ? $"Hat kopuk · onarım {M.KopukKalanSaat:0.0} saat" : m == null ? "Sıradaki: kömür yatağına maden" : f == null ? "Sıradaki: fabrika" : i == null ? "Sıradaki: cephe istasyonu" : "Sıradaki: üçünü rayla bağla";
            hatDurumu.text = d; Stil.Goster(hatDurumu, d.Length > 0 && !brifingAcik); hatDurumu.style.color = M.HatDosendi && !M.HatTamam ? Acikk : Stil.Sari;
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
                    var l = Stil.Yaz(s, $"{t}: {M.Bolgeler[r.Bolge].Ad}" + (r.Dogrulandi ? r.Yanlis ? "  YANLIŞ" : "  DOĞRU" : ""), 16f, false, r.Dogrulandi ? r.Yanlis ? Acikk : Stil.Yesil : Stil.Yazi); l.style.flexShrink = 1f;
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
