using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CepheArkasi.Core;
using CepheArkasi.Oyun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace CepheArkasi.EditorAraclari
{
    /// <summary>Malzemeleri, parçaları, dört harita sahnesini ve ana menüyü baştan kurar. Elle düzenlenmez, yeniden çalıştırılır.</summary>
    public static class OyunKurucu
    {
        const string Kok = "Assets/CepheArkasi/", Har = Kok + "Haritalar/", Par = Har + "Parcalar/", Mod = Kok + "Modeller/", Sah = Kok + "Sahneler/", Ort = Kok + "Ortak/", Gra = Ort + "Grafik/";
        static readonly string[] GokAdlari = { "acik", "yagmur", "sis", "firtina" };
        static readonly string[] Haritalar = { "sedan", "kent", "kerc", "normandiya" };
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        static readonly string[] AgacAdlari = { "agac1", "agac2", "agac3", "cam1", "kavak", "sogut", "cali1", "cali2", "bozkir" };

        [MenuItem("Cephe Arkasi/Her Seyi Kur")]
        public static void HerSeyiKur()
        {
            foreach (var k in new[] { Sah, Ort, Ort + "Malzeme/", Har + "Prefab/" }) Directory.CreateDirectory(k);
            AssetDatabase.Refresh();
            KaplamalariAyarla(); Malzemeler(); Parcalar(); Araclar(); AskerKurucu.Kur();
            var ortak = OrtakVarliklar();
            foreach (var ad in Haritalar) SahneKur(ad, ortak);
            MenuSahnesi(ortak);
            // Projede başkasının sahneleri varsa yerinde kalır, bizimkiler sona eklenir.
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(q => !q.path.StartsWith(Sah)).Concat(new[] { "AnaMenu" }.Concat(Haritalar).Select(q => new EditorBuildSettingsScene(Sah + q + ".unity", true))).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("KURULUM TAMAM");
        }

        // ---------------- Kaplama ve malzeme ----------------

        static void Doku(string yol, System.Action<TextureImporter> ayar)
        {
            if (!(AssetImporter.GetAtPath(yol) is TextureImporter t)) { Debug.LogError("Kaplama yok: " + yol); return; }
            ayar(t);
            if (EditorUtility.IsDirty(t)) t.SaveAndReimport();
        }

        static void KaplamalariAyarla()
        {
            // Arayüz dokuları sıkıştırılmaz ve boyu yuvarlanmaz ki yazı ve kenarlar keskin kalsın.
            foreach (var y in Directory.GetFiles(Kok + "Resources/Arayuz").Where(f => f.EndsWith(".png") || f.EndsWith(".jpg"))) Doku(y.Replace('\\', '/'), t => { bool foto = y.EndsWith(".jpg") || y.EndsWith("masa.png"); if (t.npotScale == TextureImporterNPOTScale.None && t.mipmapEnabled == y.Contains("i_") && t.alphaIsTransparency) return; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = y.Contains("i_"); t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.textureCompression = foto ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; EditorUtility.SetDirty(t); });
            foreach (var h in Haritalar)
            {
                Doku($"{Har}{h}/{h}_renk.jpg", t => { t.maxTextureSize = 4096; t.wrapMode = TextureWrapMode.Mirror; t.anisoLevel = 8; t.textureCompression = TextureImporterCompression.CompressedHQ; EditorUtility.SetDirty(t); });
                Doku($"{Har}{h}/{h}_ayrinti.png", t => { t.sRGBTexture = false; t.alphaIsTransparency = false; t.maxTextureSize = 2048; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; EditorUtility.SetDirty(t); });
                Doku($"{Har}{h}/{h}_ao.png", t => { t.sRGBTexture = false; t.wrapMode = TextureWrapMode.Clamp; EditorUtility.SetDirty(t); });
                Doku($"{Har}{h}/{h}_su2.png", t => { t.sRGBTexture = false; t.maxTextureSize = 2048; t.wrapMode = TextureWrapMode.Mirror; t.alphaIsTransparency = false; t.textureCompression = TextureImporterCompression.CompressedHQ; EditorUtility.SetDirty(t); });
                Doku($"{Har}{h}/{h}_su.png", t => { t.maxTextureSize = 4096; t.wrapMode = TextureWrapMode.Mirror; t.alphaIsTransparency = false; t.anisoLevel = 4; EditorUtility.SetDirty(t); });
            }
            foreach (var y in Directory.GetFiles(Par + "Kaplama", "*.png"))
                if (y.EndsWith("_N.png")) Doku(y.Replace('\\', '/'), t => { t.textureType = TextureImporterType.NormalMap; t.anisoLevel = 4; EditorUtility.SetDirty(t); });
                else if (y.EndsWith("_M.png")) Doku(y.Replace('\\', '/'), t => { t.sRGBTexture = false; t.alphaIsTransparency = false; t.alphaSource = TextureImporterAlphaSource.FromInput; EditorUtility.SetDirty(t); });
                else Doku(y.Replace('\\', '/'), t => { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.45f; EditorUtility.SetDirty(t); });
            foreach (var ad in new[] { "ar_cim", "ar_toprak", "ar_kum", "ar_kaya", "su_normal", "su_kopuk", "duman_kare", "bulut_golge" })
                Doku(Gra + ad + ".png", t => { t.sRGBTexture = false; t.alphaIsTransparency = false; t.anisoLevel = ad.StartsWith("ar_") ? 6 : 1; t.wrapMode = ad == "duman_kare" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.textureCompression = TextureImporterCompression.CompressedHQ; EditorUtility.SetDirty(t); });
            foreach (var ad in GokAdlari)
                Doku($"{Gra}gok_{ad}.hdr", t => { t.textureShape = TextureImporterShape.TextureCube; t.maxTextureSize = 1024; t.isReadable = true; var q = new TextureImporterSettings(); t.ReadTextureSettings(q); q.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; q.cubemapConvolution = TextureImporterCubemapConvolution.Specular; q.seamlessCubemap = true; t.SetTextureSettings(q); EditorUtility.SetDirty(t); });
            foreach (var d in Directory.GetDirectories(Mod))
                foreach (var y in Directory.GetFiles(d, "*.png"))
                    Doku(y.Replace('\\', '/'), t =>
                    {
                        t.maxTextureSize = 1024; t.streamingMipmaps = true;
                        if (y.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
                        if (y.EndsWith("_Maske.png")) { t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; }
                        EditorUtility.SetDirty(t);
                    });
        }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Material Mal(string yol, Shader s, System.Action<Material> ayar)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            bool yeni = m == null;
            if (yeni) m = new Material(s); else m.shader = s;
            ayar(m); m.enableInstancing = true;
            if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
            return m;
        }

        static readonly Dictionary<string, Material> malzeme = new Dictionary<string, Material>();

        static void Malzemeler()
        {
            malzeme.Clear();
            foreach (var satir in File.ReadAllLines(Par + "malzemeler.csv").Skip(1))
            {
                var p = satir.Split(';'); if (p.Length < 5) continue;
                bool yaprak = p[4].Trim() == "1";
                malzeme[p[0]] = Mal($"{Ort}Malzeme/{p[0].Replace(' ', '_')}.mat", yaprak ? Shader.Find("CepheArkasi/Yaprak") : Lit, m =>
                {
                    if (yaprak) { m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Par + "Kaplama/" + p[1])); m.SetFloat("_Cutoff", 0.42f); m.SetFloat("_Boy", YaprakBoyu(p[0])); m.renderQueue = (int)RenderQueue.AlphaTest; return; }
                    string kn = Par + "Kaplama/" + Path.GetFileNameWithoutExtension(p[1]); var maske = AssetDatabase.LoadAssetAtPath<Texture2D>(kn + "_M.png");
                    m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(kn + "_N.png")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f);
                    m.SetTexture("_MetallicGlossMap", maske); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTexture("_OcclusionMap", maske); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", 1f);
                    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Par + "Kaplama/" + p[1]));
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f);
                    if (!yaprak) return;
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0f); m.EnableKeyword("_ALPHATEST_ON"); m.doubleSidedGI = true;
                    m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.renderQueue = (int)RenderQueue.AlphaTest;
                });
            }
        }

        static float YaprakBoyu(string ad) { foreach (var q in new[] { ("agac1", 10.5f), ("agac2", 12.5f), ("agac3", 8.6f), ("cam1", 12.5f), ("kavak", 15f), ("sogut", 7.5f), ("cali1", 2.2f), ("cali2", 1.7f), ("bozkir", 1.1f) }) if (ad.EndsWith(q.Item1)) return q.Item2; return 8f; }

        static void ModelAyar(string yol)
        {
            var mi = AssetImporter.GetAtPath(yol) as ModelImporter;
            if (mi == null) { Debug.LogError("Model yok: " + yol); return; }
            mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.animationType = ModelImporterAnimationType.None;
            mi.bakeAxisConversion = false; mi.isReadable = new[] { "maden", "fabrika", "ambar", "kisla", "tankfab", "ucakfab" }.Contains(Path.GetFileNameWithoutExtension(yol)) || yol.EndsWith("_kopruler.fbx"); mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var m in malzeme) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.Key), m.Value);
            mi.SaveAndReimport();
        }

        static void Parcalar()
        {
            foreach (var y0 in Directory.GetFiles(Par, "*.fbx"))
            {
                string y = y0.Replace('\\', '/'), ad = Path.GetFileNameWithoutExtension(y);
                ModelAyar(y);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(y));
                var kok = new GameObject(ad);
                g.transform.SetParent(kok.transform, false);
                bool agac = System.Array.IndexOf(AgacAdlari, ad) >= 0;
                foreach (var l in g.GetComponents<LODGroup>()) Object.DestroyImmediate(l);
                var r = g.GetComponentsInChildren<Renderer>();
                var lg = kok.AddComponent<LODGroup>();
                if (agac)
                {
                    Renderer[] R(int k) => r.Where(q => q.name.EndsWith("_LOD" + k)).ToArray();
                    foreach (var q in R(2)) q.shadowCastingMode = ShadowCastingMode.Off;
                    bool kucuk = ad.StartsWith("cali") || ad == "bozkir";
                    lg.SetLODs(kucuk ? new[] { new LOD(0.10f, R(0)), new LOD(0.035f, R(1)), new LOD(0.006f, R(2)) } : new[] { new LOD(0.16f, R(0)), new LOD(0.055f, R(1)), new LOD(0.004f, R(2)) });
                }
                else if (r.Any(q => q.name.EndsWith("_LOD2")))
                {
                    // Gemiler: gövde, taret ve namlu aynı kademede değişir.
                    Renderer[] G(int k) => r.Where(q => q.name.EndsWith("_LOD" + k)).ToArray(); lg.SetLODs(new[] { new LOD(0.22f, G(0)), new LOD(0.07f, G(1)), new LOD(0.004f, G(2)) });
                }
                else if (r.Any(q => q.name.EndsWith("_LOD1"))) lg.SetLODs(new[] { new LOD(0.09f, r.Where(q => q.name.EndsWith("_LOD0")).ToArray()), new LOD(0.006f, r.Where(q => q.name.EndsWith("_LOD1")).ToArray()) });
                else lg.SetLODs(new[] { new LOD(ad == "tel" || ad == "direk" || ad == "kumtorba" ? 0.012f : 0.006f, r) });
                lg.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(kok, Har + "Prefab/" + ad + ".prefab");
                Object.DestroyImmediate(kok);
            }
        }

        static void Araclar()
        {
            foreach (var d in Directory.GetDirectories(Mod))
            {
                string ad = Path.GetFileName(d), y = $"{Mod}{ad}/{ad}.fbx";
                if (!File.Exists(y)) continue;
                Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Mod}{ad}/T_{ad}_{s}.png");
                var m = Mal($"{Mod}{ad}/M_{ad}.mat", Lit, q =>
                {
                    q.SetTexture("_BaseMap", T("Renk")); q.SetTexture("_BumpMap", T("Normal")); q.EnableKeyword("_NORMALMAP");
                    q.SetTexture("_MetallicGlossMap", T("Maske")); q.EnableKeyword("_METALLICSPECGLOSSMAP"); q.SetFloat("_Smoothness", 1f);
                    q.SetTexture("_OcclusionMap", T("Maske")); q.EnableKeyword("_OCCLUSIONMAP");
                });
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(y);
                var kok = new GameObject(ad);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); g.transform.SetParent(kok.transform, false);
                foreach (var l in g.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(l);
                var r = g.GetComponentsInChildren<Renderer>();
                foreach (var q in r) q.sharedMaterials = Enumerable.Repeat(m, q.sharedMaterials.Length).ToArray();
                Renderer[] R(int k) => r.Where(q => { for (var t = q.transform; t != null; t = t.parent) if (t.name.EndsWith("_LOD" + k)) return true; return false; }).ToArray();
                var lg = kok.AddComponent<LODGroup>();
                if (R(0).Length > 0) lg.SetLODs(new[] { new LOD(0.18f, R(0)), new LOD(0.05f, R(1)), new LOD(0.004f, R(2)) });
                else lg.SetLODs(new[] { new LOD(0.004f, r) });
                lg.RecalculateBounds();
                // Modellerin burnu -Z yönünde çizilmiş: yarım tur çevir ki +Z (gidiş yönü) önü olsun. Sonra ortala, tabanı sıfıra oturt.
                g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * g.transform.localRotation;
                var kutu = r[0].bounds; foreach (var q in r) if (q.enabled) kutu.Encapsulate(q.bounds);
                g.transform.localPosition -= new Vector3(kutu.center.x, kutu.min.y, kutu.center.z); lg.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(kok, $"{Mod}{ad}/{ad}.prefab");
                Object.DestroyImmediate(kok);
            }
        }

        // ---------------- Ortak varlıklar ----------------

        // Yeni sahne açılınca Unity kullanılmayan varlıkları bellekten atar; bu yüzden her seferinde yoldan yüklenir.
        public sealed class Ortak
        {
            Varliklar v; PanelSettings p; VolumeProfile g;
            public Varliklar V { get => v != null ? v : v = AssetDatabase.LoadAssetAtPath<Varliklar>(Ort + "Varliklar.asset"); set => v = value; }
            public PanelSettings Panel { get => p != null ? p : p = AssetDatabase.LoadAssetAtPath<PanelSettings>(Ort + "Panel.asset"); set => p = value; }
            public VolumeProfile Profil { get => g != null ? g : g = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Ort + "Goruntu.asset"); set => g = value; }
        }

        static Texture2D YumusakDoku()
        {
            string y = Ort + "yumusak.png";
            var t = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int i = 0; i < 128; i++) for (int j = 0; j < 128; j++)
            {
                float d = new Vector2(i - 63.5f, j - 63.5f).magnitude / 63.5f, n = Mathf.PerlinNoise(i * 0.05f, j * 0.05f) * 0.6f + Mathf.PerlinNoise(i * 0.13f + 7f, j * 0.13f) * 0.4f;
                float a = Mathf.Clamp01(1.15f - d - (1f - n) * 0.55f); a = a * a * (3f - 2f * a);
                t.SetPixel(i, j, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(y, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(y);
            Doku(y, q => { q.alphaIsTransparency = true; q.wrapMode = TextureWrapMode.Clamp; EditorUtility.SetDirty(q); });
            return AssetDatabase.LoadAssetAtPath<Texture2D>(y);
        }

        static void Seffaf(Material m, bool toplamsal)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", toplamsal ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(toplamsal ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
        }

        static Ortak OrtakVarliklar()
        {
            var o = new Ortak();
            var doku = YumusakDoku();
            var ps = Shader.Find("CepheArkasi/Duman"); var kare = AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "duman_kare.png");
            Material Parca(string ad, Texture2D t, bool toplamsal, float isi, bool sade, float yumusak) => Mal(Ort + ad + ".mat", ps, m => { m.SetTexture("_BaseMap", t); m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)(toplamsal ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_Isi", isi); m.SetFloat("_Sade", sade ? 1f : 0f); m.SetFloat("_Yumusak", yumusak); m.renderQueue = 3010; });
            var duman = Parca("Duman", kare, false, 0f, false, 3.5f); var ates = Parca("Ates", kare, true, 9f, false, 1.2f); var parlama = Parca("Parlama", doku, true, 7f, true, 0.6f); var sade = Parca("Sade", doku, false, 0f, true, 0.3f);

            string vy = Ort + "Varliklar.asset";
            var v = AssetDatabase.LoadAssetAtPath<Varliklar>(vy);
            if (v == null) { v = ScriptableObject.CreateInstance<Varliklar>(); AssetDatabase.CreateAsset(v, vy); }
            GameObject P(string ad) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(Har + "Prefab/" + ad + ".prefab"); if (g == null) g = AssetDatabase.LoadAssetAtPath<GameObject>($"{Mod}{ad}/{ad}.prefab"); if (g == null) Debug.LogError("Prefab yok: " + ad); return g; }
            v.duman = duman; v.ates = ates; v.parlama = parlama; v.sade = sade; v.molozMal = Mal(Ort + "Moloz.mat", Lit, m => { m.SetColor("_BaseColor", new Color(0.20f, 0.155f, 0.115f)); m.SetFloat("_Smoothness", 0.05f); }); v.moloz = Moloz(); GrafikVarliklari(v);
            Material Bul(string ad) => malzeme.TryGetValue(ad, out var q) ? q : null;
            v.rayDemiri = Bul("Ray"); v.travers = Bul("Koyu ahsap"); v.balast = Bul("Balast"); v.kopruDemiri = Bul("Demir"); v.tas = Bul("Tas duvar");
            v.hayalet = Mal(Ort + "Hayalet.mat", Shader.Find("Universal Render Pipeline/Unlit"), m => { Seffaf(m, false); m.SetColor("_BaseColor", new Color(0.4f, 0.95f, 0.5f, 0.5f)); m.SetFloat("_Cull", 0f); });
            v.levha = Mal(Ort + "Levha.mat", Lit, m => { m.SetColor("_BaseColor", new Color(0.82f, 0.80f, 0.74f)); m.SetFloat("_Smoothness", 0.2f); });
            Material Toprak(string ad, Color c, float t) => Mal(Ort + ad + ".mat", Lit, m => { m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "pist_toprak.png")); m.SetTextureScale("_BaseMap", new Vector2(t, t)); m.SetFloat("_Smoothness", 0.04f); });
            v.asfalt = Toprak("Asfalt", new Color(0.33f, 0.33f, 0.34f), 1f); v.asfalt.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "asfalt_doku.png")); v.asfalt.SetFloat("_Smoothness", 0.16f);
            v.pist = Toprak("Pist", new Color(0.80f, 0.66f, 0.48f), 1f); v.siperToprak = Toprak("Siper toprak", new Color(0.70f, 0.53f, 0.36f), 1f);
            v.maden = P("maden"); v.fabrika = P("fabrika"); v.istasyon = P("ambar"); v.kisla = P("kisla"); v.tankFabrikasi = P("tankfab"); v.ucakFabrikasi = P("ucakfab");
            v.lokomotif = P("lok"); v.tender = P("tender"); v.yukVagonu = P("vagon_y"); v.komurVagonu = P("vagon_k"); v.bot = P("bot"); v.cikarmaTeknesi = P("lca"); v.rampa = P("lca_rampa"); v.top25 = P("top25"); v.basamak = P("sandik"); v.mavna = P("mavna"); v.tankGemisi = P("lct"); v.tankRampasi = P("lct_rampa"); v.ucaksavar = P("aa"); v.top = P("top"); v.kumTorbasi = P("kumtorba");
            AskerVarligi[] Askerler(string m) => AskerKurucu.Askerler(m);
            v.milletler = new[]
            {
                new MilletVarligi { askerler = Askerler("f"), tank = P("Somua_S35"), agirTank = P("Char_B1_bis"), kamyon = P("Citroen_23U"), avci = P("D520"), bombardiman = P("LeO451") },
                new MilletVarligi { askerler = Askerler("b"), tank = P("Cromwell_IV"), agirTank = P("Churchill_IV"), kamyon = P("Bedford_OYD"), avci = P("Spitfire_MkI"), bombardiman = P("Blenheim_MkIV") },
                new MilletVarligi { askerler = Askerler("r"), tank = P("T34_85"), agirTank = P("IS2_1944"), kamyon = P("ZiS5"), avci = P("Yak9"), bombardiman = P("Il2") },
                new MilletVarligi { askerler = Askerler("g"), tank = P("Panzer_IV_Ausf_H"), agirTank = P("Tiger_I_Ausf_E"), kamyon = P("Opel_Blitz"), avci = P("Bf109E3"), bombardiman = P("Ju87B2_Stuka") },
                new MilletVarligi { askerler = Askerler("e"), tank = P("Panzer_IV_Ausf_H"), agirTank = P("Tiger_I_Ausf_E"), kamyon = P("Opel_Blitz"), avci = P("Bf109E3"), bombardiman = P("Ju87B2_Stuka") },
                new MilletVarligi { askerler = Askerler("k"), tank = P("Cromwell_IV"), agirTank = P("Churchill_IV"), kamyon = P("Bedford_OYD"), avci = P("Spitfire_MkI"), bombardiman = P("Blenheim_MkIV") }
            };
            v.sesler = Directory.Exists(Kok + "Sesler") ? AssetDatabase.FindAssets("t:AudioClip", new[] { Kok + "Sesler" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray() : new AudioClip[0];
            EditorUtility.SetDirty(v); o.V = v;

            string tss = Ort + "Tema.tss";
            if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\nVisualElement {}\n"); AssetDatabase.ImportAsset(tss); }
            string py = Ort + "Panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(py);
            if (panel == null) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, py); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.match = 1f;
            EditorUtility.SetDirty(panel); o.Panel = panel;

            string fy = Ort + "Goruntu.asset";
            AssetDatabase.DeleteAsset(fy);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, fy);
            T Ekle<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            var tm = Ekle<Tonemapping>(); tm.mode.value = TonemappingMode.ACES;
            var ca = Ekle<ColorAdjustments>(); ca.postExposure.value = 0.45f; ca.contrast.value = 9f; ca.saturation.value = -4f;
            // Bloom: yalnız gerçekten parlak yerler (namlu, alev, güneş vuran su) ışır.
            var bl = Ekle<Bloom>(); bl.intensity.value = 0.42f; bl.threshold.value = 1.05f; bl.scatter.value = 0.66f; bl.clamp.value = 24f; bl.highQualityFiltering.value = true; bl.tint.value = new Color(1f, 0.95f, 0.88f);
            // Renk ayarı: soğuk gölge, sıcak ışık; dönem filmi tonu.
            var wb = Ekle<WhiteBalance>(); wb.temperature.value = 5f; wb.tint.value = -2f;
            var sm = Ekle<ShadowsMidtonesHighlights>(); sm.shadows.value = new Vector4(0.94f, 1.0f, 1.08f, 0.02f); sm.midtones.value = new Vector4(1.02f, 1.0f, 0.97f, 0.03f); sm.highlights.value = new Vector4(1.05f, 1.01f, 0.93f, 0f);
            var lg = Ekle<LiftGammaGain>(); lg.lift.value = new Vector4(1f, 1f, 1.02f, -0.008f); lg.gamma.value = new Vector4(1f, 1f, 1f, 0.03f); lg.gain.value = new Vector4(1.02f, 1f, 0.98f, 0.02f);
            var vg = Ekle<Vignette>(); vg.intensity.value = 0.23f; vg.smoothness.value = 0.55f;
            var fg = Ekle<FilmGrain>(); fg.type.value = FilmGrainLookup.Thin1; fg.intensity.value = 0.12f; fg.response.value = 0.85f;
            EditorUtility.SetDirty(prof); o.Profil = prof;
            return o;
        }

        static Mesh Moloz()
        {
            var r = new System.Random(3); float R() => 0.6f + 0.4f * (float)r.NextDouble(); var k = new Vector3[8]; for (int i = 0; i < 8; i++) k[i] = new Vector3(((i & 1) * 2 - 1) * 0.5f * R(), ((i >> 1 & 1) * 2 - 1) * 0.4f * R(), ((i >> 2 & 1) * 2 - 1) * 0.5f * R());
            var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); foreach (var f in new[] { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 } }) { int b = v.Count; foreach (int i in f) v.Add(k[i]); u.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            var m = new Mesh { name = "Moloz" }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); string y = Ort + "Moloz.asset"; AssetDatabase.DeleteAsset(y); AssetDatabase.CreateAsset(m, y); return m;
        }

        /// <summary>HDRI'ların ışığı, bulut gölgesi ve oyuna özel görüntü ayarı (gölge, ambient occlusion, atmosfer geçişi).</summary>
        static void GrafikVarliklari(Varliklar v)
        {
            v.gok = Mal(Ort + "Gok.mat", Shader.Find("CepheArkasi/Gok"), m => { }); v.bulutGolge = AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "bulut_golge.png");
            v.gokler = GokAdlari.Select(q => AssetDatabase.LoadAssetAtPath<Cubemap>($"{Gra}gok_{q}.hdr")).ToArray(); v.gok.SetTexture("_A", v.gokler[0]); v.gok.SetTexture("_B", v.gokler[0]);
            var L = File.ReadAllLines(Gra + "gok_isik.csv").Select(q => q.Split(';')).ToArray(); float F(string q) => float.Parse(q, C); int n = L.Count(q => q[0] == "acik");
            v.gokYon = L.Take(n).Select(q => new Vector3(F(q[1]), F(q[2]), F(q[3])).normalized).ToArray(); v.gokRenk = GokAdlari.SelectMany(g => L.Where(q => q[0] == g)).Select(q => new Color(F(q[4]), F(q[5]), F(q[6]))).ToArray();
            // Güneş halesinin küpte düştüğü yön bulunur; HDRI güneş ışığıyla hizalanır.
            var k = v.gokler[0]; float en = -1f; Vector3 ey = Vector3.forward; int s = k.width;
            foreach (var y in new[] { (CubemapFace.PositiveZ, Vector3.forward, Vector3.right), (CubemapFace.NegativeZ, Vector3.back, Vector3.left), (CubemapFace.PositiveX, Vector3.right, Vector3.back), (CubemapFace.NegativeX, Vector3.left, Vector3.forward) })
            { var px = k.GetPixels(y.Item1); for (int j = 0; j < s; j += 4) for (int i = 0; i < s; i += 4) { var c = px[j * s + i]; float p = c.r + c.g + c.b; if (p > en) { en = p; ey = y.Item2 + y.Item3 * (2f * (i + 0.5f) / s - 1f); } } }
            v.gokKayma = Mathf.Round(Mathf.Atan2(ey.x, ey.z) * Mathf.Rad2Deg / 90f) * 90f; Debug.Log($"HDRI güneş yönü {v.gokKayma:0} derece, parlaklık {en:0.0}");

            var a0 = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline; var o0 = a0 as UniversalRenderPipelineAsset; if (o0 == null) { Debug.LogError("URP ayarı yok"); return; }
            string ay = Ort + "Clamor_URP.asset", ry = Ort + "Clamor_Renderer.asset"; AssetDatabase.DeleteAsset(ay); AssetDatabase.DeleteAsset(ry);
            string kaynak = AssetDatabase.GetAssetPath(o0); if (kaynak.StartsWith(Kok)) kaynak = AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("PC_RPAsset")[0]); o0 = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(kaynak);
            AssetDatabase.CopyAsset(kaynak, ay); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(new SerializedObject(o0).FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue), ry);
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ay); var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ry);
            var sa = new SerializedObject(a); void Y(string ad, System.Action<SerializedProperty> f) { var p = sa.FindProperty(ad); if (p == null) Debug.LogWarning("URP alanı yok: " + ad); else f(p); }
            Y("m_RendererDataList", p => p.GetArrayElementAtIndex(0).objectReferenceValue = r); Y("m_MainLightShadowmapResolution", p => p.intValue = 4096); Y("m_ShadowDistance", p => p.floatValue = 700f); Y("m_ShadowCascadeCount", p => p.intValue = 4); Y("m_SoftShadowsSupported", p => p.boolValue = true); Y("m_SoftShadowQuality", p => p.intValue = 3); Y("m_SupportsLightCookies", p => p.boolValue = true); Y("m_ColorGradingMode", p => p.intValue = 1); Y("m_ColorGradingLutSize", p => p.intValue = 33); Y("m_AdditionalLightsPerObjectLimit", p => p.intValue = 8); Y("m_CascadeBorder", p => p.floatValue = 0.15f);
            sa.ApplyModifiedPropertiesWithoutUndo();
            foreach (var f in r.rendererFeatures) if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
            {
                var sf = new SerializedObject(f); void Z(string ad, float x) { var p = sf.FindProperty("m_Settings." + ad); if (p == null) { Debug.LogWarning("AO alanı yok: " + ad); return; } if (p.propertyType == SerializedPropertyType.Float) p.floatValue = x; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = x > 0f; else p.intValue = (int)x; }
                Z("Intensity", 2.1f); Z("Radius", 1.5f); Z("DirectLightingStrength", 0.35f); Z("Samples", 0f); Z("BlurQuality", 0f); Z("Falloff", 900f); Z("Downsample", 0f); Z("Source", 1f); sf.ApplyModifiedPropertiesWithoutUndo();
            }
            var at = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); at.name = "Atmosfer"; at.passMaterial = Mal(Ort + "Atmosfer.mat", Shader.Find("CepheArkasi/Atmosfer"), m => { }); at.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing; at.fetchColorBuffer = true; at.requirements = ScriptableRenderPassInput.Depth; at.passIndex = 0;
            AssetDatabase.AddObjectToAsset(at, r); r.rendererFeatures.Add(at); var sr = new SerializedObject(r); sr.Update(); var harita = sr.FindProperty("m_RendererFeatureMap"); harita.arraySize = r.rendererFeatures.Count; for (int i = 0; i < r.rendererFeatures.Count; i++) if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(r.rendererFeatures[i], out string _, out long id)) harita.GetArrayElementAtIndex(i).longValue = id; sr.ApplyModifiedPropertiesWithoutUndo();
            r.SetDirty(); EditorUtility.SetDirty(r); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); v.goruntu = a;
        }

        // ---------------- Sahneler ----------------

        static void SahneKur(string ad, Ortak o)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var harita = HaritaKur(ad);
            bool deniz = ad != "sedan";

            var gunes = new GameObject("Güneş").AddComponent<Light>();
            gunes.type = LightType.Directional; gunes.color = ad == "kerc" ? new Color(1f, 0.92f, 0.82f) : new Color(1f, 0.93f, 0.82f); gunes.intensity = 2.4f;
            gunes.shadows = LightShadows.Soft; gunes.shadowStrength = 0.86f;
            gunes.transform.rotation = Quaternion.Euler(ad == "kerc" ? 30f : 38f, ad == "sedan" ? 35f : ad == "kerc" ? 60f : -35f, 0f);
            RenderSettings.sun = gunes;
            RenderSettings.skybox = o.V.gok; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.50f, 0.57f, 0.68f); RenderSettings.ambientEquatorColor = new Color(0.42f, 0.43f, 0.42f); RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.18f); RenderSettings.fog = false;

            KameraKur(o, true);

            var yon = new GameObject("Oyun");
            var y = yon.AddComponent<OyunYoneticisi>();
            y.varliklar = o.V; y.bolum = System.Array.IndexOf(Haritalar, ad); y.veri = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Har}{ad}/{ad}_veri.json");
            y.arazi = harita.GetComponentInChildren<Terrain>(); y.gunes = gunes; y.su = harita.transform.Find("Su").GetComponent<Renderer>();
            y.ot = Mal($"{Har}{ad}/{ad}_Ot.mat", Shader.Find("CepheArkasi/Ot"), m => { m.SetTexture("_Renk", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Har}{ad}/{ad}_renk.jpg")); m.SetTexture("_Ayrinti", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Har}{ad}/{ad}_ayrinti.png")); });
            var ui = yon.AddComponent<UIDocument>(); ui.panelSettings = o.Panel;
            yon.AddComponent<OyunArayuzu>(); yon.AddComponent<Ses>(); yon.AddComponent<GrafikYoneticisi>(); yon.AddComponent<Efektler>(); yon.AddComponent<HavaGorunumu>();
            EditorSceneManager.SaveScene(s, Sah + ad + ".unity");
        }

        static Camera KameraKur(Ortak o, bool oyun)
        {
            var k = new GameObject("Kamera") { tag = "MainCamera" };
            var c = k.AddComponent<Camera>(); c.fieldOfView = 24f; c.nearClipPlane = 1f; c.farClipPlane = 4200f; k.AddComponent<AudioListener>();
            var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            k.transform.SetPositionAndRotation(new Vector3(0f, 760f, -690f), Quaternion.Euler(48f, 0f, 0f));
            if (oyun) k.AddComponent<CepheKamerasi>();
            var v = new GameObject("Görüntü").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = o.Profil;
            return c;
        }

        static void MenuSahnesi(Ortak o)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = KameraKur(o, false); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.07f, 0.08f, 0.06f);
            var g = new GameObject("Menü"); g.AddComponent<UIDocument>().panelSettings = o.Panel;
            var m = g.AddComponent<AnaMenu>(); m.varliklar = o.V;
            m.resimler = Haritalar.Select(h => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ort}menu_{h}.jpg")).ToArray();
            g.AddComponent<Ses>();
            EditorSceneManager.SaveScene(s, Sah + "AnaMenu.unity");
        }

        static GameObject HaritaKur(string ad)
        {
            string d = $"{Har}{ad}/";
            var kok = new GameObject("Harita");

            // Arazi
            string ty = d + ad + "_Arazi.asset"; AssetDatabase.DeleteAsset(ty);
            var td = new TerrainData { heightmapResolution = 2049, alphamapResolution = 16, baseMapResolution = 1024 };
            td.size = new Vector3(1400f, 92f, 1120f);
            var ham = File.ReadAllBytes(d + ad + "_yukseklik.raw"); var h = new float[2049, 2049];
            for (int z = 0, i = 0; z < 2049; z++) for (int x = 0; x < 2049; x++, i += 2) h[z, x] = (ham[i] | (ham[i + 1] << 8)) / 65535f;
            td.SetHeights(0, 0, h);
            AssetDatabase.CreateAsset(td, ty);
            string ky = d + ad + "_Katman.terrainlayer"; AssetDatabase.DeleteAsset(ky);
            var kat = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(d + ad + "_renk.jpg"), tileSize = new Vector2(1400f, 1120f), smoothness = 0f, metallic = 0f, specular = Color.black, smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly };
            AssetDatabase.CreateAsset(kat, ky); td.terrainLayers = new[] { kat };
            var ag = Terrain.CreateTerrainGameObject(td); ag.name = "Arazi"; ag.transform.SetParent(kok.transform); ag.transform.position = new Vector3(-700f, -12f, -420f);
            var t = ag.GetComponent<Terrain>(); t.heightmapPixelError = 2.5f; t.basemapDistance = 20000f; t.drawInstanced = false; t.shadowCastingMode = ShadowCastingMode.On;
            t.materialTemplate = Mal(d + ad + "_Arazi.mat", Shader.Find("CepheArkasi/Arazi"), m =>
            {
                Texture2D T(string q) => AssetDatabase.LoadAssetAtPath<Texture2D>(q); m.SetTexture("_Renk", T(d + ad + "_renk.jpg")); m.SetTexture("_Ayrinti", T(d + ad + "_ayrinti.png")); m.SetTexture("_AO", T(d + ad + "_ao.png"));
                m.SetTexture("_Cim", T(Gra + "ar_cim.png")); m.SetTexture("_Toprak", T(Gra + "ar_toprak.png")); m.SetTexture("_Kum", T(Gra + "ar_kum.png")); m.SetTexture("_Kaya", T(Gra + "ar_kaya.png")); m.SetFloat("_Kabarti", 0.36f); m.enableInstancing = false;
            });
            UfukKur(kok.transform, h, d, ad);

            // Nesneler
            EvleriDuzle(td, d + ad + "_nesne.csv");
            var satirlar = File.ReadAllLines(d + ad + "_nesne.csv").Skip(1).Select(q => q.Split(';')).Where(q => q.Length > 5).ToArray();
            float F(string q) => float.Parse(q, C);
            td.treePrototypes = AgacAdlari.Select(q => new TreePrototype { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Har + "Prefab/" + q + ".prefab") }).ToArray();
            td.RefreshPrototypes();
            var agaclar = new List<TreeInstance>();
            var gruplar = new Dictionary<string, Transform>(); var eksik = new HashSet<string>();
            foreach (var q in satirlar)
            {
                int a = System.Array.IndexOf(AgacAdlari, q[0]);
                if (a >= 0) { agaclar.Add(new TreeInstance { prototypeIndex = a, position = new Vector3((F(q[1]) + 700f) / 1400f, (Oturt(td, h, q[0], F(q[1]), F(q[2]), F(q[3])) + 12f) / 92f, (F(q[3]) + 420f) / 1120f), widthScale = F(q[5]), heightScale = F(q[5]), rotation = F(q[4]) * Mathf.Deg2Rad, color = Color.white, lightmapColor = Color.white }); continue; }
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Har + "Prefab/" + q[0] + ".prefab");
                if (pf == null) { eksik.Add(q[0]); continue; }
                if (!gruplar.TryGetValue(q[0], out var gr)) { gr = new GameObject(q[0]).transform; gr.SetParent(kok.transform); gruplar[q[0]] = gr; }
                var n = (GameObject)PrefabUtility.InstantiatePrefab(pf, gr);
                n.transform.SetPositionAndRotation(new Vector3(F(q[1]), Oturt(td, h, q[0], F(q[1]), F(q[2]), F(q[3])), F(q[3])), Quaternion.Euler(0f, F(q[4]), 0f)); n.transform.localScale = Vector3.one * F(q[5]);
                // Statik birleştirme kapalı: aynı parçalar GPU instancing ile (Resident Drawer) tek seferde çizilir.
                if (!new[] { "gemi", "lst", "zirhli", "bka" }.Contains(q[0]) && !q[0].StartsWith("muhrip")) GameObjectUtility.SetStaticEditorFlags(n, StaticEditorFlags.OccludeeStatic);
            }
            if (eksik.Count > 0) Debug.LogWarning(ad + " eksik parça: " + string.Join(", ", eksik));
            td.SetTreeInstances(agaclar.ToArray(), false);
            t.treeDistance = 4000f; t.treeBillboardDistance = 4000f; t.treeMaximumFullLODCount = 200000; t.treeLODBiasMultiplier = 1f; t.drawTreesAndFoliage = true;

            // Yapılar
            foreach (var y in new[] { ("kopruler", "Kopruler") })
            {
                string yol = d + ad + "_" + y.Item1 + ".fbx"; if (!File.Exists(yol)) continue;
                ModelAyar(yol);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol)); g.name = y.Item2; g.transform.SetParent(kok.transform, false);
            }

            // Su
            var mesh = new Mesh { name = ad + "_su", indexFormat = IndexFormat.UInt32 }; int nx = 300, nz = 240;
            var vv = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[vv.Length]; var nn = new Vector3[vv.Length]; var tg = new Vector4[vv.Length]; var uc = new int[nx * nz * 6];
            for (int z = 0, i = 0; z <= nz; z++) for (int x = 0; x <= nx; x++, i++) { uv[i] = new Vector2(x / (float)nx * 3f - 1f, z / (float)nz * 3f - 1f); vv[i] = new Vector3(-700f + 1400f * uv[i].x, 0f, -420f + 1120f * uv[i].y); nn[i] = Vector3.up; tg[i] = new Vector4(1f, 0f, 0f, 1f); }
            for (int z = 0, i = 0; z < nz; z++) for (int x = 0; x < nx; x++) { int a = z * (nx + 1) + x, b = a + nx + 1; uc[i++] = a; uc[i++] = b; uc[i++] = a + 1; uc[i++] = a + 1; uc[i++] = b; uc[i++] = b + 1; }
            mesh.vertices = vv; mesh.uv = uv; mesh.normals = nn; mesh.tangents = tg; mesh.triangles = uc; mesh.RecalculateBounds();
            string my = d + ad + "_SuMesh.asset"; AssetDatabase.DeleteAsset(my); AssetDatabase.CreateAsset(mesh, my);
            var su = new GameObject("Su"); su.transform.SetParent(kok.transform); su.AddComponent<MeshFilter>().sharedMesh = mesh;
            var sr = su.AddComponent<MeshRenderer>(); sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.sharedMaterial = Mal(d + ad + "_Su.mat", Shader.Find("CepheArkasi/Su"), m => { m.SetTexture("_Harita", AssetDatabase.LoadAssetAtPath<Texture2D>(d + ad + "_su.png")); m.SetTexture("_Harita2", AssetDatabase.LoadAssetAtPath<Texture2D>(d + ad + "_su2.png")); m.SetTexture("_Kopuk", AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "su_kopuk.png")); m.SetTexture("_Kabarti", AssetDatabase.LoadAssetAtPath<Texture2D>(Gra + "su_normal.png")); m.SetFloat("_Dalga", ad == "sedan" ? 0.35f : 1f); m.renderQueue = 3000; });
            return kok;
        }

        static readonly string[] Evler = { "ev", "ts", "iev", "kev", "kilise", "hangar", "ambar" };
        static bool EvMi(string ad) => Evler.Any(e => ad.StartsWith(e));

        /// <summary>Yamaçtaki evler toprağa gömülmesin: evin altı düzlenir, çevresi yumuşak bir şevle araziye bağlanır.</summary>
        static void EvleriDuzle(TerrainData td, string csv)
        {
            float F(string q) => float.Parse(q, C); int R = 2049; var h = td.GetHeights(0, 0, R, R); float mx = 1400f / (R - 1), mz = 1120f / (R - 1); var boy = new Dictionary<string, Bounds>(); int say = 0; float en = 0f;
            foreach (var q in File.ReadAllLines(csv).Skip(1).Select(x => x.Split(';')).Where(x => x.Length > 5 && EvMi(x[0])))
            {
                if (!boy.TryGetValue(q[0], out var b))
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Har + "Prefab/" + q[0] + ".prefab"); if (pf == null) continue; b = new Bounds(); bool ilk = true;
                    foreach (var f in pf.GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null) continue; var w = f.sharedMesh.bounds; foreach (int i in Enumerable.Range(0, 8)) { Vector3 p = f.transform.localToWorldMatrix.MultiplyPoint3x4(w.center + Vector3.Scale(w.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))); if (ilk) { b = new Bounds(p, Vector3.zero); ilk = false; } else b.Encapsulate(p); } }
                    boy[q[0]] = b;
                }
                float o = F(q[5]), x0 = F(q[1]), z0 = F(q[3]); var d = Quaternion.Euler(0f, F(q[4]), 0f); Vector3 c = new Vector3(x0, 0f, z0) + d * new Vector3(b.center.x * o, 0f, b.center.z * o); float ex = Mathf.Min(b.extents.x * o, 24f) + 0.6f, ez = Mathf.Min(b.extents.z * o, 24f) + 0.6f; const float S = 16f;
                float yer = F(q[2]); int ci = Mathf.RoundToInt((c.x + 700f) / mx), cj = Mathf.RoundToInt((c.z + 420f) / mz), r = Mathf.CeilToInt((Mathf.Max(ex, ez) * 1.42f + S) / mx), rz = Mathf.CeilToInt((Mathf.Max(ex, ez) * 1.42f + S) / mz); if (yer < 1.2f) continue;
                float y = (yer + 12f) / 92f; var ters = Quaternion.Inverse(d); say++;
                for (int j = Mathf.Max(0, cj - rz); j <= Mathf.Min(R - 1, cj + rz); j++) for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(R - 1, ci + r); i++)
                {
                    Vector3 p = ters * new Vector3(-700f + i * mx - c.x, 0f, -420f + j * mz - c.z); float u = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - ex), Mathf.Max(0f, Mathf.Abs(p.z) - ez)).magnitude; if (u >= S) continue;
                    float eski = h[j, i]; if (eski * 92f - 12f < 0.6f) continue; en = Mathf.Max(en, Mathf.Abs(eski - y) * 92f * (u <= 0f ? 1f : 0f)); h[j, i] = Mathf.Lerp(y, eski, Mathf.SmoothStep(0f, 1f, u / S));
                }
            }
            td.SetHeights(0, 0, h); Debug.Log($"DÜZLEME {csv}: {say} ev, en büyük düzeltme {en:0.0} m");
        }

        /// <summary>Düzlenen yerdeki ağaç ve eşyayı yeni yüksekliğe indirir ya da kaldırır.</summary>
        static float Oturt(TerrainData td, float[,] eski, string ad, float x, float y, float z)
        {
            if (EvMi(ad)) return y; int i = Mathf.Clamp(Mathf.RoundToInt((x + 700f) / 1400f * 2048f), 0, 2048), j = Mathf.Clamp(Mathf.RoundToInt((z + 420f) / 1120f * 2048f), 0, 2048);
            return y + (td.GetHeight(i, j) - eski[j, i] * 92f);
        }

        /// <summary>Haritanın çevresine aynalanmış uzak arazi: alçak açıda ufuk boş kalmaz.</summary>
        static void UfukKur(Transform kok, float[,] h, string d, string ad)
        {
            int nx = 210, nz = 168; var v = new Vector3[(nx + 1) * (nz + 1)]; var u = new Vector2[v.Length]; var t = new List<int>();
            for (int z = 0, i = 0; z <= nz; z++) for (int x = 0; x <= nx; x++, i++)
            {
                float a = x / (float)nx * 3f - 1f, b = z / (float)nz * 3f - 1f, ma = Mathf.PingPong(a + 2f, 1f), mb = Mathf.PingPong(b + 2f, 1f); ma = a >= 0f && a <= 1f ? a : ma; mb = b >= 0f && b <= 1f ? b : mb;
                float kenar = Mathf.Clamp01(Mathf.Max(Mathf.Max(-a, a - 1f), Mathf.Max(-b, b - 1f)) * 4f); u[i] = new Vector2(a, b); v[i] = new Vector3(-700f + 1400f * a, -12f + 92f * h[Mathf.RoundToInt(mb * 2048f), Mathf.RoundToInt(ma * 2048f)] - 0.25f, -420f + 1120f * b); if (kenar > 0f && v[i].y > 2f) v[i].y *= 1f + 0.12f * kenar;
            }
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { if (x >= nx / 3 && x < nx * 2 / 3 && z >= nz / 3 && z < nz * 2 / 3) continue; int a = z * (nx + 1) + x, b = a + nx + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh { name = ad + "_ufuk", indexFormat = IndexFormat.UInt32 }; m.vertices = v; m.uv = u; m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); string y = d + ad + "_Ufuk.asset"; AssetDatabase.DeleteAsset(y); AssetDatabase.CreateAsset(m, y);
            var g = new GameObject("Ufuk"); g.transform.SetParent(kok); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = Mal(d + ad + "_Ufuk.mat", Shader.Find("CepheArkasi/Ufuk"), q => q.SetTexture("_Renk", AssetDatabase.LoadAssetAtPath<Texture2D>(d + ad + "_renk.jpg")));
        }

        // ---------------- Deneme çekimi ve derleme ----------------

        /// <summary>Kurulu sahnelerden resim çeker: -executeMethod ... ResimCek</summary>
        public static void ResimCek()
        {
            string kl = "Resimler/"; Directory.CreateDirectory(kl);
            foreach (var ad in Haritalar)
            {
                EditorSceneManager.OpenScene(Sah + ad + ".unity");
                var c = Camera.main; var pos = new[] { (new Vector3(0f, 760f, -690f), 48f, 0f, 24f), (new Vector3(150f, 70f, -170f), 28f, 10f, 34f) };
                for (int i = 0; i < pos.Length; i++)
                {
                    c.transform.SetPositionAndRotation(pos[i].Item1, Quaternion.Euler(pos[i].Item2, pos[i].Item3, 0f)); c.fieldOfView = pos[i].Item4;
                    Cek(c, $"{kl}{ad}_{i}.png");
                }
            }
        }

        static void Cek(Camera c, string yol)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt;
            c.Render(); c.Render();
            RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply();
            File.WriteAllBytes(yol, t.EncodeToPNG()); c.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }

        public static void Derle()
        {
            // Ortak proje ayarları derlemeden sonra eski hâline döner.
            string pn = PlayerSettings.productName, cn = PlayerSettings.companyName; bool sp = PlayerSettings.SplashScreen.show; PlayerSettings.productName = "Clamor"; PlayerSettings.companyName = "Clamor"; PlayerSettings.SplashScreen.show = false;
            // Derlemede yalnız oyunun kendi görüntü ayarı kullanılır; sonra ortak ayar geri konur.
            var bizim = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Ort + "Clamor_URP.asset"); int sev = QualitySettings.GetQualityLevel(); var eskiler = new RenderPipelineAsset[QualitySettings.names.Length]; var genel = GraphicsSettings.defaultRenderPipeline;
            for (int i = 0; i < eskiler.Length; i++) { QualitySettings.SetQualityLevel(i, false); eskiler[i] = QualitySettings.renderPipeline; QualitySettings.renderPipeline = bizim; } QualitySettings.SetQualityLevel(sev, false); GraphicsSettings.defaultRenderPipeline = bizim;
            var r = BuildPipeline.BuildPlayer(new[] { "AnaMenu" }.Concat(Haritalar).Select(q => Sah + q + ".unity").ToArray(), "../Oyun/Clamor.exe", BuildTarget.StandaloneWindows64, BuildOptions.None); PlayerSettings.productName = pn; PlayerSettings.companyName = cn; PlayerSettings.SplashScreen.show = sp;
            for (int i = 0; i < eskiler.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = eskiler[i]; } QualitySettings.SetQualityLevel(sev, false); GraphicsSettings.defaultRenderPipeline = genel; AssetDatabase.SaveAssets();
            Debug.Log($"DERLEME {r.summary.result} hata {r.summary.totalErrors} boyut {r.summary.totalSize / 1000000} MB");
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(3);
        }
    }
}
