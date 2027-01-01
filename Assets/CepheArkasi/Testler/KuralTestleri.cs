using System.Linq;
using CepheArkasi.Core;
using NUnit.Framework;

namespace CepheArkasi.Testler
{
    /// <summary>İnşaat, demiryolu, bütçe ve savaş kurallarının tasarımla aynı çalıştığını denetler.</summary>
    public class KuralTestleri
    {
        static readonly Nokta Yatak = new Nokta(0f, 0f), Fabrika = new Nokta(100f, 0f), Istasyon = new Nokta(300f, 0f);

        static Mac Kur(int bolum = 0, bool hat = true)
        {
            var m = new Mac(Ayar.Bolum(bolum, Zorluk.Normal), 5);
            m.HaritayiVer(Enumerable.Range(0, m.Bolgeler.Length).Select(i => new Nokta(i * 150f, 60f)).ToArray(), new[] { Yatak });
            if (!hat) return m;
            Assert.IsTrue(m.YapiKur(YapiTuru.Maden, Yatak)); Assert.IsTrue(m.YapiKur(YapiTuru.Fabrika, Fabrika)); Assert.IsTrue(m.YapiKur(YapiTuru.Istasyon, Istasyon));
            Assert.IsTrue(m.RayDose(Yatak, Fabrika, 100f, 0f)); Assert.IsFalse(m.HatTamam); Assert.IsTrue(m.RayDose(Fabrika, Istasyon, 200f, 0f));
            return m;
        }

        static void Ilerlet(Mac m, float saat) { for (float t = 0f; t < saat; t += 0.1f) m.Ilerlet(0.1f * m.Ayar.SaatSaniye); }

        [Test] public void Hat_uc_yapi_baglaninca_calisir() { var m = Kur(); Assert.IsTrue(m.HatTamam); Assert.AreEqual(300f, m.HatUzunlugu, 0.5f); }

        [Test] public void Maden_yalniz_yataga_kurulur() { var m = Kur(0, false); Assert.IsFalse(m.YapiKur(YapiTuru.Maden, new Nokta(400f, 200f))); Assert.IsTrue(m.YapiKur(YapiTuru.Maden, Yatak)); }

        [Test] public void Uzman_sinif_siniri_var() { var m = Kur(); Assert.IsTrue(m.BirlikEkle(0, Sinif.Makineli)); Assert.IsTrue(m.BirlikEkle(1, Sinif.Makineli)); Assert.IsFalse(m.BirlikEkle(2, Sinif.Makineli)); Assert.IsTrue(m.BirlikCikar(1, Sinif.Makineli)); Assert.IsTrue(m.BirlikEkle(2, Sinif.Makineli)); Assert.AreEqual(2, m.ToplamBirlik); }

        [Test] public void Tanksavar_yalniz_zirhli_kola_karsi_guclu() { var b = new Bolge { Millet = Millet.Fransa }; b.Askerler[(int)Sinif.Tanksavar] = 1; b.DusmanBirlik = 1; float az = b.Guc; b.DusmanTank = 2; Assert.Greater(b.Guc, az + 1f); }

        [Test] public void Her_sinifin_artisi_ve_eksisi_var() { foreach (Millet n in System.Enum.GetValues(typeof(Millet))) { var h = Askerler.Hepsi(n); Assert.AreEqual(4, h.Count); foreach (var s in h) { Assert.IsNotEmpty(s.Arti); Assert.IsNotEmpty(s.Eksi); } Assert.Greater(h[1].Savunma, h[0].Savunma); Assert.Greater(h[2].Taarruz, h[0].Taarruz); Assert.Greater(h[3].Zirh, 0f); } }

        [Test] public void Hucum_sinifi_kaydirilinca_yerine_varir() { var m = Kur(); m.BirlikEkle(0, Sinif.Hucum); m.SavasiBaslat(); Assert.IsFalse(m.BirlikKaydir(0, 1, Sinif.Tufekli)); Assert.IsTrue(m.BirlikKaydir(0, 1)); Ilerlet(m, 1.5f); Assert.AreEqual(1, m.Bolgeler[1].Askerler[(int)Sinif.Hucum]); }

        static readonly Nokta KislaYeri = new Nokta(150f, -60f), TankYeri = new Nokta(210f, -30f);

