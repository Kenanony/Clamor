using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Kamyon ve tankların yolu: yolları seçer, binalara girmez, rayı yalnız hemzemin geçitten aşar.</summary>
    public sealed class YolBulucu
    {
        const float G = 4.5f; const int Nx = 240, Nz = 180; const float X0 = -540f, Z0 = -400f; const float Duvar = 900f;
        readonly OyunYoneticisi o; readonly float[] taban = new float[Nx * Nz], bedel = new float[Nx * Nz], yol = new float[Nx * Nz]; readonly bool[] yolda = new bool[Nx * Nz]; readonly Dictionary<(int, int), List<Vector3>> bellek = new Dictionary<(int, int), List<Vector3>>(); int surum = -1;
        readonly float[] g = new float[Nx * Nz]; readonly int[] once = new int[Nx * Nz]; readonly bool[] bitti = new bool[Nx * Nz]; readonly List<(float f, int k)> yigin = new List<(float, int)>();

        public YolBulucu(OyunYoneticisi o)
        {
            this.o = o;
            for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++)
            {
                float x = X0 + i * G, z = Z0 + j * G, h = o.Yukseklik(x, z), e = Mathf.Max(Mathf.Abs(o.Yukseklik(x + 3f, z) - o.Yukseklik(x - 3f, z)), Mathf.Abs(o.Yukseklik(x, z + 3f) - o.Yukseklik(x, z - 3f))) / 6f;
                taban[j * Nx + i] = 1f + e * 9f + (e > 0.55f ? (e - 0.55f) * 60f : 0f) + (h < 0.5f ? 22f : 0f);
            }
            foreach (var t in o.arazi.terrainData.treeInstances) if (t.prototypeIndex < 6) { var s = o.arazi.terrainData.size; var p = Vector3.Scale(t.position, s) + o.arazi.transform.position; if (p.x > X0 && p.x < -X0) taban[H(p)] += 2.5f; }
            if (o.Harita.yol != null) foreach (var y in o.Harita.yol) for (int i = 1; i < y.nokta.Length; i++) { Vector3 a = y.nokta[i - 1].V, b = y.nokta[i].V; for (float s = 0f; s < 1f; s += 0.34f) { var p = Vector3.Lerp(a, b, s); if (p.x < X0 || p.x > -X0 || p.z < Z0 || p.z > Z0 + Nz * G) continue; int k = H(p); yolda[k] = true; } }
        }

        void Yenile()
        {
            int sr = o.Engel.Surum * 1000 + (o.Asfalt != null ? o.Asfalt.Surum : 0); if (surum == sr) return; surum = sr; bellek.Clear();
            for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++) { int k = j * Nx + i; bedel[k] = o.Engel.Dolu(new Vector3(X0 + i * G, 0f, Z0 + j * G), 2.6f) ? Duvar : yolda[k] ? o.Asfalt != null && o.Asfalt.Var(new Vector3(X0 + i * G, 0f, Z0 + j * G)) ? 0.26f : 0.45f : taban[k]; }
            // Ray bir duvardır; yalnız yolun rayı kestiği yerde geçilir.
            foreach (var r in o.Insaat != null ? o.Insaat.RayYollari : new List<List<Vector3>>()) foreach (var n in r) for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { Vector3 p = n + new Vector3(dx, 0f, dz) * 2.2f; int k = H(p); if (bedel[k] < 60f) bedel[k] = 60f; }
            if (o.Insaat != null) foreach (var c in o.Insaat.Gecitler) for (float s = -9f; s <= 9f; s += 2f) { int k = H(c.yer + c.yon * s); if (bedel[k] < Duvar) bedel[k] = 0.5f; }
        }

        static int H(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.z - Z0) / G), 0, Nz - 1) * Nx + Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / G), 0, Nx - 1);

        void Koy(float f, int k) { yigin.Add((f, k)); int i = yigin.Count - 1; while (i > 0 && yigin[(i - 1) / 2].f > yigin[i].f) { var t = yigin[i]; yigin[i] = yigin[(i - 1) / 2]; yigin[(i - 1) / 2] = t; i = (i - 1) / 2; } }
        int Al() { int k = yigin[0].k; yigin[0] = yigin[yigin.Count - 1]; yigin.RemoveAt(yigin.Count - 1); int i = 0; for (;;) { int c = i * 2 + 1; if (c >= yigin.Count) break; if (c + 1 < yigin.Count && yigin[c + 1].f < yigin[c].f) c++; if (yigin[i].f <= yigin[c].f) break; var t = yigin[i]; yigin[i] = yigin[c]; yigin[c] = t; i = c; } return k; }

        /// <summary>Nokta bir binanın içindeyse en yakın boş yere, kapının önüne alır.</summary>
        Vector3 Bos(Vector3 p)
        {
            if (!o.Engel.Dolu(p, 2.6f)) return p;
            for (float r = 3f; r < 40f; r += 1.5f) for (int i = 0; i < 24; i++) { var q = p + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * r; if (!o.Engel.Dolu(q, 3f) && o.Yukseklik(q.x, q.z) > 0.5f) return q; }
            return p;
        }

        public List<Vector3> Bul(Vector3 a, Vector3 b)
        {
            Yenile(); a = Bos(a); b = Bos(b); int s = H(a), e = H(b); if (bellek.TryGetValue((s, e), out var hazir)) return hazir;
            for (int i = 0; i < g.Length; i++) { g[i] = float.MaxValue; once[i] = -1; bitti[i] = false; } yigin.Clear();
            int ex = e % Nx, ez = e / Nx; g[s] = 0f; Koy(0f, s);
            while (yigin.Count > 0)
            {
                int k = Al(); if (k == e) break; if (bitti[k]) continue; bitti[k] = true; int x = k % Nx, z = k / Nx;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz; if (dx == 0 && dz == 0 || nx < 0 || nz < 0 || nx >= Nx || nz >= Nz) continue; int n = nz * Nx + nx;
                    // Duvarın köşesini kesme.
                    if (dx != 0 && dz != 0 && (bedel[z * Nx + nx] >= Duvar || bedel[nz * Nx + x] >= Duvar) && bedel[k] < Duvar) continue;
                    float y = g[k] + (dx != 0 && dz != 0 ? 1.41f : 1f) * (bedel[k] + bedel[n]) * 0.5f; if (y >= g[n]) continue;
                    g[n] = y; once[n] = k; Koy(y + 0.4f * Mathf.Sqrt((nx - ex) * (nx - ex) + (nz - ez) * (nz - ez)), n);
                }
            }
            var l = new List<Vector3> { b }; for (int k = once[e]; k >= 0 && k != s; k = once[k]) l.Add(new Vector3(X0 + k % Nx * G, 0f, Z0 + k / Nx * G)); l.Add(a); l.Reverse();
            for (int tur = 0; tur < 4; tur++) for (int i = 1; i < l.Count - 1; i++) { var p = (l[i - 1] + l[i] * 2f + l[i + 1]) / 4f; if (!o.Engel.Dolu(p, 2f) || o.Engel.Dolu(l[i], 2f)) l[i] = p; }
            return bellek[(s, e)] = l;
        }

        /// <summary>Yolun u (0-1) oranındaki yeri ve yönü.</summary>
        public static Vector3 Yer(List<Vector3> yol, float u, out Vector3 yon)
        {
            float t = 0f; for (int i = 1; i < yol.Count; i++) t += Duz(yol[i] - yol[i - 1]); float s = Mathf.Clamp01(u) * t;
            for (int i = 1; i < yol.Count; i++) { float d = Duz(yol[i] - yol[i - 1]); if (s <= d || i == yol.Count - 1) { yon = yol[i] - yol[i - 1]; yon.y = 0f; yon = yon.sqrMagnitude < 0.001f ? Vector3.forward : yon.normalized; return Vector3.Lerp(yol[i - 1], yol[i], d < 0.01f ? 1f : s / d); } s -= d; }
            yon = Vector3.forward; return yol[yol.Count - 1];
        }
        /// <summary>Yolculuğun süre payını yol payına çevirir: asfaltta çok, toprakta az yol alınır.</summary>
        public float Zaman(List<Vector3> yol, float u, bool islak)
        {
            float t = 0f; var w = new float[yol.Count]; for (int i = 1; i < yol.Count; i++) { w[i] = Duz(yol[i] - yol[i - 1]) / o.Asfalt.Hiz((yol[i] + yol[i - 1]) / 2f, islak); t += w[i]; } float h = Mathf.Clamp01(u) * t, s = 0f, boy = Mathf.Max(0.01f, Boy(yol));
            for (int i = 1; i < yol.Count; i++) { float d = Duz(yol[i] - yol[i - 1]); if (h <= w[i]) return (s + d * (w[i] < 1e-4f ? 1f : h / w[i])) / boy; h -= w[i]; s += d; } return 1f;
        }
        public static float Boy(List<Vector3> yol) { float t = 0f; for (int i = 1; i < yol.Count; i++) t += Duz(yol[i] - yol[i - 1]); return t; }
        static float Duz(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
