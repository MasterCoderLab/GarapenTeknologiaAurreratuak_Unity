using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A5: EMP pistola v2 — "Sci-Fi Pistol" (Milin Andrei, CC BY 4.0) Blender-en egokitua (a2_blender: a5_pistola_testurak.py, a5_pistola_emp.py):
    /// HypJo-ren grafitoa, altzairu iluna eta emisio ziana. Inportazioa (testurak, URP Lit materialak birmapatuta), eta PF_EmpPistola_v2
    /// aurrefabrikatua, PF_EmpPistola-ren egitura berarekin (Mutura, izpia, distira, txinpartak, audioa). ORAINDIK EZ DA JOKOAN ERABILTZEN:
    /// PF_EmpPistola ez da ukitzen. Aurrebista / Aplikatu; idenpotentea. Marka: ECL_EMPPISTOLAV2_OK / _ERROR.
    /// </summary>
    public static class EmpPistolaV2Tresna
    {
        private const string Tresna = "EmpPistolaV2Tresna";
        private const string Marka = "ECL_EMPPISTOLAV2";
        internal const string Karpeta = "Assets/_Eclipse/Datuak/Borroka/EmpPistola_v2";
        private const string Fbx = Karpeta + "/SM_EmpPistola_v2.fbx";
        /// <summary>A6: jokoaren pistola (Resources, JokalariArma.PistolaBidea). Lehen Karpeta-n zegoen: tresnak lekuz aldatzen du (GUID bera).</summary>
        internal const string Aurrefab = "Assets/Resources/Borroka/PF_EmpPistola_v2.prefab";
        private const string AurrefabZaharra = Karpeta + "/PF_EmpPistola_v2.prefab";
        private const string Bertsioa = "Bertsioa_2";
        private static readonly string[] Materialak = { "Pistol", "Magazin" };

        /// <summary>Emisioaren intentsitatea (HDR): HypJo-ren neoiaren parekoa, bloom-ik gabe ere irakurgarria.</summary>
        private const float EmisioIntentsitatea = 2.6f;

        [MenuItem("ECLIPSE/Borroka/EMP pistola v2: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Borroka/EMP pistola v2: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "EMP pistola v2 inportatu eta PF_EmpPistola_v2 sortu? (PF_EmpPistola ez da aldatzen)", "Aplikatu", "Utzi"))
            {
                Exekutatu(true);
            }
        }

        public static void BatchEmpPistolaV2()
        {
            EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);
        }

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Aurrefab, "EMP pistola v2 (A5)");
            try
            {
                if (!File.Exists(Fbx))
                {
                    throw new FileNotFoundException($"Ez dago {Fbx}: kopiatu a2_blender/exportaciones/a5_pistola_emp_v1-etik");
                }

                var mats = new Dictionary<string, Material>();
                foreach (string izena in Materialak)
                {
                    TesturakPrestatu(izena, aplikatu, aldaketak);
                    mats[izena] = MaterialaPrestatu(izena, aplikatu, aldaketak);
                }

                ModeloaPrestatu(mats, aplikatu, aldaketak);
                AurrefabrikatuaPrestatu(mats, aplikatu, aldaketak, egiaztapenak);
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

        private static string Testura(string mat, string mota) => $"{Karpeta}/T_EmpPistola_{mat}_{mota}.png";

        private static void TesturakPrestatu(string mat, bool aplikatu, List<string> aldaketak)
        {
            foreach (string mota in new[] { "BaseColor", "Normal", "MetallicSmoothness", "Occlusion", "Emission" })
            {
                TesturaInportatu(Testura(mat, mota), mota == "Normal", mota == "BaseColor" || mota == "Emission", aplikatu, aldaketak);
            }
        }

        /// <summary>PBR testura baten inportazioa (2048, mipmap-ekin): normal-mapa edo ez, sRGB edo lineala. A6: soldaduen fusilak ere erabiltzen du.</summary>
        internal static void TesturaInportatu(string bidea, bool normala, bool srgb, bool aplikatu, List<string> aldaketak)
        {
            var inp = AssetImporter.GetAtPath(bidea) as TextureImporter ?? throw new FileNotFoundException($"Ez da testura: {bidea}");
            TextureImporterType nahiMota = normala ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (inp.textureType == nahiMota && inp.sRGBTexture == srgb && inp.maxTextureSize == 2048 && inp.mipmapEnabled)
            {
                return;
            }

            aldaketak.Add($"Testura-inportazioa: {bidea} ({nahiMota}, sRGB {srgb})");
            if (aplikatu)
            {
                inp.textureType = nahiMota;
                inp.sRGBTexture = srgb;
                inp.maxTextureSize = 2048;
                inp.mipmapEnabled = true;
                inp.SaveAndReimport();
            }
        }

        private static Material MaterialaPrestatu(string mat, bool aplikatu, List<string> aldaketak)
        {
            string bidea = $"{Karpeta}/M_EmpPistola_v2_{mat}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D T(string mota) => AssetDatabase.LoadAssetAtPath<Texture2D>(Testura(mat, mota));
            Color emisioa = Color.white * EmisioIntentsitatea;
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            bool zuzena = m != null && m.shader == lit && m.GetTexture("_BaseMap") == T("BaseColor") && m.GetTexture("_BumpMap") == T("Normal")
                          && m.GetTexture("_MetallicGlossMap") == T("MetallicSmoothness") && m.GetTexture("_OcclusionMap") == T("Occlusion")
                          && m.GetTexture("_EmissionMap") == T("Emission") && m.GetColor("_EmissionColor") == emisioa && m.IsKeywordEnabled("_EMISSION");
            if (zuzena)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea}");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = $"M_EmpPistola_v2_{mat}" };
            m.shader = lit;
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", T("BaseColor"));
            m.SetTexture("_BumpMap", T("Normal"));
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", T("MetallicSmoothness"));
            m.SetFloat("_Smoothness", 1f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_OcclusionMap", T("Occlusion"));
            m.SetFloat("_OcclusionStrength", 1f);
            m.EnableKeyword("_OCCLUSIONMAP");
            m.SetTexture("_EmissionMap", T("Emission"));
            m.SetColor("_EmissionColor", emisioa);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (berria)
            {
                AssetDatabase.CreateAsset(m, bidea);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }

            return m;
        }

        /// <summary>FBX-a: animaziorik, kamerarik eta argirik gabe; FBX-ko materialak (M_EmpPistola_Pistol/Magazin) URP materialetara birmapatuta.</summary>
        private static void ModeloaPrestatu(Dictionary<string, Material> mats, bool aplikatu, List<string> aldaketak)
        {
            ModeloaKonfiguratu(Fbx, Materialak.ToDictionary(n => $"M_EmpPistola_{n}", n => mats[n]), aplikatu, aldaketak);
        }

        /// <summary>Arma-modelo estatiko baten inportazioa: animaziorik, kamerarik eta argirik gabe; FBX-ko materialak URP materialetara birmapatuta.</summary>
        internal static void ModeloaKonfiguratu(string fbx, Dictionary<string, Material> birmapak, bool aplikatu, List<string> aldaketak)
        {
            var inp = (ModelImporter)AssetImporter.GetAtPath(fbx) ?? throw new FileNotFoundException($"Ez da modeloa: {fbx}");
            Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> mapak = inp.GetExternalObjectMap();
            bool mapaOndo = birmapak.All(kv => kv.Value != null && mapak.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), out UnityEngine.Object o) && o == kv.Value);
            if (!inp.importAnimation && !inp.importCameras && !inp.importLights && !inp.isReadable && mapaOndo
                && inp.materialImportMode == ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                return;
            }

            aldaketak.Add($"Modelo-inportazioa: {fbx} (animaziorik gabe, materialak URP-ra birmapatuta)");
            if (!aplikatu)
            {
                return;
            }

            inp.importAnimation = false;
            inp.importCameras = false;
            inp.importLights = false;
            inp.isReadable = false;
            inp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (KeyValuePair<string, Material> kv in birmapak)
            {
                inp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            }

            inp.SaveAndReimport();
        }

        private static void AurrefabrikatuaPrestatu(Dictionary<string, Material> mats, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(AurrefabZaharra) != null && AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab) == null)
            {
                aldaketak.Add($"Lekuz aldatu (GUID bera): {AurrefabZaharra} → {Aurrefab}");
                if (aplikatu)
                {
                    string errorea = AssetDatabase.MoveAsset(AurrefabZaharra, Aurrefab);
                    if (!string.IsNullOrEmpty(errorea))
                    {
                        throw new InvalidOperationException($"Ezin izan da lekuz aldatu: {errorea}");
                    }
                }
            }

            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab);
            if (dagoena != null && dagoena.GetComponent<EmpPistolaBisuala>() != null && dagoena.transform.Find(Bertsioa) != null
                && dagoena.GetComponentsInChildren<Renderer>(true).Where(r => !(r is LineRenderer) && !(r is ParticleSystemRenderer))
                    .SelectMany(r => r.sharedMaterials).All(m => mats.ContainsValue(m)))
            {
                egiaztapenak.Add($"Aurrefabrikatua zuzena: {Aurrefab}");
                return;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "berreraikia")}: {Aurrefab}");
            if (!aplikatu)
            {
                return;
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject("PF_EmpPistola_v2");
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                var eredua = (GameObject)PrefabUtility.InstantiatePrefab(fbx, aurrebista);
                eredua.name = "Eredua";
                eredua.transform.SetParent(erroa.transform, false);

                // Markoa FBX-ko hutsuneetatik: Heldulekua jatorrian, Muturra +Z-n eta gora (+Y). Bestela, errorea (ez asmatu).
                Transform helduleku = eredua.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Heldulekua")
                                      ?? throw new InvalidOperationException("FBX-ak ez du 'Heldulekua' hutsunerik");
                Transform muturHutsa = eredua.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Muturra")
                                       ?? throw new InvalidOperationException("FBX-ak ez du 'Muturra' hutsunerik");
                eredua.transform.localPosition = -erroa.transform.InverseTransformPoint(helduleku.position);
                Vector3 mutur = erroa.transform.InverseTransformPoint(muturHutsa.position);
                if (mutur.z < 0.1f || mutur.y < 0f || Mathf.Abs(mutur.x) > 0.01f)
                {
                    throw new InvalidOperationException($"Muturra ez dago +Z-n: {mutur} (FBX-aren ardatzak egiaztatu)");
                }

                foreach (Renderer r in eredua.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    if (r.sharedMaterials.Any(m => m == null || !mats.ContainsValue(m)))
                    {
                        throw new InvalidOperationException($"{r.name}: materiala ez dago birmapatuta ({string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "null"))})");
                    }
                }

                Material izpia = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Eclipse/Datuak/Borroka/M_Emp_Izpia.mat");
                Material txinpartak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Eclipse/Datuak/Borroka/M_Emp_Txinpartak.mat");
                var soinuak = new Dictionary<string, AudioClip>();
                foreach (string izena in new[] { "SFX_Emp_Tiroa", "SFX_Emp_Hutsik", "SFX_Emp_Birkarga", "SFX_Inpaktua" })
                {
                    // A7: tiro-soinu sendoagoa (_v2, SoX), badago; bestela jatorrizkoa.
                    soinuak[izena] = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Eclipse/Audioa/Borroka/{izena}_v2.wav")
                                     ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Eclipse/Audioa/Borroka/{izena}.wav")
                                     ?? throw new InvalidOperationException($"Soinua falta da: {izena} (BorrokaTresna aplikatu)");
                }

                if (izpia == null || txinpartak == null)
                {
                    throw new InvalidOperationException("M_Emp_Izpia / M_Emp_Txinpartak falta dira (BorrokaTresna aplikatu)");
                }

                BorrokaTresna.PistolaEfektuak(erroa, mutur + Vector3.forward * 0.005f, izpia, txinpartak, soinuak);
                new GameObject(Bertsioa).transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, Aurrefab, out bool gordeta);
                if (!gordeta)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {Aurrefab}");
                }

                Bounds b = new Bounds(erroa.transform.position, Vector3.zero);
                foreach (Renderer r in eredua.GetComponentsInChildren<MeshRenderer>(true))
                {
                    b.Encapsulate(r.bounds);
                }

                int tri = eredua.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
                egiaztapenak.Add($"Gordeta: {Aurrefab}; {tri} triangelu; kutxa {b.size.x:0.000} × {b.size.y:0.000} × {b.size.z:0.000} m; muturra {mutur.x:0.000} {mutur.y:0.000} {mutur.z:0.000}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }
        }
    }
}
