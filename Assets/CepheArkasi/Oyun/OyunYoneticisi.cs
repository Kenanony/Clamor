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
        public Asfalt Asfalt { get; private set; }
        public Secim Secim { get; private set; }
        public Ogretici Ogretici { get; private set; }
        public Donanma Donanma { get; private set; }
        public readonly List<string> Olaylar = new List<string>();
        public string SonOlay = ""; public float SonOlayZamani = -99f;
        float hiz = 1f;
        /// <summary>Oyun hızı; ayarlar menüsü açıkken sıfır okunur.</summary>
        public float Hiz { get => Pencere.Acik ? 0f : hiz; set => hiz = value; }
        public BasarimTakip Takip { get; private set; } float takipSaati;
        public MilletVarligi Dost => varliklar.milletler[(int)Mac.Ayar.Millet];
        public MilletVarligi Dusman => varliklar.milletler[Mac.Ayar.Millet == Millet.Almanya ? 5 : Mac.Ayar.Millet == Millet.Sscb ? (int)Millet.Almanya : 4];
        /// <summary>Kurallar işliyor mu: savaş sürüyor ve durdurulmamış.</summary>
        public bool Akiyor => Mac != null && Mac.Durum == MacDurumu.Savas && !Mac.Durduruldu && Hiz > 0f;

        void Awake()
        {
            Harita = JsonUtility.FromJson<HaritaVerisi>(veri.text);
            Efekt = GetComponent<Efektler>(); Ses = GetComponent<Ses>();
            // Ray için kazılan yerler dosyaya yazılmasın diye arazinin kopyasıyla oynanır.
            ilkZemin = arazi.terrainData; zemin = Instantiate(arazi.terrainData); arazi.terrainData = zemin; arazi.GetComponent<TerrainCollider>().terrainData = zemin;
            KabartiKapat(new List<Vector3>(), 0f); var ag = gameObject.AddComponent<Agaclar>(); ag.Kur(arazi); Otlar = gameObject.AddComponent<Otlar>(); Engel = new Engeller(arazi, ag, Otlar, Harita.yol); foreach (var r in Harita.rota) if (r.tur == "kamyon") for (int i = 1; i < r.nokta.Length; i++) { var l = new List<Vector3>(); float d = Vector3.Distance(r.nokta[i - 1].V, r.nokta[i].V); for (float s = 0f; s <= d; s += 2f) l.Add(Vector3.Lerp(r.nokta[i - 1].V, r.nokta[i].V, d < 0.01f ? 0f : s / d)); Engel.YolEkle(l, 9f); } gameObject.AddComponent<GoruntuAyari>();
            YeniMac();
            Asfalt = new Asfalt(this); Insaat = gameObject.AddComponent<InsaatKipi>();
            gameObject.AddComponent<Birlikler>();
            gameObject.AddComponent<Tasitlar>(); Donanma = gameObject.AddComponent<Donanma>();
            gameObject.AddComponent<Ucaklar>(); Yollar = new YolBulucu(this); Secim = gameObject.AddComponent<Secim>(); Ogretici = gameObject.AddComponent<Ogretici>();
        }

        static Nokta N(HaritaNoktasi p) => new Nokta(p.x, p.z);

        void YeniMac()
        {
            var ayar = Ayar.Bolum(bolum, Oturum.Zorluk); ayar.RastgeleOlay = true; Mac = new Mac(ayar, tohum != 0 ? tohum : System.Environment.TickCount);
            Mac.HaritayiVer(Harita.cephe.Select(N).ToArray(), Harita.yatak.Select(N).ToArray(), Harita.ikinci.Select(N).ToArray());
            Mac.OlayOldu += OlayGoster;
            Takip = new BasarimTakip(Mac, bolum); Takip.Kazanildi += k => Basarimlar.Ver(k); Takip.TankImha += Basarimlar.TankSay;
            Mac.Uretildi += (t, u) => Ses?.Cal("uretildi", 0.7f);
            Mac.Olay += m => { SonOlay = m; SonOlayZamani = Time.unscaledTime; Olaylar.Insert(0, $"{Mac.Saat:0.0}  {m}"); if (Olaylar.Count > 40) Olaylar.RemoveAt(40); };
        }

        void Update()
        {
            Mac.Ilerlet(Time.deltaTime * Hiz);
            takipSaati -= Time.unscaledDeltaTime; if (takipSaati <= 0f || Mac.Durum == MacDurumu.Kazanildi && !bildirildi) { takipSaati = 0.5f; Takip.Denetle(); }
            if (Mac.Durum == MacDurumu.Kazanildi && !bildirildi) { bildirildi = true; Oturum.BolumuBitir(bolum); Basarimlar.Denetle(); Ses?.Cal("zafer"); }
            else if (Mac.Durum == MacDurumu.Kaybedildi && !bildirildi) { bildirildi = true; Ses?.Cal("yenilgi"); }
        }
        bool bildirildi;

        /// <summary>Gösterilmeyi bekleyen telgraflar.</summary>
        public readonly Queue<OlayBilgi> Telgraflar = new Queue<OlayBilgi>();
        void OlayGoster(OlayBilgi b)
        {
            Telgraflar.Enqueue(b);
            if (b.Tur == OlayTuru.Sabotaj && b.Yer is Nokta n) { Vector3 p = Zemin(n.X, n.Z); var r = Insaat.KopukYer(out var ky) ? ky : p; Efekt.Patlama(r + Vector3.up * 0.5f, 1.2f, false); Ses?.Yerde("patlama", r, 0.9f); }
            else if (b.Tur == OlayTuru.FabrikaYangini && b.Yapi is YapiTuru t) { Vector3 c = Insaat.YapiMerkezi(t); foreach (var q in new[] { new Vector3(-5f, 5f, 0f), new Vector3(4f, 6f, 3f), new Vector3(0f, 5f, -5f) }) Efekt.Yangin(c + q, Mac.Ayar.SaatSaniye * 0.9f); }
            else if (b.Tur == OlayTuru.KonvoyVuruldu && b.Bolge >= 0) { Vector3 p = GetComponent<Tasitlar>().KolYeri(b.Bolge); Efekt.Patlama(p + Vector3.up, 1.1f, false); Efekt.Yangin(p, 14f); Ses?.Yerde("patlama", p, 0.8f); }
        }

        // ---------------- Arazi yardımcıları ----------------

        TerrainData zemin, ilkZemin; Texture2D duzMaske; Color32[] duzBoya; bool duzKirli;
        // Ekran kartı silinen dokuyu ve araziyi okumasın diye önce bağları kopar.
        void OnDestroy() { Shader.SetGlobalTexture("_DuzMaske", Texture2D.blackTexture); if (arazi != null) arazi.enabled = false; if (zemin != null) Destroy(zemin); if (duzMaske != null) Destroy(duzMaske); Shader.SetGlobalTexture("_CukurMaske", Texture2D.blackTexture); if (cukurMaske != null) Destroy(cukurMaske); }

        /// <summary>Yol ve pist altında arazinin kabartısını kapatır; taş ve ot asfalttan fışkırmaz.</summary>
        public void KabartiKapat(List<Vector3> n, float r)
        {
            const int En = 1400, Bo = 1540; if (duzMaske == null) { duzMaske = new Texture2D(En, Bo, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp }; duzBoya = new Color32[En * Bo]; duzMaske.SetPixels32(duzBoya); duzMaske.Apply(false); Shader.SetGlobalTexture("_DuzMaske", duzMaske); }
            for (int i = 1; i < n.Count; i++) { float d = Vector3.Distance(n[i - 1], n[i]); for (float s = 0f; s <= d; s += 1f) { Vector3 p = Vector3.Lerp(n[i - 1], n[i], d < 0.01f ? 0f : s / d); int cx = Mathf.RoundToInt(p.x + 699.5f), cz = Mathf.RoundToInt(p.z + 839.5f), q = Mathf.CeilToInt(r + 1.5f); for (int z = Mathf.Max(0, cz - q); z <= Mathf.Min(Bo - 1, cz + q); z++) for (int x = Mathf.Max(0, cx - q); x <= Mathf.Min(En - 1, cx + q); x++) { float dx = x - 699.5f - p.x, dz = z - 839.5f - p.z; byte v = (byte)(255f * Mathf.Clamp01((r + 1.5f - Mathf.Sqrt(dx * dx + dz * dz)) / 1.5f)); int k = z * En + x; if (v > duzBoya[k].r) duzBoya[k] = new Color32(v, v, v, 255); } } }
            duzKirli = true;
        }
        // ---------------- Bomba çukurları ----------------

        Texture2D cukurMaske; bool cukurKirli; readonly Queue<(Vector3 p, float g)> cukurlar = new Queue<(Vector3, float)>();
        /// <summary>Çukur açıldı: yeri ve yarıçapı.</summary>
        public event System.Action<Vector3, float> CukurAcildi;
        public int CukurSayisi { get; private set; }
        /// <summary>Patlamanın gücüne göre gerçek bir çukur kazar; kareyi yormasın diye sıraya girer.</summary>
        public void Cukur(Vector3 p, float guc) { if (cukurlar.Count < 24) cukurlar.Enqueue((p, guc)); }

        void CukurKaz(Vector3 p, float guc)
        {
            float r = Mathf.Clamp(guc * 3.4f, 1.5f, 7f), derin = r * 0.42f; if (Yukseklik(p.x, p.z) < 0.7f || Engel.Dolu(p, 0.5f)) return;
            foreach (var y in Insaat.RayYollari) foreach (var n in y) if ((new Vector2(n.x - p.x, n.z - p.z)).sqrMagnitude < (r + 3f) * (r + 3f)) return;
            float D = r * 1.75f; Vector3 k = arazi.transform.position, b = zemin.size; int nn = zemin.heightmapResolution - 1; float mx = b.x / nn, mz = b.z / nn;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((p.x - D - k.x) / mx), 0, nn), i1 = Mathf.Clamp(Mathf.CeilToInt((p.x + D - k.x) / mx), 0, nn), j0 = Mathf.Clamp(Mathf.FloorToInt((p.z - D - k.z) / mz), 0, nn), j1 = Mathf.Clamp(Mathf.CeilToInt((p.z + D - k.z) / mz), 0, nn);
            var h = zemin.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); var h0 = ilkZemin.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
            // Çevrenin eğimli düzlemi: büyük bomba siperin duvarını da setini de bu düzleme indirip çukurunu ona açar.
            float s1 = 0f, sx = 0f, sz = 0f, sxx = 0f, szz = 0f, sy = 0f, sxy = 0f, szy = 0f;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = k.x + i * mx - p.x, z = k.z + j * mz - p.z; if (x * x + z * z > D * D) continue; float y = h[j - j0, i - i0] * b.y + k.y; s1++; sx += x; sz += z; sxx += x * x; szz += z * z; sy += y; sxy += x * y; szy += z * y; }
            if (s1 < 6f) return; float or = sy / s1, ex = sxy / Mathf.Max(1f, sxx), ez = szy / Mathf.Max(1f, szz); ex -= or * sx / Mathf.Max(1f, sxx); ez -= or * sz / Mathf.Max(1f, szz); float faz = Random.value * 6.28f, yik = Mathf.InverseLerp(0.75f, 1.15f, guc);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float x = k.x + i * mx - p.x, z = k.z + j * mz - p.z, a = Mathf.Atan2(z, x), d = Mathf.Sqrt(x * x + z * z) / (r * (1f + 0.13f * Mathf.Sin(a * 3f + faz) + 0.08f * Mathf.Sin(a * 7f - faz * 2f))); if (d > 1.7f) continue;
                float e = h[j - j0, i - i0] * b.y + k.y; if (e < 0.55f) continue; float ilk = h0[j - j0, i - i0] * b.y + k.y;
                float tas = d < 1f ? -derin * (1f - d * d) : 0f; tas += derin * 0.34f * Mathf.Exp(-(d - 1.16f) * (d - 1.16f) / 0.05f) * (0.75f + 0.25f * Mathf.Sin(a * 5f + faz));
                float taban = Mathf.Lerp(e, or + ex * x + ez * z, yik * Mathf.Clamp01((1.45f - d) / 0.45f)), y = taban + tas; y = Mathf.Clamp(y, Mathf.Min(e, ilk - 2.6f), Mathf.Max(e, ilk + 1.3f)); h[j - j0, i - i0] = Mathf.Clamp01((Mathf.Max(y, 0.45f) - k.y) / b.y);
            }
            zemin.SetHeights(i0, j0, h); CukurSayisi++; CukurBoya(p, r); Engel.Yik(p, r * 1.15f); Asfalt?.Yenile(p, r + 4f); CukurAcildi?.Invoke(p, r);
        }

        /// <summary>Savrulan taze toprak (G) ve is (R) arazi gölgelendiricisine maskeyle gider.</summary>
        void CukurBoya(Vector3 p, float r)
        {
            const int En = 1400, Bo = 1540; if (cukurMaske == null) { cukurMaske = new Texture2D(En, Bo, TextureFormat.RG16, false, true) { wrapMode = TextureWrapMode.Clamp }; var bos = cukurMaske.GetRawTextureData<byte>(); for (int i = 0; i < bos.Length; i++) bos[i] = 0; cukurMaske.Apply(false); Shader.SetGlobalTexture("_CukurMaske", cukurMaske); }
            var m = cukurMaske.GetRawTextureData<byte>(); float R = r * 3f; float faz = Random.value * 6.28f;
            for (int z = Mathf.Max(0, (int)(p.z + 840f - R)); z <= Mathf.Min(Bo - 1, (int)(p.z + 840f + R)); z++) for (int x = Mathf.Max(0, (int)(p.x + 700f - R)); x <= Mathf.Min(En - 1, (int)(p.x + 700f + R)); x++)
            {
                float dx = x + 0.5f - 700f - p.x, dz = z + 0.5f - 840f - p.z, a = Mathf.Atan2(dz, dx), d = Mathf.Sqrt(dx * dx + dz * dz) / r, isin = 1f + 0.35f * Mathf.Sin(a * 9f + faz) * Mathf.Sin(a * 4f - faz); int k = (z * En + x) * 2;
                m[k + 1] = (byte)Mathf.Max(m[k + 1], 255f * Mathf.Clamp01((1.9f * isin - d) / 0.8f)); m[k] = (byte)Mathf.Max(m[k], 235f * Mathf.Clamp01(1.25f - d * 0.55f / isin));
            }
            cukurKirli = true;
        }

        void LateUpdate() { if (cukurlar.Count > 0) { var c = cukurlar.Dequeue(); CukurKaz(c.p, c.g); } if (cukurKirli) { cukurKirli = false; cukurMaske.Apply(false); } if (!duzKirli) return; duzKirli = false; duzMaske.SetPixels32(duzBoya); duzMaske.Apply(false); }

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

        /// <summary>Bir çizginin çevresindeki araziyi değiştirir. f(uzaklık, çizgi boyunca yer, eski yükseklik) yeni yüksekliği verir.</summary>
        public void Isle(List<Vector3> cizgi, float r, System.Func<float, float, float, float> f)
        {
            Vector3 k = arazi.transform.position, b = zemin.size; int n = zemin.heightmapResolution - 1; float mx = b.x / n, mz = b.z / n;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((cizgi.Min(p => p.x) - r - k.x) / mx), 0, n), i1 = Mathf.Clamp(Mathf.CeilToInt((cizgi.Max(p => p.x) + r - k.x) / mx), 0, n), j0 = Mathf.Clamp(Mathf.FloorToInt((cizgi.Min(p => p.z) - r - k.z) / mz), 0, n), j1 = Mathf.Clamp(Mathf.CeilToInt((cizgi.Max(p => p.z) + r - k.z) / mz), 0, n);
            var h = zemin.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float x = k.x + i * mx, z = k.z + j * mz, en = r, yer = 0f, t = 0f; bool var = false;
                for (int s = 1; s < cizgi.Count; s++) { float ax = cizgi[s - 1].x, az = cizgi[s - 1].z, dx = cizgi[s].x - ax, dz = cizgi[s].z - az, l2 = dx * dx + dz * dz, l = Mathf.Sqrt(l2), u = l2 < 1e-6f ? 0f : Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / l2), ex = ax + dx * u - x, ez = az + dz * u - z, d = Mathf.Sqrt(ex * ex + ez * ez); if (d < en) { en = d; yer = t + l * u; var = true; } t += l; }
                if (var) h[j - j0, i - i0] = Mathf.Clamp01((f(en, yer, h[j - j0, i - i0] * b.y + k.y) - k.y) / b.y);
            }
            zemin.SetHeights(i0, j0, h);
        }

        /// <summary>Yolu ray seviyesine yumuşak rampayla çıkarır.</summary>
        public void Rampa(Gecit g)
        {
            const float L = 17f; var c = new List<Vector3> { g.yer - g.yon * L, g.yer + g.yon * L };
            Isle(c, g.gen / 2f + 3.5f, (d, s, e) => { float t = Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, Mathf.Abs(s - L) - 2.4f) / (L - 2.4f)), yan = Mathf.SmoothStep(0f, 1f, (d - g.gen / 2f) / 3.5f); return e < 0.4f ? e : Mathf.Lerp(Mathf.Lerp(g.yer.y + 0.02f, e, t), e, yan); }); Asfalt?.Yenile(g.yer, L + 3f);
        }

        /// <summary>Çalışma sırasında siper kazar: haritadaki siperlerle aynı kesit.</summary>
        public void SiperKaz(List<Vector3> c, float derin)
        {
            Isle(c, 5.5f, (d, s, e) => { if (e < 0.5f) return e; float dr = Mathf.Min(derin, Mathf.Max(0f, e - 0.45f)); return e - dr * (1f - Mathf.SmoothStep(0f, 1f, (d - 0.7f) / 1f)) + 0.75f * Mathf.Exp(-(d - 2.9f) * (d - 2.9f) / 0.81f); });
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
        Tasitlar tasit;
        /// <summary>Tren hareket ederken bu noktaya değecek kadar yakın mı.</summary>
        public bool TrenYolda(Vector3 p) { if (tasit == null) tasit = GetComponent<Tasitlar>(); return tasit != null && tasit.TrenYuruyor && tasit.TreneUzaklik(p) < 7.5f; }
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
