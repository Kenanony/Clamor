using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Haritanın yollarını parçalara böler, asfaltlananı çizer ve yolun nerede hızlı olduğunu söyler.</summary>
    public sealed class Asfalt
    {
        public sealed class Parca { public YolKesimi k; public List<Vector3> n = new List<Vector3>(); public float gen; public GameObject g; }
        public readonly List<Parca> parcalar = new List<Parca>(); readonly OyunYoneticisi o; readonly Transform ust;
        const float A = 2f; readonly Dictionary<long, Parca> izgara = new Dictionary<long, Parca>(); readonly Dictionary<(int, int), float> pay = new Dictionary<(int, int), float>(), enIyi = new Dictionary<(int, int), float>(); int surum = -1;
        /// <summary>Asfalt döşendikçe artar.</summary>
        public int Surum { get; private set; }

        public Asfalt(OyunYoneticisi o)
        {
            this.o = o; ust = new GameObject("Asfalt").transform; ust.SetParent(o.transform, false); if (o.Harita.yol == null) return;
            foreach (var y in o.Harita.yol)
            {
                bool hazir = y.tur == "asfalt"; Parca p = null; float t = 0f;
                for (int i = 0; i < y.nokta.Length; i++)
                {
                    if (p == null || t > 70f && Kalan(y, i) > 35f) { var son = p; p = new Parca { k = new YolKesimi { Asfalt = hazir }, gen = y.gen }; if (son != null) { p.n.Add(son.n[son.n.Count - 1]); } t = 0f; parcalar.Add(p); }
                    if (p.n.Count > 0) { float d = Vector3.Distance(p.n[p.n.Count - 1], y.nokta[i].V); t += d; p.k.Uzunluk += d; } p.n.Add(y.nokta[i].V);
                }
            }
            // Düşman kıyısındaki yollar oyuncunun değil.
            parcalar.RemoveAll(p => p.k.Uzunluk < 4f);
            foreach (var p in parcalar) { o.Mac.Yollar.Add(p.k); for (int i = 1; i < p.n.Count; i++) { float d = Vector3.Distance(p.n[i - 1], p.n[i]); for (float s = 0f; s <= d; s += 1.4f) { var q = Vector3.Lerp(p.n[i - 1], p.n[i], d < 0.01f ? 0f : s / d); int r = Mathf.CeilToInt((p.gen / 2f + 0.8f) / A); for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++) { long h = H(q.x + x * A, q.z + z * A); if (!izgara.TryGetValue(h, out var e) || !e.k.Asfalt && p.k.Asfalt) izgara[h] = p; } } } }
            o.Mac.AsfaltPayi = Pay; o.Mac.YolDegisti += () => { Surum++; Ciz(); }; Ciz();
        }
        static float Kalan(HaritaYolu y, int i) { float t = 0f; for (int k = i + 1; k < y.nokta.Length && t < 40f; k++) t += Vector3.Distance(y.nokta[k - 1].V, y.nokta[k].V); return t; }
        static long H(float x, float z) => (long)Mathf.RoundToInt(x / A) * 100000L + Mathf.RoundToInt(z / A);

        public Parca Bul(Vector3 p) { izgara.TryGetValue(H(p.x, p.z), out var r); return r; }
        public Parca Yakin(Vector3 p, float r) { var b = Bul(p); if (b != null) return b; for (float q = A; q <= r; q += A) for (int i = 0; i < 12; i++) { b = Bul(p + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * q); if (b != null) return b; } return null; }
        public bool Var(Vector3 p) { var b = Bul(p); return b != null && b.k.Asfalt; }
        /// <summary>Aracın burada hangi oranla gittiği: asfalt hızlı, toprak yavaş, yolsuz arazi en yavaş.</summary>
        public float Hiz(Vector3 p, bool islak) { var b = Bul(p); return b == null ? islak ? 0.45f : 0.7f : b.k.Asfalt ? islak ? 1.3f : 1.45f : islak ? 0.5f : 0.85f; }

        float Pay(int a, int b)
        {
            if (o.Yollar == null) return 0f; if (surum != Surum) { surum = Surum; pay.Clear(); } int hat = o.Mac.IkinciHat ? 100 : 0; if (pay.TryGetValue((a + hat, b + hat), out float v)) return v;
            Vector3 N(int i) { if (i < 0) return o.Zemin(o.Harita.depo.V); o.Bolge(i, out var y, out var q); return o.Zemin(y - q * Vector3.forward * 40f); }
            var yol = o.Yollar.Bul(N(a), N(b)); float t = 0f, s = 0f; for (int i = 1; i < yol.Count; i++) { float d = Vector2.Distance(new Vector2(yol[i].x, yol[i].z), new Vector2(yol[i - 1].x, yol[i - 1].z)); t += d; if (Var((yol[i] + yol[i - 1]) / 2f)) s += d; }
            // Yeni asfalt güzergâhı değiştirse bile pay hiç düşmez: araçlar eski iyi yolu kullanabilir.
            enIyi.TryGetValue((a + hat, b + hat), out float eski); return pay[(a + hat, b + hat)] = enIyi[(a + hat, b + hat)] = Mathf.Max(eski, t < 1f ? 0f : s / t);
        }

        void Ciz() { foreach (var p in parcalar) if (p.k.Asfalt && p.g == null) { p.g = Serit(p, o.varliklar.asfalt); if (basladi) dosenen.Add((p, Time.time)); } basladi = true; }
        bool basladi; readonly List<(Parca p, float bas)> dosenen = new List<(Parca, float)>();
        /// <summary>Yeni asfalt baştan sona serilir; ucunda buhar tüter.</summary>
        public void Dose()
        {
            for (int i = dosenen.Count - 1; i >= 0; i--)
            {
                var d = dosenen[i]; if (d.p.g == null) { dosenen.RemoveAt(i); continue; } float u = Mathf.Clamp01((Time.time - d.bas) / Mathf.Clamp(d.p.k.Uzunluk / 16f, 2f, 7f)); var m = d.p.g.GetComponent<MeshFilter>().sharedMesh; int hep = (int)m.GetIndexCount(0); if (!tam.TryGetValue(m, out int t)) tam[m] = t = hep; int n = Mathf.CeilToInt(t / 3 * u) * 3;
                var s = m.GetSubMesh(0); s.indexCount = n; m.SetSubMesh(0, s, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds); Vector3 uc = d.p.n[Mathf.Clamp(Mathf.RoundToInt(u * (d.p.n.Count - 1)), 0, d.p.n.Count - 1)]; if (Random.value < 14f * Time.deltaTime) o.Efekt?.InsaatTozu(uc + Vector3.up * 0.4f); if (u < 1f) continue; tam.Remove(m); dosenen.RemoveAt(i);
            }
        }
        readonly Dictionary<Mesh, int> tam = new Dictionary<Mesh, int>();
        /// <summary>Arazi değişince (geçit rampası) üstündeki asfalt yeniden oturtulur.</summary>
        public void Yenile(Vector3 yer, float r) { foreach (var p in parcalar) if (p.g != null) foreach (var n in p.n) if ((n - yer).sqrMagnitude < r * r) { Object.Destroy(p.g); p.g = Serit(p, o.varliklar.asfalt); break; } }

        public GameObject Serit(Parca p, Material m)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var u = new List<int>(); float yol = 0f; int sira = 0; const int En = 7; bool onceki = false;
            for (int i = 0; i < p.n.Count - 1; i++)
            {
                Vector3 a = p.n[i], b = p.n[i + 1], y = b - a; y.y = 0f; float l = y.magnitude; if (l < 0.05f) continue; y /= l; int n = Mathf.Max(1, Mathf.CeilToInt(l / 1.5f));
                for (int s = 0; s <= n; s++)
                {
                    if (s == n && i < p.n.Count - 2) break; Vector3 c = Vector3.Lerp(a, b, s / (float)n), yy = y; if (s == 0 && i > 0) { yy = b - p.n[i - 1]; yy.y = 0f; yy.Normalize(); } Vector3 sg = Vector3.Cross(Vector3.up, yy); bool kara = o.Yukseklik(c.x, c.z) > 0.9f;
                    for (int e = 0; e < En; e++) { float x = (e / (En - 1f) - 0.5f) * (p.gen + 0.3f); var q = o.Zemin(c + sg * x); q.y = kara ? q.y + (e == 0 || e == En - 1 ? -0.04f : 0.09f) : Mathf.Max(q.y, c.y) + 0.06f; v.Add(q); uv.Add(new Vector2(x / 6f, yol / 6f)); }
                    if (sira > 0 && onceki) for (int e = 0; e < En - 1; e++) { int k = (sira - 1) * En + e; u.AddRange(new[] { k, k + En, k + 1, k + 1, k + En, k + En + 1 }); } onceki = true; sira++; yol += l / n;
                }
            }
            var ag = new Mesh { name = "Asfalt", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; ag.SetVertices(v); ag.SetUVs(0, uv); ag.SetTriangles(u, 0); ag.RecalculateNormals(); ag.RecalculateBounds();
            var g = new GameObject("Asfalt"); g.transform.SetParent(ust, false); g.AddComponent<MeshFilter>().sharedMesh = ag; g.AddComponent<MeshRenderer>().sharedMaterial = m; if (m == o.varliklar.asfalt) { o.Engel.OtSil(p.n, p.gen / 2f + 0.5f); o.KabartiKapat(p.n, p.gen / 2f + 0.8f); } return g;
        }
    }
}
