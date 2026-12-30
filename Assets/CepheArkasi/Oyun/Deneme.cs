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
        string klasor; readonly List<string> kayit = new List<string>(); int hata; float enKotuKare;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bak()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-deneme"); if (i < 0 || i + 1 >= a.Length) return;
            var d = new GameObject("Deneme").AddComponent<Deneme>(); d.klasor = a[i + 1]; DontDestroyOnLoad(d.gameObject);
        }

        void Yaz(string m) { kayit.Add(m); File.WriteAllLines(Path.Combine(klasor, "deneme.txt"), kayit); }

        IEnumerator Start()
        {
            Directory.CreateDirectory(klasor); Application.runInBackground = true; Oturum.KayitKapali = true; int kl = Array.IndexOf(Environment.GetCommandLineArgs(), "-kalite"); GoruntuAyari.Gecici(kl >= 0 ? int.Parse(Environment.GetCommandLineArgs()[kl + 1]) : 2); if (Array.IndexOf(Environment.GetCommandLineArgs(), "-temizle") >= 0) Oturum.KaydiSil();
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { hata++; if (hata < 15) Yaz("HATA " + m + " | " + s.Split('\n').FirstOrDefault()); } };
            yield return new WaitForSecondsRealtime(9f); yield return Cek("menu"); Oturum.Zorluk = Zorluk.Kolay;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-gorsel") >= 0) { for (int b = 0; b < 4; b++) yield return Gorsel(b); Yaz("BITTI hata=" + hata); Application.Quit(); yield break; }
            StartCoroutine(YonDenetimi());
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
            var lok = o.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "lok(Clone)"); if (lok != null)
            {
                o.Hiz = 3f; bas = Time.realtimeSinceStartup; Vector3 yon0 = lok.right; while (Time.realtimeSinceStartup - bas < 45f && Vector3.Dot(yon0, lok.right) > 0.9f) { yield return null; if ((lok.position - eskiYer.GetValueOrDefault(lok)).sqrMagnitude > 0f) yon0 = Vector3.Slerp(yon0, lok.right, 0.05f); }
                o.Hiz = 1f; var m = lok.position; for (int i = 0; i < 5; i++) { Bak(m + new Vector3(30f, 0f, -38f), 24f, lok.position, 1f); yield return Cek($"{b}{ad}_u{i}tren"); yield return new WaitForSecondsRealtime(2.2f); }
            }
            Yaz($"{ad} hayatta asker {o.GetComponentsInChildren<Transform>().Count(t => t.name == "asker")}");
        }

        IEnumerator Bolum(int b)
        {
            string ad = Ayar.Haritalar[b]; yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2.5f); yield return Cek(b + ad + "_1brifing");
            var o = FindAnyObjectByType<OyunYoneticisi>(); var ui = o.GetComponent<OyunArayuzu>(); if (b == 0) { yield return FareDenemesi(o, ui); yield return SceneManager.LoadSceneAsync(ad); yield return new WaitForSecondsRealtime(2.5f); o = FindAnyObjectByType<OyunYoneticisi>(); ui = o.GetComponent<OyunArayuzu>(); } ui.BrifingKapat(); yield return new WaitForSecondsRealtime(0.6f);
            Kur(o); yield return new WaitForSecondsRealtime(1f); yield return Cek(b + ad + "_2plan");
            foreach (YapiTuru t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) { if (o.Mac.Bul(t) == null) { Yaz(ad + " kurulamadı " + t); continue; } o.Mac.UretimEkle(t, 0); o.Mac.UretimEkle(t, 1); o.Secim.Sec(SecimTuru.Yapi, (int)t); Camera.main.GetComponent<CepheKamerasi>().Git(o.Insaat.YapiMerkezi(t), b == 0 ? 170f : 200f); yield return new WaitForSecondsRealtime(2.2f); yield return Cek(b + ad + "_y" + t); }
            if (b == 0) { o.Secim.Sec(SecimTuru.Meydan); Camera.main.GetComponent<CepheKamerasi>().Git(o.Harita.meydan.V, 420f); yield return new WaitForSecondsRealtime(2f); yield return Cek("panel_meydan"); o.Secim.Sec(SecimTuru.Depo); yield return new WaitForSecondsRealtime(0.5f); yield return Cek("panel_depo"); }
            o.Secim.Temizle(); Camera.main.GetComponent<CepheKamerasi>().Git(new Vector3(0f, 0f, -40f), 1050f);
            Yaz($"{ad}: hat={o.Mac.HatTamam} uzunluk={o.Mac.HatUzunlugu:0} kapasite={o.Mac.TrenKapasitesi:0.0} celik={o.Mac.Celik:0.0} kereste={o.Mac.Kereste:0.0} birlik={o.Mac.ToplamBirlik}");
            var c = Camera.main; var k = c.GetComponent<CepheKamerasi>(); o.Mac.SavasiBaslat();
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
            o.Hiz = 1f; yield return new WaitForSecondsRealtime(1f); yield return Cek(b + ad + "_7son"); Yaz($"{ad}: sonuc={o.Mac.Durum} saat={o.Mac.Saat:0.0} ikinciHat={ikinci} hata={hata}"); foreach (var x in o.Olaylar.Take(6)) Yaz("   " + x);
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
            var b = d.rootVisualElement.Query<Button>().ToList().Where(q => q.text != null && q.text.StartsWith(yazi) && Gorunur(q) && q.worldBound.width > 1f).Skip(sira).FirstOrDefault();
            if (b == null) { Yaz("FARE düğme yok: " + yazi); yield break; }
            for (var p = b.parent; p != null; p = p.parent) if (p is ScrollView v) { v.ScrollTo(b); yield return null; yield return null; break; }
            Vector2 c = b.worldBound.center; float o = Screen.height / d.rootVisualElement.panel.visualTree.layout.height; yield return Tikla(new Vector2(c.x * o, Screen.height - c.y * o));
        }

        IEnumerator FareDenemesi(OyunYoneticisi o, OyunArayuzu ui)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var m in InputSystem.devices.OfType<Mouse>().ToArray()) InputSystem.DisableDevice(m);
            fare = InputSystem.AddDevice<Mouse>("SanalFare"); fare.MakeCurrent(); var d = ui.GetComponent<UIDocument>(); var c = Camera.main; var kam = c.GetComponent<CepheKamerasi>(); var og = o.Ogretici;
            if (Oturum.OgreticiAcik) yield return DugmeyeBas(d, "Öğreticiyle başla"); else { yield return DugmeyeBas(d, "Öğreticiyi aç"); } if (!og.Acik) og.Basla(true); yield return new WaitForSecondsRealtime(0.6f); yield return Cek("ogretici_1");
            Vector2 E(Vector3 p) => c.WorldToScreenPoint(o.Zemin(p)); Vector3 my = o.Harita.yatak[0].V, f = new Vector3(-215f, 0f, -200f), s = new Vector3(-120f, 0f, -120f), kis = new Vector3(-160f, 0f, -262f);
            void Not(string m) => Yaz($"OGRETICI {m}: adım {og.Sira + 1}/{og.Toplam}");
            kam.Git(new Vector3(-180f, 0f, -190f), 560f); yield return new WaitForSecondsRealtime(1.6f); Not("kamera");
            IEnumerator Kurmaca(string ad, Vector3 p, YapiTuru t)
            {
                if (!ui.InsaAcik) yield return DugmeyeBas(d, "İNŞA ET"); yield return DugmeyeBas(d, ad); kam.Git(new Vector3(-180f, 0f, -190f), 560f); yield return new WaitForSecondsRealtime(1.2f);
                foreach (var k in new[] { Vector3.zero, new Vector3(20f, 0f, -20f), new Vector3(-25f, 0f, -10f), new Vector3(30f, 0f, 25f), new Vector3(-30f, 0f, 30f), new Vector3(55f, 0f, 0f), new Vector3(0f, 0f, 50f) }) { if (o.Mac.Bul(t) != null) break; yield return Tikla(E(p + k)); }
                if (o.Mac.Bul(t) == null) Yaz($"FARE {ad} kurulamadı: {o.Insaat.Aciklama}"); yield return new WaitForSecondsRealtime(0.6f); Not(ad);
            }
            yield return Cek("ogretici_2"); yield return Kurmaca("Maden", my, YapiTuru.Maden); yield return Kurmaca("Fabrika", f, YapiTuru.Fabrika); yield return Kurmaca("İstasyon", s, YapiTuru.Istasyon);
            Vector3 fy = o.Zemin(o.Mac.Bul(YapiTuru.Fabrika).Yer.X, o.Mac.Bul(YapiTuru.Fabrika).Yer.Z), sy = o.Zemin(o.Mac.Bul(YapiTuru.Istasyon).Yer.X, o.Mac.Bul(YapiTuru.Istasyon).Yer.Z);
            yield return DugmeyeBas(d, "Ray döşe"); kam.Git(new Vector3(-180f, 0f, -190f), 560f); yield return new WaitForSecondsRealtime(1.2f); yield return Tikla(E(my)); InputSystem.QueueStateEvent(fare, new MouseState { position = E(fy) }); yield return new WaitForSecondsRealtime(0.4f); yield return Cek("fare_onizleme"); yield return Tikla(E(fy));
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
            yield return SecTikla(by); yield return DugmeyeBas(d, "Taşı"); yield return new WaitForSecondsRealtime(0.4f); yield return Cek("panel_tasima"); int h = e >= 2 ? 0 : 4; o.Bolge(h, out var hy, out _); kam.Git(new Vector3(0f, 0f, -20f), 1100f); yield return new WaitForSecondsRealtime(1.6f); yield return Tikla(E(hy)); yield return new WaitForSecondsRealtime(0.8f);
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

        void Bagla(OyunYoneticisi o, Vector3 a, Vector3 b)
        {
            const float G = 14f; int Nx = 100, Nz = 60; Vector2Int H(Vector3 p) => new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((p.x + 700f) / G), 0, Nx - 1), Mathf.Clamp(Mathf.RoundToInt((p.z + 420f) / G), 0, Nz - 1));
            Vector3 D(Vector2Int q) => o.Zemin(q.x * G - 700f, q.y * G - 420f); Vector2Int s = H(a), e = H(b);
            var g = new Dictionary<Vector2Int, float> { [s] = 0f }; var once = new Dictionary<Vector2Int, Vector2Int>(); var acik = new List<Vector2Int> { s }; var kapali = new HashSet<Vector2Int>();
            while (acik.Count > 0)
            {
                int ei = 0; for (int i = 1; i < acik.Count; i++) if (g[acik[i]] + Vector2Int.Distance(acik[i], e) < g[acik[ei]] + Vector2Int.Distance(acik[ei], e)) ei = i;
                var q = acik[ei]; acik.RemoveAt(ei); if (q == e) break; if (!kapali.Add(q)) continue; Vector3 p = D(q);
                for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    var k = new Vector2Int(q.x + x, q.y + z); if (k == q || k.x < 0 || k.y < 0 || k.x >= Nx || k.y >= Nz || kapali.Contains(k)) continue; Vector3 r = D(k);
                    if (k != e && (!o.Insaat.KendiTarafi(r) || o.Engel.EvVar(r, 5f) || o.Mac.Yapilar.Any(q2 => { Vector3 yc = o.Insaat.YapiMerkezi(q2.Tur); return new Vector2(yc.x - r.x, yc.z - r.z).magnitude < 23f && new Vector2(a.x - r.x, a.z - r.z).magnitude > 20f && new Vector2(b.x - r.x, b.z - r.z).magnitude > 20f; }))) continue;
                    float u = Vector2.Distance(q, k), eg = Mathf.Abs(Mathf.Max(r.y, 2.4f) - Mathf.Max(p.y, 2.4f)) / (u * G), y = g[q] + u * (1f + eg * 12f + (eg > 0.17f ? 14f : 0f) + (r.y < 0.5f ? 3f : 0f));
                    if (!g.TryGetValue(k, out float es) || y < es) { g[k] = y; once[k] = q; acik.Add(k); }
                }
            }
            if (!once.ContainsKey(e)) { Yaz("yol yok"); return; }
            var yol = new List<Vector3> { b }; for (var q = e; once.ContainsKey(q); q = once[q]) if (q != e) yol.Add(D(q)); yol.Add(a); yol.Reverse();
            int c = 0; while (c < yol.Count - 1)
            {
                int j = Mathf.Min(yol.Count - 1, c + 11); for (; j > c; j--) if (o.Insaat.OtomatikRay(yol[c], yol[j])) break;
                if (j == c) { Yaz($"ray döşenemedi {yol[c]} kalan {yol.Count - c} celik {o.Mac.Celik:0.0} neden {o.Insaat.SonEngel}"); return; }
                c = j;
            }
        }
    }
}
