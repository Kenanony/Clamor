using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Oyuncunun döşediği hatta yürüyen tren, yollardaki kamyonlar ve boğazdaki yük gemileri.</summary>
    public sealed class Tasitlar : MonoBehaviour
    {
        OyunYoneticisi o;
        readonly List<Vector3> trenYolu = new List<Vector3>(); readonly List<float> trenBoyu = new List<float>();
        readonly List<Transform> vagon = new List<Transform>(); float trenYeri; bool yolKirli = true;
        readonly List<Transform> kamyon = new List<Transform>(), gemi = new List<Transform>();
        readonly Dictionary<HaritaYolu, float[]> boylar = new Dictionary<HaritaYolu, float[]>();
        float sesSaati;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); o.Mac.HatDegisti += () => yolKirli = true;
            foreach (var p in new[] { o.varliklar.lokomotif, o.varliklar.yukVagonu, o.varliklar.yukVagonu, o.varliklar.komurVagonu, o.varliklar.komurVagonu }) { var g = Instantiate(p, transform); Engeller.Carpistirici(g.transform); g.SetActive(false); vagon.Add(g.transform); }
        }

        void LateUpdate() { Tren(); Kamyonlar(); Nakiller(); Motorlar(); }

        public bool TrenVar => vagon.Count > 0 && vagon[0].gameObject.activeSelf;
        public Vector3 TrenOrtasi => vagon.Count > 2 ? vagon[2].position : Vector3.zero;
        public float TreneUzaklik(Vector3 p) { float e = 9999f; foreach (var v in vagon) e = Mathf.Min(e, new Vector2(v.position.x - p.x, v.position.z - p.z).magnitude); return e; }

        // ---------------- Cepheler arası nakil ----------------

        sealed class Kol { public List<Vector3> yol; public readonly List<Transform> t = new List<Transform>(); public GameObject p; public float u; }
        readonly Dictionary<object, Kol> kollar = new Dictionary<object, Kol>();

        /// <summary>Hemzemin geçitte tren var mı ya da geliyor mu: araç durup bekler.</summary>
        bool GecitKapali(Vector3 p, Vector3 yon)
        {
            if (!TrenVar || o.Insaat.Gecitler.Count == 0) return false;
            foreach (var g in o.Insaat.Gecitler)
            {
                Vector3 d = g.yer - p; d.y = 0f; float ileri = Vector3.Dot(d, yon); if (ileri < 3.2f || ileri > 11f || (d - yon * ileri).sqrMagnitude > 25f) continue;
                foreach (var v in vagon) { Vector3 e = v.position - g.yer; e.y = 0f; if (e.sqrMagnitude < (trenYuruyor ? 1100f : 130f)) return true; }
            }
            return false;
        } readonly Dictionary<GameObject, Stack<Transform>> bos = new Dictionary<GameObject, Stack<Transform>>(); readonly List<object> sil = new List<object>(); readonly Dictionary<int, float> faz = new Dictionary<int, float>(), serit = new Dictionary<int, float>(); Birlikler birlik;

        Transform Al(GameObject p) { if (bos.TryGetValue(p, out var s) && s.Count > 0) { var t = s.Pop(); t.gameObject.SetActive(true); return t; } var g = Instantiate(p, transform).transform; g.localScale *= 1.2f; return g; }
        void Ver(GameObject p, Transform t) { if (!bos.TryGetValue(p, out var s)) bos[p] = s = new Stack<Transform>(); t.gameObject.SetActive(false); s.Push(t); }

        /// <summary>Birliğin yola çıktığı ve varacağı yer: cephe gerisi ya da yedeğin durduğu bina.</summary>
        Vector3 Durak(int i, bool tank)
        {
            if (i >= 0 && i < o.Mac.Bolgeler.Length) { o.Bolge(i, out var y, out var q); return y - q * Vector3.forward * 26f; }
            var t = tank ? YapiTuru.TankFabrikasi : YapiTuru.Kisla; var b = o.Insaat.YapiNesnesi(t);
            return b != null ? b.position + b.forward * 18f : o.Harita.depo.V + new Vector3(18f, 0f, 14f);
        }

        void Nakiller()
        {
            if (birlik == null) birlik = GetComponent<Birlikler>();
            bool deniz = o.Mac.Ayar.Cikarma; if (deniz) DenizKollari();
            foreach (var n in o.Mac.Nakiller) if (!n.Kosarak && !deniz) KolGoster(n, () => Durak(n.Kaynak, n.Tank >= 0), () => Durak(n.Hedef, n.Tank >= 0), n.Tank < 0 ? o.Dost.kamyon : n.Tank == 0 ? o.Dost.tank : o.Dost.agirTank, n.Oran);
            foreach (var n in o.Mac.DusmanNakilleri) KolGoster(n, () => birlik.DusmanGerisi(n.Kaynak), () => birlik.DusmanGerisi(n.Hedef), n.Tank ? o.Dusman.tank : o.Dusman.kamyon, n.Oran);
            sil.Clear(); foreach (var k in kollar) if (!(k.Key is Nakil q ? o.Mac.Nakiller.Contains(q) : o.Mac.DusmanNakilleri.Contains((DusmanNakli)k.Key))) sil.Add(k.Key);
            foreach (var n in sil) { foreach (var t in kollar[n].t) Ver(kollar[n].p, t); kollar.Remove(n); }
        }

        // ---------------- Denizden gelen takviye ----------------

        sealed class DenizKolu { public Transform t; public GameObject p, yuk; public Er[] er; public List<Vector3> yol; public float u; public TrailRenderer iz; public Quaternion bas; }
        readonly Dictionary<Nakil, DenizKolu> denizde = new Dictionary<Nakil, DenizKolu>(); readonly List<Nakil> denizSil = new List<Nakil>();
        public Transform DenizTakviyesi { get { foreach (var k in denizde.Values) return k.t; return null; } }

        /// <summary>Çıkarmada takviye kamyonla değil gemiyle gider: piyade çıkarma teknesinde, tank tank gemisinde.</summary>
        void DenizKollari()
        {
            foreach (var n in o.Mac.Nakiller)
            {
                if (n.Kosarak) continue; bool tank = n.Tank >= 0; if (!denizde.TryGetValue(n, out var k))
                {
                    var v = o.varliklar; var p = tank ? v.tankGemisi : v.cikarmaTeknesi; k = denizde[n] = new DenizKolu { p = p, t = Instantiate(p, transform).transform, yol = DenizYolu(n.Kaynak, n.Hedef, tank) }; k.t.localScale *= tank ? 1f : 1.12f; var r = tank ? v.tankRampasi : v.rampa;
                    if (r != null) { var q = Instantiate(r, k.t).transform; q.localPosition = tank ? new Vector3(15.3f, 1.75f, 0f) : new Vector3(6.3f, -0.05f, 0f); q.localRotation = tank ? Quaternion.Euler(0f, 0f, 78f) : Quaternion.identity; }
                    if (tank) { k.yuk = Instantiate(n.Tank == 0 ? o.Dost.tank : o.Dost.agirTank, transform); k.yuk.transform.localScale *= 1.2f; }
                    else { k.er = new Er[6]; for (int i = 0; i < 6; i++) { k.er[i] = new Er(o.Dost.askerler[(int)n.Sinif], transform); k.er[i].Sifirla(800000 + i, i / 6f); } }
                    k.iz = Efektler.DumenSuyu(k.t, tank ? 4.2f : 2.2f, tank ? -13f : -5f); k.t.position = k.yol[0]; YolBulucu.Yer(k.yol, 0f, out Vector3 y0); y0.y = 0f; k.bas = Quaternion.LookRotation(y0.sqrMagnitude < 0.01f ? Vector3.forward : y0) * Quaternion.Euler(0f, -90f, 0f);
                }
                float dt = o.Akiyor ? Time.deltaTime : 0f; k.u = Mathf.MoveTowards(k.u, n.Oran, 0.6f * dt * Mathf.Max(1f, o.Hiz)); Vector3 y = YolBulucu.Yer(k.yol, k.u, out Vector3 yon); yon.y = 0f; y.y = 0.06f + 0.08f * Mathf.Sin(Time.time * 1.6f + n.ToplamSaat * 7f); if (yon.sqrMagnitude < 0.01f) yon = k.t.right;
                var h = Quaternion.LookRotation(yon) * Quaternion.Euler(0f, -90f, 0f); k.bas = Quaternion.Slerp(k.bas, h, 1f - Mathf.Exp(-1.6f * Time.deltaTime)); k.t.SetPositionAndRotation(y, k.bas * Quaternion.Euler(1.4f * Mathf.Sin(Time.time * 1.2f), 0f, 0f));
                if (k.iz != null) { var z = k.iz.transform; z.position = new Vector3(z.position.x, 0.14f, z.position.z); z.rotation = Quaternion.Euler(90f, 0f, 0f); k.iz.emitting = dt > 0f; }
                if (k.yuk != null) k.yuk.transform.SetPositionAndRotation(k.t.TransformPoint(new Vector3(4.5f, 1.95f, 0f)), k.t.rotation * Quaternion.Euler(0f, 90f, 0f));
                if (k.er != null) for (int j = 0; j < 6; j++) k.er[j].Tasi(k.t.TransformPoint(new Vector3(4.3f - (j / 2) * 2.1f, 0.08f, j % 2 == 0 ? 0.75f : -0.75f)), Quaternion.LookRotation(k.t.right), false, dt <= 0f);
            }
            denizSil.Clear(); foreach (var k in denizde.Keys) if (!o.Mac.Nakiller.Contains(k)) denizSil.Add(k);
            foreach (var n in denizSil) { var k = denizde[n]; denizde.Remove(n); Destroy(k.t.gameObject); if (k.yuk != null) Destroy(k.yuk); if (k.er != null) foreach (var e in k.er) Destroy(e.t.gameObject); }
        }

        /// <summary>İskeleden kumsalın açığına ya da iki kumsalın açığı arasında deniz yolu.</summary>
        List<Vector3> DenizYolu(int a, int b, bool tank)
        {
            Vector3 Acik(int i, out Vector3 yer) { birlik.DenizYeri(i, out yer, out var il, out _, out float ac); var q = o.Mac.Bolgeler[i]; int n = tank ? q.TankSayisi : q.Birlik; float yn = tank ? (n % 2 == 0 ? 1f : -1f) * (q.Birlik * 8.1f + 14f + n / 2 * 14f) : n * 8.1f + 4f; return yer + il * (ac - 3f) + Vector3.Cross(Vector3.up, il) * yn; }
            if (a >= 0 && b >= 0) return new List<Vector3> { Acik(a, out _), Acik(b, out _) }; int k = Mathf.Max(a, b); Vector3 son = Acik(k, out var kum); var l = new List<Vector3>(); var r = YolBul("gemi", kum, out _); float uz = (son - kum).magnitude;
            if (r != null) foreach (var q in r.nokta) { if ((new Vector3(q.x, 0f, q.z) - new Vector3(kum.x, 0f, kum.z)).magnitude < uz + 14f) break; l.Add(new Vector3(q.x, 0f, q.z)); }
            // Yük mavnalarının yolundan yana kayar ki çarpışmasınlar.
            for (int i = l.Count - 1; i >= 0; i--) { Vector3 yn = i < l.Count - 1 ? l[i + 1] - l[i] : i > 0 ? l[i] - l[i - 1] : Vector3.forward; if (i < l.Count - 1 && l.Count > 1) l[i] += Vector3.Cross(Vector3.up, yn.normalized) * -17f; } if (l.Count == 0) l.Add(new Vector3(son.x * 0.6f, 0f, -124f)); l.Add(son); if (a >= 0) l.Reverse(); return l;
        }

        bool Islak => o.Mac.Hava == HavaDurumu.Yagmur || o.Mac.Hava == HavaDurumu.Firtina;
        void KolGoster(object n, System.Func<Vector3> bas, System.Func<Vector3> son, GameObject p, float oran)
        {
            bool tank = p != o.Dost.kamyon && p != o.Dusman.kamyon;
            if (!kollar.TryGetValue(n, out var k)) { k = kollar[n] = new Kol { yol = o.Yollar.Bul(bas(), son()), p = p }; for (int i = 0; i < (tank ? 1 : 3); i++) { var t = Al(p); t.position = new Vector3(0f, -300f, 0f); k.t.Add(t); } }
            oran = o.Yollar.Zaman(k.yol, oran, Islak); float boy = Mathf.Max(1f, YolBulucu.Boy(k.yol)), dt = o.Akiyor ? Time.deltaTime : 0f;
            // Kol geçitte beklerse geride kalır, sonra hızlanıp açığı kapatır.
            Vector3 on = YolBulucu.Yer(k.yol, Mathf.Clamp01(k.u * (1f + 24f / boy)), out Vector3 oy); if (!GecitKapali(on, oy)) k.u = Mathf.MoveTowards(k.u, oran, Mathf.Max(oran - k.u, 0f) > 0.0001f ? Mathf.Max(14f * o.Hiz * dt / boy, (oran - k.u) * 3f * dt + 6f * o.Hiz * dt / boy) : 0f);
            for (int i = 0; i < k.t.Count; i++)
            {
                float u = Mathf.Clamp01(k.u * (1f + 24f / boy) - i * 12f / boy); Vector3 q0 = YolBulucu.Yer(k.yol, u, out Vector3 y), p2 = q0 + y * 3.5f; bool gorun = i == 0 || k.u * (1f + 24f / boy) - i * 12f / boy > 0f; var t = k.t[i]; if (t.gameObject.activeSelf != gorun) t.gameObject.SetActive(gorun); if (!gorun) continue;
                q0.y = Yuzey(q0); var q = Quaternion.LookRotation(new Vector3(y.x, Mathf.Clamp((Yuzey(p2) - q0.y) / 3.5f, -0.45f, 0.45f), y.z)); bool yeni = t.position.y < -100f || (t.position - q0).sqrMagnitude > 900f;
                t.SetPositionAndRotation(q0, yeni ? q : Quaternion.Slerp(t.rotation, q, 6f * Time.deltaTime));
                if (o.Akiyor && Random.value < 0.05f) o.Efekt?.YolTozu(q0 - y * 2.5f, false);
            }
        }

        /// <summary>Aracın bastığı yer: suyun üstünde yolun köprüsü, karada arazi.</summary>
        float Yuzey(Vector3 p)
        {
            float h = o.Yukseklik(p.x, p.z); if (h > 0.9f || o.Harita.yol == null) return Mathf.Max(h, 0.15f); float en = 30f, y = Mathf.Max(h, 0.15f);
            foreach (var r in o.Harita.yol) foreach (var n in r.nokta) { float dx = n.x - p.x, dz = n.z - p.z, d = dx * dx + dz * dz; if (d < en) { en = d; y = Mathf.Max(n.y, y); } }
            return y;
        }

        // ---------------- Motor sesleri ----------------

        AudioSource sTren, sKamyon, sTank;
        void Motorlar()
        {
            if (o.Ses == null) return;
            if (sTren == null) { sTren = o.Ses.Dongu("tren_dongu"); sKamyon = o.Ses.Dongu("motor_dongu"); sTank = o.Ses.Dongu("tank_dongu"); if (sTren == null) return; }
            Vector3 k = Vector3.zero, t = Vector3.zero; bool kv = false, tv = false; float ke = float.MaxValue, te = float.MaxValue; var c = Camera.main; if (c == null) return;
            foreach (var q in kollar) foreach (var x in q.Value.t) { float d = (x.position - c.transform.position).sqrMagnitude; if (q.Value.p != o.Dost.kamyon && q.Value.p != o.Dusman.kamyon) { if (d < te) { te = d; t = x.position; tv = true; } } else if (d < ke) { ke = d; k = x.position; kv = true; } }
            o.Ses.DonguYeri(sTren, TrenOrtasi, trenYuruyor ? 0.55f : 0f); o.Ses.DonguYeri(sKamyon, k, kv && o.Akiyor ? 0.4f : 0f); o.Ses.DonguYeri(sTank, t, tv && o.Akiyor ? 0.6f : 0f);
        }
        const float Bas = 13f, Donme = 9f; // baştaki dönüş payı (m), uçta dönme süresi (sn)
        public bool TrenYuruyor => trenYuruyor;
        bool trenYuruyor; float durak; int sonYon;

        // ---------------- Tren ----------------

        Vector3 Yer(float s, out Vector3 yon)
        {
            s = Mathf.Clamp(s, 0f, trenBoyu[trenBoyu.Count - 1]); int i = 1;
            while (i < trenBoyu.Count - 1 && trenBoyu[i] < s) i++;
            yon = (trenYolu[i] - trenYolu[i - 1]).normalized;
            return Vector3.Lerp(trenYolu[i - 1], trenYolu[i], Mathf.InverseLerp(trenBoyu[i - 1], trenBoyu[i], s));
        }

        void Tren()
        {
            if (yolKirli)
            {
                yolKirli = false; o.Insaat.TrenYolu(trenYolu); trenBoyu.Clear(); float t = 0f;
                for (int i = 0; i < trenYolu.Count; i++) { if (i > 0) t += Vector3.Distance(trenYolu[i - 1], trenYolu[i]); trenBoyu.Add(t); }
            }
            bool var = o.Mac.HatDosendi && trenYolu.Count > 3 && trenBoyu[trenBoyu.Count - 1] > 60f;
            foreach (var v in vagon) if (v.gameObject.activeSelf != var) v.gameObject.SetActive(var);
            trenYuruyor = false; if (!var) return;
            float boy = trenBoyu[trenBoyu.Count - 1] - 46f - Bas;
            bool yuruyor = o.Akiyor && o.Mac.HatTamam && o.Mac.KomurGeliri > 0f;
            // Uçlarda durur: madende kömür alır, istasyonda yükü indirir.
            if (yuruyor && durak > 0f) { durak -= Time.deltaTime * o.Hiz; yuruyor = false; }
            if (yuruyor)
            {
                float b2 = Mathf.Max(1f, boy), g = Mathf.PingPong(trenYeri, b2), uc = Mathf.Min(g, b2 - g); trenYeri += Time.deltaTime * o.Hiz * Mathf.Lerp(7f, 34f, Mathf.Clamp01(uc / 40f));
                int y2 = Mathf.FloorToInt(trenYeri / b2); if (y2 != sonYon) { sonYon = y2; durak = Donme; YanSec(Bas + 46f + g); o.Ses?.Yerde("ray", vagon[0].position, 0.35f); }
            }
            trenYuruyor = yuruyor;
            // Vagonlar dizide yerini korur. Lokomotif her uçta döner, yandan dolaşıp katarın öbür başına geçer: hep önde ve önüne doğru gider.
            float s = Bas + 46f + Mathf.PingPong(trenYeri, Mathf.Max(1f, boy)); bool geri = Mathf.FloorToInt(trenYeri / Mathf.Max(1f, boy)) % 2 != 0;
            for (int i = 1; i < vagon.Count; i++) { Vector3 p = Yer(s - 14.5f - 9.8f * (i - 1), out Vector3 y); vagon[i].SetPositionAndRotation(p + Vector3.up * 0.24f, Quaternion.LookRotation(y) * Quaternion.Euler(0f, -90f, 0f)); }
            float on = s, arka = s - 58.4f, d2 = 1f - Mathf.Clamp01(durak / Donme), don = Mathf.SmoothStep(0f, 1f, d2 / 0.22f), git = Mathf.SmoothStep(0f, 1f, (d2 - 0.24f) / 0.74f), yana = Mathf.SmoothStep(0f, 1f, git / 0.09f) * Mathf.SmoothStep(0f, 1f, (1f - git) / 0.09f);
            { float a = geri ? on : arka, b = geri ? arka : on; Vector3 p = Yer(Mathf.Lerp(a, b, git), out Vector3 y); var q = Quaternion.LookRotation(y); float aci = geri ? 180f * don * yanTaraf : 180f - 180f * don * yanTaraf; vagon[0].SetPositionAndRotation(p + q * Vector3.right * (Mathf.Max(3.5f * yana, 6.4f * Mathf.Sin(don * Mathf.PI)) * yanTaraf) + Vector3.up * 0.24f, q * Quaternion.Euler(0f, aci - 90f, 0f)); }
            if (durak > 0f && o.Akiyor && o.Mac.HatTamam) o.Efekt?.Baca(vagon[0].position + vagon[0].right * 3.9f + Vector3.up * 4.2f);
            if (!yuruyor) return;
            o.Efekt?.Baca(vagon[0].position + vagon[0].right * 3.9f + Vector3.up * 4.2f);
            sesSaati -= Time.deltaTime;
            if (sesSaati <= 0f) { sesSaati = Random.Range(28f, 50f); o.Ses?.Yerde("duduk", vagon[0].position, 0.4f); }
        }

        float yanTaraf = 1f;
        /// <summary>Lokomotif katarın yanından geçerken binaya değmeyen tarafı seçer.</summary>
        void YanSec(float s) { int sag = 0, sol = 0; for (float a = 0f; a <= 58f; a += 3f) { Vector3 p = Yer(s - a, out Vector3 y), k = Vector3.Cross(Vector3.up, y.normalized) * 3.5f; if (o.Engel.Dolu(p + k, 1.6f)) sag++; if (o.Engel.Dolu(p - k, 1.6f)) sol++; if (a < 1f || a > 56f) for (float u = 2f; u <= 5f; u += 1f) { if (o.Engel.Dolu(p + k * u, 2f)) sag += 2; if (o.Engel.Dolu(p - k * u, 2f)) sol += 2; } } yanTaraf = sag <= sol ? 1f : -1f; }
        /// <summary>Trenin bir binaya değen vagon sayısı; deneme kaydı içindir.</summary>
        public string DegenVagon = "";
        public int BinadaVagon() { int n = 0; foreach (var v in vagon) if (v.gameObject.activeSelf) for (int i = -1; i <= 1; i++) if (o.Engel.Yapida(v.position + v.right * (i * 4.5f), 1.4f) || o.Engel.Ev(v.position + v.right * (i * 4.5f), 1.4f)) { n++; DegenVagon = $"{vagon.IndexOf(v)} {v.position:0} durak {durak:0.0} taraf {yanTaraf}"; break; } return n; }

        // ---------------- Kamyon ve gemi ----------------

        float[] Boy(HaritaYolu y)
        {
            if (boylar.TryGetValue(y, out var b)) return b;
            b = new float[y.nokta.Length]; for (int i = 1; i < b.Length; i++) b[i] = b[i - 1] + Vector3.Distance(y.nokta[i - 1].V, y.nokta[i].V);
            return boylar[y] = b;
        }

        Vector3 Yolda(HaritaYolu y, float u, out Vector3 yon)
        {
            var b = Boy(y); float s = Mathf.Clamp01(u) * b[b.Length - 1]; int i = 1; while (i < b.Length - 1 && b[i] < s) i++;
            Vector3 p = y.nokta[i - 1].V, q = y.nokta[i].V; yon = (q - p); yon.y = 0f; yon.Normalize();
            return Vector3.Lerp(p, q, Mathf.InverseLerp(b[i - 1], b[i], s));
        }

        /// <summary>Bölgeye en yakın biten yol; ikinci hatta aynı yolun geride kalan kısmı kullanılır.</summary>
        HaritaYolu YolBul(string tur, Vector3 hedef, out float son)
        {
            HaritaYolu e = null; float en = float.MaxValue; son = 1f;
            foreach (var y in o.Harita.rota)
            {
                if (y.tur != tur) continue; var b = Boy(y);
                for (int i = 0; i < y.nokta.Length; i++) { float d = new Vector2(y.nokta[i].x - hedef.x, y.nokta[i].z - hedef.z).magnitude; if (d < en) { en = d; e = y; son = b[i] / b[b.Length - 1]; } }
            }
            son = Mathf.Max(son, 0.15f); return e;
        }

        void Kamyonlar()
        {
            int nk = 0, ng = 0; var m = o.Mac; bool deniz = m.Ayar.Cikarma; float yavas = Islak ? 0.5f : 1f;
            for (int i = 0; i < m.Bolgeler.Length; i++)
                for (int k = 0; k < m.Bolgeler[i].Kamyon; k++)
                    for (int a = 0; a < (deniz ? 1 : 3); a++)
                    {
                        o.Bolge(i, out var yer, out _); var yol = YolBul(deniz ? "gemi" : "kamyon", yer, out float son); if (yol == null) continue;
                        float uz = Boy(yol)[Boy(yol).Length - 1] * son, t; int gk = i * 100 + k * 10 + a; if (deniz) t = m.Saat * 40f * 9f * yavas / uz + k * 0.41f + i * 0.17f; else if (!faz.TryGetValue(gk, out t)) t = faz[gk] = k * 0.41f + a * 15f / uz + i * 0.17f; float r = Mathf.Repeat(t, 2f);
                        // Uçlarda yarım daire çizip döner, hiç geri gitmez.
                        float yari = deniz ? 9f : 5.5f, pay = yari * 1.6f / uz, u = Mathf.PingPong(t, 1f), aci = r < pay ? 90f - 90f * r / pay : r > 2f - pay ? 90f + 90f * (2f - r) / pay : r < 1f - pay ? 0f : r < 1f + pay ? 90f * (r - 1f + pay) / pay : 180f; bool bas = r < pay || r > 2f - pay; float al = Mathf.Clamp(u, pay, 1f - pay);
                        Vector3 p = Yolda(yol, al * son, out Vector3 y); float rad = aci * Mathf.Deg2Rad, yan = deniz ? 6f : 2.4f; Vector3 sg = new Vector3(y.z, 0f, -y.x); p += sg * (yan * Mathf.Cos(rad)) + y * (yari * Mathf.Sin(rad) * (bas ? -1f : 1f)); y = (y * Mathf.Cos(rad) - sg * Mathf.Sin(rad) * (bas ? -1f : 1f)).normalized;
                        if (deniz)
                        {
                            while (gemi.Count <= ng) gemi.Add(Instantiate(o.varliklar.mavna, transform).transform);
                            p.y = 0.05f * Mathf.Sin(Time.time + i); gemi[ng].gameObject.SetActive(true); gemi[ng++].SetPositionAndRotation(p, Quaternion.LookRotation(y) * Quaternion.Euler(0f, -90f, 0f)); continue;
                        }
                        while (kamyon.Count <= nk) kamyon.Add(Instantiate(o.Dost.kamyon, transform).transform);
                        // Yol kenarındaki duvara değecekse şeridini yana alır; geçiş yumuşaktır.
                        float ist = 0f; if (o.Engel.Dolu(p, 1.5f) || o.Engel.Dolu(p + y * 7f, 1.5f)) for (int n = 1; n <= 24; n++) { float d = (n + 1) / 2 * (n % 2 == 0 ? 1f : -1f); if (!o.Engel.Dolu(p + sg * d, 1.5f) && !o.Engel.Dolu(p + y * 7f + sg * d, 1.5f)) { ist = d; break; } }
                        serit.TryGetValue(gk, out float sr); sr = serit[gk] = Mathf.MoveTowards(sr, ist, 6f * Time.deltaTime * Mathf.Max(1f, o.Hiz)); p += sg * sr;
                        float h = Yuzey(p), h2 = Yuzey(p + y * 3f);
                        // Asfaltta hızlanır, toprakta ve yokuşta yavaşlar, tren geçerken durur.
                        if (o.Akiyor && !GecitKapali(p, y)) faz[gk] = t + Time.deltaTime * o.Hiz * 15f * o.Asfalt.Hiz(p, Islak) * Mathf.Clamp(1f - (h2 - h) / 3f * 1.5f, 0.4f, 1.1f) / uz; p.y = h; Vector3 bak = new Vector3(y.x, Mathf.Clamp((h2 - h) / 3f, -0.4f, 0.4f), y.z);
                        var tr = kamyon[nk++]; tr.gameObject.SetActive(true); tr.SetPositionAndRotation(p, Quaternion.LookRotation(bak));
                        if (o.Akiyor && Random.value < 0.05f) o.Efekt?.YolTozu(p - y * 2.5f, yavas < 1f);
                    }
            for (; nk < kamyon.Count; nk++) kamyon[nk].gameObject.SetActive(false);
            for (; ng < gemi.Count; ng++) gemi[ng].gameObject.SetActive(false);
        }
    }
}
