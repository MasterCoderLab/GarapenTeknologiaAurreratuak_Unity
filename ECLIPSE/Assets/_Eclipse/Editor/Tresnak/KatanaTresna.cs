using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: HypJo-ren katana eta zorroa (saya). Diseinu propioa: ~/ECLIPSE_babeskopia/a11_20261127/scripts/a11_katana.py (Blender) eta
    /// soinuak a11_katana_soinuak.sh (SoX). Tresnak: FBX-a inportatu (animaziorik gabe, materialak URP-ra birmapatuta), URP materialak,
    /// soinuen inportazioa, eta bi aurrefabrikatu Resources-en:
    /// - PF_Katana: erroa heldulekuan (eskuineko eskuaren ukabilean), +Y pala, +Z ertza; PalaOinarria, Punta eta EskuEzkerra markak;
    ///   KatanaBisuala konfiguratuta (soinuak, ertza, arrastoa).
    /// - PF_Saya: erroa bizkarreko euskarrian; "KatanaGordeta" markak katanaren erroaren lekua ematen du zorroan sartuta dagoenean.
    /// Aurrebista / Aplikatu; idenpotentea (bigarren aldian 0 aldaketa). Marka: ECL_KATANA_OK / _ERROR.
    /// </summary>
    public static class KatanaTresna
    {
        private const string Tresna = "KatanaTresna";
        private const string Marka = "ECL_KATANA";
        internal const string Karpeta = "Assets/_Eclipse/Datuak/Borroka/Katana";
        private const string Fbx = Karpeta + "/Katana_ECLIPSE_v2.fbx";
        private const string SoinuKarpeta = Karpeta + "/Soinuak";
        internal const string KatanaAurrefab = "Assets/Resources/Borroka/PF_Katana.prefab";
        internal const string SayaAurrefab = "Assets/Resources/Borroka/PF_Saya.prefab";

        /// <summary>FBX-eko materialak (Blender-eko izenak) → URP Lit: kolorea, metalikoa, leuntasuna, emisioa.</summary>
        private static readonly (string Izena, Color Kolorea, float Metala, float Leuntasuna, Color? Emisioa)[] Materialak =
        {
            ("M_Katana_Altzairua", new Color(0.34f, 0.36f, 0.39f), 0.95f, 0.78f, null),
            ("M_Katana_Ertza", new Color(0.62f, 0.93f, 1f), 1f, 0.85f, new Color(0.25f, 0.85f, 1f) * 2.4f),
            ("M_Katana_Urrea", new Color(0.45f, 0.27f, 0.11f), 0.85f, 0.55f, null),
            ("M_Katana_Lokarria", new Color(0.045f, 0.047f, 0.05f), 0f, 0.15f, null),
            ("M_Katana_Tekno", new Color(0.1f, 0.105f, 0.115f), 0.9f, 0.55f, null),
            ("M_Katana_Lakatua", new Color(0.025f, 0.027f, 0.03f), 0.2f, 0.72f, null),
        };

        [MenuItem("ECLIPSE/Borroka/Katana: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Borroka/Katana: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Katana inportatu eta PF_Katana eta PF_Saya sortu edo eguneratu?", "Aplikatu", "Utzi"))
            {
                Exekutatu(true);
            }
        }

        /// <summary>Batchmode: aurrebista; -eclipseAplikatu-rekin, aplikatu.</summary>
        public static void BatchKatana()
        {
            EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);
        }

        /// <summary>Pipeline-tik (Editorea irekita): emaitza testuala.</summary>
        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", KatanaAurrefab, "Katana eta saya (A11)");
            try
            {
                if (!File.Exists(Fbx))
                {
                    throw new FileNotFoundException($"Ez dago {Fbx}: kopiatu a11_20261127/blender/katana_v2-tik");
                }

                var mats = new Dictionary<string, Material>();
                foreach ((string izena, Color kolorea, float metala, float leuntasuna, Color? emisioa) in Materialak)
                {
                    mats[izena] = BorrokaTresna.LitMateriala(izena, kolorea, metala, leuntasuna, emisioa, aplikatu, aldaketak, Karpeta);
                }

                Material arrastoa = BorrokaTresna.PartikulaMateriala("M_Katana_Arrastoa", new Color(0.35f, 0.9f, 1f, 1f), true, aplikatu, aldaketak, false, Karpeta);
                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                EmpPistolaV2Tresna.ModeloaKonfiguratu(Fbx, mats, aplikatu, aldaketak);
                Dictionary<string, AudioClip> soinuak = SoinuakPrestatu(aplikatu, aldaketak);
                if (!aplikatu && aldaketak.Count > 0)
                {
                    // Aurrebista: aurrefabrikatuak inportazioaren ondoren bakarrik egiazta daitezke.
                    aldaketak.Add($"Aurrefabrikatuak: {KatanaAurrefab}, {SayaAurrefab} (inportazioaren ondoren egiaztatuko dira)");
                }
                else
                {
                    AurrefabrikatuakPrestatu(arrastoa, soinuak, aplikatu, aldaketak, egiaztapenak);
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

        private static Dictionary<string, AudioClip> SoinuakPrestatu(bool aplikatu, List<string> aldaketak)
        {
            var emaitza = new Dictionary<string, AudioClip>();
            foreach (string bidea in Directory.GetFiles(SoinuKarpeta, "SFX_Katana_*.wav").OrderBy(b => b, StringComparer.Ordinal))
            {
                string b = bidea.Replace('\\', '/');
                var inp = AssetImporter.GetAtPath(b) as AudioImporter ?? throw new FileNotFoundException($"Ez da audioa: {b}");
                AudioImporterSampleSettings e = inp.defaultSampleSettings;
                if (!inp.forceToMono || e.loadType != AudioClipLoadType.DecompressOnLoad || e.compressionFormat != AudioCompressionFormat.ADPCM)
                {
                    aldaketak.Add($"Audio-inportazioa: {b} (mono, DecompressOnLoad, ADPCM)");
                    if (aplikatu)
                    {
                        inp.forceToMono = true;
                        e.loadType = AudioClipLoadType.DecompressOnLoad;
                        e.compressionFormat = AudioCompressionFormat.ADPCM;
                        inp.defaultSampleSettings = e;
                        inp.SaveAndReimport();
                    }
                }

                emaitza[Path.GetFileNameWithoutExtension(b)] = AssetDatabase.LoadAssetAtPath<AudioClip>(b);
            }

            if (emaitza.Count < 10)
            {
                throw new FileNotFoundException($"Soinuak falta dira {SoinuKarpeta}-n: {emaitza.Count}/10");
            }

            return emaitza;
        }

        private static void AurrefabrikatuakPrestatu(Material arrastoa, Dictionary<string, AudioClip> s, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var modeloa = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx) ?? throw new FileNotFoundException(Fbx);
            Transform katana = modeloa.transform.Find("SM_Katana") ?? throw new InvalidDataException("FBX-ean ez dago SM_Katana");
            Transform saya = modeloa.transform.Find("SM_Saya") ?? throw new InvalidDataException("FBX-ean ez dago SM_Saya");
            Vector3 Lekua(Transform guraso, string izena) =>
                (guraso.Find(izena) ?? throw new InvalidDataException($"FBX-ean ez dago {guraso.name}/{izena}")).position;

            Vector3 heldulekua = Lekua(katana, "Marka_Heldulekua");
            Vector3 palaOinarria = Lekua(katana, "Marka_PalaOinarria");
            Vector3 punta = Lekua(katana, "Marka_Punta");
            Vector3 eskuEzkerra = Lekua(katana, "Marka_EskuEzkerra");
            Vector3 euskarria = Lekua(saya, "Marka_Euskarria");
            egiaztapenak.Add($"Markak (Unity, m): heldulekua {heldulekua:F3}, pala {palaOinarria:F3}→{punta:F3} ({Vector3.Distance(palaOinarria, punta):F3} m), euskarria {euskarria:F3}");
            if (Vector3.Distance(palaOinarria, punta) < 0.6f || punta.y < 0.5f)
            {
                throw new InvalidDataException($"Palaren norabidea ez da espero zena (+Y): punta {punta:F3}");
            }

            Mesh katanaMesh = katana.GetComponent<MeshFilter>().sharedMesh;
            Material[] katanaMats = katana.GetComponent<MeshRenderer>().sharedMaterials;
            Mesh sayaMesh = saya.GetComponent<MeshFilter>().sharedMesh;
            Material[] sayaMats = saya.GetComponent<MeshRenderer>().sharedMaterials;
            int ertza = Array.FindIndex(katanaMats, m => m != null && m.name == "M_Katana_Ertza");
            egiaztapenak.Add($"SM_Katana: {katanaMesh.triangles.Length / 3} triangelu, {katanaMats.Length} material ({string.Join(", ", katanaMats.Select(m => m != null ? m.name : "NULL"))}); ertza {ertza}");
            egiaztapenak.Add($"SM_Saya: {sayaMesh.triangles.Length / 3} triangelu, {sayaMats.Length} material ({string.Join(", ", sayaMats.Select(m => m != null ? m.name : "NULL"))})");
            if (katanaMats.Any(m => m == null || !m.name.StartsWith("M_Katana_", StringComparison.Ordinal)) || ertza < 0)
            {
                throw new InvalidDataException("Katanaren materialak ez daude URP-ra birmapatuta");
            }

            AudioClip[] txistuak = { s["SFX_Katana_Txistu_1"], s["SFX_Katana_Txistu_2"], s["SFX_Katana_Txistu_3"] };
            AudioClip[] kolpeak = { s["SFX_Katana_Kolpea_1"], s["SFX_Katana_Kolpea_2"] };

            // --- PF_Katana ---
            string katanaSinadura = $"v2|{Sin(heldulekua)}|{Sin(palaOinarria)}|{Sin(punta)}|{Sin(eskuEzkerra)}|{katanaMesh.name}|{string.Join(",", katanaMats.Select(m => m.name))}|{arrastoa.name}";
            if (Sinadura(KatanaAurrefab) == katanaSinadura.Replace('/', '_'))
            {
                egiaztapenak.Add($"{KatanaAurrefab}: eguneratuta");
            }
            else
            {
                aldaketak.Add($"Aurrefabrikatua {(AssetDatabase.LoadAssetAtPath<GameObject>(KatanaAurrefab) == null ? "berria" : "eguneratua")}: {KatanaAurrefab}");
                if (aplikatu)
                {
                    var erroa = new GameObject("PF_Katana");
                    try
                    {
                        GameObject eredua = Ume(erroa.transform, "SM_Katana", -heldulekua);
                        eredua.AddComponent<MeshFilter>().sharedMesh = katanaMesh;
                        var r = eredua.AddComponent<MeshRenderer>();
                        r.sharedMaterials = katanaMats;
                        Transform o = Ume(erroa.transform, "PalaOinarria", palaOinarria - heldulekua).transform;
                        Transform p = Ume(erroa.transform, "Punta", punta - heldulekua).transform;
                        Ume(erroa.transform, "EskuEzkerra", eskuEzkerra - heldulekua);
                        var bisuala = erroa.AddComponent<KatanaBisuala>();
                        bisuala.Konfiguratu(o, p, r, ertza, arrastoa, s["SFX_Katana_Atera"], s["SFX_Katana_Gorde"], s["SFX_Katana_Metala"],
                            s["SFX_Katana_Karga"], s["SFX_Katana_TxistuAstuna"], txistuak, kolpeak);
                        SinaduraGorde(erroa, katanaSinadura);
                        PrefabUtility.SaveAsPrefabAsset(erroa, KatanaAurrefab);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(erroa);
                    }
                }
            }

            // --- PF_Saya ---
            string sayaSinadura = $"v2|{Sin(euskarria)}|{Sin(heldulekua)}|{sayaMesh.name}|{string.Join(",", sayaMats.Select(m => m != null ? m.name : "NULL"))}";
            if (Sinadura(SayaAurrefab) == sayaSinadura.Replace('/', '_'))
            {
                egiaztapenak.Add($"{SayaAurrefab}: eguneratuta");
            }
            else
            {
                aldaketak.Add($"Aurrefabrikatua {(AssetDatabase.LoadAssetAtPath<GameObject>(SayaAurrefab) == null ? "berria" : "eguneratua")}: {SayaAurrefab}");
                if (aplikatu)
                {
                    var erroa = new GameObject("PF_Saya");
                    try
                    {
                        GameObject eredua = Ume(erroa.transform, "SM_Saya", -euskarria);
                        eredua.AddComponent<MeshFilter>().sharedMesh = sayaMesh;
                        eredua.AddComponent<MeshRenderer>().sharedMaterials = sayaMats;
                        Ume(erroa.transform, "KatanaGordeta", heldulekua - euskarria);
                        SinaduraGorde(erroa, sayaSinadura);
                        PrefabUtility.SaveAsPrefabAsset(erroa, SayaAurrefab);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(erroa);
                    }
                }
            }
        }

        private static GameObject Ume(Transform gurasoa, string izena, Vector3 lekua)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = lekua;
            return o;
        }

        private static string Sin(Vector3 v) => $"{Mathf.RoundToInt(v.x * 1000)},{Mathf.RoundToInt(v.y * 1000)},{Mathf.RoundToInt(v.z * 1000)}";

        /// <summary>Sinadura aurrefabrikatuaren "Sinadura" umearen izenean gordetzen da (EditorOnly: build-etik kanpo).</summary>
        private static void SinaduraGorde(GameObject erroa, string sinadura)
        {
            foreach (Transform t in erroa.transform.Cast<Transform>().Where(t => t.name.StartsWith("Sinadura_", StringComparison.Ordinal)).ToList())
            {
                UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            var o = new GameObject("Sinadura_" + sinadura.Replace('/', '_'));
            o.tag = "EditorOnly";
            o.transform.SetParent(erroa.transform, false);
        }

        private static string Sinadura(string aurrefab)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(aurrefab);
            Transform s = go != null ? go.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Sinadura_", StringComparison.Ordinal)) : null;
            return s != null ? s.name.Substring("Sinadura_".Length) : null;
        }
    }
}
