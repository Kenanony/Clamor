using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Ekranı karartıp ortada açılan kâğıt dosya: ayarlar ve başarımlar. Açıkken oyun bekler.</summary>
    public static class Pencere
    {
        static VisualElement perde;
        public static bool Acik => perde != null && perde.panel != null;
        public static VisualElement Kok => Acik ? perde : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Sifirla() => perde = null;

        public static void Kapat() { perde?.RemoveFromHierarchy(); perde = null; Stil.Ipucu = null; }

        public static VisualElement Ac(VisualElement kok, float genislik, string baslik, string alt)
        {
            bool yeni = !Acik; Kapat(); perde = new VisualElement(); var s = perde.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0f; s.backgroundColor = new Color(0f, 0f, 0f, 0.72f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; kok.Add(perde);
            var u = Stil.Kagit(perde, 30f); u.style.width = genislik; var b = Stil.Sira(u, Justify.SpaceBetween); b.style.alignItems = Align.FlexStart; var y = new VisualElement(); b.Add(y); Stil.Sablon(y, baslik, 48f).style.marginTop = -6f; if (alt != null) Stil.Daktilo(y, alt, 18f, Stil.Soluk);
            var k = Stil.Dugme(b, "Kapat (Esc)", Kapat, 17f, null, null, "kapat"); k.style.height = 42f; Stil.Cizgi(u, 6f, 14f, 2f); if (yeni) Stil.Ac(u, 0f, 24f); return u;
        }
    }

    /// <summary>Ayarlar: grafik, ekran ve ses. Ana menüde ve oyun içinde Esc ile açılır, her seçim anında uygulanır.</summary>
    public static class AyarMenusu
    {
        static int sekme;

        /// <param name="anaMenu">Oyun içinden açıldıysa ana menüye dönüş; menüdeyken boş.</param>
        public static void Ac(VisualElement kok, Action anaMenu = null, int sec = -1)
        {
            if (sec >= 0) sekme = sec; var u = Pencere.Ac(kok, 1120f, "AYARLAR", anaMenu != null ? "Savaş bekliyor. Kapatınca kaldığı yerden sürer." : "Her seçim hemen uygulanır ve kaydedilir."); void Yenile() => Ac(kok, anaMenu);
            var s = Stil.Sira(u); s.style.marginBottom = 16f; int n = 0;
            foreach (var (ad, simge) in new[] { ("GRAFİK", "grafik"), ("EKRAN", "ekran"), ("SES", "ses") }) { int q = n++; var d = Stil.Dugme(s, ad, () => { sekme = q; Yenile(); }, 22f, sekme == q ? Stil.Kirmizi : (Color?)null, null, simge); d.style.height = 54f; d.style.flexGrow = 1f; d.style.flexBasis = 0f; }
            var ic = new VisualElement(); ic.style.minHeight = 452f; u.Add(ic); if (sekme == 0) Grafik(ic, Yenile); else if (sekme == 1) Ekran(ic, Yenile); else SesSekmesi(ic);
            Stil.Cizgi(u, 8f, 14f, 2f); var a = Stil.Sira(u); var v = Stil.Dugme(a, "Varsayılana dön", () => { if (sekme == 0) GoruntuAyari.Seviye = 2; else if (sekme == 1) EkranAyari.Varsayilan(); else SesAyari.Varsayilan(); Yenile(); }, 18f); v.style.height = 54f; v.style.minWidth = 210f;
            if (anaMenu != null) { var m = Stil.Dugme(a, "Ana menüye dön", () => { Pencere.Kapat(); anaMenu(); }, 18f, null, null, "menu"); m.style.height = 54f; m.style.minWidth = 210f; }
            var t = Stil.Dugme(a, anaMenu != null ? "OYUNA DEVAM ET" : "TAMAM", Pencere.Kapat, 23f, Stil.Kirmizi, null, "devam"); t.style.height = 54f; t.style.flexGrow = 1f;
        }

        /// <summary>Solda adı ve kısa açıklaması, sağda seçenekleri olan satır.</summary>
        static VisualElement Satir(VisualElement k, string ad, string not)
        {
            var s = Stil.Sira(k, Justify.SpaceBetween); s.style.minHeight = 72f; s.style.borderBottomWidth = 1f; s.style.borderBottomColor = new Color(0.30f, 0.21f, 0.11f, 0.25f); var y = new VisualElement(); y.style.width = 430f; y.style.flexShrink = 0f; s.Add(y); Stil.Yaz(y, ad, 20f, true); if (not != null) Stil.Yaz(y, not, 15f, false, Stil.Soluk);
            var g = Stil.Sira(s, Justify.FlexEnd); g.style.flexGrow = 1f; g.style.flexShrink = 1f; g.style.flexWrap = Wrap.Wrap; return g;
        }
        static void Secenek(VisualElement g, int secili, Action<int> sec, params string[] adlar) { for (int i = 0; i < adlar.Length; i++) { int q = i; var d = Stil.Dugme(g, adlar[i], () => sec(q), 18f, secili == i ? Stil.Kirmizi : (Color?)null); d.style.height = 44f; d.style.minWidth = 118f; } }

        static void Grafik(VisualElement k, Action yenile)
        {
            string[] uc = GoruntuAyari.Adlar;
            Secenek(Satir(k, "Genel kalite", GoruntuAyari.Seviye < 0 ? "Özel: aşağıda tek tek değiştirdin" : "Aşağıdakilerin hepsini birden ayarlar"), GoruntuAyari.Seviye, i => { GoruntuAyari.Seviye = i; yenile(); }, uc);
            Secenek(Satir(k, "Gölgeler", "Keskinliği ve uzaklığı"), GoruntuAyari.Golge, i => { GoruntuAyari.Golge = i; yenile(); }, uc);
            Secenek(Satir(k, "Arazi ayrıntısı", "Ot ve toprak kabartısı; düşükte ot çizilmez"), GoruntuAyari.Ayrinti, i => { GoruntuAyari.Ayrinti = i; yenile(); }, uc);
            Secenek(Satir(k, "Köşe gölgeleri", "Binaların ve siperlerin diplerindeki yumuşak gölge"), GoruntuAyari.OrtamGolgesi ? 1 : 0, i => { GoruntuAyari.OrtamGolgesi = i == 1; yenile(); }, "Kapalı", "Açık");
            Secenek(Satir(k, "Kenar yumuşatma", "Tırtıklı kenarları düzeltir"), GoruntuAyari.Kenar, i => { GoruntuAyari.Kenar = i; yenile(); }, "Kapalı", "Hafif", "Tam");
            Secenek(Satir(k, "Çizim çözünürlüğü", "Oyun kasıyorsa önce bunu düşür; yazılar net kalır"), GoruntuAyari.Olcek, i => { GoruntuAyari.Olcek = i; yenile(); }, "%70", "%85", "%100");
        }

        static void Ekran(VisualElement k, Action yenile)
        {
            Secenek(Satir(k, "Ekran türü", null), EkranAyari.TamEkran ? 0 : 1, i => { EkranAyari.TamEkran = i == 0; yenile(); }, "Tam ekran", "Pencere");
            var l = EkranAyari.Boyutlar; var g = Satir(k, "Ekran boyutu", "İlk sıradaki kendi ekranının boyutu"); g.style.marginTop = g.style.marginBottom = 8f; var b = EkranAyari.Boyut; for (int i = 0; i < l.Count; i++) { var q = l[i]; var d = Stil.Dugme(g, $"{q.x} × {q.y}", () => { EkranAyari.Boyut = q; yenile(); }, 17f, q == b ? Stil.Kirmizi : (Color?)null); d.style.height = 44f; d.style.width = 136f; }
            Secenek(Satir(k, "Dikey eşitleme", "Görüntü yırtılmasını önler, kareyi ekranına uydurur"), EkranAyari.DikeyEsitleme ? 1 : 0, i => { EkranAyari.DikeyEsitleme = i == 1; yenile(); }, "Kapalı", "Açık");
            var f = Satir(k, "Kare sınırı", EkranAyari.DikeyEsitleme ? "Dikey eşitleme açıkken kullanılmaz" : "Saniyedeki en çok kare; düşük sınır bilgisayarı serin tutar"); Secenek(f, Array.IndexOf(EkranAyari.Kareler, EkranAyari.Kare), i => { EkranAyari.Kare = EkranAyari.Kareler[i]; yenile(); }, "30", "60", "120", "Sınırsız"); foreach (var c in f.Children()) c.SetEnabled(!EkranAyari.DikeyEsitleme);
        }

        static void SesSekmesi(VisualElement k)
        {
            void Kaydir(string ad, string not, float d, Action<float> ver)
            {
                var g = Satir(k, ad, not); g.style.flexWrap = Wrap.NoWrap; var s = new Slider(0f, 1f) { value = d }; s.AddToClassList("ses"); s.style.flexGrow = 1f; s.style.marginTop = 8f; s.style.marginRight = 18f; g.Add(s); var y = Stil.Bas(g, "%" + Mathf.RoundToInt(d * 100f), 22f); y.style.width = 74f; y.style.unityTextAlign = TextAnchor.MiddleRight; s.RegisterValueChangedCallback(e => { ver(e.newValue); y.text = "%" + Mathf.RoundToInt(e.newValue * 100f); });
            }
            Kaydir("Genel ses", "Bütün seslerin üstünde", SesAyari.Genel, v => SesAyari.Genel = v); Kaydir("Müzik ve ortam", "Menü müziği, rüzgâr ve uzak sesler", SesAyari.Muzik, v => SesAyari.Muzik = v); Kaydir("Efektler", "Silahlar, patlamalar, motorlar, yağmur ve düğmeler", SesAyari.Efekt, v => SesAyari.Efekt = v);
        }
    }
}
