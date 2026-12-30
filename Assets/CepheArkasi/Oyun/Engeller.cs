using System.Collections.Generic;
using UnityEngine;

namespace CepheArkasi.Oyun
{
    /// <summary>Haritadaki evler inşaatı engeller; ağaç, çalı ve küçük eşyalar inşaat yerinden kaldırılır.</summary>
    public sealed class Engeller
    {
        struct Nesne { public Vector2 yer; public float r; public GameObject g; }
        readonly List<Nesne> evler = new List<Nesne>(), kucukler = new List<Nesne>();
        struct Tabla { public Vector3 yer, sag, ileri; public float x0, x1, z0, z1, ust; }
        readonly List<Tabla> tablalar = new List<Tabla>();
        readonly Agaclar agac; readonly Otlar ot;
        static readonly string[] Bina = { "ev", "ts", "iev", "kev", "kilise", "ahir", "hangar", "ambar", "kale", "siginak", "martello", "fener", "rihtim", "vinc", "iskele", "mendirek" };

        public Engeller(Terrain a, Agaclar agaclar, Otlar otlar)
        {
            agac = agaclar; ot = otlar;
            foreach (Transform grup in a.transform.parent)
            {
                if (grup == a.transform || grup.name == "Su" || grup.name == "Kopruler" || grup.name == "Ufuk" || grup.name == "gemi") continue;
                bool bina = false; foreach (var b in Bina) if (grup.name.StartsWith(b)) bina = true;
                bool duz = grup.name.StartsWith("rihtim") || grup.name.StartsWith("mendirek") || grup.name.StartsWith("iskele");
                foreach (Transform t in grup)
                {
                    if (duz) TablaEkle(t);
                    float r = 1.5f; if (bina) { var rn = t.GetComponentInChildren<Renderer>(); if (rn != null) r = Mathf.Min(rn.bounds.extents.x, rn.bounds.extents.z) + 1f; }
                    (bina ? evler : kucukler).Add(new Nesne { yer = new Vector2(t.position.x, t.position.z), r = r, g = t.gameObject });
                }
            }
        }

        /// <summary>Üstüne basılabilen düz yapılar: rıhtım, mendirek, iskele.</summary>
        void TablaEkle(Transform t)
        {
            var r = t.GetComponentInChildren<Renderer>(); if (r == null) return; var b = r.localBounds; var c = new Tabla { yer = t.position, sag = Vector3.ProjectOnPlane(t.right, Vector3.up).normalized, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f, ust = -1e9f }; if (c.sag.sqrMagnitude < 0.5f) return; c.ileri = Vector3.Cross(c.sag, Vector3.up);
            for (int i = 0; i < 8; i++) { Vector3 p = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1))) - c.yer; float x = Vector3.Dot(p, c.sag), z = Vector3.Dot(p, c.ileri); c.x0 = Mathf.Min(c.x0, x); c.x1 = Mathf.Max(c.x1, x); c.z0 = Mathf.Min(c.z0, z); c.z1 = Mathf.Max(c.z1, z); c.ust = Mathf.Max(c.ust, p.y + c.yer.y); }
            tablalar.Add(c);
        }
        public float Ust(float x, float z, float zemin)
        {
            foreach (var c in tablalar) { Vector3 p = new Vector3(x - c.yer.x, 0f, z - c.yer.z); if (Mathf.Abs(p.x) + Mathf.Abs(p.z) > 60f) continue; float a = Vector3.Dot(p, c.sag), b = Vector3.Dot(p, c.ileri); if (a > c.x0 && a < c.x1 && b > c.z0 && b < c.z1 && c.ust > zemin && c.ust < zemin + 9f) zemin = c.ust; }
            return zemin;
        }

        public bool EvVar(Vector3 p, float r)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var e in evler) { float d = e.r + r; if ((e.yer - q).sqrMagnitude < d * d) return true; }
            return false;
        }

        public void Temizle(List<Vector3> noktalar, float r)
        {
            foreach (var k in kucukler) if (k.g.activeSelf) foreach (var n in noktalar) if ((k.yer - new Vector2(n.x, n.z)).sqrMagnitude < (r + k.r) * (r + k.r)) { k.g.SetActive(false); break; }
            agac.Temizle(noktalar, r + 2f); ot.Temizle(noktalar, r);
        }
    }
}
