using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11.11: TextMeshPro letra-tipoak (SDF, dinamikoak) interfaze berrietarako (artxiboa, dokumentuak): Montserrat (izenburuak) eta Source Code
    /// Pro (testua eta datuak), OFL-1.1; DejaVu Sans ordezko gisa (ikurrak: ►, ■, ●, ✓, ♥, ▲...; Bitstream Vera lizentzia). Iturriak
    /// Datuak/Letrak-en (lizentziekin); TMP aktiboak Resources/Letrak-en (runtime-n kargatzeko). Aurrebista / Aplikatu; idenpotentea.
    /// Marka: ECL_LETRAK_OK / _ERROR.
    /// </summary>
    public static class A11LetraTresna
    {
        private const string Tresna = "A11LetraTresna";
        private const string Marka = "ECL_LETRAK";
        private const string Iturriak = "Assets/_Eclipse/Datuak/Letrak";
        internal const string Helmuga = "Assets/Resources/Letrak";

        private static readonly (string Iturria, string Izena)[] Letrak =
        {
            ("DejaVuSans.ttf", "DejaVuSans SDF"),
            ("Montserrat-SemiBold.otf", "Montserrat-SemiBold SDF"),
            ("Montserrat-Bold.otf", "Montserrat-Bold SDF"),
            ("SourceCodePro-Regular.otf", "SourceCodePro-Regular SDF"),
            ("SourceCodePro-Semibold.otf", "SourceCodePro-Semibold SDF"),
        };

        [MenuItem("ECLIPSE/A11/Letra-tipoak (TMP): aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/A11/Letra-tipoak (TMP): aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Helmuga, "TMP letra-tipoak (A11.11)");
            try
            {
                AtrezzoPiezak.KarpetaZiurtatu(Helmuga);
                TMP_FontAsset ordezkoa = null;
                foreach ((string iturria, string izena) in Letrak)
                {
                    string iBidea = $"{Iturriak}/{iturria}";
                    var font = AssetDatabase.LoadAssetAtPath<Font>(iBidea) ?? throw new FileNotFoundException($"Ez dago {iBidea}");
                    string bidea = $"{Helmuga}/{izena}.asset";
                    var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(bidea);
                    bool zuzena = fa != null && fa.sourceFontFile == font && fa.atlasPopulationMode == AtlasPopulationMode.Dynamic
                                  && (izena.StartsWith("DejaVu", StringComparison.Ordinal) || (fa.fallbackFontAssetTable != null && fa.fallbackFontAssetTable.Contains(ordezkoa)));
                    if (!zuzena)
                    {
                        aldaketak.Add($"Letra-tipoa {(fa == null ? "berria" : "eguneratua")}: {bidea}");
                        if (aplikatu)
                        {
                            if (fa == null)
                            {
                                fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                                fa.name = izena;
                                AssetDatabase.CreateAsset(fa, bidea);
                                fa.atlasTextures[0].name = izena + " Atlas";
                                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                                fa.material.name = izena + " Material";
                                AssetDatabase.AddObjectToAsset(fa.material, fa);
                            }

                            if (!izena.StartsWith("DejaVu", StringComparison.Ordinal) && ordezkoa != null)
                            {
                                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { ordezkoa };
                            }

                            EditorUtility.SetDirty(fa);
                        }
                    }

                    if (izena.StartsWith("DejaVu", StringComparison.Ordinal))
                    {
                        ordezkoa = fa;
                    }

                    egiaztapenak.Add($"{izena}: iturria {iturria}{(fa != null ? $", atlasa {fa.atlasWidth}×{fa.atlasHeight}" : string.Empty)}");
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
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }
    }
}
