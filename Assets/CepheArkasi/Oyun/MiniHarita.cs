using System.Collections.Generic;
using System.Linq;
using CepheArkasi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CepheArkasi.Oyun
{
    /// <summary>Sol alttaki küçük harita: cepheler, üs, ray, birlikler ve kameranın gördüğü alan. Tıklanan yere kamera gider.</summary>
    public sealed partial class OyunArayuzu
    {
        const float MX0 = -620f, MX1 = 620f, MZ0 = -790f, MZ1 = 450f, MCap = 356f, MEn = MCap * 0.89f, MBoy = MEn * (MZ1 - MZ0) / (MX1 - MX0);
        VisualElement mini, miniKutu; readonly Dictionary<string, VisualElement> miniSimge = new Dictionary<string, VisualElement>(); readonly List<(Vector2 p, int tur)> miniNokta = new List<(Vector2, int)>(); readonly List<Vector3> miniGecici = new List<Vector3>(); readonly Label[] miniNo = new Label[8];
        readonly Plane miniYer = new Plane(Vector3.up, new Vector3(0f, 6f, 0f)); CepheKamerasi miniKam; Birlikler birlikG; Ucaklar ucakG; Tasitlar tasitG;
        CepheKamerasi Kam { get { if (miniKam == null && Camera.main != null) miniKam = Camera.main.GetComponent<CepheKamerasi>(); return miniKam; } }
        public VisualElement Mini => mini;
        public static Vector2 MiniYer(Vector3 p) => new Vector2((p.x - MX0) / (MX1 - MX0) * MEn, (MZ1 - p.z) / (MZ1 - MZ0) * MBoy);

        /// <summary>Yalnız dairenin içi fareyi tutar; köşelerde harita tıklanır.</summary>
        sealed class Daire : VisualElement { public override bool ContainsPoint(Vector2 p) => (p - layout.size / 2f).sqrMagnitude <= layout.width * layout.width / 4f; }
        /// <summary>Kenara taşan işareti dairenin içinde tutar.</summary>
        static Vector2 MiniIc(Vector2 v, float pay) { var c = new Vector2(MEn, MBoy) / 2f; return c + Vector2.ClampMagnitude(v - c, MEn / 2f - pay); }

        void MiniKur()
        {
            birlikG = GetComponent<Birlikler>(); ucakG = GetComponent<Ucaklar>(); tasitG = GetComponent<Tasitlar>();
            miniKutu = new VisualElement { pickingMode = PickingMode.Ignore }; var s = miniKutu.style; s.position = Position.Absolute; s.left = 6f; s.bottom = 8f; s.width = MCap; kok.Add(miniKutu);
            var cap = new Daire(); cap.style.width = cap.style.height = MCap; cap.style.alignItems = Align.Center; cap.style.justifyContent = Justify.Center; miniKutu.Add(cap);
            mini = new Daire(); mini.style.width = MEn; mini.style.height = MBoy; mini.style.overflow = Overflow.Hidden; Stil.Kose(mini, MEn / 2f); mini.style.backgroundImage = Stil.Doku("harita_" + Ayar.Haritalar[o.bolum]); cap.Add(mini);
            var ck = Stil.Resim(cap, "mini_cerceve", MCap, MCap); ck.style.position = Position.Absolute; ck.style.left = ck.style.top = 0f; ck.pickingMode = PickingMode.Ignore;
            var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.position = Position.Absolute; c.style.left = c.style.top = c.style.right = c.style.bottom = 0f; c.generateVisualContent += MiniCiz; mini.Add(c);
            for (int i = 0; i < miniNo.Length; i++) { var l = miniNo[i] = Stil.Yaz(mini, (i + 1).ToString(), 12f, true, new Color(0.08f, 0.07f, 0.04f)); l.style.position = Position.Absolute; l.style.width = 16f; l.style.height = 16f; l.style.unityTextAlign = TextAnchor.MiddleCenter; Stil.Kose(l, 8f); Stil.Kenar(l, new Color(0f, 0f, 0f, 0.75f), 1f); }
            var a = Stil.Sira(miniKutu, Justify.SpaceBetween); a.style.marginTop = 2f;
            foreach (var (m, ip, simge, e) in new (string, string, string, System.Action)[] { ("Üs", "Kamerayı üssün ortasına getirir (B tuşu)", "depo", () => Kam?.Use()), ("Cephe", "Kamerayı cephe hattına getirir", "cephe", () => Kam?.Git(CepheOrtasi(), 820f)), ("Tümü", "Bütün haritayı uzaktan gösterir", "ekran", () => Kam?.TumHarita()) })
            { var d = Stil.Dugme(a, m, () => { e(); Tik(); }, 15f, null, ip, simge); d.style.flexGrow = 1f; d.style.flexBasis = 0f; d.style.height = 34f; }
            mini.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; mini.CapturePointer(e.pointerId); MiniGit(e.localPosition, e.clickCount == 2); e.StopPropagation(); });
            mini.RegisterCallback<PointerMoveEvent>(e => { if (mini.HasPointerCapture(e.pointerId)) MiniGit(e.localPosition, false); });
            mini.RegisterCallback<PointerUpEvent>(e => { if (mini.HasPointerCapture(e.pointerId)) mini.ReleasePointer(e.pointerId); });
            kok.schedule.Execute(() => { if (brifingAcik || Camera.main == null) return; MiniTopla(); c.MarkDirtyRepaint(); }).Every(66);
        }

        Vector3 CepheOrtasi() { Vector3 t = Vector3.zero; for (int i = 0; i < M.Bolgeler.Length; i++) { o.Bolge(i, out var y, out _); t += y; } return t / Mathf.Max(1, M.Bolgeler.Length); }

        void MiniGit(Vector2 q, bool yaklas)
        {
            var p = new Vector3(Mathf.Lerp(MX0, MX1, q.x / MEn), 0f, Mathf.Lerp(MZ1, MZ0, q.y / MBoy)); if (Kam == null) return; if (yaklas) Kam.Git(p, 300f); else Kam.Kaydir(p);
        }

        void MiniIsaret(string k, string simge, Vector3 p, Color c)
        {
            if (!miniSimge.TryGetValue(k, out var e)) { e = miniSimge[k] = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.position = Position.Absolute; s.width = s.height = 19f; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.backgroundColor = new Color(0.09f, 0.10f, 0.07f, 0.88f); Stil.Kose(e, 4f); Stil.Kenar(e, c, 1f); mini.Add(e); Stil.Simge(e, simge, 15f, c); }
            e.userData = Time.frameCount; var v = MiniIc(MiniYer(p), 12f); e.style.left = v.x - 9.5f; e.style.top = v.y - 9.5f; Stil.Goster(e, true);
        }

        void MiniTopla()
        {
            MiniIsaret("depo", "depo", o.Harita.depo.V, Stil.Sari); MiniIsaret("meydan", "meydan", o.Harita.meydan.V + new Vector3(30f, 0f, 3f), Stil.Sari);
            foreach (var y in M.Yapilar) MiniIsaret("y" + y.Tur, MiniSimgesi(y.Tur), new Vector3(y.Yer.X, 0f, y.Yer.Z), Stil.Yazi);
            if (tasitG.TrenVar) MiniIsaret("tren", "tren", tasitG.TrenOrtasi, Stil.Yesil);
            foreach (var e in miniSimge.Values) if ((int)e.userData != Time.frameCount) Stil.Goster(e, false);
            for (int i = 0; i < miniNo.Length; i++)
            {
                bool v = i < M.Bolgeler.Length; Stil.Goster(miniNo[i], v); if (!v) continue; o.Bolge(i, out var y, out var q); var p = MiniIc(MiniYer(y + q * Vector3.back * 26f), 10f); miniNo[i].style.left = p.x - 8f; miniNo[i].style.top = p.y - 8f; miniNo[i].style.backgroundColor = CepheRengi(i);
            }
            miniNokta.Clear(); void N(Vector3? p, int t) { if (p is Vector3 q) miniNokta.Add((MiniYer(q), t)); }
            for (int i = 0; i < M.Bolgeler.Length; i++) { var b = M.Bolgeler[i]; for (int k = 0; k < b.Birlik; k++) N(birlikG.BirlikYeri(i, k, false), 0); for (int k = 0; k < b.TankSayisi; k++) N(birlikG.BirlikYeri(i, k, true), 1); }
            foreach (var n in M.Nakiller) N(tasitG.Yeri(n), n.Tank >= 0 ? 1 : 0);
            foreach (var f in M.Filolar) for (int k = 0; k < f.Ucak; k++) if (ucakG.Havada(f, k)) N(ucakG.Yeri(f, k), 2); foreach (var b in M.Bombacilar) if (ucakG.Havada(b)) N(ucakG.Yeri(b), 2);
            miniGecici.Clear(); if (!DusmanGizli) birlikG.Dusmanlar(miniGecici); foreach (var p in miniGecici) N(p, 3); miniGecici.Clear(); ucakG.Dusmanlar(miniGecici); foreach (var p in miniGecici) N(p, 4);
        }

        static string MiniSimgesi(YapiTuru t) => t == YapiTuru.Maden ? "maden" : t == YapiTuru.Fabrika ? "fabrika" : t == YapiTuru.Istasyon ? "istasyon" : t == YapiTuru.Kisla ? "kisla" : t == YapiTuru.TankFabrikasi ? "tankfab" : "ucakfab";

        /// <summary>Yeşil: tutuyorsun. Kırmızı: zayıfsın. Sarı: savaş yok. Gri: birlik yok.</summary>
        Color CepheRengi(int i)
        {
            var b = M.Bolgeler[i]; if (b.Kuvvet == 0) return new Color(0.62f, 0.62f, 0.56f); if (M.Durum != MacDurumu.Savas || DusmanGizli || b.DusmanKuvvet <= 0) return Stil.Sari;
            return BizimGuc(b) >= DusmanGucu(b) ? new Color(0.50f, 0.82f, 0.38f) : new Color(0.95f, 0.38f, 0.28f);
        }

        void MiniCiz(MeshGenerationContext m)
        {
            var c = m.painter2D; var ck = new Color(0.07f, 0.06f, 0.04f, 0.9f);
            foreach (var r in o.Insaat.RayYollari) { if (r.Count < 2) continue; foreach (var (w, k) in new[] { (3.6f, ck), (1.5f, new Color(0.96f, 0.86f, 0.62f)) }) { c.lineWidth = w; c.strokeColor = k; c.BeginPath(); c.MoveTo(MiniYer(r[0])); for (int i = 4; i < r.Count; i += 4) c.LineTo(MiniYer(r[i])); c.LineTo(MiniYer(r[r.Count - 1])); c.Stroke(); } }
            foreach (var (p, t) in miniNokta)
            {
                c.fillColor = t >= 3 ? new Color(0.95f, 0.22f, 0.16f) : new Color(0.45f, 0.80f, 1f); c.strokeColor = ck; c.lineWidth = 1f; c.BeginPath();
                if (t == 1) { c.MoveTo(p + new Vector2(-3f, -3f)); c.LineTo(p + new Vector2(3f, -3f)); c.LineTo(p + new Vector2(3f, 3f)); c.LineTo(p + new Vector2(-3f, 3f)); c.ClosePath(); }
                else if (t == 2 || t == 4) { float y = t == 2 ? 1f : -1f; c.MoveTo(p + new Vector2(0f, -5.5f * y)); c.LineTo(p + new Vector2(4.5f, 4f * y)); c.LineTo(p + new Vector2(-4.5f, 4f * y)); c.ClosePath(); }
                else c.Arc(p, 2.3f, 0f, 360f);
                c.Fill(); c.Stroke();
            }
            // Kameranın gördüğü alan.
            var g = Camera.main; if (g == null) return; var k4 = new Vector2[4]; var kose = new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(1f, 1f), new Vector3(0f, 1f) };
            for (int i = 0; i < 4; i++) { var r = g.ViewportPointToRay(kose[i]); float u = miniYer.Raycast(r, out float d) ? Mathf.Min(d, 2600f) : 2600f; k4[i] = MiniYer(r.origin + r.direction * u); }
            foreach (var (w, k) in new[] { (4f, new Color(0f, 0f, 0f, 0.45f)), (1.8f, new Color(1f, 0.97f, 0.85f, 0.95f)) }) { c.lineWidth = w; c.strokeColor = k; c.BeginPath(); c.MoveTo(k4[0]); for (int i = 1; i < 4; i++) c.LineTo(k4[i]); c.ClosePath(); c.Stroke(); }
        }
    }
}
