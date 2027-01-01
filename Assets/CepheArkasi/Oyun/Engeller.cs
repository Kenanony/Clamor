using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Haritadaki katı şeyler: evler, oyuncunun binaları, yollar ve ray. Kimse binanın içinden geçemez, yol üstüne bina kurulamaz.</summary>
    public sealed class Engeller
    {
        struct Nesne { public Vector2 yer; public float r; public GameObject g; }
        /// <summary>Yönlü taban dikdörtgeni; ust yapının tepesidir.</summary>
        public struct Kutu { public Vector3 yer, sag, ileri; public float x0, x1, z0, z1, ust; }

        const float A = 1.5f; const int Nx = 740, Nz = 840; const float X0 = -555f, Z0 = -835f;
        readonly byte[] dolu = new byte[Nx * Nz];
        readonly List<Nesne> evler = new List<Nesne>(), kucukler = new List<Nesne>(); readonly List<Kutu> tablalar = new List<Kutu>(); readonly Dictionary<Transform, Kutu> yapilar = new Dictionary<Transform, Kutu>(); readonly List<Kutu> sabit = new List<Kutu>();
        readonly Agaclar agac; readonly Otlar ot; readonly HaritaYolu[] yollar; readonly float[] yolUzak = new float[Nx * Nz];
        /// <summary>Katı şeyler her değiştiğinde artar.</summary>
        public int Surum { get; private set; }
        static readonly string[] Bina = { "ev", "ts", "iev", "kev", "kilise", "ahir", "hangar", "ambar", "kale", "siginak", "martello", "fener", "rihtim", "vinc", "iskele", "mendirek" }, Duz = { "rihtim", "mendirek", "iskele" }, Yumusak = { "vinc" };

        public Engeller(Terrain a, Agaclar agaclar, Otlar otlar, HaritaYolu[] yol)
        {
            agac = agaclar; ot = otlar; yollar = yol ?? new HaritaYolu[0];
            foreach (Transform grup in a.transform.parent)
            {
                if (grup.name == "Kopruler") { Tablalar(grup); continue; }
                if (grup == a.transform || grup.name == "Su" || grup.name == "Ufuk" || grup.name == "gemi" || grup.name == "lst" || grup.name == "zirhli" || grup.name == "bka" || grup.name.StartsWith("muhrip")) continue;
                bool bina = Var(Bina, grup.name), duz = Var(Duz, grup.name), kati = bina && !duz && !Var(Yumusak, grup.name);
                foreach (Transform t in grup)
                {
                    float r = 1.5f; if (bina) { var rn = t.GetComponentInChildren<Renderer>(); if (rn != null) r = Mathf.Min(rn.bounds.extents.x, rn.bounds.extents.z) + 1f; }
                    (bina ? evler : kucukler).Add(new Nesne { yer = new Vector2(t.position.x, t.position.z), r = r, g = t.gameObject });
                    if (!bina || !Olc(t, out var k)) continue; Carpistirici(t); if (duz) tablalar.Add(k); else if (kati) { sabit.Add(k); Boya(k, 1, 0.7f); }
                }
            }
            for (int i = 0; i < yolUzak.Length; i++) yolUzak[i] = 99f;
            foreach (var y in yollar) for (int i = 1; i < y.nokta.Length; i++) { Vector3 p = y.nokta[i - 1].V, q = y.nokta[i].V; float d = Vector3.Distance(p, q); for (float s = 0f; s < d; s += 1.5f) { Vector3 n = Vector3.Lerp(p, q, s / d); Yakinlar(n, 14f, (k, u) => yolUzak[k] = Mathf.Min(yolUzak[k], u - y.gen / 2f)); } }
        }

        /// <summary>Köprü, rıhtım ve iskelelerin üstünde yürünür; tabla yüksekliği (cm) parça adındadır.</summary>
        void Tablalar(Transform kok)
        {
            foreach (var r in kok.GetComponentsInChildren<MeshRenderer>())
            {
                int i = r.name.LastIndexOf("_D"); if (i < 0 || r.name.StartsWith("Yikik") || !float.TryParse(r.name.Substring(i + 2), out float cm)) continue; if (!Olc(r.transform, out var k)) continue; k.ust = cm / 100f;
                // Korkuluk ve usturmaça payı düşülür.
                float py = r.name.StartsWith("Kopru") ? 0.4f : 0.7f; if (k.x1 - k.x0 > k.z1 - k.z0) { k.z0 += py; k.z1 -= py; } else { k.x0 += py; k.x1 -= py; } tablalar.Add(k); if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>();
            }
        }

        /// <summary>Patlamanın içindeki kum torbası, tel, sandık ve ağaçlar parçalanır.</summary>
        public int Yik(Vector3 p, float r)
        {
            int n = 0; var q = new Vector2(p.x, p.z); foreach (var k in kucukler) if (k.g.activeSelf && (k.yer - q).sqrMagnitude < (r + 0.6f) * (r + 0.6f)) { k.g.SetActive(false); n++; }
            var l = new List<Vector3> { p }; agac.Temizle(l, r); ot.Temizle(l, r * 1.6f); return n;
        }

        /// <summary>Pist gibi sonradan açılan şerit: üstüne bina kurulamaz.</summary>
        public void YolEkle(List<Vector3> l, float gen) { foreach (var n in l) Yakinlar(n, gen, (k, u) => yolUzak[k] = Mathf.Min(yolUzak[k], u - gen / 2f)); }
        static bool Var(string[] l, string ad) { foreach (var b in l) if (ad.StartsWith(b)) return true; return false; }
        static int H(float x, float z) { int i = Mathf.RoundToInt((x - X0) / A), j = Mathf.RoundToInt((z - Z0) / A); return i < 0 || j < 0 || i >= Nx || j >= Nz ? -1 : j * Nx + i; }
        static void Yakinlar(Vector3 p, float r, System.Action<int, float> f)
        {
            int n = Mathf.CeilToInt(r / A), ci = Mathf.RoundToInt((p.x - X0) / A), cj = Mathf.RoundToInt((p.z - Z0) / A);
            for (int j = Mathf.Max(0, cj - n); j <= Mathf.Min(Nz - 1, cj + n); j++) for (int i = Mathf.Max(0, ci - n); i <= Mathf.Min(Nx - 1, ci + n); i++) { float dx = X0 + i * A - p.x, dz = Z0 + j * A - p.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d <= r) f(j * Nx + i, d); }
        }

        /// <summary>Nesnenin yere izdüşen yönlü kutusu; yalnız en ayrıntılı seviye ölçülür.</summary>
        public static bool Olc(Transform t, out Kutu c)
        {
            c = new Kutu { yer = t.position, sag = Vector3.ProjectOnPlane(t.right, Vector3.up).normalized, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f, ust = -1e9f }; if (c.sag.sqrMagnitude < 0.5f) return false; c.ileri = Vector3.Cross(c.sag, Vector3.up); bool var = false;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue; var = true; var b = r.localBounds;
                for (int i = 0; i < 8; i++) { Vector3 p = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1))) - c.yer; float x = Vector3.Dot(p, c.sag), z = Vector3.Dot(p, c.ileri); c.x0 = Mathf.Min(c.x0, x); c.x1 = Mathf.Max(c.x1, x); c.z0 = Mathf.Min(c.z0, z); c.z1 = Mathf.Max(c.z1, z); c.ust = Mathf.Max(c.ust, p.y + c.yer.y); }
            }
            return var;
        }

        /// <summary>Gerçek çarpışma kutusu (BoxCollider): fizik ve ışın sorguları da binayı görür.</summary>
        public static void Carpistirici(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2") || r.GetComponent<Collider>() != null) continue; var b = r.gameObject.AddComponent<BoxCollider>(); b.center = r.localBounds.center; b.size = r.localBounds.size; }
        }

        static bool Icinde(in Kutu c, float x, float z, float pay) { Vector3 p = new Vector3(x - c.yer.x, 0f, z - c.yer.z); float a = Vector3.Dot(p, c.sag), b = Vector3.Dot(p, c.ileri); return a > c.x0 - pay && a < c.x1 + pay && b > c.z0 - pay && b < c.z1 + pay; }
        void Boya(in Kutu c, byte v, float pay)
        {
            var k = c; Vector3 o = c.yer + c.sag * (c.x0 + c.x1) / 2f + c.ileri * (c.z0 + c.z1) / 2f; float r = new Vector2(c.x1 - c.x0, c.z1 - c.z0).magnitude / 2f + pay + A;
            Yakinlar(o, r, (h, _) => { if (Icinde(k, X0 + h % Nx * A, Z0 + h / Nx * A, pay)) dolu[h] = v; });
        }

        // ---------------- Oyuncunun binaları ----------------

        public void YapiEkle(Transform t) { if (!Olc(t, out var k)) return; Carpistirici(t); yapilar[t] = k; Boya(k, 2, 0.7f); Surum++; }
        public void YapiSil(Transform t) { if (!yapilar.TryGetValue(t, out var k)) return; yapilar.Remove(t); Boya(k, 0, 1.5f); foreach (var s in yapilar.Values) Boya(s, 2, 0.7f); foreach (var s in sabit) Boya(s, 1, 0.7f); Surum++; }
        public void RayDegisti() => Surum++;

        /// <summary>Oyuncunun bir binası bu noktaya pay kadar yakın mı (gerçek taban ölçüsüyle).</summary>
        public bool Yapida(Vector3 p, float pay) { foreach (var k in yapilar.Values) if (Icinde(k, p.x, p.z, pay)) return true; return false; }
        public bool BuYapida(Transform t, Vector3 p) => yapilar.TryGetValue(t, out var k) && Icinde(k, p.x, p.z, 0f);
        /// <summary>Uçaksavar gibi küçük, sonradan konan engeller.</summary>
        public void Nokta(Vector3 p, float r, bool koy) => Yakinlar(p, r, (h, _) => { if (koy) { if (dolu[h] == 0) dolu[h] = 3; } else if (dolu[h] == 3) dolu[h] = 0; });

        // ---------------- Sorgular ----------------

        public bool Dolu(float x, float z) { int h = H(x, z); return h >= 0 && dolu[h] != 0; }
        /// <summary>Yalnız haritanın kendi evleri; oyuncunun fabrikası ve istasyonu sayılmaz, ray onlara bağlanır.</summary>
        public bool Ev(Vector3 p, float r) { for (int i = 0; i < 9; i++) { float a = i * 0.785f, q = i == 8 ? 0f : r; int h = H(p.x + Mathf.Cos(a) * q, p.z + Mathf.Sin(a) * q); if (h >= 0 && dolu[h] == 1) return true; } return false; }
        public bool Dolu(Vector3 p, float r)
        {
            if (Dolu(p.x, p.z)) return true; for (int i = 0; i < 8; i++) { float a = i * 0.785f; if (Dolu(p.x + Mathf.Cos(a) * r, p.z + Mathf.Sin(a) * r)) return true; }
            return r > 3f && Dolu(p, r * 0.5f);
        }
        public bool Acik(Vector3 a, Vector3 b, float r) { float d = new Vector2(b.x - a.x, b.z - a.z).magnitude; for (float s = 0f; s <= d; s += 1.5f) if (Dolu(Vector3.Lerp(a, b, d < 0.01f ? 0f : s / d), r)) return false; return true; }
        /// <summary>En yakın yolun kenarına uzaklık; yolun içindeyse eksi.</summary>
        public float YolaUzaklik(float x, float z) { int h = H(x, z); return h < 0 ? 99f : yolUzak[h]; }

        /// <summary>İstenen adım bir binaya giriyorsa duvar boyunca kaydırır. taraf aynı yöne dönmeyi sürdürmek içindir.</summary>
        public Vector3 Kay(Vector3 p, Vector3 yon, float adim, float r, ref int taraf)
        {
            if (Dolu(p, r * 0.6f) || !Dolu(p + yon * (adim + r), r * 0.6f) && !Dolu(p + yon * adim, r)) { taraf = 0; return yon; }
            for (int i = 1; i <= 9; i++) for (int s = 0; s < 2; s++)
            {
                int t = taraf != 0 ? (s == 0 ? taraf : -taraf) : (s == 0 ? 1 : -1); if (taraf != 0 && s == 1 && i < 7) continue;
                Vector3 y = Quaternion.Euler(0f, t * i * 17f, 0f) * yon; if (Dolu(p + y * (adim + r), r * 0.6f) || Dolu(p + y * adim, r)) continue; taraf = t; return y;
            }
            return Vector3.zero;
        }

        public float Ust(float x, float z, float zemin)
        {
            foreach (var c in tablalar) { if (Mathf.Abs(x - c.yer.x) + Mathf.Abs(z - c.yer.z) > 90f) continue; if (c.ust > zemin && c.ust < zemin + 9f && Icinde(c, x, z, 0f)) zemin = c.ust; }
            return zemin;
        }

        public bool EvVar(Vector3 p, float r)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var e in evler) { float d = e.r + r; if ((e.yer - q).sqrMagnitude < d * d) return true; }
            return false;
        }

        public void OtSil(List<Vector3> n, float r) => ot.Temizle(n, r);
        public void Temizle(List<Vector3> noktalar, float r)
        {
            foreach (var k in kucukler) if (k.g.activeSelf) foreach (var n in noktalar) if ((k.yer - new Vector2(n.x, n.z)).sqrMagnitude < (r + k.r) * (r + k.r)) { k.g.SetActive(false); break; }
            agac.Temizle(noktalar, r + 2f); ot.Temizle(noktalar, r);
        }
    }
}