        [Test] public void Birlik_uzak_cepheye_tasinir() { var m = Kur(); m.Ayar.HasarKatsayisi = 0f; m.BirlikEkle(0); m.SavasiBaslat(); Assert.IsTrue(m.Tasi(0, 4, Sinif.Tufekli)); Assert.AreEqual(0, m.Bolgeler[0].Birlik); Ilerlet(m, 4f); Assert.AreEqual(1, m.Bolgeler[4].Birlik); }

        [Test] public void Kamyon_bitince_piyade_beklenir_tank_yurur()
        {
            var m = Kur(); for (int i = 0; i < 5; i++) m.BirlikEkle(0); Assert.IsTrue(m.TankEkle(0, TankTuru.Orta)); m.SavasiBaslat();
            for (int i = 0; i < m.Ayar.NakliyeKamyonu; i++) Assert.IsTrue(m.Tasi(0, 2, Sinif.Tufekli)); Assert.IsFalse(m.Tasi(0, 3, Sinif.Tufekli)); Assert.IsTrue(m.TankTasi(0, 3, TankTuru.Orta));
        }

        [Test] public void Kisla_asker_tank_fabrikasi_tank_uretir()
        {
            var m = Kur(); m.Ayar.HasarKatsayisi = 0f; m.VardiyaAc(); Assert.IsFalse(m.UretimEkle(YapiTuru.Kisla, 0)); Assert.IsTrue(m.YapiKur(YapiTuru.Kisla, KislaYeri)); Assert.IsTrue(m.YapiKur(YapiTuru.TankFabrikasi, TankYeri));
            int tank = m.ToplamTank; m.BirlikEkle(0); Assert.IsTrue(m.UretimEkle(YapiTuru.Kisla, 0)); Assert.IsTrue(m.UretimEkle(YapiTuru.TankFabrikasi, 0)); m.VagonEmri(0, VagonYuku.Parca, (int)YapiTuru.TankFabrikasi); m.SavasiBaslat(); Ilerlet(m, 3.5f);
            Assert.AreEqual(1, m.Yedek[0]); Assert.AreEqual(tank + 1, m.ToplamTank);
        }

        [Test] public void Parca_vagonu_uretimi_hizlandirir() { var m = Kur(); m.VardiyaAc(); m.YapiKur(YapiTuru.Kisla, KislaYeri); float a = m.UretimHizi(YapiTuru.Kisla); Assert.IsTrue(m.VagonEmri(0, VagonYuku.Parca, (int)YapiTuru.Kisla)); Assert.Greater(m.UretimHizi(YapiTuru.Kisla), a); Assert.IsFalse(m.VagonEmri(1, VagonYuku.Parca, (int)YapiTuru.TankFabrikasi)); }

        [Test] public void Malzeme_vagonu_celik_getirir() { var m = Kur(); m.VardiyaAc(); m.BirlikEkle(0); for (int i = 0; i < 4; i++) m.VagonEmri(i, VagonYuku.Malzeme); m.SavasiBaslat(); float c = m.Celik; Ilerlet(m, 1f); Assert.Greater(m.Celik, c + 1f); }

        [Test] public void Bolgeye_ayrilan_vagon_once_orayi_doyurur() { var m = Kur(); m.VardiyaAc(); for (int i = 0; i < 5; i++) { m.BirlikEkle(0, i < 2 ? Sinif.Makineli : Sinif.Tufekli); m.BirlikEkle(4); } for (int i = 0; i < 4; i++) m.VagonEmri(i, VagonYuku.Cephane, 4); m.SavasiBaslat(); Assert.Greater(m.Bolgeler[4].GelenYuk, m.Bolgeler[0].GelenYuk); }

        [Test] public void Tank_en_guclu_birliktir() { foreach (Millet n in System.Enum.GetValues(typeof(Millet))) for (int t = 0; t < 2; t++) foreach (var s in Askerler.Hepsi(n)) Assert.Greater(System.Math.Max(Tanklar.Bilgi(n, (TankTuru)t).Savunma, Tanklar.Bilgi(n, (TankTuru)t).Taarruz), System.Math.Max(s.Savunma, s.Taarruz)); }

        [Test] public void Hat_yoksa_tren_yuk_tasimaz() { var m = Kur(0, false); m.VardiyaAc(); Assert.AreEqual(0f, m.TrenYuku); }

