using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Bölüm ve zorluk seçimi.</summary>
    public sealed class AnaMenu : MonoBehaviour
    {
        public Varliklar varliklar; public Texture2D[] resimler;
        VisualElement kok;

        void Start() { kok = GetComponent<UIDocument>().rootVisualElement; Kur(); }

        void Kur()
        {
            kok.Clear(); kok.style.flexGrow = 1f; kok.style.backgroundColor = new Color(0.07f, 0.08f, 0.06f); kok.style.paddingLeft = kok.style.paddingRight = 70f; kok.style.paddingTop = 46f;
            Stil.Yaz(kok, "CLAMOR", 104f, true); Stil.Yaz(kok, "Cepheyi asker tutar, demiryolu ayakta tutar.", 24f, false, Stil.Soluk).style.marginBottom = 26f;
            var s = Stil.Sira(kok, Justify.SpaceBetween); s.style.alignItems = Align.Stretch;
            for (int i = 0; i < 4; i++)
            {
                int q = i; bool acik = i <= Oturum.AcikBolum; var u = Stil.Kutu(s, 0f); u.style.paddingLeft = u.style.paddingRight = 0f; u.style.width = Length.Percent(24.2f); u.style.backgroundColor = Stil.Acik; u.style.overflow = Overflow.Hidden;
                var r = new VisualElement(); r.style.height = 390f; if (resimler != null && i < resimler.Length && resimler[i] != null) { r.style.backgroundImage = resimler[i]; r.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); r.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); r.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); } if (!acik) r.style.opacity = 0.35f; u.Add(r);
                var a = new VisualElement(); a.style.paddingLeft = a.style.paddingRight = 18f; a.style.paddingTop = 14f; a.style.paddingBottom = 18f; a.style.flexGrow = 1f; u.Add(a);
                Stil.Yaz(a, $"Bölüm {i + 1}", 16f, true, Stil.Sari); Stil.Yaz(a, Oturum.Baslik[i], 30f, true); Stil.Yaz(a, Oturum.Tarih[i], 16f, false, Stil.Soluk).style.marginBottom = 10f;
                int b = Oturum.Bitti(i); Stil.Yaz(a, b > 0 ? "Kazanıldı: " + (Zorluk)(b - 1) : acik ? "Henüz kazanılmadı" : "Önce bir önceki bölümü kazan", 16f, false, b > 0 ? Stil.Yesil : Stil.Soluk);
                var bos = new VisualElement(); bos.style.flexGrow = 1f; bos.style.minHeight = 16f; a.Add(bos);
                var d = Stil.Dugme(a, acik ? "Oyna" : "Kilitli", () => Sahne.Ac(Ayar.Haritalar[q]), 22f, acik ? Stil.Kirmizi : new Color(0.2f, 0.2f, 0.18f)); d.SetEnabled(acik); d.style.height = 48f;
            }
            var z = Stil.Sira(kok); z.style.marginTop = 30f; Stil.Yaz(z, "Zorluk:  ", 20f, true);
            foreach (Zorluk w in new[] { Zorluk.Kolay, Zorluk.Normal, Zorluk.Zor }) { var q = w; Stil.Dugme(z, w.ToString(), () => { Oturum.Zorluk = q; Kur(); }, 20f, Oturum.Zorluk == w ? Stil.Kirmizi : (Color?)null); }
            Stil.Yaz(z, "Grafik:", 20f, true).style.marginLeft = 34f;
            for (int i = 0; i < 3; i++) { int q = i; Stil.Dugme(z, GoruntuAyari.Adlar[i], () => { GoruntuAyari.Seviye = q; Kur(); }, 20f, GoruntuAyari.Seviye == i ? Stil.Kirmizi : (Color?)null); }
            Stil.Yaz(z, "Öğretici:", 20f, true).style.marginLeft = 34f; Stil.Dugme(z, Oturum.OgreticiAcik ? "Açık" : "Kapalı", () => { Oturum.OgreticiAcik = !Oturum.OgreticiAcik; Kur(); }, 20f, Oturum.OgreticiAcik ? Stil.Kirmizi : (Color?)null, "Adım adım anlatım. Oyun içinden de kapatılabilir.");
            var bosluk = new VisualElement(); bosluk.style.flexGrow = 1f; z.Add(bosluk);
            Stil.Yaz(z, "Ses  ", 18f); var ses = new Slider(0f, 1f) { value = PlayerPrefs.GetFloat("clamor_ses", 0.8f) }; ses.style.width = 200f; ses.RegisterValueChangedCallback(e => { AudioListener.volume = e.newValue; PlayerPrefs.SetFloat("clamor_ses", e.newValue); }); z.Add(ses);
            Stil.Dugme(z, "Çıkış", Application.Quit, 20f).style.marginLeft = 30f;
        }
    }
}
