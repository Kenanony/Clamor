using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CepheArkasi.EditorAraclari
{
    /// Araçların önü hangi yöne bakıyor? Her modeli tepeden çeker; resmin üstü +Z, sağı +X.
    public static class YonOlcer
    {
        public static void Calistir()
        {
            const string K = "Assets/CepheArkasi/";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Directory.CreateDirectory("Yon");
            var l = new GameObject("g").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(50f, 30f, 0f); l.intensity = 1.6f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.gray;
            var c = new GameObject("k").AddComponent<Camera>(); c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.75f, .8f, .85f); c.farClipPlane = 300f;
            var rt = new RenderTexture(300, 300, 24); c.targetTexture = rt;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { K.TrimEnd('/') }))
            {
                string y = AssetDatabase.GUIDToAssetPath(g), ad = Path.GetFileNameWithoutExtension(y);
                if (!y.Contains("/Araclar/") && !y.Contains("/Modeller/") && System.Array.IndexOf(new[] { "lok", "vagon_k", "vagon_y", "lca", "gemi", "mavna", "bot", "top", "aa", "top25", "lca_rampa" }, ad) < 0 && !ad.StartsWith("er_")) continue;
                var o = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(y)); var b = new Bounds(); bool ilk = true;
                foreach (var r in o.GetComponentsInChildren<Renderer>()) { if (ilk) b = r.bounds; else b.Encapsulate(r.bounds); ilk = false; }
                foreach (var q in o.GetComponentsInChildren<LODGroup>()) q.ForceLOD(0);
                float s = Mathf.Max(b.extents.x, b.extents.z, b.extents.y) * 1.1f; c.orthographicSize = s;
                for (int i = 0; i < 2; i++)
                {
                    c.transform.SetPositionAndRotation(b.center + (i == 0 ? new Vector3(0, 80, 0) : new Vector3(80, 0, 0)), i == 0 ? Quaternion.Euler(90, 0, 0) : Quaternion.Euler(0, -90, 0));
                    c.Render(); RenderTexture.active = rt; var t = new Texture2D(300, 300, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 300, 300), 0, 0); t.Apply(); File.WriteAllBytes($"Yon/{ad}_{(i == 0 ? "ust" : "yan")}.png", t.EncodeToPNG());
                }
                Object.DestroyImmediate(o); File.AppendAllText("Yon/liste.txt", $"{ad} {b.min} {b.max}\n");
            }
        }
    }
}
