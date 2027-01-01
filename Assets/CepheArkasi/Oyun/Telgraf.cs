using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Rastgele olayların telgrafı: üst ortada bir süre durur, seçimli olanda iki düğme ve kalan süre çubuğu vardır.</summary>
    public sealed partial class OyunArayuzu
    {
        static readonly Dictionary<OlayTuru, string> OlaySimgesi = new Dictionary<OlayTuru, string> { [OlayTuru.KopruBaskini] = "bomba", [OlayTuru.YanlisIstihbarat] = "rapor", [OlayTuru.AniFirtina] = "firtina", [OlayTuru.TrenArizasi] = "tren", [OlayTuru.Sabotaj] = "ray", [OlayTuru.KomurDamari] = "maden", [OlayTuru.Gonulluler] = "asker", [OlayTuru.TelsizCozuldu] = "telsiz", [OlayTuru.KonvoyVuruldu] = "tasi", [OlayTuru.FabrikaYangini] = "yangin", [OlayTuru.MuhimmatSandigi] = "depo", [OlayTuru.YaraliTreni] = "yarali" };
        VisualElement ustOrta, telgraf, telgrafSure; OlayBilgi telgrafOlay; float telgrafSonu; const float TelgrafSaniye = 9f;
        public OlayBilgi AcikTelgraf => telgraf != null ? telgrafOlay : null;

        void TelgrafKur() => kok.schedule.Execute(TelgrafYenile).Every(100);

        void TelgrafYenile()
        {
            if (Pencere.Acik) { telgrafSonu += 0.1f; return; }
            if (telgraf != null)
            {
                bool bekliyor = telgrafOlay.Secimli && M.BekleyenSecim == telgrafOlay; if (bekliyor) telgrafSure.style.width = Length.Percent(Mathf.Clamp01(M.SecimKalanSaat / M.Ayar.OlaySecimSaat) * 100f);
                if (Bitti || (telgrafOlay.Secimli ? !bekliyor : Time.unscaledTime > telgrafSonu)) TelgrafKapat(); return;
            }
            if (Bitti) { o.Telgraflar.Clear(); return; } if (o.Telgraflar.Count == 0 || brifingAcik) return; var b = telgrafOlay = o.Telgraflar.Dequeue(); if (b.Secimli && M.BekleyenSecim != b) return;
            telgrafSonu = Time.unscaledTime + TelgrafSaniye; o.Ses?.Cal(b.Iyi ? "uretildi" : "siren", b.Iyi ? 0.7f : 0.35f);
            telgraf = Stil.Kagit(ustOrta, 10f); telgraf.pickingMode = b.Secimli ? PickingMode.Position : PickingMode.Ignore; telgraf.style.width = 640f; telgraf.style.marginTop = 4f; var s = Stil.Sira(telgraf); s.style.alignItems = Align.FlexStart;
            var d = new VisualElement(); d.pickingMode = PickingMode.Ignore; var ds = d.style; ds.width = ds.height = 72f; ds.flexShrink = 0f; ds.marginRight = 18f; ds.marginTop = 4f; ds.alignItems = Align.Center; ds.justifyContent = Justify.Center; Stil.Kose(d, 36f); ds.backgroundColor = b.Iyi ? new Color(0.20f, 0.33f, 0.17f) : new Color(0.46f, 0.13f, 0.09f); Stil.Kenar(d, new Color(0.25f, 0.18f, 0.10f, 0.7f), 3f); s.Add(d); Stil.Simge(d, OlaySimgesi[b.Tur], 42f, Stil.Yazi);
            var y = new VisualElement(); y.pickingMode = PickingMode.Ignore; y.style.flexGrow = 1f; y.style.flexShrink = 1f; s.Add(y); Stil.Daktilo(y, $"TELGRAF · savaş saati {b.Saat:0.0}", 14f, Stil.Soluk); Stil.Bas(y, b.Baslik, 27f, b.Iyi ? Stil.Yesil : Stil.Kirmizi); Stil.Daktilo(y, b.Metin, 17f);
            if (b.Secimli)
            {
                var a = Stil.Sira(y); a.style.marginTop = 10f; var e = Stil.Dugme(a, "Yol ver", () => { M.OlaySec(true); Tik(); }, 20f, Stil.Kirmizi, null, "tren"); var h = Stil.Dugme(a, "Beklesin", () => { M.OlaySec(false); Tik(); }, 20f); foreach (var q in new[] { e, h }) { q.style.height = 46f; q.style.flexGrow = 1f; q.style.flexBasis = 0f; }
                Stil.Cubuk(y, 7f, out telgrafSure); telgrafSure.style.backgroundColor = Stil.Kirmizi; Stil.Yaz(y, "Cevap vermezsen tren bekletilir.", 14f, false, Stil.Soluk);
            }
            Stil.Ac(telgraf, 0f, -30f);
        }

        void TelgrafKapat() { var t = telgraf; telgraf = null; if (t == null) return; t.style.opacity = 0f; t.style.translate = new Translate(0f, -30f); t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(220); }
    }
}
