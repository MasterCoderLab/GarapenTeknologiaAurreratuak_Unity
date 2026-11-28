using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: jokoaren fluxu osoa: 00_Hasiera eszena (kamera eta argia; menua Hud.JokoMenua-k sortzen du runtime-n), build-eko eszena-zerrenda
    /// (00_Hasiera → M1 → M2 → M3 → 07_AmaieraZinematika, EditorBuildSettings API-z) eta Windows build-a (Release, Development gabe, repotik kanpo).
    /// Aurrebista / Aplikatu; idenpotentea; marka ECL_JOKOFLUXUA_OK/ERROR eta ECL_WINDOWSBUILD_OK/ERROR.
    /// </summary>
    public static class JokoFluxuaTresna
    {
        private const string Marka = "ECL_JOKOFLUXUA";
        private const string BuildMarka = "ECL_WINDOWSBUILD";
        internal const string HasieraBidea = "Assets/_Eclipse/Eszenak/00_Hasiera.unity";

        internal static readonly string[] BuildEszenak =
        {
            HasieraBidea,
            "Assets/_Eclipse/Eszenak/Mision01_Laborategia.unity",
            "Assets/_Eclipse/Eszenak/Mision02_Energia.unity",
            "Assets/_Eclipse/Eszenak/Mision03_Erreaktorea.unity",
            "Assets/_Eclipse/Eszenak/Proba/07_AmaieraZinematika.unity",
        };

        [MenuItem("ECLIPSE/Jokoa/Fluxua: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Jokoa/Fluxua: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        /// <summary>Ion-ek eskuz: build-eko eszena-zerrenda ezarri (ProjectSettings/EditorBuildSettings; commit bereizia).</summary>
        [MenuItem("ECLIPSE/Jokoa/Build-eko eszenak ezarri (00_Hasiera lehena)")]
        private static void MenuBuildZerrenda()
        {
            string[] gaur = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string mezua = $"Orain: {string.Join(", ", gaur.Select(Path.GetFileNameWithoutExtension))}\n\nBerria: {string.Join(", ", BuildEszenak.Select(Path.GetFileNameWithoutExtension))}\n\nProjectSettings/EditorBuildSettings.asset aldatzen du.";
            if (EditorUtility.DisplayDialog("Build-eko eszenak", mezua, "Ezarri", "Utzi"))
            {
                EditorBuildSettings.scenes = BuildEszenak.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
                AssetDatabase.SaveAssets();
                Debug.Log($"{Marka}_OK Build-eko eszenak: {string.Join(", ", BuildEszenak.Select(Path.GetFileNameWithoutExtension))}");
            }
        }

        public static void BatchJokoFluxua() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var informea = new Informea("JokoFluxuaTresna", Marka, aplikatu ? "Aplikatu" : "Aurrebista", HasieraBidea, "Jokoaren fluxua (A7)");
            try
            {
                bool eszenaZuzena = File.Exists(HasieraBidea) && EszenakMarkaDu();
                if (!eszenaZuzena)
                {
                    aldaketak.Add($"Eszena {(File.Exists(HasieraBidea) ? "berreraikia" : "berria")}: {HasieraBidea} (menu nagusiaren atzealde zinematografikoa, {HasieraBertsioa})");
                    if (aplikatu)
                    {
                        string aurrekoa = SceneManager.GetActiveScene().path;
                        Scene eszena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                        HasieraAtzealdea();
                        if (!EditorSceneManager.SaveScene(eszena, HasieraBidea))
                        {
                            throw new InvalidOperationException($"Ezin izan da gorde {HasieraBidea}");
                        }

                        if (!string.IsNullOrEmpty(aurrekoa) && File.Exists(aurrekoa) && aurrekoa != HasieraBidea)
                        {
                            EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
                        }
                    }
                }

                string[] gaur = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                // ProjectSettings/EditorBuildSettings: Ion-en baimen esplizituarekin bakarrik (-eclipseBuildZerrenda). Bestela proposamena informean.
                bool zerrenda = Environment.GetCommandLineArgs().Contains("-eclipseBuildZerrenda");
                if (!gaur.SequenceEqual(BuildEszenak))
                {
                    aldaketak.Add($"{(zerrenda ? "" : "PROPOSAMENA (ez da aplikatzen, ProjectSettings): ")}Build-eko eszenak: [{string.Join(", ", gaur.Select(Path.GetFileNameWithoutExtension))}] → [{string.Join(", ", BuildEszenak.Select(Path.GetFileNameWithoutExtension))}]");
                    if (aplikatu && zerrenda)
                    {
                        foreach (string s in BuildEszenak.Where(s => !File.Exists(s)))
                        {
                            throw new FileNotFoundException($"Eszena falta da: {s}");
                        }

                        EditorBuildSettings.scenes = BuildEszenak.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
                    }
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return true;
            }
            catch (Exception salbuespena)
            {
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }

        private const string HasieraBertsioa = "HasieraBertsioa_2";

        private static bool EszenakMarkaDu()
        {
            string aurrekoa = SceneManager.GetActiveScene().path;
            Scene e = EditorSceneManager.OpenScene(HasieraBidea, OpenSceneMode.Single);
            bool bai = e.GetRootGameObjects().Any(o => o.name == HasieraBertsioa);
            if (!string.IsNullOrEmpty(aurrekoa) && File.Exists(aurrekoa) && aurrekoa != HasieraBidea)
            {
                EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
            }

            return bai;
        }

        /// <summary>
        /// Menuaren atzealdea, aktibo propioekin (ECLIPSE): espezimen-tanke handia nukleo distiratsuarekin, zutabeak, zoru metaliko iluna,
        /// laino trinkoa, argi gorri taupadakaria eta zian/anbar azentuak, HypJo tankeari begira (bizkarrez) eta kamera mantso mugitzen.
        /// </summary>
        private static void HasieraAtzealdea()
        {
            GameObject P(string izena) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Eclipse/Prefabak/Propioak/{izena}.prefab")
                                          ?? throw new FileNotFoundException($"Aurrefabrikatua falta da: {izena}");
            Material M(string izena) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Eclipse/Prefabak/Propioak/Materialak/{izena}.mat");
            Transform Jarri(string prefab, Vector3 p, Vector3 eskala, Transform gurasoa)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(P(prefab));
                o.transform.SetParent(gurasoa, false);
                o.transform.localPosition = p;
                o.transform.localScale = eskala;
                return o.transform;
            }

            new GameObject(HasieraBertsioa);
            var giroa = new GameObject("Atzealdea").transform;
            GameObject zorua = GameObject.CreatePrimitive(PrimitiveType.Plane);
            zorua.name = "Zorua";
            zorua.transform.SetParent(giroa, false);
            zorua.transform.localScale = new Vector3(4f, 1f, 4f);
            zorua.GetComponent<MeshRenderer>().sharedMaterial = M("M_Metal_Iluna");
            // Tanke nagusia.
            Jarri("PF_Oina", new Vector3(0f, 0.3f, 0f), new Vector3(3.2f, 0.6f, 3.2f), giroa);
            Jarri("PF_Nukleoa", new Vector3(0f, 2.3f, 0f), new Vector3(0.9f, 3.4f, 0.9f), giroa);
            Jarri("PF_Beira_Zilindroa", new Vector3(0f, 2.55f, 0f), new Vector3(2.6f, 4.1f, 2.6f), giroa);
            Jarri("PF_Oina", new Vector3(0f, 4.8f, 0f), new Vector3(3.2f, 0.5f, 3.2f), giroa);
            // Albo-tankeak eta zutabeak (sakonera).
            foreach (float x in new[] { -5f, 5f })
            {
                Jarri("PF_Oina", new Vector3(x, 0.2f, 3f), new Vector3(1.7f, 0.4f, 1.7f), giroa);
                Jarri("PF_Nukleoa", new Vector3(x, 1.45f, 3f), new Vector3(0.5f, 2.1f, 0.5f), giroa);
                Jarri("PF_Beira_Zilindroa", new Vector3(x, 1.65f, 3f), new Vector3(1.4f, 2.5f, 1.4f), giroa);
                foreach (float z in new[] { -4f, 6f })
                {
                    Jarri("PF_Zutabea", new Vector3(x * 1.6f, 4f, z), new Vector3(0.6f, 8f, 0.6f), giroa);
                }
            }

            // Argiak: gorria tankean (taupada), ziana albo-tankeetan, anbarra atzean, betegarri hotz ahula.
            Light Argia(string izena, Vector3 p, Color k, float i, float tartea)
            {
                var l = new GameObject(izena).AddComponent<Light>();
                l.transform.SetParent(giroa, false);
                l.transform.localPosition = p;
                l.type = LightType.Point;
                l.color = k;
                l.intensity = i;
                l.range = tartea;
                l.shadows = LightShadows.Soft;
                return l;
            }

            Light gorria = Argia("Argia_Tankea", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.18f, 0.12f), 9f, 9f);
            gorria.gameObject.AddComponent<Eclipse.Efektuak.ArgiPultsua>();
            Argia("Argia_Ziana_E", new Vector3(-5f, 3.2f, 3f), new Color(0.3f, 0.85f, 1f), 4f, 6f);
            Argia("Argia_Ziana_S", new Vector3(5f, 3.2f, 3f), new Color(0.3f, 0.85f, 1f), 4f, 6f);
            Argia("Argia_Anbarra", new Vector3(0f, 6f, 9f), new Color(1f, 0.65f, 0.25f), 5f, 14f);
            var eguzkia = new GameObject("Betegarria").AddComponent<Light>();
            eguzkia.type = LightType.Directional;
            eguzkia.color = new Color(0.4f, 0.55f, 0.75f);
            eguzkia.intensity = 0.15f;
            eguzkia.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            // HypJo tankeari begira, bizkarrez kamerari.
            var jokalaria = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Jokalaria/PF_Jokalaria_HypJo.prefab");
            if (jokalaria != null)
            {
                var j = (GameObject)PrefabUtility.InstantiatePrefab(jokalaria);
                j.name = "HypJo";
                j.transform.SetPositionAndRotation(new Vector3(0.6f, 0f, -2.6f), Quaternion.Euler(0f, -10f, 0f));
            }

            var kamera = new GameObject("Kamera") { tag = "MainCamera" }.AddComponent<Camera>();
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = new Color(0.01f, 0.015f, 0.025f);
            kamera.fieldOfView = 42f;
            kamera.gameObject.AddComponent<AudioListener>();
            kamera.gameObject.AddComponent<Eclipse.Efektuak.MenuKamera>();
            kamera.transform.position = new Vector3(0f, 1.9f, -6.2f);
            kamera.transform.LookAt(new Vector3(0f, 1.6f, 0f));
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.035f, 0.045f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.fogColor = new Color(0.02f, 0.035f, 0.05f);
        }

        /// <summary>A9: argitalpenaren izena (leihoaren izenburua eta gordeketa-bidea: LocalLow/&lt;enpresa&gt;/&lt;izena&gt;). Exekutagarria: ECLIPSE_ProtocolZero.exe.</summary>
        internal const string ProduktuIzena = "ECLIPSE - Protocol Zero";

        /// <summary>
        /// A9 (Ion-en baimen esplizitua, argitalpena): PlayerSettings.productName → ProduktuIzena (ProjectSettings; commit bereizia).
        /// Aurrebista lehenetsia; -eclipseAplikatu-rekin aplikatu. Idenpotentea. Windows-eko ezarpenak informean (ez dira aldatzen).
        /// </summary>
        public static void BatchProduktuIzena()
        {
            bool aplikatu = Environment.GetCommandLineArgs().Contains("-eclipseAplikatu");
            var informea = new Informea("ProduktuIzena", Marka, aplikatu ? "Aplikatu" : "Aurrebista", "ProjectSettings/ProjectSettings.asset", "Argitalpena (A9)");
            var l = new List<string>();
            string aurrekoa = PlayerSettings.productName;
            bool aldatu = aurrekoa != ProduktuIzena;
            l.Add($"productName: «{aurrekoa}» → «{ProduktuIzena}»{(aldatu ? string.Empty : " (berdina)")}");
            l.Add($"companyName: «{PlayerSettings.companyName}» (ez da aldatzen)");
            l.Add($"fullScreenMode: {PlayerSettings.fullScreenMode}; defaultIsNativeResolution: {PlayerSettings.defaultIsNativeResolution}; resizableWindow: {PlayerSettings.resizableWindow}");
            l.Add($"scripting backend (Standalone): {PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone)}");
            l.Add($"Windows API grafikoak: {string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64))}");
            l.Add($"Development (EditorUserBuildSettings): {EditorUserBuildSettings.development}; allowDebugging: {EditorUserBuildSettings.allowDebugging} (build-ak BuildOptions.None erabiltzen du)");
            if (aplikatu && aldatu)
            {
                PlayerSettings.productName = ProduktuIzena;
                AssetDatabase.SaveAssets();
                l.Add($"Aplikatuta: productName = «{PlayerSettings.productName}»");
            }

            informea.Atala("PlayerSettings", l);
            informea.AmaituOndo(aldatu ? (aplikatu ? "1 aldaketa (aplikatuta)" : "1 aldaketa (aurrebista)") : "0 aldaketa");
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Windows 64 build-a (Release, Development gabe) -eclipseIrteera karpetan (ez da gainidazten). activeBuildTarget ez da leheneratzen.
        /// A9: -eclipseExe &lt;izena.exe&gt; (lehenetsia ECLIPSE.exe); -eclipseQA: ECLIPSE_AUTOPROBA ikurrarekin (Wine-ko ibilbide automatikorako,
        /// EZ banatzeko). Emaitzaren egiaztapena: eszena bakoitzeko levelN fitxategia eta "DoNotShip" karpetarik ez.
        /// </summary>
        public static void BatchWindowsBuild()
        {
            int kodea = 1;
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-eclipseIrteera");
            string karpeta = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            int e = Array.IndexOf(args, "-eclipseExe");
            string exe = e >= 0 && e + 1 < args.Length ? args[e + 1] : "ECLIPSE.exe";
            bool qa = args.Contains("-eclipseQA");
            var informea = new Informea("WindowsBuild", BuildMarka, qa ? "Windows 64 QA (ECLIPSE_AUTOPROBA, ez banatzeko)" : "Windows 64 Release", karpeta ?? "-", "Build");
            var lerroak = new List<string>();
            try
            {
                if (string.IsNullOrEmpty(karpeta))
                {
                    throw new ArgumentException("-eclipseIrteera <karpeta> falta da");
                }

                if (Directory.Exists(karpeta) && Directory.EnumerateFileSystemEntries(karpeta).Any())
                {
                    throw new IOException($"Karpeta ez dago hutsik: {karpeta}");
                }

                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                {
                    throw new InvalidOperationException("Windows build modulua ez dago instalatuta");
                }

                // Eszena-zerrenda esplizitua (BuildEszenak): EditorBuildSettings (ProjectSettings) aldatu gabe.
                string[] eszenak = BuildEszenak;
                for (int n = 0; n < eszenak.Length; n++)
                {
                    lerroak.Add($"INFO: eszena {n}: {eszenak[n]}{(File.Exists(eszenak[n]) ? string.Empty : "  ← EZ DAGO")}");
                }

                if (eszenak.Any(s => !File.Exists(s)))
                {
                    throw new FileNotFoundException("Build-eko eszenaren bat falta da");
                }

                lerroak.Add($"INFO: exekutagarria: {exe}; productName: «{PlayerSettings.productName}»; QA: {qa}");
                lerroak.Add($"INFO: activeBuildTarget hasieran: {EditorUserBuildSettings.activeBuildTarget}");
                Directory.CreateDirectory(karpeta);
                var aukerak = new BuildPlayerOptions
                {
                    scenes = eszenak,
                    locationPathName = Path.Combine(karpeta, exe),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None,
                    extraScriptingDefines = qa ? new[] { "ECLIPSE_AUTOPROBA" } : null,
                };
                BuildReport txostena = BuildPipeline.BuildPlayer(aukerak);
                BuildSummary l = txostena.summary;
                lerroak.Add($"INFO: emaitza {l.result}, {l.totalSize / (1024f * 1024f):0} MB, {l.totalTime.TotalMinutes:0.0} min, {l.totalErrors} errore, {l.totalWarnings} abisu, aukerak {l.options}");
                lerroak.Add($"INFO: activeBuildTarget amaieran: {EditorUserBuildSettings.activeBuildTarget}");
                // A9: emaitza: eszena bakoitzeko levelN fitxategia _Data-n eta banatu behar ez diren karpetarik ez.
                string datuak = Path.Combine(karpeta, Path.GetFileNameWithoutExtension(exe) + "_Data");
                int mailak = Directory.Exists(datuak)
                    ? Directory.GetFiles(datuak).Count(f => System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), @"^level\d+$"))
                    : 0;
                string[] ezBanatu = Directory.Exists(karpeta)
                    ? Directory.GetDirectories(karpeta).Select(Path.GetFileName).Where(d => d.IndexOf("DoNotShip", StringComparison.OrdinalIgnoreCase) >= 0
                        || d.IndexOf("DontShip", StringComparison.OrdinalIgnoreCase) >= 0).ToArray()
                    : Array.Empty<string>();
                lerroak.Add($"INFO: {mailak} eszena-fitxategi (level0…) {Path.GetFileName(datuak)}-n; espero {eszenak.Length}");
                lerroak.Add($"INFO: erroa: {string.Join(", ", Directory.EnumerateFileSystemEntries(karpeta).Select(Path.GetFileName).OrderBy(x => x))}");
                lerroak.Add(ezBanatu.Length == 0 ? "INFO: banatu behar ez den karpetarik ez" : $"OHARRA: banatu behar ez diren karpetak: {string.Join(", ", ezBanatu)}");
                informea.Atala("Build-a", lerroak);
                if (l.result == BuildResult.Succeeded && File.Exists(aukerak.locationPathName) && mailak == eszenak.Length && l.totalErrors == 0)
                {
                    informea.AmaituOndo($"{aukerak.locationPathName} ({l.totalSize / (1024f * 1024f):0} MB)");
                    kodea = 0;
                }
                else
                {
                    informea.AmaituErrorearekin($"{l.result}, {l.totalErrors} errore");
                }
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Build-a", lerroak);
                informea.AmaituErrorearekin(salbuespena.ToString());
            }

            EditorApplication.Exit(kodea);
        }
    }
}
