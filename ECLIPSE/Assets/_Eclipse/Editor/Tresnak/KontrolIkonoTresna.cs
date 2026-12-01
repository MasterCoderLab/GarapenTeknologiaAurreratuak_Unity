using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Sarrera;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A13.1: kontrol-ikonoen inportazioa (Assets/Resources/Kontrolak/*.png, a13_glifoak.py-k sortuak: PlayStation-en glifo propioak,
    /// sagua eta tekla). Sprite gisa, alfa gardentasunarekin, konprimitu gabe eta mipmap-ekin (HUD-ean txiki marrazten dira); teklaren
    /// azalak 9 zatiko ertza du. Egiaztatzen du KontrolLogika-k erabiltzen dituen glifo guztiak daudela.
    /// Aurrebista / Aplikatu; idenpotentea. Marka: ECL_KONTROLIKONOAK_OK / _ERROR.
    /// </summary>
    public static class KontrolIkonoTresna
    {
        private const string Tresna = "KontrolIkonoTresna";
        private const string Marka = "ECL_KONTROLIKONOAK";
        internal const string Karpeta = "Assets/Resources/Kontrolak";

        /// <summary>Teklaren azalaren ertza (pixeletan, 96×96 irudian).</summary>
        private const float TeklaErtza = 28f;

        [MenuItem("ECLIPSE/Kontrolak/Ikonoak: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Kontrolak/Ikonoak: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        /// <summary>Pipeline-tik: aurrebista (false) edo aplikatu (true). Itzultzen du: aldaketa-kopurua (-1 errorea).</summary>
        public static int Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Kontrol-ikonoak (A13.1)");
            try
            {
                if (!Directory.Exists(Karpeta))
                {
                    throw new DirectoryNotFoundException($"Ez dago {Karpeta}: lehenik a13_glifoak.py exekutatu.");
                }

                string[] fitxategiak = Directory.GetFiles(Karpeta, "*.png").Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToArray();
                foreach (string bidea in fitxategiak)
                {
                    Inportazioa(bidea, aplikatu, aldaketak);
                }

                // Glifo guztiak: taulako bide guztiek irudia dute (teklatuko teklek izan ezik, testuz marrazten baitira).
                var izenak = new HashSet<string>(fitxategiak.Select(Path.GetFileNameWithoutExtension));
                var faltak = new List<string>();
                foreach (EkintzaDef def in KontrolTaula.Definizioak)
                {
                    foreach (string b in KontrolTaula.Bideak(def))
                    {
                        if (KontrolLogika.TeklaIzena(b) != null)
                        {
                            continue;
                        }

                        string g = KontrolLogika.Glifoa(b);
                        if (g == null || !izenak.Contains(g))
                        {
                            faltak.Add($"{def.Ekintza}: {b} → {g ?? "gliforik ez"}");
                        }
                    }
                }

                if (!izenak.Contains(KontrolIkonoak.Tekla))
                {
                    faltak.Add("tekla.png");
                }

                egiaztapenak.Add($"{fitxategiak.Length} irudi; falta direnak: {(faltak.Count == 0 ? "0" : string.Join("; ", faltak))}");
                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                if (faltak.Count > 0)
                {
                    informea.AmaituErrorearekin($"{faltak.Count} glifo falta dira");
                    return -1;
                }

                informea.AmaituOndo($"{aldaketak.Count} aldaketa, {fitxategiak.Length} irudi");
                return aldaketak.Count;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return -1;
            }
        }

        private static void Inportazioa(string bidea, bool aplikatu, List<string> aldaketak)
        {
            var inp = AssetImporter.GetAtPath(bidea) as TextureImporter;
            if (inp == null)
            {
                aldaketak.Add($"Inportatu gabe (AssetDatabase.Refresh behar da): {bidea}");
                if (aplikatu)
                {
                    AssetDatabase.ImportAsset(bidea, ImportAssetOptions.ForceUpdate);
                    inp = AssetImporter.GetAtPath(bidea) as TextureImporter;
                }

                if (inp == null)
                {
                    return;
                }
            }

            bool tekla = Path.GetFileNameWithoutExtension(bidea) == KontrolIkonoak.Tekla;
            Vector4 ertza = tekla ? new Vector4(TeklaErtza, TeklaErtza, TeklaErtza, TeklaErtza) : Vector4.zero;
            bool ondo = inp.textureType == TextureImporterType.Sprite && inp.spriteImportMode == SpriteImportMode.Single && inp.alphaIsTransparency
                        && inp.mipmapEnabled && inp.wrapMode == TextureWrapMode.Clamp && inp.textureCompression == TextureImporterCompression.Uncompressed
                        && inp.filterMode == FilterMode.Bilinear && inp.maxTextureSize == 256 && inp.spriteBorder == ertza && inp.sRGBTexture;
            if (ondo)
            {
                return;
            }

            aldaketak.Add($"Sprite-inportazioa{(tekla ? " (9 zati)" : string.Empty)}: {bidea}");
            if (!aplikatu)
            {
                return;
            }

            inp.textureType = TextureImporterType.Sprite;
            inp.spriteImportMode = SpriteImportMode.Single;
            inp.alphaIsTransparency = true;
            inp.mipmapEnabled = true;
            inp.wrapMode = TextureWrapMode.Clamp;
            inp.textureCompression = TextureImporterCompression.Uncompressed;
            inp.filterMode = FilterMode.Bilinear;
            inp.maxTextureSize = 256;
            inp.sRGBTexture = true;
            inp.spriteBorder = ertza;
            inp.SaveAndReimport();
        }
    }
}
