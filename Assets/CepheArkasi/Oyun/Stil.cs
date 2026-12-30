using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Arayüzün renkleri ve küçük kurucuları.</summary>
    public static class Stil
    {
        public static readonly Color Zemin = new Color(0.075f, 0.085f, 0.065f, 0.90f), Acik = new Color(0.17f, 0.18f, 0.14f, 0.96f), Yazi = new Color(0.95f, 0.92f, 0.84f), Soluk = new Color(0.70f, 0.67f, 0.58f),
            Kirmizi = new Color(0.70f, 0.20f, 0.15f), Sari = new Color(0.93f, 0.74f, 0.30f), Yesil = new Color(0.45f, 0.72f, 0.36f), Mavi = new Color(0.24f, 0.40f, 0.62f);

        public static VisualElement Kutu(VisualElement k, float ic = 10f)
        {
            var e = new VisualElement(); var s = e.style; s.backgroundColor = Zemin; Kose(e, 6f); s.paddingLeft = s.paddingRight = ic + 2f; s.paddingTop = s.paddingBottom = ic; k?.Add(e); return e;
        }
        public static void Kose(VisualElement e, float r) { var s = e.style; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r; }
        public static void Kenar(VisualElement e, Color c, float w) { var s = e.style; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = w; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c; }
        public static VisualElement Sira(VisualElement k, Justify j = Justify.FlexStart) { var e = new VisualElement(); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; e.style.justifyContent = j; e.pickingMode = PickingMode.Ignore; k?.Add(e); return e; }

        public static Label Yaz(VisualElement k, string m, float boy = 17f, bool kalin = false, Color? c = null)
        {
            var l = new Label(m); var s = l.style; s.fontSize = boy; s.color = c ?? Yazi; s.unityFontStyleAndWeight = kalin ? FontStyle.Bold : FontStyle.Normal; s.whiteSpace = WhiteSpace.Normal; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0f; l.pickingMode = PickingMode.Ignore; k?.Add(l); return l;
        }

        /// <summary>Üzerinde durulan, ipucu olan düğme.</summary>
        public static Button Ipucu;

        public static Button Dugme(VisualElement k, string m, Action a, float boy = 16f, Color? c = null, string ipucu = null)
        {
            var b = new Button(a) { text = m, focusable = false, tooltip = ipucu }; var s = b.style; Color z = c ?? new Color(0.27f, 0.28f, 0.21f, 1f);
            s.fontSize = boy; s.color = Yazi; s.backgroundColor = z; Kenar(b, new Color(1f, 1f, 1f, 0.10f), 1f); Kose(b, 4f); s.paddingLeft = s.paddingRight = 9f; s.paddingTop = s.paddingBottom = 4f; s.marginLeft = s.marginRight = 2f; s.marginTop = s.marginBottom = 2f; s.minHeight = 28f;
            b.userData = z;
            // UI Toolkit oyunda tooltip göstermez; metni arayüz kendi kutusunda gösterir.
            if (ipucu != null) { b.RegisterCallback<PointerEnterEvent>(_ => Ipucu = b); b.RegisterCallback<PointerLeaveEvent>(_ => { if (Ipucu == b) Ipucu = null; }); b.RegisterCallback<DetachFromPanelEvent>(_ => { if (Ipucu == b) Ipucu = null; }); }
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) b.style.backgroundColor = Color.Lerp((Color)b.userData, Color.white, 0.16f); });
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = (Color)b.userData);
            k?.Add(b); return b;
        }
        public static void Renk(Button b, Color c) { if ((Color)b.userData == c) return; b.userData = c; b.style.backgroundColor = c; }
        public static void Goster(VisualElement e, bool v) { var d = v ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }

        public static VisualElement Cubuk(VisualElement k, float yukseklik, out VisualElement dolgu)
        {
            var z = new VisualElement(); z.style.height = yukseklik; z.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f); z.style.marginTop = 3f; z.style.marginBottom = 3f; Kose(z, 2f); z.pickingMode = PickingMode.Ignore;
            dolgu = new VisualElement(); dolgu.style.height = Length.Percent(100f); dolgu.pickingMode = PickingMode.Ignore; Kose(dolgu, 2f); z.Add(dolgu); k.Add(z); return z;
        }
    }
}
