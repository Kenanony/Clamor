using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Uçakların uçuşu: pistten kalkış, yatarak dönüş, siperlere alçak dalış, bomba bırakma, önleme, düşüş ve iniş.</summary>
    public sealed class Ucaklar : MonoBehaviour
    {
        enum Kip { Park, Gorev, Tur, Dalis, Donus, Dusus }

        /// <summary>Zamanı belli bir uçuş yolu. a ve d hızlanma ve yavaşlama paylarıdır.</summary>
        sealed class Rota
        {
            readonly List<Vector3> p = new List<Vector3>(); readonly List<float> l = new List<float>(); public readonly List<float> dugum = new List<float>(); public float sure = 1f, t; float a, d;
            public float Boy => l[l.Count - 1]; public float U => Mathf.Clamp01(t / sure); public bool Bitti => t >= sure;

            public static Rota Yap(List<Vector3> k, Vector3 yon, float sure, float a, float d)
            {
                var r = new Rota { a = a, d = d }; r.p.Add(k[0]); r.l.Add(0f); r.dugum.Add(0f);
                for (int i = 0; i < k.Count - 1; i++)
                {
                    Vector3 p0 = k[i], p1 = k[i + 1]; float u = (p1 - p0).magnitude; if (u < 0.05f) { r.dugum.Add(r.l[r.l.Count - 1]); continue; }
                    Vector3 m0 = i == 0 ? (yon.sqrMagnitude > 0.1f ? yon.normalized * u : p1 - p0) : Teget(k, i) * u, m1 = i == k.Count - 2 ? (p1 - p0) : Teget(k, i + 1) * u; int n = Mathf.Clamp(Mathf.CeilToInt(u / 3f), 4, 60);
                    for (int s = 1; s <= n; s++) { float x = s / (float)n, x2 = x * x, x3 = x2 * x; Vector3 q = (2f * x3 - 3f * x2 + 1f) * p0 + (x3 - 2f * x2 + x) * m0 + (3f * x2 - 2f * x3) * p1 + (x3 - x2) * m1; r.l.Add(r.l[r.l.Count - 1] + (q - r.p[r.p.Count - 1]).magnitude); r.p.Add(q); }
                    r.dugum.Add(r.l[r.l.Count - 1]);
                }
                if (r.p.Count < 2) { r.p.Add(k[0] + yon * 0.1f); r.l.Add(0.1f); }
                r.sure = Mathf.Max(0.2f, sure); return r;
            }
            static Vector3 Teget(List<Vector3> k, int i) { Vector3 a = (k[i] - k[i - 1]).normalized + (k[i + 1] - k[i]).normalized; return a.sqrMagnitude < 0.01f ? (k[i + 1] - k[i]).normalized : a.normalized; }
            float Yol(float u) { float v = 1f / (1f - a / 2f - d / 2f); return u < a ? v * u * u / (2f * a) : u <= 1f - d ? v * (u - a / 2f) : 1f - v * (1f - u) * (1f - u) / (2f * Mathf.Max(d, 1e-4f)); }
            public Vector3 Yer(float zaman) => Nokta(Yol(Mathf.Clamp01(zaman / sure)) * Boy);
            public Vector3 Nokta(float s) { s = Mathf.Clamp(s, 0f, Boy); int a = 0, b = l.Count - 1; while (b - a > 1) { int c = (a + b) / 2; if (l[c] <= s) a = c; else b = c; } return Vector3.Lerp(p[a], p[b], (s - l[a]) / Mathf.Max(1e-4f, l[b] - l[a])); }
            public float Gidilen => Yol(U) * Boy;
            public Vector3 Yon(float s) { Vector3 v = Nokta(s + 1.5f) - Nokta(s - 1.5f); return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
        }

        sealed class Ucak { public Transform t; public Rota r; public Kip kip; public float yatis, aci, ates, hiz, kalkis = -1f, inis = 1e9f; public Vector3 yon = Vector3.forward, bombaYer, bombaHiz, dalisHedef; public bool bomba, birakti, yerde = true; public int tur, hedef = -1; public Quaternion parkYonu; public Vector3 park; }
        sealed class Kol { public Dalga d; public readonly Ucak[] u = new Ucak[3]; public Vector3 hedef, yon; public float s, donus; public bool vurdu, birakti; }
        sealed class Bomba { public Transform t; public Vector3 a, v; public float s, sure, h; public bool patlar; }

        OyunYoneticisi o; Birlikler birlik; Mesh bombaAg; Material bombaMal; Vector3 pistA, pistB, pistYon; const float PistBoy = 118f, PistEn = 13f;
        readonly Dictionary<Filo, List<Ucak>> filolar = new Dictionary<Filo, List<Ucak>>(); readonly Dictionary<Bombaci, Ucak> bombacilar = new Dictionary<Bombaci, Ucak>();
        readonly List<Kol> kollar = new List<Kol>(); readonly List<Ucak> dusen = new List<Ucak>(); readonly List<Bomba> bombalar = new List<Bomba>(); readonly List<object> sil = new List<object>();
        public Vector3? Yeri(Filo f, int k) => filolar.TryGetValue(f, out var l) && k < l.Count && l[k].t != null ? l[k].t.position : (Vector3?)null;
        public Vector3? Yeri(Bombaci b) => bombacilar.TryGetValue(b, out var u) && u.t != null ? u.t.position : (Vector3?)null;
        public bool Havada(Filo f, int k) => filolar.TryGetValue(f, out var l) && k < l.Count && !l[k].yerde;
        public bool Havada(Bombaci b) => bombacilar.TryGetValue(b, out var u) && !u.yerde;
        public void Dusmanlar(List<Vector3> l) { foreach (var k in kollar) foreach (var u in k.u) if (u != null && u.t != null) l.Add(u.t.position); }
        /// <summary>Deneme kamerasının izleyeceği uçaklar.</summary>
        public Transform Izle(string ne)
        {
            if (ne == "avci") { foreach (var l in filolar.Values) foreach (var u in l) if (!u.yerde) return u.t; return null; }
            if (ne == "dalis") { foreach (var l in filolar.Values) foreach (var u in l) if (u.kip == Kip.Dalis && u.r.U > 0.25f && u.r.U < 0.45f) return u.t; return null; }
            if (ne == "bombaci") { foreach (var u in bombacilar.Values) if (!u.yerde || u.kip != Kip.Park) return u.t; return null; }
            if (ne == "dusen") return dusen.Count > 0 ? dusen[0].t : null; if (ne == "dusman") return kollar.Count > 0 ? kollar[0].u[0].t : null; return null;
        }

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); birlik = GetComponent<Birlikler>(); PistKur();
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule); bombaAg = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); bombaMal = o.varliklar.levha;
            o.Mac.DalgaVurdu += Vuruldu;
            o.Mac.BombaVurdu += b => { if (b >= o.Mac.Bolgeler.Length) return; o.Bolge(b, out var y, out var q); StartCoroutine(BombaSirasi(y, q)); };
            o.Mac.TankVuruldu += b => { if (b < 0 || b >= o.Mac.Bolgeler.Length) return; o.Bolge(b, out var y, out var q); Vector3 v = o.Zemin(y + q * new Vector3(Random.Range(-12f, 12f), 0f, 28f)); v.y = Mathf.Max(0f, v.y); o.Efekt?.Patlama(v, 1f, false); o.Efekt?.Yangin(v, 10f); o.Ses?.Yerde("patlama", v, 0.7f); };
            o.Mac.DusmanDeposuVuruldu += _ => { Vector3 p = o.Zemin(o.Harita.dusmanDepo.V); for (int i = 0; i < 5; i++) { Vector3 v = p + new Vector3(Random.Range(-28f, 28f), 0f, Random.Range(-14f, 14f)); v.y = Mathf.Max(0f, o.Yukseklik(v.x, v.z)); o.Efekt?.Patlama(v, 1.4f); } o.Efekt?.Yangin(p, 25f); o.Ses?.Yerde("patlama", p, 1f); };
        }

        System.Collections.IEnumerator BombaSirasi(Vector3 y, Quaternion q)
        {
            for (int i = 0; i < 6; i++) { Vector3 v = o.Zemin(y + q * new Vector3(Random.Range(-7f, 7f), 0f, (o.Mac.Ayar.Cikarma ? 7f : 16f) + (o.Mac.Ayar.Cikarma ? -i * 3.4f : i * 5f))); v.y = Mathf.Max(0f, v.y); o.Efekt?.Patlama(v, 1.35f); if (i % 2 == 0) o.Ses?.Yerde("patlama", v, 0.9f); yield return new WaitForSeconds(0.14f); }
        }

        void Vuruldu(int hedef, int koruma, float hasar)
        {
            Vector3 p = o.HedefYeri(hedef);
            // Koruma varsa vurulan bombardıman uçakları gerçekten düşer.
            foreach (var k in kollar) if (k.d.Hedef == hedef && !k.vurdu) { int n0 = koruma <= 0 ? 0 : koruma == 1 ? 1 : 2; for (int j = 0; j < n0; j++) Dusur(k.u[j]); }
            if (hasar <= 0f) { o.Ses?.Yerde("ucaksavar", p, 0.8f); return; }
            int n = hasar >= 1f ? 7 : 3;
            for (int i = 0; i < n; i++) { Vector3 v = p + new Vector3(Random.Range(-22f, 22f), 0f, Random.Range(-22f, 22f)); v.y = Mathf.Max(0f, o.Yukseklik(v.x, v.z)); o.Efekt?.Patlama(v, Random.Range(0.9f, 1.6f)); }
            o.Efekt?.Yangin(p, 18f * hasar); o.Ses?.Yerde("patlama", p, 1f);
        }

        // ---------------- Pist ----------------

        void PistKur()
        {
            Vector3 m = o.Harita.meydan.V, orta = m + new Vector3(30f, 0f, -7f); float en = 1e9f;
            for (int a = 0; a < 12; a++) for (float x = -80f; x <= 140f; x += 10f) for (float z = -70f; z <= 70f; z += 10f)
            {
                Vector3 y = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward, c = m + new Vector3(x, 0f, z), s = Vector3.Cross(Vector3.up, y); float puan = (c - orta).magnitude * 0.12f, h0 = 0f; bool ol = true;
                for (int i = -6; i <= 6 && ol; i++) for (int e = -1; e <= 1 && ol; e++)
                {
                    Vector3 p = c + y * (i * PistBoy / 12f) + s * (e * 8f); float h = o.Yukseklik(p.x, p.z);
                    if (h < 1.2f || p.z < -385f || p.z > -150f || Mathf.Abs(p.x) > 500f || o.Engel.Dolu(p, 6f) || o.Engel.YolaUzaklik(p.x, p.z) < 4f || p.x > m.x - 2f && p.x < m.x + 62f && p.z > m.z - 36f && p.z < m.z + 21f) ol = false;
                    if (i > -6) puan += Mathf.Abs(h - h0) * (e == 0 ? 2.2f : 0.7f); h0 = h;
                }
                if (ol && puan < en) { en = puan; pistYon = y; pistA = c - y * PistBoy / 2f; pistB = c + y * PistBoy / 2f; }
            }
            if (en > 1e8f) { pistYon = Vector3.right; pistA = m + new Vector3(0f, 0f, 27f); pistB = pistA + pistYon * PistBoy; o.Zemin(pistA); }
            else
            {
                // Pistin yanındaki yatağa kurulacak maden engellenmesin diye yalnız pist şeridi ayrılır; kısa ucu parka yakın olan taraf başlangıçtır.
                Vector3 pr = Park(0, 1); if (Mathf.Abs(pistYon.z) > 0.2f ? pistYon.z < 0f : (pistB - pr).sqrMagnitude < (pistA - pr).sqrMagnitude) { var t = pistA; pistA = pistB; pistB = t; pistYon = -pistYon; }
                float ha = Ort(pistA, pistYon), hb = Ort(pistB, -pistYon); var c = new List<Vector3> { pistA - pistYon * 8f, pistB + pistYon * 8f }; o.Engel.Temizle(Ara(c), 10f);
                o.Isle(c, PistEn, (d, s, e) => e < 0.6f ? e : Mathf.Lerp(Mathf.Lerp(ha, hb, s / (PistBoy + 16f)), e, Mathf.SmoothStep(0f, 1f, (d - 8f) / (PistEn - 8f))));
                o.Engel.YolEkle(Ara(c), 16f); o.KabartiKapat(c, 8.5f);
            }
            pistA = o.Zemin(pistA); pistB = o.Zemin(pistB);
            // Sıkışmış toprak şerit, iki yanında beyaz işaretler.
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var u = new List<int>(); Vector3 sg = Vector3.Cross(Vector3.up, pistYon); int n = 40;
            for (int i = 0; i <= n; i++) for (int e = 0; e <= 6; e++) { float yy = Mathf.Lerp(-5f, PistBoy + 5f, i / (float)n), xx = (e - 3) * 2.1f + Mathf.Sin(i * 2.3f + e) * (e == 0 || e == 6 ? 0.5f : 0f); var p = o.Zemin(pistA + pistYon * yy + sg * xx); p.y += 0.06f; v.Add(p); uv.Add(new Vector2(xx / 6f + 0.3f * Mathf.Sin(yy * 0.05f), yy / 6f)); if (i < n && e < 6) { int q = i * 7 + e; u.AddRange(new[] { q, q + 7, q + 1, q + 1, q + 7, q + 8 }); } }
            var ag = new Mesh { name = "Pist" }; ag.SetVertices(v); ag.SetUVs(0, uv); ag.SetTriangles(u, 0); ag.RecalculateNormals(); ag.RecalculateBounds(); var g = new GameObject("Pist"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = ag; g.AddComponent<MeshRenderer>().sharedMaterial = PistMal();
            for (int i = 0; i <= 6; i++) foreach (int s in new[] { -1, 1 }) { var k = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(k.GetComponent<Collider>()); k.transform.SetParent(g.transform, false); k.transform.SetPositionAndRotation(o.Zemin(pistA + pistYon * (i * PistBoy / 6f) + sg * (s * 7.4f)) + Vector3.up * 0.12f, Quaternion.LookRotation(pistYon)); k.transform.localScale = new Vector3(0.35f, 0.25f, 2.6f); k.GetComponent<Renderer>().sharedMaterial = o.varliklar.levha; }
        }
        /// <summary>Silindirlenmiş toprak: kesekleri küçük, rengi çevresine yakın.</summary>
        Material PistMal() { var m = new Material(o.varliklar.pist); m.SetColor("_BaseColor", m.GetColor("_BaseColor") * new Color(0.80f, 0.82f, 0.84f, 1f)); if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.3f); if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.25f); return m; }
        float Ort(Vector3 p, Vector3 y) { float h = 0f; for (int i = 0; i < 5; i++) { var q = p + y * (i * 7f); h += o.Yukseklik(q.x, q.z) / 5f; } return h; }
        static List<Vector3> Ara(List<Vector3> c) { var l = new List<Vector3>(); for (int i = 0; i <= 45; i++) l.Add(Vector3.Lerp(c[0], c[1], i / 45f)); return l; }
        Vector3 Park(int filo, int k) { var y = o.Harita.meydan; return o.Zemin(y.x + 8f + k * 15f, y.z + (filo == 0 ? 13f : filo == 1 ? -7f : -27f)); }

        // ---------------- Yollar ----------------

        Vector3 Hava(Vector3 p, float h) { p.y = Mathf.Max(0f, Mathf.Max(o.Yukseklik(p.x, p.z), o.Yukseklik(p.x + 14f, p.z), o.Yukseklik(p.x - 14f, p.z))) + h; return p; }
        static Vector3 Duz(Vector3 v) { v.y = 0f; return v; }
        static float DunyaSaniye(float saat) => saat * 40f;

        /// <summary>Parktan piste, pistte hızlanma, tırmanış.</summary>
        void Kalkis(Ucak u, List<Vector3> k)
        {
            k.Add(u.t.position); if (!u.yerde) return;
            k.Add(o.Zemin(pistA - pistYon * 1f)); k.Add(o.Zemin(pistA + pistYon * 14f)); k.Add(o.Zemin(pistA + pistYon * PistBoy * 0.45f)); k.Add(o.Zemin(pistA + pistYon * PistBoy * 0.75f)); k.Add(Hava(pistB + pistYon * 25f, 13f)); k.Add(Hava(pistB + pistYon * 80f, 36f));
        }
        void Uc(Ucak u, List<Vector3> k, float sure, float a, float d, Kip kip) { u.r = Rota.Yap(k, u.yerde ? Duz(u.t.forward) : u.yon, sure, a, d); u.kip = kip; u.kalkis = u.yerde && kip != Kip.Donus && u.r.dugum.Count > 4 ? u.r.dugum[4] : -1f; u.inis = 1e9f; }

        void Eve(Ucak u)
        {
            var k = new List<Vector3> { u.t.position }; Vector3 giris = Hava(pistA - pistYon * 150f, 40f), sg = Vector3.Cross(Vector3.up, pistYon), fark = Duz(u.t.position - giris); float yan = Vector3.Dot(fark, sg) > 0f ? 1f : -1f;
            // Piste karşıdan gelmiyorsa önce yanından geçip döner.
            if (Vector3.Dot(Duz(pistA - u.t.position).normalized, pistYon) < 0.5f) { k.Add(Hava(pistA + sg * (yan * 95f), 55f)); k.Add(Hava(pistA - pistYon * 110f + sg * (yan * 85f), 48f)); k.Add(Hava(pistA - pistYon * 165f + sg * (yan * 30f), 42f)); }
            k.Add(Hava(pistA - pistYon * 105f, 25f)); k.Add(Hava(pistA - pistYon * 40f, 9f)); k.Add(o.Zemin(pistA + pistYon * 14f)); k.Add(o.Zemin(pistA + pistYon * PistBoy * 0.5f)); k.Add(o.Zemin(pistA + pistYon * PistBoy * 0.72f));
            float b = 0f; for (int i = 1; i < k.Count; i++) b += (k[i] - k[i - 1]).magnitude; Uc(u, k, b / 34f, 0f, 0.24f, Kip.Donus); u.tur = 0; u.inis = u.r.dugum[u.r.dugum.Count - 3];
        }

        // ---------------- Her kare ----------------

        void LateUpdate()
        {
            var m = o.Mac; float dt = o.Akiyor ? Time.deltaTime * o.Hiz : 0f;
            foreach (var f in filolar) if (!m.Filolar.Contains(f.Key)) sil.Add(f.Key); foreach (Filo f in sil) { foreach (var u in filolar[f]) Yok(u); filolar.Remove(f); } sil.Clear();
            for (int i = 0; i < m.Filolar.Count; i++)
            {
                var f = m.Filolar[i]; if (!filolar.TryGetValue(f, out var l)) l = filolar[f] = new List<Ucak>();
                while (l.Count < f.Ucak) { int bos = 0; while (l.Exists(x => (x.park - Park(i, bos)).sqrMagnitude < 4f)) bos++; l.Add(Yeni(o.Dost.avci, Park(i, bos))); }
                while (l.Count > f.Ucak) { var u = l.Find(x => !x.yerde) ?? l[l.Count - 1]; l.Remove(u); if (u.yerde) Yok(u); else Dusur(u); }
                for (int k = 0; k < l.Count; k++) Avci(f, l[k], k, dt);
            }
            foreach (var b in bombacilar) if (!m.Bombacilar.Contains(b.Key)) sil.Add(b.Key); foreach (Bombaci b in sil) { var u = bombacilar[b]; bombacilar.Remove(b); if (u.yerde) Yok(u); else Dusur(u); } sil.Clear();
            foreach (var b in m.Bombacilar) { if (!bombacilar.TryGetValue(b, out var u)) { int bos = 0; bool dolu; do { dolu = false; foreach (var x in bombacilar.Values) if ((x.park - Park(2, bos)).sqrMagnitude < 4f) { dolu = true; bos++; break; } } while (dolu); u = bombacilar[b] = Yeni(o.Dost.bombardiman, Park(2, bos)); } BombaUcagi(b, u, dt); }
            Dalgalar(dt); Dusenler(dt); Bombalar(dt);
        }

        Ucak Yeni(GameObject p, Vector3 park) { var u = new Ucak { park = park, parkYonu = Quaternion.Euler(0f, 14f, 0f) }; u.t = Instantiate(p, transform).transform; u.t.SetPositionAndRotation(park, u.parkYonu); u.yon = u.t.forward; return u; }
        void Yok(Ucak u) { pervaneler.Remove(u.t); Destroy(u.t.gameObject); }

        void Avci(Filo f, Ucak u, int k, float dt)
        {
            var m = o.Mac; bool gorev = f.Gorev == FiloGorevi.Devriye && m.UcakKalkabilir && m.Durum == MacDurumu.Savas, baskin = f.Gorev == FiloGorevi.Baskin;
            if (baskin)
            {
                if (u.kip != Kip.Gorev || u.hedef != 99)
                {
                    var l = new List<Vector3>(); Kalkis(u, l); Vector3 b = o.Harita.dusmanDepo.V, s = l[l.Count - 1], y = Duz(b - s).normalized, sg = Vector3.Cross(Vector3.up, y); float x = (k - 1.5f) * 15f;
                    l.Add(Hava(Vector3.Lerp(s, b, 0.4f) + sg * x, 80f + k * 4f)); l.Add(Hava(Vector3.Lerp(s, b, 0.75f) + sg * x, 75f + k * 4f)); l.Add(Hava(b - y * 60f + sg * x, 40f)); l.Add(Hava(b + sg * x, 22f)); Uc(u, l, DunyaSaniye(f.KalanSaat), u.yerde ? 0.16f : 0f, 0f, Kip.Gorev); u.hedef = 99;
                    if (k == 0) o.Ses?.Yerde("ucak", u.t.position, 0.7f);
                }
                u.r.t = Mathf.Max(u.r.t, u.r.sure - DunyaSaniye(f.KalanSaat)); if (u.r.U > 0.9f) Tara(u, u.t.position + u.yon * 70f, dt);
            }
            else if (gorev)
            {
                Vector3 c = o.HedefYeri(f.Hedef); bool cephe = f.Hedef >= Hedef.Cephe;
                if (u.kip == Kip.Park || u.kip == Kip.Donus && !u.yerde || u.hedef != f.Hedef) { if (u.kip == Kip.Donus && u.yerde) { } else { u.hedef = f.Hedef; var l = new List<Vector3>(); Kalkis(u, l); if (u.yerde && u.kip == Kip.Park && k > 0) u.ates = k * 1.2f; TureGir(u, l, c, k); } }
                else if (u.r.Bitti)
                {
                    if (u.kip == Kip.Gorev || u.kip == Kip.Dalis) u.kip = Kip.Tur; u.tur++; Kol dk = null; foreach (var q in kollar) if (!q.vurdu && q.d.Hedef == f.Hedef && (q.u[0].t.position - c).magnitude < 330f) dk = q;
                    if (dk != null) { var h = dk.u[k % 3]; Vector3 ileri = h.t.position + dk.yon * 70f; Uc(u, new List<Vector3> { u.t.position, ileri + Vector3.up * 14f, ileri + dk.yon * 60f - Vector3.up * 14f + Vector3.Cross(Vector3.up, dk.yon) * (k % 2 == 0 ? 45f : -45f) }, 5f, 0f, 0f, Kip.Dalis); u.dalisHedef = Vector3.zero; }
                    else if (cephe && u.tur % 3 == k % 3 && birlik.HedefNoktasi(f.Hedef - Hedef.Cephe, true, out var hd)) Dal(u, hd, c);
                    else TureGir(u, new List<Vector3> { u.t.position }, c, k);
                }
                if (u.kip == Kip.Dalis) { if (u.dalisHedef != Vector3.zero) { Vector3 e = u.dalisHedef - u.t.position; if (Vector3.Dot(e.normalized, u.yon) > 0.86f && e.magnitude < 125f && e.magnitude > 22f) Tara(u, u.dalisHedef, dt); } else foreach (var q in kollar) if (!q.vurdu) foreach (var h in q.u) { Vector3 e = h.t.position - u.t.position; if (e.magnitude < 110f && Vector3.Dot(e.normalized, u.yon) > 0.8f) { Tara(u, h.t.position, dt); break; } } }
            }
            else Don(u);
            Ilerle(u, dt);
        }

        void TureGir(Ucak u, List<Vector3> l, Vector3 c, int k)
        {
            Vector3 s = l[l.Count - 1], e = Duz(s - c); float r = 92f + k * 7f, h = 58f + k * 4f, a = Mathf.Atan2(e.z, e.x); bool uzak = e.magnitude > r * 1.7f;
            if (uzak) { a += 0.55f; l.Add(Hava(Vector3.Lerp(s, c, 0.45f), h)); } for (int i = uzak ? 0 : 1; i <= 3; i++) l.Add(Hava(c + new Vector3(Mathf.Cos(a + i * 0.62f), 0f, Mathf.Sin(a + i * 0.62f)) * r, h));
            float b = 0f; for (int i = 1; i < l.Count; i++) b += (l[i] - l[i - 1]).magnitude; Uc(u, l, b / 36f + (u.yerde ? 2.5f : 0f), u.yerde ? 0.3f : 0f, 0f, u.yerde || uzak ? Kip.Gorev : Kip.Tur);
        }

        /// <summary>Siperlere alçak dalış: hedefe doğrulur, ateş ederek üstünden geçer, sertçe tırmanır.</summary>
        void Dal(Ucak u, Vector3 h, Vector3 c)
        {
            Vector3 g = Duz(h - u.t.position); float uz = g.magnitude; Vector3 y = g.normalized, sg = Vector3.Cross(Vector3.up, y); var l = new List<Vector3> { u.t.position };
            if (uz < 95f || Vector3.Dot(y, u.yon) < 0f) { y = Duz(u.yon).normalized; Vector3 geri = u.t.position + y * 70f; l.Add(Hava(geri, 66f)); sg = Vector3.Cross(Vector3.up, y); float yn = Vector3.Dot(h - geri, sg) > 0f ? 1f : -1f; l.Add(Hava(geri + y * 25f + sg * (yn * 62f), 68f)); y = Duz(h - l[l.Count - 1]).normalized; }
            l.Add(Hava(h - y * 62f, 32f)); l.Add(Hava(h - y * 12f, 14f)); l.Add(Hava(h + y * 45f, 22f)); l.Add(Hava(h + y * 110f, 58f)); float b = 0f; for (int i = 1; i < l.Count; i++) b += (l[i] - l[i - 1]).magnitude; Uc(u, l, b / 42f, 0f, 0f, Kip.Dalis); u.dalisHedef = h; o.Ses?.Yerde("ucak", u.t.position, 0.45f);
        }

        void Tara(Ucak u, Vector3 h, float dt)
        {
            u.ates -= dt; if (u.ates > 0f || dt <= 0f) return; u.ates = 0.09f; Vector3 sg = u.t.right * 1.6f, sap = Random.insideUnitSphere * 5f; sap.y *= 0.1f; Vector3 b = h + sap; bool yer = b.y < o.Yukseklik(b.x, b.z) + 5f; if (yer) b = o.Zemin(b);
            o.Efekt?.Atis(u.t.position + sg + u.yon * 3f, b); o.Efekt?.Atis(u.t.position - sg + u.yon * 3f, b + sg); if (yer) { if (b.y < 0.1f) o.Efekt?.Sicrat(new Vector3(b.x, 0f, b.z)); else o.Efekt?.YolTozu(b, false); } if (Random.value < 0.22f) o.Ses?.Yerde("makineli", u.t.position, 0.5f);
        }

        void Don(Ucak u)
        {
            if (u.kip == Kip.Park) { if (u.hedef != -1) u.hedef = -1; return; }
            if (u.kip != Kip.Donus) { u.hedef = -1; if (u.yerde) { ParkaGit(u); return; } Eve(u); return; }
            if (!u.r.Bitti) return; if (u.tur == 0) ParkaGit(u); else { u.kip = Kip.Park; u.yerde = true; u.r = null; u.hedef = -1; u.yatis = 0f; }
        }
        void ParkaGit(Ucak u) { var k = new List<Vector3> { u.t.position }; Vector3 y = u.parkYonu * Vector3.forward, f = u.park - u.t.position; k.Add(o.Zemin(u.t.position + u.t.forward * 7f + f.normalized * 5f)); k.Add(o.Zemin(u.park - y * 9f)); k.Add(u.park); float b = 0f; for (int i = 1; i < k.Count; i++) b += (k[i] - k[i - 1]).magnitude; u.yerde = true; Uc(u, k, b / 9f, 0.1f, 0.15f, Kip.Donus); u.tur = 1; }

        void BombaUcagi(Bombaci b, Ucak u, float dt)
        {
            var m = o.Mac;
            if (b.Hedef >= 0)
            {
                if (u.kip != Kip.Gorev)
                {
                    var l = new List<Vector3>(); Kalkis(u, l); o.Bolge(Mathf.Min(b.Hedef, m.Bolgeler.Length - 1), out var y, out var q); Vector3 il = q * Vector3.forward, h = y + il * 28f, s = l[l.Count - 1], g = Duz(h - s).normalized; l.Add(Hava(Vector3.Lerp(s, h, 0.5f), 62f)); l.Add(Hava(h - g * 95f, 60f)); l.Add(Hava(h, 58f));
                    Uc(u, l, DunyaSaniye(b.KalanSaat), 0.22f, 0f, Kip.Gorev); u.birakti = false; o.Ses?.Yerde("ucak", u.t.position, 0.8f);
                }
                u.r.t = Mathf.Max(u.r.t, u.r.sure - DunyaSaniye(b.KalanSaat)); float kalan = u.r.sure - u.r.t; const float D = 2.5f;
                if (!u.birakti && kalan <= D) { u.birakti = true; o.Bolge(Mathf.Min(b.Hedef, m.Bolgeler.Length - 1), out var y, out var q); StartCoroutine(Birak(u, y + q * Vector3.forward * 28f, D)); }
            }
            else Don(u);
            Ilerle(u, dt);
        }
        System.Collections.IEnumerator Birak(Ucak u, Vector3 h, float sure) { for (int i = 0; i < 5; i++) { if (u.t == null) yield break; Vector3 g = Duz(u.yon); BombaAt(u.t.position - u.t.up * 1.2f, o.Zemin(h + g * ((i - 2) * 6f)), sure, false); yield return new WaitForSeconds(0.13f / Mathf.Max(1f, o.Hiz)); } }

        void BombaAt(Vector3 a, Vector3 b, float sure, bool patlar)
        {
            var g = new GameObject("Bomba"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = bombaAg; g.AddComponent<MeshRenderer>().sharedMaterial = o.varliklar.travers; g.transform.localScale = new Vector3(0.55f, 1.1f, 0.55f); b.y = Mathf.Max(0f, b.y); g.transform.position = a; bombalar.Add(new Bomba { t = g.transform, a = a, v = b, sure = sure, patlar = patlar });
        }
        void Bombalar(float dt)
        {
            for (int i = bombalar.Count - 1; i >= 0; i--)
            {
                var b = bombalar[i]; b.s += dt; float x = Mathf.Clamp01(b.s / b.sure); Vector3 p = Vector3.Lerp(b.a, b.v, x); p.y = Mathf.Lerp(b.a.y, b.v.y, x * x); Vector3 v = p - b.t.position; if (v.sqrMagnitude > 1e-6f) b.t.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(90f, 0f, 0f); b.t.position = p; if (x < 1f) continue;
                if (b.patlar) { o.Efekt?.Patlama(b.v, 1.2f); o.Ses?.Yerde("patlama", b.v, 0.6f); } Destroy(b.t.gameObject); bombalar.RemoveAt(i);
            }
        }

        /// <summary>Rotada ilerletir; dönüşün sertliğine göre yatırır, yerdeyken araziye oturtur.</summary>
        void Ilerle(Ucak u, float dt)
        {
            if (u.kip == Kip.Park || u.r == null) { u.hiz = Mathf.MoveTowards(u.hiz, 0f, Time.deltaTime * 0.6f); Dondur(u); return; }
            if (dt <= 0f) return; u.r.t += dt; float s = u.r.Gidilen; Vector3 p = u.r.Nokta(s), y = u.r.Yon(s), y2 = u.r.Yon(Mathf.Min(s + 9f, u.r.Boy - 1.6f)); float zemin = o.Yukseklik(p.x, p.z), yuk = p.y - Mathf.Max(0f, zemin); bool taksi = u.kip == Kip.Donus && u.tur == 1;
            u.yerde = taksi || s < u.kalkis || s > u.inis; if (u.yerde) p.y = zemin; else if (yuk < 7f && !(u.kip == Kip.Donus && s > u.r.Boy * 0.5f) && s > u.kalkis + 60f) p.y = Mathf.Max(0f, zemin) + 7f;
            float donus = Vector3.SignedAngle(Duz(y), Duz(y2), Vector3.up) / 9f, ist = u.yerde ? 0f : Mathf.Clamp(-donus * 26f, -62f, 62f); u.yatis = Mathf.Lerp(u.yatis, ist, 1f - Mathf.Exp(-3.2f * dt)); if (u.yerde) { y.y = 0f; y.Normalize(); y.y = Mathf.Clamp((o.Yukseklik(p.x + y.x * 3f, p.z + y.z * 3f) - o.Yukseklik(p.x - y.x * 3f, p.z - y.z * 3f)) / 6f, -0.3f, 0.3f); y.Normalize(); }
            u.yon = Vector3.Slerp(u.yon, y, 1f - Mathf.Exp(-9f * dt)).normalized; u.t.SetPositionAndRotation(p, Quaternion.LookRotation(u.yon) * Quaternion.Euler(0f, 0f, u.yatis)); u.hiz = Mathf.MoveTowards(u.hiz, 1f, dt * 1.5f); Dondur(u); if (u.yerde && Random.value < 0.25f) o.Efekt?.YolTozu(p - u.yon * 3f, false);
        }
        void Dondur(Ucak u) { if (u.hiz > 0.01f) foreach (var x in Pervane(u.t)) x.Rotate(u.t.forward, -1500f * u.hiz * Time.deltaTime, Space.World); }

        // ---------------- Düşenler ----------------

        void Dusur(Ucak u) { if (u.kip == Kip.Dusus) return; u.kip = Kip.Dusus; u.r = null; u.aci = 0f; u.tur = Random.value < 0.5f ? -1 : 1; u.ates = Random.Range(0.55f, 1.5f); dusen.Add(u); o.Efekt?.Patlama(u.t.position, 0.6f); o.Ses?.Yerde("patlama", u.t.position, 0.6f); }
        void Dusenler(float dt)
        {
            for (int i = dusen.Count - 1; i >= 0; i--)
            {
                var u = dusen[i]; if (dt <= 0f) continue; u.aci += dt; u.yatis += u.tur * 75f * u.ates * dt; u.yon = Quaternion.Euler(0f, u.tur * 26f * u.ates * dt, 0f) * u.yon; u.yon = Vector3.RotateTowards(u.yon, Vector3.down, 0.26f * u.ates * dt, 0f); Vector3 p = u.t.position + u.yon * (30f + 9f * u.aci) * dt;
                u.t.SetPositionAndRotation(p, Quaternion.LookRotation(u.yon) * Quaternion.Euler(0f, 0f, u.yatis)); o.Efekt?.DumanIzi(p, true); float h = Mathf.Max(0f, o.Yukseklik(p.x, p.z)); if (p.y > h + 1f && u.aci < 25f) continue;
                p.y = h; o.Efekt?.Patlama(p, 1.8f); if (h > 0.3f) o.Efekt?.Yangin(p, 14f); o.Ses?.Yerde("patlama", p, 0.9f); Yok(u); dusen.RemoveAt(i);
            }
        }

        readonly Dictionary<Transform, List<Transform>> pervaneler = new Dictionary<Transform, List<Transform>>();
        List<Transform> Pervane(Transform t)
        {
            if (pervaneler.TryGetValue(t, out var l)) return l;
            l = new List<Transform>(); foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x.name.StartsWith("Pervane") && !x.name.Contains("_LOD")) l.Add(x);
            return pervaneler[t] = l;
        }

        // ---------------- Düşman dalgaları ----------------

        void Dalgalar(float dt)
        {
            const float Hz = 32f;
            foreach (var d in o.Mac.Dalgalar)
            {
                bool var = false; foreach (var k in kollar) if (k.d == d) var = true; if (var) continue;
                var y = new Kol { d = d, hedef = o.HedefYeri(d.Hedef), yon = Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * Vector3.back }; for (int i = 0; i < 3; i++) { y.u[i] = Yeni(o.Dusman.bombardiman, y.hedef - y.yon * 640f + Vector3.up * 90f); y.u[i].yerde = false; y.u[i].kip = Kip.Gorev; y.u[i].hiz = 1f; } kollar.Add(y); o.Ses?.Cal("siren");
            }
            for (int i = kollar.Count - 1; i >= 0; i--)
            {
                var k = kollar[i]; bool bekliyor = o.Mac.Dalgalar.Contains(k.d); if (bekliyor) k.s = -DunyaSaniye(k.d.KalanSaat) * Hz; else { k.s += Hz * dt; k.vurdu = true; }
                int koruma = o.Mac.KorumaBul(k.d.Hedef); if (bekliyor && !k.birakti && k.s > -Hz * 2.8f) { k.birakti = true; if (koruma < 2) foreach (var u in k.u) if (u.kip != Kip.Dusus) for (int b = 0; b < 4; b++) BombaAt(u.t.position - Vector3.up * 1.5f - k.yon * b * 1.5f, o.Zemin(k.hedef + Duz(u.t.position - k.hedef) + k.yon * (Hz * 2.8f + (b - 1.5f) * 7f)), 2.8f + b * 0.08f, true); }
                // Bombadan sonra yatarak geri döner.
                if (k.s > 40f && dt > 0f) { k.donus = Mathf.MoveTowards(k.donus, 34f, 22f * dt); }
                for (int j = 0; j < 3; j++)
                {
                    var u = k.u[j]; if (u.kip == Kip.Dusus) continue; Vector3 sag = Vector3.Cross(Vector3.up, k.yon), p;
                    if (k.s <= 40f) { p = k.hedef + k.yon * (k.s - (j == 0 ? 0f : 14f)) + sag * ((j == 1 ? -1f : j == 2 ? 1f : 0f) * 18f); p.y = k.hedef.y + 82f + Mathf.Sin(Time.time * 0.8f + j * 2f) * 1.2f; u.yon = k.yon; u.yatis = Mathf.Sin(Time.time + j) * 4f; }
                    else { float dn = k.s < 560f ? 16f : 0f; u.yon = Quaternion.Euler(0f, dn * dt, 0f) * u.yon; Vector3 yy = u.yon; yy.y = 0.06f; u.yon = yy.normalized; p = u.t.position + u.yon * (Hz * 1.25f * dt); u.yatis = -k.donus * (dn > 0f ? 1f : 0.2f); }
                    u.t.SetPositionAndRotation(p, Quaternion.LookRotation(u.yon) * Quaternion.Euler(0f, 0f, u.yatis)); Dondur(u);
                    if (koruma > 0 && Mathf.Abs(k.s) < 130f && dt > 0f && Random.value < 0.07f) { o.Efekt?.Havai(p + Random.insideUnitSphere * 14f); if (Random.value < 0.3f) o.Ses?.Yerde("ucaksavar", k.hedef, 0.5f); }
                }
                if (!bekliyor && k.s > 900f) { foreach (var u in k.u) if (u.kip != Kip.Dusus) Yok(u); kollar.RemoveAt(i); }
            }
        }
    }
}
