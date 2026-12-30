using UnityEngine;

namespace CepheArkasi.Oyun
{
    public enum ErMod { Bekle, Siper, Acik, Comel }

    /// <summary>Tek bir asker: iskeletli model, hareket klipleri ve yürüyüş kararı. Klipler gerçek hareket kaydından gelir.</summary>
    public sealed class Er
    {
        public const float Boy = 1.45f;              // Uzaktan seçilsin diye askerler büyütülür.
        const float KosuHizi = 2.62f * Boy, SinsiHizi = 0.83f * Boy, YuruHizi = 1.16f * Boy; // Kliplerin adım hızı.

        public readonly AskerVarligi v; public readonly Transform t; readonly Animation a; readonly Transform silah;
        public int id, kare, bolge; public float sans; public bool yeni = true, yuruyor, savasta, saldiran, olu, kacan, ates, agir;
        public float sonu; public Vector3 kacis; public Vector3? ara; public float araY;
        string klip = ""; float durusSaati, onceki; bool egik;

        public Er(AskerVarligi v, Transform ust)
        {
            this.v = v; t = new GameObject("asker").transform; t.SetParent(ust, false); t.localScale = Vector3.one * Boy;
            var g = Object.Instantiate(v.model, t); a = g.GetComponentInChildren<Animation>(); silah = Bul(g.transform, "Silah");
        }

        static Transform Bul(Transform t, string ad) { if (t.name == ad) return t; foreach (Transform c in t) { var r = Bul(c, ad); if (r != null) return r; } return null; }

        public void Sifirla(int yeniId, float s)
        {
            id = yeniId; sans = s; yeni = true; yuruyor = savasta = saldiran = olu = kacan = ates = agir = false; ara = null; klip = ""; durusSaati = 0f; onceki = 0f; egik = false;
            a.Stop(); t.gameObject.SetActive(true);
        }

        public Vector3 Namlu => (silah != null ? silah.position : t.position + Vector3.up * 2f) + t.forward * 1.15f;

        public void Oynat(string k, float hiz = 1f, float gecis = 0.24f)
        {
            var s = a[k]; if (s == null) return;
            if (klip != k) { bool ilk = klip == ""; klip = k; s.time = s.wrapMode == WrapMode.Loop ? sans * s.length : 0f; if (ilk) { a.Play(k); a.Sample(); } else a.CrossFade(k, gecis); onceki = s.time; }
            s.speed = hiz;
        }

        public void Dondur(bool don) { if (don && klip != "" && a[klip] != null) a[klip].speed = 0f; }

        // Atış anları (sn): tüfek iki el, makineli kısa seriler, panzerfaust tek.
        static readonly float[] Tufek = { 0.5f, 2.55f }, Seri = { 0.32f, 0.5f, 0.68f, 1.75f, 1.95f, 2.15f, 3.15f, 3.35f }, Tek = { 0.9f };
        /// <summary>Ateş klibi bu karede bir atış anını geçtiyse true.</summary>
        public bool AtisAni()
        {
            if (!ates || klip == "" || a[klip] == null) return false;
            float s = Mathf.Repeat(a[klip].time, 4f), o = onceki; onceki = s; if (s < o) o = -0.01f;
            foreach (float x in v.atis == 1 ? Seri : v.atis == 2 ? Tek : Tufek) if (o < x && x <= s) return true;
            return false;
        }

