using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Narratiba;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: narratibaren aktiboak (Resources/Narratiba: EL_*.asset elkarrizketak, DOK_*.asset dokumentuak) NarratibaEdukia-tik.
    /// Aurrebista / Aplikatu; idenpotentea (edukia berdina bada, 0 aldaketa; desberdina bada, aktiboa definiziora itzultzen da).
    /// Marka: ECL_NARRATIBATRESNA_OK / _ERROR.
    /// </summary>
    public static class NarratibaTresna
    {
        private const string Tresna = "NarratibaTresna";
        private const string Marka = "ECL_NARRATIBATRESNA";
        internal const string Karpeta = "Assets/Resources/Narratiba";

        [MenuItem("ECLIPSE/Narratiba/Edukia: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Narratiba/Edukia: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static void BatchNarratiba() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Narratiba (A11)");
            var sortuak = new List<UnityEngine.Object>();
            try
            {
                if (aplikatu)
                {
                    AtrezzoPiezak.KarpetaZiurtatu(Karpeta);
                }

                foreach ((string id, string hizlaria, string rola, string hasiera, List<ElkarrizketaNodoa> nodoak) in NarratibaEdukia.Elkarrizketak())
                {
                    var d = ScriptableObject.CreateInstance<ElkarrizketaDatuak>();
                    sortuak.Add(d);
                    d.Id = id;
                    d.Hizlaria = hizlaria;
                    d.Rola = rola;
                    d.Hasiera = hasiera;
                    d.Nodoak = nodoak;
                    Egiaztatu(d, $"{Karpeta}/EL_{id}.asset", aplikatu, aldaketak, egiaztapenak);
                    egiaztapenak.Add($"EL_{id}: {nodoak.Count} nodo, {nodoak.Sum(n => n.Erantzunak.Count)} erantzun; hasiera '{hasiera}' {(nodoak.Any(n => n.Id == hasiera) ? "ondo" : "FALTA")}");
                    foreach (ElkarrizketaNodoa n in nodoak)
                    {
                        foreach (string helmuga in n.Erantzunak.Select(e => e.Hurrengoa).Append(n.Jarraitu).Where(h => !string.IsNullOrEmpty(h)))
                        {
                            if (nodoak.All(x => x.Id != helmuga))
                            {
                                throw new InvalidOperationException($"EL_{id}/{n.Id}: nodo ezezaguna '{helmuga}'");
                            }
                        }
                    }
                }

                foreach (DokumentuDatuak d in NarratibaEdukia.Dokumentuak())
                {
                    sortuak.Add(d);
                    Egiaztatu(d, $"{Karpeta}/DOK_{d.Id}.asset", aplikatu, aldaketak, egiaztapenak);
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
            finally
            {
                foreach (UnityEngine.Object o in sortuak)
                {
                    if (o != null && !AssetDatabase.Contains(o))
                    {
                        UnityEngine.Object.DestroyImmediate(o);
                    }
                }
            }
        }

        /// <summary>Aktiboa definizioarekin alderatu (JSON serializatua) eta, behar bada, sortu edo eguneratu.</summary>
        private static void Egiaztatu(ScriptableObject berria, string bidea, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            berria.name = System.IO.Path.GetFileNameWithoutExtension(bidea);
            var dagoena = AssetDatabase.LoadAssetAtPath<ScriptableObject>(bidea);
            if (dagoena != null && dagoena.GetType() == berria.GetType() && EditorJsonUtility.ToJson(dagoena) == EditorJsonUtility.ToJson(berria))
            {
                egiaztapenak.Add($"{bidea}: eguneratuta");
                return;
            }

            aldaketak.Add($"{(dagoena == null ? "Berria" : "Eguneratua")}: {bidea}");
            if (!aplikatu)
            {
                return;
            }

            if (dagoena == null)
            {
                AssetDatabase.CreateAsset(berria, bidea);
            }
            else
            {
                string izena = dagoena.name;
                EditorUtility.CopySerialized(berria, dagoena);
                dagoena.name = izena;
                EditorUtility.SetDirty(dagoena);
            }
        }
    }
}
