using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Kural çekirdeğini çalıştırır ve sahnedeki parçaları birbirine bağlar.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class OyunYoneticisi : MonoBehaviour
    {
        public Varliklar varliklar;
        public TextAsset veri;
        public int bolum;
        public Terrain arazi;
        public Light gunes;
        public Renderer su;
        public Material ot;
        [Tooltip("0 ise her maçta farklı düşman planı kurulur.")] public int tohum;

        public Mac Mac { get; private set; }
        public HaritaVerisi Harita { get; private set; }
        public Efektler Efekt { get; private set; }
        public Ses Ses { get; private set; }
        public InsaatKipi Insaat { get; private set; }
        public Engeller Engel { get; private set; }
        public Otlar Otlar { get; private set; }
        public YolBulucu Yollar { get; private set; }
        public Secim Secim { get; private set; }
        public Ogretici Ogretici { get; private set; }
        public readonly List<string> Olaylar = new List<string>();
        public string SonOlay = ""; public float SonOlayZamani = -99f;
        public float Hiz = 1f;
        public MilletVarligi Dost => varliklar.milletler[(int)Mac.Ayar.Millet];
        public MilletVarligi Dusman => varliklar.milletler[Mac.Ayar.Millet == Millet.Almanya ? 5 : Mac.Ayar.Millet == Millet.Sscb ? (int)Millet.Almanya : 4];
        /// <summary>Kurallar işliyor mu: savaş sürüyor ve durdurulmamış.</summary>
        public bool Akiyor => Mac != null && Mac.Durum == MacDurumu.Savas && !Mac.Durduruldu && Hiz > 0f;

        void Awake()
        {
            Harita = JsonUtility.FromJson<HaritaVerisi>(veri.text);
            Efekt = GetComponent<Efektler>(); Ses = GetComponent<Ses>();
            // Ray için kazılan yerler dosyaya yazılmasın diye arazinin kopyasıyla oynanır.
            zemin = Instantiate(arazi.terrainData); arazi.terrainData = zemin; arazi.GetComponent<TerrainCollider>().terrainData = zemin;
            var ag = gameObject.AddComponent<Agaclar>(); ag.Kur(arazi); Otlar = gameObject.AddComponent<Otlar>(); Engel = new Engeller(arazi, ag, Otlar); gameObject.AddComponent<GoruntuAyari>();
            YeniMac();
            Insaat = gameObject.AddComponent<InsaatKipi>();
            gameObject.AddComponent<Birlikler>();
            gameObject.AddComponent<Tasitlar>();
            gameObject.AddComponent<Ucaklar>(); Yollar = new YolBulucu(this); Secim = gameObject.AddComponent<Secim>(); Ogretici = gameObject.AddComponent<Ogretici>();
        }

        static Nokta N(HaritaNoktasi p) => new Nokta(p.x, p.z);

        void YeniMac()
        {
            Mac = new Mac(Ayar.Bolum(bolum, Oturum.Zorluk), tohum != 0 ? tohum : System.Environment.TickCount);
            Mac.HaritayiVer(Harita.cephe.Select(N).ToArray(), Harita.yatak.Select(N).ToArray(), Harita.ikinci.Select(N).ToArray());
            Mac.Uretildi += (t, u) => Ses?.Cal("uretildi", 0.7f);
            Mac.Olay += m => { SonOlay = m; SonOlayZamani = Time.unscaledTime; Olaylar.Insert(0, $"{Mac.Saat:0.0}  {m}"); if (Olaylar.Count > 40) Olaylar.RemoveAt(40); };
        }

        void Update()
        {
            Mac.Ilerlet(Time.deltaTime * Hiz);
            if (Mac.Durum == MacDurumu.Kazanildi && !bildirildi) { bildirildi = true; Oturum.BolumuBitir(bolum); Ses?.Cal("zafer"); }
            else if (Mac.Durum == MacDurumu.Kaybedildi && !bildirildi) { bildirildi = true; Ses?.Cal("yenilgi"); }
        }
        bool bildirildi;

        // ---------------- Arazi yardımcıları ----------------

        TerrainData zemin;
        void OnDestroy() { if (zemin != null) Destroy(zemin); }

        /// <summary>Rayın altında kalan tümseği eğimli bir yarma olarak kazar.</summary>
        public void Yar(List<Vector3> yol)
        {
            const float En = 11f; Vector3 k = arazi.transform.position, b = zemin.size; int r = zemin.heightmapResolution - 1; float mx = b.x / r, mz = b.z / r;
            float x0 = yol.Min(p => p.x) - En, x1 = yol.Max(p => p.x) + En, z0 = yol.Min(p => p.z) - En, z1 = yol.Max(p => p.z) + En;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((x0 - k.x) / mx), 0, r), i1 = Mathf.Clamp(Mathf.CeilToInt((x1 - k.x) / mx), 0, r), j0 = Mathf.Clamp(Mathf.FloorToInt((z0 - k.z) / mz), 0, r), j1 = Mathf.Clamp(Mathf.CeilToInt((z1 - k.z) / mz), 0, r);
            var h = zemin.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); bool degisti = false; int en = Mathf.CeilToInt(En / mx), ez = Mathf.CeilToInt(En / mz);
            for (int s = 0; s < yol.Count - 1; s++) for (int a = 0; a < 4; a++)
            {
                Vector3 p = Vector3.Lerp(yol[s], yol[s + 1], a / 4f); int ci = Mathf.RoundToInt((p.x - k.x) / mx), cj = Mathf.RoundToInt((p.z - k.z) / mz);
                if (Ornek(h, ci - i0, cj - j0) * b.y + k.y < p.y - 0.3f && a > 0) continue;
                for (int j = Mathf.Max(j0, cj - ez); j <= Mathf.Min(j1, cj + ez); j++) for (int i = Mathf.Max(i0, ci - en); i <= Mathf.Min(i1, ci + en); i++)
                {
                    float dx = k.x + i * mx - p.x, dz = k.z + j * mz - p.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > En) continue;
                    float y = (p.y - 0.4f + Mathf.Max(0f, d - 2.8f) * 0.85f - k.y) / b.y; if (h[j - j0, i - i0] > y) { h[j - j0, i - i0] = y; degisti = true; }
                }
            }
            if (degisti) zemin.SetHeights(i0, j0, h);
        }

        /// <summary>Binanın altını düzler: tümseği keser, çukuru doldurur, kenarı yumuşak bir şevle araziye bağlar.</summary>
        public void Duzle(Vector3 merkez, float yon, float hx, float hz, float y)
        {
            const float S = 13f; Vector3 k = arazi.transform.position, b = zemin.size; int r = zemin.heightmapResolution - 1; float mx = b.x / r, mz = b.z / r, R = Mathf.Sqrt(hx * hx + hz * hz) + S;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((merkez.x - R - k.x) / mx), 0, r), i1 = Mathf.Clamp(Mathf.CeilToInt((merkez.x + R - k.x) / mx), 0, r), j0 = Mathf.Clamp(Mathf.FloorToInt((merkez.z - R - k.z) / mz), 0, r), j1 = Mathf.Clamp(Mathf.CeilToInt((merkez.z + R - k.z) / mz), 0, r);
            var h = zemin.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); var ters = Quaternion.Inverse(Quaternion.Euler(0f, yon, 0f)); float hy = (y - k.y) / b.y;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                Vector3 p = ters * new Vector3(k.x + i * mx - merkez.x, 0f, k.z + j * mz - merkez.z); float u = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - hx), Mathf.Max(0f, Mathf.Abs(p.z) - hz)).magnitude; if (u >= S) continue;
                float e = h[j - j0, i - i0]; if (e * b.y + k.y < 0.4f) continue; h[j - j0, i - i0] = Mathf.Lerp(hy, e, Mathf.SmoothStep(0f, 1f, u / S));
            }
            zemin.SetHeights(i0, j0, h);
        }
        static float Ornek(float[,] h, int i, int j) => h[Mathf.Clamp(j, 0, h.GetLength(0) - 1), Mathf.Clamp(i, 0, h.GetLength(1) - 1)];

        public float Yukseklik(float x, float z) => arazi.SampleHeight(new Vector3(x, 0f, z)) + arazi.transform.position.y;
        /// <summary>Askerin bastığı yer: arazi ya da rıhtım üstü.</summary>
        public float Basilan(float x, float z) => Engel.Ust(x, z, Yukseklik(x, z));
        public Vector3 Zemin(float x, float z) => new Vector3(x, Yukseklik(x, z), z);
        public Vector3 Zemin(Vector3 p) => Zemin(p.x, p.z);

        /// <summary>Etkin hattaki bölgenin yeri ve düşmana bakan yönü.</summary>
        public void Bolge(int i, out Vector3 yer, out Quaternion yon)
        {
            var d = Mac.IkinciHat ? Harita.ikinci : Harita.cephe;
            var p = d[Mathf.Min(i, d.Length - 1)];
            yon = Quaternion.Euler(0f, p.aci, 0f); yer = Zemin(p.x, p.z);
        }

        public Vector3 HedefYeri(int h)
        {
            if (h == Hedef.Maden) { var m = Mac.Bul(YapiTuru.Maden); return m != null ? Zemin(m.Yer.X, m.Yer.Z) : Zemin(Harita.yatak[0].V); }
            if (h == Hedef.Depo) return Zemin(Harita.depo.V);
            if (h == Hedef.Kopru)
            {
                var r = Mac.ZayifKesim() ?? Mac.Raylar.FirstOrDefault(q => q.Kopuk);
                return r != null ? Zemin((r.A.X + r.B.X) / 2f, (r.A.Z + r.B.Z) / 2f) : Zemin(Harita.depo.V);
            }
            Bolge(Mathf.Min(h - Hedef.Cephe, Mac.Bolgeler.Length - 1), out var y, out _);
            return y;
        }
    }
}
