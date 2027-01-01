using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CepheArkasi.Oyun
{
    /// <summary>Kameranın baktığı yerde on binlerce ot tutamını tek çizimle (GPU instancing) gösterir.</summary>
    public sealed class Otlar : MonoBehaviour
    {
        const int En = 700, Boy = 560;
        static readonly int Mz = Shader.PropertyToID("_OtMerkez");
        OyunYoneticisi o; CepheKamerasi k; Mesh tutam; Texture2D temiz; Color32[] boya; bool kirli;

        void Awake()
        {
            temiz = new Texture2D(En, Boy, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp }; boya = new Color32[En * Boy]; temiz.SetPixels32(boya); temiz.Apply(false);
            tutam = Tutam(); Shader.SetGlobalTexture("_OtTemiz", temiz);
        }

        void Start() { o = GetComponent<OyunYoneticisi>(); }
        void OnDestroy() { Destroy(temiz); Destroy(tutam); }

        static Mesh Tutam()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var r = new System.Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + R(-0.3f, 0.3f), q = R(0.02f, 0.26f), w = R(0.018f, 0.034f), h = R(0.6f, 1.05f), e = R(0.08f, 0.30f); Vector3 k = new Vector3(Mathf.Cos(a) * q, 0f, Mathf.Sin(a) * q), d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = new Vector3(-d.z, 0f, d.x) * w; int b = v.Count;
                v.Add(k - s); v.Add(k + s); v.Add(k - s * 0.75f + d * e * 0.3f + Vector3.up * h * 0.55f); v.Add(k + s * 0.75f + d * e * 0.3f + Vector3.up * h * 0.55f); v.Add(k + d * e + Vector3.up * h);
                foreach (float y in new[] { 0f, 0f, 0.55f, 0.55f, 1f }) u.Add(new Vector2(0f, y)); for (int j = 0; j < 5; j++) n.Add((d + Vector3.up * 0.6f).normalized);
                t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3, b + 2, b + 4, b + 3 });
            }
            var m = new Mesh { name = "Ot tutamı" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.UploadMeshData(false); return m;
        }

        public void Temizle(List<Vector3> noktalar, float r)
        {
            foreach (var p in noktalar)
            {
                int x = Mathf.RoundToInt((p.x + 700f) / 2f), z = Mathf.RoundToInt((p.z + 420f) / 2f), q = Mathf.CeilToInt(r / 2f);
                for (int j = Mathf.Max(0, z - q); j <= Mathf.Min(Boy - 1, z + q); j++) for (int i = Mathf.Max(0, x - q); i <= Mathf.Min(En - 1, x + q); i++) if ((i - x) * (i - x) + (j - z) * (j - z) <= q * q) boya[j * En + i] = new Color32(255, 255, 255, 255);
            }
            kirli = true;
        }

        void LateUpdate()
        {
            if (kirli) { kirli = false; temiz.SetPixels32(boya); temiz.Apply(false); }
            int sv = GoruntuAyari.Ayrinti; if (sv == 0 || o == null || o.ot == null) return; var c = Camera.main; if (c == null) return; if (k == null) k = c.GetComponent<CepheKamerasi>();
            // Bakılan yer: ekranın alt-orta kısmının araziye değdiği nokta.
            var isin = c.ViewportPointToRay(new Vector3(0.5f, 0.42f, 0f)); float u = isin.direction.y < -0.02f ? Mathf.Min((c.transform.position.y - 6f) / -isin.direction.y, 260f) : 120f; float uzak = u; if (c.transform.position.y > 330f) return;
            Vector3 m = isin.origin + isin.direction * (u * 0.92f); float aralik = uzak < 120f ? 0.36f : uzak < 190f ? 0.5f : uzak < 290f ? 0.72f : 1.05f; int yari = sv == 2 ? 230 : 140;
            Shader.SetGlobalVector(Mz, new Vector4(m.x, aralik, m.z, yari)); Shader.SetGlobalTexture("_OtYukseklik", o.arazi.terrainData.heightmapTexture);
            var rp = new RenderParams(o.ot) { worldBounds = new Bounds(new Vector3(m.x, 20f, m.z), new Vector3(yari * aralik * 2f, 120f, yari * aralik * 2f)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
            Graphics.RenderMeshPrimitives(rp, tutam, 0, yari * yari * 4);
        }
    }
}
