using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CepheArkasi.Oyun
{
    public enum InsaatAraci { Yok, Maden, Fabrika, Istasyon, Ray, Sok, Kisla, TankFabrikasi, UcakFabrikasi, Asfalt }

    /// <summary>Oyuncunun yapı yerleştirmesi, ray güzergâhını çizmesi ve sökmesi. Bedeli ve kuralları Core belirler, araziyi burası ölçer.</summary>
    public sealed class InsaatKipi : MonoBehaviour
    {
        /// <summary>Ray, tümsekleri en çok bu kadar kazarak geçer.</summary>
        const float Adim = 4f, Yarma = 4.5f;
        public InsaatAraci Arac { get; private set; }
        /// <summary>İmlecin yanında gösterilen bedel ya da engel.</summary>
        public string Aciklama { get; private set; } = "";
        public bool Uygun { get; private set; }

        OyunYoneticisi o;
        TerrainCollider arazi;
        GameObject hayalet; Material hayaletMal;
        readonly Dictionary<Yapi, GameObject> yapilar = new Dictionary<Yapi, GameObject>();
        readonly Dictionary<RayKesimi, RayGorunumu> raylar = new Dictionary<RayKesimi, RayGorunumu>();
        RayGorunumu onizleme;
        float aci;
        bool zincir; Vector3 zincirUcu, zincirYonu;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); arazi = o.arazi.GetComponent<TerrainCollider>();
            hayaletMal = new Material(o.varliklar.hayalet);
            onizleme = new RayGorunumu(o, transform, hayaletMal);
        }

        public void Sec(InsaatAraci a)
        {
            if (Arac == a) a = InsaatAraci.Yok;
            Arac = a; zincir = false; Aciklama = "";
            if (hayalet != null) Destroy(hayalet);
            onizleme.Gizle(); AsfaltIsigi(null);
            if (a == InsaatAraci.Asfalt || a == InsaatAraci.Yok || a == InsaatAraci.Ray || a == InsaatAraci.Sok) return;
            hayalet = Kur(Model(Turu(a)), Vector3.zero, 0f, Kaydirma(Turu(a)));
            foreach (var r in hayalet.GetComponentsInChildren<Renderer>()) { var m = new Material[r.sharedMaterials.Length]; for (int i = 0; i < m.Length; i++) m[i] = hayaletMal; r.sharedMaterials = m; r.shadowCastingMode = ShadowCastingMode.Off; }
        }

        // Yapı rayın yanına oturur: bağlantı noktası binanın önündeki raydır.
        static float Kaydirma(YapiTuru t) => t == YapiTuru.Istasyon ? 10f : Mac.UretimBinasi(t) ? 0f : 24f;
        static float Yari(YapiTuru t) => t == YapiTuru.Istasyon ? 9f : 20f;
        static YapiTuru Turu(InsaatAraci a) => a == InsaatAraci.Maden ? YapiTuru.Maden : a == InsaatAraci.Fabrika ? YapiTuru.Fabrika : a == InsaatAraci.Istasyon ? YapiTuru.Istasyon : a == InsaatAraci.Kisla ? YapiTuru.Kisla : a == InsaatAraci.TankFabrikasi ? YapiTuru.TankFabrikasi : YapiTuru.UcakFabrikasi;
        GameObject Model(YapiTuru t) { var v = o.varliklar; return t == YapiTuru.Maden ? v.maden : t == YapiTuru.Fabrika ? v.fabrika : t == YapiTuru.Istasyon ? v.istasyon : t == YapiTuru.Kisla ? v.kisla : t == YapiTuru.TankFabrikasi ? v.tankFabrikasi : v.ucakFabrikasi; }

        /// <summary>Binanın ortası; ray bağlantı noktası değil, gövdenin yeri.</summary>
        public Vector3 YapiMerkezi(YapiTuru t)
        {
            var y = o.Mac.Bul(t); if (y == null) return Vector3.zero;
            return yapilar.TryGetValue(y, out var g) ? o.Zemin(g.transform.position - g.transform.forward * Kaydirma(t)) : o.Zemin(y.Yer.X, y.Yer.Z);
        }
        public Transform YapiNesnesi(YapiTuru t) { var y = o.Mac.Bul(t); return y != null && yapilar.TryGetValue(y, out var g) ? g.transform : null; }
        public bool Isin(Ray r, out Vector3 p) { bool v = arazi.Raycast(r, out var h, 5000f); p = h.point; return v; }

        GameObject Kur(GameObject p, Vector3 yer, float yon, float kay)
        {
            var kok = new GameObject(p.name); kok.transform.SetParent(transform);
            var g = Instantiate(p, kok.transform); g.transform.localPosition = new Vector3(0f, 0f, -kay); g.transform.localRotation = Quaternion.identity;
            kok.transform.SetPositionAndRotation(yer, Quaternion.Euler(0f, yon, 0f));
            return kok;
        }

        bool FareYeri(out Vector3 p)
        {
            p = Vector3.zero;
            var f = Mouse.current; var c = Camera.main;
            if (f == null || c == null || CepheKamerasi.SerbestBakis || OyunArayuzu.FareArayuzde) return false;
            if (!arazi.Raycast(c.ScreenPointToRay(f.position.ReadValue()), out var v, 5000f)) return false;
            p = v.point; return true;
        }

        void Update()
        {
            Esitle(); Canlandir(); var kam = Camera.main; if (kam != null) foreach (var r in raylar.Values) r.UzakGoster(kam.transform.position);
            var m = o.Mac;
            if (Arac == InsaatAraci.Yok || Pencere.Acik) return;
            if (m.Durum == MacDurumu.Kazanildi || m.Durum == MacDurumu.Kaybedildi) { Sec(InsaatAraci.Yok); return; }
            var k = Keyboard.current; var f = Mouse.current;
            if (k != null && k.escapeKey.wasPressedThisFrame || f != null && f.rightButton.wasPressedThisFrame)
            {
                if (Arac == InsaatAraci.Ray && zincir) { zincir = false; onizleme.Gizle(); Aciklama = ""; } else Sec(InsaatAraci.Yok);
                return;
            }
            if (k != null && k.rKey.wasPressedThisFrame) aci = (aci + 45f) % 360f;
            if (!FareYeri(out var p)) { Aciklama = ""; if (hayalet != null) hayalet.SetActive(false); return; }
            bool tik = f.leftButton.wasPressedThisFrame;
            if (Arac == InsaatAraci.Ray) RayKipi(p, tik); else if (Arac == InsaatAraci.Sok) SokKipi(p, tik); else if (Arac == InsaatAraci.Asfalt) AsfaltKipi(p, f.leftButton.isPressed, tik); else YapiKipi(p, tik);
        }

        // ---------------- Yapı ----------------

        /// <summary>Oyuncunun kendi tarafı: savunmada cephenin gerisi, çıkarmada kendi kıyısı.</summary>
        public bool KendiTarafi(Vector3 p)
        {
            if (o.Mac.Ayar.Cikarma) return p.z < -140f;
            var y = o.Mac.BolgeYerleri; float az = float.MaxValue, z = 0f;
            foreach (var b in y) { float d = Mathf.Abs(b.X - p.x); if (d < az) { az = d; z = b.Z; } }
            return p.z < z - 14f;
        }

        YapiTuru kurulan;
        /// <summary>Trenin yarı eni ve emniyet payı.</summary>
        const float TrenPay = 2.7f; readonly Dictionary<YapiTuru, Engeller.Kutu> tabanlar = new Dictionary<YapiTuru, Engeller.Kutu>();
        Engeller.Kutu Taban(YapiTuru t) { if (tabanlar.TryGetValue(t, out var k)) return k; var g = Instantiate(Model(t), new Vector3(0f, -500f, 0f), Quaternion.identity); Engeller.Olc(g.transform, out k); g.SetActive(false); Destroy(g); return tabanlar[t] = k; }
        public List<List<Vector3>> RayYollari { get { var l = new List<List<Vector3>>(); foreach (var r in raylar.Values) if (r.Yol != null) l.Add(r.Yol); return l; } }
        public readonly List<Gecit> Gecitler = new List<Gecit>();

        string AraziEngeli(Vector3 p, float yon, float kay, float yari)
        {
            if (!KendiTarafi(p)) return "Düşman tarafına kurulamaz";
            var q = Quaternion.Euler(0f, yon, 0f); float az = float.MaxValue, cok = float.MinValue;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                Vector3 n = p + q * new Vector3(x * yari, 0f, -kay + z * yari * 0.7f); float h = o.Yukseklik(n.x, n.z);
                az = Mathf.Min(az, h); cok = Mathf.Max(cok, h);
            }
            if (az < 1.1f) return "Su üstüne kurulamaz";
            Vector3 orta = p + q * new Vector3(0f, 0f, -kay);
            // Bütün denetimler binanın gerçek tabanıyla yapılır. Madenin yolu zaten yatakta biter; öbür binalar yolun üstüne oturamaz.
            var tb = Taban(kurulan); bool Her(float pay, System.Func<Vector3, bool> f) { for (float x = tb.x0 - pay; x <= tb.x1 + pay; x += 2f) for (float z = tb.z0 - pay; z <= tb.z1 + pay; z += 2f) if (f(orta + q * new Vector3(x, 0f, z))) return true; return false; }
            if (kurulan != YapiTuru.Maden && Her(1f, n => o.Engel.YolaUzaklik(n.x, n.z) < 0.2f)) return "Yol ya da pist üstüne kurulamaz";
            if (Her(0.5f, n => o.Engel.Ev(n, 0f))) return "Burada ev var";
            foreach (var y in o.Mac.Yapilar) { if (y.Tur == YapiTuru.Istasyon && Arac == InsaatAraci.Istasyon) continue; Vector3 c = YapiMerkezi(y.Tur); if (new Vector2(c.x - orta.x, c.z - orta.z).magnitude < yari + Yari(y.Tur) * 0.9f) return "Başka binaya çok yakın"; if (yapilar.TryGetValue(y, out var yg) && Her(3f, n => o.Engel.BuYapida(yg.transform.GetChild(0), n))) return "Başka binaya çok yakın"; }
            foreach (var r in raylar.Values) foreach (var n in r.Yol) { Vector3 e = Quaternion.Inverse(q) * (n - orta); if (e.x > tb.x0 - TrenPay && e.x < tb.x1 + TrenPay && e.z > tb.z0 - TrenPay && e.z < tb.z1 + TrenPay) return "Ray üstüne kurulamaz"; }
            return cok - az > 17f ? "Burası uçurum gibi dik" : null;
        }

        void YapiKipi(Vector3 p, bool tik)
        {
            var t = Turu(Arac); kurulan = t;
            if (t == YapiTuru.Maden) foreach (var y in o.Mac.KomurYataklari) if (new Vector2(y.X - p.x, y.Z - p.z).magnitude < 55f) p = o.Zemin(y.X, y.Z);
            var yer = new Nokta(p.x, p.z);
            float ilk = aci + (Mac.UretimBinasi(t) ? 180f : 0f);   // üretim binasının önü kameraya baksın
            float yari = Yari(t), yon = ilk;
            string e = o.Mac.YapiEngeli(t, yer);
            if (e == null)
            {
                // Seçilen yön araziye oturmazsa uyan ilk yöne kendiliğinden döner.
                e = AraziEngeli(p, ilk, Kaydirma(t), yari);
                for (int i = 1; i < 8 && e != null; i++) if (AraziEngeli(p, ilk + i * 45f, Kaydirma(t), yari) == null) { yon = (ilk + i * 45f) % 360f; e = null; }
            }
            Uygun = e == null;
            o.Mac.YapiBedeli(t, out float c, out float k);
            Aciklama = e ?? $"{c:0} çelik · {k:0} kereste   (R: döndür)";
            hayalet.SetActive(true); hayalet.transform.SetPositionAndRotation(new Vector3(p.x, DuzYukseklik(t, p, yon), p.z), Quaternion.Euler(0f, yon, 0f));
            hayaletMal.SetColor("_BaseColor", Uygun ? new Color(0.4f, 0.95f, 0.5f, 0.5f) : new Color(1f, 0.3f, 0.22f, 0.5f));
            if (!tik) return;
            if (!Uygun) { o.Ses?.Cal("hata"); return; }
            if (o.Mac.YapiKur(t, yer)) { sonAci = yon; Esitle(); o.Ses?.Cal("kur"); o.Efekt?.Toz(p, 3f); Sec(InsaatAraci.Yok); }
        }
        /// <summary>Düzlenecek zeminin yüksekliği: bina alanının ortalaması, suyun üstünde.</summary>
        float DuzYukseklik(YapiTuru t, Vector3 p, float yon)
        {
            var q = Quaternion.Euler(0f, yon, 0f); float s = 0f; int n = 0, k = Mathf.RoundToInt(Yari(t));
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { Vector3 e = p + q * new Vector3(x * k * 0.5f, 0f, -Kaydirma(t) + z * k * 0.32f); s += o.Yukseklik(e.x, e.z); n++; }
            float ray = o.Yukseklik(p.x, p.z); return Mathf.Max(1.8f, Kaydirma(t) > 0f ? Mathf.Lerp(s / n, ray, 0.35f) : s / n);
        }

        void Duzle(YapiTuru t, Vector3 p, float yon)
        {
            float y = DuzYukseklik(t, p, yon), k = Kaydirma(t), r = Yari(t), on = k > 0f ? 5f : 13f, arka = k > 0f ? k + r * 0.85f : 15f; var q = Quaternion.Euler(0f, yon, 0f);
            o.Duzle(p + q * new Vector3(0f, 0f, (on - arka) / 2f), yon, r + 1.5f, (on + arka) / 2f, y);
        }
        float sonAci; readonly List<Vector3> gosterim = new List<Vector3>();

        // ---------------- Ray ----------------

        /// <summary>İmleci yakındaki yapıya ya da ray ucuna yapıştırır.</summary>
        Vector3 Yapistir(Vector3 p, out bool yapisti)
        {
            yapisti = true; float en = 22f; Vector3 s = p; bool var = false;
            foreach (var y in o.Mac.Yapilar) { if (Mac.UretimBinasi(y.Tur)) continue; float d = new Vector2(y.Yer.X - p.x, y.Yer.Z - p.z).magnitude; if (d < en + 6f) { en = d; s = o.Zemin(y.Yer.X, y.Yer.Z); var = true; } }
            foreach (var r in o.Mac.Raylar) foreach (var u in new[] { r.A, r.B }) { float d = new Vector2(u.X - p.x, u.Z - p.z).magnitude; if (d < en - 6f) { en = d + 6f; s = o.Zemin(u.X, u.Z); var = true; } }
            yapisti = var; return s;
        }

        void RayKipi(Vector3 p0, bool tik)
        {
            Vector3 p = Yapistir(p0, out bool yapisti);
            if (!zincir)
            {
                Uygun = yapisti; Aciklama = yapisti ? "Rayı buradan başlat" : "Bir yapıdan ya da ray ucundan başla";
                onizleme.Gizle();
                if (tik) { if (yapisti) { zincir = true; zincirUcu = p; zincirYonu = UcYonu(p); o.Ses?.Cal("tik"); } else o.Ses?.Cal("hata"); }
                return;
            }
            if (new Vector2(p.x - zincirUcu.x, p.z - zincirUcu.z).sqrMagnitude < 9f) { onizleme.Gizle(); Uygun = false; Aciklama = "Rayın gideceği yere tıkla"; return; }
            var yol = EnIyi(zincirUcu, p, zincirYonu, out string e, out float uzunluk, out float kopru);
            o.Mac.RayBedeli(uzunluk, kopru, out float c, out float k);
            if (e == null && (o.Mac.Celik < c || o.Mac.Kereste < k)) e = "Malzeme yetmiyor";
            Uygun = e == null;
            Aciklama = (e != null ? e + "\n" : "") + $"{uzunluk:0} m · {c:0.0} çelik · {k:0.0} kereste" + (kopru > 0f ? $"\n{kopru:0} m köprü" : "");
            hayaletMal.SetColor("_BaseColor", Uygun ? new Color(0.4f, 0.95f, 0.5f, 0.75f) : new Color(1f, 0.3f, 0.22f, 0.75f));
            for (int i = 0; i < gosterim.Count || i < yol.Count; i++) { if (i >= yol.Count) { gosterim.RemoveRange(i, gosterim.Count - i); break; } var q = yol[i]; q.y = Mathf.Max(q.y, o.Yukseklik(q.x, q.z) + 0.5f); if (i < gosterim.Count) gosterim[i] = q; else gosterim.Add(q); }
            onizleme.Ciz(gosterim);
            if (!tik) return;
            if (!Uygun) { o.Ses?.Cal("hata"); return; }
            var r = Ekle(yol, uzunluk, kopru);
            if (r == null) return;
            o.Ses?.Cal("ray");
            zincirYonu = (yol[yol.Count - 1] - yol[yol.Count - 2]).normalized; zincirUcu = p;
            if (yapisti) { zincir = false; onizleme.Gizle(); if (o.Mac.HatTamam) o.Ses?.Cal("tren"); }
        }

        RayKesimi Ekle(List<Vector3> yol, float uzunluk, float kopru)
        {
            Vector3 a = yol[0], b = yol[yol.Count - 1];
            if (!o.Mac.RayDose(new Nokta(a.x, a.z), new Nokta(b.x, b.z), uzunluk, kopru)) return null;
            var r = o.Mac.Raylar[o.Mac.Raylar.Count - 1];
            o.Engel.Temizle(yol, 5f); o.Yar(yol); Gecit.Bul(o, yol, Gecitler); var g = new RayGorunumu(o, transform, null); g.Ciz(yol); g.Kismi(0f, out _); dosenen.Add((g, Time.time, Mathf.Clamp(uzunluk / 22f, 1.5f, 6f))); raylar[r] = g; o.Engel.RayDegisti();
            return r;
        }

        /// <summary>Otomatik kurulum ve denemeler için: kurallara uyuyorsa düz bir kesim döşer.</summary>
        public bool OtomatikRay(Vector3 a, Vector3 b)
        {
            var yol = EnIyi(o.Zemin(a), o.Zemin(b), UcYonu(a), out string e, out float u, out float k); SonEngel = e; if (SonEngel != null) return false;
            if (Ekle(yol, u, k) != null) return true; SonEngel = "malzeme"; return false;
        }
        public string SonEngel { get; private set; }
        public bool OtomatikYapi(YapiTuru t, Vector3 p, float yon) { sonAci = yon; kurulan = t; bool k = AraziEngeli(p, yon, Kaydirma(t), Yari(t)) == null && o.Mac.YapiKur(t, new Nokta(p.x, p.z)); Esitle(); return k; }

        /// <summary>Önce yumuşak dönüşü dener; engel varsa eğriyi düzleştirerek yeniden dener.</summary>
        List<Vector3> EnIyi(Vector3 a, Vector3 b, Vector3 yon, out string e, out float u, out float k)
        {
            List<Vector3> ilk = null; string ie = null; float iu = 0f, ik = 0f;
            foreach (float kol in new[] { 0.45f, 0.22f, 0f })
            {
                var y = Egri(a, b, yon, kol); e = Olc(y, out u, out k); if (e == null) return y;
                if (ilk == null) { ilk = y; ie = e; iu = u; ik = k; }
            }
            // Bina ya da ev araya giriyorsa başka yönden çıkıp etrafından dolaşmayı dener.
            if (ie == "Ray binanın içinden geçiyor" || ie == "Yol üstünde ev var")
            {
                List<Vector3> en = null; float eu = 1e9f, ek = 0f; Vector3 duz = b - a; duz.y = 0f; duz.Normalize();
                foreach (float ac in new[] { 40f, -40f, 75f, -75f, 110f, -110f }) foreach (float kol in new[] { 0.45f, 0.8f }) for (int ters = 0; ters < 2; ters++)
                {
                    if (ters == 0 && yon.sqrMagnitude > 0.1f) continue; Vector3 d = Quaternion.Euler(0f, ac, 0f) * (ters == 0 ? duz : -duz); var y = ters == 0 ? Egri(a, b, d, kol) : Egri(b, a, d, kol); if (ters == 1) { y.Reverse(); if (yon.sqrMagnitude > 0.1f && y.Count > 2 && Vector3.Dot((y[1] - y[0]).normalized, yon) < 0.5f) continue; }
                    if (Olc(y, out float yu, out float yk) == null && yu < eu) { en = y; eu = yu; ek = yk; }
                }
                if (en != null) { e = null; u = eu; k = ek; return en; }
            }
            e = ie; u = iu; k = ik; return ilk;
        }

        Vector3 UcYonu(Vector3 p)
        {
            foreach (var r in raylar)
            {
                var y = r.Value.Yol; if (y == null) continue;
                if ((y[y.Count - 1] - p).sqrMagnitude < 40f) return (y[y.Count - 1] - y[y.Count - 2]).normalized;
                if ((y[0] - p).sqrMagnitude < 40f) return (y[0] - y[1]).normalized;
            }
            return Vector3.zero;
        }

        /// <summary>Önceki rayın yönünden yumuşak dönen eğri; yüksekliği araziye göre düzeltilir.</summary>
        List<Vector3> Egri(Vector3 a, Vector3 b, Vector3 yon, float kol = 0.45f)
        {
            a.y = b.y = 0f; yon.y = 0f;
            float d = Vector3.Distance(a, b); Vector3 orta = (a + b) / 2f;
            if (yon.sqrMagnitude > 0.01f && Vector3.Dot(yon.normalized, (b - a).normalized) > -0.2f) orta = Vector3.Lerp((a + b) / 2f, a + yon.normalized * d * 0.45f, kol / 0.45f);
            int n = Mathf.Max(3, Mathf.CeilToInt(d * 1.05f / Adim) + 1);
            var l = new List<Vector3>(n);
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); l.Add(Vector3.Lerp(Vector3.Lerp(a, orta, t), Vector3.Lerp(orta, b, t), t)); }
            var h = new float[n]; var y = new float[n];
            for (int i = 0; i < n; i++) h[i] = Mathf.Max(o.Yukseklik(l[i].x, l[i].z) + 0.35f, 2.6f);
            for (int tur = 0; tur < 3; tur++)
            {
                for (int i = 0; i < n; i++) { float s = 0f, w = 0f; for (int j = Mathf.Max(0, i - 6); j <= Mathf.Min(n - 1, i + 6); j++) { float g = 7f - Mathf.Abs(i - j); s += h[j] * g; w += g; } y[i] = s / w; }
                for (int i = 0; i < n; i++) h[i] = Mathf.Max(y[i], o.Yukseklik(l[i].x, l[i].z) + 0.35f - Yarma);
            }
            // Uçlar komşu rayla aynı yükseklikte başlar.
            float f0 = UcYuksekligi(l[0], Mathf.Max(2.6f, o.Yukseklik(l[0].x, l[0].z) + 0.35f)) - h[0], f1 = UcYuksekligi(l[n - 1], Mathf.Max(2.6f, o.Yukseklik(l[n - 1].x, l[n - 1].z) + 0.35f)) - h[n - 1];
            int kademe = Mathf.Min(n - 1, 12); for (int i = 0; i <= kademe; i++) { float t = Mathf.SmoothStep(1f, 0f, i / (float)kademe); h[i] += f0 * t; h[n - 1 - i] += f1 * t; }
            for (int i = 0; i < n; i++) l[i] = new Vector3(l[i].x, h[i], l[i].z);
            return l;
        }

        float UcYuksekligi(Vector3 p, float h)
        {
            foreach (var r in raylar) { var y = r.Value.Yol; if (y == null) continue; foreach (var u in new[] { y[0], y[y.Count - 1] }) if (new Vector2(u.x - p.x, u.z - p.z).sqrMagnitude < 9f) return u.y; }
            return h;
        }

        string Olc(List<Vector3> yol, out float uzunluk, out float kopru)
        {
            uzunluk = 0f; kopru = 0f; string e = null; bool bina = false, ev = false, dik = false, tepe = false, karsi = false, boyunca = false; float yolda = 0f;
            for (int i = 1; i < yol.Count; i++)
            {
                Vector3 d = yol[i] - yol[i - 1]; float yatay = new Vector2(d.x, d.z).magnitude; uzunluk += d.magnitude;
                float z = o.Yukseklik(yol[i].x, yol[i].z);
                if (z < 0.5f) kopru += yatay; else if (yol[i].y - z > 9f || z - yol[i].y > Yarma + 2.5f) tepe = true;
                if (Mathf.Abs(d.y) / Mathf.Max(0.1f, yatay) > 0.26f) dik = true;
                if (!KendiTarafi(yol[i])) karsi = true;
                if (!ev && o.Engel.Ev(yol[i], 3f)) ev = true;
                if (o.Engel.YolaUzaklik(yol[i].x, yol[i].z) < 0.5f && i > 2 && i < yol.Count - 3) { yolda += yatay; if (yolda > 30f) boyunca = true; } else yolda = 0f;
                if (!bina && o.Engel.Yapida(yol[i], TrenPay)) bina = true;
            }
            if (uzunluk < 12f) e = "Çok kısa"; else if (uzunluk > 190f) e = "Tek seferde en çok 190 m";
            else if (karsi) e = "Ray cephe hattını geçemez"; else if (ev) e = "Yol üstünde ev var"; else if (boyunca) e = "Ray yolun üstünden gidemez, yanından geç"; else if (bina) e = "Ray binanın içinden geçiyor"; else if (dik || tepe) e = "Çok dik, güzergâhı dolaştır"; else if (kopru > 70f) e = "Su çok geniş";
            return e;
        }

        // ---------------- Asfalt ----------------

        GameObject isik; Asfalt.Parca isikli;
        void AsfaltIsigi(Asfalt.Parca p)
        {
            if (p == isikli) return; isikli = p; if (isik != null) Destroy(isik); isik = null; if (p == null) return;
            isik = o.Asfalt.Serit(p, hayaletMal); isik.transform.position += Vector3.up * 0.25f; isik.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>İmlecin altındaki yol parçasını gösterir; basılı tutup sürükleyince peş peşe döşer.</summary>
        void AsfaltKipi(Vector3 p, bool basili, bool tik)
        {
            var y = o.Asfalt.Yakin(p, 10f); if (y != null && !KendiTarafi(y.n[y.n.Count / 2])) y = null; if (y == null) { AsfaltIsigi(null); Uygun = false; Aciklama = "Asfalt döşemek için bir yolun üstüne gel"; if (tik) o.Ses?.Cal("hata"); return; }
            string e = o.Mac.AsfaltEngeli(y.k); o.Mac.AsfaltBedeli(y.k, out float c, out float k); Uygun = e == null; Aciklama = e ?? $"{y.k.Uzunluk:0} m · {c:0.0} çelik · {k:0.0} kereste";
            if (Uygun && basili && (tik || surukle)) { surukle = true; if (o.Mac.AsfaltDose(y.k)) { o.Ses?.Cal("kur", 0.6f); o.Efekt?.Toz(y.n[y.n.Count / 2], 1.6f); AsfaltIsigi(null); return; } } else if (tik && !Uygun) o.Ses?.Cal("hata"); if (!basili) surukle = false;
            AsfaltIsigi(y.k.Asfalt ? null : y); hayaletMal.SetColor("_BaseColor", Uygun ? new Color(0.4f, 0.95f, 0.5f, 0.55f) : new Color(1f, 0.3f, 0.22f, 0.55f));
        }
        bool surukle;

        // ---------------- Sökme ----------------

        void SokKipi(Vector3 p, bool tik)
        {
            Yapi y = null; RayKesimi r = null; float en = 26f;
            foreach (var q in o.Mac.Yapilar) { float d = new Vector2(q.Yer.X - p.x, q.Yer.Z - p.z).magnitude; if (d < en) { en = d; y = q; } }
            if (y == null || en > 14f)
                foreach (var q in raylar) foreach (var n in q.Value.Yol) { float d = new Vector2(n.x - p.x, n.z - p.z).magnitude; if (d < Mathf.Min(en, 12f)) { en = d; r = q.Key; } }
            if (r != null) y = null;
            Uygun = y != null || r != null;
            string geri = o.Mac.Durum == MacDurumu.Savas ? "malzemenin yarısı döner" : "malzemenin tamamı döner";
            Aciklama = r != null ? $"Rayı sök: {geri}" : y != null ? $"Sök: {Mac.YapiAdi(y.Tur)} ({geri})" : "Sökülecek yapıya ya da raya tıkla";
            if (!tik || !Uygun) return;
            if (r != null) o.Mac.RaySok(r); else o.Mac.YapiSok(y.Tur);
            o.Ses?.Cal("sok"); o.Efekt?.Toz(p, 2f);
        }

        // ---------------- İnşaat ve üretim canlandırması ----------------

        readonly List<(RayGorunumu g, float bas, float sure)> dosenen = new List<(RayGorunumu, float, float)>();
        /// <summary>Son kurulan binanın inşaatı ne kadar ilerledi; deneme çekimi için.</summary>
        public bool DosemeSuruyor => dosenen.Count > 0;
        public bool InsaatSuruyor => GetComponentInChildren<InsaatAnim>() != null;

        void Canlandir()
        {
            for (int i = dosenen.Count - 1; i >= 0; i--)
            {
                var d = dosenen[i]; if (!raylar.ContainsValue(d.g)) { dosenen.RemoveAt(i); continue; } float u = Mathf.Clamp01((Time.time - d.bas) / d.sure); d.g.Kismi(u, out Vector3 uc); if (Random.value < 12f * Time.deltaTime) o.Efekt?.InsaatTozu(uc + Vector3.up * 0.5f); if (Random.value < 3f * Time.deltaTime) o.Efekt?.Kaynak(uc + Vector3.up * 0.4f); if (u >= 1f) dosenen.RemoveAt(i);
            }
            o.Asfalt?.Dose(); if (!o.Akiyor) return;
            foreach (var t in new[] { YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) if (Random.value < 2.2f * Time.deltaTime) { var y = YapiNesnesi(t); if (y != null && o.Mac.Hane(t).Sira.Count > 0) o.Efekt?.Kaynak(y.TransformPoint(t == YapiTuru.TankFabrikasi ? new Vector3((Random.value < 0.5f ? -6.5f : 6.5f) + Random.Range(-1.6f, 1.6f), 2f, Random.Range(-3f, 2.5f)) : new Vector3(Random.Range(-3f, 3f), 2.2f, Random.Range(-2f, 4f)))); }
        }

        /// <summary>Binanın içi: tank fabrikasında yapım hâlindeki kulesiz tanklar ve vince asılı kule, uçak fabrikasında ışık.</summary>
        GameObject Donanim(YapiTuru t, Transform bina)
        {
            if (t != YapiTuru.TankFabrikasi && t != YapiTuru.UcakFabrikasi) return null; var kok = new GameObject("Donanım"); kok.transform.SetParent(bina.parent, false); kok.transform.SetPositionAndRotation(bina.position, bina.rotation);
            for (int i = 0; i < 2; i++) { var l = new GameObject("Atölye ışığı").AddComponent<Light>(); l.transform.SetParent(kok.transform, false); l.transform.localPosition = new Vector3(i == 0 ? -6f : 6f, 6.2f, t == YapiTuru.TankFabrikasi ? 1f : 2f); l.type = LightType.Point; l.range = 19f; l.intensity = 55f; l.color = new Color(1f, 0.86f, 0.66f); l.shadows = LightShadows.None; }
            if (t == YapiTuru.UcakFabrikasi) return kok;
            Transform Bul(Transform a, string ad) { if (a.name == ad) return a; foreach (Transform c in a) { var r = Bul(c, ad); if (r != null) return r; } return null; }
            GameObject Tank(Vector3 y) { var g = Instantiate(o.Dost.tank, kok.transform); g.transform.localScale *= 1.05f; g.transform.localPosition = y; g.transform.localRotation = Quaternion.identity; return g; }
            foreach (float x in new[] { -6.5f, 6.5f }) { var g = Tank(new Vector3(x, 0.78f, -1.5f)); var ku = Bul(g.transform, "Kule"); if (ku != null) ku.gameObject.SetActive(false); else Debug.LogWarning("Kule bulunamadı: " + g.name); }
            var as_ = Tank(new Vector3(-6.5f, 0f, -4f)); var kule = Bul(as_.transform, "Kule"); if (kule == null) { Destroy(as_); return kok; }
            foreach (Transform c in kule.parent) if (c != kule) c.gameObject.SetActive(false); as_.transform.position += kok.transform.TransformPoint(new Vector3(-6.5f, 3.55f, -2.2f)) - kule.position; return kok;
        }

        // ---------------- Kural durumunu sahneye yansıt ----------------

        void Esitle()
        {
            foreach (var y in o.Mac.Yapilar)
            {
                if (yapilar.ContainsKey(y)) continue;
                Duzle(y.Tur, o.Zemin(y.Yer.X, y.Yer.Z), sonAci); 
                yapilar[y] = Kur(Model(y.Tur), o.Zemin(y.Yer.X, y.Yer.Z), sonAci, Kaydirma(y.Tur));
                o.Engel.YapiEkle(yapilar[y].transform.GetChild(0)); InsaatAnim.Baslat(o, yapilar[y].transform.GetChild(0), Donanim(y.Tur, yapilar[y].transform.GetChild(0)));
                Vector3 on = Quaternion.Euler(0f, sonAci, 0f) * Vector3.back; o.Engel.Temizle(new List<Vector3> { yapilar[y].transform.position, yapilar[y].transform.position + on * Kaydirma(y.Tur) }, y.Tur == YapiTuru.Istasyon ? 12f : 25f);
            }
            List<Yapi> sil = null;
            foreach (var y in yapilar) if (!o.Mac.Yapilar.Contains(y.Key)) (sil ?? (sil = new List<Yapi>())).Add(y.Key);
            if (sil != null) foreach (var y in sil) { o.Engel.YapiSil(yapilar[y].transform.GetChild(0)); Destroy(yapilar[y]); yapilar.Remove(y); }
            List<RayKesimi> sr = null;
            foreach (var r in raylar) { r.Value.Kopuk(r.Key.Kopuk); if (!o.Mac.Raylar.Contains(r.Key)) (sr ?? (sr = new List<RayKesimi>())).Add(r.Key); }
            if (sr != null) { foreach (var r in sr) { raylar[r].Yok(); raylar.Remove(r); } for (int i = Gecitler.Count - 1; i >= 0; i--) { bool var = false; foreach (var r in raylar.Values) foreach (var n in r.Yol) if ((n - Gecitler[i].yer).sqrMagnitude < 36f) var = true; if (!var) { Destroy(Gecitler[i].g); Gecitler.RemoveAt(i); } } o.Engel.RayDegisti(); }
        }

        /// <summary>Trenin izleyeceği nokta dizisi; hat eksikse boş döner.</summary>
        public void TrenYolu(List<Vector3> yol)
        {
            yol.Clear();
            var g = o.Mac.Guzergah;
            for (int i = 1; i < g.Count; i++)
            {
                RayGorunumu en = null; bool ters = false; float ed = float.MaxValue;
                foreach (var r in raylar)
                {
                    float d1 = r.Key.A.Uzaklik(g[i - 1]) + r.Key.B.Uzaklik(g[i]), d2 = r.Key.B.Uzaklik(g[i - 1]) + r.Key.A.Uzaklik(g[i]);
                    if (d1 < ed) { ed = d1; en = r.Value; ters = false; }
                    if (d2 < ed) { ed = d2; en = r.Value; ters = true; }
                }
                if (en == null) continue;
                var y = en.Yol;
                for (int k = 0; k < y.Count; k++) { var n = ters ? y[y.Count - 1 - k] : y[k]; if (yol.Count == 0 || (yol[yol.Count - 1] - n).sqrMagnitude > 0.5f) yol.Add(n); }
            }
        }

        public bool KopukYer(out Vector3 p)
        {
            foreach (var r in raylar) if (r.Key.Kopuk) { p = r.Value.Yol[r.Value.Yol.Count / 2]; return true; }
            p = Vector3.zero; return false;
        }
    }
}
