using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Yağmur, şimşek ve gök gürültüsü. Işık ve gökyüzü GrafikYoneticisi'ndedir.</summary>
    public sealed class HavaGorunumu : MonoBehaviour
    {
        OyunYoneticisi o; GrafikYoneticisi g; ParticleSystem yagmur, serpinti; float simsek;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); g = GetComponent<GrafikYoneticisi>();
            yagmur = Kur("Yağmur", 1.1f, 0.12f, 7000, 4800f, new Vector3(260f, 1f, 180f), new Color(0.75f, 0.82f, 0.9f, 0.42f)); var h = yagmur.velocityOverLifetime; h.enabled = true; h.space = ParticleSystemSimulationSpace.World; h.x = 16f; h.y = -95f; h.z = 0f;
            var r = yagmur.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1f;
            // Yere düşen damlanın serpintisi.
            serpinti = Kur("Serpinti", 0.16f, 0.2f, 1600, 0f, Vector3.one, new Color(0.7f, 0.76f, 0.82f, 0.28f));
        }

        ParticleSystem Kur(string ad, float omur, float boy, int en, float hiz, Vector3 kutu, Color c)
        {
            var p = new GameObject(ad).AddComponent<ParticleSystem>(); p.transform.SetParent(transform); p.Stop(); var m = p.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0f; m.startLifetime = omur; m.startSize = boy; m.maxParticles = en; m.startColor = c;
            var e = p.emission; e.rateOverTime = hiz; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = kutu; p.GetComponent<ParticleSystemRenderer>().sharedMaterial = o.varliklar.sade; return p;
        }

        void Update()
        {
            var h = g.Zorla ?? o.Mac.Hava; bool islak = h == HavaDurumu.Yagmur || h == HavaDurumu.Firtina;
            if (h == HavaDurumu.Firtina && Random.value < 0.12f * Time.deltaTime) { simsek = 1f; o.Ses?.Cal("gok"); }
            simsek = Mathf.Max(0f, simsek - Time.deltaTime * 3.5f); g.Simsek = simsek * (0.6f + 0.4f * Mathf.Sin(Time.time * 70f));
            if (islak && !yagmur.isPlaying) yagmur.Play(); else if (!islak && yagmur.isPlaying) yagmur.Stop();
            o.Ses?.Yagmur(islak); var c = Camera.main; if (c == null) return; yagmur.transform.position = c.transform.position + c.transform.forward * 120f + Vector3.up * 45f;
            if (!islak || c.transform.position.y > 150f) return;
            var isin = c.ViewportPointToRay(new Vector3(Random.value, Random.value * 0.7f, 0f));
            for (int i = 0; i < 14; i++) { isin = c.ViewportPointToRay(new Vector3(Random.value, Random.value * 0.75f, 0f)); if (isin.direction.y > -0.05f) continue; Vector3 p = o.Zemin(isin.origin + isin.direction * ((isin.origin.y - 5f) / -isin.direction.y)); p.y = Mathf.Max(p.y, 0f) + 0.12f; serpinti.Emit(new ParticleSystem.EmitParams { position = p }, 1); }
        }
    }
}
