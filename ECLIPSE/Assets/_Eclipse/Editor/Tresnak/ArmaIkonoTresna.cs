using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A9: inbentarioaren eta HUD-aren arma-ikonoak, benetako ereduetatik (EMP pistola v2 eta fusila, biak CC BY 4.0): alboko errenderra
    /// kamera ortografikoarekin, bi atzealdetan (beltza eta zuria) alfa zehatza lortzeko, eta irudi monokromo bat (itzalekin) Sprite gisa
    /// Resources/Hud-en. Interfazeak kolorea ematen dio (aktiboa ziana, blokeatua grisa). Aurrebista / Aplikatu; idenpotentea (bertsio-marka
    /// PNG-aren izenean ez, fitxategi-zerrendan). Marka: ECL_ARMAIKONOAK_OK / _ERROR.
    /// </summary>
    public static class ArmaIkonoTresna
    {
        private const string Tresna = "ArmaIkonoTresna";
        private const string Marka = "ECL_ARMAIKONOAK";
        internal const string Karpeta = "Assets/Resources/Hud";
        private const int Zabalera = 512;
        private const int Altuera = 192;

        private static readonly (string Aurrefab, string Ikonoa)[] Armak =
        {
            ("Assets/Resources/Borroka/PF_EmpPistola_v2.prefab", "T_Ikonoa_EmpPistola"),
            (FusilaTresna.Aurrefab, "T_Ikonoa_Fusila"),
        };

        [MenuItem("ECLIPSE/Hud/Arma-ikonoak: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false, false);

        [MenuItem("ECLIPSE/Hud/Arma-ikonoak: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Arma-ikonoak errendatu (Resources/Hud)? Irekitako eszena ez da aldatzen.", "Aplikatu", "Utzi"))
            {
                Exekutatu(true, false);
            }
        }

        /// <summary>Batchmode: aurrebista; -eclipseAplikatu-rekin, aplikatu; -eclipseBerriro-rekin, ikonoak berriro errendatu.</summary>
        public static void BatchArmaIkonoak()
        {
            string[] a = Environment.GetCommandLineArgs();
            EditorApplication.Exit(Exekutatu(a.Contains("-eclipseAplikatu"), a.Contains("-eclipseBerriro")) ? 0 : 1);
        }

        private static bool Exekutatu(bool aplikatu, bool berriro)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Arma-ikonoak (A9)");
            try
            {
                foreach ((string aurrefab, string ikonoa) in Armak)
                {
                    string bidea = $"{Karpeta}/{ikonoa}.png";
                    var eredua = AssetDatabase.LoadAssetAtPath<GameObject>(aurrefab) ?? throw new FileNotFoundException($"Ez dago {aurrefab}");
                    bool badago = File.Exists(bidea);
                    if (badago && !berriro)
                    {
                        SpriteInportazioa(bidea, aplikatu, aldaketak);
                        egiaztapenak.Add($"Ikonoa badago: {bidea}");
                        continue;
                    }

                    aldaketak.Add($"Ikonoa {(badago ? "berriro errendatua" : "berria")}: {bidea} ({aurrefab})");
                    if (!aplikatu)
                    {
                        continue;
                    }

                    Directory.CreateDirectory(Karpeta);
                    string emaitza = Errendatu(eredua, bidea);
                    AssetDatabase.ImportAsset(bidea, ImportAssetOptions.ForceUpdate);
                    SpriteInportazioa(bidea, true, aldaketak);
                    egiaztapenak.Add($"{bidea}: {emaitza}");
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

        private static void SpriteInportazioa(string bidea, bool aplikatu, List<string> aldaketak)
        {
            var inp = AssetImporter.GetAtPath(bidea) as TextureImporter;
            if (inp == null || (inp.textureType == TextureImporterType.Sprite && inp.alphaIsTransparency && !inp.mipmapEnabled && inp.wrapMode == TextureWrapMode.Clamp))
            {
                return;
            }

            aldaketak.Add($"Sprite-inportazioa: {bidea}");
            if (aplikatu)
            {
                inp.textureType = TextureImporterType.Sprite;
                inp.spriteImportMode = SpriteImportMode.Single;
                inp.alphaIsTransparency = true;
                inp.mipmapEnabled = false;
                inp.wrapMode = TextureWrapMode.Clamp;
                inp.textureCompression = TextureImporterCompression.Uncompressed;
                inp.SaveAndReimport();
            }
        }

        /// <summary>Eszena huts batean (gorde gabe) errendatu: alboko bista, argi zuzen bat eta giro-argia. Itzultzen du: pixel opakuen kopurua.</summary>
        private static string Errendatu(GameObject aurrefab, string irteera)
        {
            string aurrekoa = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                throw new OperationCanceledException("Irekitako eszena gorde gabe dago.");
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderTexture rt = null;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
                var argia = new GameObject("Argia").AddComponent<Light>();
                argia.type = LightType.Directional;
                argia.intensity = 1.3f;
                argia.transform.rotation = Quaternion.Euler(35f, -120f, 0f);

                var instantzia = (GameObject)PrefabUtility.InstantiatePrefab(aurrefab);
                // Armaren efektuak (su-ahoko distira, audioa) itzalita: ikonoan eredua bakarrik.
                foreach (Behaviour b in instantzia.GetComponentsInChildren<Behaviour>(true).Where(b => b is Light || b is AudioSource))
                {
                    b.enabled = false;
                }

                var mugak = new Bounds(instantzia.transform.position, Vector3.zero);
                foreach (MeshRenderer r in instantzia.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mugak.Encapsulate(r.bounds);
                }

                // Alboko bista: kamera +X-n, -X-ra begira; kanoia (+Z) eskuinera.
                var kameraObj = new GameObject("Kamera");
                Camera kamera = kameraObj.AddComponent<Camera>();
                kamera.orthographic = true;
                float aspektua = (float)Zabalera / Altuera;
                kamera.orthographicSize = Mathf.Max(mugak.extents.y, mugak.extents.z / aspektua) * 1.08f;
                kamera.transform.SetPositionAndRotation(mugak.center + Vector3.right * 5f, Quaternion.LookRotation(Vector3.left, Vector3.up));
                kamera.nearClipPlane = 0.1f;
                kamera.farClipPlane = 20f;
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.allowHDR = false;
                kamera.allowMSAA = true;

                rt = new RenderTexture(Zabalera * 2, Altuera * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                kamera.targetTexture = rt;
                Color[] beltza = Irakurri(kamera, rt, Color.black);
                Color[] zuria = Irakurri(kamera, rt, Color.white);

                // Alfa = 1 − (zuria − beltza); kolorea = beltza / alfa. Ikonoa: argitasunaren araberako gris-zuria (itzalak bai, kolorerik ez).
                int w = rt.width, h = rt.height;
                var handia = new Color[w * h];
                int opakuak = 0;
                for (int i = 0; i < handia.Length; i++)
                {
                    float alfa = Mathf.Clamp01(1f - (zuria[i].grayscale - beltza[i].grayscale));
                    if (alfa < 0.02f)
                    {
                        handia[i] = Color.clear;
                        continue;
                    }

                    opakuak++;
                    float argitasuna = Mathf.Clamp01(beltza[i].grayscale / alfa);
                    float g = Mathf.Lerp(0.5f, 1f, Mathf.Pow(argitasuna, 0.6f));
                    handia[i] = new Color(g, g, g, alfa);
                }

                // Laginketa erdira (antialiasing gehigarria).
                var txikia = new Texture2D(Zabalera, Altuera, TextureFormat.RGBA32, false);
                var pixelak = new Color[Zabalera * Altuera];
                for (int y = 0; y < Altuera; y++)
                {
                    for (int x = 0; x < Zabalera; x++)
                    {
                        Color a = handia[2 * y * w + 2 * x], b = handia[2 * y * w + 2 * x + 1], c = handia[(2 * y + 1) * w + 2 * x], d = handia[(2 * y + 1) * w + 2 * x + 1];
                        float alfa = (a.a + b.a + c.a + d.a) * 0.25f;
                        float g = alfa > 0f ? (a.r * a.a + b.r * b.a + c.r * c.a + d.r * d.a) / (alfa * 4f) : 0f;
                        pixelak[y * Zabalera + x] = new Color(g, g, g, alfa);
                    }
                }

                txikia.SetPixels(pixelak);
                txikia.Apply();
                File.WriteAllBytes(irteera, txikia.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(txikia);
                return $"{Zabalera}×{Altuera}, {opakuak * 100f / handia.Length:0.0} % opakua, mugak {mugak.size.x:0.00}×{mugak.size.y:0.00}×{mugak.size.z:0.00} m";
            }
            finally
            {
                if (rt != null)
                {
                    RenderTexture.active = null;
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!string.IsNullOrEmpty(aurrekoa) && File.Exists(aurrekoa))
                {
                    EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
                }
            }
        }

        private static Color[] Irakurri(Camera kamera, RenderTexture rt, Color atzealdea)
        {
            kamera.backgroundColor = atzealdea;
            kamera.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            Color[] p = t.GetPixels();
            UnityEngine.Object.DestroyImmediate(t);
            return p;
        }
    }
}
