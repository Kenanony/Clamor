using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CepheArkasi.Oyun
{
    /// <summary>Yeni bina parça parça yükselir: önce iskele kurulur, duvar ve çatı aşağıdan yukarı örülür, askerler çalışır, sonunda iskele sökülür.</summary>
    public sealed class InsaatAnim : MonoBehaviour
    {
        const float Sure = 11f;
        sealed class Parca { public MeshFilter f; public Mesh asil, ag; public int[][] uc; public float[][] boy; }
        OyunYoneticisi o; readonly List<Parca> parcalar = new List<Parca>(); readonly List<Er> isciler = new List<Er>(); readonly List<Vector3> isYeri = new List<Vector3>(); readonly List<float> isSaati = new List<float>();
        Parca iskele; Engeller.Kutu k; float t, alt, ust, tozSaati, vurus; bool bitti; GameObject ek;
        public bool Bitti => bitti; public float Oran => Mathf.Clamp01(t / Sure);

        /// <summary>ek: bina bitince görünecek iç donanım.</summary>
        public static InsaatAnim Baslat(OyunYoneticisi o, Transform bina, GameObject ek) { var a = bina.gameObject.AddComponent<InsaatAnim>(); a.o = o; a.ek = ek; a.Hazirla(); return a; }

        void Hazirla()
        {
            if (!Engeller.Olc(transform, out k)) { Destroy(this); return; }
            alt = transform.position.y - 0.4f; ust = k.ust; if (ek != null) ek.SetActive(false);
            foreach (var f in GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue; var p = Hazir(f, f.sharedMesh); if (p != null) parcalar.Add(p); }
            var g = new GameObject("İnşaat iskelesi"); g.transform.SetParent(transform.parent, false); g.transform.position = k.yer; g.transform.rotation = Quaternion.LookRotation(k.ileri); var mf = g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>().sharedMaterial = o.varliklar.travers; iskele = Hazir(mf, IskeleAgi());
            float cx = (k.x0 + k.x1) / 2f, cz = (k.z0 + k.z1) / 2f; for (int i = 0; i < 6; i++) { var e = new Er(o.Dost.askerler[0], transform.parent); e.Sifirla(900000 + i, i / 6f); float a = i * 1.047f; e.t.position = o.Zemin(k.yer + k.sag * (cx + Mathf.Cos(a) * (k.x1 - k.x0) * 0.62f) + k.ileri * (cz + Mathf.Sin(a) * (k.z1 - k.z0) * 0.62f)); e.yeni = false; isciler.Add(e); isYeri.Add(e.t.position); isSaati.Add(0f); }
            Goster(0f);
        }

        /// <summary>Üçgenleri parça parça, alçaktan yükseğe sıralar; böylece yalnız ilk N üçgen çizilerek bina yükselir.</summary>
        static Parca Hazir(MeshFilter f, Mesh m)
        {
            var v = m.vertices; var w = new float[v.Length]; var mt = f.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) w[i] = mt.MultiplyPoint3x4(v[i]).y;
            // Aynı yerdeki köşeleri birleştirip bağlı parçaları bul.
            var ust = new int[v.Length]; var yer = new Dictionary<Vector3Int, int>(); for (int i = 0; i < v.Length; i++) { var a = Vector3Int.RoundToInt(v[i] * 200f); if (yer.TryGetValue(a, out int b)) ust[i] = b; else { yer[a] = i; ust[i] = i; } }
            int Kok(int i) { while (ust[i] != i) { ust[i] = ust[ust[i]]; i = ust[i]; } return i; }
            var hep = new int[m.subMeshCount][]; for (int s = 0; s < hep.Length; s++) { hep[s] = m.GetTriangles(s); var q = hep[s]; for (int i = 0; i < q.Length; i += 3) { int a = Kok(q[i]), b = Kok(q[i + 1]), c = Kok(q[i + 2]); ust[b] = a; ust[Kok(c)] = a; } }
            var mn = new Dictionary<int, float>(); var mx = new Dictionary<int, float>(); for (int i = 0; i < v.Length; i++) { int r = Kok(i); if (!mn.TryGetValue(r, out float a) || w[i] < a) mn[r] = w[i]; if (!mx.TryGetValue(r, out float b) || w[i] > b) mx[r] = w[i]; }
            var p = new Parca { f = f, asil = m, ag = Instantiate(m), uc = new int[hep.Length][], boy = new float[hep.Length][] }; p.ag.MarkDynamic();
            for (int s = 0; s < hep.Length; s++)
            {
                var q = hep[s]; int n = q.Length / 3; var an = new float[n]; var sr = new int[n]; for (int i = 0; i < n; i++) { int r = Kok(q[i * 3]); float a = mn[r], b = mx[r]; an[i] = b - a < 3f ? a * 0.35f + b * 0.65f : (w[q[i * 3]] + w[q[i * 3 + 1]] + w[q[i * 3 + 2]]) / 3f; sr[i] = i; }
                System.Array.Sort(an, sr); var y = new int[q.Length]; for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) y[i * 3 + j] = q[sr[i] * 3 + j]; p.uc[s] = y; p.boy[s] = an; p.ag.SetTriangles(y, s, false);
            }
            p.ag.bounds = m.bounds; f.sharedMesh = p.ag; return p;
        }

        static void Kes(Parca p, float y)
        {
            for (int s = 0; s < p.uc.Length; s++)
            {
                int n = System.Array.BinarySearch(p.boy[s], y); if (n < 0) n = ~n; var d = p.ag.GetSubMesh(s); if (d.indexCount == n * 3) continue; int bas = 0; for (int i = 0; i < s; i++) bas += p.uc[i].Length; d.indexStart = bas; d.indexCount = n * 3; p.ag.SetSubMesh(s, d, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            }
        }

        Mesh IskeleAgi()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var tr = new List<int>(); float h = Mathf.Min(ust - k.yer.y, 13f) + 0.6f;
            void Cub(Vector3 a, Vector3 b, float r, float yas = 0f)
            {
                Vector3 y = (b - a).normalized, s = Vector3.Cross(Mathf.Abs(y.y) > 0.9f ? Vector3.right : Vector3.up, y).normalized, z = Vector3.Cross(y, s); float ry = yas > 0f ? yas : r;
                foreach (var q in new[] { (s, z, r, ry), (-s, -z, r, ry), (z, -s, ry, r), (-z, s, ry, r) }) { int i = v.Count; Vector3 c = q.Item1 * q.Item3, d = q.Item2 * q.Item4; v.Add(a + c - d); v.Add(a + c + d); v.Add(b + c + d); v.Add(b + c - d); float l = (b - a).magnitude / 4f; u.Add(new Vector2(0f, 0f)); u.Add(new Vector2(0.06f, 0f)); u.Add(new Vector2(0.06f, l)); u.Add(new Vector2(0f, l)); for (int j = 0; j < 4; j++) n.Add(q.Item1); tr.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            }
            float X0 = k.x0 - 0.9f, X1 = k.x1 + 0.9f, Z0 = k.z0 - 0.9f, Z1 = k.z1 + 0.9f; var ks = new[] { new Vector3(X0, 0f, Z0), new Vector3(X1, 0f, Z0), new Vector3(X1, 0f, Z1), new Vector3(X0, 0f, Z1) };
            for (int e = 0; e < 4; e++)
            {
                Vector3 a = ks[e], b = ks[(e + 1) % 4], y = (b - a).normalized, ds = new Vector3(y.z, 0f, -y.x) * 1.15f; int m = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 3.2f));
                for (int i = 0; i <= m; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)m); for (float q = -0.5f; q < h; q += 2.4f) { float t1 = Mathf.Min(h, q + 2.4f); Cub(p + Vector3.up * q, p + Vector3.up * t1, 0.055f); Cub(p + ds + Vector3.up * q, p + ds + Vector3.up * t1, 0.055f); }
                    if (i == m) continue; Vector3 p2 = Vector3.Lerp(a, b, (i + 1f) / m);
                    for (float q = 2.2f; q < h; q += 2.4f) { Cub(p + Vector3.up * q, p2 + Vector3.up * q, 0.04f); Cub(p + ds + Vector3.up * q, p2 + ds + Vector3.up * q, 0.04f); Cub(p + ds + Vector3.up * (q + 1f), p2 + ds + Vector3.up * (q + 1f), 0.035f); for (int w = 0; w < 3; w++) Cub(p + ds * (0.22f + 0.28f * w) + Vector3.up * (q + 0.07f), p2 + ds * (0.22f + 0.28f * w) + Vector3.up * (q + 0.07f), 0.13f, 0.03f); if ((i + (int)(q / 2.4f)) % 3 == 0) Cub(p + ds + Vector3.up * (q - 2.2f), p2 + ds + Vector3.up * q, 0.035f); }
                }
            }
            var ag = new Mesh { name = "Yapı iskelesi", indexFormat = IndexFormat.UInt32 }; ag.SetVertices(v); ag.SetNormals(n); ag.SetUVs(0, u); ag.SetTriangles(tr, 0); ag.RecalculateTangents(); ag.RecalculateBounds(); return ag;
        }

        void Goster(float p)
        {
            float bina = Mathf.Clamp01((p - 0.06f) / 0.78f), isk = p < 0.86f ? Mathf.Clamp01(p / 0.55f) : 1f - Mathf.Clamp01((p - 0.86f) / 0.13f);
            foreach (var q in parcalar) Kes(q, Mathf.Lerp(alt - 0.2f, ust + 0.3f, bina)); Kes(iskele, Mathf.Lerp(alt, ust + 1f, isk));
        }

        void Update()
        {
            if (bitti) return; float dt = Time.deltaTime; t += dt; float p = Oran; Goster(p); float y = Mathf.Lerp(alt, ust, Mathf.Clamp01((p - 0.06f) / 0.78f)), cx = (k.x0 + k.x1) / 2f, cz = (k.z0 + k.z1) / 2f;
            tozSaati -= dt; if (tozSaati <= 0f && p < 0.85f) { tozSaati = 0.16f; bool yan = Random.value < 0.5f; Vector3 q = k.yer + k.sag * (yan ? (Random.value < 0.5f ? k.x0 : k.x1) : Random.Range(k.x0, k.x1)) + k.ileri * (yan ? Random.Range(k.z0, k.z1) : (Random.value < 0.5f ? k.z0 : k.z1)); q.y = Mathf.Lerp(alt, y, Random.value); o.Efekt?.InsaatTozu(q); if (Random.value < 0.25f) o.Efekt?.Kaynak(new Vector3(q.x, y, q.z)); }
            vurus -= dt; if (vurus <= 0f && p < 0.9f) { vurus = Random.Range(0.35f, 0.8f); o.Ses?.Yerde("vagon", k.yer, 0.18f); }
            for (int i = 0; i < isciler.Count; i++)
            {
                var e = isciler[i]; isSaati[i] -= dt; if (isSaati[i] <= 0f) { isSaati[i] = Random.Range(2.2f, 4.5f); float a = Random.value * 6.28f, w = (k.x1 - k.x0) / 2f + 2.8f, d = (k.z1 - k.z0) / 2f + 2.8f, ca = Mathf.Cos(a), sa = Mathf.Sin(a), m = Mathf.Min(w / Mathf.Max(0.01f, Mathf.Abs(ca)), d / Mathf.Max(0.01f, Mathf.Abs(sa))); isYeri[i] = o.Zemin(k.yer + k.sag * (cx + ca * m) + k.ileri * (cz + sa * m)); }
                Vector3 b = k.yer + k.sag * cx + k.ileri * cz - e.t.position; b.y = 0f; e.Isle(o, isYeri[i], Quaternion.LookRotation(b), ErMod.Bekle, 3.4f, false, dt, false); if (!e.yuruyor) e.Oynat("diz", 1f, 0.3f);
            }
            if (p < 1f) return; Bitir();
        }

        void Bitir()
        {
            if (bitti) return; bitti = true; foreach (var q in parcalar) { if (q.f != null) q.f.sharedMesh = q.asil; Destroy(q.ag); } parcalar.Clear(); if (iskele != null) { Destroy(iskele.asil); Destroy(iskele.ag); if (iskele.f != null) Destroy(iskele.f.gameObject); iskele = null; } foreach (var e in isciler) if (e.t != null) Destroy(e.t.gameObject); isciler.Clear(); if (ek != null) ek.SetActive(true); if (o != null && o.Ses != null) o.Ses.Cal("uretildi", 0.35f); Destroy(this);
        }
        void OnDestroy() { if (!bitti) { bitti = true; foreach (var q in parcalar) Destroy(q.ag); if (iskele != null) { Destroy(iskele.asil); Destroy(iskele.ag); } } }
    }
}
