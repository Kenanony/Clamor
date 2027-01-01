using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Bölgelerdeki birlikleri, siperleri ve uçaksavarları gösterir. Savaşı kurallar yürütür, burası yalnızca canlandırır.</summary>
    public sealed class Birlikler : MonoBehaviour
    {
        OyunYoneticisi o;
        sealed class Havuz { public GameObject p; public readonly List<Transform> l = new List<Transform>(); public int n; }
        readonly Dictionary<GameObject, Havuz> havuzlar = new Dictionary<GameObject, Havuz>();
        readonly float[] atesSaati = new float[8];

        readonly Dictionary<int, Er> erler = new Dictionary<int, Er>(); readonly Dictionary<AskerVarligi, Stack<Er>> bosEr = new Dictionary<AskerVarligi, Stack<Er>>(); readonly List<Er> gidenler = new List<Er>();
        readonly Dictionary<int, Arac> araclar = new Dictionary<int, Arac>(); readonly Dictionary<int, Tekne> tekneler = new Dictionary<int, Tekne>(); readonly List<int> sil = new List<int>();
        readonly List<Er>[] dostEr = new List<Er>[8], dusmanEr = new List<Er>[8]; readonly List<Arac>[] dostTank = new List<Arac>[8], dusmanTank = new List<Arac>[8];
        readonly Vector3[] yerler = new Vector3[8]; readonly int[] savunanSayi = new int[8]; readonly bool[] dalga = new bool[8]; readonly float[] butce = new float[8]; int nakilSayisi; bool don, savasta; float dt; Vector3 basamakBoy = Vector3.one;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); for (int i = 0; i < 8; i++) { dostEr[i] = new List<Er>(); dusmanEr[i] = new List<Er>(); dostTank[i] = new List<Arac>(); dusmanTank[i] = new List<Arac>(); }
            o.Mac.HizliCekildi += Cekildi; o.CukurAcildi += Cukurlandi; Siperler();
            var r = o.varliklar.basamak.GetComponentInChildren<MeshFilter>(); if (r != null) { var b = r.sharedMesh.bounds.size; var m = r.transform.localToWorldMatrix; basamakBoy = new Vector3(m.MultiplyVector(b).x, m.MultiplyVector(b).y, m.MultiplyVector(b).z); basamakBoy = new Vector3(Mathf.Max(0.1f, Mathf.Abs(basamakBoy.x)), Mathf.Max(0.1f, Mathf.Abs(basamakBoy.y)), Mathf.Max(0.1f, Mathf.Abs(basamakBoy.z))); }
        }

        Transform Al(GameObject p)
        {
            if (!havuzlar.TryGetValue(p, out var h)) havuzlar[p] = h = new Havuz { p = p };
            if (h.l.Count <= h.n) { var g = Instantiate(p, transform); g.transform.localScale *= 1.2f; g.transform.position = new Vector3(0f, -200f, 0f); h.l.Add(g.transform); }
            var t = h.l[h.n++]; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            return t;
        }

        // ---------------- Tek tek askerler ----------------

        Er ErBul(int id, AskerVarligi v, out bool ilk)
        {
            ilk = false; if (erler.TryGetValue(id, out var e)) { if (e.v == v) { e.kare = Time.frameCount; return e; } var eski = e.t; Birak(e); e = Yeni(id, v); e.t.SetPositionAndRotation(eski.position, eski.rotation); e.yeni = false; e.kare = Time.frameCount; return e; }
            ilk = true; e = Yeni(id, v); e.kare = Time.frameCount; return e;
        }
        Er Yeni(int id, AskerVarligi v) { Er e = bosEr.TryGetValue(v, out var s) && s.Count > 0 ? s.Pop() : new Er(v, transform); e.Sifirla(id, Rast(id, 7)); erler[id] = e; return e; }
        void Birak(Er e) { erler.Remove(e.id); Kaldir(e); }
        void Kaldir(Er e) { e.t.gameObject.SetActive(false); if (!bosEr.TryGetValue(e.v, out var s)) bosEr[e.v] = s = new Stack<Er>(); s.Push(e); }

        Arac AracBul(int id, GameObject p, int bolge, bool bizim)
        {
            if (araclar.TryGetValue(id, out var a) && a.t.name != p.name) { Destroy(a.t.gameObject); araclar.Remove(id); a = null; }
            if (a == null) { var g = Instantiate(p, transform); g.name = p.name; g.transform.localScale *= 1.2f; araclar[id] = a = new Arac { t = g.transform }; }
            a.kare = Time.frameCount; a.bolge = bolge; a.bizim = bizim; (bizim ? dostTank : dusmanTank)[bolge].Add(a); return a;
        }

        /// <summary>Bu karede yeri verilmeyenler: vurulan düşer, dalgası biten geri çekilir, gerisi kalkar.</summary>
        void Gidenler(Mac m)
        {
            bool nakil = m.Nakiller.Count > nakilSayisi; nakilSayisi = m.Nakiller.Count; sil.Clear(); foreach (var e in erler) if (e.Value.kare != Time.frameCount) sil.Add(e.Key);
            foreach (int id in sil)
            {
                var e = erler[id]; bool dusman = (id >= 100000 && id < 200000) == !m.Ayar.Cikarma;
                // Hızlı çekilen cephenin askerleri düşmana sırtını dönüp koşar.
                if (e.saldiran && e.savasta && e.bolge < 8 && Time.time - deniz[e.bolge].an < 1.5f && (!savasta || !dusman && (nakil || Time.time - cekilme[e.bolge] < 1f) || !dalga[e.bolge]) && Bindir(e)) continue;
                if (!dusman && e.savasta && e.bolge < 8 && Time.time - cekilme[e.bolge] < 1f) { erler.Remove(id); e.kacan = true; e.ates = false; e.sonu = Time.time + 8f; gidenler.Add(e); continue; }
                if (e.savasta && savasta && !(nakil && !dusman) && (!e.saldiran || dalga[e.bolge])) { erler.Remove(id); e.Vurul(); gidenler.Add(e); }
                else if (e.savasta && e.saldiran && gidenler.Count < 90) { erler.Remove(id); e.kacan = true; e.ates = false; e.sonu = Time.time + 9f; gidenler.Add(e); }
                else Birak(e);
            }
            for (int i = gidenler.Count - 1; i >= 0; i--)
            {
                var e = gidenler[i]; if (don) e.sonu += dt; bool bitti = Time.time > e.sonu;
                if (e.kacan) e.Isle(o, e.t.position + e.kacis * 30f, Quaternion.LookRotation(e.kacis), ErMod.Acik, 5.6f, true, dt, don); else { e.Dondur(don); if (Time.time > e.sonu - 2.5f) e.t.position += Vector3.down * 0.35f * dt; }
                if (bitti) { gidenler.RemoveAt(i); Kaldir(e); }
            }
            sil.Clear(); foreach (var a in araclar) if (a.Value.kare != Time.frameCount) sil.Add(a.Key); foreach (int id in sil) { var a = araclar[id]; araclar.Remove(id); if (a.bizim && a.bolge < 8 && Time.time - cekilme[a.bolge] < 1f) { Destroy(a.t.gameObject); continue; } if (savasta && id < 200000 && !nakil) { o.Efekt?.Patlama(a.t.position, 1f, false); o.Efekt?.Yangin(a.t.position, 9f); Destroy(a.t.gameObject, 9f); } else Destroy(a.t.gameObject); }
            sil.Clear(); foreach (var k in tekneler) if (k.Value.kare != Time.frameCount) sil.Add(k.Key); foreach (int id in sil) { var k = tekneler[id]; tekneler.Remove(id); if (k.evre < 2) { k.evre = 2; k.saat = 0f; k.indi = true; } ayrilan.Add(k); }
            for (int i = ayrilan.Count - 1; i >= 0; i--) { var k = ayrilan[i]; k.Isle(k.yer, k.ileri, k.kiyi, k.acik, 0.3f, dt); if (k.evre >= 4) { TekneSil(k); ayrilan.RemoveAt(i); } }
            sil.Clear(); foreach (var b in binisler) { b.Value.Isle(o, dt, don); if (b.Value.Bitti) sil.Add(b.Key); } foreach (int id in sil) { var b = binisler[id]; binisler.Remove(id); TekneSil(b.tekne); foreach (var e in b.erler) Kaldir(e); }
        }

        // ---------------- Gemiye binme ve gemiden inme ----------------

        struct Kiyi { public Vector3 yer, ileri; public float kiyi, acik, an; public bool sal; }
        readonly Kiyi[] deniz = new Kiyi[8]; readonly Dictionary<int, Binis> binisler = new Dictionary<int, Binis>(); readonly List<Tekne> ayrilan = new List<Tekne>(); readonly Dictionary<int, (float kiyi, float karsi)> kiyilar = new Dictionary<int, (float, float)>();
        public int BinenManga => binisler.Count; public Vector3 BinisYeri { get { foreach (var b in binisler.Values) return b.tekne.t.position; return Vector3.zero; } }
        public Transform TekneBul(bool tank) { foreach (var k in tekneler.Values) if (k.tank == tank && k.evre <= 1 && !k.indi) return k.t; return null; }
        void TekneSil(Tekne k) { Destroy(k.t.gameObject); if (k.rampa != null) Destroy(k.rampa.gameObject); }

        Tekne TekneYap(bool sal, bool tank)
        {
            var v = o.varliklar; var g = Instantiate(sal ? v.bot : tank ? v.tankGemisi : v.cikarmaTeknesi, transform); g.transform.localScale *= sal ? 1.35f : tank ? 1f : 1.12f; var k = new Tekne { t = g.transform, sal = sal, tank = tank }; var r = tank ? v.tankRampasi : v.rampa; if (!sal && r != null) { k.rampa = Instantiate(r, transform).transform; k.rampa.localScale *= tank ? 1f : 1.12f; } return k;
        }

        /// <summary>Asker suya yürümez: mangasının teknesi kıyıya çağrılır, biner ve denize açılır.</summary>
        bool Bindir(Er e)
        {
            int no = (e.id - 100000) / 10, sira = no % 100; if (e.id < 100000 || e.id >= 200000 || binisler.Count > 34) return false;
            if (!binisler.TryGetValue(no, out var b))
            {
                var d = deniz[e.bolge]; if (tekneler.TryGetValue(no, out var k)) tekneler.Remove(no); else { k = TekneYap(d.sal, false); Vector3 sg = Vector3.Cross(Vector3.up, d.ileri), y = d.yer + sg * ((sira - 2) * 16f); var kk = KiyiBul(e.bolge, y, d.ileri, sira - 2); k.yer = y; k.ileri = d.ileri; k.kiyi = kk.kiyi; k.acik = d.acik; }
                k.Cagir(); binisler[no] = b = new Binis { tekne = k, yer = k.yer, ileri = k.ileri, kiyi = k.kiyi, acik = k.acik };
            }
            erler.Remove(e.id); e.ara = null; e.bin = false; e.rota = null; e.ates = false; b.erler.Add(e); return true;
        }

        /// <summary>Teknenin kendi hizasındaki su kenarı; koylarda ve rıhtımda her tekne kendi yerine yanaşır.</summary>
        (float kiyi, float karsi) KiyiBul(int bolge, Vector3 yer, Vector3 ileri, int hiza)
        {
            int a = (o.Mac.IkinciHat ? 5000 : 0) + bolge * 100 + hiza + 50; if (kiyilar.TryGetValue(a, out var k)) return k; SuAra(yer, ileri, out float q, out float s); return kiyilar[a] = (q, s);
        }

        readonly Dictionary<int, List<Vector3>> yuruyus = new Dictionary<int, List<Vector3>>();
        /// <summary>İkinci hat kıyıdan içeridedir: birlik en yakın kumsala iner, oradan yolla mevzisine yürür.</summary>
        public bool DenizYeri(int bolge, out Vector3 yer, out Vector3 ileri, out float kiyi, out float acik)
        {
            o.Bolge(bolge, out yer, out var q); ileri = q * Vector3.forward; SuAra(yer, ileri, out kiyi, out float karsi);
            if (o.Mac.IkinciHat && o.Mac.Ayar.Cikarma) { Vector3 y0 = yer; float en = 1e9f; foreach (var c in o.Harita.cephe) { var y = o.Zemin(c.x, c.z); float d = (y - y0).sqrMagnitude; if (d < en) { en = d; yer = y; ileri = Quaternion.Euler(0f, c.aci, 0f) * Vector3.forward; } } SuAra(yer, ileri, out kiyi, out karsi); }
            acik = Mathf.Min(karsi - 3f, kiyi + 80f); return kiyi < 60f;
        }
        List<Vector3> Yuruyus(int bolge, Vector3 kumsal, Vector3 hedef) { if (!yuruyus.TryGetValue(bolge, out var l)) yuruyus[bolge] = l = new List<Vector3>(o.Yollar.Bul(kumsal, hedef)); return l; }

        // ---------------- Geri siper ve hızlı çekilme ----------------

        /// <summary>Savunmada geri siper cephenin bu kadar arkasındadır; çıkarmada kumsaldaki tutunma siperi savunanın bu kadar önünde.</summary>
        const float GeriUzak = 25f; readonly Dictionary<int, float> tutunma = new Dictionary<int, float>(); readonly float[] cekilme = new float[8]; float hatCekilme = -99f;

        void Siperler()
        {
            for (int i = 0; i < cekilme.Length; i++) cekilme[i] = -99f;
            foreach (bool ikinci in new[] { false, true })
            {
                var l = ikinci ? o.Harita.ikinci : o.Harita.cephe;
                for (int i = 0; i < l.Length; i++)
                {
                    Vector3 yer = o.Zemin(l[i].x, l[i].z), il = Quaternion.Euler(0f, l[i].aci, 0f) * Vector3.forward, sg = Vector3.Cross(Vector3.up, il); float uz = -GeriUzak;
                    if (o.Mac.Ayar.Cikarma) { SuAra(yer, il, out float kiyi, out _); uz = Mathf.Clamp(kiyi - 9f, 12f, 40f); tutunma[(ikinci ? 50 : 0) + i] = uz; }
                    // Zikzak hat; ev, yol ve su üstünde kesilir.
                    var c = new List<Vector3>(); void Bitir() { if (c.Count >= 4) Kaz(new List<Vector3>(c)); c.Clear(); }
                    for (int k = 0; k <= 16; k++) { Vector3 p = o.Zemin(yer + il * (uz + (k % 2 == 0 ? 1.6f : -1.6f)) + sg * ((k - 8) * 4.4f)); if (o.Engel.Dolu(p, 3.5f) || o.Engel.YolaUzaklik(p.x, p.z) < 3f || p.y < 0.9f || o.Basilan(p.x, p.z) > p.y + 0.05f || o.Basilan(p.x + 2f, p.z) > p.y + 0.6f || o.Basilan(p.x - 2f, p.z) > p.y + 0.6f) Bitir(); else c.Add(p); }
                    Bitir();
                }
            }
        }

        void Kaz(List<Vector3> c)
        {
            o.Engel.Temizle(c, 4f); o.SiperKaz(c, 1.7f); var v = new List<Vector3>(); var n = new List<Vector2>(); var t = new List<int>(); float s = 0f; const int En = 9;
            for (int k = 0; k < c.Count - 1; k++) for (int a = 0; a < 5; a++)
            {
                Vector3 y = (c[k + 1] - c[k]); y.y = 0f; float l = y.magnitude; y /= l; Vector3 p = Vector3.Lerp(c[k], c[k + 1], a / 5f), sg = Vector3.Cross(Vector3.up, y);
                for (int e = 0; e < En; e++) { float x = (e - (En - 1) / 2f) * 0.95f; var q = o.Zemin(p + sg * x); q.y += Mathf.Abs(e - (En - 1) / 2f) > 3.5f ? -0.05f : 0.07f; v.Add(q); n.Add(new Vector2(x / 3f, (s + l * a / 5f) / 3f)); }
                if (a == 4) s += l;
                if (a == 2) foreach (int yn in new[] { -1, 1 }) { var kt = Instantiate(o.varliklar.kumTorbasi, transform).transform; kt.SetPositionAndRotation(o.Zemin(p + sg * (2.5f * yn)), Quaternion.LookRotation(sg)); torbalar.Add(kt); }
            }
            int sira = v.Count / En; for (int k = 0; k < sira - 1; k++) for (int e = 0; e < En - 1; e++) { int q = k * En + e; t.AddRange(new[] { q, q + En, q + 1, q + 1, q + En, q + En + 1 }); }
            var m = new Mesh { name = "Siper" }; m.SetVertices(v); m.SetUVs(0, n); m.SetTriangles(t, 0); m.RecalculateNormals(); if (m.normals.Length > 0 && m.normals[m.normals.Length / 2].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); } m.RecalculateBounds();
            var g = new GameObject("Siper"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = o.varliklar.siperToprak; siperAglari.Add(m);
        }

        // ---------------- Yıkılan siper ----------------

        readonly List<Transform> torbalar = new List<Transform>(); readonly List<Mesh> siperAglari = new List<Mesh>(); readonly List<Vector3> kose = new List<Vector3>();
        /// <summary>Bombanın düştüğü yerde kum torbaları savrulur, siper tabanı çukura uyar, askerler yeni zemine göre yer alır.</summary>
        void Cukurlandi(Vector3 p, float r)
        {
            for (int i = torbalar.Count - 1; i >= 0; i--) if ((torbalar[i].position - p).sqrMagnitude < r * r * 1.5f) { o.Efekt?.Savur(torbalar[i].position); Destroy(torbalar[i].gameObject); torbalar.RemoveAt(i); }
            float R = r * 1.9f; foreach (var m in siperAglari)
            {
                var b = m.bounds; b.Expand(R * 2f); if (!b.Contains(new Vector3(p.x, b.center.y, p.z))) continue; m.GetVertices(kose); bool var = false;
                for (int i = 0; i < kose.Count; i++) { var q = kose[i]; float dx = q.x - p.x, dz = q.z - p.z; if (dx * dx + dz * dz > R * R) continue; q.y = o.Yukseklik(q.x, q.z) - (dx * dx + dz * dz < r * r * 1.2f ? 0.25f : 0.02f); kose[i] = q; var = true; }
                if (var) { m.SetVertices(kose); m.RecalculateNormals(); m.RecalculateBounds(); }
            }
            siperler.Clear();
        }

        /// <summary>Düşmanın bir bölgedeki geri hattı: takviye kolları buradan çıkar, buraya varır.</summary>
        public Vector3 DusmanGerisi(int i)
        {
            o.Bolge(Mathf.Min(i, o.Mac.Bolgeler.Length - 1), out var y, out var q); Vector3 il = q * Vector3.forward; if (o.Mac.Ayar.Cikarma) return o.Zemin(y - il * 27f);
            SuAra(y, il, out _, out float karsi); return o.Zemin(y + il * Mathf.Min(karsi + 22f, 170f));
        }

        void Cekildi(int bolge)
        {
            for (int i = 0; i < cekilme.Length; i++) if (bolge < 0 || i == bolge) { cekilme[i] = Time.time; if (i < yerler.Length && (bolge < 0 ? i < 5 : true)) for (int k = -2; k <= 2; k++) o.Efekt?.SisPerdesi(yerler[i] + new Vector3(k * 11f, 0.5f, 0f)); }
            if (bolge < 0) hatCekilme = Time.time; o.Ses?.Cal("duduk", 0.5f);
        }

        /// <summary>Uçağın dalacağı canlı hedef: o bölgedeki düşman askeri ya da tankı.</summary>
        public bool HedefNoktasi(int bolge, bool dusman, out Vector3 p)
        {
            p = Vector3.zero; if (bolge < 0 || bolge >= 8) return false; var t = dusman ? dusmanTank[bolge] : dostTank[bolge]; var e = dusman ? dusmanEr[bolge] : dostEr[bolge];
            if (t.Count > 0 && Random.value < 0.45f) { p = t[Random.Range(0, t.Count)].t.position; return true; } if (e.Count == 0) return false; p = e[Random.Range(0, e.Count)].t.position; return true;
        }

        // ---------------- Siper ----------------

        readonly Dictionary<int, float> siperYari = new Dictionary<int, float>();
        /// <summary>Cephe siperinin yarı uzunluğu; ortada irtibat siperine açılan geçit vardır.</summary>
        float SiperYari(int bolge, Vector3 yer, Vector3 ileri, Vector3 sag)
        {
            int k = bolge + (o.Mac.IkinciHat ? 50 : 0); if (siperYari.TryGetValue(k, out float g)) return g;
            for (float u = 9f; u < 80f; u += 2f) { bool var = SiperYeri(-1, yer + sag * u, ileri, out _, out _) || SiperYeri(-1, yer - sag * u, ileri, out _, out _); if (var) g = u; else if (u - g > 9f) break; }
            siperler.Remove(-1); return siperYari[k] = g;
        }

        readonly Dictionary<int, (Vector3 soru, Vector3 yer, float taban, bool var)> siperler = new Dictionary<int, (Vector3, Vector3, float, bool)>(); readonly float[] kesit = new float[41];
        /// <summary>Askerin hizasında siperin tabanını bulur; asker setin ardında, atış basamağının üstünde durur.</summary>
        bool SiperYeri(int id, Vector3 p, Vector3 ileri, out Vector3 yer, out float taban)
        {
            if (!siperler.TryGetValue(id, out var c) || (c.soru - p).sqrMagnitude > 0.05f)
            {
                const float Adim = 0.35f; for (int i = 0; i < 41; i++) { Vector3 q = p + ileri * ((i - 20) * Adim); kesit[i] = o.Yukseklik(q.x, q.z); }
                int en = -1; float derin = 0.75f, on = 0f;
                for (int i = 9; i < 32; i++) { float g = -99f, f = -99f; for (int j = 1; j <= 10; j++) { if (i - j >= 0) g = Mathf.Max(g, kesit[i - j]); if (i + j < 41) f = Mathf.Max(f, kesit[i + j]); } float d = Mathf.Min(g, f) - kesit[i]; if (d > derin) { derin = d; en = i; on = f; } }
                c = (p, o.Zemin(p), 0f, false); if (en >= 0) { Vector3 q = p + ileri * ((en - 20) * Adim + 0.25f); float t = kesit[en]; q.y = Mathf.Clamp(on + 0.42f - 1.42f * Er.Boy, t, t + 1.15f); c = (p, q, t, true); }
                siperler[id] = c;
            }
            yer = c.yer; taban = c.taban; return c.var;
        }

        static float Rast(int a, int b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// <summary>Siperden düşmana doğru suyun başladığı ve bittiği uzaklık. Su yoksa ikisi de verilen uzaklıktır.</summary>
        void SuAra(Vector3 yer, Vector3 ileri, out float bas, out float son)
        {
            bas = son = 60f; bool su = false;
            for (float d = 8f; d < 190f; d += 2f)
            {
                Vector3 p = yer + ileri * d; float h = o.Yukseklik(p.x, p.z);
                if (!su && h < 0.25f) { su = true; bas = d; son = 190f; } else if (su && h > 0.7f) { son = d; return; }
            }
        }

        // Yokuş duruşu klibin üstüne biner, o yüzden animasyondan sonra uygulanır.
        void LateUpdate() { foreach (var e in erler.Values) e.Egil(); foreach (var e in gidenler) e.Egil(); }
        /// <summary>Şu an en dik yokuşu çıkan asker.</summary>
        public Transform EnDik(out float egim) { egim = 0f; Transform t = null; foreach (var e in erler.Values) if (e.yuruyor && e.Yokus > egim) { egim = e.Yokus; t = e.t; } foreach (var e in gidenler) if (e.yuruyor && !e.olu && e.Yokus > egim) { egim = e.Yokus; t = e.t; } return t; }
        public Transform TankDik(out float egim) { egim = 0f; Transform t = null; foreach (var a in araclar.Values) if (a.yolda && -a.Egim > egim) { egim = -a.Egim; t = a.t; } return t; }

        void Update()
        {
            foreach (var h in havuzlar.Values) h.n = 0; for (int i = 0; i < 8; i++) { dostEr[i].Clear(); dusmanEr[i].Clear(); dostTank[i].Clear(); dusmanTank[i].Clear(); }
            var m = o.Mac; savasta = m.Durum != MacDurumu.Planlama && m.Durum != MacDurumu.IkinciHatPlanlama; don = m.Durum == MacDurumu.Savas && !o.Akiyor; dt = don ? 0f : Time.deltaTime;
            for (int i = 0; i < m.Bolgeler.Length; i++) BolgeyiGoster(m, i, savasta);
            YedekGoster(m); Gidenler(m); Atislar();
            foreach (int hd in new[] { Hedef.Maden, Hedef.Depo, Hedef.Kopru }) TopKoy(m, hd, o.HedefYeri(hd), hd == Hedef.Kopru ? 14f : 34f);
            foreach (var h in havuzlar.Values) for (int i = h.n; i < h.l.Count; i++) if (h.l[i].gameObject.activeSelf) h.l[i].gameObject.SetActive(false);
        }

        /// <summary>Askerin ateş klibi atış anına gelince namlusundan karşıdaki birine mermi çıkar.</summary>
        void Atislar()
        {
            if (!o.Akiyor || o.Efekt == null) return;
            for (int i = 0; i < o.Mac.Bolgeler.Length; i++)
            {
                butce[i] = Mathf.Min(3f, butce[i] + 14f * dt);
                for (int k = 0; k < 2; k++) { var l = k == 0 ? dostEr[i] : dusmanEr[i]; var h = k == 0 ? dusmanEr[i] : dostEr[i]; foreach (var e in l) if (e.AtisAni() && butce[i] >= 1f && h.Count > 0) { butce[i] -= 1f; var q = h[Random.Range(0, h.Count)]; o.Efekt.Atis(e.Namlu, q.t.position + new Vector3(Random.Range(-2.5f, 2.5f), 1.4f, Random.Range(-2.5f, 2.5f))); } }
            }
        }

        /// <summary>Yedekteki birlikler kışlanın, tanklar fabrikanın önünde bekler.</summary>
        void YedekGoster(Mac m)
        {
            Transform kb = o.Insaat.YapiNesnesi(YapiTuru.Kisla), tb = o.Insaat.YapiNesnesi(YapiTuru.TankFabrikasi); Vector3 depo = o.Harita.depo.V + new Vector3(24f, 0f, 20f);
            Vector3 k0 = kb != null ? kb.position + kb.forward * 16f : depo, t0 = tb != null ? tb.position + tb.forward * 19f : depo + new Vector3(0f, 0f, 16f); Vector3 ks = kb != null ? kb.right : Vector3.right, kf = kb != null ? kb.forward : Vector3.forward, ts = tb != null ? tb.right : Vector3.right, tf = tb != null ? tb.forward : Vector3.forward; int n = 0;
            for (int s = 0; s < 4; s++) for (int i = 0; i < m.Yedek[s] && n < 6; i++, n++) for (int j = 0; j < 6; j++) { Vector3 p = o.Zemin(k0 + ks * ((n % 3 - 1) * 11f + (j % 3 - 1) * 2.3f) + kf * (n / 3 * 7f + j / 3 * 2.3f)); p = BosYer(p, 0.9f); var e = ErBul(200000 + n * 10 + j, o.Dost.askerler[s], out _); e.Isle(o, p, Quaternion.LookRotation(kf), ErMod.Bekle, 2.4f, false, Time.deltaTime, false); }
            n = 0; for (int s = 0; s < 2; s++) for (int i = 0; i < m.YedekTank[s] && n < 6; i++, n++) { var a = AracBul(200000 + n, s == 0 ? o.Dost.tank : o.Dost.agirTank, 7, true); a.Isle(o, BosYer(o.Zemin(t0 + ts * ((n % 3 - 1) * 9f) + tf * (n / 3 * 11f)), 3.6f), Quaternion.LookRotation(tf), 6f, dt); }
        }

        // Düşmanın bölgedeki birlikleri sırayla bu sınıflardan gelir.
        static readonly Sinif[] SaldiranDizi = { Sinif.Tufekli, Sinif.Hucum, Sinif.Tufekli, Sinif.Makineli, Sinif.Hucum, Sinif.Tanksavar, Sinif.Tufekli }, SavunanDizi = { Sinif.Makineli, Sinif.Tufekli, Sinif.Tanksavar, Sinif.Tufekli, Sinif.Makineli, Sinif.Tufekli };

        /// <summary>Cephedeki k. birliğin o anki yeri: manganın ortası ya da tankın kendisi. Daha gelmediyse cephenin yeri.</summary>
        public Vector3 BirlikYeri(int bolge, int k, bool tank)
        {
            int id = (o.Mac.Ayar.Cikarma ? 100000 : 0) + bolge * 1000 + (tank ? k : k * 10); if (Bul(id, tank) is Vector3 p) return p; o.Bolge(bolge, out var y, out _); return y;
        }
        /// <summary>Yedekte bekleyen birliğin yeri; altıdan sonrası gösterilmez, binanın önü verilir.</summary>
        public Vector3 YedekYeri(int k, bool tank) { if (Bul(200000 + (tank ? Mathf.Min(k, 5) : Mathf.Min(k, 5) * 10), tank) is Vector3 p) return p; var b = o.Insaat.YapiNesnesi(tank ? YapiTuru.TankFabrikasi : YapiTuru.Kisla); return b != null ? b.position : o.Zemin(o.Harita.depo.V); }
        Vector3? Bul(int id, bool tank)
        {
            if (tank) return araclar.TryGetValue(id, out var a) ? a.t.position : (Vector3?)null;
            Vector3 t = Vector3.zero; int n = 0; for (int j = 0; j < 6; j++) if (erler.TryGetValue(id + j, out var e)) { t += e.t.position; n++; } return n > 0 ? t / n : (Vector3?)null;
        }
        /// <summary>Mini haritada gösterilen düşman birlikleri: yalnız sahnede görünenler.</summary>
        public void Dusmanlar(List<Vector3> l) { foreach (var q in dusmanEr) for (int i = 0; i < q.Count; i += 6) l.Add(q[i].t.position); foreach (var q in dusmanTank) foreach (var a in q) l.Add(a.t.position); }

        static Sinif DostSinifi(Bolge b, int k) { for (int s = 0; s < b.Askerler.Length; s++) { if (k < b.Askerler[s]) return (Sinif)s; k -= b.Askerler[s]; } return Sinif.Tufekli; }

        /// <summary>Tank evin içine girmesin: boş yer bulana kadar geriye ve yana kayar.</summary>
        Vector3 TankYeri(Vector3 p, Vector3 ileri)
        {
            Vector3 yan = new Vector3(ileri.z, 0f, -ileri.x);
            for (int i = 0; i < 9; i++) { Vector3 q = o.Zemin(p + yan * ((i % 3 == 0 ? 0f : i % 3 == 1 ? 9f : -9f)) - ileri * (i / 3 * 8f)); if (!o.Engel.Dolu(q, 3.6f)) return q; }
            return BosYer(o.Zemin(p), 3.6f);
        }

        /// <summary>Nokta bir yapının içindeyse çevresindeki en yakın boş yeri verir.</summary>
        Vector3 BosYer(Vector3 p, float r)
        {
            if (!o.Engel.Dolu(p, r)) return p; for (float u = 2f; u < 46f; u += 2f) for (int i = 0; i < 16; i++) { float a = i * 0.3927f; var q = o.Zemin(p.x + Mathf.Cos(a) * u, p.z + Mathf.Sin(a) * u); if (q.y > 0.4f && !o.Engel.Dolu(q, r)) return q; }
            return p;
        }

        readonly Dictionary<int, Vector3> topYeri = new Dictionary<int, Vector3>(); int topSurum = -1;
        /// <summary>Uçaksavar yola, raya, eve ya da binaya konmaz; araçlar da etrafından dolaşır.</summary>
        void TopKoy(Mac m, int hedef, Vector3 y, float uzak)
        {
            int sr = o.Engel.Surum * 2 + (m.IkinciHat ? 1 : 0); if (sr != topSurum) { topSurum = sr; foreach (var p in topYeri.Values) o.Engel.Nokta(p, 2f, false); topYeri.Clear(); }
            for (int k = 0; k < m.Ucaksavar(hedef); k++)
            {
                if (!topYeri.TryGetValue(hedef * 10 + k, out var p))
                {
                    p = o.Zemin(y + Quaternion.Euler(0f, 140f + k * 70f, 0f) * Vector3.forward * uzak);
                    for (int n = 0; n < 72; n++) { var q = o.Zemin(y + Quaternion.Euler(0f, 140f + k * 70f + n * 25f, 0f) * Vector3.forward * (uzak + n / 14 * 6f)); if (q.y < 0.6f || o.Engel.Dolu(q, 3f) || o.Engel.YolaUzaklik(q.x, q.z) < 3f || RayaYakin(q) || ErYakin(q)) continue; p = q; break; }
                    topYeri[hedef * 10 + k] = p; o.Engel.Nokta(p, 2f, true); o.Efekt?.Toz(p, 0.8f);
                }
                Al(o.varliklar.ucaksavar).SetPositionAndRotation(p, Quaternion.Euler(0f, k * 40f - 20f, 0f));
            }
        }
        bool ErYakin(Vector3 p) { foreach (var e in erler.Values) if (!e.yuruyor && (e.t.position - p).sqrMagnitude < 12f) return true; return false; }
        bool RayaYakin(Vector3 p) { foreach (var r in o.Insaat.RayYollari) foreach (var n in r) { float dx = n.x - p.x, dz = n.z - p.z; if (dx * dx + dz * dz < 36f) return true; } return false; }

        void BolgeyiGoster(Mac m, int i, bool savas)
        {
            var b = m.Bolgeler[i]; dalga[i] = false;
            o.Bolge(i, out Vector3 yer, out Quaternion yon);
            Vector3 ileri = yon * Vector3.forward, sag = yon * Vector3.right;
            bool cikarma = m.Ayar.Cikarma;
            yerler[i] = yer; SuAra(yer, ileri, out float kiyi, out float karsi);
            TopKoy(m, Hedef.Cephe + i, yer - ileri * 34f, 12f);

            // Savunan siperde durur, saldıran önden gelir. Çıkarmada roller yer değiştirir.
            int savunan = cikarma ? b.DusmanBirlik : b.Birlik, saldiran = cikarma ? b.Birlik : b.DusmanBirlik;
            savunanSayi[i] = Mathf.Max(1, savunan); var sv = cikarma ? o.Dusman : o.Dost; var sl = cikarma ? o.Dost : o.Dusman;
            bool saldiriVar = savas && (cikarma || m.Evre != SaldiriEvresi.Ara);
            bool savunanGorunur = !cikarma || savas;

            bool geriSiper = !cikarma && b.Mevzi == Mevzi.Geri, tutun = cikarma && b.Mevzi == Mevzi.Geri; if (tutun && !tutunma.TryGetValue((m.IkinciHat ? 50 : 0) + i, out _)) tutun = false;
            float itme = b.Itme == ItmeAsamasi.KarsiKiyi ? b.ItmeIlerleme : b.Itme == ItmeAsamasi.DusmanDeposu ? 1f : 0f;
            for (int k = 0; k < savunan && savunanGorunur; k++)
            {
                float ox = (k - (savunan - 1) / 2f) * 13f;
                if (b.Itiyor && !cikarma)
                {
                    Vector3 hd = b.Itme == ItmeAsamasi.DusmanDeposu ? Vector3.Lerp(yer + ileri * (karsi + 10f), o.Harita.dusmanDepo.V, b.ItmeIlerleme) : yer + ileri * Mathf.Lerp(4f, karsi + 10f, itme);
                    Vector3 mk = o.Zemin(hd + sag * ox); Transform kay = null; if (mk.y < 0.25f) { kay = Al(o.varliklar.bot); mk.y = 0.1f + 0.06f * Mathf.Sin(Time.time * 1.8f + k); kay.SetPositionAndRotation(mk, Quaternion.LookRotation(ileri) * Quaternion.Euler(0f, -90f, 0f)); }
                    MangaKoy(sv, DostSinifi(b, k), hd + sag * ox, ileri, i, k, false, 5f, true, null, 0f, null, kay);
                }
                else MangaKoy(sv, cikarma ? SavunanDizi[k % 6] : DostSinifi(b, k), yer + sag * ox - ileri * (geriSiper ? GeriUzak : 0f), ileri, i, k, false, 4.6f, false, null, 0f);
            }
            int svOrta = cikarma ? b.DusmanTank : b.Tanklar[0], svAgir = cikarma ? 0 : b.Tanklar[1];
            for (int k = 0; k < svOrta + svAgir && savunanGorunur; k++)
            {
                float ox = (k - (svOrta + svAgir - 1) / 2f) * 20f; Vector3 t;
                if (b.Itiyor && !cikarma) t = o.Zemin((b.Itme == ItmeAsamasi.DusmanDeposu ? Vector3.Lerp(yer + ileri * (karsi + 14f), o.Harita.dusmanDepo.V, b.ItmeIlerleme) : yer + ileri * Mathf.Lerp(4f, karsi + 14f, itme)) + sag * (ox + 7f));
                else t = TankYeri(yer - ileri * (geriSiper ? 40f : 19f) + sag * ox, ileri);
                AracBul(i * 1000 + k, k >= svOrta ? sv.agirTank : sv.tank, i, !cikarma).Isle(o, t, yon, 8f, dt);
            }
            for (int k = 0; k < (cikarma ? 0 : b.Siper); k++) Al(o.varliklar.top).SetPositionAndRotation(o.Zemin(yer - ileri * 13f + sag * (k == 0 ? -24f : 24f)), yon);

            if (!saldiriVar || saldiran <= 0) return;
            bool sisli = m.Hava == HavaDurumu.Sis && !cikarma;
            float ilerleme = Mathf.Clamp01((100f - b.Dayaniklilik) / 100f);
            // Kıyı var ise ilk birlikler karaya çıkmış, gerisi tekneyle gelmektedir.
            float on = m.IkinciHat || kiyi >= 60f && karsi <= 60f ? Mathf.Lerp(58f, 16f, ilerleme) : Mathf.Lerp(Mathf.Max(14f, kiyi - 5f), 12f, ilerleme);
            dalga[i] = true; Vector3 dy = yer, dl = ileri; float dk = kiyi, acik = Mathf.Min(karsi - 3f, kiyi + 80f); bool denizden = !m.IkinciHat && kiyi < 60f, ic = m.IkinciHat && cikarma; if (ic) denizden = DenizYeri(i, out dy, out dl, out dk, out acik); bool sal = acik - dk < 45f; Vector3 ds = Vector3.Cross(Vector3.up, dl);
            if (denizden) deniz[i] = new Kiyi { yer = dy, ileri = dl, kiyi = dk, acik = acik, an = Time.time, sal = sal };
            Tekne Kayik(int tid, float yanda, bool tank, int hiza)
            {
                if (!tekneler.TryGetValue(tid, out var k)) tekneler[tid] = k = TekneYap(sal && !tank, tank); k.kare = Time.frameCount; Vector3 y = dy + ds * yanda; var kk = KiyiBul(i, y, dl, hiza); float ky = kk.kiyi < 60f ? kk.kiyi : dk; k.Isle(y, dl, ky, Mathf.Max(acik, ky + 20f), Rast(tid, 3), dt); return k;
            }
            for (int k = 0; k < saldiran && !sisli; k++)
            {
                float ox = (k - (saldiran - 1) / 2f) * 12f; Tekne tk = denizden ? Kayik(i * 100 + k, ox * 1.35f + 4f, false, Mathf.RoundToInt(ox / 6f)) : null;
                MangaKoy(sl, cikarma ? DostSinifi(b, k) : SaldiranDizi[k % 7], yer + ileri * (tutun ? tutunma[(m.IkinciHat ? 50 : 0) + i] : on + 3f * (k % 2)) + sag * ox, -ileri, i, k, true, 4.6f, !tutun, tk, 34f, ic && denizden ? Yuruyus(i, o.Zemin(dy), o.Zemin(yer + ileri * 14f)) : null);
            }
            int slOrta = cikarma ? b.Tanklar[0] : b.DusmanTank, slAgir = cikarma ? b.Tanklar[1] : 0;
            for (int k = 0; k < slOrta + slAgir && !sisli; k++)
            {
                Vector3 t = o.Zemin(yer + ileri * (on + 10f) + sag * ((k - (slOrta + slAgir - 1) / 2f) * 19f + 6f)); if (t.y < 0.2f) t = o.Zemin(yer + ileri * Mathf.Max(8f, on - 4f) + sag * ((k - (slOrta + slAgir - 1) / 2f) * 19f + 6f)); for (int n = 0; n < 14 && t.y < 0.5f; n++) t = o.Zemin(t - ileri * 3f); t = BosYer(t, 3.6f);
                int aid = 100000 + i * 1000 + k; var ar = AracBul(aid, k >= slOrta ? sl.agirTank : sl.tank, i, cikarma);
                // Tank, tank gemisiyle gelir; rampadan iner, sonra mevzisine sürer.
                if (denizden && !sal) { float yn = (k % 2 == 0 ? 1f : -1f) * (saldiran * 8.1f + 14f + k / 2 * 14f); var tg = Kayik(i * 100 + 60 + k, yn, true, 30 + k); if (!tg.indi && TankInis(tg, ar)) continue; }
                ar.Isle(o, t, Quaternion.LookRotation(-ileri), 5f, dt);
            }
            if (o.Akiyor && b.TankSayisi + b.DusmanTank > 0) TankAtisi(i, yer, ileri, sag, on, b.TankSayisi > 0, b.DusmanTank > 0);
            if (savunan > 0 && o.Akiyor) Atis(i, yer, ileri, sag, on, savunan + saldiran);
        }

        /// <summary>Bir manganın askerleri. geri: yeni gelen asker bu kadar geriden koşarak gelir. tk: denizden geliyorsa teknesi.</summary>
        void MangaKoy(MilletVarligi mv, Sinif sinif, Vector3 merkez, Vector3 bakis, int bolge, int sira, bool saldiran, float hiz, bool acik, Tekne tk, float geri, List<Vector3> rota = null, Transform kayik = null)
        {
            var q = Quaternion.LookRotation(bakis); int no = (saldiran ? 500 : 0) + bolge * 10 + sira; bool ekip = sinif == Sinif.Makineli || sinif == Sinif.Tanksavar, top = sinif == Sinif.Tanksavar && mv == o.varliklar.milletler[0]; bool bizim = saldiran == o.Mac.Ayar.Cikarma;
            if (top && !acik)
            {
                // Fransız 25 mm topu: siperin gerisinde mevzide, iki kişilik ekibiyle.
                Vector3 ty = o.Zemin(merkez - bakis * 6.5f); Al(o.varliklar.top25).SetPositionAndRotation(ty, q);
            }
            for (int j = 0; j < 6; j++)
            {
                bool uzman = !ekip || j == 1 || j == 4; float a = Rast(no, j), c = Rast(no + 31, j); int id = (saldiran ? 100000 : 0) + bolge * 1000 + sira * 10 + j;
                Vector3 y = merkez + q * new Vector3((j - 2.5f) * 1.95f + a * 0.8f, 0f, acik ? (c - 0.5f) * 7f : 0f); if (!acik)
                {
                    // Geçidin iki yanına, siper boyunca dağıl.
                    Vector3 sg = q * Vector3.right; Vector3 orta = saldiran ? merkez : yerler[bolge]; float g = saldiran || Vector3.Dot(merkez - orta, bakis) < -10f ? 0f : SiperYari(bolge, yerler[bolge], bakis, sg), u = Vector3.Dot(y - yerler[bolge], sg), ust = savunanSayi[bolge] * 6.5f; if (g > 14f) { float iu = Mathf.Abs(u); y = yerler[bolge] + sg * (Mathf.Sign(u) * Mathf.Lerp(8f, g - 1f, Mathf.Min(1f, iu / Mathf.Max(ust, g - 9f)))); }
                }
                else { Vector3 y0 = y; for (int n = 1; n < 40 && o.Engel.Dolu(y, 0.8f); n++) { float ya = n * 2.4f; y = y0 + new Vector3(Mathf.Cos(ya), 0f, Mathf.Sin(ya)) * (n * 0.7f); } }
                if (acik && saldiran && o.Basilan(y.x, y.z) < 0.15f) for (int n = 0; n < 12 && o.Basilan(y.x, y.z) < 0.35f; n++) y += bakis * 1.5f; // suda durma, kıyıya çık
                y = o.Zemin(y); var mod = acik ? ErMod.Acik : ErMod.Comel; float taban = 0f; var bak = q * Quaternion.Euler(0f, (a - 0.5f) * 16f, 0f);
                if (top && !acik && uzman) { y = o.Zemin(merkez - bakis * 7.6f + q * new Vector3(j == 1 ? -0.75f : 0.95f, 0f, 0f)); bak = q; }
                else if (!acik && SiperYeri(id, y, bakis, out var sy, out taban)) { y = sy; mod = ErMod.Siper; }
                var e = ErBul(id, mv.askerler[(int)(uzman ? sinif : Sinif.Tufekli)], out bool ilk); e.bolge = bolge; e.saldiran = saldiran; e.savasta = savasta; e.kacis = -bakis; e.agir = uzman && (sinif == Sinif.Makineli || sinif == Sinif.Tanksavar && !top && !mv.askerler[(int)sinif].omuzdan);
                if (kayik != null) { e.Tasi(kayik.TransformPoint(new Vector3(1.9f - (j / 2) * 1.7f, 0.12f, j % 2 == 0 ? 0.42f : -0.42f)), q, true, don); (bizim ? dostEr : dusmanEr)[bolge].Add(e); continue; }
                if (ilk && rota != null) e.rota = rota;
                if (tk != null && !tk.indi && (ilk || e.id < 0 || !tk.Inebilir(j))) { e.Tasi(tk.t.TransformPoint(tk.Yuva(j)), Quaternion.LookRotation(tk.On), tk.sal, don); if (!tk.Inebilir(j)) continue; }
                if (tk != null && !tk.indi && tk.evre == 1 && e.ara == null && (e.t.position - tk.t.position).sqrMagnitude < 26f) { e.ara = tk.t.position + tk.On * (tk.sal ? 6f : 9.5f) + bakis * 0f + (j % 2 == 0 ? 1f : -1f) * 0.6f * tk.t.forward; e.araY = tk.t.position.y + 0.1f; }
                if (ilk && !saldiran && Time.time - hatCekilme < 2f) { e.t.position = o.Zemin(y + bakis * (45f + c * 14f) + q * new Vector3(a * 8f - 4f, 0f, 0f)); e.t.rotation = Quaternion.LookRotation(-bakis); e.yeni = false; }
                else if (ilk && tk == null && savasta) { e.t.position = o.Zemin(y - bakis * (saldiran ? geri : 24f) + q * new Vector3(a * 6f - 3f, 0f, c * 8f)); e.t.rotation = q; e.yeni = false; }
                e.Isle(o, y, bak, mod, Time.time - hatCekilme < 14f && !saldiran ? 5.6f : hiz, savasta, savasta ? dt : Time.deltaTime, don);
                if (mod == ErMod.Siper && y.y - taban > 0.25f) { var bs = Al(o.varliklar.basamak); bs.SetPositionAndRotation(new Vector3(y.x, taban - 0.1f, y.z), q); bs.localScale = new Vector3(1.75f / basamakBoy.x, (y.y - taban + 0.1f) / basamakBoy.y, 1.15f / basamakBoy.z); }
                (bizim ? dostEr : dusmanEr)[bolge].Add(e);
            }
        }

        /// <summary>Tank geminin güvertesinde durur, rampa inince iner. İnerken true döner.</summary>
        bool TankInis(Tekne g, Arac a)
        {
            float u = g.evre == 0 ? 0f : g.evre == 1 ? Mathf.Clamp01((g.saat - 1.7f) / 4.6f) : 1f; if (g.evre > 1 || g.evre == 1 && g.saat > 6.4f) { a.yeni = false; a.uzunYol = true; g.indi = true; return false; }
            float x = Mathf.Lerp(4.5f, 25.5f, u); Vector3 Nk(float q) { Vector3 p = g.t.TransformPoint(new Vector3(q, 1.95f, 0f)); float z = Mathf.Max(o.Yukseklik(p.x, p.z), -0.6f); p.y = q < 15f ? p.y : Mathf.Lerp(p.y, z, Mathf.Clamp01((q - 15f) / 6.5f)); return p; }
            Vector3 on = Nk(x + 2.4f), ar = Nk(x - 2.4f); a.yeni = false; a.uzunYol = true; a.t.SetPositionAndRotation((on + ar) / 2f, Quaternion.LookRotation(on - ar)); return true;
        }

        readonly float[] tankSaati = new float[8];
        void TankAtisi(int i, Vector3 yer, Vector3 ileri, Vector3 sag, float on, bool bizde, bool onda)
        {
            tankSaati[i] -= Time.deltaTime; if (tankSaati[i] > 0f || o.Efekt == null) return; tankSaati[i] = Random.Range(1.8f, 5f);
            bool cik = o.Mac.Ayar.Cikarma, bizden = bizde && (!onda || Random.value < 0.5f); float x = Random.Range(-22f, 22f);
            Vector3 a = o.Zemin(yer - ileri * 4f + sag * x) + Vector3.up * 1.2f, b = o.Zemin(yer + ileri * (on + 8f) + sag * (x + Random.Range(-10f, 10f))) + Vector3.up * 1.2f; bool gerideki = bizden != cik; var tl = bizden ? dostTank[i] : dusmanTank[i]; if (tl.Count == 0) return; var at = tl[Random.Range(0, tl.Count)]; if (at.yolda) return; Vector3 n = at.Namlu, h = gerideki ? b : a;
            o.Efekt.Atis(n, h); o.Efekt.Patlama(o.Zemin(h + (h - n).normalized * Random.Range(-6f, 4f)), 0.7f); o.Ses?.Yerde("tank_top", n, 0.6f);
        }

        void Atis(int i, Vector3 yer, Vector3 ileri, Vector3 sag, float on, int yogunluk)
        {
            atesSaati[i] -= Time.deltaTime; if (atesSaati[i] > 0f || o.Efekt == null) return;
            atesSaati[i] = Random.Range(0.05f, 0.9f) / Mathf.Max(1, yogunluk) * 3f;
            float x = Random.Range(-32f, 32f);
            Vector3 a = o.Zemin(yer + sag * x - ileri * 2f) + Vector3.up * 1.2f;
            if (Random.value < 0.06f) { Vector3 v = o.Zemin(yer + sag * Random.Range(-40f, 40f) + ileri * Random.Range(-14f, on + 12f)); o.Efekt.Patlama(v, 0.55f); o.Ses?.Yerde("patlama_uzak", v, 0.35f); }
            else if (Random.value < 0.10f) o.Ses?.Yerde("makineli", a, 0.30f); else if (Random.value < 0.35f) o.Ses?.Yerde("tufek", a, 0.32f);
        }
    }
}