        [Test] public void Kisa_hat_daha_cok_tasir()
        {
            var a = Kur(); var b = Kur(0, false); b.YapiKur(YapiTuru.Maden, Yatak); b.YapiKur(YapiTuru.Fabrika, Fabrika); b.YapiKur(YapiTuru.Istasyon, Istasyon);
            b.RayDose(Yatak, Fabrika, 100f, 0f); Assert.IsTrue(b.RayDose(Fabrika, Istasyon, 700f, 0f)); Assert.Greater(a.TrenKapasitesi, b.TrenKapasitesi);
        }

        [Test] public void Planlamada_sokmek_malzemeyi_geri_verir()
        {
            var m = Kur(0, false); float c = m.Celik, k = m.Kereste; m.RayDose(Yatak, Fabrika, 100f, 20f); Assert.Less(m.Celik, c); m.RaySok(m.Raylar[0]); Assert.AreEqual(c, m.Celik, 0.01f); Assert.AreEqual(k, m.Kereste, 0.01f);
        }

        [Test] public void Vurulan_ray_kopar_sonra_onarilir()
        {
            var m = Kur(); m.BirlikEkle(0); m.SavasiBaslat(); m.RayiVur(); Assert.IsFalse(m.HatTamam); Assert.IsTrue(m.HatDosendi); Assert.Greater(m.KopukKalanSaat, 0f);
        }

        [Test] public void Butceler_birbirine_karismaz()
        {
            var m = Kur(0, false); int a = m.AskerPuani, i = m.IkmalPuani, h = m.HavaPuani; Assert.IsTrue(m.VardiyaAc()); Assert.Less(m.IkmalPuani, i); Assert.AreEqual(a, m.AskerPuani); Assert.AreEqual(h, m.HavaPuani);
        }

        [Test] public void Durdurma_hakki_biter()
        {
            var m = Kur(); m.BirlikEkle(0); m.SavasiBaslat(); Assert.IsTrue(m.DurdurmayiDegistir()); float s = m.Saat; m.Ilerlet(10f); Assert.AreEqual(s, m.Saat, 0.001f); for (int i = 0; i < 200; i++) m.Ilerlet(1f); Assert.IsFalse(m.Durduruldu);
        }

        [Test] public void Hizli_cekilme_cepheyi_kamyonsuz_bosaltir()
        {
            var m = Kur(); m.Ayar.HasarKatsayisi = 0f; m.BirlikEkle(0); m.BirlikEkle(0); m.SavasiBaslat(); Assert.IsTrue(m.HizliCekil(0)); Assert.AreEqual(0, m.Bolgeler[0].Kuvvet); Assert.AreEqual(m.Ayar.NakliyeKamyonu, m.BosKamyon); Ilerlet(m, 0.8f); Assert.AreEqual(2, m.Yedek[0]); Assert.IsFalse(m.HizliCekil(0));
        }

        [Test] public void Geri_siperde_hat_daha_yavas_erir()
        {
            float Kalan(bool geri) { var m = new Mac(Ayar.Bolum(0, Zorluk.Normal), 5, new[] { 4, 0, 0, 0, 0 }); m.BirlikEkle(0); m.SavasiBaslat(); if (geri) Assert.IsTrue(m.MevziDegistir(0)); Ilerlet(m, 1f); return m.Bolgeler[0].Dayaniklilik; }
            Assert.Greater(Kalan(true), Kalan(false));
        }

        [Test] public void Hizli_hat_cekilmesi_savasi_durdurmaz()
        {
            var m = Kur(); for (int i = 0; i < 10; i++) m.BirlikEkle(i % 5); m.SavasiBaslat(); int n = m.ToplamBirlik; Assert.IsTrue(m.HizliHatCekil()); Assert.AreEqual(MacDurumu.Savas, m.Durum); Assert.IsTrue(m.IkinciHat); Assert.Greater(m.ToplamBirlik, n / 2); Assert.IsFalse(m.HizliHatCekil());
        }

        [Test] public void Savunan_cikarmayi_fark_edip_birlik_kaydirir()
        {
            var m = new Mac(Ayar.Bolum(2, Zorluk.Normal), 5, new[] { 1, 6, 3, 0, 0 }); for (int i = 0; i < 5; i++) m.BirlikEkle(0); m.SavasiBaslat(); Ilerlet(m, 0.6f); Assert.IsTrue(m.Bolgeler[0].FarkEdildi); Assert.Greater(m.DusmanNakilleri.Count, 0);
        }

