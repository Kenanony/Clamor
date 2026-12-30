using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CepheArkasi.Oyun
{
    /// <summary>HDRI gök, ortam ışığı, atmosferik saçılma, bulut gölgesi, rüzgâr ve ıslaklık. Havaya göre dört durum arasında yumuşak geçer.</summary>
    public sealed class GrafikYoneticisi : MonoBehaviour
    {
        // Sıra HavaDurumu ile aynıdır: açık, yağmur, sis, fırtına.
        struct Durum { public float gunes, golge, rayleigh, mie, tavan, ruzgar, islak, gok, bulut, poz, doy; public Color renk, pus; }
        static readonly Durum[] D =
        {
            new Durum { gunes = 1f, golge = 0.94f, rayleigh = 0.000075f, mie = 0.00030f, tavan = 95f, ruzgar = 0.55f, islak = 0f, gok = 1.25f, bulut = 1f, poz = 0f, doy = 0f, renk = Color.white, pus = new Color(0.62f, 0.70f, 0.80f) },
            new Durum { gunes = 0.34f, golge = 0.45f, rayleigh = 0.00008f, mie = 0.0010f, tavan = 130f, ruzgar = 0.9f, islak = 0.9f, gok = 1.2f, bulut = 0f, poz = 0.12f, doy = -8f, renk = new Color(0.82f, 0.90f, 1f), pus = new Color(0.50f, 0.55f, 0.60f) },
            new Durum { gunes = 0.40f, golge = 0.30f, rayleigh = 0.00008f, mie = 0.0029f, tavan = 62f, ruzgar = 0.15f, islak = 0.35f, gok = 0.95f, bulut = 0f, poz = 0f, doy = -14f, renk = new Color(0.95f, 0.97f, 1f), pus = new Color(0.72f, 0.75f, 0.77f) },
            new Durum { gunes = 0.17f, golge = 0.30f, rayleigh = 0.00008f, mie = 0.0011f, tavan = 130f, ruzgar = 1.7f, islak = 1f, gok = 2.1f, bulut = 0f, poz = 0.42f, doy = -16f, renk = new Color(0.72f, 0.84f, 1f), pus = new Color(0.27f, 0.31f, 0.36f) }
        };
        static readonly int Rz = Shader.PropertyToID("_CepheRuzgar"), Is = Shader.PropertyToID("_CepheIslak"), AG = Shader.PropertyToID("_AtmGunes"), AR = Shader.PropertyToID("_AtmRenk"), AK = Shader.PropertyToID("_AtmGok"), AA = Shader.PropertyToID("_AtmAyar"), GA = Shader.PropertyToID("_GokAci");

        /// <summary>Resim çekiminde havayı elle seçmek için.</summary>
        public HavaDurumu? Zorla;
        public float Simsek;
        public float Ruzgar => s.ruzgar; public float Islak => s.islak;

        OyunYoneticisi o; Material gok; SphericalHarmonicsL2[] sh; Durum s; int a, b; float gecis = 1f, ilk, zaman, aci, kayma; Color ilkRenk; UniversalAdditionalLightData ek; ColorAdjustments renk;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); ilk = o.gunes.intensity; ilkRenk = o.gunes.color; s = D[0]; var v = o.varliklar;
            Vector3 g = -o.gunes.transform.forward; aci = Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg; kayma = v.gokKayma; gok = new Material(v.gok); RenderSettings.skybox = gok; RenderSettings.fog = false;
            sh = new SphericalHarmonicsL2[4]; var q = Quaternion.Euler(0f, aci, 0f);
            for (int i = 0; i < 4; i++) { sh[i].Clear(); int n = v.gokYon.Length; for (int j = 0; j < n; j++) sh[i].AddDirectionalLight(q * v.gokYon[j], v.gokRenk[i * n + j], 4f / n); }
            RenderSettings.ambientMode = AmbientMode.Custom; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            ek = o.gunes.GetUniversalAdditionalLightData(); o.gunes.cookie = v.bulutGolge; ek.lightCookieSize = new Vector2(820f, 820f);
            var vol = FindAnyObjectByType<Volume>(); if (vol != null) vol.profile.TryGet(out renk);
            HdriSec(0); Uygula(1f);
        }

        void OnDestroy() { if (gok != null) Destroy(gok); Shader.SetGlobalVector(AA, Vector4.zero); }

        void HdriSec(int h) { gok.SetTexture("_A", o.varliklar.gokler[a]); gok.SetTexture("_B", o.varliklar.gokler[h]); b = h; RenderSettings.customReflectionTexture = o.varliklar.gokler[h]; }

        float ilkPoz = float.NaN, ilkDoy;
        void Uygula(float t)
        {
            var h = D[b]; float L(float x, float y) => Mathf.Lerp(x, y, t);
            s = new Durum { gunes = L(s.gunes, h.gunes), golge = L(s.golge, h.golge), rayleigh = L(s.rayleigh, h.rayleigh), mie = L(s.mie, h.mie), tavan = L(s.tavan, h.tavan), ruzgar = L(s.ruzgar, h.ruzgar), islak = L(s.islak, h.islak), gok = L(s.gok, h.gok), bulut = L(s.bulut, h.bulut), poz = L(s.poz, h.poz), doy = L(s.doy, h.doy), renk = Color.Lerp(s.renk, h.renk, t), pus = Color.Lerp(s.pus, h.pus, t) };
            o.gunes.intensity = ilk * s.gunes + Simsek * 3.5f; o.gunes.color = ilkRenk * s.renk; o.gunes.shadowStrength = s.golge;
            float e = Mathf.SmoothStep(0f, 1f, gecis); gok.SetFloat("_Gecis", e); gok.SetFloat("_Aci", aci - kayma); gok.SetFloat("_Isik", s.gok * (1f + Simsek)); Shader.SetGlobalFloat(GA, (aci - kayma) * Mathf.Deg2Rad);
            RenderSettings.ambientProbe = (sh[a] * (1f - e) + sh[b] * e) * (s.gok * (1f + Simsek * 1.5f)); RenderSettings.reflectionIntensity = 1f;
            Vector3 g = -o.gunes.transform.forward; Color r = (ilkRenk * s.renk).linear * (ilk * s.gunes + Simsek * 2f);
            Shader.SetGlobalVector(AG, g); Shader.SetGlobalVector(AR, r); Shader.SetGlobalVector(AK, s.pus.linear * (1.25f + Simsek)); Shader.SetGlobalVector(AA, new Vector4(s.rayleigh, s.mie, s.tavan, 1f));
            Shader.SetGlobalVector(Rz, new Vector4(0.86f, 0.51f, s.ruzgar, zaman)); Shader.SetGlobalFloat(Is, s.islak);
            ek.lightCookieOffset = new Vector2(zaman * 7f, zaman * 4f); if (o.gunes.cookie != null != s.bulut > 0.5f) o.gunes.cookie = s.bulut > 0.5f ? o.varliklar.bulutGolge : null;
            if (renk != null) { if (float.IsNaN(ilkPoz)) { ilkPoz = renk.postExposure.value; ilkDoy = renk.saturation.value; } renk.postExposure.value = ilkPoz + s.poz; renk.saturation.value = ilkDoy + s.doy; }
        }

        void LateUpdate()
        {
            zaman += Time.deltaTime * (0.75f + 0.5f * s.ruzgar); int h = (int)(Zorla ?? o.Mac.Hava);
            if (h != b && gecis >= 1f) { a = b; HdriSec(h); gecis = 0f; }
            gecis = Mathf.MoveTowards(gecis, 1f, Time.deltaTime / 6f); Uygula(1f - Mathf.Exp(-Time.deltaTime * 0.8f));
        }

        /// <summary>Geçişi beklemeden seçilen havaya geçer.</summary>
        public void Hemen(HavaDurumu h) { Zorla = h; a = (int)h; HdriSec((int)h); gecis = 1f; Uygula(1f); }
    }
}
