using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12: proba-eszenetako material galduak (magenta). M_Proba_* materialak (Datuak/Jokalaria/Proba) ez daude diskoan, eta eszenek
    /// GUID zaharrei egiten diete erreferentzia (null). Tresna honek materialak berriro sortzen ditu (JokalariBisualTresna.ProbaMateriala,
    /// URP/Lit) eta material null-a duten renderer-ei bakarrik esleitzen dizkie, jatorrizko eraikitzaileen mapaketa berarekin
    /// (Zorua → zorua; Kutxa/Hodia/Koska → oztopoa; gainerakoak → horma).
    /// Esparrua: <see cref="Eszenak"/> (proba-eszenak bakarrik; misioak inoiz ez). Aurrebista lehenetsia; aplikatzean Undo talde bakarra
    /// eta proba-eszena gordetzen da (Ion-ek proba-eszenak konpontzeko eskatu zuen, A12). Idenpotentea: bigarren aldiz "0 aldaketa".
    /// </summary>
    public static class ProbaMaterialTresna
    {
        private const string Tresna = "ProbaMaterialTresna";
        private const string Marka = "ECL_PROBAMATERIALAK";

        internal static readonly string[] Eszenak =
        {
            "Assets/_Eclipse/Eszenak/Proba/03_JokalariProba.unity",
            "Assets/_Eclipse/Eszenak/Proba/04_BorrokaProba.unity",
            "Assets/_Eclipse/Eszenak/Proba/05_AtrezzoErakusketa.unity",
            "Assets/_Eclipse/Eszenak/Proba/06_NpcProba.unity",
        };

        [MenuItem("ECLIPSE/QA/Proba-materialak: aurrebista")]
        private static void MenuAurrebista() => Editorean(false);

        [MenuItem("ECLIPSE/QA/Proba-materialak: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Proba-eszenetako material galduak (magenta) berriro sortu eta esleitu? Misioak ez dira ukitzen.", "Aplikatu", "Utzi"))
            {
                Editorean(true);
            }
        }

        /// <summary>Pipeline-tik ere deitzeko: emaitza testuala.</summary>
        public static string Editorean(bool aplikatu)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return $"{Marka}_ERROR Play moduan ez";
            }

            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", string.Join(", ", Eszenak.Select(System.IO.Path.GetFileNameWithoutExtension)), "Proba-eszenak (A12)");
            string aurrekoa = SceneManager.GetActiveScene().path;
            try
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    throw new OperationCanceledException("Irekitako eszena gorde gabe dago.");
                }

                Material zorua = null, horma = null, oztopoa = null;
                if (aplikatu)
                {
                    if (!AssetDatabase.IsValidFolder(JokalariBisualTresna.ProbaKarpeta))
                    {
                        AssetDatabase.CreateFolder(JokalariBisualTresna.DatuKarpeta, "Proba");
                        aldaketak.Add($"Karpeta berria: {JokalariBisualTresna.ProbaKarpeta}");
                    }

                    zorua = JokalariBisualTresna.ProbaMateriala("M_Proba_Zorua", Color.white, JokalariBisualTresna.Laukiak(), 20f);
                    horma = JokalariBisualTresna.ProbaMateriala("M_Proba_Horma", new Color(0.55f, 0.57f, 0.6f));
                    oztopoa = JokalariBisualTresna.ProbaMateriala("M_Proba_Oztopoa", new Color(0.95f, 0.45f, 0.1f));
                    egiaztapenak.Add($"Materialak: {AssetDatabase.GetAssetPath(zorua)}, {AssetDatabase.GetAssetPath(horma)}, {AssetDatabase.GetAssetPath(oztopoa)} ({zorua.shader.name})");
                }

                foreach (string bidea in Eszenak)
                {
                    Scene eszena = EditorSceneManager.OpenScene(bidea, OpenSceneMode.Single);
                    var hutsak = eszena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
                        .Where(r => !(r is ParticleSystemRenderer) && r.sharedMaterials.Any(m => m == null)).ToList();
                    if (hutsak.Count == 0)
                    {
                        egiaztapenak.Add($"{bidea}: material galdurik ez");
                        continue;
                    }

                    aldaketak.Add($"{bidea}: {hutsak.Count} renderer — " + string.Join(", ", hutsak.Select(r => $"{r.name}→{Mota(r.name)}")));
                    if (!aplikatu)
                    {
                        continue;
                    }

                    Undo.SetCurrentGroupName(Tresna);
                    int taldea = Undo.GetCurrentGroup();
                    foreach (Renderer r in hutsak)
                    {
                        Material m = Mota(r.name) switch { "zorua" => zorua, "oztopoa" => oztopoa, _ => horma };
                        Undo.RecordObject(r, Tresna);
                        r.sharedMaterials = r.sharedMaterials.Select(x => x != null ? x : m).ToArray();
                    }

                    Undo.CollapseUndoOperations(taldea);
                    if (!EditorSceneManager.SaveScene(eszena))
                    {
                        throw new InvalidOperationException($"Ezin izan da gorde {bidea}");
                    }
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak.Concat(egiaztapenak));
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
            finally
            {
                if (!string.IsNullOrEmpty(aurrekoa) && SceneManager.GetActiveScene().path != aurrekoa)
                {
                    EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
                }
            }
        }

        /// <summary>Jatorrizko eraikitzaileen mapaketa (JokalariBisualTresna, BorrokaTresna, NpcTresna, AtrezzoTresna).</summary>
        internal static string Mota(string izena) =>
            izena == "Zorua" ? "zorua"
            : izena.StartsWith("Kutxa", StringComparison.Ordinal) || izena.StartsWith("Hodia", StringComparison.Ordinal) || izena.StartsWith("Koska", StringComparison.Ordinal) ? "oztopoa"
            : "horma";
    }
}