        [Test] public void Bomba_iki_hedef_vurur_dusmani_sersemletir()
        {
            var m = new Mac(Ayar.Bolum(0, Zorluk.Normal), 5, new[] { 5, 0, 0, 0, 0 }); m.Ayar.BombaciKayip = 0; m.Ayar.HasarKatsayisi = 0f; m.Ayar.DusmanKayipSaat = 999f; m.Bombacilar.Add(new Bombaci()); m.SavasiBaslat(); int k = m.Bolgeler[0].DusmanKuvvet; Assert.IsTrue(m.BombaAt(0)); Ilerlet(m, m.Ayar.BombaUcusSaat + 0.1f); Assert.AreEqual(k - 2, m.Bolgeler[0].DusmanKuvvet); Assert.Greater(m.Bolgeler[0].SersemSaat, 0f);
        }

        [Test] public void Asfalt_yolu_hizlandirir_ve_malzeme_harcar()
        {
            var m = Kur(); float pay = 0f; m.AsfaltPayi = (a, b) => pay; var y = new YolKesimi { Uzunluk = 100f }; m.Yollar.Add(y); float once = m.TasimaSaati(0, 2, 1f), yuk = m.KamyonVerimi(0), c = m.Celik; Assert.IsTrue(m.AsfaltDose(y)); Assert.Less(m.Celik, c); Assert.IsFalse(m.AsfaltDose(y)); pay = 1f; Assert.Less(m.TasimaSaati(0, 2, 1f), once * 0.6f); Assert.Greater(m.KamyonVerimi(0), yuk);
        }

        [Test] public void Cikarma_birlik_kaldikca_surer()
        {
            var m = new Mac(Ayar.Bolum(2, Zorluk.Normal), 5, new[] { 1, 1, 1, 1, 1 }); m.Ayar.HasarKatsayisi = 0f; m.Ayar.CikarmaKayipSaat = 9999f; m.BirlikEkle(0); m.SavasiBaslat(); Ilerlet(m, 60f); Assert.AreEqual(MacDurumu.Savas, m.Durum);
            m.Ayar.CikarmaKayipSaat = 0.1f; m.YedekTank[0] = m.YedekTank[1] = 0; m.Bolgeler[0].DusmanBirlik = 40; Ilerlet(m, 30f); Assert.AreEqual(MacDurumu.Kaybedildi, m.Durum);
        }

        [Test] public void Bomba_dusman_siperini_yikar()
        {
            var m = new Mac(Ayar.Bolum(2, Zorluk.Normal), 5, new[] { 5, 0, 0, 0, 0 }); m.Ayar.BombaciKayip = 0; m.Bombacilar.Add(new Bombaci()); m.BirlikEkle(1); m.SavasiBaslat(); Assert.IsTrue(m.BombaAt(0)); Ilerlet(m, m.Ayar.BombaUcusSaat + 0.1f); float h = m.Bolgeler[0].DusmanSiperHasari; Assert.Greater(h, 0.4f); Ilerlet(m, 1f); Assert.Less(m.Bolgeler[0].DusmanSiperHasari, h);
        }

        [Test] public void Butun_bolumler_sonuca_ulasir([Values(0, 1, 2, 3)] int b)
        {
            var m = Kur(b); m.YedekTank[0] = m.YedekTank[1] = 0; for (int i = 0; i < m.Bolgeler.Length; i++) m.BirlikEkle(i); m.VardiyaAc(); m.SavasiBaslat();
            for (int t = 0; t < 60 && m.Durum != MacDurumu.Kazanildi && m.Durum != MacDurumu.Kaybedildi; t++) { if (m.Durum == MacDurumu.IkinciHatPlanlama) { for (int i = 0; i < 9; i++) m.BirlikEkle(i % m.Bolgeler.Length); m.SavasiBaslat(); } Ilerlet(m, 1f); }
            Assert.IsTrue(m.Durum == MacDurumu.Kazanildi || m.Durum == MacDurumu.Kaybedildi, m.Durum.ToString());
        }

        static System.Collections.Generic.List<string> Izle(Mac m, int b, out BasarimTakip t) { var l = new System.Collections.Generic.List<string>(); t = new BasarimTakip(m, b); t.Kazanildi += l.Add; return l; }
        static void Bitir(Mac m, MacDurumu d) => typeof(Mac).GetProperty("Durum").SetValue(m, d);

