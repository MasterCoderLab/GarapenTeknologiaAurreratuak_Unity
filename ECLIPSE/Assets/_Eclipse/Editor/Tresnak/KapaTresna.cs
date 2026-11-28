using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Jokalaria;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: HypJo-ren kapa eta txanoa (diseinu propioa: a11_20261127/scripts/a11_kapa.py). FBX-a inportatu (animaziorik gabe), URP
    /// materialak (ehun iluna), lotura-desplazamenduak T-posean (HypJo-ren FBX-a eta kaparena marko berean: kaparen erroa bularreko
    /// hezurrarekiko, txanoa buruarekiko) eta Resources/Jokalaria/PF_Kapa (JokalariKapa konfiguratuta). HypJo-ren FBX-a eta rig-a ez dira
    /// ukitzen. Aurrebista / Aplikatu; idenpotentea. Marka: ECL_KAPATRESNA_OK / _ERROR.
    /// </summary>
    public static class KapaTresna
    {
        private const string Tresna = "KapaTresna";
        private const string Marka = "ECL_KAPATRESNA";
        internal const string Karpeta = "Assets/_Eclipse/Datuak/Jokalaria/Kapa";
        private const string Fbx = Karpeta + "/Kapa_ECLIPSE_v2.fbx";
        private const string HypJoFbx = "Assets/ThirdParty/HypJo_Cyborg/Cyborg_ECLIPSE_v2_RigMixamo65_Tpose.fbx";
        // A11 (28/11): kapa erretiratuta; aurrefabrikatua Resources-etik kanpo (ez da build-ean sartzen), babeskopia gisa.
        internal const string Aurrefab = "Assets/_Eclipse/Prefabak/A11/Baztertuak/PF_Kapa.prefab";

        [MenuItem("ECLIPSE/Jokalaria/Kapa eta txanoa: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Jokalaria/Kapa eta txanoa: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static void BatchKapa() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Aurrefab, "Kapa eta txanoa (A11)");
            try
            {
                if (!File.Exists(Fbx))
                {
                    throw new FileNotFoundException($"Ez dago {Fbx}");
                }

                var mats = new Dictionary<string, Material>
                {
                    ["M_Kapa"] = BorrokaTresna.LitMateriala("M_Kapa", new Color(0.055f, 0.058f, 0.064f), 0f, 0.14f, null, aplikatu, aldaketak, Karpeta),
                    ["M_Kapa_Ikurra"] = BorrokaTresna.LitMateriala("M_Kapa_Ikurra", new Color(0.5f, 0.52f, 0.55f), 0.1f, 0.3f, null, aplikatu, aldaketak, Karpeta),
                    ["M_Txanoa"] = BorrokaTresna.LitMateriala("M_Txanoa", new Color(0.048f, 0.05f, 0.056f), 0f, 0.12f, null, aplikatu, aldaketak, Karpeta),
                };
                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                var inp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
                Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> mapak = inp.GetExternalObjectMap();
                bool mapaOndo = mats.All(kv => kv.Value != null && mapak.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), out UnityEngine.Object o) && o == kv.Value);
                // Generic avatarrik gabe: "None"-k skinning-a galtzen du (malla estatikoa); Generic-ek SkinnedMeshRenderer eta hezurrak mantentzen ditu.
                if (inp.importAnimation || inp.animationType != ModelImporterAnimationType.Generic || inp.avatarSetup != ModelImporterAvatarSetup.NoAvatar || !mapaOndo)
                {
                    aldaketak.Add($"Modelo-inportazioa: {Fbx} (animaziorik gabe, materialak URP-ra)");
                    if (aplikatu)
                    {
                        inp.importAnimation = false;
                        inp.animationType = ModelImporterAnimationType.Generic;
                        inp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                        inp.importCameras = false;
                        inp.importLights = false;
                        foreach (KeyValuePair<string, Material> kv in mats)
                        {
                            inp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                        }

                        inp.SaveAndReimport();
                    }
                }

                if (!aplikatu && aldaketak.Count > 0)
                {
                    aldaketak.Add($"Aurrefabrikatua: {Aurrefab} (inportazioaren ondoren)");
                }
                else
                {
                    AurrefabrikatuaPrestatu(aplikatu, aldaketak, egiaztapenak);
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return true;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }

        private static void AurrefabrikatuaPrestatu(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                // Bi ereduak jatorrian, T-posean (marko bera): desplazamenduak kalkulatzeko.
                var hypjo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HypJoFbx), aurrebista);
                Animator an = hypjo.GetComponent<Animator>() ?? throw new InvalidDataException("HypJo-k ez du Animator-ik");
                Transform bularra = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
                Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
                var kapaEredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx), aurrebista);
                PrefabUtility.UnpackPrefabInstance(kapaEredua, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Transform[] guztiak = kapaEredua.GetComponentsInChildren<Transform>(true);
                Transform erroa = guztiak.FirstOrDefault(t => t.name == "Kapa_Erroa") ?? throw new InvalidDataException("Kapa_Erroa falta da");
                Transform txanoa = guztiak.FirstOrDefault(t => t.name == "SM_Txanoa") ?? throw new InvalidDataException("SM_Txanoa falta da");
                SkinnedMeshRenderer smr = kapaEredua.GetComponentInChildren<SkinnedMeshRenderer>() ?? throw new InvalidDataException("SM_Kapa (Skinned) falta da");
                Vector3 kapaLekua = bularra.InverseTransformPoint(erroa.position);
                Quaternion kapaBira = Quaternion.Inverse(bularra.rotation) * erroa.rotation;
                Vector3 txanoLekua = burua.InverseTransformPoint(txanoa.position);
                Quaternion txanoBira = Quaternion.Inverse(burua.rotation) * txanoa.rotation;
                Transform[] hezurrak = guztiak.Where(t => t.name.StartsWith("Kapa_", StringComparison.Ordinal) && t != erroa).ToArray();
                egiaztapenak.Add($"Kapa: erroa bularretik {kapaLekua:F3}, {hezurrak.Length} hezur, {smr.sharedMesh.triangles.Length / 3} triangelu; txanoa burutik {txanoLekua:F3}");
                egiaztapenak.Add($"Materialak: kapa [{string.Join(", ", smr.sharedMaterials.Select(m => m != null ? m.name : "NULL"))}], txanoa [{string.Join(", ", txanoa.GetComponent<Renderer>().sharedMaterials.Select(m => m != null ? m.name : "NULL"))}]");
                string sinadura = $"v2|{Sin(kapaLekua)}|{Sin(txanoLekua)}|{hezurrak.Length}|{smr.sharedMesh.name}";
                var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab);
                Transform markaZaharra = dagoena != null ? dagoena.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Sinadura_", StringComparison.Ordinal)) : null;
                if (markaZaharra != null && markaZaharra.name == "Sinadura_" + sinadura)
                {
                    egiaztapenak.Add($"{Aurrefab}: eguneratuta");
                    return;
                }

                aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "eguneratua")}: {Aurrefab}");
                if (!aplikatu)
                {
                    return;
                }

                foreach (Animator hutsa in kapaEredua.GetComponentsInChildren<Animator>(true))
                {
                    UnityEngine.Object.DestroyImmediate(hutsa);
                }

                smr.updateWhenOffscreen = true;
                smr.rootBone = erroa;
                kapaEredua.name = "PF_Kapa";
                kapaEredua.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var kapa = kapaEredua.AddComponent<JokalariKapa>();
                kapa.Konfiguratu(kapaLekua, kapaBira, txanoLekua, txanoBira, erroa, txanoa, hezurrak);
                new GameObject("Sinadura_" + sinadura) { tag = "EditorOnly" }.transform.SetParent(kapaEredua.transform, false);
                AtrezzoPiezak.KarpetaZiurtatu(System.IO.Path.GetDirectoryName(Aurrefab).Replace('\\', '/'));
                PrefabUtility.SaveAsPrefabAsset(kapaEredua, Aurrefab, out bool gordeta);
                if (!gordeta)
                {
                    throw new IOException($"Ezin izan da gorde {Aurrefab}");
                }

                egiaztapenak.Add($"Gordeta: {Aurrefab}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }
        }

        private static string Sin(Vector3 v) => $"{Mathf.RoundToInt(v.x * 1000)},{Mathf.RoundToInt(v.y * 1000)},{Mathf.RoundToInt(v.z * 1000)}";
    }
}
