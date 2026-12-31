using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CepheArkasi.Oyun
{
    /// <summary>Bir ray kesiminin ağı: balast, travers, ray ve suyun üstünde köprü. Koparsa ortası açılır.</summary>
    public sealed class RayGorunumu
    {
        public List<Vector3> Yol { get; private set; }
        readonly OyunYoneticisi o; readonly GameObject g; readonly Mesh ag, agUzak; readonly MeshFilter filtre; readonly bool hayalet;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>();
        readonly List<int>[] s = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        bool kopuk;

        public RayGorunumu(OyunYoneticisi o, Transform kok, Material tek)
        {
            this.o = o; hayalet = tek != null;
            g = new GameObject("Ray"); g.transform.SetParent(kok);
            ag = new Mesh { name = "Ray", indexFormat = IndexFormat.UInt32 }; ag.MarkDynamic(); agUzak = new Mesh { name = "Ray uzak", indexFormat = IndexFormat.UInt32 };
            filtre = g.AddComponent<MeshFilter>(); filtre.sharedMesh = ag;
            var r = g.AddComponent<MeshRenderer>(); var a = o.varliklar;
            r.sharedMaterials = hayalet ? new[] { tek, tek, tek, tek, tek } : new[] { a.balast, a.travers, a.rayDemiri, a.kopruDemiri, a.tas };
            if (hayalet) r.shadowCastingMode = ShadowCastingMode.Off;
            g.SetActive(false);
        }

        public void Gizle() => g.SetActive(false);
        public void Yok() { Object.Destroy(g); Object.Destroy(ag); Object.Destroy(agUzak); }
        /// <summary>Uzaktan bakınca traversler titreşmesin diye sade ağa geçer.</summary>
        public void UzakGoster(Vector3 goz) { if (sonK > 0 && sonK < Yol.Count) return; var m = (Yol[Yol.Count / 2] - goz).sqrMagnitude > 420f * 420f ? agUzak : ag; if (filtre.sharedMesh != m) filtre.sharedMesh = m; }
        public void Kopuk(bool k) { if (k == kopuk) return; kopuk = k; Ciz(Yol); }

        void Yuz(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = v.Count; Vector3 y = Vector3.Cross(b - a, d - a).normalized;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(y);
            float w = Vector3.Distance(a, b) / 4f, h = Vector3.Distance(a, d) / 4f; u.Add(new Vector2(0, 0)); u.Add(new Vector2(w, 0)); u.Add(new Vector2(w, h)); u.Add(new Vector2(0, h));
            var t = s[m]; t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        void Kutu(int m, Vector3 c, Vector3 x, Vector3 y, Vector3 z)
        {
            Yuz(m, c - x + y - z, c - x + y + z, c + x + y + z, c + x + y - z);
            Yuz(m, c - x - y - z, c - x + y - z, c + x + y - z, c + x - y - z);
            Yuz(m, c + x - y + z, c + x + y + z, c - x + y + z, c - x - y + z);
            Yuz(m, c - x - y + z, c - x + y + z, c - x + y - z, c - x - y - z);
            Yuz(m, c + x - y - z, c + x + y - z, c + x + y + z, c + x - y + z);
        }

        public void Ciz(List<Vector3> yol) { Yol = yol; Uret(yol, ag, false); if (!hayalet) Uret(yol, agUzak, true); }

        /// <summary>Döşeme animasyonu: rayın yalnız ilk parçası görünür. 1 olunca bütünü çizilir.</summary>
        public void Kismi(float oran, out Vector3 uc)
        {
            int k = Mathf.Clamp(Mathf.CeilToInt(oran * (Yol.Count - 1)) + 1, 2, Yol.Count); uc = Yol[k - 1]; if (k == sonK) return; sonK = k; if (k >= Yol.Count) { Ciz(Yol); return; } Uret(Yol.GetRange(0, k), ag, false); filtre.sharedMesh = ag;
        }
        int sonK = -1;

        void Uret(List<Vector3> yol, Mesh ag, bool uzak)
        {
            v.Clear(); n.Clear(); u.Clear(); foreach (var q in s) q.Clear();
            int k = yol.Count; float yol_ = 0f, sonraki = 0f, ayak = 0f;
            for (int i = 0; i < k - 1; i++)
            {
                Vector3 a = yol[i], b = yol[i + 1], d = b - a; float l = d.magnitude; Vector3 f = d / l, r = Vector3.Cross(Vector3.up, f).normalized, y = Vector3.Cross(f, r);
                float za = o.Yukseklik(a.x, a.z), zb = o.Yukseklik(b.x, b.z);
                bool su = za < 0.5f || zb < 0.5f;
                bool acik = kopuk && Mathf.Abs(i - (k - 1) / 2) <= Mathf.Max(1, k / 9);
                if (su)
                {
                    if (!acik)
                    {
                        Kutu(3, (a + b) / 2f - y * 0.35f, r * 2.1f, y * 0.2f, f * l * 0.5f);
                        foreach (float q in new[] { -2.2f, 2.2f })
                        {
                            Kutu(3, (a + b) / 2f + r * q + y * 1.5f, r * 0.12f, y * 0.12f, f * l * 0.5f);
                            Kutu(3, a + r * q + y * 0.6f, r * 0.1f, y * 0.95f, f * 0.1f);
                            Vector3 c0 = a + r * q - y * 0.2f, c1 = b + r * q + y * 1.5f, cd = (c1 - c0) / 2f; Kutu(3, (c0 + c1) / 2f, r * 0.07f, Vector3.Cross(cd.normalized, r) * 0.07f, cd);
                        }
                    }
                    ayak -= l;
                    if (ayak <= 0f) { ayak = 13f; float alt = Mathf.Min(za, zb) - 1.5f, h = a.y - 0.5f - alt; Kutu(4, new Vector3(a.x, alt + h / 2f, a.z), r * 2.3f, Vector3.up * h / 2f, f * 0.8f); }
                }
                else
                {
                    ayak = 0f;
                    Vector3 al = a - r * 1.75f - y * 0.12f, ar = a + r * 1.75f - y * 0.12f, bl = b - r * 1.75f - y * 0.12f, br = b + r * 1.75f - y * 0.12f;
                    Yuz(0, al, bl, br, ar);
                    float ga = 1.2f + Mathf.Max(0f, a.y - za) * 1.5f, gb = 1.2f + Mathf.Max(0f, b.y - zb) * 1.5f;
                    Vector3 A(Vector3 p, float q) { p += r * q; p.y = Mathf.Min(p.y, o.Yukseklik(p.x, p.z)) - 0.25f; return p; }
                    Vector3 xl = A(al, -ga), yl = A(bl, -gb), xr = A(ar, ga), yr = A(br, gb);
                    Yuz(0, xl, yl, bl, al); Yuz(0, ar, br, yr, xr);
                }
                if (uzak) { if (!acik) { Kutu(1, (a + b) / 2f, r * 1.25f, y * 0.1f, f * l * 0.505f); foreach (float q in new[] { -0.72f, 0.72f }) Kutu(2, (a + b) / 2f + r * q + y * 0.16f, r * 0.16f, y * 0.08f, f * l * 0.505f); } }
                else if (!acik)
                {
                    foreach (float q in new[] { -0.72f, 0.72f }) Kutu(2, (a + b) / 2f + r * q + y * 0.16f, r * 0.05f, y * 0.08f, f * l * 0.505f);
                    while (sonraki < yol_ + l) { Vector3 p = a + f * (sonraki - yol_); Kutu(1, p, r * 1.3f, y * 0.09f, f * 0.15f); sonraki += hayalet ? 2.4f : 1.0f; }
                }
                else
                {
                    while (sonraki < yol_ + l) sonraki += 1f;
                    if (i % 2 == 0) { var q = Quaternion.Euler(i * 37f % 60f - 20f, i * 71f % 360f, 25f); Kutu(2, a + r * ((i % 3) - 1f) * 1.4f + y * 0.7f, q * Vector3.right * 0.05f, q * Vector3.up * 0.08f, q * Vector3.forward * 2f); }
                }
                yol_ += l;
            }
            ag.Clear(); ag.SetVertices(v); ag.SetNormals(n); ag.SetUVs(0, u); ag.subMeshCount = 5;
            for (int m = 0; m < 5; m++) ag.SetTriangles(s[m], m);
            ag.RecalculateTangents(); ag.RecalculateBounds(); g.SetActive(true);
        }
    }
}
