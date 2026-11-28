using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.1–A10.2: proba isolatuetarako eta neurketetarako tresnak (batchmode).
    /// - BatchA10EszenaKopia: misio baten eszena Eszenak/Proba/A10/-ra kopiatu (aurrebista lehenetsita; -eclipseAplikatu).
    /// - BatchA10Errendimendua: errendatze-kostua lagin-puntuetan, oklusioarekin eta gabe (irakurtzeko bakarrik).
    /// - BatchA10PasilloProfila: pasilloen sabai bisuala eta kolisioarena alderatu (irakurtzeko bakarrik).
    /// - BatchA10KameraProba: Play-n, benetako kamera (EsploratzaileKontrola) arau estatikoarekin alderatu, eta jauzia pasilloetan.
    /// Proba-kopietan exekutatzeko: -eclipseKarpeta Assets/_Eclipse/Eszenak/Proba/A10/.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string A10KopiaKarpeta = "Assets/_Eclipse/Eszenak/Proba/A10/";

        // ---------- Proba-kopia ----------

        /// <summary>Misioaren eszena Proba/A10/-ra kopiatu, izen berarekin (datuak eta argiztapena partekatzen ditu irakurtzeko). Ez du ofiziala ukitzen.</summary>
        public static void BatchA10EszenaKopia()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string jatorria = $"{EszenaKarpeta}{d.Izena}.unity";
                string karpeta = (A10Argumentua("-eclipseA10Helburua", A10KopiaKarpeta).TrimEnd('/') + "/");
                if (!karpeta.StartsWith(EszenaKarpeta + "Proba/", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Helburua Eszenak/Proba/ barruan egon behar da: {karpeta}");
                }

                string helburua = $"{karpeta}{d.Izena}.unity";
                bool aplikatu = Environment.GetCommandLineArgs().Contains("-eclipseAplikatu");
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: proba-kopia ({(aplikatu ? "aplikatu" : "aurrebista")})", jatorria, helburua);
                if (File.Exists(helburua))
                {
                    informea.AmaituOndo($"0 aldaketa: {helburua} badago");
                    kodea = 0;
                }
                else if (!aplikatu)
                {
                    informea.AmaituOndo($"aurrebista: {jatorria} → {helburua} (fitxategi berria; ofiziala ez da aldatzen)");
                    kodea = 0;
                }
                else
                {
                    Directory.CreateDirectory(karpeta);
                    AssetDatabase.Refresh();
                    if (AssetDatabase.CopyAsset(jatorria, helburua))
                    {
                        informea.AmaituOndo($"kopiatuta: {helburua}");
                        kodea = 0;
                    }
                    else
                    {
                        informea.AmaituErrorearekin($"ezin izan da kopiatu: {jatorria}");
                    }
                }
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        // ---------- Errendimendua ----------

        /// <summary>
        /// Lagin-puntu bakoitzeko hirugarren pertsonako 8 ikuspegi (4 yaw × pitch 0/30), jokoaren kamera bezala: FOV 60, HDR, skybox,
        /// denbora errealeko argiak eta postprozesua (PostProzesua.Aplikatu, DISTIRA = 0). 1920×1080. Oklusiorik gabe eta oklusioarekin.
        /// CPU: Camera.Render deia. GPU+CPU: errendatu eta pixel bat irakurri (GPU-aren zain). Editorean neurtuta: ez da exekutagarriaren FPS-a.
        /// </summary>
        public static void BatchA10Errendimendua()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string irteera = A10Argumentua("-eclipseIrteera", null) ?? throw new ArgumentException("Erabili: -eclipseIrteera <karpeta>");
                string etiketa = A10Argumentua("-eclipseA10Etiketa", "neurketa");
                Directory.CreateDirectory(irteera);
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                List<A10Bolumena> bolumenak = A10Bolumenak(erroa, geometria);
                Physics.SyncTransforms();
                List<A10Puntua> puntuak = A10Laginak(bolumenak, 3f);

                var kameraObjektua = new GameObject("A10_ErrendimenduKamera") { hideFlags = HideFlags.HideAndDontSave };
                Camera kamera = kameraObjektua.AddComponent<Camera>();
                kamera.enabled = false;
                kamera.clearFlags = CameraClearFlags.Skybox;
                kamera.fieldOfView = 60f;
                kamera.nearClipPlane = 0.05f;
                kamera.farClipPlane = 1000f;
                kamera.allowHDR = true;
                kamera.allowMSAA = false;
                kamera.aspect = 16f / 9f;
                Efektuak.PostProzesua.Aplikatu(kamera);
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var pixela = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                kamera.targetTexture = rt;
                for (int i = 0; i < 3; i++)
                {
                    A10ErrendatuNeurtu(kamera, rt, pixela, out _, out _);
                }

                var lerroak = new List<string> { "etiketa,bolumena,maila,x,y,z,yaw,pitch,oklusioa,cpu_ms,gpu_cpu_ms,batches,setpass,drawcalls,triangeluak" };
                var emaitzak = new List<(string Bol, bool Oklusioa, double Cpu, double Guztira, int Batches, int SetPass, int Draw, int Tri)>();
                Stopwatch erlojua = Stopwatch.StartNew();
                foreach (A10Puntua p in puntuak)
                {
                    Vector3 burua = p.Oinak + Vector3.up * A10BuruAltuera;
                    for (int yaw = 0; yaw < 360; yaw += 90)
                    {
                        foreach (int pitch in new[] { 0, 30 })
                        {
                            Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                            Physics.queriesHitBackfaces = false;
                            Vector3 kokapena = A10KameraKokapena(burua, q, out _, out _);
                            kamera.transform.SetPositionAndRotation(kokapena, q);
                            foreach (bool oklusioa in new[] { false, true })
                            {
                                kamera.useOcclusionCulling = oklusioa;
                                A10ErrendatuNeurtu(kamera, rt, pixela, out _, out _);
                                var cpu = new List<double>();
                                var guztira = new List<double>();
                                for (int k = 0; k < 3; k++)
                                {
                                    A10ErrendatuNeurtu(kamera, rt, pixela, out double c, out double g);
                                    cpu.Add(c);
                                    guztira.Add(g);
                                }

                                cpu.Sort();
                                guztira.Sort();
                                int batches = A10Estatistika("batches");
                                int setPass = A10Estatistika("setPassCalls");
                                int draw = A10Estatistika("drawCalls");
                                int tri = A10Estatistika("triangles");
                                emaitzak.Add((p.Bol.Izena, oklusioa, cpu[1], guztira[1], batches, setPass, draw, tri));
                                lerroak.Add(string.Join(",", etiketa, A10Csv(p.Bol.Izena), A10Maila(p), F(kokapena.x), F(kokapena.y), F(kokapena.z), yaw, pitch, oklusioa,
                                    cpu[1].ToString("0.000", CultureInfo.InvariantCulture), guztira[1].ToString("0.000", CultureInfo.InvariantCulture), batches, setPass, draw, tri));
                            }
                        }
                    }
                }

                kamera.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(pixela);
                UnityEngine.Object.DestroyImmediate(kameraObjektua);
                File.WriteAllLines(Path.Combine(irteera, $"A10_{d.Aurrizkia}_errendimendua_{etiketa}.csv"), lerroak);

                // Memoria eta datuak.
                long lightmapBytes = LightmapSettings.lightmaps.Sum(m => (m.lightmapColor != null ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m.lightmapColor) : 0)
                                                                         + (m.lightmapDir != null ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m.lightmapDir) : 0));
                ReflectionProbe[] rp = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
                long rpBytes = rp.Where(p => p.bakedTexture != null).Sum(p => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(p.bakedTexture));
                string ocBidea = Path.ChangeExtension(d.Bidea, null) + "/OcclusionCullingData.asset";
                long ocBytes = File.Exists(ocBidea) ? new FileInfo(ocBidea).Length : 0;
                Light[] argiak = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);

                var md = new StringBuilder();
                md.AppendLine($"# A10 errendimendua: {d.Izena} ({etiketa})");
                md.AppendLine();
                md.AppendLine($"- **Data:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}; {SystemInfo.graphicsDeviceType} ({SystemInfo.graphicsDeviceName}); Editorea batch-ean, 1920×1080, postprozesua aktibo, DISTIRA 0");
                md.AppendLine($"- **Ikuspegiak:** {emaitzak.Count / 2} × 2 (oklusiorik gabe / oklusioarekin), {puntuak.Count} puntu; {erlojua.Elapsed.TotalSeconds:0} s");
                md.AppendLine($"- **Memoria:** lightmap-ak {lightmapBytes / 1048576.0:0.0} MB ({LightmapSettings.lightmaps.Length}); Reflection Probe-ak {rpBytes / 1048576.0:0.0} MB ({rp.Length}); "
                              + $"Light Probe-ak {LightmapSettings.lightProbes?.count ?? 0}; oklusio-datuak {ocBytes / 1024} KB ({ocBidea})");
                md.AppendLine($"- **Argiak gaituta:** {argiak.Count(a => a.enabled && a.lightmapBakeType != LightmapBakeType.Baked)} denbora errealekoak ({argiak.Count(a => a.enabled && a.shadows != LightShadows.None && a.lightmapBakeType != LightmapBakeType.Baked)} itzalekin); {argiak.Count(a => a.lightmapBakeType == LightmapBakeType.Baked)} hornituak");
                md.AppendLine($"- **UnityStats erabilgarri:** {(emaitzak.Any(e => e.Batches > 0 || e.SetPass > 0) ? "bai" : "ez (0 batch-ean)")}");
                md.AppendLine();
                md.AppendLine("| Bolumena | Oklusioa | Ikusp. | CPU ms (p50 · p95) | GPU+CPU ms (p50 · p95 · max) | Batches (p50 · max) | SetPass (p50 · max) | Triangeluak p50 |");
                md.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
                foreach (IGrouping<(string, bool), (string Bol, bool Oklusioa, double Cpu, double Guztira, int Batches, int SetPass, int Draw, int Tri)> g in emaitzak
                             .GroupBy(e => (e.Bol, e.Oklusioa)).OrderBy(g => g.Key.Item1, StringComparer.Ordinal).ThenBy(g => g.Key.Item2))
                {
                    md.AppendLine(A10ErrendimenduLerroa(g.Key.Item1, g.Key.Item2, g.ToList()));
                }

                foreach (bool oklusioa in new[] { false, true })
                {
                    md.AppendLine(A10ErrendimenduLerroa("**GUZTIRA**", oklusioa, emaitzak.Where(e => e.Oklusioa == oklusioa).ToList()));
                }

                File.WriteAllText(Path.Combine(irteera, $"A10_{d.Aurrizkia}_errendimendua_{etiketa}.md"), md.ToString());
                Debug.Log($"{A10Marka}_ERRENDIMENDUA_OK {d.Izena} {etiketa}: {emaitzak.Count} neurketa");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        private static string A10ErrendimenduLerroa(string izena, bool oklusioa, List<(string Bol, bool Oklusioa, double Cpu, double Guztira, int Batches, int SetPass, int Draw, int Tri)> l)
        {
            double P(IEnumerable<double> balioak, double q)
            {
                List<double> s = balioak.OrderBy(x => x).ToList();
                return s.Count == 0 ? 0 : s[Mathf.Clamp((int)Math.Round(q * (s.Count - 1)), 0, s.Count - 1)];
            }

            string D(double x) => x.ToString("0.00", CultureInfo.InvariantCulture);
            return $"| {izena} | {(oklusioa ? "bai" : "ez")} | {l.Count} | {D(P(l.Select(e => e.Cpu), 0.5))} · {D(P(l.Select(e => e.Cpu), 0.95))} | "
                   + $"{D(P(l.Select(e => e.Guztira), 0.5))} · {D(P(l.Select(e => e.Guztira), 0.95))} · {D(l.Max(e => e.Guztira))} | "
                   + $"{P(l.Select(e => (double)e.Batches), 0.5):0} · {l.Max(e => e.Batches)} | {P(l.Select(e => (double)e.SetPass), 0.5):0} · {l.Max(e => e.SetPass)} | {P(l.Select(e => (double)e.Tri), 0.5):0} |";
        }

        private static void A10ErrendatuNeurtu(Camera kamera, RenderTexture rt, Texture2D pixela, out double cpuMs, out double guztiraMs)
        {
            var erlojua = Stopwatch.StartNew();
            kamera.Render();
            cpuMs = erlojua.Elapsed.TotalMilliseconds;
            RenderTexture.active = rt;
            pixela.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = null;
            guztiraMs = erlojua.Elapsed.TotalMilliseconds;
        }

        /// <summary>UnityEditor.UnityStats (Editorearen estatistikak), islapenez: bertsio honetan ez badago, 0.</summary>
        private static int A10Estatistika(string izena)
        {
            Type mota = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.UnityStats");
            PropertyInfo p = mota?.GetProperty(izena, BindingFlags.Public | BindingFlags.Static);
            object balioa = p?.GetValue(null);
            return balioa is int n ? n : 0;
        }

        // ---------- Pasilloen profila ----------

        /// <summary>
        /// Pasillo bakoitzean (Gela_C_Pasilloa_* kaxa), ardatzean metro bakoitzeko eta albo-desplazamendu bakoitzeko (−1,2…+1,2 m), goranzko izpiak:
        /// sabai bisuala (renderer-en mailak) eta kolisioaren sabaia. Kamera bertan sartzen den tarteak aurkitzeko. Ez du ezer aldatzen.
        /// </summary>
        public static void BatchA10PasilloProfila()
        {
            int kodea = 1;
            Scene aurrebista = default;
            bool atzeAurpegiak = Physics.queriesHitBackfaces;
            try
            {
                MailaDef d = BatchMailaLortu();
                string irteera = A10Argumentua("-eclipseIrteera", null) ?? throw new ArgumentException("Erabili: -eclipseIrteera <karpeta>");
                Directory.CreateDirectory(irteera);
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Dictionary<Collider, A10Malla> mallak = A10MallakSortu(eszena, out aurrebista);
                PhysicsScene fisika = aurrebista.GetPhysicsScene();
                var pasilloak = erroa.GetComponentsInChildren<BoxCollider>(true).Where(k => k.name.StartsWith("Gela_C_Pasilloa_", StringComparison.Ordinal)).ToList();
                var datuak = new Dictionary<int, (List<float> Bisuala, List<float> Kolisioa)>();
                var lerroak = new List<string> { "pasilloa,ardatza_m,albo_m,sabai_bisuala,sabai_kolisioa" };
                var hormak = new List<(string Pasilloa, float Bisuala, float Kolisioa)>();
                foreach (BoxCollider k in pasilloak)
                {
                    Vector3 erdia = k.transform.TransformPoint(k.center);
                    Vector3 tamaina = A10Abs(Vector3.Scale(k.size, k.transform.lossyScale));
                    bool xArdatza = tamaina.x >= tamaina.z;
                    Vector3 ardatza = xArdatza ? Vector3.right : Vector3.forward;
                    Vector3 alboa = xArdatza ? Vector3.forward : Vector3.right;
                    float luzera = xArdatza ? tamaina.x : tamaina.z;
                    float zorua = erdia.y - tamaina.y * 0.5f;
                    for (float t = -luzera * 0.5f + 1f; t <= luzera * 0.5f - 1f; t += 1f)
                    {
                        for (int ui = -24; ui <= 24; ui++)
                        {
                            float u = ui * 0.05f;
                            Vector3 jatorria = new Vector3(erdia.x, zorua + 1f, erdia.z) + ardatza * t + alboa * u;
                            Physics.queriesHitBackfaces = true;
                            float bisuala = fisika.Raycast(jatorria, Vector3.up, out RaycastHit jb, 4f, ~0, QueryTriggerInteraction.Ignore) ? jb.point.y - zorua : float.NaN;
                            Physics.queriesHitBackfaces = false;
                            float kolisioa = Physics.Raycast(jatorria, Vector3.up, out RaycastHit jk, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? jk.point.y - zorua : float.NaN;
                            if (!datuak.TryGetValue(ui, out var z))
                            {
                                datuak[ui] = z = (new List<float>(), new List<float>());
                            }

                            if (!float.IsNaN(bisuala))
                            {
                                z.Bisuala.Add(bisuala);
                            }

                            if (!float.IsNaN(kolisioa))
                            {
                                z.Kolisioa.Add(kolisioa);
                            }

                            lerroak.Add(string.Join(",", A10Csv(k.name.Substring(5)), F(t), F(u), float.IsNaN(bisuala) ? "-" : A10F3(bisuala), float.IsNaN(kolisioa) ? "-" : A10F3(kolisioa)));
                        }

                        // Albo-hormak kameraren altueran (1,65 m): bisuala eta kolisioa, ardatzetik.
                        foreach (float zeinua in new[] { -1f, 1f })
                        {
                            Vector3 jatorria = new Vector3(erdia.x, zorua + 1.65f, erdia.z) + ardatza * t;
                            Physics.queriesHitBackfaces = true;
                            float bisuala = fisika.Raycast(jatorria, alboa * zeinua, out RaycastHit hb, 3f, ~0, QueryTriggerInteraction.Ignore) ? hb.distance : float.NaN;
                            Physics.queriesHitBackfaces = false;
                            float kolisioa = Physics.Raycast(jatorria, alboa * zeinua, out RaycastHit hk, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hk.distance : float.NaN;
                            hormak.Add((k.name, bisuala, kolisioa));
                        }
                    }
                }

                File.WriteAllLines(Path.Combine(irteera, $"A10_{d.Aurrizkia}_pasillo_profila.csv"), lerroak);
                var md = new StringBuilder();
                md.AppendLine($"# A10 pasilloen profila: {d.Izena}");
                md.AppendLine();
                md.AppendLine($"- **Pasilloak:** {pasilloak.Count}; neurketak ardatzean metro bakoitzeko, albo-desplazamendua −1,20…+1,20 m (0,05 m-ko urratsa); altuera zorutik.");
                md.AppendLine($"- **Albo-hormak 1,65 m-an (ardatzetik, m):** bisuala p50 {A10Pct(hormak.Select(h => h.Bisuala), 0.5f)}, min {A10Pct(hormak.Select(h => h.Bisuala), 0f)}; kolisioa p50 {A10Pct(hormak.Select(h => h.Kolisioa), 0.5f)}, min {A10Pct(hormak.Select(h => h.Kolisioa), 0f)}");
                md.AppendLine();
                md.AppendLine("| Albo (m) | Sabai bisuala p50 | min | max | Kolisioa p50 | min | Kolisioa − bisuala (p50) |");
                md.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
                foreach (KeyValuePair<int, (List<float> Bisuala, List<float> Kolisioa)> e in datuak.OrderBy(e => e.Key))
                {
                    string b50 = A10Pct(e.Value.Bisuala, 0.5f);
                    string k50 = A10Pct(e.Value.Kolisioa, 0.5f);
                    float diferentzia = e.Value.Bisuala.Count > 0 && e.Value.Kolisioa.Count > 0 ? A10PctF(e.Value.Kolisioa, 0.5f) - A10PctF(e.Value.Bisuala, 0.5f) : float.NaN;
                    md.AppendLine($"| {F(e.Key * 0.05f)} | {b50} | {A10Pct(e.Value.Bisuala, 0f)} | {A10Pct(e.Value.Bisuala, 1f)} | {k50} | {A10Pct(e.Value.Kolisioa, 0f)} | {(float.IsNaN(diferentzia) ? "-" : A10F3(diferentzia))} |");
                }

                File.WriteAllText(Path.Combine(irteera, $"A10_{d.Aurrizkia}_pasillo_profila.md"), md.ToString());
                Debug.Log($"{A10Marka}_PROFILA_OK {d.Izena}: {pasilloak.Count} pasillo");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }
            finally
            {
                Physics.queriesHitBackfaces = atzeAurpegiak;
                if (aurrebista.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(aurrebista);
                }
            }

            EditorApplication.Exit(kodea);
        }

        private static float A10PctF(IEnumerable<float> balioak, float q)
        {
            List<float> s = balioak.Where(x => !float.IsNaN(x)).OrderBy(x => x).ToList();
            return s.Count == 0 ? float.NaN : s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Count - 1)), 0, s.Count - 1)];
        }

        private static string A10Pct(IEnumerable<float> balioak, float q)
        {
            float v = A10PctF(balioak, q);
            return float.IsNaN(v) ? "-" : A10F3(v);
        }

        /// <summary>Eszenako MeshRenderer guztiak MeshCollider gisa aurrebista-eszena batean (ikusten den geometriaren aurkako izpietarako).</summary>
        private static Dictionary<Collider, A10Malla> A10MallakSortu(Scene eszena, out Scene aurrebista)
        {
            aurrebista = EditorSceneManager.NewPreviewScene();
            var mallak = new Dictionary<Collider, A10Malla>();
            foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                MeshFilter iragazkia = r.GetComponent<MeshFilter>();
                Mesh malla = iragazkia != null ? iragazkia.sharedMesh : null;
                if (!r.enabled || malla == null || r.gameObject.scene != eszena)
                {
                    continue;
                }

                var kopia = new GameObject("A10_" + r.name);
                SceneManager.MoveGameObjectToScene(kopia, aurrebista);
                kopia.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                kopia.transform.localScale = r.transform.lossyScale;
                var kolisioa = kopia.AddComponent<MeshCollider>();
                kolisioa.sharedMesh = malla;
                Vector3 s = r.transform.lossyScale;
                mallak[kolisioa] = new A10Malla { Renderer = r, Mesh = malla, Ispilua = s.x * s.y * s.z < 0f };
            }

            Physics.SyncTransforms();
            return mallak;
        }

        // ---------- A10.2: kameraren kolisioak pasilloetan (malla bisuala bera) ----------

        /// <summary>
        /// Pasillo bakoitzeko pieza bisualei (Pasilloa_*: hodi-sekzioak, ateak, muturrak, hodiak) malla bera duen MeshCollider bat gehitzen die,
        /// excludeLayers = geruza guztiak: ez du inor fisikoki geldiarazten (jokalaria, NPC-ak, munstroak, gorputz zurrunak pasatzen dira),
        /// baina kameraren SphereCast-ak eta gainerako izpiek ikusten den gainazala bera jotzen dute. A10.0: kolisio-kaxa bisuala baino 13 cm
        /// kanporago eta txaflanetan 0,3 m gorago zegoen; 30°-ko pitch-ean kamera sabaiaren barruan sartzen zen (pasilloetako kameren % 45–51).
        /// Ez du mallarik, argirik edo NavMesh-ik ukitzen. Aurrebista lehenetsita; -eclipseAplikatu: Undo talde bakarrean eta gorde. Idenpotentea.
        /// </summary>
        public static void BatchA10KameraKolisioak()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                bool aplikatu = Environment.GetCommandLineArgs().Contains("-eclipseAplikatu");
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: kameraren kolisioak pasilloetan ({(aplikatu ? "aplikatu" : "aurrebista")})", d.Bidea, d.Erroa);
                var espero = new HashSet<string>(d.Loturak.Select(l => l.B != null ? $"Pasilloa_{l.A}_{l.B}" : $"Pasilloa_{l.A}_itsua_{l.Gurutzea}"), StringComparer.Ordinal);
                var gehitzeko = new List<MeshRenderer>();
                var eguneratzeko = new List<MeshCollider>();
                var lerroak = new List<string>();
                int ondo = 0, saltatuak = 0;
                long triangeluak = 0;
                var mallak = new HashSet<Mesh>();
                // Pasilloak osorik, eta saletan: pasillo-ahoen markoak (WallIntersection), hodiak eta oinarri handiak (PF_Hodia_*, PF_Oina).
                // Ez: zutabe meheak eta barandak (kamera-jauziak saihesteko).
                var taldeak = geometria.Cast<Transform>().Where(t => espero.Contains(t.name))
                    .Select(t => (t.name, t.GetComponentsInChildren<MeshRenderer>(true).ToList())).ToList();
                // A10: jokalariaren kontsulten (ZutikLibre, zorua) eraginik ez izateko, zorutik 2,0 m-tik gorako piezak bakarrik (txaflanak, sabaia, sabai-argiak).
                var kentzeko = new List<MeshCollider>();
                for (int ti = 0; ti < taldeak.Count; ti++)
                {
                    List<MeshRenderer> denak = taldeak[ti].Item2;
                    List<MeshRenderer> goikoak = denak.Where(r => r.bounds.min.y - A10ZoruaAzpian(r.bounds.center) >= 2.0f).ToList();
                    kentzeko.AddRange(denak.Except(goikoak).SelectMany(r => r.GetComponents<MeshCollider>()).Where(A10KameraKolisioaDa));
                    taldeak[ti] = (taldeak[ti].Item1, goikoak);
                }

                // Lehenago gehitutako saletako kamera-kolisioak (gureak) kendu.
                kentzeko.AddRange(geometria.Cast<Transform>().Where(t => !t.name.StartsWith(PasilloAurrizkia, StringComparison.Ordinal))
                    .SelectMany(t => t.GetComponentsInChildren<MeshCollider>(true)).Where(A10KameraKolisioaDa));
                foreach ((string taldeIzena, List<MeshRenderer> pieza) in taldeak)
                {
                    int gehi = 0, egun = 0;
                    foreach (MeshRenderer r in pieza)
                    {
                        MeshFilter iragazkia = r.GetComponent<MeshFilter>();
                        Mesh m = iragazkia != null ? iragazkia.sharedMesh : null;
                        if (m == null || !r.enabled || !r.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        Collider[] badaude = r.GetComponents<Collider>();
                        MeshCollider gurea = badaude.OfType<MeshCollider>().FirstOrDefault(k => k.sharedMesh == m);
                        if (badaude.Any(k => k != gurea))
                        {
                            saltatuak++;
                            continue;
                        }

                        mallak.Add(m);
                        triangeluak += EbidentziaKapturak.Triangeluak(r);
                        if (gurea == null)
                        {
                            gehitzeko.Add(r);
                            gehi++;
                        }
                        else if (gurea.excludeLayers.value != ~0 || gurea.convex || gurea.isTrigger)
                        {
                            eguneratzeko.Add(gurea);
                            egun++;
                        }
                        else
                        {
                            ondo++;
                        }
                    }

                    lerroak.Add($"{taldeIzena}: gehitzeko {gehi}, eguneratzeko {egun}");
                }

                // Xehetasuna: malla bakoitza zenbat aldiz eta zein altueratan (pasilloaren zorutik), hautaketa erabakitzeko.
                var xehetasuna = new List<string>();
                foreach (IGrouping<string, MeshRenderer> g in gehitzeko.Concat(eguneratzeko.Select(k => k.GetComponent<MeshRenderer>())).Where(x => x != null)
                             .GroupBy(x => $"{x.GetComponent<MeshFilter>().sharedMesh.name} ({System.Text.RegularExpressions.Regex.Replace(x.name, @"__\d+$", string.Empty)})"))
                {
                    float behea = g.Min(x => x.bounds.min.y - A10ZoruaAzpian(x.bounds.center));
                    float goia = g.Max(x => x.bounds.max.y - A10ZoruaAzpian(x.bounds.center));
                    float beheaMax = g.Max(x => x.bounds.min.y - A10ZoruaAzpian(x.bounds.center));
                    xehetasuna.Add($"{g.Key}: {g.Count()} pieza; zorutik behea {F(behea)}–{F(beheaMax)} m, goia {F(goia)} m; {EbidentziaKapturak.Triangeluak(g.First())} tri");
                }

                informea.Atala("Mallak (zorutik neurtuta)", xehetasuna);
                // A10.2 (atzera eginda): ateburuko kaxek irekiduraren goiko espazio irekia ere hartzen zuten (2,2 m-tik gora, piezaren kaxa osoa):
                // jokoko izpiek (tiroa, ikusmen-lerroa) talka egiten zuten ikusten ez den zerbaitekin (M3-ko robota atean trabatuta). Lehendik sortutakoak kendu.
                var ateburuKentzeko = geometria.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("A10_KameraAteburua_", StringComparison.Ordinal)).ToList();
                informea.Lerroa($"- **Ateburu-kaxak kentzeko (A10.2-ko bertsio zaharra):** {ateburuKentzeko.Count}");
                int aldaketak = gehitzeko.Count + eguneratzeko.Count + kentzeko.Count + ateburuKentzeko.Count;
                informea.Lerroa($"- **Kentzeko (gure kamera-kolisioak hautaketatik kanpo):** {kentzeko.Count}");
                informea.Lerroa($"- **Pieza bisualak:** {gehitzeko.Count + eguneratzeko.Count + ondo} ({mallak.Count} malla desberdin, {triangeluak:N0} triangelu); **gehitzeko:** {gehitzeko.Count}; **eguneratzeko:** {eguneratzeko.Count}; **ondo:** {ondo}; **beste kolisio bat dutelako saltatuak:** {saltatuak}");
                informea.Lerroa($"- **Fitxategia:** {(aldaketak > 0 ? d.Bidea : "ezer ez")}");
                informea.Atala("Pasilloak", lerroak);
                if (!aplikatu || aldaketak == 0)
                {
                    Debug.Log($"{A10Marka}_KAMERAKOLISIOAK_{(aplikatu ? "OK" : "AURREBISTA")} {d.Izena}: {aldaketak} aldaketa ({gehitzeko.Count} gehitu, {eguneratzeko.Count} eguneratu, {kentzeko.Count} kendu), {mallak.Count} malla, {triangeluak:N0} triangelu");
                    informea.AmaituOndo(aplikatu ? "0 aldaketa (idenpotentea)" : $"aurrebista: {aldaketak} aldaketa");
                    kodea = 0;
                }
                else
                {
                    Undo.SetCurrentGroupName("A10 kameraren kolisioak pasilloetan");
                    int taldea = Undo.GetCurrentGroup();
                    foreach (MeshRenderer r in gehitzeko)
                    {
                        MeshCollider k = Undo.AddComponent<MeshCollider>(r.gameObject);
                        k.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                        k.convex = false;
                        k.excludeLayers = ~0;
                        if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject))
                        {
                            PrefabUtility.RecordPrefabInstancePropertyModifications(k);
                        }
                    }

                    foreach (MeshCollider k in eguneratzeko)
                    {
                        Undo.RecordObject(k, "A10 kamera-kolisioa");
                        k.convex = false;
                        k.isTrigger = false;
                        k.excludeLayers = ~0;
                        if (PrefabUtility.IsPartOfPrefabInstance(k.gameObject))
                        {
                            PrefabUtility.RecordPrefabInstancePropertyModifications(k);
                        }
                    }

                    foreach (MeshCollider k in kentzeko)
                    {
                        Undo.DestroyObjectImmediate(k);
                    }

                    foreach (Transform t in ateburuKentzeko)
                    {
                        Undo.DestroyObjectImmediate(t.gameObject);
                    }

                    Undo.CollapseUndoOperations(taldea);
                    if (!EditorSceneManager.SaveScene(eszena))
                    {
                        throw new InvalidOperationException("Eszena ezin izan da gorde.");
                    }

                    Debug.Log($"{A10Marka}_KAMERAKOLISIOAK_OK {d.Izena}: {aldaketak} aldaketa aplikatuta ({gehitzeko.Count} gehitu, {kentzeko.Count} kendu)");
                    informea.AmaituOndo($"{aldaketak} aldaketa aplikatuta");
                    kodea = 0;
                }
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        private static Vector3 A10Biribildu(Vector3 v) => new Vector3(Mathf.Round(v.x * 1000f) / 1000f, Mathf.Round(v.y * 1000f) / 1000f, Mathf.Round(v.z * 1000f) / 1000f);

        /// <summary>A10-ek gehitutako kamera-kolisioa: MeshCollider, renderer-aren malla bera eta excludeLayers = geruza guztiak.</summary>
        private static bool A10KameraKolisioaDa(MeshCollider k)
        {
            MeshFilter f = k.GetComponent<MeshFilter>();
            return k.excludeLayers.value == ~0 && f != null && k.sharedMesh == f.sharedMesh;
        }

        /// <summary>Puntuaren azpiko zoruaren altuera (kolisioak, 6 m-ra arte); ez badago, 0.</summary>
        private static float A10ZoruaAzpian(Vector3 p)
        {
            // Gure kamera-kolisioak ez dira zorua (bestela pieza bera bere zorutzat hartzen zen eta hautaketa kulunkan ibiltzen zen).
            foreach (RaycastHit jo in Physics.RaycastAll(p + Vector3.up * 0.1f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(j => j.distance))
            {
                if (!(jo.collider is MeshCollider mk && A10KameraKolisioaDa(mk)))
                {
                    return jo.point.y;
                }
            }

            return 0f;
        }

        // ---------- Puntu baten diagnostikoa (irakurtzeko bakarrik) ----------

        /// <summary>
        /// Bi punturen arteko tartea aztertu (adib. HUD-robota trabatzen den lekua): inguruko kolisioak, zoruaren altuera tartean eta
        /// jokalariaren kapsulak (r 0,3, h 1,8) zerk geldiarazten duen. -eclipsePuntua x,y,z -eclipsePuntua2 x,y,z. Ez du ezer aldatzen.
        /// </summary>
        public static void BatchA10PuntuDiagnostikoa()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                Vector3 Irakurri(string izena)
                {
                    float[] z = (A10Argumentua(izena, null) ?? throw new ArgumentException($"Erabili: {izena} x,y,z")).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                    return new Vector3(z[0], z[1], z[2]);
                }

                Vector3 a = Irakurri("-eclipsePuntua");
                Vector3 b = Irakurri("-eclipsePuntua2");
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Physics.SyncTransforms();
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: puntuaren diagnostikoa {V(a)} → {V(b)}", d.Bidea, d.Erroa);
                var lerroak = new List<string>();
                foreach (Collider k in Physics.OverlapSphere((a + b) * 0.5f + Vector3.up * 0.9f, 1.6f, ~0, QueryTriggerInteraction.Collide).OrderBy(k => k.name, StringComparer.Ordinal))
                {
                    Bounds bb = k.bounds;
                    lerroak.Add($"{TresnaLaguntzailea.Bidea(k.transform, erroa.transform)} [{k.GetType().Name}{(k.isTrigger ? ", trigger" : string.Empty)}, geruza {LayerMask.LayerToName(k.gameObject.layer)}]: {V(bb.min)} → {V(bb.max)}");
                }

                informea.Atala("Kolisioak inguruan (1,6 m)", lerroak);
                var zorua = new List<string>();
                for (float t = -0.5f; t <= 1.5f; t += 0.1f)
                {
                    Vector3 p = Vector3.LerpUnclamped(a, b, t) + Vector3.up * 1.5f;
                    zorua.Add(Physics.Raycast(p, Vector3.down, out RaycastHit jo, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        ? $"t {F(t)} {V(new Vector3(p.x, 0f, p.z))}: zorua {F(jo.point.y)} ({TresnaLaguntzailea.Bidea(jo.collider.transform, erroa.transform)})"
                        : $"t {F(t)}: zorurik ez");
                }

                informea.Atala("Zoruaren altuera tartean (t: 0 = puntua, 1 = puntua2)", zorua);
                Vector3 norabidea = b - a;
                norabidea.y = 0f;
                Vector3 behea = a + Vector3.up * 0.35f;
                Vector3 goia = a + Vector3.up * 1.5f;
                var talkak = new List<string>();
                foreach (RaycastHit jo in Physics.CapsuleCastAll(behea, goia, 0.3f, norabidea.normalized, norabidea.magnitude + 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(j => j.distance))
                {
                    talkak.Add($"{F(jo.distance)} m: {TresnaLaguntzailea.Bidea(jo.collider.transform, erroa.transform)} puntuan {V(jo.point)}, normala {V(jo.normal)}");
                }

                informea.Atala("Jokalariaren kapsula (r 0,3) puntutik puntura: talkak", talkak);
                informea.AmaituOndo($"{lerroak.Count} kolisio, {talkak.Count} talka");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        // ---------- Kamera Play-n ----------

        private static MailaDef _a10KameraMaila;
        private static double _a10KameraHasiera;
        private const double A10KameraDenbora = 600;

        /// <summary>
        /// Play-n: benetako jokalaria (EsploratzaileKontrola) pasillo, eskailera, pasarela eta horma ondoko puntuetan jarri, yaw/pitch ezarri eta
        /// kameraren benetako kokapena A10 auditoriako arau estatikoarekin alderatu. Jauzia pasilloetan: buruaren altuera gehiena.
        /// </summary>
        public static void BatchA10KameraProba()
        {
            try
            {
                _a10KameraMaila = BatchMailaLortu();
                EditorSceneManager.OpenScene(_a10KameraMaila.Bidea, OpenSceneMode.Single);
                _a10KameraHasiera = EditorApplication.timeSinceStartup;
                EditorApplication.update += A10KameraEguneratu;
                EditorApplication.isPlaying = true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
                EditorApplication.Exit(1);
            }
        }

        private static void A10KameraEguneratu()
        {
            if (EditorApplication.timeSinceStartup - _a10KameraHasiera > A10KameraDenbora)
            {
                A10KameraAmaitu(new List<string> { "HUTS: denbora agortuta" });
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                return;
            }

            A10KameraKontrola kontrola = UnityEngine.Object.FindAnyObjectByType<A10KameraKontrola>();
            Proba.EsploratzaileKontrola esploratzailea = UnityEngine.Object.FindAnyObjectByType<Proba.EsploratzaileKontrola>();
            if (kontrola == null && esploratzailea != null && esploratzailea.TryGetComponent(out CharacterController cc))
            {
                kontrola = new GameObject("A10_KameraKontrola").AddComponent<A10KameraKontrola>();
                kontrola.Hasi(_a10KameraMaila, esploratzailea, cc);
            }

            if (kontrola != null && kontrola.Amaituta)
            {
                A10KameraAmaitu(kontrola.Lerroak);
            }
        }

        private static void A10KameraAmaitu(List<string> lerroak)
        {
            EditorApplication.update -= A10KameraEguneratu;
            bool ondo = lerroak.Count > 0 && lerroak.All(l => !l.StartsWith("HUTS", StringComparison.Ordinal));
            var informea = new Informea(Tresna, A10Marka, $"{_a10KameraMaila.Izena}: kamera Play-n (A10)", _a10KameraMaila.Bidea, _a10KameraMaila.Erroa);
            informea.Atala("Emaitzak", lerroak);
            if (ondo)
            {
                informea.AmaituOndo($"{lerroak.Count} egiaztapen");
            }
            else
            {
                informea.AmaituErrorearekin($"{lerroak.Count(l => l.StartsWith("HUTS", StringComparison.Ordinal))} huts");
            }

            EditorApplication.isPlaying = false;
            EditorApplication.Exit(ondo ? 0 : 1);
        }

        private sealed class A10KameraKontrola : MonoBehaviour
        {
            public readonly List<string> Lerroak = new List<string>();
            public bool Amaituta;
            private MailaDef _maila;
            private Proba.EsploratzaileKontrola _esploratzailea;
            private CharacterController _cc;
            private Keyboard _teklatua;

            public void Hasi(MailaDef maila, Proba.EsploratzaileKontrola esploratzailea, CharacterController cc)
            {
                _maila = maila;
                _esploratzailea = esploratzailea;
                _cc = cc;
                StartCoroutine(Exekutatu());
            }

            private MethodInfo Metodoa(string izena) => typeof(Proba.EsploratzaileKontrola).GetMethod(izena, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            private FieldInfo Eremua(string izena) => typeof(Proba.EsploratzaileKontrola).GetField(izena, BindingFlags.Instance | BindingFlags.NonPublic);

            private IEnumerator Kokatu(Vector3 oinak, float yaw, float pitch)
            {
                _cc.enabled = false;
                _cc.transform.SetPositionAndRotation(oinak, Quaternion.Euler(0f, yaw, 0f));
                _cc.enabled = true;
                Eremua("_pitch").SetValue(_esploratzailea, pitch);
                var burua = (Transform)Eremua("_burua").GetValue(_esploratzailea);
                burua.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return null;
            }

            private IEnumerator Exekutatu()
            {
                yield return null;
                yield return null;
                // Batch-ean fokurik gabe sarrera ez galtzeko (BatchInterakzioProba bezala). Ez da gordetzen.
                InputSettings ezarpenak = ScriptableObject.CreateInstance<InputSettings>();
                ezarpenak.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                ezarpenak.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings = ezarpenak;
                _teklatua = InputSystem.AddDevice<Keyboard>("A10ProbaTeklatua");
                _teklatua.MakeCurrent();
                yield return null;
                Metodoa("KameraModuaEzarri").Invoke(_esploratzailea, new object[] { true });
                yield return null;

                GameObject erroa = SceneManager.GetActiveScene().GetRootGameObjects().First(o => o.name == _maila.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                List<A10Bolumena> bolumenak = A10Bolumenak(erroa, geometria);
                List<A10Puntua> puntuak = A10Laginak(bolumenak, 3f);
                // Pasilloak, eskailerak/pasarelak eta salen ertzak (horma ondoan): lehenengoak guztiak, salak laginduta.
                List<A10Puntua> hautatuak = puntuak.Where(p => p.Bol.Pasilloa || p.Bol.Izena.StartsWith("C_", StringComparison.Ordinal) || p.Oinak.y > 0.6f).ToList();
                hautatuak.AddRange(puntuak.Where(p => !hautatuak.Contains(p)).Where((p, i) => i % 4 == 0));
                var burua = (Transform)Eremua("_burua").GetValue(_esploratzailea);
                Camera kamera = Camera.main;
                int konparatuak = 0, berdinak = 0;
                float okerrena = 0f;
                string okerrenaNon = string.Empty;
                foreach (A10Puntua p in hautatuak)
                {
                    foreach (int yaw in new[] { 0, 90, 180, 270 })
                    {
                        foreach (int pitch in A10Pitchak)
                        {
                            yield return Kokatu(p.Oinak, yaw, pitch);
                            Vector3 aurreikusia = A10KameraKokapena(burua.position, burua.rotation, out _, out _);
                            float aldea = (kamera.transform.position - aurreikusia).magnitude;
                            konparatuak++;
                            berdinak += aldea < 0.02f ? 1 : 0;
                            if (aldea > okerrena)
                            {
                                okerrena = aldea;
                                okerrenaNon = $"{p.Bol.Izena} {V(p.Oinak)} yaw {yaw} pitch {pitch}";
                            }
                        }
                    }
                }

                // Objektu dinamikoek (NPC, munstroak, bilketak) kasu gutxi batzuk alda ditzakete: % 99,5etik gora onartzen da.
                Lerroak.Add($"{(konparatuak > 0 && berdinak >= konparatuak * 0.995f ? "ONDO" : "HUTS")}: kamera erreala = arau estatikoa (< 2 cm): {berdinak}/{konparatuak}; okerrena {okerrena:0.000} m ({okerrenaNon})");

                // Jauzia pasilloetan: kapsularen goialdea zenbateraino iristen den (sabaiaren kolisioa ~2,75 m).
                foreach (A10Puntua p in puntuak.Where(x => x.Bol.Izena.StartsWith("C_Pasilloa_", StringComparison.Ordinal)).Where((x, i) => i % 7 == 0).Take(6))
                {
                    // Batch-eko sarrera birtualak tekla-sakatze bat gal dezake: jauzirik ez bada, 3 aldiz arte errepikatu.
                    float gehiena = 0f;
                    int saiakerak = 0;
                    while (saiakerak < 3 && gehiena <= 2.0f)
                    {
                        saiakerak++;
                        yield return Kokatu(p.Oinak, 0f, 0f);
                        for (int i = 0; i < 12; i++)
                        {
                            Metodoa("Mugitu").Invoke(_esploratzailea, new object[] { _teklatua });
                            yield return null;
                        }

                        InputSystem.QueueStateEvent(_teklatua, new KeyboardState(Key.Space));
                        yield return null;
                        for (int i = 0; i < 90; i++)
                        {
                            Metodoa("Mugitu").Invoke(_esploratzailea, new object[] { _teklatua });
                            if (i == 1)
                            {
                                InputSystem.QueueStateEvent(_teklatua, new KeyboardState());
                            }

                            gehiena = Mathf.Max(gehiena, _cc.bounds.max.y - p.Oinak.y);
                            yield return null;
                        }
                    }

                    Lerroak.Add($"{(gehiena > 2.0f ? "ONDO" : "HUTS")}: jauzia {p.Bol.Izena} {V(p.Oinak)}: kapsularen goialdea gehienez {gehiena:0.00} m zorutik ({saiakerak} saiakera)");
                }

                InputSystem.RemoveDevice(_teklatua);
                Amaituta = true;
            }
        }
    }
}
