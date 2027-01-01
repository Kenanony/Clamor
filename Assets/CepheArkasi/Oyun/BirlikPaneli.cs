using System;
using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Sağ üstteki birlik simgeleri: üstte piyade, altında tank, en altta uçak. Tek tık yerini seçer, çift tık kamerayı o birliğe götürür.</summary>
    public sealed partial class OyunArayuzu
    {
        sealed class Simgecik { public string Kod, No, Ipucu; public Texture Resim; public string Glif; public int Cephe; public Action Sec; public Func<Vector3?> Yer; public float Uzaklik; public VisualElement E; }
        VisualElement birlikKutu; readonly VisualElement[] birlikSatir = new VisualElement[3]; readonly Label[] birlikSayi = new Label[3]; readonly List<Simgecik> birlikler = new List<Simgecik>(); string birlikIz = ""; string sonTik = ""; float sonTikAni = -9f; string izlenenKod = "";
        static readonly string[] Glif = { "s_tufek", "s_mg", "s_hucum", "s_at" };
        /// <summary>Denemede tıklanacak simge.</summary>
        public VisualElement BirlikSimgesi(int satir, int k) => birlikSatir[satir].childCount > k ? birlikSatir[satir][k] : null;

        void BirlikKur()
        {
            birlikKutu = Stil.Kutu(kok, 2f); var s = birlikKutu.style; s.position = Position.Absolute; s.right = 8f; s.top = 76f; s.width = 492f; Stil.Bosluk(birlikKutu, 12f, 9f);
            foreach (var (i, simge, ip) in new[] { (0, "asker", "Piyade birliklerin. Simgeye çift tıkla, kamera yanına gitsin."), (1, "tankfab", "Tankların. Simgeye çift tıkla, kamera yanına gitsin."), (2, "hava", "Uçakların. Havadaki uçağa çift tıklarsan kamera onu izler.") })
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.FlexStart; r.style.minHeight = 40f; if (i > 0) { r.style.borderTopWidth = 1f; r.style.borderTopColor = new Color(0f, 0f, 0f, 0.45f); r.style.paddingTop = 3f; } birlikKutu.Add(r);
                var b = new VisualElement(); b.style.width = 58f; b.style.height = 36f; b.style.flexShrink = 0f; b.style.flexDirection = FlexDirection.Row; b.style.alignItems = Align.Center; r.Add(b); Stil.IpucuBagla(b, ip); Stil.Simge(b, simge, 26f, Stil.Soluk).style.marginRight = 5f; birlikSayi[i] = Stil.Bas(b, "0", 20f, Stil.Sari);
                var l = birlikSatir[i] = new VisualElement { pickingMode = PickingMode.Ignore }; l.style.flexDirection = FlexDirection.Row; l.style.flexWrap = Wrap.Wrap; l.style.flexGrow = 1f; l.style.flexShrink = 1f; l.style.flexBasis = 0f; r.Add(l);
            }
            birlikKutu.RegisterCallback<GeometryChangedEvent>(_ => PaneliYerlestir());
        }

        /// <summary>Seçim paneli birlik simgelerinin hemen altında durur.</summary>
        void PaneliYerlestir()
        {
            float h = birlikKutu.resolvedStyle.height; if (float.IsNaN(h) || birlikKutu.resolvedStyle.display == DisplayStyle.None) h = 0f; float ust = 76f + (h > 0f ? h + 2f : 0f);
            panel.style.top = ust; panel.style.maxHeight = (InsaAcik ? 836f : 982f) - ust;
        }

        List<Simgecik> BirlikTopla(int satir)
        {
            var l = new List<Simgecik>(); var mil = M.Ayar.Millet; bool tank = satir == 1;
            if (satir < 2)
            {
                string Ad(int t) => tank ? Tanklar.Bilgi(mil, (TankTuru)t).Ad : Askerler.Bilgi(mil, (Sinif)t).Ad;
                void E(string kod, int t, string no, int cephe, string yer, Action sec, Func<Vector3?> y) => l.Add(new Simgecik { Kod = kod, No = no, Cephe = cephe, Glif = tank ? null : Glif[t], Resim = tank ? TankResmi(t == 0 ? o.Dost.tank : o.Dost.agirTank) : null, Ipucu = $"{Ad(t)} · {yer}. Çift tıkla: yanına git.", Sec = sec, Yer = y, Uzaklik = 92f });
                for (int i = 0; i < M.Bolgeler.Length; i++)
                {
                    int c = i, k = 0; var b = M.Bolgeler[i]; var d = tank ? b.Tanklar : b.Askerler; for (int t = 0; t < d.Length; t++) for (int n = 0; n < d[t]; n++) { int kk = k++; E($"{satir}c{i}_{kk}", t, (i + 1).ToString(), i, b.Ad, () => S.Sec(SecimTuru.Bolge, c), () => c < M.Bolgeler.Length && kk < (tank ? M.Bolgeler[c].TankSayisi : M.Bolgeler[c].Birlik) ? birlikG.BirlikYeri(c, kk, tank) : (Vector3?)null); }
                }
                int q = 0; foreach (var n in M.Nakiller) { q++; if (n.Tank >= 0 != tank) continue; var nk = n; int h = n.Hedef; E($"{satir}n{q}", tank ? n.Tank : (int)n.Sinif, "»", -2, "yolda, hedef " + (h >= 0 && h < M.Bolgeler.Length ? M.Bolgeler[h].Ad : "üs"), () => { if (h >= 0 && h < M.Bolgeler.Length) S.Sec(SecimTuru.Bolge, h); }, () => M.Nakiller.Contains(nk) ? tasitG.Yeri(nk) ?? (h >= 0 && h < M.Bolgeler.Length ? birlikG.BirlikYeri(h, 0, tank) : (Vector3?)null) : null); }
                int z = 0; var yd = tank ? M.YedekTank : M.Yedek; for (int t = 0; t < yd.Length; t++) for (int n = 0; n < yd[t]; n++) { int kk = z++; E($"{satir}y{kk}", t, "Y", -1, "yedekte bekliyor", () => { var bt = tank ? YapiTuru.TankFabrikasi : YapiTuru.Kisla; if (M.Bul(bt) != null) S.Sec(SecimTuru.Yapi, (int)bt); else S.Sec(SecimTuru.Depo); }, () => birlikG.YedekYeri(kk, tank)); }
                return l;
            }
            for (int i = 0; i < M.Filolar.Count; i++) for (int k = 0; k < M.Filolar[i].Ucak; k++)
            {
                var f = M.Filolar[i]; int fi = i, kk = k; bool hv = ucakG.Havada(f, k); l.Add(new Simgecik { Kod = $"2f{i}_{k}", No = hv ? "▲" : (i + 1).ToString(), Cephe = hv ? -2 : -1, Resim = TankResmi(o.Dost.avci), Ipucu = $"Avcı uçağı · {i + 1}. filo, {(hv ? "havada" : "yerde")}. Çift tıkla: {(hv ? "izle" : "yanına git")}.", Sec = () => { seciliFilo = fi; S.Sec(SecimTuru.Meydan); }, Yer = () => ucakG.Yeri(f, kk), Uzaklik = 120f });
            }
            for (int i = 0; i < M.Bombacilar.Count; i++) { var b = M.Bombacilar[i]; bool hv = ucakG.Havada(b); l.Add(new Simgecik { Kod = $"2b{i}", No = hv ? "▲" : "B", Cephe = hv ? -2 : -1, Resim = TankResmi(o.Dost.bombardiman), Ipucu = $"Bombardıman uçağı · {(hv ? "görevde" : "yerde")}. Çift tıkla: {(hv ? "izle" : "yanına git")}.", Sec = () => S.Sec(SecimTuru.Meydan), Yer = () => ucakG.Yeri(b), Uzaklik = 150f }); }
            return l;
        }

        void BirlikYenile()
        {
            Stil.Goster(birlikKutu, !brifingAcik && sonuc == null); if (brifingAcik) return; var t = new[] { BirlikTopla(0), BirlikTopla(1), BirlikTopla(2) };
            string iz = string.Join(";", t.Select(l => string.Join(",", l.Select(x => x.Kod + x.Glif + x.No + (x.Resim != null ? x.Resim.GetHashCode() : 0))))); if (iz != birlikIz)
            {
                birlikIz = iz; birlikler.Clear();
                for (int i = 0; i < 3; i++)
                {
                    birlikSatir[i].Clear(); birlikSayi[i].text = t[i].Count.ToString(); int n = t[i].Count; float en = i == 0 ? n > 24 ? 27f : 34f : n > 14 ? 38f : 54f, boy = i == 0 && n > 24 ? 29f : 36f;
                    if (n == 0) { var y = Stil.Yaz(birlikSatir[i], new[] { "Cepheye tıklayıp birlik yerleştir.", "Henüz tankın yok.", "Henüz uçağın yok. Havaalanına tıkla." }[i], 14f, false, Stil.Soluk); y.style.marginTop = 9f; }
                    foreach (var x in t[i]) { SimgecikYap(birlikSatir[i], x, en, boy); birlikler.Add(x); }
                }
            }
            if (Kam == null || !Kam.Izliyor) izlenenKod = "";
            foreach (var x in birlikler)
            {
                bool secili = x.Kod == izlenenKod || x.Cephe >= 0 && S.Tur == SecimTuru.Bolge && S.Sira == x.Cephe; Color c = x.Cephe >= 0 && x.Cephe < M.Bolgeler.Length ? CepheRengi(x.Cephe) : x.Cephe == -2 ? new Color(0.45f, 0.80f, 1f) : new Color(0.60f, 0.60f, 0.54f);
                x.E.style.borderBottomColor = c; x.E.style.borderTopColor = x.E.style.borderLeftColor = x.E.style.borderRightColor = x.Kod == izlenenKod ? Color.white : secili ? Stil.Sari : new Color(0f, 0f, 0f, 0.55f);
            }
        }

        void SimgecikYap(VisualElement k, Simgecik x, float en, float boy)
        {
            var b = new Button(() => SimgeTik(x)) { focusable = false, text = "" }; x.E = b; b.AddToClassList("celik"); b.AddToClassList("etiket"); var s = b.style; s.width = en; s.height = boy; s.marginLeft = s.marginTop = 0f; s.marginRight = 3f; s.marginBottom = 3f; Stil.Bosluk(b, 0f, 0f); s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.backgroundImage = StyleKeyword.None; s.backgroundColor = x.Resim != null ? new Color(0.52f, 0.54f, 0.44f) : new Color(0.20f, 0.22f, 0.17f); Stil.Kose(b, 3f); Stil.Kenar(b, new Color(0f, 0f, 0f, 0.55f), 1f); s.borderBottomWidth = 4f; k.Add(b); Stil.IpucuBagla(b, x.Ipucu);
            if (x.Resim != null) { var r = Resim(b, x.Resim, en - 2f, boy - 3f); r.style.scale = new Scale(new Vector3(1.28f, 1.28f, 1f)); } else Stil.Simge(b, x.Glif, en - 5f, Stil.Yazi);
            var l = Stil.Yaz(b, x.No, 10.5f, true, Stil.Yazi); l.style.position = Position.Absolute; l.style.left = 0f; l.style.top = 0f; l.style.backgroundColor = new Color(0.05f, 0.06f, 0.04f, 0.82f); Stil.Bosluk(l, 3f, 0f); l.style.borderBottomRightRadius = 3f;
        }

        void SimgeTik(Simgecik x)
        {
            bool cift = sonTik == x.Kod && Time.unscaledTime - sonTikAni < 0.45f; sonTik = cift ? "" : x.Kod; sonTikAni = Time.unscaledTime;
            if (cift) { izlenenKod = x.Kod; Kam?.Izle(x.Yer, x.Uzaklik, x.Kod[0] == '2' ? 20f : 38f); } else x.Sec(); Tik();
        }
    }
}
