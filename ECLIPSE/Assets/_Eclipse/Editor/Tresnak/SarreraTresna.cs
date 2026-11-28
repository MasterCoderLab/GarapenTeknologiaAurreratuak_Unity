using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Zinematika;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: sarrerako zinematikaren proba-eszena (Eszenak/Proba/A11/A11_Sarrera.unity): amaierako zinematikaren ingurunearen KOPIA
    /// (07_AmaieraZinematika, AssetDatabase.CopyAsset: aktibo propioak bakarrik), haren Timeline-a eta amaiera-pantaila kenduta, eta
    /// SarreraZinematika (kodez gidatutako planoak, irratia euskaraz, azpitituluak, saltatzeko aukera). Jatorrizko eszena ez da ukitzen.
    /// Aurrebista / Aplikatu; idenpotentea (bertsio-marka). Marka: ECL_SARRERATRESNA_OK / _ERROR.
    /// Jokoaren fluxuan sartzea (PARTIDA BERRIA → sarrera → M1) Build-eko zerrenda aldatzea eskatzen du: Ion-en erabakia.
    /// </summary>
    public static class SarreraTresna
    {
        private const string Tresna = "SarreraTresna";
        private const string Marka = "ECL_SARRERATRESNA";
        internal const string Eszena = "Assets/_Eclipse/Eszenak/Proba/A11/A11_Sarrera.unity";
        private const string Bertsioa = "A11_Sarrera_v1";
        private const string MotorSoinua = "Assets/_Eclipse/Audioa/Zinematika/SFX_Ontzia_Motorra.wav";

        [MenuItem("ECLIPSE/A11/Sarrera (zinematika): aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/A11/Sarrera (zinematika): aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static void BatchSarrera() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Eszena, "Sarrera (A11)");
            try
            {
                Scene unekoa = SceneManager.GetActiveScene();
                if (unekoa.isDirty || EditorApplication.isPlaying)
                {
                    throw new InvalidOperationException($"Uneko eszena zikina dago edo Play moduan: {unekoa.path}");
                }

                if (!File.Exists(ZinematikaTresna.Eszena))
                {
                    throw new FileNotFoundException($"Ez dago {ZinematikaTresna.Eszena}: exekutatu ZinematikaTresna lehenik");
                }

                if (File.Exists(Eszena) && File.ReadLines(Eszena).Any(l => l.Trim() == $"m_Name: Bertsioa_{Bertsioa}"))
                {
                    egiaztapenak.Add($"{Eszena}: eguneratuta ({Bertsioa})");
                }
                else
                {
                    aldaketak.Add($"Eszena {(File.Exists(Eszena) ? "berreraikia" : "berria")}: {Eszena} ({ZinematikaTresna.Eszena}-ren kopia)");
                    if (aplikatu)
                    {
                        string aurrekoa = unekoa.path;
                        egiaztapenak.AddRange(Eraiki());
                        if (!string.IsNullOrEmpty(aurrekoa) && File.Exists(aurrekoa))
                        {
                            EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
                        }
                    }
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

        private static List<string> Eraiki()
        {
            var e = new List<string>();
            AtrezzoPiezak.KarpetaZiurtatu(Path.GetDirectoryName(Eszena).Replace('\\', '/'));
            if (File.Exists(Eszena) && !AssetDatabase.DeleteAsset(Eszena))
            {
                throw new IOException($"Ezin da {Eszena} berreraiki");
            }

            if (!AssetDatabase.CopyAsset(ZinematikaTresna.Eszena, Eszena))
            {
                throw new IOException($"Ezin da kopiatu {ZinematikaTresna.Eszena} → {Eszena}");
            }

            Scene eszena = EditorSceneManager.OpenScene(Eszena, OpenSceneMode.Single);
            List<Transform> guztiak = eszena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Transform Bilatu(string izena) => guztiak.FirstOrDefault(t => t != null && t.name == izena);

            // Amaierako zinematikaren zuzendaria eta pantaila kendu.
            int kenduak = 0;
            foreach (PlayableDirector d in guztiak.Where(t => t != null).Select(t => t.GetComponent<PlayableDirector>()).Where(d => d != null).ToList())
            {
                UnityEngine.Object.DestroyImmediate(d.gameObject);
                kenduak++;
            }

            foreach (string izena in new[] { "Amaiera_Pantaila" })
            {
                Transform t = Bilatu(izena);
                if (t != null)
                {
                    t.gameObject.SetActive(false);
                }
            }

            guztiak = eszena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Camera kamera = guztiak.Select(t => t.GetComponent<Camera>()).FirstOrDefault(c => c != null) ?? throw new InvalidDataException("Kamerarik ez");
            if (kamera.GetComponent<AudioListener>() == null)
            {
                kamera.gameObject.AddComponent<AudioListener>();
            }

            Transform ontzia = Bilatu("Ontzia") ?? throw new InvalidDataException("Ontzia falta da");
            Transform hypjoBidea = Bilatu("HypJo_Bidea") ?? throw new InvalidDataException("HypJo_Bidea falta da");
            Transform hypjo = hypjoBidea.childCount > 0 ? hypjoBidea.GetChild(0) : hypjoBidea;
            Transform ezkerra = Bilatu("Panela_Ezkerra");
            Transform eskuina = Bilatu("Panela_Eskuina");
            Light barnekoa = Bilatu("Barneko_Argia")?.GetComponent<Light>();
            ParticleSystem hautsa = Bilatu("Hautsa_Lurreratzea")?.GetComponent<ParticleSystem>();
            var motorra = ontzia.gameObject.AddComponent<AudioSource>();
            motorra.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MotorSoinua);
            motorra.playOnAwake = false;
            motorra.loop = true;
            motorra.spatialBlend = 0.7f;
            motorra.minDistance = 8f;
            motorra.maxDistance = 150f;
            if (hautsa != null)
            {
                var main = hautsa.main;
                main.playOnAwake = false;
                hautsa.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            var sarrera = new GameObject("Sarrera").AddComponent<SarreraZinematika>();
            sarrera.Konfiguratu(kamera, ontzia, hypjo, ezkerra, eskuina, barnekoa, hautsa, motorra, "Mision01_Laborategia", ZinematikaTresna.Lurreratzea);
            new GameObject($"Bertsioa_{Bertsioa}") { tag = "EditorOnly" };
            e.Add($"Kopia: {ZinematikaTresna.Eszena} → {Eszena}; zuzendariak kenduta: {kenduak}");
            e.Add($"Erreferentziak: kamera {kamera.name}, ontzia {ontzia.name}, HypJo {hypjo.name}, atea {(ezkerra != null && eskuina != null)}, argia {(barnekoa != null)}, hautsa {(hautsa != null)}, motorra {(motorra.clip != null)}");
            if (!EditorSceneManager.SaveScene(eszena, Eszena))
            {
                throw new IOException($"Ezin izan da gorde {Eszena}");
            }

            e.Add($"Eszena gordeta: {Eszena}");
            return e;
        }
    }
}
