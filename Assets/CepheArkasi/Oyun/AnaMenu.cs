using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Bölüm ve zorluk seçimi: harita serili masada dört harekât dosyası.</summary>
    public sealed class AnaMenu : MonoBehaviour
    {
        public Varliklar varliklar; public Texture2D[] resimler;
        VisualElement kok;

        void Start() { kok = GetComponent<UIDocument>().rootVisualElement; Kur(); }

        void Kur()
        {
            kok.Clear(); kok.style.flexGrow = 1f; kok.style.backgroundColor = new Color(0.10f, 0.08f, 0.05f);
            var masa = Stil.Resim(kok, "masa", 0f, 0f, 0f, true); var ms = masa.style; ms.position = Position.Absolute; ms.left = ms.right = ms.top = ms.bottom = 0f; ms.height = StyleKeyword.Auto;
            var ic = new VisualElement(); ic.AddToClassList("kagit"); ic.style.flexGrow = 1f; ic.style.paddingLeft = ic.style.paddingRight = 64f; ic.style.paddingTop = 26f; kok.Add(ic);
            var bas = Stil.Sira(ic, Justify.SpaceBetween); bas.style.alignItems = Align.FlexEnd; bas.style.marginBottom = 14f; var bl = new VisualElement(); bas.Add(bl); var ad = Stil.Sablon(bl, "CLAMOR", 132f); ad.style.letterSpacing = 10f; ad.style.marginBottom = -16f; ad.style.marginTop = -8f; Stil.Daktilo(bl, "Cepheyi asker tutar, demiryolu ayakta tutar.", 24f);
            var sg = new VisualElement(); sg.style.alignItems = Align.FlexEnd; sg.style.marginBottom = 6f; bas.Add(sg); Stil.Resim(sg, "d_gizli", 200f, 96f, -7f).style.marginBottom = 12f; Stil.Daktilo(sg, "HAREKÂT DOSYALARI 1940 – 1944", 20f);

            var s = Stil.Sira(ic, Justify.SpaceBetween); s.style.alignItems = Align.Stretch; float[] egim = { -1.1f, 0.7f, -0.5f, 1f };
            for (int i = 0; i < 4; i++)
            {
                int q = i; bool acik = i <= Oturum.AcikBolum; int b = Oturum.Bitti(i); var u = new VisualElement(); u.AddToClassList("kagit"); Stil.Yuzey(u, "klasor", 46, 0.9f); Stil.Bosluk(u, 28f, 24f); u.style.width = Length.Percent(24.4f); u.style.rotate = new Rotate(egim[i]); s.Add(u);
                var foto = Stil.Resim(u, "foto_" + Ayar.Haritalar[i], 0f, 340f, 0f, true); Stil.Kenar(foto, new Color(0.93f, 0.89f, 0.78f), 9f); if (!acik) foto.style.unityBackgroundImageTintColor = new Color(0.62f, 0.57f, 0.48f);
                var at = Stil.Resim(u, "atas", 52f, 110f, 4f); at.style.position = Position.Absolute; at.style.left = 46f; at.style.top = -10f;
                if (b > 0) Stil.Muhur(u, "d_kazanildi", 178f, 62f, -9f, 28f, 390f, 0.95f); else if (!acik) Stil.Muhur(u, "d_kilitli", 160f, 62f, -9f, 30f, 388f, 0.9f);
                Stil.Daktilo(u, $"DOSYA No. {i + 1}", 17f, Stil.Sari).style.marginTop = 16f; Stil.Bas(u, Oturum.Baslik[i], 38f).style.marginTop = -3f; Stil.Cizgi(u, 2f, 7f, 2f); Stil.Daktilo(u, Oturum.Tarih[i], 17f);
                Stil.Yaz(u, b > 0 ? "En son: " + (Zorluk)(b - 1) + " zorlukta kazanıldı" : acik ? "Henüz kazanılmadı" : "Önce bir önceki bölümü kazan", 16f, false, b > 0 ? Stil.Yesil : Stil.Soluk).style.marginTop = 6f;
                var bos = new VisualElement(); bos.style.flexGrow = 1f; bos.style.minHeight = 16f; u.Add(bos);
                var d = Stil.Dugme(u, acik ? "OYNA" : "KİLİTLİ", () => Sahne.Ac(Ayar.Haritalar[q]), 24f, acik ? Stil.Kirmizi : Stil.Duz, null, acik ? "devam" : "kilit"); d.SetEnabled(acik); d.style.height = 56f;
            }

            var z = Stil.Kutu(kok, 8f); z.style.flexDirection = FlexDirection.Row; z.style.alignItems = Align.Center; z.style.marginLeft = z.style.marginRight = 64f; z.style.marginBottom = 26f; Stil.Bosluk(z, 26f, 12f);
            void Bolme(string m, string simge) { var i = Stil.Simge(z, simge, 24f, Stil.Sari); i.style.marginLeft = 26f; i.style.marginRight = 8f; Stil.Bas(z, m, 18f, Stil.Soluk).style.marginRight = 8f; }
            Bolme("ZORLUK", "yildiz"); z[0].style.marginLeft = 0f;
            foreach (Zorluk w in new[] { Zorluk.Kolay, Zorluk.Normal, Zorluk.Zor }) { var q = w; Stil.Dugme(z, w.ToString(), () => { Oturum.Zorluk = q; Kur(); }, 18f, Oturum.Zorluk == w ? Stil.Kirmizi : (Color?)null).style.height = 42f; }
            Bolme("GRAFİK", "grafik"); for (int i = 0; i < 3; i++) { int q = i; Stil.Dugme(z, GoruntuAyari.Adlar[i], () => { GoruntuAyari.Seviye = q; Kur(); }, 18f, GoruntuAyari.Seviye == i ? Stil.Kirmizi : (Color?)null).style.height = 42f; }
            Bolme("ÖĞRETİCİ", "ogretici"); Stil.Dugme(z, Oturum.OgreticiAcik ? "Açık" : "Kapalı", () => { Oturum.OgreticiAcik = !Oturum.OgreticiAcik; Kur(); }, 18f, Oturum.OgreticiAcik ? Stil.Kirmizi : (Color?)null).style.height = 42f;
            Bolme("SES", "ses"); var ses = new Slider(0f, 1f) { value = PlayerPrefs.GetFloat("clamor_ses", 0.8f) }; ses.AddToClassList("ses"); ses.style.width = 190f; ses.style.marginTop = 10f; ses.RegisterValueChangedCallback(e => { AudioListener.volume = e.newValue; PlayerPrefs.SetFloat("clamor_ses", e.newValue); }); z.Add(ses);
            var bosluk = new VisualElement(); bosluk.style.flexGrow = 1f; z.Add(bosluk); Stil.Dugme(z, "ÇIKIŞ", Application.Quit, 20f, null, null, "menu").style.height = 46f;
        }
    }
}
