using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Denizdeki gemiler: sallanır, tüter; savaş gemileri taretini hedefe çevirip ateş eder. Mermi gerçekten uçar, düştüğü yerde çukur açar.</summary>
    public sealed class Donanma : MonoBehaviour
    {
        sealed class Taret { public Transform kule, top; public Vector3 dinlen, topYer; public float boy, sapma, kalkis, geri, bekle; public int namlu; public float acik; }
        sealed class Gemi { public Transform t; public string ad; public Vector3 yer; public Quaternion yon; public float faz, cap; public readonly List<Taret> taret = new List<Taret>(); public Vector3[] baca; public bool savas; public int bolge; public float hedefSaati; public Vector3 hedef; }
        struct Mermi { public Vector3 a, b; public float t, sure, yay, guc; }

        OyunYoneticisi o; readonly List<Gemi> gemiler = new List<Gemi>(); readonly List<Mermi> mermiler = new List<Mermi>();
        /// <summary>Deneme çekimi için: son ateş eden namlunun yeri.</summary>
        public Vector3 SonAtis { get; private set; } public float SonAtisZamani { get; private set; } = -99f; public int AtisSayisi { get; private set; }
        public Transform Bul(string ad) { foreach (var g in gemiler) if (g.ad == ad) return g.t; return null; }

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); int n = 0;
            foreach (Transform grup in o.arazi.transform.parent)
            {
                string ad = grup.name; bool savas = ad.StartsWith("muhrip") || ad == "zirhli" || ad == "bka"; if (!savas && ad != "gemi" && ad != "lst") continue;
                foreach (Transform t in grup)
                {
                    var g = new Gemi { t = t, ad = ad, yer = t.position, yon = t.rotation, faz = n++ * 1.7f, savas = savas, cap = ad == "zirhli" ? 1.9f : ad == "bka" ? 0.65f : 1f, bolge = n };
                    g.baca = ad == "zirhli" ? new[] { new Vector3(6f, 27f, 0f) } : ad.StartsWith("muhrip") ? new[] { new Vector3(14f, 17f, 0f), new Vector3(-9f, 16f, 0f) } : ad == "gemi" ? new[] { new Vector3(-3f, 12.5f, 0f) } : new Vector3[0];
                    if (savas) Taretler(g); gemiler.Add(g);
                }
            }
        }

        /// <summary>Taret ve namlu parçalarını kendi eksenlerine bağlar.</summary>
        void Taretler(Gemi g)
        {
            var hep = new List<MeshRenderer>(g.t.GetComponentsInChildren<MeshRenderer>());
            for (int i = 0; i < 12; i++)
            {
                var ku = hep.FindAll(r => r.name.StartsWith("Taret_" + i + "_")); var na = hep.FindAll(r => r.name.StartsWith("Namlu_" + i + "_")); if (ku.Count == 0 || na.Count == 0) continue;
                var k = new GameObject("Taret" + i).transform; k.SetParent(g.t, false); k.position = ku[0].transform.position; foreach (var r in ku) r.transform.SetParent(k, true);
                var p = new GameObject("Namlu" + i).transform; p.SetParent(k, false); p.position = na[0].transform.position; foreach (var r in na) r.transform.SetParent(p, true);
                var b = na[0].localBounds; Vector3 orta = g.t.InverseTransformPoint(na[0].transform.TransformPoint(b.center)) - g.t.InverseTransformPoint(p.position); orta.y = 0f; float boy = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                g.taret.Add(new Taret { kule = k, top = p, topYer = p.localPosition, dinlen = Mathf.Abs(orta.x) > Mathf.Abs(orta.z) ? new Vector3(Mathf.Sign(orta.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(orta.z)), boy = Mathf.Abs(orta.x) + boy * 0.5f, bekle = Random.Range(1f, 9f), namlu = g.ad == "zirhli" ? 2 : 1, acik = 1.15f });
            }
        }

        /// <summary>Saldıranın gemileri çarpışmanın sürdüğü cephenin gerisini döver.</summary>
        void HedefSec(Gemi g)
        {
            var m = o.Mac; g.hedefSaati = Random.Range(7f, 14f); int n = m.Bolgeler.Length, en = -1; float ep = -1f;
            for (int i = 0; i < n; i++) { var b = m.Bolgeler[i]; if (b.DusmanKuvvet == 0 || b.Kuvvet == 0 && m.Ayar.Cikarma) continue; o.Bolge(i, out var y, out _); float p = Random.value + 60f / Mathf.Max(40f, Vector3.Distance(y, g.yer)); if (p > ep) { ep = p; en = i; } }
            g.bolge = en; if (en < 0) return; o.Bolge(en, out var yer, out var q); Vector3 il = q * Vector3.forward, sg = q * Vector3.right;
            // Atışların çoğu siperin çevresine, bir kısmı gerisine düşer.
            g.hedef = o.Zemin(yer + sg * Random.Range(-30f, 30f) - il * (Random.value < 0.2f ? Random.Range(-1f, 4f) : Random.Range(7f, 30f)));
        }

        void Update()
        {
            float dt = Time.deltaTime; bool ates = o.Akiyor && o.Mac.Evre != SaldiriEvresi.Ara && o.Mac.Hava != HavaDurumu.Sis; float ruz = o.Mac.Hava == HavaDurumu.Firtina ? 2.2f : 1f;
            foreach (var g in gemiler)
            {
                float buyuk = g.ad == "zirhli" ? 0.3f : g.ad == "bka" ? 1.5f : g.ad == "gemi" ? 1f : 0.6f, z = Time.time + g.faz * 5f;
                g.t.SetPositionAndRotation(g.yer + Vector3.up * (0.16f * buyuk * ruz * Mathf.Sin(z * 0.7f)), g.yon * Quaternion.Euler(1.3f * buyuk * ruz * Mathf.Sin(z * 0.55f), 0f, 0.6f * buyuk * ruz * Mathf.Sin(z * 0.43f + 1f)));
                foreach (var b in g.baca) o.Efekt?.GemiBacasi(g.t.TransformPoint(b), g.cap);
                if (!g.savas) continue; if (ates) { g.hedefSaati -= dt; if (g.hedefSaati <= 0f) HedefSec(g); }
                bool var = ates && g.bolge >= 0 && g.hedef != Vector3.zero;
                foreach (var t in g.taret) Cevir(g, t, var, dt);
            }
            for (int i = mermiler.Count - 1; i >= 0; i--)
            {
                var m = mermiler[i]; Vector3 e = Yer(m, m.t); m.t += dt / m.sure; Vector3 y = Yer(m, Mathf.Min(1f, m.t)); o.Efekt?.Mermi(e, y, m.guc); mermiler[i] = m; if (m.t < 1f) continue;
                mermiler.RemoveAt(i); o.Efekt?.Patlama(y, 0.75f + 0.5f * m.guc); o.Ses?.Yerde(m.guc > 1.5f ? "patlama" : "patlama_uzak", y, 0.6f);
            }
        }
        static Vector3 Yer(in Mermi m, float t) => Vector3.Lerp(m.a, m.b, t) + Vector3.up * (m.yay * 4f * t * (1f - t));

        void Cevir(Gemi g, Taret t, bool var, float dt)
        {
            float ist = 0f, kal = 0f; bool vurur = false; Vector3 d = Vector3.zero;
            if (var)
            {
                d = g.t.InverseTransformPoint(g.hedef) - t.kule.localPosition; ist = Vector3.SignedAngle(t.dinlen, new Vector3(d.x, 0f, d.z), Vector3.up); float uz = new Vector2(d.x, d.z).magnitude; kal = Mathf.Clamp(4f + uz * 0.055f, 4f, 24f);
                if (Mathf.Abs(ist) > 138f) { ist = 0f; kal = 0f; } else vurur = true;
            }
            float hz = g.ad == "zirhli" ? 9f : 20f; t.sapma = Mathf.MoveTowards(t.sapma, ist, hz * dt); t.kalkis = Mathf.MoveTowards(t.kalkis, kal, 7f * dt); t.geri = Mathf.MoveTowards(t.geri, 0f, dt * 1.1f);
            t.kule.localRotation = Quaternion.AngleAxis(t.sapma, Vector3.up); Vector3 yana = Vector3.Cross(Vector3.up, t.dinlen); t.top.localRotation = Quaternion.AngleAxis(-t.kalkis, yana);
            t.top.localPosition = t.topYer - t.top.localRotation * t.dinlen * (t.geri * t.acik * (g.cap > 1.5f ? 1.1f : 0.45f));
            t.bekle -= dt; if (!vurur || t.bekle > 0f || Mathf.Abs(t.sapma - ist) > 1.5f || Mathf.Abs(t.kalkis - kal) > 1.2f) return;
            t.bekle = g.ad == "zirhli" ? Random.Range(11f, 17f) : g.ad == "bka" ? Random.Range(4f, 8f) : Random.Range(5f, 10f); t.geri = 1f; Vector3 yon = t.top.TransformDirection(t.dinlen).normalized, yan = t.top.TransformDirection(yana).normalized;
            for (int i = 0; i < t.namlu; i++)
            {
                Vector3 n = t.top.position + yon * t.boy + (t.namlu > 1 ? yan * ((i * 2 - 1) * 1.2f) : Vector3.zero), h = o.Zemin(g.hedef + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f)) * g.cap); h.y = Mathf.Max(h.y, 0f);
                o.Efekt?.GemiAtesi(n, yon, g.cap); float u = Vector3.Distance(n, h); mermiler.Add(new Mermi { a = n, b = h, sure = Mathf.Max(0.8f, u / 190f), yay = u * 0.10f, guc = g.cap }); SonAtis = n;
            }
            SonAtisZamani = Time.time; AtisSayisi++; o.Ses?.Yerde(g.ad == "bka" ? "tank_top" : "gemi_top", t.top.position, g.ad == "zirhli" ? 1f : 0.7f);
        }
    }
}
