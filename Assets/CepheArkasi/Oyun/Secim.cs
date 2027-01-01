using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CepheArkasi.Oyun
{
    public enum SecimTuru { Yok, Yapi, Tren, Bolge, Depo, Meydan }

    /// <summary>Taşınmak üzere seçilmiş birlik. Kaynak -1 ise yedektir, Tank -1 ise piyadedir.</summary>
    public sealed class TasimaEmri { public int Kaynak; public Sinif Sinif; public int Tank = -1; }

    /// <summary>Haritada sol tıkla seçim: bina, tren, cephe bölgesi, depo ve havaalanı. Arayüz yalnız seçilenin panelini gösterir.</summary>
    public sealed class Secim : MonoBehaviour
    {
        OyunYoneticisi o; Tasitlar tasit;
        public SecimTuru Tur { get; private set; }
        /// <summary>Yapıda YapiTuru, bölgede bölge sırası.</summary>
        public int Sira { get; private set; }
        public int No { get; private set; }
        public TasimaEmri Tasinan;
        LineRenderer halka, ust; Material mHalka, mUst;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); tasit = GetComponent<Tasitlar>();
            halka = Halka("Seçim halkası", out mHalka, new Color(1f, 0.80f, 0.25f, 0.95f)); ust = Halka("Üzerinde halkası", out mUst, new Color(1f, 1f, 1f, 0.55f));
        }

        LineRenderer Halka(string ad, out Material m, Color c)
        {
            var l = new GameObject(ad).AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.loop = true; l.positionCount = 56; l.useWorldSpace = true; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            m = new Material(o.varliklar.hayalet); m.SetColor("_BaseColor", c); l.sharedMaterial = m; l.enabled = false; return l;
        }
        public static void Ciz(OyunYoneticisi o, LineRenderer l, Vector3 p, float r)
        {
            l.enabled = true; var k = Camera.main; l.widthMultiplier = Mathf.Clamp((k != null ? Vector3.Distance(k.transform.position, p) : 500f) * 0.0045f, 0.4f, 4.5f);
            for (int i = 0; i < l.positionCount; i++) { float a = 2f * Mathf.PI * i / l.positionCount; Vector3 q = o.Zemin(p.x + Mathf.Cos(a) * r, p.z + Mathf.Sin(a) * r); q.y = Mathf.Max(0.3f, q.y) + 1f; l.SetPosition(i, q); }
        }

        public void Sec(SecimTuru t, int s = 0) { if (Tur == t && Sira == s) return; Tur = t; Sira = s; No++; Tasinan = null; o.Ses?.Cal(t == SecimTuru.Yok ? "kapat" : "sec", 0.45f); }
        public void Temizle() { if (Tur != SecimTuru.Yok) Sec(SecimTuru.Yok); }

        public Vector3 Merkez(SecimTuru t, int s, out float r)
        {
            r = 30f;
            switch (t)
            {
                case SecimTuru.Yapi: r = s == (int)YapiTuru.Istasyon ? 18f : 28f; return o.Insaat.YapiMerkezi((YapiTuru)s);
                case SecimTuru.Tren: r = 26f; return tasit.TrenOrtasi;
                case SecimTuru.Bolge: r = 44f; o.Bolge(Mathf.Min(s, o.Mac.Bolgeler.Length - 1), out var y, out _); return y;
                case SecimTuru.Depo: r = 32f; return o.Zemin(o.Harita.depo.V);
                default: r = 40f; return o.Zemin(o.Harita.meydan.V + new Vector3(30f, 0f, 3f));
            }
        }

        public string Ad(SecimTuru t, int s) => t == SecimTuru.Yapi ? Mac.YapiAdi((YapiTuru)s) : t == SecimTuru.Tren ? "Tren" : t == SecimTuru.Bolge ? o.Mac.Bolgeler[Mathf.Min(s, o.Mac.Bolgeler.Length - 1)].Ad : t == SecimTuru.Depo ? "Ana depo" : t == SecimTuru.Meydan ? "Havaalanı" : "";

        /// <summary>İmlecin altındaki seçilebilir şey.</summary>
        bool Altinda(Vector3 p, out SecimTuru t, out int s)
        {
            t = SecimTuru.Yok; s = 0; float en = 1f; var k = Camera.main.GetComponent<CepheKamerasi>(); float pay = Mathf.Lerp(0f, 14f, Mathf.InverseLerp(300f, 1200f, k != null ? k.mesafe : 600f));
            void Dene(SecimTuru q, int i, float agirlik) { Vector3 c = Merkez(q, i, out float r); float d = new Vector2(c.x - p.x, c.z - p.z).magnitude / (r + pay) * agirlik; if (d >= en) return; en = d; tt = q; ss = i; }
            tt = SecimTuru.Yok; ss = 0;
            for (int i = 0; i < o.Mac.Bolgeler.Length; i++) Dene(SecimTuru.Bolge, i, 1f);
            foreach (var y in o.Mac.Yapilar) Dene(SecimTuru.Yapi, (int)y.Tur, 0.9f);
            Dene(SecimTuru.Depo, 0, 0.95f); Dene(SecimTuru.Meydan, 0, 1f);
            if (tasit.TrenVar && tasit.TreneUzaklik(p) < 7f + pay * 0.8f) { tt = SecimTuru.Tren; ss = 0; }
            t = tt; s = ss; return t != SecimTuru.Yok;
        }
        SecimTuru tt; int ss;

        public string UstYazi { get; private set; } = "";

        void Update()
        {
            UstYazi = ""; ust.enabled = false; if (Pencere.Acik) return; bool serbest = CepheKamerasi.SerbestBakis;
            var f = Mouse.current; var k = Keyboard.current; bool bitti = o.Mac.Durum == MacDurumu.Kazanildi || o.Mac.Durum == MacDurumu.Kaybedildi;
            if (o.Insaat.Arac != InsaatAraci.Yok || bitti) { if (Tur != SecimTuru.Yok) { Tur = SecimTuru.Yok; No++; } halka.enabled = false; return; }
            if (Tur == SecimTuru.Yapi && o.Mac.Bul((YapiTuru)Sira) == null || Tur == SecimTuru.Tren && !tasit.TrenVar || Tur == SecimTuru.Bolge && Sira >= o.Mac.Bolgeler.Length) { Tur = SecimTuru.Yok; No++; }
            if (Tur == SecimTuru.Yok) halka.enabled = false; else { Vector3 m = Merkez(Tur, Sira, out float r); Ciz(o, halka, m, r + Mathf.Sin(Time.unscaledTime * 3f)); }
            if (k != null && k.escapeKey.wasPressedThisFrame || f != null && f.rightButton.wasPressedThisFrame) { if (Tasinan != null) { Tasinan = null; No++; } else Temizle(); return; }
            if (f == null || serbest || OyunArayuzu.FareArayuzde || Camera.main == null) return;
            if (!o.Insaat.Isin(Camera.main.ScreenPointToRay(f.position.ReadValue()), out var p)) return;
            bool var = Altinda(p, out var t, out int s);
            if (var) { Ciz(o, ust, Merkez(t, s, out float r2), r2); UstYazi = Tasinan != null && t == SecimTuru.Bolge ? "Buraya gönder: " + Ad(t, s) : Ad(t, s); } else if (Tasinan != null) UstYazi = "Hedef cepheye tıkla";
            if (!f.leftButton.wasPressedThisFrame) return;
            if (Tasinan != null && var && t == SecimTuru.Bolge) { Gonder(s); return; }
            if (var) Sec(t, s); else Temizle();
        }

        /// <summary>Taşınmak üzere seçilen birliği hedef cepheye yollar.</summary>
        public bool Gonder(int hedef)
        {
            var q = Tasinan; if (q == null) return false; var m = o.Mac;
            bool oldu = q.Tank >= 0 ? m.TankTasi(q.Kaynak, hedef, (TankTuru)q.Tank) : m.Tasi(q.Kaynak, hedef, q.Sinif);
            if (oldu) { o.Ses?.Cal(q.Tank >= 0 ? "tank" : "kamyon", 0.6f); Tasinan = null; No++; }
            else { o.Ses?.Cal("hata", 0.5f); o.GetComponent<OyunArayuzu>().Uyar(m.TasimaEngeli(q.Kaynak, hedef, q.Tank >= 0) ?? "Taşınacak birlik kalmadı"); }
            return oldu;
        }
    }
}
