using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Parçacıklar: kare kare akan duman ve alev, kıvılcım, savrulan moloz, su sütunu, namlu ışığı, toz ve yer sisi.</summary>
    public sealed class Efektler : MonoBehaviour
    {
        ParticleSystem ates, parlama, duman, toprak, iz, buhar, kivilcim, moloz, su, sis, polen;
        OyunYoneticisi o; GrafikYoneticisi gr;
        readonly List<(Vector3 yer, float son)> yanginlar = new List<(Vector3, float)>();
        readonly List<(Light l, float son, float guc)> isiklar = new List<(Light, float, float)>(); int isikSira;
        float yanginSaati;

        void Start()
        {
            o = GetComponent<OyunYoneticisi>(); gr = GetComponent<GrafikYoneticisi>(); var v = o.varliklar;
            ates = Kur("Alev", v.ates, 500, -0.02f, true, true); parlama = Kur("Parlama", v.parlama, 300, 0f, false, false); duman = Kur("Duman", v.duman, 1400, -0.02f, true, true); toprak = Kur("Toprak", v.duman, 700, 1.1f, false, true); buhar = Kur("Buhar", v.duman, 700, -0.03f, true, true);
            iz = Kur("İz", v.parlama, 260, 0f, false, false); Uzat(iz, 0.035f); kivilcim = Kur("Kıvılcım", v.parlama, 900, 1.3f, false, false); Uzat(kivilcim, 0.05f); su = Kur("Su", v.duman, 500, 1.4f, false, true);
            sis = Kur("Yer sisi", v.duman, 90, 0f, true, true); polen = Kur("Uçuşan toz", v.sade, 160, 0f, false, false);
            moloz = Kur("Moloz", v.molozMal, 500, 1.6f, false, false); var r = moloz.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = v.moloz; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.alignment = ParticleSystemRenderSpace.World;
            var mm = moloz.main; mm.startRotation3D = true; var c = moloz.colorOverLifetime; c.enabled = false; var ro = moloz.rotationOverLifetime; ro.enabled = true; ro.separateAxes = true; ro.x = new ParticleSystem.MinMaxCurve(-7f, 7f); ro.y = new ParticleSystem.MinMaxCurve(-7f, 7f); ro.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            var b = moloz.sizeOverLifetime; b.enabled = true; b.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            for (int i = 0; i < 6; i++) { var l = new GameObject("Patlama ışığı").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.28f); l.shadows = LightShadows.None; l.enabled = false; isiklar.Add((l, 0f, 0f)); }
        }

        static void Uzat(ParticleSystem p, float hiz) { var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = hiz; r.lengthScale = 1f; }

        ParticleSystem Kur(string ad, Material mal, int en, float yercekimi, bool buyur, bool kareli)
        {
            var g = new GameObject(ad); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = en; m.gravityModifier = yercekimi; m.startSpeed = 0f;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var c = p.colorOverLifetime; c.enabled = true; var gn = new Gradient(); gn.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(buyur ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0f, 1f) }); c.color = gn;
            if (buyur) { var b = p.sizeOverLifetime; b.enabled = true; b.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f, 0f, 2.4f), new Keyframe(1f, 1.15f, 0.2f, 0f))); }
            var d = p.rotationOverLifetime; d.enabled = buyur; d.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            if (kareli) { var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = t.numTilesY = 6; t.animation = ParticleSystemAnimationType.WholeSheet; t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.97f)); }
            if (buyur) { var f = p.velocityOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.World; f.x = 1.6f; f.y = 0f; f.z = 0.9f; }
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mal; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 3f; r.sortingFudge = -20f; r.sortMode = ParticleSystemSortMode.Distance; return p;
        }

        static float R(float a, float b) => Random.Range(a, b);
        static void At(ParticleSystem p, Vector3 y, Vector3 h, float boy, float omur, Color r)
        {
            var e = new ParticleSystem.EmitParams { position = y, velocity = h, startSize = boy, startLifetime = omur, startColor = r, rotation = R(-28f, 28f) }; p.Emit(e, 1);
        }

        void Isik(Vector3 p, float guc) { var q = isiklar[isikSira]; q.l.transform.position = p; q.l.range = 22f + guc * 0.35f; q.l.enabled = true; isiklar[isikSira] = (q.l, Time.time + 0.32f, guc); isikSira = (isikSira + 1) % isiklar.Count; }

        public void Patlama(Vector3 p, float g)
        {
            bool suda = o.Yukseklik(p.x, p.z) < 0.2f; Isik(p + Vector3.up * 3f * g, 260f * g);
            if (suda)
            {
                p.y = 0f; for (int i = 0; i < 26; i++) At(su, p + new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)) * g, new Vector3(R(-3f, 3f), R(12f, 34f), R(-3f, 3f)) * Mathf.Sqrt(g), R(2f, 4.6f) * g, R(1.2f, 2.4f), new Color(0.86f, 0.91f, 0.94f, 0.85f));
                for (int i = 0; i < 14; i++) { float a = i * 0.45f; At(buhar, p + new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)) * 3f * g, new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)) * 7f, 4f * g, 1.8f, new Color(0.88f, 0.92f, 0.95f, 0.5f)); }
                At(parlama, p + Vector3.up, Vector3.zero, 9f * g, 0.09f, new Color(1f, 0.8f, 0.5f, 1f)); return;
            }
            At(parlama, p + Vector3.up * 2f * g, Vector3.zero, 17f * g, 0.10f, new Color(1f, 0.82f, 0.52f, 1f));
            for (int i = 0; i < 9; i++) At(ates, p + Random.insideUnitSphere * 1.6f * g + Vector3.up * 1.6f * g, Vector3.up * R(2f, 7f) * g + Random.insideUnitSphere * 5f * g, R(5f, 10f) * g, R(0.45f, 0.95f), new Color(1f, 0.72f, 0.42f, 1f));
            for (int i = 0; i < 16; i++) { float a = R(0f, 6.28f); At(toprak, p, new Vector3(Mathf.Cos(a) * R(1f, 7f), R(9f, 25f), Mathf.Sin(a) * R(1f, 7f)) * Mathf.Sqrt(g), R(2.2f, 5f) * g, R(1.1f, 2.1f), new Color(0.27f, 0.215f, 0.155f, 0.95f)); }
            // Yer boyunca açılan toz halkası.
            for (int i = 0; i < 18; i++) { float a = i * 0.349f; var y = new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a)); At(buhar, p + y * 2f * g + Vector3.up * 0.6f, y * R(9f, 14f) * Mathf.Sqrt(g), R(4f, 7f) * g, R(1.2f, 2.2f), new Color(0.56f, 0.48f, 0.37f, 0.5f)); }
            for (int i = 0; i < 9; i++) At(duman, p + Random.insideUnitSphere * 2.2f * g + Vector3.up * 2f, Vector3.up * R(2f, 6f) + Random.insideUnitSphere * 1.6f, R(8f, 15f) * g, R(3.5f, 7f), new Color(0.23f, 0.215f, 0.20f, 0.8f));
            for (int i = 0; i < 26; i++) At(kivilcim, p + Vector3.up, new Vector3(R(-13f, 13f), R(7f, 24f), R(-13f, 13f)) * Mathf.Sqrt(g), R(0.14f, 0.3f), R(0.5f, 1.5f), new Color(1f, 0.6f, 0.22f, 1f));
            for (int i = 0; i < 14; i++) { var e = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.5f, velocity = new Vector3(R(-10f, 10f), R(8f, 21f), R(-10f, 10f)) * Mathf.Sqrt(g), startSize = R(0.25f, 0.85f) * g, startLifetime = R(1.2f, 2.4f), startColor = new Color(0.34f, 0.27f, 0.20f), rotation3D = Random.insideUnitSphere * 180f }; moloz.Emit(e, 1); }
        }

        public void Yangin(Vector3 p, float sure) => yanginlar.Add((p, Time.time + sure));
        public void Havai(Vector3 p) { At(parlama, p, Vector3.zero, 5f, 0.10f, new Color(1f, 0.8f, 0.5f, 1f)); At(duman, p, Random.insideUnitSphere, R(5f, 9f), 4.2f, new Color(0.10f, 0.10f, 0.11f, 0.85f)); }
        public void Baca(Vector3 p) { if (Random.value < 17f * Time.deltaTime) At(buhar, p, new Vector3(R(-0.4f, 0.4f), 5.5f, R(-0.4f, 0.4f)), R(4f, 7.5f), 4.6f, new Color(0.36f, 0.355f, 0.35f, 0.72f)); }
        public void Toz(Vector3 p, float g) { for (int i = 0; i < 14; i++) At(buhar, p + new Vector3(R(-8f, 8f), 0.5f, R(-8f, 8f)) * g * 0.6f, Vector3.up * 1.2f, 6f * g * 0.6f, 2f, new Color(0.62f, 0.55f, 0.42f, 0.55f)); }
        public void YolTozu(Vector3 p, bool camur) => At(buhar, p + Vector3.up * 0.5f, Vector3.up * 0.8f, camur ? 1.6f : 4.6f, camur ? 0.9f : 2.1f, camur ? new Color(0.3f, 0.25f, 0.18f, 0.6f) : new Color(0.66f, 0.58f, 0.45f, 0.42f));

        /// <summary>Zorlanan motorun egzozu.</summary>
        public void Egzoz(Vector3 p, float g) => At(duman, p, new Vector3(R(-0.5f, 0.5f), R(1.2f, 2.2f), R(-0.5f, 0.5f)), R(1.2f, 2f) + g * 2f, R(1.2f, 2f), new Color(0.12f, 0.12f, 0.12f, 0.6f));
        /// <summary>Geri çekilmeyi örten sis bombası.</summary>
        public void SisPerdesi(Vector3 p) { p = o.Zemin(p); p.y = Mathf.Max(0f, p.y); for (int i = 0; i < 9; i++) At(duman, p + new Vector3(R(-6f, 6f), R(0.5f, 2.5f), R(-4f, 4f)), new Vector3(R(-0.6f, 0.6f), R(0.4f, 1.3f), R(-0.6f, 0.6f)), R(8f, 13f), R(6f, 9f), new Color(0.80f, 0.80f, 0.78f, 0.62f)); }
        /// <summary>Vurulan uçağın ardındaki kara duman.</summary>
        public void DumanIzi(Vector3 p, bool alev) { At(duman, p, Random.insideUnitSphere, R(3f, 5.5f), R(2.2f, 3.6f), new Color(0.07f, 0.07f, 0.07f, 0.85f)); if (alev) At(ates, p, Random.insideUnitSphere, R(1.6f, 3f), 0.35f, new Color(1f, 0.6f, 0.28f, 1f)); }

        public void Sicrat(Vector3 p) { for (int i = 0; i < 3; i++) At(su, p + new Vector3(R(-0.5f, 0.5f), 0f, R(-0.5f, 0.5f)), new Vector3(R(-1f, 1f), R(2f, 4.5f), R(-1f, 1f)), R(0.5f, 1.1f), R(0.35f, 0.6f), new Color(0.86f, 0.91f, 0.94f, 0.6f)); }

        public void Atis(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float hiz = 210f; At(parlama, a, Vector3.zero, R(1.3f, 2.4f), 0.06f, new Color(1f, 0.78f, 0.4f, 1f)); if (Random.value < 0.3f) At(buhar, a, d.normalized * 1.5f, 1.6f, 0.9f, new Color(0.7f, 0.69f, 0.66f, 0.35f)); if (Random.value < 0.08f) Isik(a, 26f);
            At(iz, a, d.normalized * hiz, 0.26f, d.magnitude / hiz, new Color(1f, 0.72f, 0.36f, 1f));
            if (Random.value < 0.4f) At(toprak, b - Vector3.up, Vector3.up * 6f, 1.3f, 0.8f, new Color(0.42f, 0.35f, 0.25f, 0.85f));
        }

        void Update()
        {
            for (int i = 0; i < isiklar.Count; i++) { var q = isiklar[i]; if (!q.l.enabled) continue; float k = (q.son - Time.time) / 0.32f; if (k <= 0f) q.l.enabled = false; else q.l.intensity = q.guc * k * k; }
            Ortam(); yanginSaati -= Time.deltaTime; if (yanginSaati > 0f) return; yanginSaati = 0.12f;
            for (int i = yanginlar.Count - 1; i >= 0; i--)
            {
                if (Time.time > yanginlar[i].son) { yanginlar.RemoveAt(i); continue; }
                Vector3 p = yanginlar[i].yer + new Vector3(R(-7f, 7f), 1.4f, R(-7f, 7f));
                At(duman, p + Vector3.up * 3f, new Vector3(1f, 7.5f, 0.4f), R(9f, 17f), 7f, new Color(0.13f, 0.125f, 0.12f, 0.78f)); for (int j = 0; j < 2; j++) At(ates, p + new Vector3(R(-2f, 2f), 0f, R(-2f, 2f)), Vector3.up * R(2.5f, 5f), R(3f, 6.5f), R(0.6f, 1.1f), new Color(1f, 0.6f, 0.28f, 0.95f)); if (Random.value < 0.4f) At(kivilcim, p, new Vector3(R(-1f, 2f), R(5f, 11f), R(-1f, 1f)), 0.13f, 1.8f, new Color(1f, 0.55f, 0.2f, 1f)); if (Random.value < 0.3f) Isik(p + Vector3.up * 2f, 70f);
            }
            if (!o.Akiyor || o.Mac.KomurGeliri <= 0f) return;
            foreach (var y in o.Mac.Yapilar) if (y.Tur != Core.YapiTuru.Istasyon) At(buhar, o.Zemin(y.Yer.X, y.Yer.Z) + new Vector3(R(-3f, 3f), 34f, -24f), new Vector3(0.6f, 3.4f, 0.3f), R(7f, 12f), 7f, new Color(0.30f, 0.295f, 0.29f, 0.42f));
        }

        /// <summary>Yakından bakınca havada uçuşan tozlar, sisli havada yere çöken pus.</summary>
        void Ortam()
        {
            var c = Camera.main; if (c == null || c.transform.position.y > 130f) return; var isin = c.ViewportPointToRay(new Vector3(Random.value, Random.value * 0.7f, 0f)); if (isin.direction.y > -0.04f) return; Vector3 p = o.Zemin(isin.origin + isin.direction * Mathf.Min((isin.origin.y - 5f) / -isin.direction.y, 240f)); p.y = Mathf.Max(p.y, 0f);
            if (gr.Islak < 0.2f && Random.value < 20f * Time.deltaTime) At(polen, p + Vector3.up * R(0.8f, 9f), new Vector3(R(0.4f, 1.4f), R(-0.1f, 0.25f), R(0f, 0.8f)), R(0.07f, 0.15f), R(4f, 7f), new Color(1f, 0.95f, 0.8f, 0.7f));
            var h = gr.Zorla ?? o.Mac.Hava; if (h == Core.HavaDurumu.Sis && Random.value < 7f * Time.deltaTime) At(sis, p + Vector3.up * 2f, Vector3.right * 0.4f, R(26f, 46f), 11f, new Color(0.80f, 0.82f, 0.84f, 0.20f));
        }
    }
}
