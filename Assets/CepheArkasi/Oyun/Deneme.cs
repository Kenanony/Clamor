using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Kendi kendine deneme: "Clamor.exe -deneme klasör" bütün bölümleri kurar, oynar, resim ve kayıt bırakıp kapanır.</summary>
    public sealed class Deneme : MonoBehaviour
    {
        /// <summary>Otomatik deneme çalışıyor.</summary>
        public static bool Acik; string klasor; readonly List<string> kayit = new List<string>(); int hata; float enKotuKare;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bak()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-deneme"); if (i < 0 || i + 1 >= a.Length) return;
            var d = new GameObject("Deneme").AddComponent<Deneme>(); d.klasor = a[i + 1]; Acik = true; DontDestroyOnLoad(d.gameObject);
        }

        void Yaz(string m) { kayit.Add(m); File.WriteAllLines(Path.Combine(klasor, "deneme.txt"), kayit); }

        IEnumerator Start()
        {
            Directory.CreateDirectory(klasor); Application.runInBackground = true; Oturum.KayitKapali = true; int kl = Array.IndexOf(Environment.GetCommandLineArgs(), "-kalite"); GoruntuAyari.Gecici(kl >= 0 ? int.Parse(Environment.GetCommandLineArgs()[kl + 1]) : 2); if (Array.IndexOf(Environment.GetCommandLineArgs(), "-temizle") >= 0) Oturum.KaydiSil();
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { hata++; if (hata < 15) Yaz("HATA " + m + " | " + s.Split('\n').FirstOrDefault()); } };
            yield return new WaitForSecondsRealtime(9f); yield return Cek("menu"); Oturum.Zorluk = Zorluk.Kolay;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-gorsel") >= 0) { for (int b = 0; b < 4; b++) yield return Gorsel(b); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-yukle") >= 0) { for (int i = 0; i < 24; i++) { yield return SceneManager.LoadSceneAsync(Ayar.Haritalar[i % 4]); yield return new WaitForSecondsRealtime(i % 3 == 0 ? 0.2f : 2f); if (i % 5 == 4) { yield return SceneManager.LoadSceneAsync("AnaMenu"); yield return new WaitForSecondsRealtime(0.5f); } Yaz("yüklendi " + (i + 1)); } Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-film") >= 0) { yield return Film(0); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            StartCoroutine(YonDenetimi());
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-arayuz") >= 0) { yield return ArayuzTuru(); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-olay") >= 0) { for (int b = 0; b < 4; b++) yield return TrenTuru(b); for (int b = 0; b < 4; b += 2) yield return OlayTuru_(b); YonYaz(); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-yeni") >= 0) { for (int b = 0; b < 4; b++) yield return Yenilik(b); YonYaz(); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hareket") >= 0) { for (int b = 0; b < 4; b++) yield return Hareket(b); YonYaz(); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            for (int b = 0; b < 4; b++) yield return Bolum(b); YonYaz();
            Yaz("BITTI hata=" + hata); Application.Quit();
        }

        IEnumerator Cek(string ad) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(klasor, ad + ".png")); yield return null; yield return null; }

        // ---------------- Araçlar önüne doğru mu gidiyor? ----------------

        readonly Dictionary<Transform, Vector3> eskiYer = new Dictionary<Transform, Vector3>(); readonly SortedDictionary<string, int[]> yonSayi = new SortedDictionary<string, int[]>(); static readonly string[] SagaBakan = { "lok", "lca", "bot", "mavna" };
        IEnumerator YonDenetimi()
        {
            var liste = new List<(Transform t, string ad, bool sag)>(); float yenile = 0f;
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (Time.realtimeSinceStartup > yenile)
                {
                    yenile = Time.realtimeSinceStartup + 1.5f; liste.Clear(); var o = FindAnyObjectByType<OyunYoneticisi>(); if (o == null) { eskiYer.Clear(); continue; }
                    var ad = new HashSet<string>(o.varliklar.milletler.SelectMany(m => new[] { m.tank, m.agirTank, m.kamyon, m.avci, m.bombardiman }).Select(g => g.name)); foreach (var t in o.GetComponentsInChildren<Transform>()) { string n = t.name.Replace("(Clone)", ""); bool s = Array.IndexOf(SagaBakan, n) >= 0; if ((s || ad.Contains(n)) && t.parent == o.transform) liste.Add((t, n, s)); }
                }
                float dt = Time.deltaTime; if (dt <= 0f) continue;
                foreach (var (t, n, s) in liste)
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue; Vector3 p = t.position; if (!eskiYer.TryGetValue(t, out var e)) { eskiYer[t] = p; continue; }
                    eskiYer[t] = p; Vector3 d = p - e; d.y = 0f; float h = d.magnitude / dt; if (h < 0.6f || h > 400f || d.magnitude > 12f) continue; float c = Vector3.Dot(d.normalized, s ? t.right : t.forward);
                    if (!yonSayi.TryGetValue(n, out var y)) yonSayi[n] = y = new int[3]; y[c > 0.5f ? 0 : c > -0.3f ? 1 : 2]++;
                }
            }
        }
        void YonYaz() { foreach (var k in yonSayi) Yaz($"YON {k.Key}: ileri {k.Value[0]} yan {k.Value[1]} GERI {k.Value[2]}"); }

        /// <summary>Siper, çıkarma, hücum ve tren dönüşünü kare kare çeker.</summary>
        IEnumerator Hareket(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); o.GetComponent<OyunArayuzu>().BrifingKapat(); Kur(o); o.Mac.SavasiBaslat(); var g = o.GetComponent<GrafikYoneticisi>(); g.Hemen(HavaDurumu.Acik);
            o.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None; bool cik = o.Mac.Ayar.Cikarma; var kam = Camera.main; var kk = kam.GetComponent<CepheKamerasi>(); kk.enabled = false; kam.fieldOfView = 38f; float bas = Time.realtimeSinceStartup;
            o.Hiz = 10f; while (Time.realtimeSinceStartup - bas < 60f && !(cik || o.Mac.Evre != SaldiriEvresi.Ara && o.Mac.Bolgeler.Any(q => q.DusmanBirlik > 0 && q.Birlik > 0))) yield return null; o.Hiz = 1f;
            int e = 0; for (int i = 0; i < o.Mac.Bolgeler.Length; i++) if (Mathf.Min(o.Mac.Bolgeler[i].Birlik, o.Mac.Bolgeler[i].DusmanBirlik) > Mathf.Min(o.Mac.Bolgeler[e].Birlik, o.Mac.Bolgeler[e].DusmanBirlik)) e = i;
            o.Bolge(e, out var yer, out var yn); Vector3 il = yn * Vector3.forward, sg = yn * Vector3.right; float kiyi = 60f; for (float d = 8f; d < 60f; d += 1f) { var q = yer + il * d; if (o.Yukseklik(q.x, q.z) < 0.25f) { kiyi = d; break; } }
            void Bak(Vector3 kamera, float yuk, Vector3 hedef, float hy) { kam.transform.position = o.Zemin(kamera) + Vector3.up * yuk; kam.transform.LookAt(new Vector3(hedef.x, Mathf.Max(0f, o.Yukseklik(hedef.x, hedef.z)) + hy, hedef.z)); }
            List<Transform> Erler(bool savunan) => o.GetComponentsInChildren<Transform>().Where(t => t.name == "asker" && Vector3.Dot(t.position - yer, il) < 9f == savunan && (t.position - yer).magnitude < 75f).OrderBy(t => (t.position - yer).sqrMagnitude).ToList();
            Yaz($"{ad} bolge {e} kiyi {kiyi} dost {o.Mac.Bolgeler[e].Birlik} dusman {o.Mac.Bolgeler[e].DusmanBirlik}");
            for (int i = 0; i < 9; i++) { Bak(yer + il * (kiyi - 12f) + sg * 24f, 8f, yer + il * (kiyi + 9f), 1f); yield return Cek($"{b}{ad}_h{i}cikarma"); yield return new WaitForSecondsRealtime(1.7f); }
            var s = Erler(true); foreach (var t in s.Take(8)) Yaz($"  siper {t.position:0.0} zemin {o.Yukseklik(t.position.x, t.position.z):0.0} on {o.Yukseklik(t.position.x + il.x * 2.2f, t.position.z + il.z * 2.2f):0.0} uz {Vector3.Dot(t.position - yer, il):0.0}");
            if (s.Count > 0) { var m = s[Mathf.Min(2, s.Count - 1)].position; for (int i = 0; i < 2; i++) { Bak(m + il * 8f + sg * 6f, 5f, m, 1.6f); yield return new WaitForSecondsRealtime(2f); yield return Cek($"{b}{ad}_s{i}siperon"); Bak(m - il * 9f - sg * 5f, 6f, m, 1.6f); yield return new WaitForSecondsRealtime(1.5f); yield return Cek($"{b}{ad}_s{i}siperarka"); } }
            { var an = o.GetComponentsInChildren<Transform>().Where(t => t.name == "asker").Select(t => t.GetComponentInChildren<Animation>()).ToList(); var say = new SortedDictionary<string, int>(); foreach (var x in an) { string n = "-"; foreach (AnimationState q in x) if (q.enabled && q.weight > 0.5f) n = q.name; say[n] = say.GetValueOrDefault(n) + 1; } Yaz("  klipler: " + string.Join(", ", say.Select(q => q.Key + "=" + q.Value))); }
            var h = Erler(false); if (h.Count > 0) { var m = h[Mathf.Min(3, h.Count - 1)].position; Bak(m + il * 7f + sg * 8f, 4.5f, m, 1f); yield return new WaitForSecondsRealtime(1f); yield return Cek($"{b}{ad}_t0hucum"); Bak(m - il * 9f + sg * 5f, 4.5f, m, 1f); yield return new WaitForSecondsRealtime(1f); yield return Cek($"{b}{ad}_t1hucumon"); }
            var tank = o.GetComponentsInChildren<Transform>().Where(t => t.name == o.Dost.tank.name || t.name == o.Dusman.tank.name).ToList(); if (tank.Count > 0) { var t = tank[0]; Bak(t.position + t.forward * 15f + t.right * 11f, 5f, t.position, 1.5f); yield return Cek($"{b}{ad}_t2tank"); }
            kk.enabled = true; kk.Git(yer + il * 6f, 95f); yield return new WaitForSecondsRealtime(3f); yield return Cek($"{b}{ad}_t3oyuncu"); yield return Fps(ad + " savaş yakın"); kk.enabled = false;
            if (cik) yield return Yeniler(b, ad, o, kam, yer, il, sg, e);
            var lok = o.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "lok(Clone)"); if (lok != null)
            {
                o.Hiz = 1f; var ts = o.GetComponent<Tasitlar>(); for (int i = 0; i < 5; i++) { var l = ts.OnLok; Bak(l.position + l.right * 14f + l.forward * 16f, 5f, l.position - l.right * 4f, 2f); yield return Cek($"{b}{ad}_u{i}tren"); yield return new WaitForSecondsRealtime(2.2f); }
            }
            if (!cik) yield return Yeniler(b, ad, o, kam, yer, il, sg, e);
            Yaz($"{ad} hayatta asker {o.GetComponentsInChildren<Transform>().Count(t => t.name == "asker")}");
        }

        readonly List<string> olayIzi = new List<string>();
        IEnumerator Bolum(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2.5f); yield return Cek(b + ad + "_1brifing");
            var o = FindAnyObjectByType<OyunYoneticisi>(); var ui = o.GetComponent<OyunArayuzu>(); if (b == 0) { yield return FareDenemesi(o, ui); yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2.5f); o = FindAnyObjectByType<OyunYoneticisi>(); ui = o.GetComponent<OyunArayuzu>(); } ui.BrifingKapat(); yield return new WaitForSecondsRealtime(0.6f);
            Kur(o); yield return new WaitForSecondsRealtime(1f); yield return Cek(b + ad + "_2plan");
            foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) { if (o.Mac.Bul(t) == null) { Yaz(ad + " kurulamadı " + t); continue; } o.Mac.UretimEkle(t, 0); o.Mac.UretimEkle(t, 1); o.Secim.Sec(SecimTuru.Yapi, (int)t); Camera.main.GetComponent<CepheKamerasi>().Git(o.Insaat.YapiMerkezi(t), b == 0 ? 170f : 200f); yield return new WaitForSecondsRealtime(2.2f); yield return Cek(b + ad + "_y" + t); }
            if (b == 0) { o.Secim.Sec(SecimTuru.Meydan); Camera.main.GetComponent<CepheKamerasi>().Git(o.Harita.meydan.V, 420f); yield return new WaitForSecondsRealtime(2f); yield return Cek("panel_meydan"); o.Secim.Sec(SecimTuru.Depo); yield return new WaitForSecondsRealtime(0.5f); yield return Cek("panel_depo"); }
            o.Secim.Temizle(); Camera.main.GetComponent<CepheKamerasi>().Git(new Vector3(0f, 0f, -40f), 1050f);
            Yaz($"{ad}: hat={o.Mac.HatTamam} uzunluk={o.Mac.HatUzunlugu:0} kapasite={o.Mac.TrenKapasitesi:0.0} celik={o.Mac.Celik:0.0} kereste={o.Mac.Kereste:0.0} birlik={o.Mac.ToplamBirlik}");
            var c = Camera.main; var k = c.GetComponent<CepheKamerasi>(); o.Mac.OlayOldu += q => olayIzi.Add($"{q.Saat:0.0} {q.Tur}"); o.Mac.SavasiBaslat();
            yield return Hizli(o, 1.2f); k.enabled = false; yield return Yakin(o, c, HedefZ(o)); yield return Cek(b + ad + "_3cephe"); yield return Yakin(o, c, Hedef.Maden); yield return Cek(b + ad + "_4maden"); k.enabled = true;
            yield return Fps(ad); yield return Hizli(o, 4f); yield return Cek(b + ad + "_5savas");
            bool ikinci = false; float bas = Time.realtimeSinceStartup;
            while (o.Mac.Durum != MacDurumu.Kazanildi && o.Mac.Durum != MacDurumu.Kaybedildi && Time.realtimeSinceStartup - bas < 260f)
            {
                if (o.Mac.Durum == MacDurumu.IkinciHatPlanlama && !ikinci) { ikinci = true; Kur(o); yield return new WaitForSecondsRealtime(1f); yield return Cek(b + ad + "_6ikinci"); Yaz($"{ad}: ikinci hat, hat={o.Mac.HatTamam} saat={o.Mac.Saat:0.0}"); o.Mac.SavasiBaslat(); }
                Yonet(o.Mac);
                for (int i = 0; i < o.Mac.Bolgeler.Length; i++) if (o.Mac.ItebilirMi(i) && o.Mac.Bolgeler[i].AskerGucu(true) * o.Mac.Bolgeler[i].Carpan > o.Mac.EtkinDusman(o.Mac.Bolgeler[i]) * 1.4f + 0.5f) { o.Mac.ItmeyeBasla(i); break; }
                yield return Hizli(o, 0.5f);
            }
            o.Hiz = 1f; yield return new WaitForSecondsRealtime(1f); yield return Cek(b + ad + "_7son"); Yaz($"{ad}: sonuc={o.Mac.Durum} saat={o.Mac.Saat:0.0} ikinciHat={ikinci} hata={hata}"); foreach (var x in o.Olaylar.Take(6)) Yaz("   " + x); Yaz($"OLAYLAR {ad}: " + string.Join(" | ", olayIzi)); olayIzi.Clear();
        }

        // ---------------- Sanal fare ----------------

        Mouse fare;
        IEnumerator Tikla(Vector2 p)
        {
            foreach (bool bas in new[] { false, false, true, false }) { var s = new MouseState { position = p }; if (bas) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); InputSystem.QueueStateEvent(fare, s); yield return null; yield return null; }
            yield return new WaitForSecondsRealtime(0.15f);
        }

        IEnumerator DugmeyeBas(UIDocument d, string yazi, int sira = 0)
        {
            bool Gorunur(VisualElement q) { for (; q != null; q = q.parent) if (q.resolvedStyle.display == DisplayStyle.None) return false; return true; }
            var b = d.rootVisualElement.Query<Button>().ToList().Where(q => (string.IsNullOrEmpty(q.text) ? q.Q<Label>()?.text ?? "" : q.text).StartsWith(yazi, StringComparison.OrdinalIgnoreCase) && Gorunur(q) && q.worldBound.width > 1f).Skip(sira).FirstOrDefault();
            if (b == null) { Yaz("FARE düğme yok: " + yazi); yield break; }
            for (var p = b.parent; p != null; p = p.parent) if (p is ScrollView v) { v.ScrollTo(b); yield return null; yield return null; break; }
            Vector2 c = b.worldBound.center; float o = Screen.height / d.rootVisualElement.panel.visualTree.layout.height; yield return Tikla(new Vector2(c.x * o, Screen.height - c.y * o));
        }

        IEnumerator FareDenemesi(OyunYoneticisi o, OyunArayuzu ui)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var m in InputSystem.devices.OfType<Mouse>().ToArray()) InputSystem.DisableDevice(m);
            fare = InputSystem.AddDevice<Mouse>("SanalFare"); fare.MakeCurrent(); var d = ui.GetComponent<UIDocument>(); var c = Camera.main; var kam = c.GetComponent<CepheKamerasi>(); var og = o.Ogretici;
            if (Oturum.OgreticiAcik) yield return DugmeyeBas(d, "ÖĞRETİCİYLE BAŞLA"); else { yield return DugmeyeBas(d, "Öğreticiyi aç"); } if (!og.Acik) og.Basla(true); yield return new WaitForSecondsRealtime(0.6f); yield return Cek("ogretici_1");
            Vector2 E(Vector3 p) => c.WorldToScreenPoint(o.Zemin(p)); Vector3 my = o.Harita.yatak[0].V, f = new Vector3(-215f, 0f, -200f), s = new Vector3(-120f, 0f, -120f), kis = new Vector3(-160f, 0f, -262f);
            void Not(string m) => Yaz($"OGRETICI {m}: adım {og.Sira + 1}/{og.Toplam}");
            kam.Git(new Vector3(-180f, 0f, -190f), 560f); yield return new WaitForSecondsRealtime(1.6f); Not("kamera");
            IEnumerator Kurmaca(string ad, Vector3 p, YapiTuru t)
            {
                if (!ui.InsaAcik) yield return DugmeyeBas(d, "İNŞA ET"); yield return DugmeyeBas(d, ad); kam.Git(p + new Vector3(0f, 0f, -35f), 480f); yield return new WaitForSecondsRealtime(1.2f);
                foreach (var k in new[] { Vector3.zero, new Vector3(20f, 0f, -20f), new Vector3(-25f, 0f, -10f), new Vector3(30f, 0f, 25f), new Vector3(-30f, 0f, 30f), new Vector3(55f, 0f, 0f), new Vector3(0f, 0f, 50f) }) { if (o.Mac.Bul(t) != null) break; if (o.Insaat.Arac == InsaatAraci.Yok) { if (!ui.InsaAcik) yield return DugmeyeBas(d, "İNŞA ET"); yield return new WaitForSecondsRealtime(0.4f); yield return DugmeyeBas(d, ad); } yield return Tikla(E(p + k)); if (o.Mac.Bul(t) == null) Yaz($"  {ad} {p + k:0} arac {o.Insaat.Arac} {o.Insaat.Aciklama}"); }
                if (o.Mac.Bul(t) == null) { Yaz($"  {ad} başka yere kuruluyor"); Ara(o, t, o.Zemin(p), 160f, out _); o.Insaat.Sec(InsaatAraci.Yok); }
                if (o.Mac.Bul(t) == null) Yaz($"FARE {ad} kurulamadı: {o.Insaat.Aciklama}"); yield return new WaitForSecondsRealtime(0.6f); Not(ad);
            }
            yield return Cek("ogretici_2"); yield return Kurmaca("Maden", my, YapiTuru.Maden); yield return Kurmaca("Fabrika", f, YapiTuru.Fabrika); yield return Kurmaca("İstasyon", s, YapiTuru.Istasyon);
            Vector3 fy = o.Zemin(o.Mac.Bul(YapiTuru.Fabrika).Yer.X, o.Mac.Bul(YapiTuru.Fabrika).Yer.Z), sy = o.Zemin(o.Mac.Bul(YapiTuru.Istasyon).Yer.X, o.Mac.Bul(YapiTuru.Istasyon).Yer.Z);
            yield return DugmeyeBas(d, "Ray döşe"); kam.Git(new Vector3(-262f, 0f, -225f), 620f); yield return new WaitForSecondsRealtime(1.2f); yield return Tikla(E(my)); InputSystem.QueueStateEvent(fare, new MouseState { position = E(fy) }); yield return new WaitForSecondsRealtime(0.4f); yield return Cek("fare_onizleme"); yield return Tikla(E(fy));
            yield return Tikla(E(fy)); yield return Tikla(E(sy)); yield return new WaitForSecondsRealtime(0.8f); if (!o.Mac.HatTamam) { Yaz("FARE hat yok: " + o.Insaat.Aciklama.Replace('\n', ' ')); Bagla(o, fy, sy); o.Insaat.Sec(InsaatAraci.Yok); yield return new WaitForSecondsRealtime(0.6f); } Not("ray");
            if (o.Insaat.Arac != InsaatAraci.Yok) o.Insaat.Sec(InsaatAraci.Yok); ui.InsaAc(false); yield return new WaitForSecondsRealtime(0.5f);
            IEnumerator SecTikla(Vector3 p) { kam.Git(p + new Vector3(0f, 0f, -20f), 480f); yield return new WaitForSecondsRealtime(1.4f); yield return Tikla(E(p)); yield return new WaitForSecondsRealtime(0.3f); }
            yield return SecTikla(o.Insaat.YapiMerkezi(YapiTuru.Maden)); Yaz("FARE seçim maden: " + o.Secim.Tur + o.Secim.Sira); yield return DugmeyeBas(d, "+"); yield return Cek("panel_maden"); yield return new WaitForSecondsRealtime(0.6f); Not("vardiya");
            yield return DugmeyeBas(d, "RAPORLAR"); yield return new WaitForSecondsRealtime(0.6f); Not("rapor"); ui.YanKapat();
            int e = 0; for (int i = 0; i < 5; i++) if (o.Mac.Istihbarat.Olasilik[i] > o.Mac.Istihbarat.Olasilik[e]) e = i; o.Bolge(e, out var by, out _);
            yield return SecTikla(by); Yaz("FARE seçim cephe: " + o.Secim.Tur + o.Secim.Sira); for (int i = 0; i < 4; i++) yield return DugmeyeBas(d, "+", i); yield return new WaitForSecondsRealtime(0.6f); Not("asker"); yield return Cek("panel_cephe");
            for (int i = 4; i < 6 && o.Mac.Bolgeler[e].TankSayisi == 0; i++) yield return DugmeyeBas(d, "+", i); yield return new WaitForSecondsRealtime(0.6f); Not("tank");
            for (int i = 0, n = 0; i < 5 && n < 2; i++) if (i != e) { n++; o.Mac.BirlikEkle(i); o.Mac.BirlikEkle(i); } yield return new WaitForSecondsRealtime(0.6f); Not("öbür cepheler");
            yield return Kurmaca("Kışla", kis, YapiTuru.Kisla); if (o.Mac.Bul(YapiTuru.Kisla) != null) { yield return SecTikla(o.Insaat.YapiMerkezi(YapiTuru.Kisla)); yield return DugmeyeBas(d, "Üret"); yield return new WaitForSecondsRealtime(0.6f); yield return Cek("panel_kisla"); Not("üretim"); }
            yield return SecTikla(o.Insaat.YapiMerkezi(YapiTuru.Fabrika)); yield return DugmeyeBas(d, "+", 6); yield return new WaitForSecondsRealtime(0.6f); yield return Cek("panel_vagon"); Not("vagon"); Yaz("FARE vagonlar: " + string.Join(",", o.Mac.Vagonlar.Select(v => v.Yuk + ":" + v.Hedef)));
            yield return DugmeyeBas(d, "SAVAŞI BAŞLAT"); yield return new WaitForSecondsRealtime(1f); Not("savaş"); yield return Cek("ogretici_3"); yield return DugmeyeBas(d, "Devam"); yield return new WaitForSecondsRealtime(0.5f); Not("etiket");
            yield return SecTikla(by); yield return DugmeyeBas(d, "Taşı"); yield return new WaitForSecondsRealtime(0.4f); yield return Cek("panel_tasima"); int h = e >= 2 ? 0 : 4; o.Bolge(h, out var hy, out _); kam.Git(hy, 700f); yield return new WaitForSecondsRealtime(1.6f); yield return Tikla(E(hy)); yield return new WaitForSecondsRealtime(0.8f);
            Yaz($"FARE taşıma {e}->{h}: yolda {o.Mac.Nakiller.Count}"); Not("taşıma"); yield return Cek("tasima_harita"); yield return DugmeyeBas(d, "Devam"); yield return new WaitForSecondsRealtime(0.6f); Yaz("OGRETICI bitti: " + !og.Acik); o.Hiz = 1f; yield return new WaitForSecondsRealtime(6f);
            if (o.Mac.Nakiller.Count > 0) { var ks = o.GetComponentsInChildren<Transform>().Where(q => q.name.StartsWith(o.Dost.kamyon.name) && q.gameObject.activeInHierarchy).FirstOrDefault(); if (ks != null) { kam.Git(ks.position, 95f); yield return new WaitForSecondsRealtime(2.5f); yield return Cek("tasima_kamyon"); } }
            InputSystem.RemoveDevice(fare);
        }

        /// <summary>Yalnız görüntü: genel, orta ve yer seviyesi; sonra bütün havalar ve bir patlama.</summary>
        IEnumerator Gorsel(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); o.GetComponent<OyunArayuzu>().BrifingKapat(); Kur(o); o.Mac.SavasiBaslat(); o.Hiz = 1f; var g = o.GetComponent<GrafikYoneticisi>(); g.Hemen(HavaDurumu.Acik);
            o.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None; var k = Camera.main.GetComponent<CepheKamerasi>(); int e = HedefZ(o); yield return new WaitForSecondsRealtime(3f); yield return Cek(b + ad + "_g0genel"); yield return Fps(ad + " genel");
            Vector3 p = o.HedefYeri(e), f = o.Mac.Bul(YapiTuru.Fabrika) != null ? o.Zemin(o.Mac.Bul(YapiTuru.Fabrika).Yer.X, o.Mac.Bul(YapiTuru.Fabrika).Yer.Z) : p; k.Git(f, 210f); yield return new WaitForSecondsRealtime(2.5f); yield return Cek(b + ad + "_g1fabrika"); yield return Fps(ad + " orta");
            { var kam = Camera.main; float fv = kam.fieldOfView; k.enabled = false; kam.fieldOfView = 32f; o.Bolge(e - Hedef.Cephe, out var by, out var yn); Vector3 il = yn * Vector3.forward, sg = yn * Vector3.right;
              void Bak(Vector3 hedef, Vector3 kamera) { kam.transform.position = o.Zemin(kamera) + Vector3.up * 5f; kam.transform.LookAt(o.Zemin(hedef) + Vector3.up * 1.2f); }
              Transform Er(bool dost) { return o.GetComponentsInChildren<Transform>().Where(t => t.name == "asker" && t.position.y > -50f).OrderBy(t => (t.position - (dost ? by - il * 4f : by + il * 40f)).sqrMagnitude).FirstOrDefault(t => Vector3.Dot(t.forward, il) > 0f == dost); }
              foreach (bool dost in new[] { true, false }) { var a = Er(dost); if (a == null) { Yaz("asker yok " + dost); continue; } Vector3 h = a.position; float y = dost ? 1f : -1f; Bak(h, h + il * 13f * y + sg * 9f); yield return new WaitForSecondsRealtime(1.2f); yield return Cek(b + ad + (dost ? "_a1dost" : "_a2dusman")); Bak(h, h - il * 14f * y - sg * 9f); yield return new WaitForSecondsRealtime(1.2f); yield return Cek(b + ad + (dost ? "_a3dostarka" : "_a4dusmanarka")); }
              kam.fieldOfView = fv; k.enabled = true; }
            k.Git(p, 72f); yield return new WaitForSecondsRealtime(2.5f); yield return Cek(b + ad + "_g2yer"); yield return Fps(ad + " yer"); o.Efekt.Patlama(o.Zemin(p + new Vector3(8f, 0f, 14f)), 1.3f); yield return new WaitForSecondsRealtime(0.16f); yield return Cek(b + ad + "_g3patlama"); o.Efekt.Yangin(o.Zemin(p + new Vector3(-9f, 0f, 16f)), 6f); yield return new WaitForSecondsRealtime(2.4f); yield return Cek(b + ad + "_g4yangin");
            k.Git(new Vector3(p.x * 0.7f, 0f, p.z - 30f), 330f); foreach (HavaDurumu h in new[] { HavaDurumu.Yagmur, HavaDurumu.Sis, HavaDurumu.Firtina }) { g.Hemen(h); yield return new WaitForSecondsRealtime(b == 0 ? 3f : 1.5f); yield return Cek(b + ad + "_g5" + h); if (b == 0) { k.Git(p, 72f); yield return new WaitForSecondsRealtime(2f); yield return Cek(b + ad + "_g6" + h); k.Git(new Vector3(p.x * 0.7f, 0f, p.z - 30f), 330f); } }
        }

        /// <summary>Uçak, geçit, siper değiştirme ve hızlı çekilme; ayrıca hiçbir şeyin binadan geçmediğini sayar.</summary>
        IEnumerator Yeniler(int b, string ad, OyunYoneticisi o, Camera kam, Vector3 yer, Vector3 il, Vector3 sg, int e)
        {
            var m = o.Mac; var uc = o.GetComponent<Ucaklar>(); var g = o.GetComponent<GrafikYoneticisi>(); g.Hemen(HavaDurumu.Acik); if (m.Bolgeler[e].Kuvvet == 0) { for (int i = 0; i < m.Bolgeler.Length; i++) if (m.Bolgeler[i].Kuvvet > m.Bolgeler[e].Kuvvet) e = i; o.Bolge(e, out yer, out var yq); il = yq * Vector3.forward; sg = yq * Vector3.right; }
            Yaz($"{ad} geçit {o.Insaat.Gecitler.Count} düşman kolu {m.DusmanNakilleri.Count} ucak {m.UcakKalkabilir} durum {m.Durum}");
            if (o.Insaat.Gecitler.Count > 0) { var q = o.Insaat.Gecitler[o.Insaat.Gecitler.Count - 1]; kam.transform.position = o.Zemin(q.yer + q.yon * 24f + Vector3.Cross(Vector3.up, q.yon) * 13f) + Vector3.up * 14f; kam.transform.LookAt(q.yer); yield return new WaitForSecondsRealtime(0.6f); yield return Cek($"{b}{ad}_x0gecit"); }
            IEnumerator Siper()
            {
            // Siper değiştirme ve hızlı çekilme
            if (m.Durum == MacDurumu.Savas && m.Bolgeler[e].Kuvvet > 0)
            {
                Yaz($"  mevzi {m.MevziDegistir(e)}"); for (int i = 0; i < 3; i++) { yield return new WaitForSecondsRealtime(i == 2 ? 6f : 2f); kam.transform.position = o.Zemin(yer - il * 42f + sg * 26f) + Vector3.up * 15f; kam.transform.LookAt(yer + il * (m.Ayar.Cikarma ? 16f : -12f)); yield return Cek($"{b}{ad}_z{i}mevzi"); }
                Yaz($"  cekil {m.HizliCekil(e)}"); for (int i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(1.1f); yield return Cek($"{b}{ad}_z{3 + i}cekil"); }
            }
            }
            if (m.Ayar.Cikarma) yield return Siper();
            IEnumerator Takip(string ne, string isim, int n, float ara, float bekle, Vector3 k)
            {
                float t0 = Time.realtimeSinceStartup; Transform t = null; while (t == null && Time.realtimeSinceStartup - t0 < bekle) { t = uc.Izle(ne); yield return null; } if (t == null) { Yaz($"{ad} {isim}: görülmedi"); yield break; }
                for (int i = 0; i < n; i++) { float s = 0f; while (s < ara && t != null) { s += Time.unscaledDeltaTime; Vector3 y = t.forward; y.y = 0f; y.Normalize(); Vector3 p = t.position + y * k.z + Vector3.Cross(Vector3.up, y) * k.x + Vector3.up * k.y; p.y = Mathf.Max(p.y, Mathf.Max(0f, o.Yukseklik(p.x, p.z)) + 3f); kam.transform.position = p; kam.transform.LookAt(t.position + y * 4f); yield return null; } if (t == null) yield break; Yaz($"  {isim}{i} yer {t.position:0} yon {t.eulerAngles:0} yük {t.position.y - o.Yukseklik(t.position.x, t.position.z):0.0}"); yield return Cek($"{b}{ad}_y{isim}{i}"); }
            }
            if (m.Ayar.Cikarma) { m.Ayar.HasarKatsayisi = 0f; m.Ayar.DusmanKayipSaat = 999f; }
            o.Hiz = 1f; if (m.Filolar.Count > 0) { m.Indir(0); bool dv = m.Devriye(0, Hedef.Cephe + e); Yaz($"  devriye {dv} {m.Filolar[0].Gorev}"); if (b % 2 == 0) { yield return new WaitForSecondsRealtime(1f); yield return Takip("avci", "avci", 7, 1.3f, 8f, new Vector3(16f, 7f, -20f)); } yield return Takip("dalis", "dalis", 4, 0.8f, 40f, new Vector3(12f, 9f, -26f)); }
            m.Bombacilar.Add(new Bombaci()); yield return null; if (m.BombaAt(e)) yield return Takip("bombaci", "bombaci", 11, 1.5f, 4f, new Vector3(20f, 9f, -26f)); else Yaz("  bomba atılamadı");
            m.Dalgalar.Add(new Dalga { Hedef = Hedef.Cephe + e, KalanSaat = 0.45f }); yield return new WaitForSecondsRealtime(11f); yield return Takip("dusman", "dalga", 5, 1.2f, 2f, new Vector3(-26f, 10f, 34f)); yield return Takip("dusen", "dusen", 3, 1f, 6f, new Vector3(18f, 8f, -28f));
            if (!m.Ayar.Cikarma) yield return Siper();
            // Yokuş çıkan asker ve tank
            {
                var br = o.GetComponent<Birlikler>(); if (!m.Ayar.Cikarma) for (int q = 0; q < 4; q++) if (m.Yedek[q] > 0) m.Tasi(-1, e, (Sinif)q); float t0 = Time.realtimeSinceStartup, enE = 0f, enT = 0f; int n = 0, nt = 0; while (Time.realtimeSinceStartup - t0 < 25f && (n < 2 || nt < 1))
                {
                    yield return null; var a = br.EnDik(out float eg); enE = Mathf.Max(enE, eg); if (a != null && eg > 0.3f && n < 2) { yield return Yan(a, 7f); yield return Cek($"{b}{ad}_v{n}yokus"); Yaz($"  yokus asker {eg:0.00}"); n++; }
                    var tk = br.TankDik(out float te); enT = Mathf.Max(enT, te); if (tk != null && te > 8f && nt < 1) { yield return Yan(tk, 16f); yield return Cek($"{b}{ad}_v5tank"); Yaz($"  yokus tank {te:0} derece"); nt++; }
                }
                Yaz($"{ad} YOKUS en dik asker {enE:0.00} tank {enT:0}");
                IEnumerator Yan(Transform t, float uz) { for (int i = 0; i < 3; i++) { Vector3 p = t.position + t.right * uz + Vector3.up * uz * 0.35f; p.y = Mathf.Max(p.y, o.Yukseklik(p.x, p.z) + 1.5f); kam.transform.position = p; kam.transform.LookAt(t.position + Vector3.up * 1.4f); yield return null; } }
            }
            // Asfalt
            {
                float sure0 = m.TasimaSaati(-1, e, 1f), ver0 = m.KamyonVerimi(e); Asfalt.Parca yp = null; foreach (var p in o.Asfalt.parcalar) if (!p.k.Asfalt && p.n[0].z < yer.z - 20f && (yp == null || (p.n[0] - yer).sqrMagnitude < (yp.n[0] - yer).sqrMagnitude)) yp = p;
                if (yp != null) { Vector3 c = yp.n[yp.n.Count / 2]; kam.transform.position = o.Zemin(c + new Vector3(18f, 0f, -26f)) + Vector3.up * 22f; kam.transform.LookAt(c); yield return new WaitForSecondsRealtime(0.5f); yield return Cek($"{b}{ad}_w0toprak"); typeof(Mac).GetProperty("Celik").SetValue(m, 500f); typeof(Mac).GetProperty("Kereste").SetValue(m, 500f); foreach (var p in o.Asfalt.parcalar) if (o.Insaat.KendiTarafi(p.n[0])) m.AsfaltDose(p.k); yield return new WaitForSecondsRealtime(0.6f); yield return Cek($"{b}{ad}_w1asfalt"); Yaz($"{ad} ASFALT sure {sure0:0.00} -> {m.TasimaSaati(-1, e, 1f):0.00} verim {ver0:0.00} -> {m.KamyonVerimi(e):0.00}"); }
            }
            // Çarpışma denetimi
            o.Hiz = 3f; int tb = 0, tn = 0; var tasit = o.GetComponent<Tasitlar>(); int er = 0, erIc = 0, ar = 0, arIc = 0; for (int i = 0; i < 60; i++) { yield return new WaitForSecondsRealtime(0.25f); tn += 6; { int bv = tasit.BinadaVagon(); tb += bv; if (bv > 0) Yaz($"  vagon değdi {tasit.DegenVagon}"); } foreach (var t in o.GetComponentsInChildren<Transform>()) { if (t.position.y < -50f || !t.gameObject.activeInHierarchy) continue; if (t.name == "asker") { er++; if (o.Engel.Dolu(t.position.x, t.position.z)) { erIc++; if (i == 30) Yaz($"  asker içeride {t.position:0} ev {o.Engel.Ev(t.position, 0f)} yapı {o.Engel.Yapida(t.position, 0f)} depo {(t.position - o.Harita.depo.V).magnitude:0}"); } } else if (t.name.StartsWith(o.Dost.kamyon.name) || t.name.StartsWith(o.Dost.tank.name) || t.name.StartsWith(o.Dusman.tank.name) || t.name.StartsWith(o.Dusman.kamyon.name)) { if (t.parent != null && t.parent.name.StartsWith(t.name.Split('_')[0]) ) continue; ar++; if (o.Engel.Dolu(t.position.x, t.position.z)) { arIc++; if (arIc < 6) Yaz($"  içeride {t.name} {t.position:0}"); } } } } Yaz($"{ad} CARPISMA asker {erIc}/{er} araç {arIc}/{ar} vagon {tb}/{tn}"); o.Hiz = 1f;
        }

        /// <summary>Arayüzün her ekranı: brifing, paneller, inşaat çubuğu, savaş, uyarı, sonuç.</summary>
        IEnumerator ArayuzTuru()
        {
            foreach (int b in new[] { 0, 2, 3 })
            {
                string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2.5f); yield return Cek($"a{b}_00brifing"); var o = FindAnyObjectByType<OyunYoneticisi>(); var ui = o.GetComponent<OyunArayuzu>(); var d = o.GetComponent<UIDocument>(); var kam = Camera.main.GetComponent<CepheKamerasi>();
                if (b == 0) { yield return FareDenemesi(o, ui); yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); o = FindAnyObjectByType<OyunYoneticisi>(); ui = o.GetComponent<OyunArayuzu>(); d = o.GetComponent<UIDocument>(); kam = Camera.main.GetComponent<CepheKamerasi>(); } ui.BrifingKapat(); var m = o.Mac;
                ui.InsaAc(true); yield return new WaitForSecondsRealtime(0.8f); yield return Cek($"a{b}_01insa"); ui.InsaAc(false); Kur(o); int e = HedefZ(o); o.Secim.Sec(SecimTuru.Bolge, e); kam.Git(o.HedefYeri(e), 520f); ui.YanAc("rapor"); yield return new WaitForSecondsRealtime(3f); yield return Cek($"a{b}_02cephe");
                foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.Fabrika }) if (m.Bul(t) != null) { if (Mac.UretimBinasi(t)) { m.UretimEkle(t, 0); m.UretimEkle(t, 1); } o.Secim.Sec(SecimTuru.Yapi, (int)t); yield return new WaitForSecondsRealtime(0.7f); yield return Cek($"a{b}_03{t}"); }
                o.Secim.Sec(SecimTuru.Meydan); yield return new WaitForSecondsRealtime(0.7f); yield return Cek($"a{b}_04meydan"); ui.YanKapat(); o.Secim.Temizle(); m.SavasiBaslat(); yield return Hizli(o, 1.6f); o.Secim.Sec(SecimTuru.Bolge, e); ui.Uyar("Bu cephe dolu"); yield return new WaitForSecondsRealtime(0.8f); yield return Cek($"a{b}_05savas"); yield return BakisTuru(b, o, ui, kam); ui.YanAc("gunluk"); o.Secim.Temizle(); kam.Git(new Vector3(0f, 0f, -20f), 900f); yield return new WaitForSecondsRealtime(3.2f); yield return Cek($"a{b}_06genis");
                typeof(Mac).GetProperty("Durum").SetValue(m, b == 0 ? MacDurumu.Kazanildi : MacDurumu.Kaybedildi); yield return new WaitForSecondsRealtime(1.5f); yield return Cek($"a{b}_07sonuc"); Yaz($"BASARIM {ad}: " + string.Join(",", BasarimTakip.Hepsi.Where(q => Basarimlar.Var(q.Kod)).Select(q => q.Kod)));
            }
            Yaz("BASARIM " + string.Join(",", BasarimTakip.Hepsi.Where(q => Basarimlar.Var(q.Kod)).Select(q => q.Kod)));
            Oturum.DenemeAcik = 2; yield return SceneManager.LoadSceneAsync("AnaMenu"); yield return new WaitForSecondsRealtime(1.5f); yield return Cek("a9_menu"); yield return AyarTuru(FindAnyObjectByType<AnaMenu>().GetComponent<UIDocument>(), "a9", false);
            yield return SceneManager.LoadSceneAsync("sedan"); yield return new WaitForSecondsRealtime(2f); var o2 = FindAnyObjectByType<OyunYoneticisi>(); var u2 = o2.GetComponent<OyunArayuzu>(); u2.BrifingKapat(); Kur(o2); o2.Mac.SavasiBaslat(); yield return new WaitForSecondsRealtime(1f); o2.Secim.Sec(SecimTuru.Depo); yield return null; yield return null; yield return Esc(); Yaz($"ESC seçimi bıraktı: {o2.Secim.Tur == SecimTuru.Yok} menü kapalı: {!Pencere.Acik}");
            yield return AyarTuru(u2.GetComponent<UIDocument>(), "a8", true);
        }

        /// <summary>Alt ile bakış, üsse dönüş, mini harita ve birlik simgeleri sanal klavye ve fareyle denenir.</summary>
        IEnumerator BakisTuru(int b, OyunYoneticisi o, OyunArayuzu ui, CepheKamerasi kam)
        {
            var d = ui.GetComponent<UIDocument>(); if (tus == null) yield return Esc(); tus.MakeCurrent(); if (fare == null || !fare.added) fare = InputSystem.AddDevice<Mouse>("SanalFare"); fare.MakeCurrent(); yield return null; Pencere.Kapat(); o.Secim.Temizle(); ui.YanKapat(); float ol = Screen.height / d.rootVisualElement.panel.visualTree.layout.height; Vector2 E(Vector2 p) => new Vector2(p.x * ol, Screen.height - p.y * ol);
            IEnumerator Tus(Key k) { InputSystem.QueueStateEvent(tus, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(tus, new KeyboardState()); yield return null; yield return null; }
            yield return Tus(Key.B); yield return new WaitForSecondsRealtime(2f); Yaz($"BAKIS {b} üs uzaklığı {(kam.hedef - CepheKamerasi.UsOrtasi(o)).magnitude:0}"); yield return Cek($"k{b}_1us");
            kam.TumHarita(); yield return new WaitForSecondsRealtime(2.5f); yield return Cek($"k{b}_2tumu");
            kam.Git(o.HedefYeri(HedefZ(o)) - new Vector3(0f, 0f, 30f), 200f); yield return new WaitForSecondsRealtime(2.5f); yield return Cek($"k{b}_3once");
            foreach (var (dx, dy, ad) in new[] { (50f, 12f, "sag"), (-95f, 0f, "sol"), (160f, -14f, "arka") }) { for (int i = 0; i < 14; i++) { InputSystem.QueueStateEvent(tus, new KeyboardState(Key.LeftAlt)); InputSystem.QueueStateEvent(fare, new MouseState { position = new Vector2(960f, 540f), delta = new Vector2(dx, dy) }); yield return null; } InputSystem.QueueStateEvent(fare, new MouseState { position = new Vector2(960f, 540f) }); yield return new WaitForSecondsRealtime(0.5f); Yaz($"BAKIS {b} {ad} yaw {kam.Yaw:0} dik {kam.Dik:0} serbest {CepheKamerasi.SerbestBakis}"); yield return Cek($"k{b}_4{ad}"); }
            InputSystem.QueueStateEvent(tus, new KeyboardState()); yield return new WaitForSecondsRealtime(1.5f); Yaz($"BAKIS {b} bırakınca yaw {kam.Yaw:0.0} serbest {CepheKamerasi.SerbestBakis}");
            var w = ui.Mini.worldBound; Vector3 hd = o.Harita.meydan.V; yield return Tikla(E(w.position + OyunArayuzu.MiniYer(hd) * (w.width / ui.Mini.layout.width))); yield return new WaitForSecondsRealtime(1.5f); Yaz($"BAKIS {b} mini harita farkı {new Vector2(kam.hedef.x - hd.x, kam.hedef.z - hd.z).magnitude:0}");
            for (int s = 0; s < 3; s++)
            {
                var q = ui.BirlikSimgesi(s, 0) as Button; if (q == null) { Yaz($"BAKIS {b} satır {s} boş"); continue; } yield return Tikla(E(q.worldBound.center)); q = ui.BirlikSimgesi(s, 0) as Button; if (s == 0) Yaz($"BAKIS {b} tek tık: {o.Secim.Tur} {o.Secim.Sira}"); yield return Tikla(E(q.worldBound.center)); yield return new WaitForSecondsRealtime(2.5f); Yaz($"BAKIS {b} satır {s} izliyor {kam.Izliyor} uzaklık {kam.mesafe:0}"); yield return Cek($"k{b}_5simge{s}"); yield return new WaitForSecondsRealtime(3f); yield return Cek($"k{b}_6simge{s}"); o.Secim.Temizle();
            }
        }

        Keyboard tus;
        IEnumerator Esc() { if (tus == null) { foreach (var q in InputSystem.devices.OfType<Keyboard>().ToArray()) InputSystem.DisableDevice(q); tus = InputSystem.AddDevice<Keyboard>("SanalTus"); } tus.MakeCurrent(); InputSystem.QueueStateEvent(tus, new KeyboardState(Key.Escape)); yield return null; yield return null; InputSystem.QueueStateEvent(tus, new KeyboardState()); yield return null; yield return null; yield return new WaitForSecondsRealtime(0.4f); }

        /// <summary>Esc ile ayarları açar, sanal fareyle sekmeleri ve seçenekleri dener.</summary>
        IEnumerator AyarTuru(UIDocument d, string on, bool oyunda)
        {
            foreach (var q in InputSystem.devices.OfType<Mouse>().ToArray()) InputSystem.DisableDevice(q); fare = InputSystem.AddDevice<Mouse>("SanalFare2"); fare.MakeCurrent(); var o = FindAnyObjectByType<OyunYoneticisi>(); float st = o != null ? o.Mac.Saat : 0f;
            yield return Esc(); Yaz($"ESC {on} ayar açık: {Pencere.Acik}"); st = o != null ? o.Mac.Saat : 0f; yield return DugmeyeBas(d, "GRAFİK"); yield return new WaitForSecondsRealtime(0.4f); yield return Cek(on + "_ayar1grafik");
            yield return DugmeyeBas(d, "Düşük"); Yaz($"AYAR düşük: {GoruntuAyari.Seviye} ölçek {GoruntuAyari.Olcek} ortam {GoruntuAyari.OrtamGolgesi}"); yield return DugmeyeBas(d, "%70"); Yaz($"AYAR özel: {GoruntuAyari.Seviye} ölçek {GoruntuAyari.Olcek}"); yield return Cek(on + "_ayar2dusuk"); yield return DugmeyeBas(d, "Varsayılana"); Yaz($"AYAR varsayılan: {GoruntuAyari.Seviye}");
            yield return DugmeyeBas(d, "EKRAN"); yield return new WaitForSecondsRealtime(0.3f); yield return Cek(on + "_ayar3ekran"); Yaz("AYAR boyutlar: " + string.Join(" ", EkranAyari.Boyutlar));
            if (!oyunda) { yield return DugmeyeBas(d, "Pencere"); yield return new WaitForSecondsRealtime(1f); Yaz($"AYAR pencere {Screen.width}x{Screen.height} {Screen.fullScreenMode}"); yield return DugmeyeBas(d, "1280 × 720"); yield return new WaitForSecondsRealtime(1f); Yaz($"AYAR 720 {Screen.width}x{Screen.height} {Screen.fullScreenMode}"); yield return Cek(on + "_ayar4_720"); yield return DugmeyeBas(d, "Tam ekran"); yield return new WaitForSecondsRealtime(1.5f); Yaz($"AYAR tam {Screen.width}x{Screen.height} {Screen.fullScreenMode}"); yield return Cek(on + "_ayar5tam"); Screen.SetResolution(1920, 1080, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1f); }
            yield return DugmeyeBas(d, "SES"); yield return new WaitForSecondsRealtime(0.3f); var s = d.rootVisualElement.Query<Slider>().ToList(); if (s.Count == 3) { s[0].value = 0.5f; s[1].value = 0.25f; yield return null; } Yaz($"AYAR ses {s.Count} {AudioListener.volume:0.00} müzik {SesAyari.Muzik:0.00}"); yield return Cek(on + "_ayar6ses"); SesAyari.Varsayilan();
            if (o != null) Yaz($"AYAR savaş bekledi: {Mathf.Abs(o.Mac.Saat - st) < 0.001f} saat {o.Mac.Saat:0.00}"); yield return Esc(); Yaz($"ESC {on} kapandı: {!Pencere.Acik}"); if (o != null) { yield return new WaitForSecondsRealtime(1f); Yaz($"AYAR savaş sürdü: {o.Mac.Saat > st}"); }
            if (!oyunda) { yield return DugmeyeBas(d, "BAŞARIMLAR"); yield return new WaitForSecondsRealtime(0.5f); yield return Cek(on + "_basarim"); Yaz($"BASARIM sayfa {Pencere.Acik} sayı {Basarimlar.Sayi}"); yield return Esc(); }
            InputSystem.RemoveDevice(fare);
        }

        /// <summary>Gemiler, deniz, çukurlar, gemiye binme-inme ve inşaat görüntüleri.</summary>
        IEnumerator Yenilik(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); o.GetComponent<OyunArayuzu>().BrifingKapat(); var m = o.Mac; o.GetComponent<GrafikYoneticisi>().Hemen(HavaDurumu.Acik);
            o.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None; var kam = Camera.main; kam.GetComponent<CepheKamerasi>().enabled = false; kam.fieldOfView = 40f; var br = o.GetComponent<Birlikler>(); int no = 0;
            void Bak(Vector3 k, float yuk, Vector3 h) { k.y = Mathf.Max(0f, o.Yukseklik(k.x, k.z)) + yuk; kam.transform.position = k; kam.transform.LookAt(h); }
            IEnumerator C(string n) => Cek($"{b}{ad}_{no++:00}{n}");
            Kur(o); var bina = o.Insaat.YapiNesnesi(YapiTuru.TankFabrikasi) ?? o.Insaat.YapiNesnesi(YapiTuru.Kisla); Yaz($"{ad} insaat {o.Insaat.InsaatSuruyor}");
            if (bina != null) for (int i = 0; i < 6; i++) { Bak(bina.position + bina.forward * 34f + bina.right * 24f, 15f, bina.position + Vector3.up * 5f); yield return C("insaat"); yield return new WaitForSecondsRealtime(2.2f); }
            var tf = o.Insaat.YapiNesnesi(YapiTuru.TankFabrikasi); if (tf != null) { Bak(tf.position + tf.forward * 20f + tf.right * 2f, 4.5f, tf.position + Vector3.up * 2.6f); yield return new WaitForSecondsRealtime(0.4f); yield return C("tankfab"); Bak(tf.position + tf.forward * 11f - tf.right * 5f, 3f, tf.position - tf.right * 6f + Vector3.up * 2.6f); yield return new WaitForSecondsRealtime(0.4f); yield return C("tankfabic"); }
            var uf = o.Insaat.YapiNesnesi(YapiTuru.UcakFabrikasi); if (uf == null) { typeof(Mac).GetProperty("Celik").SetValue(m, 900f); typeof(Mac).GetProperty("Kereste").SetValue(m, 900f); for (int i = 0; i < 160 && uf == null; i++) { Vector3 p = o.Harita.depo.V + Quaternion.Euler(0f, i * 37f, 0f) * Vector3.forward * (40f + i * 1.2f); if (o.Insaat.OtomatikYapi(YapiTuru.UcakFabrikasi, o.Zemin(p), i * 45f)) uf = o.Insaat.YapiNesnesi(YapiTuru.UcakFabrikasi); } if (uf != null) yield return new WaitForSecondsRealtime(12f); }
            if (uf != null) { Bak(uf.position - uf.forward * 30f + uf.right * 14f, 10f, uf.position + Vector3.up * 4f); yield return new WaitForSecondsRealtime(0.4f); yield return C("ucakfabarka"); Bak(uf.position + uf.forward * 26f - uf.right * 6f, 5f, uf.position + Vector3.up * 3f); yield return new WaitForSecondsRealtime(0.4f); yield return C("ucakfabon"); }
            m.SavasiBaslat(); int e = 0; for (int i = 0; i < m.Bolgeler.Length; i++) if (Mathf.Min(m.Bolgeler[i].Birlik, m.Bolgeler[i].DusmanBirlik) > Mathf.Min(m.Bolgeler[e].Birlik, m.Bolgeler[e].DusmanBirlik) || m.Ayar.Cikarma && m.Bolgeler[i].Kuvvet > m.Bolgeler[e].Kuvvet) e = i;
            br.DenizYeri(e, out var yer, out var il, out float kiyi, out float acik); Vector3 sg = Vector3.Cross(Vector3.up, il), kum = yer + il * kiyi; if (m.Ayar.Cikarma) { m.Ayar.HasarKatsayisi = 0f; m.Ayar.CikarmaKayipSaat = 999f; if (m.Bolgeler[e].TankSayisi == 0) m.Bolgeler[e].Tanklar[0] = 1; }
            for (int i = 0; i < 6; i++) { Transform lt = br.TekneBul(true) ?? br.TekneBul(false); Vector3 h = lt != null ? lt.position : kum; Bak(h + sg * 30f - il * 6f, 11f, h - il * 4f); yield return new WaitForSecondsRealtime(0.1f); yield return C("inis"); yield return new WaitForSecondsRealtime(2.2f); }
            // Gemiler ve top ateşi
            foreach (string g in new[] { "zirhli", "muhrip_sscb", "muhrip_alm", "muhrip_abd", "bka", "lst", "gemi" })
            {
                var t = o.Donanma.Bul(g); if (t == null) continue; float u = g == "zirhli" ? 150f : g == "bka" ? 26f : g == "gemi" ? 52f : 92f; Vector3 y = t.right, s = Vector3.Cross(Vector3.up, y); if (Vector3.Dot(s, yer - t.position) > 0f) s = -s; Bak(t.position + y * u * 0.55f + s * u * 0.8f, u * 0.22f, t.position + Vector3.up * u * 0.05f); yield return new WaitForSecondsRealtime(0.4f); yield return C(g);
            }
            if (b > 0) for (int i = 0; i < 4; i++) { int n = o.Donanma.AtisSayisi; float t0 = Time.realtimeSinceStartup; while (o.Donanma.AtisSayisi == n && Time.realtimeSinceStartup - t0 < 14f) yield return null; Vector3 a = o.Donanma.SonAtis; Vector3 s = Vector3.Cross(Vector3.up, (yer - a).normalized); float u = b == 3 && i % 2 == 0 ? 95f : 42f; kam.transform.position = a + s * u + Vector3.up * u * 0.25f - (yer - a).normalized * 6f; kam.transform.LookAt(a + (yer - a).normalized * 6f); yield return null; if (i > 1) yield return new WaitForSecondsRealtime(0.35f); yield return C("ates"); Yaz($"  atis {n} {a:0}"); }
            // Deniz ve göl
            Vector3 acikta = yer + il * (kiyi + 40f); Bak(acikta, 7f, acikta + il * 60f + sg * 40f); yield return new WaitForSecondsRealtime(0.5f); yield return C("deniz"); Bak(kum + sg * 30f + il * 14f, 9f, kum - sg * 20f + il * 2f); yield return new WaitForSecondsRealtime(0.5f); yield return C("kiyi"); Bak(yer + il * (kiyi - 30f), 120f, acikta + il * 120f); yield return new WaitForSecondsRealtime(0.5f); yield return C("genis");
            Vector3 gol = b == 0 ? new Vector3(-20f, 0f, 60f) : b == 1 ? new Vector3(178f, 0f, -12f) : b == 2 ? new Vector3(-192f, 0f, 106f) : new Vector3(-416f, 0f, 178f); Bak(gol + new Vector3(30f, 0f, -48f), 20f, gol); yield return new WaitForSecondsRealtime(0.5f); yield return C("gol");
            if (b == 2) { Vector3 li = new Vector3(6f, 2f, 160f); Bak(li + new Vector3(-24f, 0f, -72f), 26f, li); yield return new WaitForSecondsRealtime(0.5f); yield return C("liman"); Bak(li + new Vector3(30f, 0f, -26f), 12f, li + new Vector3(4f, 0f, 14f)); yield return new WaitForSecondsRealtime(0.5f); yield return C("limankopru"); Bak(new Vector3(40f, 0f, -140f), 14f, new Vector3(6f, 2f, -166f)); yield return new WaitForSecondsRealtime(0.5f); yield return C("iskele"); Bak(new Vector3(-60f, 0f, -240f), 14f, new Vector3(-94f, 2f, -268f)); yield return new WaitForSecondsRealtime(0.5f); yield return C("yolkopru"); }
            // Siper: önce, bombalanırken, sonra
            o.Bolge(e, out var sy, out var sq); Vector3 si = sq * Vector3.forward, ss = sq * Vector3.right; void Sip() => Bak(sy - si * 20f + ss * 24f, 13f, sy + ss * 4f); Sip(); yield return new WaitForSecondsRealtime(0.4f); yield return C("siperonce"); int c0 = o.CukurSayisi;
            if (m.Ayar.Cikarma) { m.Bombacilar.Add(new Bombaci()); yield return null; Yaz($"  bomba {m.BombaAt(e)}"); float t0 = Time.realtimeSinceStartup; while (o.CukurSayisi < c0 + 4 && Time.realtimeSinceStartup - t0 < 60f) { o.Hiz = 3f; yield return null; } o.Hiz = 1f; } else for (int i = 0; i < 5; i++) { o.Efekt.Patlama(o.Zemin(sy + ss * (i * 7f - 12f) + si * (i % 2 * 5f - 2f)), 1.35f); yield return new WaitForSecondsRealtime(0.2f); }
            Sip(); yield return new WaitForSecondsRealtime(0.3f); yield return C("siperbomba"); yield return new WaitForSecondsRealtime(7f); Sip(); yield return null; yield return C("sipersonra"); Bak(sy - si * 8f + ss * 9f, 5f, sy); yield return new WaitForSecondsRealtime(0.3f); yield return C("siperyakin"); Yaz($"{ad} cukur {c0} -> {o.CukurSayisi}, siper hasar {m.Bolgeler[e].DusmanSiperHasari:0.00}");
            yield return Fps(ad + " deniz");
            if (!m.Ayar.Cikarma) yield break;
            // Takviye gemiyle
            m.Yedek[0] += 1; m.YedekTank[0] += 1; Yaz($"  takviye {m.Tasi(-1, e, Sinif.Tufekli)} {m.TankTasi(-1, e, TankTuru.Orta)}"); var ts = o.GetComponent<Tasitlar>(); for (int i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(2.5f); var t = ts.DenizTakviyesi; if (t == null) break; Bak(t.position + t.right * 26f + t.forward * 24f, 10f, t.position); yield return null; yield return C("takviye"); }
            // Kıyı alındı: binme, sonra ikinci hatta çıkış
            m.Ayar.HasarKatsayisi = 9f; m.Bolgeler[e].Dayaniklilik = 0.5f; m.Bolgeler[e].DusmanBirlik = 0; m.Bolgeler[e].DusmanTank = 0; float tt = Time.realtimeSinceStartup; while (m.Durum == MacDurumu.Savas && Time.realtimeSinceStartup - tt < 20f) yield return null; Yaz($"  durum {m.Durum} binen {br.BinenManga}");
            for (int i = 0; i < 9; i++) { Bak(kum + sg * 34f - il * 8f, 13f, kum + il * 6f); yield return null; yield return C("binme"); int suda = o.GetComponentsInChildren<Transform>().Count(t => t.name == "asker" && t.position.y < -0.3f && t.position.y > -50f); Yaz($"  binme {i} manga {br.BinenManga} suda yuruyen {suda}"); yield return new WaitForSecondsRealtime(3f); }
            for (int i = 0; i < 40; i++) if (!m.BirlikEkle(i % 3)) m.BirlikEkle((i + 1) % 3); m.SavasiBaslat(); m.Ayar.HasarKatsayisi = 0f; int ie = 0; br.DenizYeri(ie, out yer, out il, out kiyi, out _); sg = Vector3.Cross(Vector3.up, il); kum = yer + il * kiyi; o.Bolge(ie, out var hedef, out _);
            for (int i = 0; i < 12; i++) { yield return new WaitForSecondsRealtime(4f); if (i < 5) Bak(kum + sg * 36f - il * 2f, 14f, kum + il * 4f); else { Transform en = null; foreach (var t in o.GetComponentsInChildren<Transform>()) if (t.name == "asker" && t.position.y > -50f && (en == null || (t.position - hedef).sqrMagnitude < (en.position - hedef).sqrMagnitude) && Vector3.Dot(t.position - kum, (hedef - kum).normalized) > 5f && (t.position - hedef).magnitude > 60f) en = t; if (en != null) Bak(en.position + sg * 18f, 9f, en.position); else Bak(hedef + il * 50f + sg * 20f, 14f, hedef); } yield return null; yield return C("ikincihat"); int suda = o.GetComponentsInChildren<Transform>().Count(t => t.name == "asker" && t.position.y < -0.3f && t.position.y > -50f); Yaz($"  ikinci hat {i} suda {suda} inis {m.Bolgeler[ie].InisSaat:0.00} durum {m.Durum}"); }
        }

        /// <summary>Uçakların filmi: sabit 30 kare/sn, her kare ayrı dosya.</summary>
        IEnumerator Film(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); o.GetComponent<OyunArayuzu>().BrifingKapat(); Kur(o); o.Mac.SavasiBaslat(); o.GetComponent<GrafikYoneticisi>().Hemen(HavaDurumu.Acik); o.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            var m = o.Mac; var kam = Camera.main; kam.GetComponent<CepheKamerasi>().enabled = false; kam.fieldOfView = 42f; var uc = o.GetComponent<Ucaklar>(); float t0 = Time.realtimeSinceStartup; o.Hiz = 10f; while (Time.realtimeSinceStartup - t0 < 60f && !(m.Evre != SaldiriEvresi.Ara && m.Bolgeler.Any(q => q.DusmanBirlik > 0 && q.Birlik > 0))) yield return null; o.Hiz = 1f; m.Ayar.HasarKatsayisi = 0f; m.Ayar.DusmanKayipSaat = 999f; m.Ayar.BombaciKayip = 0;
            int e = 0; for (int i = 0; i < m.Bolgeler.Length; i++) if (Mathf.Min(m.Bolgeler[i].Birlik, m.Bolgeler[i].DusmanBirlik) > Mathf.Min(m.Bolgeler[e].Birlik, m.Bolgeler[e].DusmanBirlik)) e = i; if (m.Filolar.Count > 0) { m.Indir(0); m.Devriye(0, Hedef.Cephe + e); }
            int no = 0; Vector3 ky = Vector3.zero, kb = Vector3.zero; bool ilk = true; Time.captureFramerate = 30;
            IEnumerator Cekim(string ne, float sure, Vector3 k, float bekle)
            {
                Transform t = null; float s = 0f; while (t == null && s < bekle) { t = uc.Izle(ne); s += Time.deltaTime; yield return null; } if (t == null) { Yaz("film yok " + ne); yield break; } ilk = true; Yaz($"film {ne} kare {no}");
                for (s = 0f; s < sure && t != null; s += 1f / 30f) { Vector3 y = t.forward; y.y = 0f; y.Normalize(); Vector3 p = t.position + y * k.z + Vector3.Cross(Vector3.up, y) * k.x + Vector3.up * k.y; p.y = Mathf.Max(p.y, Mathf.Max(0f, o.Yukseklik(p.x, p.z)) + 4f); ky = ilk ? p : Vector3.Lerp(ky, p, 0.07f); kb = ilk ? t.position : Vector3.Lerp(kb, t.position, 0.35f); ilk = false; ky.y = Mathf.Max(ky.y, Mathf.Max(0f, o.Yukseklik(ky.x, ky.z)) + 3f); kam.transform.position = ky; kam.transform.LookAt(kb); yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(klasor, $"k{no++:00000}.jpg"), tx.EncodeToJPG(90)); Destroy(tx); yield return null; }
            }
            m.Bombacilar.Add(new Bombaci()); yield return null; m.BombaAt(e); yield return Cekim("bombaci", 21f, new Vector3(17f, 8f, -25f), 2f); yield return Cekim("dalis", 6.5f, new Vector3(9f, 7f, -24f), 40f);
            m.Dalgalar.Add(new Dalga { Hedef = Hedef.Cephe + e, KalanSaat = 0.2f }); for (float s = 0f; s < 1.5f; s += Time.deltaTime) yield return null; yield return Cekim("dusman", 6.4f, new Vector3(-24f, 9f, 34f), 2f); yield return Cekim("dusen", 5f, new Vector3(16f, 8f, -28f), 4f);
            if (m.Filolar.Count > 0) { m.Indir(0); yield return Cekim("avci", 24f, new Vector3(13f, 5f, -19f), 3f); } Time.captureFramerate = 0; Yaz("film bitti " + no);
        }

        /// <summary>Treni yakından izler: kalkış, tekerlekler, durak, yük; hızını ve raydan sapmasını yazar.</summary>
        IEnumerator TrenTuru(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); o.GetComponent<OyunArayuzu>().BrifingKapat(); Kur(o); o.Mac.Ayar.RastgeleOlay = false; o.Mac.SavasiBaslat(); o.GetComponent<GrafikYoneticisi>().Hemen(HavaDurumu.Acik); o.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            var ts = o.GetComponent<Tasitlar>(); var kam = Camera.main; kam.GetComponent<CepheKamerasi>().enabled = false; kam.fieldOfView = 40f; o.Hiz = 1f; yield return null; yield return null; w_ = 0f; while (!ts.TrenVar && w_ < 15f) { w_ += Time.unscaledDeltaTime; yield return null; } if (!ts.TrenVar) { Yaz(ad + " tren yok"); yield break; } o.Secim.enabled = false; foreach (var lr in o.GetComponentsInChildren<LineRenderer>()) if (lr.loop) lr.enabled = false;
            void Bak(float x, float z, float y, float bx, float by) { var l = ts.OnLok; Vector3 p = l.position + l.right * x + l.forward * z; p.y = Mathf.Max(l.position.y, o.Yukseklik(p.x, p.z)) + y; kam.transform.position = p; kam.transform.LookAt(l.position + l.right * bx + Vector3.up * by); }
            float t0 = Time.realtimeSinceStartup, en = 0f, eski = 0f, enIvme = 0f; int dur = 0, n = 0, vb = 0; bool yur = false; float son = -9f; string iz = "";
            while (Time.realtimeSinceStartup - t0 < (b == 0 ? 75f : 45f))
            {
                float t = Time.realtimeSinceStartup - t0; int k = (int)(t / 7f) % 5; if (k == 0) Bak(12f, 11f, 3.2f, -2f, 1.8f); else if (k == 1) Bak(0.5f, 6.5f, 1.2f, 0f, 1f); else if (k == 2) Bak(-34f, 30f, 14f, -34f, 1f); else if (k == 3) Bak(26f, -9f, 3f, 0f, 2f); else Bak(-22f, 9f, 5f, -26f, 1.5f);
                yield return null; float v = ts.TrenHizi; if (Time.deltaTime > 0f) enIvme = Mathf.Max(enIvme, Mathf.Abs(v - eski) / Time.deltaTime); eski = v; en = Mathf.Max(en, v); if (yur && v <= 0f) dur++; yur = v > 0f;
                if (t - son > 2.3f) { son = t; iz += $" {v:0.0}/{o.Efekt.BacaSayisi}"; vb += ts.BinadaVagon(); yield return Cek($"{b}{ad}_t{n++:00}"); }
            }
            Yaz($"TREN {ad} en hızlı {en:0.0} m/sn durak {dur} en sert ivme {enIvme:0.0} binaya değen {vb} {ts.DegenVagon} hızlar{iz}"); yield return Fps(ad + " tren");
            // Hat kopunca fren
            o.Mac.Ayar.RastgeleOlay = true; float w = Time.realtimeSinceStartup; while (ts.TrenHizi < 8f && Time.realtimeSinceStartup - w < 40f) yield return null; Bak(20f, 14f, 6f, -6f, 1f); bool sb = o.Mac.OlayTetikle(OlayTuru.Sabotaj); yield return new WaitForSecondsRealtime(0.4f); yield return Cek($"{b}{ad}_v0sabotaj"); yield return new WaitForSecondsRealtime(5f); Yaz($"TREN {ad} sabotaj {sb} hız {ts.TrenHizi:0.0}"); yield return Cek($"{b}{ad}_v1durdu");
        }

        /// <summary>Bütün rastgele olayları sırayla tetikler, telgrafını çeker ve etkisini yazar.</summary>
        IEnumerator OlayTuru_(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2f); var o = FindAnyObjectByType<OyunYoneticisi>(); var ui = o.GetComponent<OyunArayuzu>(); ui.BrifingKapat(); Kur(o); var m = o.Mac; m.Ayar.RastgeleOlay = false; m.Ayar.HasarKatsayisi = 0f; m.Ayar.CikarmaKayipSaat = 999f; m.Ayar.IlkSaldiriSaat = 60f; m.SavasiBaslat(); var kam = Camera.main.GetComponent<CepheKamerasi>(); yield return Hizli(o, 0.5f); foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi }) m.UretimEkle(t, 0);
            foreach (OlayTuru t in Enum.GetValues(typeof(OlayTuru)))
            {
                if (!m.Ayar.Cikarma && t == OlayTuru.YanlisIstihbarat || !m.Ayar.Cikarma && t == OlayTuru.TelsizCozuldu) continue; if (t == OlayTuru.FabrikaYangini) { typeof(Mac).GetProperty("Celik").SetValue(m, 80f); m.UretimEkle(YapiTuru.Kisla, 0); m.UretimEkle(YapiTuru.Kisla, 0); } w_ = 0f; while (m.OlayEngeli(t) != null && w_ < 30f) { o.Hiz = 8f; w_ += Time.unscaledDeltaTime; yield return null; } o.Hiz = 1f; string eng = m.OlayEngeli(t); float c = m.Celik; int yd = m.Yedek[0], km = m.KamyonSayisi;
                if (t == OlayTuru.FabrikaYangini) kam.Git(o.Insaat.YapiMerkezi(YapiTuru.Kisla), 260f); else if (t == OlayTuru.Sabotaj || t == OlayTuru.TrenArizasi) kam.Git(o.GetComponent<Tasitlar>().TrenOrtasi, 260f); else kam.Git(new Vector3(0f, 0f, -40f), 700f); yield return new WaitForSecondsRealtime(1.3f);
                bool ol = m.OlayTetikle(t); yield return new WaitForSecondsRealtime(1.6f); yield return Cek($"{b}{ad}_o{(int)t:00}{t}"); if (m.BekleyenSecim != null) m.OlaySec(true); Yaz($"OLAY {ad} {t}: {ol} {eng} çelik {c:0}->{m.Celik:0} yedek {yd}->{m.Yedek[0]} kamyon {km}->{m.KamyonSayisi} tren {m.TrenYuku:0.0} hava {m.Hava} telgraf {ui.AcikTelgraf?.Baslik}"); yield return new WaitForSecondsRealtime(9f); yield return Hizli(o, 0.4f);
            }
            if (!m.Ayar.Cikarma) { m.Ayar.IlkSaldiriSaat = m.EvreSaati + 0.05f; float s = Time.realtimeSinceStartup; while (m.Evre != SaldiriEvresi.Ara && Time.realtimeSinceStartup - s < 80f) { o.Hiz = 12f; yield return null; } o.Hiz = 1f; int r0 = m.Istihbarat.Raporlar.Count; bool y1 = m.OlayTetikle(OlayTuru.YanlisIstihbarat); ui.YanAc("rapor"); yield return new WaitForSecondsRealtime(1.5f); yield return Cek($"{b}{ad}_o20sahte"); yield return Hizli(o, 1.5f); yield return new WaitForSecondsRealtime(1.5f); yield return Cek($"{b}{ad}_o21cikti"); Yaz($"OLAY yanlış istihbarat {y1} rapor {r0}->{m.Istihbarat.Raporlar.Count} telgraf {ui.AcikTelgraf?.Baslik}"); yield return new WaitForSecondsRealtime(9f); bool y2 = m.OlayTetikle(OlayTuru.TelsizCozuldu); yield return new WaitForSecondsRealtime(1.5f); yield return Cek($"{b}{ad}_o22telsiz"); Yaz($"OLAY telsiz {y2} {ui.AcikTelgraf?.Metin}"); }
        }
        float w_;

        static int HedefZ(OyunYoneticisi o) { int e = 0; for (int i = 0; i < o.Mac.Bolgeler.Length; i++) if (o.Mac.Bolgeler[i].DusmanBirlik > o.Mac.Bolgeler[e].DusmanBirlik) e = i; return Hedef.Cephe + e; }

        IEnumerator Yakin(OyunYoneticisi o, Camera c, int h)
        {
            Vector3 p = o.HedefYeri(h); o.Hiz = 1f; c.fieldOfView = 34f;
            c.transform.position = p + (h == Hedef.Maden ? new Vector3(-70f, 60f, -120f) : new Vector3(-60f, 48f, o.Mac.Ayar.Cikarma ? -120f : -95f)); c.transform.LookAt(p + new Vector3(0f, 0f, o.Mac.Ayar.Cikarma ? 0f : 18f));
            yield return new WaitForSecondsRealtime(3f);
        }

        IEnumerator Hizli(OyunYoneticisi o, float saat)
        {
            float s = o.Mac.Saat; o.Hiz = 12f; float t = Time.realtimeSinceStartup;
            while (o.Mac.Durum == MacDurumu.Savas && o.Mac.Saat < s + saat && Time.realtimeSinceStartup - t < 90f) yield return null;
            o.Hiz = 1f;
        }

        IEnumerator Fps(string ad) { int n = 0; float t = Time.realtimeSinceStartup, en = 0f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; yield return null; while (Time.realtimeSinceStartup - t < 4f) { en = Mathf.Max(en, Time.unscaledDeltaTime); n++; yield return null; } Yaz($"{ad}: {n / 4f:0} kare/sn, en uzun kare {en * 1000f:0} ms"); QualitySettings.vSyncCount = 1; }

        // ---------------- Otomatik kurulum ----------------

        /// <summary>Savaşta basit yönetim: üretimi sürdürür, yedeği en zayıf cepheye yollar.</summary>
        static void Yonet(Mac m)
        {
            if (m.BekleyenSecim != null) m.OlaySec(true);
            foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) if (m.Bul(t) != null && m.Hane(t).Sira.Count == 0) m.UretimEkle(t, t == YapiTuru.Kisla ? Mathf.FloorToInt(m.Saat) % 4 : t == YapiTuru.UcakFabrikasi ? 1 : 0);
            int z = -1; float en = -99f; for (int i = 0; i < m.Bolgeler.Length; i++) { var b = m.Bolgeler[i]; if (m.Ayar.Cikarma ? b.Kuvvet == 0 : b.DusmanKuvvet == 0) continue; float d = m.EtkinDusman(b) - b.Guc; if (d > en) { en = d; z = i; } }
            if (z < 0) return; for (int q = 0; q < 4; q++) m.Tasi(-1, z, (Sinif)q); for (int q = 0; q < 2; q++) m.TankTasi(-1, z, (TankTuru)q); if (m.HazirBombaci > 0) m.BombaAt(z);
            if (en > 0f && !m.Ayar.Cikarma) for (int i = 0; i < m.Bolgeler.Length; i++) if (i != z && m.Bolgeler[i].DusmanKuvvet == 0 && m.Bolgeler[i].Birlik > 0) { m.BirlikKaydir(i, z); break; }
        }

        static bool Ekle(Mac m, int i)
        {
            foreach (var s in m.Ayar.Cikarma ? new[] { Sinif.Hucum, Sinif.Makineli, Sinif.Tanksavar } : new[] { Sinif.Tanksavar, Sinif.Makineli, Sinif.Hucum }) if (m.Bolgeler[i].Askerler[(int)s] == 0 && m.BirlikEkle(i, s)) return true;
            return m.BirlikEkle(i);
        }

        void Kur(OyunYoneticisi o)
        {
            var m = o.Mac; int n = m.Bolgeler.Length; var ol = m.Istihbarat.Olasilik; bool cik = m.Ayar.Cikarma;
            var sira = Enumerable.Range(0, n).OrderBy(i => ol.Length == n ? (cik ? ol[i] : -ol[i]) : i).ToArray();
            // Savunmada olasılığa göre dağıt, çıkarmada zayıf iki kıyıya yüklen.
            if (cik && !m.IkinciHat) for (int t = 0; t < 40; t++) Ekle(m, sira[t % 2]);
            else for (int t = 0; t < 40; t++) { int en = 0; float ed = -1f; for (int i = 0; i < n; i++) { if (m.Bolgeler[i].Birlik >= m.Ayar.BolgeBirlikSiniri) continue; float d = (ol.Length == n ? ol[i] : 1f) / (m.Bolgeler[i].Birlik + 1f); if (d > ed) { ed = d; en = i; } } if (!Ekle(m, en)) break; }
            foreach (int i in sira.Take(2)) if (m.Bolgeler[i].Birlik > 0) m.SiperEkle(i);
            if (!m.IkinciHat) { m.VardiyaAc(); m.VardiyaAc(); }
            foreach (int i in m.Bolgeler.Select((b, i) => i).OrderByDescending(i => m.Bolgeler[i].Birlik)) if (m.Bolgeler[i].Birlik > 0 && m.Bolgeler[i].Kamyon == 0) m.KamyonEkle(i);
            if (!m.IkinciHat) { m.UcaksavarKur(Hedef.Maden); m.UcaksavarKur(Hedef.Kopru); if (m.FiloAl()) m.Devriye(0, Hedef.Kopru); }
            foreach (int i in sira) for (int q = 0; q < 2; q++) while (m.YedekTank[q] > 0 && m.TankEkle(i, (TankTuru)q)) { }
            HatKur(o, sira[0]);
            var fb = m.Bul(YapiTuru.Fabrika); if (fb == null) return; Vector3 fm = o.Zemin(fb.Yer.X, fb.Yer.Z);
            foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) if (m.Bul(t) == null && !Ara(o, t, fm + new Vector3(50f, 0f, -45f), 190f, out _)) Yaz("kurulamadı: " + t);
            if (m.Bul(YapiTuru.TankFabrikasi) != null) m.VagonEmri(3, VagonYuku.Parca, (int)YapiTuru.TankFabrikasi);
        }

        bool Ara(OyunYoneticisi o, YapiTuru t, Vector3 p, float r, out Vector3 yer)
        {
            for (float d = 0f; d <= r; d += 14f) for (int a = 0; a < (d == 0f ? 1 : 10); a++) for (int y = 0; y < 4; y++)
            { yer = o.Zemin(p + Quaternion.Euler(0f, a * 36f, 0f) * Vector3.forward * d); if (o.Insaat.OtomatikYapi(t, yer, (Mac.UretimBinasi(t) ? 180f : 0f) + y * 90f)) return true; }
            yer = p; return false;
        }

        void HatKur(OyunYoneticisi o, int bolge)
        {
            var m = o.Mac; Vector3 my = o.Zemin(o.Harita.yatak[0].V); Vector3 f = Vector3.zero, s;
            if (m.Bul(YapiTuru.Maden) == null) { bool k = false; for (int y = 0; y < 8 && !k; y++) k = o.Insaat.OtomatikYapi(YapiTuru.Maden, my, y * 45f); if (!k) { Yaz("maden kurulamadı"); return; } }
            o.Bolge(bolge, out var by, out _); Vector3 hedef = m.Ayar.Cikarma ? new Vector3(0f, 0f, -190f) : new Vector3(by.x * 0.6f, 0f, by.z - 90f);
            var fy = m.Bul(YapiTuru.Fabrika); if (fy == null) { if (!Ara(o, YapiTuru.Fabrika, my + new Vector3(120f, 0f, 20f), 90f, out f)) { Yaz("fabrika kurulamadı"); return; } } else f = o.Zemin(fy.Yer.X, fy.Yer.Z);
            if (m.Bul(YapiTuru.Istasyon) == null && !Ara(o, YapiTuru.Istasyon, hedef, 100f, out _)) { Yaz("istasyon kurulamadı"); return; }
            var iy = m.Bul(YapiTuru.Istasyon); s = o.Zemin(iy.Yer.X, iy.Yer.Z);
            if (m.Raylar.Count == 0) Bagla(o, my, f); if (!m.HatTamam) Bagla(o, f, s);
        }

        /// <summary>Takıldığı yeri yasaklayıp başka güzergâh arar; en çok 12 kez.</summary>
        void Bagla(OyunYoneticisi o, Vector3 a, Vector3 b)
        {
            var yasak = new HashSet<Vector2Int>(); for (int i = 0; i < 12; i++) { var s = Doseme(o, a, b, yasak, i == 11); if (s == null) return; a = s.Value; }
        }

        Vector3? Doseme(OyunYoneticisi o, Vector3 a, Vector3 b, HashSet<Vector2Int> yasak, bool sonuncu)
        {
            const float G = 14f; int Nx = 100, Nz = 90; Vector2Int H(Vector3 p) => new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((p.x + 700f) / G), 0, Nx - 1), Mathf.Clamp(Mathf.RoundToInt((p.z + 840f) / G), 0, Nz - 1));
            Vector3 D(Vector2Int q) => o.Zemin(q.x * G - 700f, q.y * G - 840f); Vector2Int s = H(a), e = H(b);
            var g = new Dictionary<Vector2Int, float> { [s] = 0f }; var once = new Dictionary<Vector2Int, Vector2Int>(); var acik = new List<Vector2Int> { s }; var kapali = new HashSet<Vector2Int>();
            while (acik.Count > 0)
            {
                int ei = 0; for (int i = 1; i < acik.Count; i++) if (g[acik[i]] + Vector2Int.Distance(acik[i], e) < g[acik[ei]] + Vector2Int.Distance(acik[ei], e)) ei = i;
                var q = acik[ei]; acik.RemoveAt(ei); if (q == e) break; if (!kapali.Add(q)) continue; Vector3 p = D(q);
                for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    var k = new Vector2Int(q.x + x, q.y + z); if (k == q || k.x < 0 || k.y < 0 || k.x >= Nx || k.y >= Nz || kapali.Contains(k) || k != e && yasak.Contains(k)) continue; Vector3 r = D(k);
                    if (k != e && (!o.Insaat.KendiTarafi(r) || o.Engel.EvVar(r, 5f) || o.Engel.Ev(r, 5f) || o.Mac.Yapilar.Any(q2 => { Vector3 yc = o.Insaat.YapiMerkezi(q2.Tur); return new Vector2(yc.x - r.x, yc.z - r.z).magnitude < 23f && new Vector2(a.x - r.x, a.z - r.z).magnitude > 20f && new Vector2(b.x - r.x, b.z - r.z).magnitude > 20f; }))) continue;
                    float u = Vector2.Distance(q, k), eg = Mathf.Abs(Mathf.Max(r.y, 2.4f) - Mathf.Max(p.y, 2.4f)) / (u * G), y = g[q] + u * (1f + eg * 12f + (eg > 0.17f ? 14f : 0f) + (r.y < 0.5f ? 3f : 0f) + (o.Engel.YolaUzaklik(r.x, r.z) < 2f ? 1.5f : 0f));
                    if (!g.TryGetValue(k, out float es) || y < es) { g[k] = y; once[k] = q; acik.Add(k); }
                }
            }
            if (!once.ContainsKey(e)) { Yaz("yol yok"); return null; }
            var yol = new List<Vector3> { b }; for (var q = e; once.ContainsKey(q); q = once[q]) if (q != e) yol.Add(D(q)); yol.Add(a); yol.Reverse();
            int c = 0; while (c < yol.Count - 1)
            {
                int j = Mathf.Min(yol.Count - 1, c + 11); for (; j > c; j--) if (o.Insaat.OtomatikRay(yol[c], yol[j])) break;
                if (j == c) { if (!sonuncu) { yasak.Add(H(yol[c + 1])); if (c > 0) yasak.Add(H(yol[c])); return yol[c]; } Yaz($"ray döşenemedi {yol[c]} kalan {yol.Count - c} celik {o.Mac.Celik:0.0} neden {o.Insaat.SonEngel}"); return null; }
                c = j;
            }
            return null;
        }
    }
}
