using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CepheArkasi.Oyun
{
    /// <summary>Arazideki ağaçları karelere bölüp toplu çizer. Unity'nin tek tek ağaç çiziminden çok daha hafiftir.</summary>
    public sealed class Agaclar : MonoBehaviour
    {
        const float Kare = 100f;
        sealed class Kademe { public Mesh ag; public Material[] m; public Matrix4x4 yerel; }
        sealed class Tur { public float boy; public readonly List<Kademe>[] k = { new List<Kademe>(), new List<Kademe>(), new List<Kademe>() }; public Matrix4x4[][] parca; }
        sealed class Tarla { public int tur; public readonly List<Matrix4x4> l = new List<Matrix4x4>(); public Bounds s; public bool kirli = true; public Matrix4x4[] dizi; public readonly Matrix4x4[][] son = new Matrix4x4[8][]; }
        readonly List<Tur> turler = new List<Tur>(); readonly List<Tarla> tarlalar = new List<Tarla>(); readonly Plane[] duzlem = new Plane[6];

        public void Kur(Terrain a)
        {
            var td = a.terrainData; a.drawTreesAndFoliage = false;
            foreach (var p in td.treePrototypes)
            {
                var t = new Tur(); turler.Add(t);
                foreach (var r in p.prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    int n = r.name.EndsWith("_LOD1") ? 1 : r.name.EndsWith("_LOD2") ? 2 : 0; var ag = r.GetComponent<MeshFilter>().sharedMesh;
                    t.k[n].Add(new Kademe { ag = ag, m = r.sharedMaterials, yerel = p.prefab.transform.worldToLocalMatrix * r.transform.localToWorldMatrix }); t.boy = Mathf.Max(t.boy, r.bounds.size.y);
                }
            }
            var d = new Dictionary<(int, int, int), Tarla>(); Vector3 b = td.size, o = a.transform.position;
            foreach (var t in td.treeInstances)
            {
                Vector3 y = Vector3.Scale(t.position, b) + o; var k = (t.prototypeIndex, Mathf.FloorToInt(y.x / Kare), Mathf.FloorToInt(y.z / Kare));
                if (!d.TryGetValue(k, out var q)) { d[k] = q = new Tarla { tur = t.prototypeIndex, s = new Bounds(y, Vector3.one) }; tarlalar.Add(q); }
                q.s.Encapsulate(y + Vector3.up * turler[q.tur].boy * 1.3f); q.l.Add(Matrix4x4.TRS(y, Quaternion.Euler(0f, t.rotation * Mathf.Rad2Deg, 0f), new Vector3(t.widthScale, t.heightScale, t.widthScale)));
            }
            foreach (var q in tarlalar) q.s.Expand(12f);
        }

        public void Temizle(List<Vector3> noktalar, float r)
        {
            foreach (var q in tarlalar)
            {
                bool yakin = false; foreach (var n in noktalar) if (n.x > q.s.min.x - r && n.x < q.s.max.x + r && n.z > q.s.min.z - r && n.z < q.s.max.z + r) { yakin = true; break; }
                if (yakin && q.l.RemoveAll(t => { foreach (var n in noktalar) { float x = t.m03 - n.x, z = t.m23 - n.z; if (x * x + z * z < r * r) return true; } return false; }) > 0) q.kirli = true;
            }
        }

        void LateUpdate()
        {
            var c = Camera.main; if (c == null) return;
            GeometryUtility.CalculateFrustumPlanes(c, duzlem); Vector3 g = c.transform.position; float tan = 2f * Mathf.Tan(c.fieldOfView * Mathf.Deg2Rad / 2f);
            foreach (var q in tarlalar)
            {
                if (q.l.Count == 0) continue; var genis = q.s; genis.Expand(50f); if (!GeometryUtility.TestPlanesAABB(duzlem, genis)) continue;
                var t = turler[q.tur]; float ekran = t.boy / (Mathf.Sqrt(q.s.SqrDistance(g)) * tan + 0.01f); if (ekran < 0.0035f) continue;
                int n = ekran > 0.13f ? 0 : ekran > 0.045f ? 1 : 2; if (t.k[n].Count == 0) n = 0;
                if (q.kirli) { q.kirli = false; System.Array.Clear(q.son, 0, q.son.Length); q.dizi = q.l.ToArray(); }
                for (int i = 0; i < t.k[n].Count; i++)
                {
                    var k = t.k[n][i]; var dizi = q.dizi;
                    if (!k.yerel.isIdentity) { int s = n * 2 + Mathf.Min(i, 1); dizi = q.son[s]; if (dizi == null) { dizi = new Matrix4x4[q.dizi.Length]; for (int j = 0; j < dizi.Length; j++) dizi[j] = q.dizi[j] * k.yerel; q.son[s] = dizi; } }
                    for (int m = 0; m < k.ag.subMeshCount && m < k.m.Length; m++)
                    {
                        var rp = new RenderParams(k.m[m]) { worldBounds = genis, shadowCastingMode = t.boy < 3f && n == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On, receiveShadows = true };
                        for (int b = 0; b < dizi.Length; b += 500) Graphics.RenderMeshInstanced(rp, k.ag, m, dizi, Mathf.Min(500, dizi.Length - b), b);
                    }
                }
            }
        }
    }
}
