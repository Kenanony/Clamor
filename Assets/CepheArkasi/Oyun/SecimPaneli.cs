using System;
using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Haritada seçilen şeyin sağda açılan paneli.</summary>
    public sealed partial class OyunArayuzu
    {
        VisualElement panel, panelIc; Label panelBaslik; string panelIz = ""; int panelNo = -1; int seciliFilo; readonly List<Action> guncel = new List<Action>();
        public VisualElement Panel => panel;

        void PanelKur()
        {
            panel = Stil.Kagit(kok, 13f); var s = panel.style; s.position = Position.Absolute; s.right = 8f; s.top = 76f; s.width = 492f; s.maxHeight = 906f; Stil.Muhur(panel, "d_gizli", 130f, 62f, -10f, 78f, 16f, 0.20f);
            var b = Stil.Sira(panel, Justify.SpaceBetween); b.style.flexShrink = 0f; panelBaslik = Stil.Bas(b, "", 29f); panelBaslik.style.flexShrink = 1f; Stil.Dugme(b, "", () => S.Temizle(), 16f, null, "Esc ya da sağ tık", "kapat"); var ct = new VisualElement(); ct.style.flexShrink = 0f; panel.Add(ct); Stil.Cizgi(ct, 0f, 2f, 2f); Stil.Cizgi(ct, 0f, 7f, 1f);
            var k = new ScrollView(ScrollViewMode.Vertical); k.horizontalScrollerVisibility = ScrollerVisibility.Hidden; k.style.flexShrink = 1f; panel.Add(k); panelIc = k.contentContainer; Stil.Goster(panel, false);
        }

        /// <summary>Paneli yeniden kurmayı gerektiren her şeyin özeti; yalnız sayı değişirse etiketler yenilenir.</summary>
        string Iz()
        {
            var t = S.Tasinan; string y = $"{S.Tur}{S.Sira}|{M.Durum}|{M.IkinciHat}|{t?.Kaynak}{t?.Sinif}{t?.Tank}|{string.Join("", M.Yedek)}{string.Join("", M.YedekTank)}|{M.Yapilar.Count}";
            if (S.Tur == SecimTuru.Bolge) { var b = M.Bolgeler[S.Sira]; y += string.Join("", b.Askerler) + string.Join("", b.Tanklar) + b.Itiyor + b.Mevzi; }
            if (S.Tur == SecimTuru.Yapi && Mac.UretimBinasi((YapiTuru)S.Sira)) { var h = M.Hane((YapiTuru)S.Sira); y += string.Join(",", h.Sira.Select(q => q.Tur)) + h.Toplanma + "f" + M.Filolar.Count + M.Bombacilar.Count; }
            if (S.Tur == SecimTuru.Meydan) y += seciliFilo + string.Join("", M.Filolar.Select(f => $"{f.Ucak}{f.Gorev}{f.Hedef}{f.Temkinli}")) + M.UcakKalkabilir + M.KesifYapildi + M.Bombacilar.Count;
            return y;
        }

        void PanelYenile()
        {
            if (S == null) return; if (S.Tur == SecimTuru.Bolge && S.Sira >= M.Bolgeler.Length) S.Temizle();   // ikinci hatta cephe sayısı azalır
            bool var = S.Tur != SecimTuru.Yok && !brifingAcik && sonuc == null; if (var && panel.style.display == DisplayStyle.None) Stil.Ac(panel, 46f, 0f); else Stil.Goster(panel, var); if (!var) { panelIz = ""; return; }
            string iz = Iz();
            if (iz != panelIz || panelNo != S.No)
            {
                // Basılı tutulan düğme elinin altından kaybolmasın.
                var f = Mouse.current; if (FareArayuzde && f != null && f.leftButton.isPressed && panelNo == S.No) return;
                panelIz = iz; panelNo = S.No; panelIc.Clear(); guncel.Clear(); Stil.Ipucu = null; panelBaslik.text = S.Ad(S.Tur, S.Sira);
                if (S.Tasinan != null) TasimaPaneli();
                else if (S.Tur == SecimTuru.Bolge) BolgePaneli(S.Sira);
                else if (S.Tur == SecimTuru.Tren) TrenPaneli();
                else if (S.Tur == SecimTuru.Depo) DepoPaneli();
                else if (S.Tur == SecimTuru.Meydan) MeydanPaneli();
                else YapiPaneli((YapiTuru)S.Sira);
            }
            foreach (var g in guncel) g();
        }

        // ---------------- Küçük parçalar ----------------

        static string RK(string m, Color c) => R(m, Stil.Koyu(c));
        void Baslik(string m) { var l = Stil.Bas(panelIc, m, 17f, Stil.Sari); l.style.marginTop = 11f; l.enableRichText = true; Stil.Cizgi(panelIc, 0f, 5f); }
        Label Not(string m, Color? c = null) { var l = Stil.Yaz(panelIc, m, 15f, false, c ?? Stil.Soluk); l.style.marginBottom = 3f; l.enableRichText = true; return l; }
        void Canli(Label l, Func<string> f) { l.enableRichText = true; guncel.Add(() => l.text = f()); }

        void Ayarla(VisualElement k, Func<string> yazi, Action az, Action cok, string ip = null)
        {
            var s = Stil.Sira(k, Justify.SpaceBetween); s.style.minHeight = 32f; var l = Stil.Yaz(s, "", 16f); l.style.flexShrink = 1f; Canli(l, yazi); var g = Stil.Sira(s); g.style.flexShrink = 0f;
            Stil.Dugme(g, "−", az, 18f, null, ip).style.width = 40f; Stil.Dugme(g, "+", cok, 18f, null, ip).style.width = 38f;
        }

        void TopSatiri(int hedef) => Ayarla(panelIc, () => $"Uçaksavar {M.Ucaksavar(hedef)}/{M.Ayar.UcaksavarSiniri}  {RK("•", M.KorumaBul(hedef) >= 2 ? Stil.Yesil : M.KorumaBul(hedef) == 1 ? Stil.Sari : Stil.Kirmizi)}", () => { if (!M.UcaksavarSok(hedef)) Hata(); else Tik(); }, () => { if (!M.UcaksavarKur(hedef)) Hata(Plan ? "Hava puanı yok ya da sınır dolu" : "Uçaksavar planlamada kurulur"); else Tik(); }, "1 hava puanı. Bu yeri bombardımandan korur; yeşil nokta tam koruma demektir.");

        /// <summary>Resim, ad, artı-eksi ve değer çubuklarından oluşan birlik kartı; sağına düğme konur.</summary>
        VisualElement Birlik(Texture resim, string ad, string arti, string eksi, float sav, float taar, float zirh, bool soluk, int sinif = -1)
        {
            var u = new VisualElement(); u.pickingMode = PickingMode.Ignore; u.style.flexDirection = FlexDirection.Row; u.AddToClassList("kagit"); Stil.Yuzey(u, "kart", 26, 0.75f); Stil.Bosluk(u, 13f, 11f); u.style.marginBottom = -3f; u.style.marginLeft = u.style.marginRight = -6f; panelIc.Add(u);
            var r = Foto(u, resim, 84f, 88f); r.style.rotate = new Rotate(-1.5f); if (sinif >= 0) Rozet(r, sinif, 30f); r.style.opacity = soluk ? 0.55f : 1f;
            var o2 = new VisualElement(); o2.pickingMode = PickingMode.Ignore; o2.style.flexGrow = 1f; o2.style.flexBasis = 0f; o2.style.marginLeft = 9f; u.Add(o2); var l = Stil.Yaz(o2, ad, 16f, true); l.enableRichText = true; Artilar(o2, arti, eksi, 13f); Degerler(o2, sav, taar, zirh);
            var g = new VisualElement(); g.pickingMode = PickingMode.Ignore; g.style.justifyContent = Justify.Center; g.style.flexShrink = 0f; g.style.width = 76f; g.style.marginLeft = 5f; u.Add(g); return g;
        }
        VisualElement AskerKarti(int s, string ek, bool soluk) { var b = Askerler.Bilgi(M.Ayar.Millet, (Sinif)s); return Birlik(o.Dost.askerler[s].portre, b.Ad + ek, b.Arti, b.Eksi, b.Savunma, b.Taarruz, b.Zirh, soluk, s); }
        VisualElement TankKarti(int t, string ek, bool soluk) { var b = Tanklar.Bilgi(M.Ayar.Millet, (TankTuru)t); return Birlik(TankResmi(t == 0 ? o.Dost.tank : o.Dost.agirTank), b.Ad + ek, b.Arti, b.Eksi, b.Savunma, b.Taarruz, Tanklar.ZirhaEk, soluk); }

        // Tankların ve uçakların resmi modelin kendisinden bir kez çekilir.
        readonly Dictionary<GameObject, RenderTexture> resimler = new Dictionary<GameObject, RenderTexture>();
        RenderTexture TankResmi(GameObject p)
        {
            if (p == null) return null; if (resimler.TryGetValue(p, out var rt)) return rt; rt = resimler[p] = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            Vector3 yer = new Vector3(0f, 900f, 0f); var g = Instantiate(p, yer, Quaternion.Euler(0f, 325f, 0f)); foreach (var l in g.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0);
            var s = new Bounds(yer, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) s.Encapsulate(r.bounds); foreach (var x in g.GetComponentsInChildren<Transform>()) x.gameObject.layer = 31;
            var k = new GameObject("Resim").AddComponent<Camera>(); k.enabled = false; k.cullingMask = 1 << 31; k.clearFlags = CameraClearFlags.SolidColor; k.backgroundColor = new Color(0f, 0f, 0f, 0f); k.fieldOfView = 24f; k.nearClipPlane = 0.5f; k.farClipPlane = 80f; float u = s.extents.magnitude * (s.extents.y < s.extents.x * 0.45f ? 2.5f : 2.9f);
            k.transform.position = s.center + new Vector3(0f, s.extents.y < s.extents.x * 0.45f ? 0.55f : 0.30f, -1f).normalized * u; k.transform.LookAt(s.center); k.targetTexture = rt; k.Render(); k.targetTexture = null; g.SetActive(false); Destroy(g); Destroy(k.gameObject); return rt;
        }
        void OnDestroy() { Pencere.Kapat(); foreach (var r in resimler.Values) if (r != null) r.Release(); }

        // ---------------- Cephe ----------------

        void Tasi(int kaynak, Sinif s, int tank = -1)
        {
            if (kaynak >= 0 && M.Bolgeler[kaynak].Itiyor) { Hata("Taarruzdaki birlik ayrılamaz"); return; }
            S.Tasinan = new TasimaEmri { Kaynak = kaynak, Sinif = s, Tank = tank }; panelNo = -1; Tik();
        }

        string Durum(Bolge b)
        {
            bool cik = M.Ayar.Cikarma; float g = BizimGuc(b), d = DusmanGucu(b); if (M.Durum != MacDurumu.Savas) return cik ? "Hücum sınıfı ve tanklar çıkarmada en güçlüsüdür." : "Tanksavar ve tank zırhlı kolu, makineli piyadeyi durdurur.";
            if (b.Itiyor) return b.Itme == ItmeAsamasi.KarsiKiyi ? "Karşı kıyıya geçiliyor. Gücün düşmanın altına inerse taarruz sürer ama birlikler birer birer erir." : "Düşman deposuna ilerleniyor!";
            if (M.Hava == HavaDurumu.Sis && !cik) return "Sis var, düşmanın gücü görünmüyor."; if (!cik && M.Evre == SaldiriEvresi.Ara) return "Düşman yeni saldırıya hazırlanıyor. Üret, taşı, güçlendir.";
            if (cik && b.InisSaat > 0f && b.Kuvvet > 0) return "Birlikler gemilerden iniyor ve mevzisine yürüyor."; if ((cik ? b.DusmanSiperHasari : b.SiperHasari) > 0.35f) return cik ? "Düşmanın siperi yıkıldı. Şimdi saldırmanın tam zamanı." : "Siperlerin yıkıldı, onarılana kadar daha az korur.";
            if (b.DusmanKuvvet <= 0) return "Burada düşman yok. Birlikleri başka cepheye taşıyabilirsin."; if (cik && b.Kuvvet == 0) return "Burada birliğin yok.";
            if (g >= d) return cik ? "Güçlüsün: savunma eriyor." : "Tutuyorsun: düşman eriyor."; if (b.Carpan < 1f) return "Cephane az geliyor! Trenden bu cepheye vagon ayır ya da ikmal kamyonu ver.";
            return b.DusmanTank > 0 && b.Askerler[3] + b.TankSayisi == 0 ? $"Düşmanda {b.DusmanTank} tank var: tanksavar ya da tank gönder." : "Zayıfsın: başka cepheden birlik taşı ya da tank gönder.";
        }

        void BolgePaneli(int i)
        {
            var b = M.Bolgeler[i]; bool cik = M.Ayar.Cikarma, savas = M.Durum == MacDurumu.Savas;
            // Güç terazisi
            var t = Stil.Sira(panelIc, Justify.SpaceBetween); var bz = Stil.Bas(t, "", 20f, Stil.Yesil); var ds = Stil.Bas(t, "", 20f, Acikk); Canli(bz, () => $"Sen {BizimGuc(M.Bolgeler[i]):0.0}");
            Canli(ds, () => { var q = M.Bolgeler[i]; if (!savas) return M.Istihbarat.Olasilik.Length == M.Bolgeler.Length && (M.Durum == MacDurumu.Planlama || cik) ? $"{(cik ? "Savunma" : "Saldırı")} olasılığı %{M.Istihbarat.Olasilik[i]:0}" : $"Düşman {DusmanGucu(q):0.0}"; return DusmanGizli ? "Düşman ?" : $"Düşman {DusmanGucu(q):0.0}{(q.DusmanTank > 0 ? $" · {q.DusmanTank} tank" : "")}"; });
            if (savas) { Stil.Cubuk(panelIc, 10f, out var dolgu); dolgu.parent.style.backgroundColor = new Color(0.60f, 0.16f, 0.12f); dolgu.style.backgroundColor = new Color(0.24f, 0.44f, 0.20f); guncel.Add(() => { var q = M.Bolgeler[i]; float g = BizimGuc(q), d = DusmanGizli ? 0f : DusmanGucu(q); dolgu.style.width = Length.Percent(g + d < 0.01f ? 50f : 100f * g / (g + d)); }); Canli(Not(""), () => $"{(cik ? "Savunma hattı" : "Hattın sağlamlığı")} %{M.Bolgeler[i].Dayaniklilik:0}"); }
            Canli(Not("", Stil.Yazi), () => Durum(M.Bolgeler[i]));
            Canli(Not(""), () => { var q = M.Bolgeler[i]; float ge = q.GerekenYuk(M.Ayar); return ge <= 0f ? "" : Plan ? $"Bu birlikler saatte {ge:0.0} yük cephane ister" : $"Cephane {q.GelenYuk:0.0}/{ge:0.0} yük" + (q.Carpan >= 1f ? RK(" · tam", Stil.Yesil) : RK($" · güç %{q.Carpan * 100f:0}'e düştü", Acikk)); });

            Baslik($"ASKERLER  {b.Birlik}/{M.Ayar.BolgeBirlikSiniri}" + (Plan ? $"   ·   puanın {M.AskerPuani + M.YerlesecekBirlik}" : ""));
            for (int q = 0; q < 4; q++)
            {
                var s = (Sinif)q; int n = b.Askerler[q]; if (!Plan && n == 0) continue; var g = AskerKarti(q, "  " + RK("×" + n, n > 0 ? Stil.Sari : Stil.Soluk), n == 0);
                if (Plan) { var a = Stil.Sira(g); a.style.justifyContent = Justify.Center; Stil.Dugme(a, "−", () => { if (!M.BirlikCikar(i, s)) Hata(); else Tik(); }, 18f).style.width = 30f; Stil.Dugme(a, "+", () => { if (!M.BirlikEkle(i, s)) Hata(b.Birlik >= M.Ayar.BolgeBirlikSiniri ? "Bu cephe dolu" : s != Sinif.Tufekli && M.SinifSayisi(s) >= M.UzmanSiniri ? $"Bu sınıftan en çok {M.UzmanSiniri} birlik; kışla kurarsan 2 artar" : "Asker puanı kalmadı"); else Tik(); }, 18f).style.width = 30f; }
                if (n > 0) Stil.Dugme(g, "Taşı", () => Tasi(i, s), 14f, Stil.Mavi, Plan ? "Başka cepheye geçir" : "Kamyonla istediğin cepheye yolla");
            }
            if (!Plan && b.Birlik == 0) Not("Burada piyade yok.");

            Baslik($"TANKLAR  {b.TankSayisi}/{M.Ayar.BolgeTankSiniri}");
            for (int q = 0; q < 2; q++)
            {
                var tt = (TankTuru)q; int n = b.Tanklar[q], y = M.YedekTank[q]; if (n == 0 && !(Plan && y > 0)) continue; var g = TankKarti(q, "  " + RK("×" + n, n > 0 ? Stil.Sari : Stil.Soluk) + (Plan ? $" (yedekte {y})" : ""), n == 0);
                if (Plan) { var a = Stil.Sira(g); a.style.justifyContent = Justify.Center; Stil.Dugme(a, "−", () => { if (!M.TankCikar(i, tt)) Hata(); else Tik(); }, 18f).style.width = 30f; Stil.Dugme(a, "+", () => { if (!M.TankEkle(i, tt)) Hata(y == 0 ? "Yedekte tank yok" : "Bu cephede tank yeri dolu"); else Tik(); }, 18f).style.width = 30f; }
                if (n > 0) Stil.Dugme(g, "Taşı", () => Tasi(i, Sinif.Tufekli, q2(tt)), 14f, Stil.Mavi, "Tank kendi yürür, kamyon istemez");
            }
            if (b.TankSayisi == 0 && !(Plan && M.YedekTank.Sum() > 0)) Not(M.Bul(YapiTuru.TankFabrikasi) == null ? "Tank yok. Tank fabrikası kurup üretebilirsin." : "Tank yok. Tank fabrikasından gönderebilirsin.");

            if (savas && M.Yedek.Sum() + M.YedekTank.Sum() > 0)
            {
                Baslik("YEDEKTEN BURAYA GÖNDER"); var s = Stil.Sira(panelIc); s.style.flexWrap = Wrap.Wrap;
                for (int q = 0; q < 4; q++) if (M.Yedek[q] > 0) { var z = (Sinif)q; Stil.Dugme(s, $"{Askerler.Bilgi(M.Ayar.Millet, z).Ad} ({M.Yedek[q]})", () => { if (!M.Tasi(-1, i, z)) Hata(M.TasimaEngeli(-1, i, false)); else { o.Ses?.Cal("kamyon", 0.6f); Tik(); } }, 14f, Stil.Mavi); }
                for (int q = 0; q < 2; q++) if (M.YedekTank[q] > 0) { var z = (TankTuru)q; Stil.Dugme(s, $"{Tanklar.Bilgi(M.Ayar.Millet, z).Ad} ({M.YedekTank[q]})", () => { if (!M.TankTasi(-1, i, z)) Hata(M.TasimaEngeli(-1, i, true)); else { o.Ses?.Cal("tank", 0.6f); Tik(); } }, 14f, Stil.Mavi); }
            }

            Baslik("DESTEK");
            if (Plan || b.Siper > 0) Ayarla(panelIc, () => $"{(cik ? "Topçu desteği" : "Siper")} {M.Bolgeler[i].Siper}/{M.Ayar.BolgeSiperSiniri}", () => { if (!M.SiperCikar(i)) Hata(); else Tik(); }, () => { if (!M.SiperEkle(i)) Hata(Plan ? "Asker puanı yok ya da sınır dolu" : "Siper planlamada kazılır"); else Tik(); }, "1 asker puanı, savunmaya +1 güç");
            TopSatiri(Hedef.Cephe + i);
            Ayarla(panelIc, () => $"{(cik ? "Yük mavnası" : "İkmal kamyonu")} {M.Bolgeler[i].Kamyon}  ({M.KamyonSayisi}/{M.Ayar.KamyonSiniri})", () => { if (Plan ? !M.KamyonCikar(i) : !KamyonAl(i)) Hata("Kamyon gidecek başka cephe yok"); else Tik(); }, () => { if (!M.KamyonEkle(i) && !KamyonGetir(i)) Hata("İkmal puanı yok ve başka cephede kamyon kalmadı"); else Tik(); }, "Tren gelmese de bu cepheye cephane taşır. 1 ikmal puanı; savaşta öteki cephelerden kaydırılabilir.");
            Canli(Not(""), () => { int y = M.YoldakiBirlik(i); return y > 0 ? $"{y} birlik yolda" : ""; });
            if (!savas) return;
            if (M.Bul(YapiTuru.UcakFabrikasi) != null || M.Bombacilar.Count > 0) { var bd = Stil.Dugme(panelIc, "", () => { if (!M.BombaAt(i)) Hata("Hazır bombardıman uçağı, düşman ya da uygun hava yok"); else { o.Ses?.Cal("ucak", 0.6f); Tik(); } }, 17f, null, "Bir tankla bir birliği, tank yoksa iki birliği yok eder; düşman kısa süre zayıf savaşır", "bomba"); bd.style.height = 44f; guncel.Add(() => { bd.text = $"BOMBALA  ({M.HazirBombaci} uçak hazır)"; bd.SetEnabled(M.HazirBombaci > 0); }); }
            // Siper ve hızlı çekilme
            Baslik("SİPER VE ÇEKİLME"); var mv = Stil.Dugme(panelIc, "", () => { string e = M.MevziEngeli(i); if (e != null || !M.MevziDegistir(i)) Hata(e); else { o.Ses?.Cal("duduk", 0.5f); Tik(); } }, 16f, Stil.Mavi, cik ? "Siperde birlikler ilerlemez ama çok daha yavaş erir. Yeniden ilerlemek için bir daha bas." : "Geri siperde hat yarı hızda erir ama düşmana kayıp verdirmezsin. Geçiş sırasında güç düşer.", "siper"); mv.style.height = 44f;
            guncel.Add(() => { var q = M.Bolgeler[i]; mv.text = q.MevziSaat > 0f ? "Birlikler yer değiştiriyor…" : cik ? q.Mevzi == Mevzi.On ? "SİPERE GİR" : "SİPERDEN ÇIK, İLERLE" : q.Mevzi == Mevzi.On ? "GERİ SİPERE GEÇ" : "ÖN SİPERE DÖN"; mv.SetEnabled(M.MevziEngeli(i) == null); });
            var hc = Stil.Dugme(panelIc, "", () => { string e = M.HizliCekilmeEngeli(i); if (e != null || !M.HizliCekil(i)) Hata(e); else Tik(); }, 16f, Stil.Kirmizi, "Bütün birlikler sis perdesi altında koşarak yedeğe çekilir; kamyon beklemez. Sonra istediğin cepheye gönderebilirsin.", "kos"); hc.style.height = 44f;
            guncel.Add(() => { hc.text = "HIZLI ÇEKİL" + (M.CekilmeKaybi(i) > 0 ? "  (artçı 1 birlik kaybedilir)" : ""); hc.SetEnabled(M.HizliCekilmeEngeli(i) == null); });
            if (cik || M.IkinciHat) return;
            var it = Stil.Dugme(panelIc, "KARŞI TAARRUZ", () => { if (M.ItmeyeBasla(i)) o.Ses?.Cal("basla"); else Hata("Taarruz gücün düşmanı geçmeli"); }, 18f, Stil.Kirmizi, "Düşman deposunu alırsan maçı hemen kazanırsın. Taarruz değeri sayılır: hücum sınıfı ve tanklar gerekir.", "taarruz"); it.style.height = 50f;
            Canli(Not(""), () => { var q = M.Bolgeler[i]; it.SetEnabled(M.ItebilirMi(i)); return q.Itiyor || q.DusmanKuvvet <= 0 || DusmanGizli ? "" : $"Taarruz gücün {q.AskerGucu(true) * q.Carpan:0.0}, gereken {M.EtkinDusman(q):0.0} üstü"; });
        }
        static int q2(TankTuru t) => (int)t;

        bool KamyonAl(int i) { int en = -1; for (int d = 0; d < M.Bolgeler.Length; d++) if (d != i && (en < 0 || M.Bolgeler[d].Kuvvet - M.Bolgeler[d].Kamyon > M.Bolgeler[en].Kuvvet - M.Bolgeler[en].Kamyon)) en = d; return en >= 0 && M.KamyonTasi(i, en); }
        bool KamyonGetir(int i) { int en = -1; for (int d = 0; d < M.Bolgeler.Length; d++) if (d != i && M.Bolgeler[d].Kamyon > 0 && (en < 0 || M.Bolgeler[d].Kuvvet < M.Bolgeler[en].Kuvvet)) en = d; return en >= 0 && M.KamyonTasi(en, i); }

        /// <summary>Taşınacak birlik seçildi: hedef cephe listeden ya da haritadan seçilir.</summary>
        void TasimaPaneli()
        {
            var t = S.Tasinan; bool tank = t.Tank >= 0; string ad = tank ? Tanklar.Bilgi(M.Ayar.Millet, (TankTuru)t.Tank).Ad : Askerler.Bilgi(M.Ayar.Millet, t.Sinif).Ad; float yol = tank ? Tanklar.Bilgi(M.Ayar.Millet, (TankTuru)t.Tank).Yol : Askerler.Bilgi(M.Ayar.Millet, t.Sinif).Yol;
            panelBaslik.text = ad + " nereye gitsin?"; Not("Haritada bir cepheye tıkla ya da buradan seç.", Stil.Yazi); if (!Plan && !tank) Canli(Not(""), () => $"Boş nakliye kamyonu {M.BosKamyon}/{M.Ayar.NakliyeKamyonu}");
            for (int i = 0; i < M.Bolgeler.Length; i++)
            {
                if (i == t.Kaynak) continue; int q = i; var u = Stil.Sira(panelIc, Justify.SpaceBetween); u.AddToClassList("kagit"); Stil.Yuzey(u, "kart", 26, 0.75f); Stil.Bosluk(u, 18f, 12f);
                var l = Stil.Yaz(u, "", 16f, true); l.style.flexShrink = 1f; Canli(l, () => { if (q >= M.Bolgeler.Length) return ""; var b = M.Bolgeler[q]; return b.Ad + "\n<size=14>" + (Plan ? $"{b.Birlik} birlik, {b.TankSayisi} tank" : $"Sen {BizimGuc(b):0.0} · düşman {(DusmanGizli ? "?" : DusmanGucu(b).ToString("0.0"))} · yol {M.TasimaSaati(t.Kaynak, q, yol):0.0} saat") + "</size>"; });
                var d = Stil.Dugme(u, "Gönder", () => { if (S.Gonder(q)) yenile = 0f; }, 16f, Stil.Mavi); guncel.Add(() => d.SetEnabled(q < M.Bolgeler.Length && M.TasimaEngeli(t.Kaynak, q, tank) == null));
            }
            var v = Stil.Dugme(panelIc, "Vazgeç", () => { S.Tasinan = null; panelNo = -1; Tik(); }, 16f); v.style.marginTop = 8f;
        }

        // ---------------- Yapılar ----------------

        void YapiPaneli(YapiTuru t)
        {
            if (t == YapiTuru.Maden)
            {
                Not("Kömür çıkarır. Kömür olmadan fabrika çalışmaz, tren yürümez.", Stil.Yazi);
                Ayarla(panelIc, () => $"Açık vardiya {M.Vardiyalar.Count}/{M.Ayar.VardiyaSiniri}", () => { if (!M.VardiyaKapat()) Hata(); else Tik(); }, () => { if (!M.VardiyaAc()) Hata(M.Vardiyalar.Count >= M.Ayar.VardiyaSiniri ? "Bütün vardiyalar açık" : $"{M.Ayar.VardiyaBedeli} ikmal puanı gerekiyor"); else Tik(); }, $"{M.Ayar.VardiyaBedeli} ikmal puanı. Her vardiya saatte {M.Ayar.VardiyaKomur:0} kömür çıkarır.");
                Canli(Not(""), () => M.MadenKapaliSaat > 0f ? RK($"Bombalandı, {M.MadenKapaliSaat:0.0} saat kapalı", Acikk) : $"Kömür {M.Vardiyalar.Count(v => v.Calisiyor) * M.Ayar.VardiyaKomur:0} / saat  ·  en çok {M.Vardiyalar.Count(v => v.Calisiyor) * M.Ayar.VardiyaKomur * M.Ayar.KomurYuk:0} yük / saat");
                TopSatiri(Hedef.Maden);
            }
            else if (t == YapiTuru.Fabrika) { Not("Kömürü, trenin taşıyacağı yüke çevirir. Vagonlara ne koyarsan fabrika onu üretir.", Stil.Yazi); Vagonlar(); }
            else if (t == YapiTuru.Istasyon)
            {
                Not("Tren yükü burada indirir. Yakın cepheler yükün tamamını alır, uzaktakiler daha azını.", Stil.Yazi);
                for (int i = 0; i < M.Bolgeler.Length; i++) { int q = i; Canli(Not(""), () => q < M.Bolgeler.Length ? $"{M.Bolgeler[q].Ad}: yükün %{M.IstasyonPayi(q) * 100f:0}'i ulaşır" : ""); }
                Vagonlar();
            }
            else UretimPaneli(t);
            if (M.Durum != MacDurumu.Savas) { M.YapiBedeli(t, out float c, out float k); var s = Stil.Dugme(panelIc, "Binayı sök (malzemesi geri döner)", () => { M.YapiSok(t); o.Ses?.Cal("sok"); S.Temizle(); }, 14f); s.style.marginTop = 12f; }
        }

        void TrenPaneli()
        {
            Not("Dört vagonun yükünü ve gideceği yeri sen belirlersin.", Stil.Yazi); Canli(Not(""), () => M.HatTamam ? $"Hat {M.HatUzunlugu:0} m · saatte {M.TrenYuku:0.0} yük taşıyor (en çok {M.TrenKapasitesi:0.0})" : RK($"Hat kopuk, onarım {M.KopukKalanSaat:0.0} saat", Acikk)); Vagonlar();
            Baslik("DEMİRYOLU"); TopSatiri(Hedef.Kopru); OnarimSatiri();
        }

        void OnarimSatiri() { var e = Stil.Dugme(panelIc, "", () => { if (!M.KopruEkibiAl()) Hata("İkmal puanı yok"); else Tik(); }, 15f, null, "Kopan rayı ve köprüyü daha çabuk onarır"); guncel.Add(() => { e.text = M.KopruEkibi ? "Onarım ekibi hazır" : "Onarım ekibi kur (1 ikmal puanı)"; e.SetEnabled(!M.KopruEkibi); }); }

        int VagonSay(VagonYuku y, int h) => M.Vagonlar.Count(v => v.Yuk == y && v.Hedef == h);
        /// <summary>Hedefe bir vagon ekler: önce ortak cephaneden, yoksa en kalabalık hedeften alır.</summary>
        bool VagonEkle(VagonYuku y, int h)
        {
            int en = -1, ec = 0; for (int i = 0; i < M.Vagonlar.Length; i++) { var v = M.Vagonlar[i]; if (v.Yuk == y && v.Hedef == h) continue; int c = v.Yuk == VagonYuku.Cephane && v.Hedef < 0 ? 99 : VagonSay(v.Yuk, v.Hedef); if (c > ec) { ec = c; en = i; } }
            return en >= 0 && M.VagonEmri(en, y, h);
        }
        bool VagonCikar(VagonYuku y, int h) { for (int i = 0; i < M.Vagonlar.Length; i++) if (M.Vagonlar[i].Yuk == y && M.Vagonlar[i].Hedef == h) return M.VagonEmri(i, VagonYuku.Cephane, -1); return false; }

        void VagonSatiri(string ad, VagonYuku y, int h, string ip) 
        {
            var kap = Stil.Sira(panelIc); var kutu = new VisualElement[4]; for (int i = 0; i < 4; i++) { var q = kutu[i] = new VisualElement(); q.pickingMode = PickingMode.Ignore; q.style.width = 17f; q.style.height = 13f; q.style.marginRight = 3f; Stil.Kenar(q, new Color(0.24f, 0.17f, 0.09f, 0.85f), 1.5f); kap.Add(q); }
            var sg = new VisualElement(); sg.pickingMode = PickingMode.Ignore; sg.style.flexGrow = 1f; sg.style.marginLeft = 7f; kap.Add(sg); guncel.Add(() => { int n = VagonSay(y, h); for (int i = 0; i < 4; i++) kutu[i].style.backgroundColor = i < n ? new Color(0.50f, 0.22f, 0.06f) : Color.clear; });
            Ayarla(sg, () => VagonSay(y, h) > 0 ? "<b>" + ad + "</b>" : ad, () => { if (y == VagonYuku.Cephane && h < 0 || !VagonCikar(y, h)) Hata(y == VagonYuku.Cephane && h < 0 ? "Vagonu buradan almak için başka hedefin + tuşuna bas" : null); else { o.Ses?.Cal("vagon", 0.5f); Tik(); } }, () => { if (!VagonEkle(y, h)) Hata("Bütün vagonlar burada"); else { o.Ses?.Cal("vagon", 0.5f); Tik(); } }, ip);
        }

        void Vagonlar()
        {
            Baslik("TREN NE TAŞISIN, NEREYE?"); Canli(Not(""), () => $"Her vagon saatte {M.VagonPayi:0.0} yük taşır");
            VagonSatiri("Cephane: bütün cephe", VagonYuku.Cephane, -1, "Yükü ihtiyaca göre bütün cephelere dağıtır");
            for (int i = 0; i < M.Bolgeler.Length; i++) VagonSatiri("Cephane: " + M.Bolgeler[i].Ad, VagonYuku.Cephane, i, "Önce bu cepheyi doyurur, artanı paylaşılır");
            foreach (var t in new[] { YapiTuru.Kisla, YapiTuru.TankFabrikasi, YapiTuru.UcakFabrikasi }) if (M.Bul(t) != null) VagonSatiri("Parça: " + Mac.YapiAdi(t), VagonYuku.Parca, (int)t, "Üretimi hızlandırır. Bina raya yakınsa yükün tamamını alır.");
            VagonSatiri("Çelik ve kereste", VagonYuku.Malzeme, -1, "İnşaat ve tank için malzeme üretir");
        }

        static string Sure(float saat) => saat > 99f ? "—" : $"{saat:0.0} saat";

        void UretimPaneli(YapiTuru t)
        {
            var h = M.Hane(t); Canli(Not("", Stil.Yazi), () => $"Üretim hızı {M.UretimHizi(t):0.0} yük / saat" + (M.RayaYakin(t) ? RK(" · raya yakın", Stil.Yesil) : RK(" · raya uzak, vagonun %60'ı ulaşır", Acikk)));
            VagonSatiri("Trenden parça vagonu", VagonYuku.Parca, (int)t, "Üretimi hızlandırır");
            Baslik("ÜRET");
            int cesit = t == YapiTuru.Kisla ? 4 : 2;
            for (int q = 0; q < cesit; q++)
            {
                int u = q; M.UretimBedeli(t, u, out float yuk, out float celik); VisualElement g;
                if (t == YapiTuru.Kisla) g = AskerKarti(u, "", false); else if (t == YapiTuru.TankFabrikasi) g = TankKarti(u, "", false);
                else g = Birlik(TankResmi(u == 0 ? o.Dost.avci : o.Dost.bombardiman), u == 0 ? "Avcı uçağı" : "Bombardıman uçağı", u == 0 ? "Cephede siperleri tarar, bombardımanı durdurur, düşman deposuna baskın yapar" : "Bir tankı ve bir birliği (tank yoksa iki birliği) yok eder, düşmanı sersemletir", u == 0 ? "Pahalı; sis ve fırtınada kalkamaz" : "En pahalı uçak; sefer arasında 1,5 saat bekler, düşebilir", 0f, 0f, 0f, false);
                var d = Stil.Dugme(g, "Üret", () => { string e = M.UretimEngeli(t, u); if (e != null || !M.UretimEkle(t, u)) Hata(e); else { o.Ses?.Cal("siparis", 0.6f); Tik(); } }, 15f, Stil.Kirmizi); var l = Stil.Yaz(g, "", 12f, false, Stil.Soluk); l.style.unityTextAlign = TextAnchor.UpperCenter; Canli(l, () => $"{Sure(yuk / Mathf.Max(0.01f, M.UretimHizi(t)))}{(celik > 0f ? $"\n{celik:0} çelik" : "")}"); guncel.Add(() => d.SetEnabled(M.UretimEngeli(t, u) == null));
            }
            Baslik(Plan ? "SIRA  (üretim savaşla başlar)" : "SIRA"); if (h.Sira.Count == 0) Not("Sırada iş yok.");
            for (int i = 0; i < h.Sira.Count; i++)
            {
                int q = i; var s = Stil.Sira(panelIc, Justify.SpaceBetween); string ad = t == YapiTuru.Kisla ? Askerler.Bilgi(M.Ayar.Millet, (Sinif)h.Sira[i].Tur).Ad : t == YapiTuru.TankFabrikasi ? Tanklar.Bilgi(M.Ayar.Millet, (TankTuru)h.Sira[i].Tur).Ad : h.Sira[i].Tur == 0 ? "Avcı uçağı" : "Bombardıman uçağı"; Stil.Yaz(s, $"{i + 1}. {ad}", 16f); Stil.Dugme(s, "İptal", () => { M.UretimIptal(t, q); Tik(); }, 13f);
                if (i == 0) { Stil.Cubuk(panelIc, 11f, out var dolgu); dolgu.style.backgroundColor = new Color(0.68f, 0.44f, 0.10f); guncel.Add(() => dolgu.style.width = Length.Percent(h.Sira.Count > 0 ? h.Sira[0].Oran * 100f : 0f)); }
            }
            if (t == YapiTuru.UcakFabrikasi) { Baslik("UÇAKLAR"); Not($"{M.Filolar.Sum(f => f.Ucak)} avcı, {M.Bombacilar.Count} bombardıman uçağı. Avcıları yönetmek için havaalanına, bombalamak için bir cepheye tıkla."); return; }
            Baslik("ÇIKAN BİRLİK NEREYE GİTSİN?"); var y = Stil.Sira(panelIc); y.style.flexWrap = Wrap.Wrap; Stil.Dugme(y, "Yedekte beklesin", () => { h.Toplanma = -1; Tik(); }, 14f, h.Toplanma < 0 ? Stil.Kirmizi : (Color?)null);
            for (int i = 0; i < M.Bolgeler.Length; i++) { int q = i; Stil.Dugme(y, M.Bolgeler[i].Ad, () => { h.Toplanma = q; Tik(); }, 14f, h.Toplanma == q ? Stil.Kirmizi : (Color?)null); }
            Yedekler(t == YapiTuru.Kisla, t == YapiTuru.TankFabrikasi);
        }

        void Yedekler(bool asker, bool tank)
        {
            if ((asker ? M.Yedek.Sum() : 0) + (tank ? M.YedekTank.Sum() : 0) == 0) return; Baslik("YEDEKTE BEKLEYEN");
            void Satir(string ad, Action a) { var s = Stil.Sira(panelIc, Justify.SpaceBetween); Stil.Yaz(s, ad, 16f); Stil.Dugme(s, "Cepheye gönder", a, 14f, Stil.Mavi); }
            if (asker) for (int q = 0; q < 4; q++) if (M.Yedek[q] > 0) { var z = (Sinif)q; Satir($"{Askerler.Bilgi(M.Ayar.Millet, z).Ad} ×{M.Yedek[q]}", () => Tasi(-1, z)); }
            if (tank) for (int q = 0; q < 2; q++) if (M.YedekTank[q] > 0) { int z = q; Satir($"{Tanklar.Bilgi(M.Ayar.Millet, (TankTuru)q).Ad} ×{M.YedekTank[q]}", () => Tasi(-1, Sinif.Tufekli, z)); }
        }

        // ---------------- Depo ve havaalanı ----------------

        void DepoPaneli()
        {
            Not("Cephane ve nakliye kamyonları burada durur. Vurulursa yük bir saat durur.", Stil.Yazi); TopSatiri(Hedef.Depo); Canli(Not(""), () => $"Boş nakliye kamyonu {M.BosKamyon}/{M.Ayar.NakliyeKamyonu}"); OnarimSatiri(); Yedekler(true, true);
            Baslik("CEPHENİN CEPHANESİ"); for (int i = 0; i < M.Bolgeler.Length; i++) { int q = i; Canli(Not(""), () => { if (q >= M.Bolgeler.Length) return ""; var b = M.Bolgeler[q]; float g = b.GerekenYuk(M.Ayar); return $"{b.Ad}: " + (g <= 0f ? "birlik yok" : RK($"{b.GelenYuk:0.0}/{g:0.0} yük", b.Carpan >= 1f ? Stil.Yesil : Acikk)); }); }
        }

        void MeydanPaneli()
        {
            Not("Avcı filoları bir hedefi bombardımandan korur ya da düşman deposuna baskın yapar. Bir cepheye verirsen alçaktan siperleri de tarar.", Stil.Yazi);
            if (M.Durum == MacDurumu.Planlama) Stil.Dugme(panelIc, $"Filo al ({M.Ayar.FiloBedeli} hava puanı)", () => { if (!M.FiloAl()) Hata("Hava puanı yetmiyor"); else Tik(); }, 16f);
            if (M.Filolar.Count == 0) Not("Filon yok. Savaşta uçak fabrikası yeni avcı üretir."); if (seciliFilo >= M.Filolar.Count) seciliFilo = 0;
            for (int i = 0; i < M.Filolar.Count; i++)
            {
                var f = M.Filolar[i]; int q = i; var u = new VisualElement(); u.AddToClassList("kagit"); Stil.Yuzey(u, "kart", 26, 0.75f); Stil.Bosluk(u, 17f, 13f); panelIc.Add(u);
                Canli(Stil.Yaz(u, "", 16f, true), () => $"{q + 1}. filo · {f.Ucak} uçak · " + (f.Gorev == FiloGorevi.Yerde ? "yerde" : f.Gorev == FiloGorevi.Devriye ? "koruyor: " + Hedef.Ad(M, f.Hedef) : f.Gorev == FiloGorevi.Baskin ? "baskında" : $"bakımda {f.KalanSaat:0.0} saat"));
                Stil.Yaz(u, "Şurayı korusun:", 13f, false, Stil.Soluk).style.marginTop = 4f; var s = Stil.Sira(u); s.style.flexWrap = Wrap.Wrap;
                foreach (int h in new[] { Hedef.Maden, Hedef.Depo, Hedef.Kopru }.Concat(Enumerable.Range(0, M.Bolgeler.Length).Select(z => Hedef.Cephe + z))) { int hd = h; Stil.Dugme(s, h == Hedef.Maden ? "Maden" : Hedef.Ad(M, h), () => { if (!M.Devriye(q, hd)) Hata("Filo şu an görevlendirilemez"); else Tik(); }, 13f, f.Gorev == FiloGorevi.Devriye && f.Hedef == h ? Stil.Mavi : (Color?)null); }
                var a = Stil.Sira(u); a.style.flexWrap = Wrap.Wrap; a.style.marginTop = 4f;
                if (M.Durum == MacDurumu.Planlama) { Stil.Dugme(a, "Keşif uçuşu", () => { if (!M.Kesif(q)) Hata("Keşif bir kez yapılır"); else { Tik(); yanIz = ""; } }, 14f, null, "Bir ek ve doğru rapor; filo ilk 2 saat bakımda kalır"); Stil.Dugme(a, "Filoyu bırak", () => { if (!M.FiloBirak(q)) Hata(); else Tik(); }, 14f); }
                else { var bk = Stil.Dugme(a, "Düşman deposunu bombala", () => { if (!M.Baskin(q)) Hata(); else Tik(); }, 14f, Stil.Kirmizi, $"En az {M.Ayar.BaskinUcak} uçak; {M.Ayar.BaskinKayip} uçak kaybedilir, düşmanın ana kolu zayıflar"); guncel.Add(() => bk.SetEnabled(q < M.Filolar.Count && M.BaskinYapabilirMi(q))); if (f.Gorev == FiloGorevi.Devriye) Stil.Dugme(a, "İndir", () => { M.Indir(q); Tik(); }, 14f, null, "Yerdeki filo yakıt harcamaz"); }
                Stil.Dugme(a, f.Temkinli ? "Temkinli" : "Saldırgan", () => { f.Temkinli = !f.Temkinli; Tik(); }, 14f, null, "Saldırgan tam korur ama uçak kaybeder; temkinli kayıp vermez, en çok 1 koruma sağlar");
            }
            if (M.KesifYapildi) Canli(Not(""), () => $"Düşmanın uçağı: {M.DusmanUcak}");
        }
    }
}
