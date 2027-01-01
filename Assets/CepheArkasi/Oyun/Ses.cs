using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Kısa sesler, ortam sesi ve müzik. Ses dosyası yoksa sessizce geçer.</summary>
    public sealed class Ses : MonoBehaviour
    {
        Varliklar v; AudioSource tek, ortam, yagmur; readonly AudioSource[] yerler = new AudioSource[20]; int sira;

        void Start()
        {
            var o = GetComponent<OyunYoneticisi>(); v = o != null ? o.varliklar : GetComponent<AnaMenu>().varliklar;
            tek = gameObject.AddComponent<AudioSource>(); tek.playOnAwake = false;
            ortam = Dongu(o != null ? "ortam" : "menu", 0.35f * SesAyari.Muzik); yagmur = Dongu("yagmur", 0f);
            for (int i = 0; i < yerler.Length; i++) { yerler[i] = gameObject.AddComponent<AudioSource>(); yerler[i].playOnAwake = false; }
            SesAyari.Uygula();
        }

        void Update() { if (ortam != null) ortam.volume = 0.35f * SesAyari.Muzik; }

        public AudioSource Dongu(string ad) => v == null || v.Ses(ad) == null ? null : Dongu(ad, 0f);
        /// <summary>Hareketli bir şeyin sürekli sesi; kamera yaklaşınca yükselir.</summary>
        public void DonguYeri(AudioSource s, Vector3 p, float g)
        {
            var k = Camera.main; if (s == null || k == null) return; Vector3 e = k.WorldToViewportPoint(p); float uz = Vector3.Distance(k.transform.position, p); g *= SesAyari.Efekt; if (e.x < -0.3f || e.x > 1.3f) g *= 0.3f;
            s.panStereo = Mathf.Clamp((e.x - 0.5f) * 1.2f, -0.7f, 0.7f); s.volume = Mathf.MoveTowards(s.volume, g * Mathf.Clamp(130f / Mathf.Max(100f, uz), 0f, 1f) * Mathf.InverseLerp(900f, 350f, uz), Time.unscaledDeltaTime * 0.8f);
        }

        /// <summary>Aynı sesin kayıtlı çeşitlerinden birini seçer: tufek_1, tufek_2 ...</summary>
        AudioClip Sec(string ad)
        {
            if (!cesit.TryGetValue(ad, out var l)) { l = new System.Collections.Generic.List<AudioClip>(); foreach (var s in v.sesler) if (s != null && (s.name == ad || s.name.StartsWith(ad + "_") && s.name.Length == ad.Length + 2 && char.IsDigit(s.name[s.name.Length - 1]))) l.Add(s); cesit[ad] = l; }
            return l.Count == 0 ? null : l[Random.Range(0, l.Count)];
        }
        readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<AudioClip>> cesit = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<AudioClip>>();

        AudioSource Dongu(string ad, float g) { var s = gameObject.AddComponent<AudioSource>(); s.clip = v.Ses(ad); s.loop = true; s.volume = g; if (s.clip != null) s.Play(); return s; }
        public void Cal(string ad, float g = 0.7f) { var c = v != null ? Sec(ad) : null; if (c != null && tek != null) tek.PlayOneShot(c, g * SesAyari.Efekt); }

        /// <summary>Haritadaki bir yerde ses: kameraya uzaklığa göre kısılır, ekrandaki yerine göre sağa sola kayar.</summary>
        public void Yerde(string ad, Vector3 p, float g)
        {
            var c = v != null ? Sec(ad) : null; var k = Camera.main; if (c == null || k == null || yerler[0] == null) return;
            var s = yerler[sira = (sira + 1) % yerler.Length]; Vector3 e = k.WorldToViewportPoint(p);
            s.panStereo = Mathf.Clamp((e.x - 0.5f) * 1.4f, -0.8f, 0.8f); s.pitch = Random.Range(0.92f, 1.08f); s.clip = c; s.volume = SesAyari.Efekt * g * Mathf.Clamp(260f / Mathf.Max(120f, e.z), 0.15f, 1f); s.Play();
        }

        public void Yagmur(bool var) { if (yagmur != null) yagmur.volume = Mathf.MoveTowards(yagmur.volume, var ? 0.5f * SesAyari.Efekt : 0f, Time.deltaTime * 0.2f); }
    }
}
