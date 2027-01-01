using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>
    /// Tren: iki ucunda birer lokomotif olan katar, raydan hiç çıkmadan gidip gelir. Ağır kalkar, durağa yaklaşınca fren yapar;
    /// tekerlekler yol kadar döner, biyel kolları krankı izler. Madende kömür, fabrikada yük alır, istasyonda indirir.
    /// </summary>
    public sealed partial class Tasitlar
    {
        // Model ölçüleri (tren.py ile aynı)
        const float TekerR = 0.78f, KilavuzR = 0.43f, VagonR = 0.46f, Krank = 0.30f, BiyelBoy = 2.35f, KrankX = -0.1f, SilindirY = 0.80f;
        const float EnHiz = 15f, Ivme = 1.15f, Fren = 1.5f, AcilFren = 4.5f, UcPay = 1.3f, LokBoy = 15.8f, VagonBoy = 9.8f;

        sealed class Arac
        {
            public Transform t; public bool ters, lok; public float geri, on, arka; public Transform yuk; public Vector3 yukOlcek, yukEksen; public bool komur;
            public readonly List<(Transform t, Quaternion q, float r)> teker = new List<(Transform, Quaternion, float)>();
            public Transform[] yan, biyel, piston; public Quaternion[] yanQ, biyelQ, pistonQ; public float[] z;
        }
        readonly List<Arac> katar = new List<Arac>(); float trenUz, trenOn = -1f, trenHiz, trenIvme, alinan, durak = 3f, bekleyenBuhar, komurDolu, yukDolu, sonNefes; int trenYon = 1; bool sonIzin; readonly List<float> duraklar = new List<float>(); int fabrikaDuragi = -1; GameObject tamponlar; bool kopukVar, fabrikadanGecti; float kopukYer;
        public bool TrenYuruyor => trenYuruyor; bool trenYuruyor;
        /// <summary>Deneme kaydı için: hız (m/sn) ve katardaki yer.</summary>
        public float TrenHizi => trenHiz; public Transform OnLok => katar.Count == 0 ? null : katar[trenYon > 0 ? 0 : katar.Count - 1].t;

        static Transform Cocuk(Transform k, string ad) { foreach (var c in k.GetComponentsInChildren<Transform>(true)) if (c.name == ad) return c; return null; }

        void TrenKur()
        {
            var v = o.varliklar; Arac E(GameObject p, bool ters, float on, float arka)
            {
                var g = Instantiate(p, transform); if (ters && p == v.lokomotif) g.name = "lok_arka"; var a = new Arac { t = g.transform, ters = ters, on = on, arka = arka, lok = p == v.lokomotif, komur = p == v.komurVagonu };
                foreach (var c in g.GetComponentsInChildren<Transform>()) { float r = c.name.StartsWith("tahrik") ? TekerR : c.name.StartsWith("kilavuz") ? KilavuzR : c.name.StartsWith("teker") ? VagonR : 0f; if (r > 0f) a.teker.Add((c, c.localRotation, r)); if (c.name.EndsWith("_LOD0") && c.TryGetComponent<MeshRenderer>(out var mr)) { var b = c.gameObject.AddComponent<BoxCollider>(); b.center = mr.localBounds.center; b.size = mr.localBounds.size; } }
                var ters0 = Quaternion.Inverse(g.transform.rotation); for (int i = 0; i < a.teker.Count; i++) a.teker[i] = (a.teker[i].t, ters0 * a.teker[i].t.rotation, a.teker[i].r);
                if (a.lok)
                {
                    Transform[] T(string ad) => new[] { Cocuk(a.t, ad + "0"), Cocuk(a.t, ad + "1") }; Quaternion[] Q(Transform[] l) => new[] { ters0 * l[0].rotation, ters0 * l[1].rotation }; a.yan = T("yan"); a.biyel = T("biyel"); a.piston = T("piston"); a.yanQ = Q(a.yan); a.biyelQ = Q(a.biyel); a.pistonQ = Q(a.piston);
                    a.z = new[] { a.t.InverseTransformPoint(a.yan[0].position).z, a.t.InverseTransformPoint(a.yan[1].position).z, a.t.InverseTransformPoint(a.biyel[0].position).z, a.t.InverseTransformPoint(a.biyel[1].position).z, a.t.InverseTransformPoint(a.piston[0].position).z, a.t.InverseTransformPoint(a.piston[1].position).z };
                }
                a.yuk = Cocuk(a.t, "yuk"); if (a.yuk != null) { a.yukOlcek = a.yuk.localScale; Vector3 e = a.yuk.InverseTransformDirection(a.t.up); a.yukEksen = new Vector3(Mathf.Round(Mathf.Abs(e.x)), Mathf.Round(Mathf.Abs(e.y)), Mathf.Round(Mathf.Abs(e.z))); }
                g.SetActive(false); katar.Add(a); vagon.Add(a.t); return a;
            }
            E(v.lokomotif, false, 3.7f, -1.85f); E(v.tender, false, 1.6f, -1.6f); foreach (var p in new[] { v.yukVagonu, v.komurVagonu, v.komurVagonu, v.yukVagonu }) E(p, false, 3f, -3f); E(v.tender, true, 1.6f, -1.6f); E(v.lokomotif, true, 3.7f, -1.85f);
        }

        Vector3 Yer(float s, out Vector3 yon)
        {
            s = Mathf.Clamp(s, 0f, trenBoyu[trenBoyu.Count - 1]); int a = 1, b = trenBoyu.Count - 1; while (a < b) { int m = (a + b) / 2; if (trenBoyu[m] < s) a = m + 1; else b = m; }
            yon = (trenYolu[a] - trenYolu[a - 1]).normalized; return Vector3.Lerp(trenYolu[a - 1], trenYolu[a], Mathf.InverseLerp(trenBoyu[a - 1], trenBoyu[a], s));
        }
        /// <summary>Kırık çizgiyi yumuşatır: boji köşede sıçramaz.</summary>
        Vector3 Ray(float s) => (Yer(s - 0.9f, out _) + Yer(s, out _) * 2f + Yer(s + 0.9f, out _)) * 0.25f;

        /// <summary>Hat değişince katarı ölçüye göre dizer, durakları ve uç tamponlarını yeniden kurar.</summary>
        void HatKur()
        {
            yolKirli = false; float eskiBoy = trenBoyu.Count > 0 ? trenBoyu[trenBoyu.Count - 1] : 0f; o.Insaat.TrenYolu(trenYolu); trenBoyu.Clear(); float t = 0f;
            for (int i = 0; i < trenYolu.Count; i++) { if (i > 0) t += Vector3.Distance(trenYolu[i - 1], trenYolu[i]); trenBoyu.Add(t); }
            bool var = o.Mac.HatDosendi && trenYolu.Count > 3 && t > 60f; if (tamponlar != null) Destroy(tamponlar); if (!var) return;
            int n = Mathf.Clamp(Mathf.FloorToInt((t - 2f * LokBoy - 14f) / VagonBoy), 1, 4); trenUz = 2f * LokBoy + n * VagonBoy - 0.1f;
            for (int i = 0; i < katar.Count; i++)
            {
                var a = katar[i]; bool acik = i < 2 || i > 5 || i - 2 < n; if (a.t.gameObject.activeSelf != acik) a.t.gameObject.SetActive(acik);
                a.geri = i == 0 ? 5.3f : i == 1 ? 13.2f : i < 6 ? LokBoy + 4.95f + VagonBoy * (i - 2) : i == 6 ? trenUz - 13.2f : trenUz - 5.3f;
            }
            float ilk = trenUz + UcPay, son = t - UcPay; duraklar.Clear(); duraklar.Add(ilk); fabrikaDuragi = -1; var f = o.Mac.Bul(YapiTuru.Fabrika);
            if (f != null) { float en = 1e9f, s = 0f; for (int i = 0; i < trenYolu.Count; i++) { float d = new Vector2(trenYolu[i].x - f.Yer.X, trenYolu[i].z - f.Yer.Z).sqrMagnitude; if (d < en) { en = d; s = trenBoyu[i]; } } s += trenUz / 2f; if (s > ilk + 25f && s < son - 25f) { fabrikaDuragi = 1; duraklar.Add(s); } }
            duraklar.Add(son); if (trenOn < 0f || Mathf.Abs(t - eskiBoy) > 1f) { trenOn = ilk; trenYon = 1; trenHiz = 0f; durak = 5f; } trenOn = Mathf.Clamp(trenOn, ilk, son);
            kopukVar = false; if (o.Mac.HatDosendi && !o.Mac.HatTamam && o.Insaat.KopukYer(out var kp)) { float en = 1e9f; for (int i = 0; i < trenYolu.Count; i++) { float d = (trenYolu[i] - kp).sqrMagnitude; if (d < en) { en = d; kopukYer = trenBoyu[i]; } } kopukVar = en < 400f; }
            // Hattın iki ucunda ahşap tampon
            tamponlar = new GameObject("Ray tamponu"); tamponlar.transform.SetParent(transform); foreach (float s in new[] { 0.25f, t - 0.25f }) { Vector3 p = Yer(s, out var y); var q = Quaternion.LookRotation(s < 1f ? y : -y); void K(Vector3 m, Vector3 b, Material ml, float egik = 0f) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(tamponlar.transform); g.transform.SetPositionAndRotation(p + q * m, q * Quaternion.Euler(egik, 0f, 0f)); g.transform.localScale = b; g.GetComponent<MeshRenderer>().sharedMaterial = ml; } var ah = o.varliklar.travers; var de = o.varliklar.kopruDemiri; K(new Vector3(0f, 1.25f, 0f), new Vector3(2.5f, 0.34f, 0.3f), ah); foreach (float x in new[] { -0.8f, 0.8f }) { K(new Vector3(x, 0.75f, -0.05f), new Vector3(0.16f, 1.3f, 0.16f), de); K(new Vector3(x, 0.72f, -0.62f), new Vector3(0.12f, 1.5f, 0.12f), de, 42f); } }
        }

        void Tren()
        {
            // Ray döşenirken tren ortaya çıkmaz; sonradan eklenen ray yürüyen treni etkilemez.
            if (trenOn < 0f && o.Insaat.DosemeSuruyor) { yolKirli = true; return; }
            if (yolKirli) HatKur(); var m = o.Mac; bool var = m.HatDosendi && trenYolu.Count > 3 && trenBoyu[trenBoyu.Count - 1] > 60f;
            if (!var) { foreach (var a in katar) if (a.t.gameObject.activeSelf) a.t.gameObject.SetActive(false); trenYuruyor = false; trenHiz = 0f; trenOn = -1f; return; }
            bool izin = m.HatTamam && m.KomurGeliri > 0f && m.TrenArizaSaat <= 0f; float dt = o.Akiyor ? Time.deltaTime * o.Hiz : 0f; int adim = Mathf.Max(1, Mathf.CeilToInt(dt / 0.05f)); float h = dt / adim, eski = trenHiz;
            if (dt > 0f) for (int i = 0; i < adim; i++) Sur(h, izin);
            trenIvme = dt > 0f ? (trenHiz - eski) / dt : 0f; trenYuruyor = trenHiz > 0.05f && dt > 0f; Diz(); if (dt > 0f) Buhar(izin, dt); sonIzin = izin;
        }

        void Sur(float h, bool izin)
        {
            if (!izin)
            {
                // Hat koptuysa ya da makine bozulduysa fren; kopuğun önünde kesin durur.
                trenHiz = Mathf.Max(0f, trenHiz - (kopukVar ? AcilFren : Fren) * h); if (kopukVar) { float uc = trenYon > 0 ? trenOn : trenOn - trenUz, d = (kopukYer - uc) * trenYon - 9f; if (kopukYer > trenOn - trenUz && kopukYer < trenOn || d <= 0f && d > -12f) trenHiz = 0f; else if (d > 0f) trenHiz = Mathf.Min(trenHiz, Mathf.Sqrt(2f * AcilFren * d)); }
            }
            else if (durak > 0f) { trenHiz = 0f; durak -= h; Yukle(h); if (durak <= 0f) { bekleyenBuhar = 3.2f; o.Ses?.Yerde("duduk", OnLok.position, 0.4f); o.Ses?.Yerde("vagon", katar[3].t.position, 0.35f); } return; }
            else
            {
                float hedef = trenYon > 0 ? duraklar[duraklar.Count - 1] : duraklar[0]; bool fab = fabrikaDuragi > 0 && !fabrikadanGecti && (duraklar[1] - trenOn) * trenYon > 0f; if (fab) hedef = duraklar[1];
                float d = (hedef - trenOn) * trenYon; Vector3 y; Yer(trenOn - trenUz / 2f, out y); float egim = y.y * trenYon, ist = Mathf.Min(EnHiz * Mathf.Min(Mathf.Clamp(1f - egim * 3.5f, 0.45f, 1.08f), VirajHizi() / EnHiz), Mathf.Sqrt(2f * Fren * Mathf.Max(0f, d)) + 0.12f);
                trenHiz = trenHiz < ist ? Mathf.Min(ist, trenHiz + Ivme * Mathf.Clamp(1f - egim * 4f, 0.4f, 1.2f) * (1f - 0.45f * trenHiz / EnHiz) * h) : Mathf.Max(ist, trenHiz - 2f * Fren * h);
                if (d <= trenHiz * h + 0.02f) { alinan += d * trenYon; trenOn = hedef; trenHiz = 0f; durak = fab ? 6f : 9f; fabrikadanGecti = fab; if (!fab) trenYon = -trenYon; o.Ses?.Yerde("ray", katar[2].t.position, 0.3f); return; }
            }
            float g = trenHiz * h * trenYon; trenOn = Mathf.Clamp(trenOn + g, duraklar[0], duraklar[duraklar.Count - 1]); alinan += g;
        }

        /// <summary>Keskin virajda yavaşlar: trenin altındaki ve hemen önündeki en dar dönüşe bakar.</summary>
        float VirajHizi()
        {
            float en = EnHiz * 1.1f, uc = trenYon > 0 ? trenOn : trenOn - trenUz; for (float u = 26f; u > -trenUz + 10f; u -= 12f) { float s = uc + u * trenYon; Yer(s, out var a); Yer(s - 12f * trenYon, out var b); a.y = b.y = 0f; float ac = Vector3.Angle(a, b) * Mathf.Deg2Rad; if (ac > 0.06f) en = Mathf.Min(en, Mathf.Max(7f, Mathf.Sqrt(3.2f * 12f / ac))); }
            return en;
        }

        /// <summary>Durakta bekleyen vagonların yükü: madende kömür dolar, fabrikada kömür boşalıp mal dolar, istasyonda mal iner.</summary>
        void Yukle(float h)
        {
            bool maden = Mathf.Abs(trenOn - duraklar[0]) < 1f, istasyon = Mathf.Abs(trenOn - duraklar[duraklar.Count - 1]) < 1f, fabrika = !maden && !istasyon;
            if (maden) { komurDolu = Mathf.MoveTowards(komurDolu, 1f, h / 7f); if (fabrikaDuragi < 0) yukDolu = Mathf.MoveTowards(yukDolu, 1f, h / 7f); }
            else if (istasyon) { yukDolu = Mathf.MoveTowards(yukDolu, 0f, h / 7f); if (fabrikaDuragi < 0) komurDolu = Mathf.MoveTowards(komurDolu, 0f, h / 7f); }
            else if (fabrika && trenYon > 0) { komurDolu = Mathf.MoveTowards(komurDolu, 0f, h / 5f); yukDolu = Mathf.MoveTowards(yukDolu, 1f, h / 5f); }
        }

        void Diz()
        {
            for (int i = 0; i < katar.Count; i++)
            {
                var a = katar[i]; if (!a.t.gameObject.activeSelf) continue; float s = trenOn - a.geri, yn = a.ters ? -1f : 1f; Vector3 pf = Ray(s + yn * a.on), pb = Ray(s + yn * a.arka), y = (pf - pb).normalized;
                // Ray eklerinde çok hafif yalpa; hızla artar.
                float sal = Mathf.Sin(alinan * 0.55f + i * 1.7f) * 0.45f * Mathf.Clamp01(trenHiz / EnHiz); a.t.SetPositionAndRotation(pb - y * a.arka + Vector3.up * 0.24f, Quaternion.LookRotation(y) * Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(sal, 0f, 0f)); var q = a.t.rotation;
                foreach (var w in a.teker) w.t.rotation = q * Quaternion.AngleAxis(-Mathf.Repeat(alinan * yn / w.r * Mathf.Rad2Deg, 360f), Vector3.forward) * w.q;
                if (a.yuk != null) { float d = a.komur ? komurDolu : yukDolu; bool g = d > 0.02f; if (a.yuk.gameObject.activeSelf != g) a.yuk.gameObject.SetActive(g); if (g) a.yuk.localScale = Vector3.Scale(a.yukOlcek, Vector3.one - a.yukEksen * (1f - d)); }
                if (!a.lok) continue; float ac = alinan * yn / TekerR, c = Mathf.Cos(ac), sn = Mathf.Sin(ac);
                for (int k = 0; k < 2; k++)
                {
                    float px = Krank * (k == 0 ? c : sn), py = Krank * (k == 0 ? -sn : c), dy = SilindirY - TekerR - py, dx = Mathf.Sqrt(BiyelBoy * BiyelBoy - dy * dy);
                    a.yan[k].SetPositionAndRotation(a.t.TransformPoint(new Vector3(KrankX + px, TekerR + py, a.z[k])), q * a.yanQ[k]);
                    a.biyel[k].SetPositionAndRotation(a.t.TransformPoint(new Vector3(KrankX + px, TekerR + py, a.z[2 + k])), q * Quaternion.AngleAxis(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, Vector3.forward) * a.biyelQ[k]);
                    a.piston[k].SetPositionAndRotation(a.t.TransformPoint(new Vector3(KrankX + px + dx, SilindirY, a.z[4 + k])), q * a.pistonQ[k]);
                }
            }
        }

        /// <summary>Her piston vuruşunda bir nefes duman; kalkışta silindirden beyaz buhar, beklerken ince duman.</summary>
        void Buhar(bool izin, float dt)
        {
            var e = o.Efekt; if (e == null) return; float ger = Time.deltaTime; var on = OnLok; var arkaL = katar[trenYon > 0 ? katar.Count - 1 : 0].t; Vector3 hz = on.right * trenHiz;
            float vurus = Mathf.Abs(alinan) / (2f * Mathf.PI * TekerR) * 4f; bool cekiyor = izin && trenHiz > 0.05f && trenIvme > -0.25f; float guc = cekiyor ? Mathf.Clamp01(0.35f + trenIvme * 0.6f) : 0f;
            if (trenHiz > 0.05f && Mathf.Abs(vurus - sonNefes) >= (trenHiz > 7f ? 2f : 1f) * (cekiyor ? 1f : 4f)) { sonNefes = vurus; e.Nefes(on.TransformPoint(new Vector3(4.15f, 4.2f, 0f)), hz * 0.25f, cekiyor ? guc : 0.05f); if (cekiyor && trenHiz < 9f) e.Nefes(arkaL.TransformPoint(new Vector3(4.15f, 4.2f, 0f)), Vector3.zero, guc * 0.5f); }
            if (trenHiz <= 0.05f && Random.value < ger * 1.6f) e.Nefes(on.TransformPoint(new Vector3(4.15f, 4.2f, 0f)), Vector3.zero, 0.02f);
            if (bekleyenBuhar > 0f) { bekleyenBuhar -= ger; if (Random.value < ger * 16f) foreach (float z in new[] { -1.15f, 1.15f }) e.BuharFiskir(on.TransformPoint(new Vector3(4.2f, 0.55f, z)), on.TransformDirection(new Vector3(0.35f, -0.05f, Mathf.Sign(z))) * Random.Range(3.5f, 6f), 1f); }
            if (o.Mac.TrenArizaSaat > 0f && o.Mac.HatTamam && Random.value < ger * 9f) e.BuharFiskir(on.TransformPoint(new Vector3(-0.8f, 3.5f, 0f)), Vector3.up * Random.Range(4f, 7f), 1.5f);
        }

        /// <summary>Trenin bir binaya değen vagon sayısı; deneme kaydı içindir.</summary>
        public string DegenVagon = "";
        public int BinadaVagon() { int n = 0; foreach (var v in vagon) if (v.gameObject.activeSelf) for (int i = -1; i <= 1; i++) if (o.Engel.Yapida(v.position + v.right * (i * 4.5f), 1.4f) || o.Engel.Ev(v.position + v.right * (i * 4.5f), 1.4f)) { n++; DegenVagon = $"{vagon.IndexOf(v)} {v.position:0}"; break; } return n; }
    }
}
