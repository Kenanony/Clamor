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
            foreach (var p in new[] { o.varliklar.lokomotif, o.varliklar.yukVagonu, o.varliklar.yukVagonu, o.varliklar.komurVagonu, o.varliklar.komurVagonu }) { var g = Instantiate(p, transform); g.SetActive(false); vagon.Add(g.transform); }
        }

        void LateUpdate() { Tren(); Kamyonlar(); Nakiller(); Motorlar(); }

        public bool TrenVar => vagon.Count > 0 && vagon[0].gameObject.activeSelf;
        public Vector3 TrenOrtasi => vagon.Count > 2 ? vagon[2].position : Vector3.zero;
        public float TreneUzaklik(Vector3 p) { float e = 9999f; foreach (var v in vagon) e = Mathf.Min(e, new Vector2(v.position.x - p.x, v.position.z - p.z).magnitude); return e; }

        // ---------------- Cepheler arası nakil ----------------

        sealed class Kol { public List<Vector3> yol; public readonly List<Transform> t = new List<Transform>(); public GameObject p; }
        readonly Dictionary<Nakil, Kol> kollar = new Dictionary<Nakil, Kol>(); readonly Dictionary<GameObject, Stack<Transform>> bos = new Dictionary<GameObject, Stack<Transform>>(); readonly List<Nakil> sil = new List<Nakil>();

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
            foreach (var n in o.Mac.Nakiller)
            {
                if (!kollar.TryGetValue(n, out var k)) { k = kollar[n] = new Kol { yol = o.Yollar.Bul(Durak(n.Kaynak, n.Tank >= 0), Durak(n.Hedef, n.Tank >= 0)), p = n.Tank < 0 ? o.Dost.kamyon : n.Tank == 0 ? o.Dost.tank : o.Dost.agirTank }; for (int i = 0; i < (n.Tank < 0 ? 3 : 1); i++) k.t.Add(Al(k.p)); }
                float boy = Mathf.Max(1f, YolBulucu.Boy(k.yol));
                for (int i = 0; i < k.t.Count; i++)
                {
                    float u = Mathf.Clamp01(n.Oran * (1f + 24f / boy) - i * 12f / boy); Vector3 p = YolBulucu.Yer(k.yol, u, out Vector3 y), p2 = p + y * 3.5f;
                    float h = Mathf.Max(o.Yukseklik(p.x, p.z), o.Mac.Ayar.Cikarma ? 0.4f : 0.15f), h2 = Mathf.Max(o.Yukseklik(p2.x, p2.z), 0.15f); p.y = h;
                    var q = Quaternion.LookRotation(new Vector3(y.x, Mathf.Clamp((h2 - h) / 3.5f, -0.45f, 0.45f), y.z)); var t = k.t[i];
                    t.SetPositionAndRotation(p, (t.position - p).sqrMagnitude > 900f ? q : Quaternion.Slerp(t.rotation, q, 6f * Time.deltaTime));
                    if (o.Akiyor && Random.value < 0.05f) o.Efekt?.YolTozu(p - y * 2.5f, false);
                }
            }
            sil.Clear(); foreach (var k in kollar) if (!o.Mac.Nakiller.Contains(k.Key)) sil.Add(k.Key);
            foreach (var n in sil) { foreach (var t in kollar[n].t) Ver(kollar[n].p, t); kollar.Remove(n); }
        }

        // ---------------- Motor sesleri ----------------

        AudioSource sTren, sKamyon, sTank;
        void Motorlar()
        {
            if (o.Ses == null) return;
            if (sTren == null) { sTren = o.Ses.Dongu("tren_dongu"); sKamyon = o.Ses.Dongu("motor_dongu"); sTank = o.Ses.Dongu("tank_dongu"); if (sTren == null) return; }
            Vector3 k = Vector3.zero, t = Vector3.zero; bool kv = false, tv = false; float ke = float.MaxValue, te = float.MaxValue; var c = Camera.main; if (c == null) return;
            foreach (var q in kollar) foreach (var x in q.Value.t) { float d = (x.position - c.transform.position).sqrMagnitude; if (q.Key.Tank >= 0) { if (d < te) { te = d; t = x.position; tv = true; } } else if (d < ke) { ke = d; k = x.position; kv = true; } }
            o.Ses.DonguYeri(sTren, TrenOrtasi, trenYuruyor ? 0.55f : 0f); o.Ses.DonguYeri(sKamyon, k, kv && o.Akiyor ? 0.4f : 0f); o.Ses.DonguYeri(sTank, t, tv && o.Akiyor ? 0.6f : 0f);
        }
        const float Bas = 13f, Donme = 9f; // baştaki dönüş payı (m), uçta dönme süresi (sn)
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
                int y2 = Mathf.FloorToInt(trenYeri / b2); if (y2 != sonYon) { sonYon = y2; durak = Donme; o.Ses?.Yerde("ray", vagon[0].position, 0.35f); }
            }
            trenYuruyor = yuruyor;
            // Vagonlar dizide yerini korur. Lokomotif her uçta döner, yandan dolaşıp katarın öbür başına geçer: hep önde ve önüne doğru gider.
            float s = Bas + 46f + Mathf.PingPong(trenYeri, Mathf.Max(1f, boy)); bool geri = Mathf.FloorToInt(trenYeri / Mathf.Max(1f, boy)) % 2 != 0;
            for (int i = 1; i < vagon.Count; i++) { Vector3 p = Yer(s - 14.5f - 9.8f * (i - 1), out Vector3 y); vagon[i].SetPositionAndRotation(p + Vector3.up * 0.24f, Quaternion.LookRotation(y) * Quaternion.Euler(0f, -90f, 0f)); }
            float on = s, arka = s - 58.4f, d2 = 1f - Mathf.Clamp01(durak / Donme), don = Mathf.SmoothStep(0f, 1f, d2 / 0.22f), git = Mathf.SmoothStep(0f, 1f, (d2 - 0.24f) / 0.74f), yana = Mathf.SmoothStep(0f, 1f, git / 0.09f) * Mathf.SmoothStep(0f, 1f, (1f - git) / 0.09f);
            { float a = geri ? on : arka, b = geri ? arka : on; Vector3 p = Yer(Mathf.Lerp(a, b, git), out Vector3 y); var q = Quaternion.LookRotation(y); float aci = geri ? 180f * don : 180f + 180f * don; vagon[0].SetPositionAndRotation(p + q * Vector3.right * (3.5f * yana) + Vector3.up * 0.24f, q * Quaternion.Euler(0f, aci - 90f, 0f)); }
            if (durak > 0f && o.Akiyor && o.Mac.HatTamam) o.Efekt?.Baca(vagon[0].position + vagon[0].right * 3.9f + Vector3.up * 4.2f);
            if (!yuruyor) return;
            o.Efekt?.Baca(vagon[0].position + vagon[0].right * 3.9f + Vector3.up * 4.2f);
            sesSaati -= Time.deltaTime;
            if (sesSaati <= 0f) { sesSaati = Random.Range(28f, 50f); o.Ses?.Yerde("duduk", vagon[0].position, 0.4f); }
        }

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
            int nk = 0, ng = 0; var m = o.Mac; bool deniz = m.Ayar.Cikarma; float yavas = m.Hava == HavaDurumu.Yagmur || m.Hava == HavaDurumu.Firtina ? 0.5f : 1f;
            for (int i = 0; i < m.Bolgeler.Length; i++)
                for (int k = 0; k < m.Bolgeler[i].Kamyon; k++)
                    for (int a = 0; a < (deniz ? 1 : 3); a++)
                    {
                        o.Bolge(i, out var yer, out _); var yol = YolBul(deniz ? "gemi" : "kamyon", yer, out float son); if (yol == null) continue;
                        float uz = Boy(yol)[Boy(yol).Length - 1] * son, t = m.Saat * 40f * (deniz ? 9f : 15f) * yavas / uz + k * 0.41f + a * 15f / uz + i * 0.17f, r = Mathf.Repeat(t, 2f);
                        // Uçlarda yarım daire çizip döner, hiç geri gitmez.
                        float yari = deniz ? 9f : 5.5f, pay = yari * 1.6f / uz, u = Mathf.PingPong(t, 1f), aci = r < pay ? 90f - 90f * r / pay : r > 2f - pay ? 90f + 90f * (2f - r) / pay : r < 1f - pay ? 0f : r < 1f + pay ? 90f * (r - 1f + pay) / pay : 180f; bool bas = r < pay || r > 2f - pay; float al = Mathf.Clamp(u, pay, 1f - pay);
                        Vector3 p = Yolda(yol, al * son, out Vector3 y); float rad = aci * Mathf.Deg2Rad, yan = deniz ? 6f : 2.4f; Vector3 sg = new Vector3(y.z, 0f, -y.x); p += sg * (yan * Mathf.Cos(rad)) + y * (yari * Mathf.Sin(rad) * (bas ? -1f : 1f)); y = (y * Mathf.Cos(rad) - sg * Mathf.Sin(rad) * (bas ? -1f : 1f)).normalized;
                        if (deniz)
                        {
                            while (gemi.Count <= ng) gemi.Add(Instantiate(o.varliklar.mavna, transform).transform);
                            p.y = 0.05f * Mathf.Sin(Time.time + i); gemi[ng].gameObject.SetActive(true); gemi[ng++].SetPositionAndRotation(p, Quaternion.LookRotation(y) * Quaternion.Euler(0f, -90f, 0f)); continue;
                        }
                        while (kamyon.Count <= nk) kamyon.Add(Instantiate(o.Dost.kamyon, transform).transform);
                        float h = o.Yukseklik(p.x, p.z), h2 = o.Yukseklik(p.x + y.x * 3f, p.z + y.z * 3f);
                        p.y = h < 1.2f ? 3.1f : h; Vector3 bak = new Vector3(y.x, h < 1.2f || h2 < 1.2f ? 0f : Mathf.Clamp((h2 - h) / 3f, -0.4f, 0.4f), y.z);
                        var tr = kamyon[nk++]; tr.gameObject.SetActive(true); tr.SetPositionAndRotation(p, Quaternion.LookRotation(bak));
                        if (o.Akiyor && Random.value < 0.05f) o.Efekt?.YolTozu(p - y * 2.5f, yavas < 1f);
                    }
            for (; nk < kamyon.Count; nk++) kamyon[nk].gameObject.SetActive(false);
            for (; ng < gemi.Count; ng++) gemi[ng].gameObject.SetActive(false);
        }
    }
}
