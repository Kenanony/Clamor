using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Arayüzün görünüşü: harekât masası. Haki çelik levha, eskimiş kâğıt dosya, daktilo yazısı ve mühür. Dokular Resources/Arayuz içindedir.</summary>
    public static class Stil
    {
        public static readonly Color Zemin = new Color(0.075f, 0.085f, 0.065f, 0.94f), Acik = new Color(0.17f, 0.18f, 0.14f, 0.96f), Yazi = new Color(0.94f, 0.90f, 0.80f), Soluk = new Color(0.72f, 0.69f, 0.58f),
            Kirmizi = new Color(0.66f, 0.17f, 0.12f), Sari = new Color(0.94f, 0.75f, 0.33f), Yesil = new Color(0.52f, 0.76f, 0.40f), Mavi = new Color(0.22f, 0.32f, 0.37f), Pembe = new Color(0.96f, 0.55f, 0.45f), Duz = new Color(0.30f, 0.32f, 0.24f);
        static readonly Color Murekkep = new Color(0.13f, 0.105f, 0.075f), MurekkepSoluk = new Color(0.36f, 0.29f, 0.20f), Pas = new Color(0.50f, 0.22f, 0.06f), KoyuYesil = new Color(0.13f, 0.35f, 0.14f), KoyuKirmizi = new Color(0.62f, 0.12f, 0.09f);

        // ---------------- Varlıklar ----------------

        static readonly Dictionary<string, Texture2D> dokular = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, Font> yazilar = new Dictionary<string, Font>();
        public static Texture2D Doku(string ad) { if (!dokular.TryGetValue(ad, out var t) || t == null) dokular[ad] = t = Resources.Load<Texture2D>("Arayuz/" + ad); return t; }
        public static void Harf(VisualElement e, string ad) { if (!yazilar.TryGetValue(ad, out var f) || f == null) yazilar[ad] = f = Resources.Load<Font>("Arayuz/" + ad); if (f != null) e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f)); }

        /// <summary>Dokuz parçalı arka plan: köşeler bozulmadan her boya uzar.</summary>
        public static void Yuzey(VisualElement e, string doku, int kesim, float olcek = 1f)
        {
            var s = e.style; s.backgroundImage = Doku(doku); s.unitySliceLeft = s.unitySliceRight = s.unitySliceTop = s.unitySliceBottom = kesim; s.unitySliceScale = olcek; s.backgroundColor = Color.clear; s.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
        }
        static bool Kagitta(VisualElement e) { for (; e != null; e = e.parent) { if (e.ClassListContains("kagit")) return true; if (e.ClassListContains("celik")) return false; } return false; }
        /// <summary>Açık renklerin kâğıt üstünde okunan mürekkep karşılığı.</summary>
        public static Color Koyu(Color c) => c == Yazi ? Murekkep : c == Soluk ? MurekkepSoluk : c == Sari ? Pas : c == Yesil ? KoyuYesil : c == Pembe || c == Kirmizi ? KoyuKirmizi : c;
        public static Color Ton(VisualElement e, Color c) => Kagitta(e) ? Koyu(c) : c;

        // ---------------- Yüzeyler ----------------

        static VisualElement Yap(VisualElement k, string sinif, string doku, int kesim, float olcek, float x, float y) { var e = new VisualElement(); e.AddToClassList(sinif); Yuzey(e, doku, kesim, olcek); var s = e.style; s.paddingLeft = s.paddingRight = x; s.paddingTop = s.paddingBottom = y; k?.Add(e); return e; }
        /// <summary>Perçinli çelik levha.</summary>
        public static VisualElement Kutu(VisualElement k, float ic = 10f) => Yap(k, "celik", "celik", 28, 0.8f, ic + 8f, ic + 2f);
        public static VisualElement KoyuKutu(VisualElement k, float ic = 6f) => Yap(k, "celik", "celik_koyu", 14, 0.7f, ic + 6f, ic);
        /// <summary>Sayıların durduğu gömme göz.</summary>
        public static VisualElement Yuva(VisualElement k, float ic = 4f) => Yap(k, "celik", "yuva", 10, 0.8f, ic + 6f, ic);
        /// <summary>Eskimiş dosya kâğıdı; üstündeki yazı mürekkep olur.</summary>
        public static VisualElement Kagit(VisualElement k, float ic = 16f) => Yap(k, "kagit", "kagit", 44, 0.9f, ic + 10f, ic + 8f);
        public static VisualElement Kart(VisualElement k, float ic = 6f) => Yap(k, "kagit", "kart", 26, 0.75f, ic + 6f, ic + 4f);
        public static VisualElement NotKagidi(VisualElement k, float ic = 12f) => Yap(k, "kagit", "not", 34, 0.9f, ic + 10f, ic + 7f);

        public static VisualElement Simge(VisualElement k, string ad, float boy, Color? c = null)
        {
            var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; var s = e.style; s.width = s.height = boy; s.flexShrink = 0f; s.backgroundImage = Doku("i_" + ad); s.unityBackgroundImageTintColor = c ?? Yazi; k?.Add(e); return e;
        }
        public static void SimgeDegis(VisualElement e, string ad) { var t = Doku("i_" + ad); if (e.style.backgroundImage.value.texture != t) e.style.backgroundImage = t; }
        /// <summary>Resim dosyasını oranını bozmadan basar: mühür, ataş, fotoğraf.</summary>
        public static VisualElement Resim(VisualElement k, string doku, float en, float boy, float aci = 0f, bool kapla = false)
        {
            var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; var s = e.style; if (en > 0f) s.width = en; s.height = boy; s.flexShrink = 0f; s.backgroundImage = Doku(doku); s.backgroundSize = new BackgroundSize(kapla ? BackgroundSizeType.Cover : BackgroundSizeType.Contain); s.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat); s.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); s.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); if (aci != 0f) s.rotate = new Rotate(aci); k?.Add(e); return e;
        }
        public static VisualElement Muhur(VisualElement k, string ad, float en, float boy, float aci, float sag, float ust, float opaklik = 0.85f) { var e = Resim(k, ad, en, boy, aci); e.style.position = Position.Absolute; e.style.right = sag; e.style.top = ust; e.style.opacity = opaklik; return e; }
        public static void Cizgi(VisualElement k, float ust = 3f, float alt = 6f, float kalin = 1f) { var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; e.style.height = kalin; e.style.marginTop = ust; e.style.marginBottom = alt; e.style.backgroundColor = Kagitta(k) ? new Color(0.30f, 0.21f, 0.11f, 0.55f) : new Color(1f, 0.95f, 0.8f, 0.18f); k.Add(e); }

        public static void Kose(VisualElement e, float r) { var s = e.style; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r; }
        public static void Kenar(VisualElement e, Color c, float w) { var s = e.style; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = w; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c; }
        public static void Bosluk(VisualElement e, float x, float y) { var s = e.style; s.paddingLeft = s.paddingRight = x; s.paddingTop = s.paddingBottom = y; }
        public static VisualElement Sira(VisualElement k, Justify j = Justify.FlexStart) { var e = new VisualElement(); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; e.style.justifyContent = j; e.pickingMode = PickingMode.Ignore; k?.Add(e); return e; }

        // ---------------- Yazı ----------------

        public static Label Yaz(VisualElement k, string m, float boy = 17f, bool kalin = false, Color? c = null, string harf = null)
        {
            var l = new Label(m); var s = l.style; s.fontSize = Mathf.Round(boy * (harf == null ? 1.08f : 1f)); s.unityFontStyleAndWeight = FontStyle.Normal; s.whiteSpace = WhiteSpace.Normal; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0f; l.pickingMode = PickingMode.Ignore; Harf(l, harf ?? (kalin ? "GovdeKalin" : "Govde")); k?.Add(l); s.color = Ton(l, c ?? Yazi); return l;
        }
        public static Label Bas(VisualElement k, string m, float boy, Color? c = null) { var l = Yaz(k, m, boy, false, c, "Baslik"); l.style.letterSpacing = 1f; return l; }
        public static Label Sablon(VisualElement k, string m, float boy, Color? c = null) { var l = Yaz(k, m, boy, false, c, "Sablon"); l.style.letterSpacing = 2f; return l; }
        public static Label Daktilo(VisualElement k, string m, float boy, Color? c = null) => Yaz(k, m, boy, false, c, "Daktilo");
        public static void Golge(VisualElement e, float a = 0.75f) => e.style.textShadow = new TextShadow { offset = new Vector2(0f, 1.5f), blurRadius = 1f, color = new Color(0f, 0f, 0f, a) };

        // ---------------- Düğme ----------------

        /// <summary>Üzerinde durulan, ipucu olan düğme.</summary>
        public static VisualElement Ipucu;
        public static void IpucuBagla(VisualElement b, string m)
        {
            // UI Toolkit oyunda tooltip göstermez; metni arayüz kendi kutusunda gösterir.
            b.tooltip = m; b.RegisterCallback<PointerEnterEvent>(_ => Ipucu = b); b.RegisterCallback<PointerLeaveEvent>(_ => { if (Ipucu == b) Ipucu = null; }); b.RegisterCallback<DetachFromPanelEvent>(_ => { if (Ipucu == b) Ipucu = null; });
        }

        static Color Boya(Color c, float parlak = 1f) => new Color(Mathf.Clamp01(c.r * 1.5f * parlak + 0.02f), Mathf.Clamp01(c.g * 1.5f * parlak + 0.02f), Mathf.Clamp01(c.b * 1.5f * parlak + 0.02f), 1f);
        /// <summary>Boyalı metal düğme. simge verilirse solunda durur; metin sonradan değişebilir.</summary>
        public static Button Dugme(VisualElement k, string m, Action a, float boy = 16f, Color? c = null, string ipucu = null, string simge = null)
        {
            var b = new Button(a) { text = m, focusable = false }; b.AddToClassList("dugme"); b.AddToClassList("celik"); var s = b.style; Color z = c ?? Duz; Yuzey(b, "dugme", 14, 0.6f); bool buyuk = boy >= 20f;
            s.fontSize = Mathf.Round(boy * (buyuk ? 0.95f : 1.05f)); s.color = Yazi; Harf(b, buyuk ? "Baslik" : "GovdeKalin"); s.unityFontStyleAndWeight = FontStyle.Normal; if (buyuk) s.letterSpacing = 1f; Golge(b); Kenar(b, Color.clear, 0f); s.paddingLeft = s.paddingRight = 11f; s.paddingTop = s.paddingBottom = 4f; s.marginLeft = s.marginRight = 2f; s.marginTop = s.marginBottom = 2f; s.minHeight = 30f; s.unityTextAlign = TextAnchor.MiddleCenter;
            b.userData = z; s.unityBackgroundImageTintColor = Boya(z);
            if (simge != null)
            {
                // Düğmenin kendi simge alanı: metin ölçüsü bozulmaz, ikisi birlikte ortalanır.
                float y = Mathf.Round(boy * 1.25f); b.iconImage = Background.FromTexture2D(Doku("i_" + simge)); var i = b.Q<Image>(); if (i != null) { i.tintColor = Yazi; i.scaleMode = ScaleMode.ScaleToFit; i.style.width = i.style.height = y; i.style.flexShrink = 0f; i.style.marginLeft = i.style.marginRight = i.style.marginTop = i.style.marginBottom = 0f; if (m != "") i.style.marginRight = 9f; } s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.justifyContent = Justify.Center;
            }
            if (ipucu != null) IpucuBagla(b, ipucu);
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) b.style.unityBackgroundImageTintColor = Boya((Color)b.userData, 1.28f); });
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.unityBackgroundImageTintColor = Boya((Color)b.userData));
            k?.Add(b); return b;
        }
        public static void DugmeSimge(Button b, string ad) { var t = Doku("i_" + ad); if (b.iconImage.texture == t) return; b.iconImage = Background.FromTexture2D(t); }
        public static void Renk(Button b, Color c) { if ((Color)b.userData == c) return; b.userData = c; b.style.unityBackgroundImageTintColor = Boya(c); }
        public static void Goster(VisualElement e, bool v) { var d = v ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }
        /// <summary>Panel açılırken yandan süzülür.</summary>
        public static void Ac(VisualElement e, float x, float y) { e.AddToClassList("acilir"); Goster(e, true); e.style.opacity = 0f; e.style.translate = new Translate(x, y); e.schedule.Execute(() => { e.style.opacity = 1f; e.style.translate = new Translate(0f, 0f); }).StartingIn(20); }

        public static VisualElement Cubuk(VisualElement k, float yukseklik, out VisualElement dolgu)
        {
            bool kg = Kagitta(k); var z = new VisualElement(); z.style.height = yukseklik; z.style.backgroundColor = kg ? new Color(0.26f, 0.19f, 0.10f, 0.32f) : new Color(0f, 0f, 0f, 0.65f); z.style.marginTop = 3f; z.style.marginBottom = 3f; Kenar(z, kg ? new Color(0.24f, 0.17f, 0.09f, 0.65f) : new Color(0f, 0f, 0f, 0.8f), 1f); z.pickingMode = PickingMode.Ignore;
            dolgu = new VisualElement(); dolgu.style.height = Length.Percent(100f); dolgu.pickingMode = PickingMode.Ignore; z.Add(dolgu); k.Add(z); return z;
        }
    }
}
