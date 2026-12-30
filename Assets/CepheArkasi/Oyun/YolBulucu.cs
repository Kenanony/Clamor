using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Kamyon ve tankların evlere girmeden, suyu en dar yerden geçerek iki nokta arasında izleyeceği yolu bulur.</summary>
    public sealed class YolBulucu
    {
        const float G = 9f; const int Nx = 120, Nz = 90; const float X0 = -540f, Z0 = -400f;
        readonly OyunYoneticisi o; readonly float[] bedel = new float[Nx * Nz]; readonly Dictionary<(int, int), List<Vector3>> bellek = new Dictionary<(int, int), List<Vector3>>();

        public YolBulucu(OyunYoneticisi o)
        {
            this.o = o;
            for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++)
            {
                float x = X0 + i * G, z = Z0 + j * G, h = o.Yukseklik(x, z), e = Mathf.Max(Mathf.Abs(o.Yukseklik(x + 5f, z) - o.Yukseklik(x - 5f, z)), Mathf.Abs(o.Yukseklik(x, z + 5f) - o.Yukseklik(x, z - 5f))) / 10f;
                bedel[j * Nx + i] = 1f + e * 8f + (h < 0.5f ? 14f : 0f) + (o.Engel.EvVar(new Vector3(x, 0f, z), 3f) ? 60f : 0f);
            }
            if (o.Harita.rota != null) foreach (var y in o.Harita.rota) if (y.tur == "kamyon") foreach (var n in y.nokta) { int k = H(n.V); if (bedel[k] < 30f) bedel[k] = 0.45f; }
        }

        static int H(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.z - Z0) / G), 0, Nz - 1) * Nx + Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / G), 0, Nx - 1);

        /// <summary>Yeni bina kurulunca eski yollar unutulur.</summary>
        public void Kapat(Vector3 p, float r) { for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++) if (new Vector2(X0 + i * G - p.x, Z0 + j * G - p.z).magnitude < r) bedel[j * Nx + i] = Mathf.Max(bedel[j * Nx + i], 40f); bellek.Clear(); }

        public List<Vector3> Bul(Vector3 a, Vector3 b)
        {
            int s = H(a), e = H(b); if (bellek.TryGetValue((s, e), out var hazir)) return hazir;
            var g = new float[Nx * Nz]; var once = new int[Nx * Nz]; var bitti = new bool[Nx * Nz]; for (int i = 0; i < g.Length; i++) { g[i] = float.MaxValue; once[i] = -1; }
            var yigin = new List<(float f, int k)>(); void Koy(float f, int k) { yigin.Add((f, k)); int i = yigin.Count - 1; while (i > 0 && yigin[(i - 1) / 2].f > yigin[i].f) { var t = yigin[i]; yigin[i] = yigin[(i - 1) / 2]; yigin[(i - 1) / 2] = t; i = (i - 1) / 2; } }
            int Al() { int k = yigin[0].k; yigin[0] = yigin[yigin.Count - 1]; yigin.RemoveAt(yigin.Count - 1); int i = 0; for (;;) { int c = i * 2 + 1; if (c >= yigin.Count) break; if (c + 1 < yigin.Count && yigin[c + 1].f < yigin[c].f) c++; if (yigin[i].f <= yigin[c].f) break; var t = yigin[i]; yigin[i] = yigin[c]; yigin[c] = t; i = c; } return k; }
            int ex = e % Nx, ez = e / Nx; g[s] = 0f; Koy(0f, s);
            while (yigin.Count > 0)
            {
                int k = Al(); if (k == e) break; if (bitti[k]) continue; bitti[k] = true; int x = k % Nx, z = k / Nx;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz; if (dx == 0 && dz == 0 || nx < 0 || nz < 0 || nx >= Nx || nz >= Nz) continue; int n = nz * Nx + nx;
                    float y = g[k] + (dx != 0 && dz != 0 ? 1.41f : 1f) * (bedel[k] + bedel[n]) * 0.5f; if (y >= g[n]) continue;
                    g[n] = y; once[n] = k; Koy(y + 0.45f * Mathf.Sqrt((nx - ex) * (nx - ex) + (nz - ez) * (nz - ez)), n);
                }
            }
            var yol = new List<Vector3> { b }; for (int k = once[e]; k >= 0 && k != s; k = once[k]) yol.Add(new Vector3(X0 + k % Nx * G, 0f, Z0 + k / Nx * G)); yol.Add(a); yol.Reverse();
            for (int tur = 0; tur < 3; tur++) for (int i = 1; i < yol.Count - 1; i++) yol[i] = (yol[i - 1] + yol[i] * 2f + yol[i + 1]) / 4f;
            return bellek[(s, e)] = yol;
        }

        /// <summary>Yolun u (0-1) oranındaki yeri ve yönü.</summary>
        public static Vector3 Yer(List<Vector3> yol, float u, out Vector3 yon)
        {
            float t = 0f; for (int i = 1; i < yol.Count; i++) t += Duz(yol[i] - yol[i - 1]); float s = Mathf.Clamp01(u) * t;
            for (int i = 1; i < yol.Count; i++) { float d = Duz(yol[i] - yol[i - 1]); if (s <= d || i == yol.Count - 1) { yon = yol[i] - yol[i - 1]; yon.y = 0f; yon = yon.sqrMagnitude < 0.001f ? Vector3.forward : yon.normalized; return Vector3.Lerp(yol[i - 1], yol[i], d < 0.01f ? 1f : s / d); } s -= d; }
            yon = Vector3.forward; return yol[yol.Count - 1];
        }
        public static float Boy(List<Vector3> yol) { float t = 0f; for (int i = 1; i < yol.Count; i++) t += Duz(yol[i] - yol[i - 1]); return t; }
        static float Duz(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
