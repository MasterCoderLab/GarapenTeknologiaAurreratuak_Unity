using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A14.4: kasko-argiaren cookie-a (testura propioa, prozedurala eta determinista): erdigune leuna, gorputz zabala, islatzailearen
    /// eraztun ahula eta ertz leuna, inperfekzio txiki batzuekin (ildo erradialak) argi-sorta naturalagoa izateko. Resources/Argiak-en
    /// (JokalariArgia-k runtime-n kargatzen du). Inportazioa: lineala, Clamp, alfa grisetik (URP-k edozein testura onartzen du cookie gisa). Aurrebista lehenetsita; aplikatu idenpotentea.
    /// Txostena docs/qa/tresnak. Marka: ECL_KASKOARGITRESNA_OK / _ERROR.
    /// </summary>
    public static class KaskoArgiTresna
    {
        private const string Tresna = "KaskoArgiTresna";
        private const string Marka = "ECL_KASKOARGITRESNA";
        private const string Karpeta = "Assets/Resources/Argiak";
        private const string Bidea = Karpeta + "/T_KaskoArgia_Cookie.png";
        private const int Tamaina = 256;

        [MenuItem("ECLIPSE/Argiak/Kasko-argiaren cookie-a: aurrebista")]
        private static void MenuAurrebista() => Debug.Log(Exekutatu(false));

        [MenuItem("ECLIPSE/Argiak/Kasko-argiaren cookie-a: aplikatu")]
        private static void MenuAplikatu() => Debug.Log(Exekutatu(true));

        /// <summary>Profil erradiala (r = 0 erdian, 1 ertzean) eta angelua (radianak): 0…1.</summary>
        public static float Profila(float r, float angelua)
        {
            if (r >= 1f)
            {
                return 0f;
            }

            float erdigunea = Mathf.Exp(-(r / 0.3f) * (r / 0.3f));
            float gorputza = 0.5f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.98f, r)));
            float eraztuna = 0.1f * Mathf.Exp(-((r - 0.62f) / 0.05f) * ((r - 0.62f) / 0.05f));
            float ertza = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 1f, r));
            // Inperfekzioak: islatzailearen ildo erradial leunak (± % 3), argi-sortaren kanpoaldean bakarrik (erdigunean izarrik ez).
            float ildoak = 1f + 0.03f * Mathf.Sin(angelua * 13f + r * 5f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.65f, r));
            return Mathf.Clamp01((Mathf.Max(erdigunea, gorputza) + eraztuna) * ertza * ildoak);
        }

        public static string Exekutatu(bool aplikatu)
        {
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Kasko-argiaren cookie-a (A14.4)");
            var aldaketak = new List<string>();
            try
            {
                var t = new Texture2D(Tamaina, Tamaina, TextureFormat.RGBA32, false, true);
                var pixelak = new Color32[Tamaina * Tamaina];
                double batura = 0;
                for (int y = 0; y < Tamaina; y++)
                {
                    for (int x = 0; x < Tamaina; x++)
                    {
                        float u = (x + 0.5f) / Tamaina * 2f - 1f, v = (y + 0.5f) / Tamaina * 2f - 1f;
                        float r = Mathf.Sqrt(u * u + v * v);
                        float b = Profila(r, Mathf.Atan2(v, u));
                        batura += b;
                        byte k = (byte)Mathf.RoundToInt(b * 255f);
                        pixelak[y * Tamaina + x] = new Color32(k, k, k, k);
                    }
                }

                t.SetPixels32(pixelak);
                t.Apply();
                byte[] png = t.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(t);
                string fitxategia = Path.Combine(Directory.GetCurrentDirectory(), Bidea);
                bool berdina = File.Exists(fitxategia) && File.ReadAllBytes(fitxategia).SequenceEqual(png);
                if (!berdina)
                {
                    aldaketak.Add($"{Bidea}: {(File.Exists(fitxategia) ? "eguneratu" : "berria")} ({png.Length} byte, batez bestekoa {batura / (Tamaina * Tamaina):0.000})");
                    if (aplikatu)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(fitxategia));
                        File.WriteAllBytes(fitxategia, png);
                        AssetDatabase.ImportAsset(Bidea, ImportAssetOptions.ForceSynchronousImport);
                    }
                }

                var inportatzailea = AssetImporter.GetAtPath(Bidea) as TextureImporter;
                if (inportatzailea != null || !aplikatu)
                {
                    if (inportatzailea == null)
                    {
                        aldaketak.Add($"{Bidea}: inportazioa Cookie/Spot/Clamp (fitxategia sortu ondoren)");
                    }
                    else
                    {
                        // URP: edozein testura erabil daiteke cookie gisa (Clamp); datu linealak (sRGB ez), alfa grisetik, mipmap-ekin.
                        bool ondo = inportatzailea.textureType == TextureImporterType.Default && !inportatzailea.sRGBTexture
                                    && inportatzailea.wrapMode == TextureWrapMode.Clamp && inportatzailea.alphaSource == TextureImporterAlphaSource.FromGrayScale
                                    && inportatzailea.mipmapEnabled;
                        if (!ondo)
                        {
                            aldaketak.Add($"{Bidea}: inportazioa → lineala, Clamp, alfa grisetik, mipmap");
                            if (aplikatu)
                            {
                                inportatzailea.textureType = TextureImporterType.Default;
                                inportatzailea.sRGBTexture = false;
                                inportatzailea.wrapMode = TextureWrapMode.Clamp;
                                inportatzailea.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                                inportatzailea.mipmapEnabled = true;
                                inportatzailea.SaveAndReimport();
                            }
                        }
                    }
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak);
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }
    }
}
