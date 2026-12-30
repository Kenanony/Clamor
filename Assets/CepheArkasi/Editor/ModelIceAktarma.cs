// ModelIceAktarma.cs — Yalnızca Editor-only assembly (.asmdef) içinde yer almalıdır.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CepheArkasi.EditorAraclari
{
    // Yalnızca CepheArkasi/Modeller altındaki FBX modellerini işler.
    public sealed class ModelIceAktarma : AssetPostprocessor
    {
        private const string HedefKlasor = "Assets/CepheArkasi/Modeller/";
        private const string FbxUzantisi = ".fbx";
        private const float MinimumBoyutMetre = 0.2f;
        private const float MaksimumBoyutMetre = 30f;

        private static readonly float[] LodYukseklikleri = { 0.35f, 0.12f, 0.02f };

        private bool HedefFbxMi()
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.StartsWith(HedefKlasor, StringComparison.Ordinal)
                && assetPath.EndsWith(FbxUzantisi, StringComparison.OrdinalIgnoreCase);
        }

        private void OnPreprocessModel()
        {
            if (!HedefFbxMi())
                return;

            // Yalnızca ilk içe aktarmada (.meta yokken) varsayılan ayarları uygula.
            if (!assetImporter.importSettingsMissing)
                return;

            if (assetImporter is not ModelImporter modelImporter)
                return;

            modelImporter.globalScale = 1f;
            modelImporter.useFileScale = true;
            modelImporter.bakeAxisConversion = true;

            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.importAnimation = false;
            modelImporter.animationType = ModelImporterAnimationType.None;

            modelImporter.importNormals = ModelImporterNormals.Import;
            modelImporter.importTangents = ModelImporterTangents.CalculateMikk;

            modelImporter.meshCompression = ModelImporterMeshCompression.Low;
            modelImporter.isReadable = false;
            modelImporter.generateSecondaryUV = false;

            modelImporter.addCollider = false;
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!HedefFbxMi() || root == null)
                return;

            LodGrubunuYapilandir(root);
            OlcekSiniriniKontrolEt(root);
        }

        private static void LodGrubunuYapilandir(GameObject root)
        {
            List<Renderer>[] seviyeRendererlari =
            {
                new List<Renderer>(),
                new List<Renderer>(),
                new List<Renderer>()
            };

            // _LOD0.._LOD2 son ekli alt nesnelerin tüm renderer bileşenlerini grupla.
            Renderer[] tumRendererlar = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < tumRendererlar.Length; i++)
            {
                Renderer renderer = tumRendererlar[i];
                int seviye = LodSeviyesiBul(renderer.transform, root.transform);
                if (seviye >= 0)
                    seviyeRendererlari[seviye].Add(renderer);
            }

            bool mevcutLodGrubuVar = root.TryGetComponent(out LODGroup lodGrubu);
            bool enAzIkiLodVar = seviyeRendererlari[0].Count > 0 && seviyeRendererlari[1].Count > 0;

            if (enAzIkiLodVar)
            {
                if (!mevcutLodGrubuVar)
                    lodGrubu = root.AddComponent<LODGroup>();

                var lodlar = new List<LOD>(3)
                {
                    new LOD(LodYukseklikleri[0], seviyeRendererlari[0].ToArray()),
                    new LOD(LodYukseklikleri[1], seviyeRendererlari[1].ToArray())
                };

                if (seviyeRendererlari[2].Count > 0)
                    lodlar.Add(new LOD(LodYukseklikleri[2], seviyeRendererlari[2].ToArray()));

                lodGrubu.SetLODs(lodlar.ToArray());
                lodGrubu.RecalculateBounds();
                return;
            }

            // Unity zaten bir LODGroup eklediyse geçiş yüksekliklerini yeniden yapılandır.
            if (mevcutLodGrubuVar)
            {
                LOD[] mevcutLodlar = lodGrubu.GetLODs();
                if (mevcutLodlar.Length == 0)
                    return;

                for (int i = 0; i < mevcutLodlar.Length; i++)
                {
                    if (i < LodYukseklikleri.Length)
                    {
                        mevcutLodlar[i].screenRelativeTransitionHeight = LodYukseklikleri[i];
                    }
                    else
                    {
                        float oncekiYukseklik = mevcutLodlar[i - 1].screenRelativeTransitionHeight;
                        mevcutLodlar[i].screenRelativeTransitionHeight =
                            Mathf.Min(mevcutLodlar[i].screenRelativeTransitionHeight, oncekiYukseklik * 0.5f);
                    }
                }

                lodGrubu.SetLODs(mevcutLodlar);
                lodGrubu.RecalculateBounds();
            }
        }

        private static int LodSeviyesiBul(Transform hedef, Transform kok)
        {
            Transform mevcut = hedef;
            while (mevcut != null && mevcut != kok)
            {
                string ad = mevcut.name;
                if (ad.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase))
                    return 0;
                if (ad.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase))
                    return 1;
                if (ad.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase))
                    return 2;

                mevcut = mevcut.parent;
            }

            return -1;
        }

        private void OlcekSiniriniKontrolEt(GameObject root)
        {
            Bounds toplamSinir = default;
            bool sinirVar = false;

            // İçe aktarma sırasında Renderer.bounds yerine mesh sınırlarını dünya uzayına taşı.
            MeshFilter[] meshFiltreleri = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < meshFiltreleri.Length; i++)
            {
                Mesh mesh = meshFiltreleri[i].sharedMesh;
                if (mesh == null)
                    continue;

                SinirlariGenislet(ref toplamSinir, ref sinirVar, mesh.bounds, meshFiltreleri[i].transform.localToWorldMatrix);
            }

            SkinnedMeshRenderer[] skinnedRendererlar = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRendererlar.Length; i++)
            {
                Mesh mesh = skinnedRendererlar[i].sharedMesh;
                if (mesh == null)
                    continue;

                SinirlariGenislet(ref toplamSinir, ref sinirVar, mesh.bounds, skinnedRendererlar[i].transform.localToWorldMatrix);
            }

            if (!sinirVar)
                return;

            Vector3 boyut = toplamSinir.size;
            float enUzunEksen = Mathf.Max(boyut.x, Mathf.Max(boyut.y, boyut.z));

            if (enUzunEksen > MaksimumBoyutMetre || enUzunEksen < MinimumBoyutMetre)
            {
                Debug.LogWarning(
                    $"Modelde ölçek hatası olabilir ({enUzunEksen:F2} m): {assetPath} " +
                    $"(beklenen en uzun eksen aralığı: {MinimumBoyutMetre:F1} m - {MaksimumBoyutMetre:F0} m).");
            }
        }

        private static void SinirlariGenislet(ref Bounds toplamSinir, ref bool sinirVar, Bounds yerelSinir, Matrix4x4 matris)
        {
            Vector3 merkez = yerelSinir.center;
            Vector3 yariBoyut = yerelSinir.extents;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 yerelKose = merkez + new Vector3(yariBoyut.x * x, yariBoyut.y * y, yariBoyut.z * z);
                        Vector3 dunyaKose = matris.MultiplyPoint3x4(yerelKose);

                        if (!sinirVar)
                        {
                            toplamSinir = new Bounds(dunyaKose, Vector3.zero);
                            sinirVar = true;
                        }
                        else
                        {
                            toplamSinir.Encapsulate(dunyaKose);
                        }
                    }
                }
            }
        }
    }
}