        /// <summary>Hedefe yürür ya da durup duruşunu alır. y: varılınca basılacak yükseklik.</summary>
        public void Isle(OyunYoneticisi o, Vector3 hedef, Quaternion bak, ErMod mod, float hiz, bool savas, float dt, bool don)
        {
            Vector3 p = t.position; Vector3 git = ara ?? hedef; Vector3 d = git - p; d.y = 0f; float uz = d.magnitude; ates = false;
            if (yeni || uz > 130f) { p = hedef; if (mod != ErMod.Siper) p.y = Mathf.Max(o.Basilan(p.x, p.z), -0.95f); t.SetPositionAndRotation(p, bak); yeni = false; yuruyor = false; ara = null; uz = 0f; }
            bool su = o.Basilan(p.x, p.z) < 0.1f && o.Basilan(hedef.x, hedef.z) > 0.1f; float esik = yuruyor ? 0.22f : ara != null ? 0.1f : mod == ErMod.Siper ? 0.9f : mod == ErMod.Acik ? su ? 0.4f : 2.5f + sans * 4.5f : 0.8f;
            if (uz > esik)
            {
                yuruyor = true; d /= uz; Vector3 y = Vector3.MoveTowards(new Vector3(p.x, 0f, p.z), new Vector3(git.x, 0f, git.z), hiz * dt);
                float zemin = Mathf.Max(o.Basilan(y.x, y.z), -0.95f);
                if (ara != null) { zemin = Mathf.Lerp(zemin, araY, Mathf.Clamp01((uz - 2.5f) / 4f)); if (uz < 0.5f) ara = null; }
                else if (mod == ErMod.Siper && uz < 1.6f) zemin = Mathf.Lerp(hedef.y, zemin, uz / 1.6f);
                y.y = Mathf.Lerp(p.y, zemin, 1f - Mathf.Exp(-10f * dt)); t.SetPositionAndRotation(y, Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(d), 420f * dt));
                bool suda = zemin < -0.35f; float h = suda ? hiz * 0.7f : hiz;
                if (hiz > 3f) Oynat("kos", h / KosuHizi); else if (mod == ErMod.Siper) Oynat("sinsi", hiz / SinsiHizi); else Oynat("yuru", hiz / YuruHizi);
                if (suda && Random.value < 5f * dt) o.Efekt?.Sicrat(new Vector3(y.x, 0f, y.z)); durusSaati = 0f; Dondur(don); return;
            }
            yuruyor = false; ara = null;
            Vector3 q = p; q.y = Mathf.Lerp(p.y, mod == ErMod.Siper ? hedef.y : Mathf.Max(o.Basilan(p.x, p.z), -0.95f), 1f - Mathf.Exp(-9f * dt));
            var r = bak;
            if (!savas) { Oynat("bekle"); }
            else if (mod == ErMod.Siper)
            {
                // Siperde sırayla ateş eder, eğilip doldurur.
                durusSaati -= don ? 0f : dt; if (durusSaati <= 0f) { egik = !egik; durusSaati = egik ? Random.Range(3f, 5.5f) : Random.Range(4.5f, 9f); }
                Oynat(egik ? "cok" : "nisan", 1f, 0.35f); ates = !egik;
            }
            else
            {
                bool yat = agir || mod == ErMod.Acik && sans > 0.45f; if (mod == ErMod.Comel) yat = agir;
                Oynat(yat ? "yat" : "diz", 1f, 0.4f); ates = true;
                if (yat) { Vector3 f = bak * Vector3.forward; float e = Mathf.Clamp((o.Basilan(q.x + f.x * 1.4f, q.z + f.z * 1.4f) - o.Basilan(q.x - f.x * 1.6f, q.z - f.z * 1.6f)) / 3f, -0.5f, 0.5f); r = Quaternion.LookRotation(new Vector3(f.x, e, f.z)); }
            }
            t.SetPositionAndRotation(q, Quaternion.RotateTowards(t.rotation, r, 260f * dt)); Dondur(don);
        }

        /// <summary>Teknede taşınır: yeri tekne verir.</summary>
        public void Tasi(Vector3 p, Quaternion q, bool comel, bool don) { yeni = false; ates = false; yuruyor = false; t.SetPositionAndRotation(p, q); Oynat(comel ? "cok" : "bekle"); Dondur(don); }

