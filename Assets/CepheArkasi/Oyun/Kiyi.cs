using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Gemilere binenler: tekne kıyıya yanaşır, askerler rampadan çıkıp yerlerini alır, tekne açılıp gözden kaybolur.</summary>
    public sealed class Binis
    {
        public Tekne tekne; public readonly List<Er> erler = new List<Er>(); public Vector3 yer, ileri; public float kiyi, acik, saat; readonly HashSet<Er> binen = new HashSet<Er>(); public bool Bitti { get; private set; }

        public void Isle(OyunYoneticisi o, float dt, bool don)
        {
            saat += dt; tekne.bekle = binen.Count >= erler.Count || saat > 26f ? 0f : 99f; tekne.Isle(yer, ileri, kiyi, acik, 0.4f, dt);
            float kara = kiyi - 5f; Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            for (int i = 0; i < erler.Count; i++)
            {
                var e = erler[i]; int j = i % 6; Vector3 yuva = tekne.t.TransformPoint(tekne.Yuva(j));
                if (binen.Contains(e)) { e.Tasi(yuva, Quaternion.LookRotation(tekne.On), tekne.sal, don); continue; }
                bool hazir = tekne.evre == 1 && tekne.saat > 1.1f; Vector3 agiz = tekne.t.position + tekne.On * (tekne.sal ? 4.5f : 9f);
                if (tekne.evre >= 2) { if ((e.t.position - tekne.t.position).sqrMagnitude < 420f) binen.Add(e); continue; }
                if (hazir && e.ara == null && new Vector2(e.t.position.x - agiz.x, e.t.position.z - agiz.z).sqrMagnitude < 5f) { e.ara = yuva; e.araY = yuva.y; e.bin = true; }
                if (e.bin && e.ara == null) { binen.Add(e); continue; }
                Vector3 h = hazir ? agiz : yer + ileri * kara + sag * ((j - 2.5f) * 1.6f); h = o.Zemin(h); e.savasta = false; e.Isle(o, h, Quaternion.LookRotation(ileri), ErMod.Bekle, 5.2f, false, dt, don);
            }
            if (tekne.evre >= 4) Bitti = true;
        }
    }
}
