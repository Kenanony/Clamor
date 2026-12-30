using System.Collections.Generic;
using CepheArkasi.Core;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Filoların park, devriye ve baskın uçuşu; düşman bombardıman dalgaları.</summary>
    public sealed class Ucaklar : MonoBehaviour
    {
        OyunYoneticisi o;
        readonly List<List<Transform>> filolar = new List<List<Transform>>();
        sealed class Kol { public Dalga d; public Transform[] u = new Transform[3]; public Vector3 hedef, yon; public float s; public bool vurdu; }
        readonly List<Kol> kollar = new List<Kol>();

        void Start()
        {
            o = GetComponent<OyunYoneticisi>();
            o.Mac.DalgaVurdu += Vuruldu;
            o.Mac.BombaVurdu += b => { if (b >= o.Mac.Bolgeler.Length) return; o.Bolge(b, out var y, out var q); for (int i = 0; i < 5; i++) { Vector3 v = o.Zemin(y + q * new Vector3(Random.Range(-16f, 16f), 0f, 26f + Random.Range(-9f, 12f))); v.y = Mathf.Max(0f, v.y); o.Efekt?.Patlama(v, 1.2f); } o.Ses?.Yerde("patlama", y, 0.9f); };
            o.Mac.TankVuruldu += b => { if (b < 0 || b >= o.Mac.Bolgeler.Length) return; o.Bolge(b, out var y, out var q); Vector3 v = o.Zemin(y + q * new Vector3(Random.Range(-12f, 12f), 0f, 28f)); v.y = Mathf.Max(0f, v.y); o.Efekt?.Patlama(v, 1f); o.Efekt?.Yangin(v, 10f); o.Ses?.Yerde("patlama", v, 0.7f); };
            o.Mac.DusmanDeposuVuruldu += _ => { Vector3 p = o.Zemin(o.Harita.dusmanDepo.V); for (int i = 0; i < 5; i++) { Vector3 v = p + new Vector3(Random.Range(-28f, 28f), 0f, Random.Range(-14f, 14f)); v.y = Mathf.Max(0f, o.Yukseklik(v.x, v.z)); o.Efekt?.Patlama(v, 1.4f); } o.Efekt?.Yangin(p, 25f); o.Ses?.Yerde("patlama", p, 1f); };
        }

        void Vuruldu(int hedef, int koruma, float hasar)
        {
            Vector3 p = o.HedefYeri(hedef);
            if (hasar <= 0f) { o.Ses?.Yerde("ucaksavar", p, 0.8f); return; }
            int n = hasar >= 1f ? 7 : 3;
            for (int i = 0; i < n; i++) { Vector3 v = p + new Vector3(Random.Range(-22f, 22f), 0f, Random.Range(-22f, 22f)); v.y = Mathf.Max(0f, o.Yukseklik(v.x, v.z)); o.Efekt?.Patlama(v, Random.Range(0.9f, 1.6f)); }
            o.Efekt?.Yangin(p, 18f * hasar); o.Ses?.Yerde("patlama", p, 1f);
        }

        void LateUpdate() { Filolar(); Dalgalar(); Bombacilar(); }

        readonly List<Transform> bomba = new List<Transform>();
        void Bombacilar()
        {
            var m = o.Mac; while (bomba.Count < m.Bombacilar.Count) { var g = Instantiate(o.Dost.bombardiman, transform).transform; g.position = Park(2, bomba.Count); bomba.Add(g); }
            for (int i = 0; i < bomba.Count; i++)
            {
                bool var = i < m.Bombacilar.Count; if (bomba[i].gameObject.activeSelf != var) bomba[i].gameObject.SetActive(var); if (!var) continue;
                var b = m.Bombacilar[i]; Vector3 park = Park(2, i), p = park; var q = Quaternion.Euler(0f, 14f, 0f); var t = bomba[i];
                if (b.Hedef >= 0)
                {
                    o.Bolge(Mathf.Min(b.Hedef, m.Bolgeler.Length - 1), out var y, out var yn); Vector3 h = y + yn * Vector3.forward * 26f; float u = 1f - Mathf.Clamp01(b.KalanSaat / m.Ayar.BombaUcusSaat);
                    Vector3 d = h - park; d.y = 0f; p = Vector3.Lerp(park, h, u); p.y = Mathf.Lerp(park.y, h.y + 58f, Mathf.Clamp01(u * 3f)); q = Quaternion.LookRotation(d.normalized);
                    foreach (var x in Pervane(t)) x.Rotate(0f, 0f, 1300f * Time.deltaTime, Space.Self);
                }
                float uzak = (t.position - p).magnitude;
                if (b.Hedef >= 0 || uzak < 1f || uzak > 900f) { t.SetPositionAndRotation(p, q); continue; }
                Vector3 e = t.position; t.position = Vector3.MoveTowards(e, p, (28f + uzak * 0.4f) * Time.deltaTime * Mathf.Max(0.3f, o.Hiz)); Vector3 v = t.position - e; if (v.sqrMagnitude > 1e-5f) t.rotation = Quaternion.Slerp(t.rotation, uzak < 30f ? q : Quaternion.LookRotation(v), 3f * Time.deltaTime);
            }
        }

        void Filolar()
        {
            var m = o.Mac; float t = m.Saat * 40f + (m.Durum == MacDurumu.Planlama ? Time.time : 0f);
            while (filolar.Count < m.Filolar.Count) filolar.Add(new List<Transform>());
            for (int i = 0; i < filolar.Count; i++)
            {
                var l = filolar[i]; int say = i < m.Filolar.Count ? m.Filolar[i].Ucak : 0;
                while (l.Count < say) { var g = Instantiate(o.Dost.avci, transform).transform; g.position = Park(i, l.Count); l.Add(g); }
                for (int k = 0; k < l.Count; k++)
                {
                    bool var = k < say; if (l[k].gameObject.activeSelf != var) l[k].gameObject.SetActive(var); if (!var) continue;
                    var f = m.Filolar[i]; Vector3 p; Quaternion q;
                    if (f.Gorev == FiloGorevi.Devriye && m.UcakKalkabilir && m.Durum != MacDurumu.Planlama)
                    {
                        float a = t * 0.32f - k * 0.16f + i * 2f; Vector3 c = o.HedefYeri(f.Hedef); float r = 95f + k * 5f;
                        p = c + new Vector3(Mathf.Cos(a) * r, 78f + k * 3f, Mathf.Sin(a) * r); q = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a))) * Quaternion.Euler(0f, 0f, 24f);
                    }
                    else if (f.Gorev == FiloGorevi.Baskin)
                    {
                        float u = 1f - Mathf.Clamp01(f.KalanSaat / m.Ayar.BaskinSaat); Vector3 a = Park(i, k), b = o.Harita.dusmanDepo.V; Vector3 d = (b - a); d.y = 0f; Vector3 y = d.normalized, sag = Vector3.Cross(Vector3.up, y);
                        p = Vector3.Lerp(a, b + y * 40f, u) + sag * ((k - 1.5f) * 16f); p.y = 85f + 4f * k; q = Quaternion.LookRotation(y);
                    }
                    else { p = Park(i, k); q = Quaternion.Euler(0f, 14f, 0f); }
                    float uzak = (l[k].position - p).magnitude;
                    if (uzak < 0.5f || uzak > 900f) l[k].SetPositionAndRotation(p, q);
                    else { Vector3 e = l[k].position; l[k].position = Vector3.MoveTowards(e, p, (30f + uzak * 0.5f) * Time.deltaTime * Mathf.Max(0.2f, o.Hiz)); Vector3 yd = l[k].position - e; if (yd.sqrMagnitude > 1e-5f) l[k].rotation = Quaternion.Slerp(l[k].rotation, uzak < 25f ? q : Quaternion.LookRotation(yd), 4f * Time.deltaTime); }
                    var pv = Pervane(l[k]); if (pv != null && l[k].position.y > p.y - 60f && f.Havada) foreach (var x in pv) x.Rotate(0f, 0f, 1400f * Time.deltaTime, Space.Self);
                }
            }
        }

        readonly Dictionary<Transform, List<Transform>> pervaneler = new Dictionary<Transform, List<Transform>>();
        List<Transform> Pervane(Transform t)
        {
            if (pervaneler.TryGetValue(t, out var l)) return l;
            l = new List<Transform>(); foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x.name.StartsWith("Pervane") && !x.name.Contains("_LOD")) l.Add(x);
            return pervaneler[t] = l;
        }

        Vector3 Park(int filo, int k) { var y = o.Harita.meydan; return o.Zemin(y.x + 8f + k * 15f, y.z + (filo == 0 ? 13f : filo == 1 ? -7f : -27f)); }

        void Dalgalar()
        {
            foreach (var d in o.Mac.Dalgalar)
            {
                bool var = false; foreach (var k in kollar) if (k.d == d) var = true;
                if (var) continue;
                var y = new Kol { d = d, hedef = o.HedefYeri(d.Hedef), yon = Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * Vector3.back };
                for (int i = 0; i < 3; i++) y.u[i] = Instantiate(o.Dusman.bombardiman, transform).transform;
                kollar.Add(y); o.Ses?.Cal("siren");
            }
            for (int i = kollar.Count - 1; i >= 0; i--)
            {
                var k = kollar[i]; bool bekliyor = o.Mac.Dalgalar.Contains(k.d);
                if (bekliyor) k.s = -k.d.KalanSaat * 40f * 32f; else k.s += 32f * Time.deltaTime * Mathf.Max(o.Akiyor ? o.Hiz : 0f, 0.0f);
                if (!bekliyor && !k.vurdu) { k.vurdu = true; if (Random.value < 0.6f) o.Ses?.Yerde("ucaksavar", k.hedef, 0.5f); }
                Vector3 sag = Vector3.Cross(Vector3.up, k.yon);
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = k.hedef + k.yon * (k.s - (j == 0 ? 0f : 14f)) + sag * ((j == 1 ? -1f : j == 2 ? 1f : 0f) * 18f); p.y = k.hedef.y + 82f;
                    k.u[j].SetPositionAndRotation(p, Quaternion.LookRotation(k.yon) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time + j) * 3f));
                    foreach (var x in Pervane(k.u[j])) x.Rotate(0f, 0f, 1200f * Time.deltaTime, Space.Self);
                    if (o.Mac.KorumaBul(k.d.Hedef) > 0 && Mathf.Abs(k.s) < 110f && o.Akiyor && Random.value < 0.06f) o.Efekt?.Havai(p + Random.insideUnitSphere * 14f);
                }
                if (!bekliyor && k.s > 700f) { foreach (var u in k.u) { pervaneler.Remove(u); Destroy(u.gameObject); } kollar.RemoveAt(i); }
            }
        }
    }
}
