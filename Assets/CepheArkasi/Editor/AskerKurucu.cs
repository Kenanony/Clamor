using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CepheArkasi.Oyun;
using UnityEditor;
using UnityEngine;

namespace CepheArkasi.EditorAraclari
{
    /// <summary>İskeletli askerleri ve hareket kliplerini içeri alır, her millet ve sınıf için hazır nesne kurar.</summary>
    public static class AskerKurucu
    {
        const string Kok = "Assets/CepheArkasi/", Ask = Kok + "Askerler/", Pre = Kok + "Haritalar/Prefab/";
        static readonly string[] Millet = { "f", "b", "r", "g", "e", "k" }, Sinif = { "tufek", "mg", "hucum", "at" };

        /// <summary>Silahın tutuluş ailesi: hangi hareket dosyası kullanılacak.</summary>
        static string Aile(string m, string t)
        {
            if (t == "tufek") return "tufek"; if (t == "mg") return "mg";
            if (t == "hucum") return m == "g" || m == "b" || m == "r" ? "smgu" : "smgk";
            return m == "f" ? "tufek" : m == "g" ? "faust" : "atr";
        }

        public static AskerVarligi[] Askerler(string m) => Sinif.Select(t => new AskerVarligi
        {
            model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pre}er_{m}_{t}.prefab"), portre = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Kok}Ortak/asker_{m}_{t}.png"),
            atis = t == "mg" || t == "hucum" ? 1 : t == "at" && m != "f" ? 2 : 0, omuzdan = m == "g" && t == "at"
        }).ToArray();

        public static void Kur()
        {
            var klipler = Hareketler(); string yedek = null;
            foreach (var m in Millet) foreach (var t in Sinif) if (yedek == null && File.Exists($"{Ask}er_{m}_{t}.fbx")) yedek = $"er_{m}_{t}";
            foreach (var m in Millet) foreach (var t in Sinif)
            {
                string ad = $"er_{m}_{t}", k = File.Exists($"{Ask}{ad}.fbx") ? ad : yedek; if (k != ad) Debug.LogError("Asker modeli yok: " + ad);
                Kaplama($"{Ask}{k}_R.png", q => { q.sRGBTexture = true; }); Kaplama($"{Ask}{k}_N.png", q => q.textureType = TextureImporterType.NormalMap); Kaplama($"{Ask}{k}_M.png", q => { q.sRGBTexture = false; q.alphaSource = TextureImporterAlphaSource.FromInput; q.alphaIsTransparency = false; });
                string my = $"{Ask}M_{k}.mat"; var mal = AssetDatabase.LoadAssetAtPath<Material>(my); if (mal == null) { mal = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mal, my); }
                Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ask}{k}_{s}.png");
                mal.SetTexture("_BaseMap", T("R")); mal.SetColor("_BaseColor", Color.white); mal.SetTexture("_BumpMap", T("N")); mal.EnableKeyword("_NORMALMAP"); mal.SetFloat("_BumpScale", 1.15f);
                mal.SetTexture("_MetallicGlossMap", T("M")); mal.EnableKeyword("_METALLICSPECGLOSSMAP"); mal.SetFloat("_Smoothness", 0.9f); mal.SetTexture("_OcclusionMap", T("M")); mal.EnableKeyword("_OCCLUSIONMAP"); mal.SetFloat("_OcclusionStrength", 0.85f); EditorUtility.SetDirty(mal);

                string fy = $"{Ask}{k}.fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(fy);
                mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = false; mi.importCameras = mi.importLights = false; mi.bakeAxisConversion = false; mi.isReadable = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.skinWeights = ModelImporterSkinWeights.Standard; mi.SaveAndReimport();
                var kok = new GameObject(ad); var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fy)); g.transform.SetParent(kok.transform, false); g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * g.transform.localRotation; // önü +Z olsun
                var ks = g.GetComponentsInChildren<Transform>().First(q => q.name == "Kok").parent; var an = ks.GetComponent<Animation>(); if (an == null) an = ks.gameObject.AddComponent<Animation>(); foreach (var fa in g.GetComponentsInChildren<Animation>()) if (fa != an) Object.DestroyImmediate(fa); an.playAutomatically = false; an.cullingType = AnimationCullingType.AlwaysAnimate;
                foreach (var c in klipler[Aile(m, t)]) an.AddClip(c, c.name);
                foreach (var e in AnimationUtility.GetCurveBindings(klipler[Aile(m, t)][0])) if (ks.Find(e.path) == null) { Debug.LogError($"Kemik yolu yok: {ad} {e.path}"); break; }
                var r = g.GetComponentsInChildren<SkinnedMeshRenderer>(); foreach (var s in r) { s.sharedMaterial = mal; s.updateWhenOffscreen = false; s.skinnedMotionVectors = false; var b = s.localBounds; b.Expand(new Vector3(1.4f, 1.4f, 1.4f)); s.localBounds = b; if (s.name.EndsWith("_LOD2")) s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                Renderer[] R(int n) => r.Where(s => s.name.EndsWith("_LOD" + n)).ToArray();
                var lg = kok.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.13f, R(0)), new LOD(0.042f, R(1)), new LOD(0.0045f, R(2)) }); lg.localReferencePoint = new Vector3(0f, 0.9f, 0f); lg.size = 1.9f;
                PrefabUtility.SaveAsPrefabAsset(kok, Pre + ad + ".prefab"); Object.DestroyImmediate(kok);
            }
        }

        static void Kaplama(string yol, System.Action<TextureImporter> a)
        {
            if (!(AssetImporter.GetAtPath(yol) is TextureImporter t)) { Debug.LogError("Kaplama yok: " + yol); return; }
            a(t); t.maxTextureSize = 1024; t.anisoLevel = 2; t.textureCompression = TextureImporterCompression.CompressedHQ; t.streamingMipmaps = true; EditorUtility.SetDirty(t); t.SaveAndReimport();
        }

        static Dictionary<string, List<AnimationClip>> Hareketler()
        {
            var tekrar = new HashSet<string>(); foreach (var s in File.ReadAllLines(Ask + "hareketler.csv").Skip(1)) { var p = s.Split(';'); if (p.Length > 4 && p[4].Trim() == "1") tekrar.Add(p[1]); }
            var o = new Dictionary<string, List<AnimationClip>>();
            foreach (var y0 in Directory.GetFiles(Ask, "hareket_*.fbx"))
            {
                string y = y0.Replace('\\', '/'); var mi = (ModelImporter)AssetImporter.GetAtPath(y);
                mi.animationType = ModelImporterAnimationType.Legacy; mi.importAnimation = true; mi.bakeAxisConversion = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; mi.animationRotationError = 0.4f; mi.animationPositionError = 0.4f;
                mi.clipAnimations = new ModelImporterClipAnimation[0]; mi.SaveAndReimport();
                var d = mi.defaultClipAnimations; foreach (var c in d) { string ad = c.takeName; ad = ad.Substring(ad.LastIndexOf('|') + 1); c.name = ad; bool t = tekrar.Contains(ad); c.loop = t; c.wrapMode = t ? WrapMode.Loop : WrapMode.ClampForever; }
                mi.clipAnimations = d; mi.SaveAndReimport();
                // Kök nesnenin eğrileri ayıklanır: askerin yerini ve yönünü oyun verir, klip yalnız kemikleri oynatır.
                string aile = Path.GetFileNameWithoutExtension(y).Substring(8), kl = Ask + "Klip/" + aile + "/"; Directory.CreateDirectory(kl); AssetDatabase.Refresh(); var l = new List<AnimationClip>();
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(y).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")))
                {
                    string ky = kl + c.name + ".anim"; AssetDatabase.DeleteAsset(ky); var n = new AnimationClip { legacy = true, name = c.name, frameRate = c.frameRate };
                    foreach (var e in AnimationUtility.GetCurveBindings(c)) if (e.path != "" && !e.propertyName.StartsWith("m_LocalScale")) AnimationUtility.SetEditorCurve(n, e, AnimationUtility.GetEditorCurve(c, e));
                    n.EnsureQuaternionContinuity(); n.wrapMode = c.wrapMode; AssetDatabase.CreateAsset(n, ky); l.Add(n);
                }
                o[aile] = l; Debug.Log($"HAREKET {aile}: {string.Join(", ", l.Select(c => $"{c.name} {c.length:0.00}"))}");
            }
            return o;
        }
    }
}