        [Test] public void Basarim_hat_kurulunca_bir_kez_verilir() { var m = Kur(); var l = Izle(m, 0, out var t); t.Denetle(); t.Denetle(); Assert.AreEqual(1, l.Count(q => q == "tren")); CollectionAssert.DoesNotContain(l, "zafer"); }

        [Test] public void Basarim_yenilgide_zafer_vermez() { var m = Kur(); var l = Izle(m, 0, out var t); Bitir(m, MacDurumu.Kaybedildi); t.Denetle(); Bitir(m, MacDurumu.Kazanildi); t.Denetle(); CollectionAssert.DoesNotContain(l, "zafer"); CollectionAssert.DoesNotContain(l, "meuse"); }

        [Test] public void Basarim_sedan_cekilmeden_kazanilir()
        {
            var m = Kur(); var l = Izle(m, 0, out var t); Bitir(m, MacDurumu.Kazanildi); t.Denetle(); CollectionAssert.IsSubsetOf(new[] { "zafer", "meuse", "soluksuz" }, l); CollectionAssert.DoesNotContain(l, "zor"); CollectionAssert.DoesNotContain(l, "baskin");
            m = Kur(); l = Izle(m, 0, out t); m.BirlikEkle(0); m.SavasiBaslat(); m.DurdurmayiDegistir(); m.Ilerlet(3f); m.DurdurmayiDegistir(); Assert.IsTrue(m.GeriCekil()); Bitir(m, MacDurumu.Kazanildi); t.Denetle(); CollectionAssert.Contains(l, "zafer"); CollectionAssert.DoesNotContain(l, "meuse"); CollectionAssert.DoesNotContain(l, "soluksuz");
        }

        [Test] public void Basarim_kerc_gemilere_donmeden_kazanilir()
        {
            foreach (bool don in new[] { false, true }) { var m = Kur(2); var l = Izle(m, 2, out var t); m.BirlikEkle(0); m.SavasiBaslat(); if (don) Assert.IsTrue(m.GeriCekil()); Bitir(m, MacDurumu.Kazanildi); t.Denetle(); Assert.AreEqual(!don, l.Contains("donusyok")); }
        }

        [Test] public void Basarim_kanal_koprusu_ister()
        {
            foreach (bool kopru in new[] { false, true }) { var m = Kur(1, false); m.YapiKur(YapiTuru.Maden, Yatak); m.YapiKur(YapiTuru.Fabrika, Fabrika); m.YapiKur(YapiTuru.Istasyon, Istasyon); m.RayDose(Yatak, Fabrika, 100f, 0f); Assert.IsTrue(m.RayDose(Fabrika, Istasyon, 200f, kopru ? 20f : 0f)); var l = Izle(m, 1, out var t); Bitir(m, MacDurumu.Kazanildi); t.Denetle(); Assert.AreEqual(kopru, l.Contains("kanal")); }
        }

        [Test] public void Basarim_kodlari_tek_ve_dolu() { Assert.AreEqual(BasarimTakip.Hepsi.Length, BasarimTakip.Hepsi.Select(q => q.Kod).Distinct().Count()); foreach (var b in BasarimTakip.Hepsi) { Assert.IsNotEmpty(b.Ad); Assert.IsNotEmpty(b.Aciklama); Assert.IsNotEmpty(b.Simge); } }

        static Mac OlayMaci(int bolum = 0) { var m = Kur(bolum); m.Ayar.HasarKatsayisi = 0f; m.Ayar.CikarmaKayipSaat = 999f; m.VardiyaAc(); m.BirlikEkle(0); m.KamyonEkle(0); m.SavasiBaslat(); return m; }

        [Test] public void Olay_kapaliyken_hic_olmaz() { var m = OlayMaci(); int n = 0; m.OlayOldu += _ => n++; Ilerlet(m, 13f); Assert.AreEqual(0, n); }

        [Test] public void Olaylar_sinirli_ve_tekrarsiz()
        {
            for (int b = 0; b < 4; b++) for (int ek = 0; ek < 4; ek++) { var m = OlayMaci(b); m.Ayar.RastgeleOlay = true; m.Ayar.DurdurmaSaniye += ek; for (int i = 0; i < ek; i++) m.BirlikEkle(i); var l = new System.Collections.Generic.List<OlayTuru>(); m.OlayOldu += q => l.Add(q.Tur); Ilerlet(m, 20f); Assert.LessOrEqual(l.Count, 7); Assert.AreEqual(l.Count, l.Distinct().Count()); if (b != 2) Assert.GreaterOrEqual(l.Count, 2); }
        }

