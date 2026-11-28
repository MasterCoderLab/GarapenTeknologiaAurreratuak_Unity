using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11 audioa v2 eta v3 (28/11): Resources/Audioa/A11v2 eta A11v3-ko klipen inportazio-ezarpenak kategoriaren arabera
    /// (a11_audioa_v2.py eta a11_audioa_v3.py-k sortuak):
    /// efektuak (mono, DecompressOnLoad, ADPCM), giroa (mono, CompressedInMemory, Vorbis 0,5, atzeko planoan kargatuta) eta musika
    /// (estereo, Streaming, Vorbis 0,6). Aurrebista / Aplikatu; idenpotentea. Marka: ECL_AUDIOAV2TRESNA_OK / _ERROR.
    /// </summary>
    public static class AudioaV2Tresna
    {
        private const string Tresna = "AudioaV2Tresna";
        private const string Marka = "ECL_AUDIOAV2TRESNA";
        private static readonly string[] Karpetak = { "Assets/Resources/Audioa/A11v2", "Assets/Resources/Audioa/A11v3" };

        [MenuItem("ECLIPSE/Audioa/A11 v2-v3: inportazioa (aurrebista)")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Audioa/A11 v2-v3: inportazioa (aplikatu)")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static (bool Mono, AudioClipLoadType Karga, AudioCompressionFormat Formatua, float Kalitatea, bool Atzean) Ezarpenak(string bidea)
        {
            if (bidea.Contains("/Musika/"))
            {
                return (false, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.6f, true);
            }

            if (bidea.Contains("/Giroa/"))
            {
                return (true, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.5f, true);
            }

            return (true, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1f, false);
        }

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", string.Join(", ", Karpetak), "Audioa v2-v3 (A11)");
            try
            {
                string[] daudenak = System.Array.FindAll(Karpetak, AssetDatabase.IsValidFolder);
                if (daudenak.Length == 0)
                {
                    throw new DirectoryNotFoundException(string.Join(", ", Karpetak));
                }

                int ondo = 0;
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", daudenak))
                {
                    string bidea = AssetDatabase.GUIDToAssetPath(guid);
                    if (!(AssetImporter.GetAtPath(bidea) is AudioImporter inp))
                    {
                        continue;
                    }

                    (bool mono, AudioClipLoadType karga, AudioCompressionFormat formatua, float kalitatea, bool atzean) = Ezarpenak(bidea);
                    AudioImporterSampleSettings e = inp.defaultSampleSettings;
                    bool berdina = inp.forceToMono == mono && inp.loadInBackground == atzean && e.loadType == karga && e.compressionFormat == formatua
                                   && (formatua != AudioCompressionFormat.Vorbis || Mathf.Approximately(e.quality, kalitatea)) && e.preloadAudioData == !atzean;
                    if (berdina)
                    {
                        ondo++;
                        continue;
                    }

                    aldaketak.Add($"{bidea}: {(mono ? "mono" : "estereo")}, {karga}, {formatua}{(formatua == AudioCompressionFormat.Vorbis ? $" {kalitatea:0.0}" : string.Empty)}");
                    if (!aplikatu)
                    {
                        continue;
                    }

                    inp.forceToMono = mono;
                    inp.loadInBackground = atzean;
                    e.loadType = karga;
                    e.compressionFormat = formatua;
                    e.quality = kalitatea;
                    e.preloadAudioData = !atzean;
                    inp.defaultSampleSettings = e;
                    inp.SaveAndReimport();
                }

                egiaztapenak.Add($"{ondo} klip eguneratuta ({string.Join(", ", daudenak)})");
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
