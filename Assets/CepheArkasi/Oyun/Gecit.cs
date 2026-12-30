using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Yolun rayı kestiği yer: tahta döşeme, iki yanda çapraz uyarı levhası. Tren yaklaşınca araçlar bekler.</summary>
    public sealed class Gecit
    {
        public Vector3 yer, yon; public float gen; public GameObject g;

        public static void Bul(OyunYoneticisi o, List<Vector3> ray, List<Gecit> l)
        {
            if (o.Harita.yol == null) return;
            foreach (var y in o.Harita.yol) for (int i = 1; i < y.nokta.Length; i++)
            {
                Vector3 a = y.nokta[i - 1].V, b = y.nokta[i].V;
                for (int j = 1; j < ray.Count; j++)
                {
                    Vector3 c = ray[j - 1], d = ray[j]; float x1 = b.x - a.x, z1 = b.z - a.z, x2 = d.x - c.x, z2 = d.z - c.z, p = x1 * z2 - z1 * x2; if (Mathf.Abs(p) < 1e-4f) continue;
                    float t = ((c.x - a.x) * z2 - (c.z - a.z) * x2) / p, u = ((c.x - a.x) * z1 - (c.z - a.z) * x1) / p; if (t < 0f || t > 1f || u < 0f || u > 1f) continue;
                    Vector3 k = Vector3.Lerp(c, d, u); if (o.Yukseklik(k.x, k.z) < 0.5f || o.Engel.Dolu(k, 7f)) continue; bool var = false; foreach (var e in l) if ((e.yer - k).sqrMagnitude < 100f) var = true; if (var) continue;
                    var q = new Gecit { yer = k, yon = new Vector3(x1, 0f, z1).normalized, gen = y.gen }; l.Add(q); o.Rampa(q); q.Kur(o, new Vector3(x2, 0f, z2).normalized);
                }
            }
        }

        void Kur(OyunYoneticisi o, Vector3 ray)
        {
            g = new GameObject("Geçit"); g.transform.SetParent(o.transform, false); g.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(yon)); float eg = Mathf.Abs(Vector3.Dot(ray, yon)); var rq = Quaternion.LookRotation(ray); Vector3 sag = rq * Vector3.right; float boy = (gen + 1.6f) / Mathf.Max(0.5f, Mathf.Sqrt(1f - eg * eg));
            void Kutu(Vector3 p, Quaternion q, Vector3 s, Material m) { var k = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(k.GetComponent<Collider>()); k.transform.SetParent(g.transform, false); k.transform.SetPositionAndRotation(p, q); k.transform.localScale = s; k.GetComponent<Renderer>().sharedMaterial = m; }
            // Rayların arası ve iki yanı tahta kaplı; ray üstü açık kalır.
            foreach (float x in new[] { -0.36f, 0f, 0.36f, -1.15f, -1.5f, 1.15f, 1.5f }) Kutu(yer + sag * x + Vector3.up * 0.13f, rq, new Vector3(0.32f, 0.12f, boy), o.varliklar.travers);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = yer + yon * (s * 4.6f) + Vector3.Cross(Vector3.up, yon) * (s * (gen / 2f + 1f)); p.y = o.Yukseklik(p.x, p.z); var q = Quaternion.LookRotation(yon * s);
                Kutu(p + Vector3.up * 1.5f, q, new Vector3(0.14f, 3f, 0.14f), o.varliklar.travers); foreach (int e in new[] { -1, 1 }) Kutu(p + Vector3.up * 2.75f + yon * (s * 0.1f), q * Quaternion.Euler(0f, 0f, 45f * e), new Vector3(1.7f, 0.24f, 0.05f), o.varliklar.levha);
            }
        }
    }
}