        [Test] public void Tren_arizasi_yuku_keser_sonra_gecer() { var m = OlayMaci(); Ilerlet(m, 0.2f); Assert.Greater(m.TrenYuku, 0f); Assert.IsTrue(m.OlayTetikle(OlayTuru.TrenArizasi)); Assert.AreEqual(0f, m.TrenYuku); Ilerlet(m, 1.1f); Assert.Greater(m.TrenYuku, 0f); }

        [Test] public void Sabotaj_hatti_koparir_sonra_onarilir() { var m = OlayMaci(); Assert.IsTrue(m.OlayTetikle(OlayTuru.Sabotaj)); Assert.IsFalse(m.HatTamam); Assert.IsTrue(m.HatDosendi); Ilerlet(m, 1.7f); Assert.IsTrue(m.HatTamam); }

        [Test] public void Firtina_gelir_ve_eski_havaya_doner() { var m = OlayMaci(); var h = m.Hava; Assert.IsTrue(m.OlayTetikle(OlayTuru.AniFirtina)); Assert.AreEqual(HavaDurumu.Firtina, m.Hava); Assert.IsFalse(m.UcakKalkabilir); Ilerlet(m, 2.5f); Assert.AreEqual(h, m.Hava); }

        [Test] public void Yarali_treni_secimi() { foreach (bool e in new[] { true, false }) { var m = OlayMaci(); int y = m.Yedek[0]; Assert.IsTrue(m.OlayTetikle(OlayTuru.YaraliTreni)); Assert.IsNotNull(m.BekleyenSecim); m.OlaySec(e); Assert.IsNull(m.BekleyenSecim); Assert.AreEqual(y + (e ? 1 : 0), m.Yedek[0]); Assert.AreEqual(e, m.TrenArizaSaat > 0f); } }

        [Test] public void Cevapsiz_secim_hayir_sayilir() { var m = OlayMaci(); int y = m.Yedek[0]; m.OlayTetikle(OlayTuru.YaraliTreni); Ilerlet(m, 0.9f); Assert.IsNull(m.BekleyenSecim); Assert.AreEqual(y, m.Yedek[0]); Assert.AreEqual(0f, m.TrenArizaSaat); }

        [Test] public void Iyi_olaylar_kazandirir() { var m = OlayMaci(); int y = m.Yedek[0]; float c = m.Celik, k = m.KomurGeliri; Assert.IsTrue(m.OlayTetikle(OlayTuru.Gonulluler)); Assert.AreEqual(y + 1, m.Yedek[0]); Assert.IsTrue(m.OlayTetikle(OlayTuru.MuhimmatSandigi)); Assert.AreEqual(c + 6f, m.Celik, 0.01f); Assert.IsTrue(m.OlayTetikle(OlayTuru.KomurDamari)); Assert.AreEqual(k * 1.5f, m.KomurGeliri, 0.01f); }

        [Test] public void Konvoy_kamyon_kaybettirir() { var m = OlayMaci(); int k = m.KamyonSayisi; Assert.IsTrue(m.OlayTetikle(OlayTuru.KonvoyVuruldu)); Assert.AreEqual(k - 1, m.KamyonSayisi); Assert.IsFalse(m.OlayTetikle(OlayTuru.KonvoyVuruldu)); }

        [Test] public void Sahte_rapor_arada_gelir_ve_aciga_cikar()
        {
            var m = OlayMaci(); m.Ayar.HavaDegisir = false; while (m.Evre == SaldiriEvresi.IlkSaldiri && m.Saat < 15f) Ilerlet(m, 0.1f); Assert.AreEqual(SaldiriEvresi.Ara, m.Evre); OlayBilgi son = null; m.OlayOldu += q => son = q; int n = m.Istihbarat.Raporlar.Count; Assert.IsTrue(m.OlayTetikle(OlayTuru.YanlisIstihbarat)); Assert.AreEqual(n + 1, m.Istihbarat.Raporlar.Count); Assert.IsNull(son); var r = m.Istihbarat.Raporlar[n]; Assert.AreEqual(0, m.Bolgeler[r.Bolge].DusmanKuvvet); Ilerlet(m, 1.6f); Assert.IsNotNull(son); Assert.IsTrue(r.Dogrulandi && r.Yanlis);
        }
    }
}