        public void Vurul() { olu = true; ates = false; sonu = Time.time + 11f; Oynat(yuruyor && sans > 0.4f ? "ol1" : "ol2", 1f, 0.12f); }
    }

    /// <summary>Paletli ya da tekerlekli araç: önce döner, yalnız önünün baktığı yöne gider. Araziye göre eğilir.</summary>
    public sealed class Arac
    {
        public Transform t; public int kare, bolge; public bool yeni = true, yolda, bizim; float egim, yatis;

        public void Isle(OyunYoneticisi o, Vector3 hedef, Quaternion bak, float hiz, float dt)
        {
            Vector3 p = t.position, d = hedef - p; d.y = 0f; float uz = d.magnitude; float aci = t.eulerAngles.y;
            if (yeni || uz > 160f) { p = hedef; aci = bak.eulerAngles.y; yeni = false; yolda = false; uz = 0f; egim = yatis = 0f; }
            if (uz > 7f) yolda = true; else if (uz < 0.7f) yolda = false;
            if (yolda)
            {
                float ist = Quaternion.LookRotation(d).eulerAngles.y, fark = Mathf.Abs(Mathf.DeltaAngle(aci, ist)); aci = Mathf.MoveTowardsAngle(aci, ist, 60f * dt);
                Vector3 f = Quaternion.Euler(0f, aci, 0f) * Vector3.forward; float g = fark < 80f ? Mathf.Clamp01(Mathf.Cos(fark * Mathf.Deg2Rad)) : 0f; g *= g; p += f * Mathf.Min(uz, hiz * g * dt);
                if (g > 0.3f && Random.value < 4f * dt) o.Efekt?.YolTozu(p - f * 4f, false);
            }
            else aci = Mathf.MoveTowardsAngle(aci, bak.eulerAngles.y, 35f * dt);
            var q = Quaternion.Euler(0f, aci, 0f); Vector3 i = q * Vector3.forward, s = q * Vector3.right; float hi = H(o, p + i * 3f), hg = H(o, p - i * 3f), hs = H(o, p + s * 1.7f), hl = H(o, p - s * 1.7f), k = 1f - Mathf.Exp(-6f * dt);
            egim = Mathf.Lerp(egim, Mathf.Clamp(-Mathf.Atan2(hi - hg, 6f) * Mathf.Rad2Deg, -28f, 28f), k); yatis = Mathf.Lerp(yatis, Mathf.Clamp(Mathf.Atan2(hs - hl, 3.4f) * Mathf.Rad2Deg, -20f, 20f), k);
            p.y = Mathf.Max((hi + hg + hs + hl) / 4f, 0f); t.SetPositionAndRotation(p, Quaternion.Euler(egim, aci, yatis));
        }
        static float H(OyunYoneticisi o, Vector3 p) => Mathf.Max(o.Yukseklik(p.x, p.z), 0f);
        public Vector3 Namlu => t.position + t.forward * 5.4f + Vector3.up * 2.5f;
    }

    /// <summary>Çıkarma teknesi: kıyıya burnuyla yanaşır, rampayı indirir, askerler tek tek iner; döner ve burnuyla açılır.</summary>
    public sealed class Tekne
    {
        public Transform t, rampa; public int kare; public int evre; public float saat; public bool indi, sal; float s, aci; bool yeni = true;
        public float RampaAcisi { get; private set; }

        public void Isle(Vector3 yer, Vector3 ileri, float kiyi, float acik, float faz, float dt)
        {
            float kara = kiyi + (sal ? 1.5f : 4.5f), gel = Quaternion.LookRotation(-ileri).eulerAngles.y, don = gel + 180f; saat += dt;
            if (yeni) { yeni = false; s = acik - 6f * faz; evre = 0; aci = gel; saat = 0f; }
            switch (evre)
            {
                case 0: s = Mathf.MoveTowards(s, kara, Mathf.Lerp(2.2f, 9f, Mathf.Clamp01((s - kara) / 16f)) * dt); aci = Mathf.MoveTowardsAngle(aci, gel, 40f * dt); if (s <= kara + 0.01f) { evre = 1; saat = 0f; } break;
                case 1: RampaAcisi = Mathf.SmoothStep(0f, 1f, saat / 1.1f) * 108f; if (saat > (indi ? 5f : 5.5f)) { evre = 2; saat = 0f; indi = true; } break;
                case 2: RampaAcisi = (1f - Mathf.SmoothStep(0f, 1f, saat / 1.4f)) * 108f; aci = gel + 180f * Mathf.SmoothStep(0f, 1f, (saat - 1f) / 5f); if (saat > 6f) { evre = 3; saat = 0f; } break;
                case 3: s = Mathf.MoveTowards(s, acik, 8f * Mathf.Clamp01(saat / 2f) * dt); aci = don; if (s >= acik - 0.01f) { evre = 4; saat = 0f; } break;
                default: aci = don + 180f * Mathf.SmoothStep(0f, 1f, saat / 6f); if (saat > 9f + faz * 4f) { evre = 0; saat = 0f; aci = gel; } break;
            }
            Vector3 p = yer + ileri * s; bool karada = evre == 1; p.y = 0.05f + (karada ? 0.12f : 0.08f * Mathf.Sin(Time.time * 1.7f + faz * 6f));
            // Modelin burnu +x yönünde.
            t.SetPositionAndRotation(p, Quaternion.Euler(0f, aci - 90f, 0f) * Quaternion.Euler(1.5f * Mathf.Sin(Time.time * 1.3f + faz * 9f) * (karada ? 0.2f : 1f), 0f, evre == 0 && s - kara > 8f || evre == 3 ? 2.2f : karada ? 1.5f : 0f));
            if (rampa != null) rampa.SetPositionAndRotation(t.TransformPoint(new Vector3(6.3f, -0.05f, 0f)), t.rotation * Quaternion.Euler(0f, 0f, -RampaAcisi));
        }
        public Vector3 On => t.right;
        public Vector3 Yuva(int j) => sal ? new Vector3(1.9f - (j / 2) * 1.7f, 0.12f, j % 2 == 0 ? 0.42f : -0.42f) : new Vector3(4.3f - (j / 2) * 2.1f, 0.08f, j % 2 == 0 ? 0.75f : -0.75f);
        public bool Inebilir(int j) => indi || evre == 1 && saat > 1.1f + j * 0.6f || evre > 1;
    }
}
