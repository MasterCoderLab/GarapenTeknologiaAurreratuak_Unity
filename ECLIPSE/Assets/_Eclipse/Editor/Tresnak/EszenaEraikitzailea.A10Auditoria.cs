using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.0: misio baten auditoria, irakurtzeko bakarrik (batchmode). Eszena ireki, neurtu eta gorde gabe ixten du:
    /// ez du eszenarik, aktiborik edo ezarpenik aldatzen. Emaitzak: docs/qa/tresnak/ txostena eta -eclipseIrteera karpetako
    /// fitxategiak (markdown eta CSV). Neurketak:
    /// - Hutsuneak: lagin-puntu bakoitzetik (oinez eskuragarria; pasarela eta eskailerak barne) kuboaren sei aurpegiak eta
    ///   hirugarren pertsonako zortzi ikuspegi errendatzen dira atzealde magentarekin. Magenta geratzen den pixelean ez da
    ///   ezer marraztu: jokoan zerua (skybox) ikusten da han. Bi aldiz, oklusio-datuekin eta gabe.
    /// - Sailkapena: pixel hutsen izpiak renderer-en mailekin alderatzen dira (aurrebista-eszena bateko MeshCollider-ak):
    ///   geometriarik ez, aurpegi bakarreko gainazala atzetik ikusita, edo geometria egon arren marraztu gabe.
    /// - Kamera: jokoaren arau bera (EsploratzaileKontrola: SphereCast 0,2 m burutik sorbaldara) eta kamera barruko
    ///   bolumenetik kanpo, ikusizko gainazal baten atzean edo near-planoa gainazal batean sartuta geratzen den.
    /// - Argiztapena: inbentarioa, Light Probe-en SH balioak, denbora errealeko argiak (hormak zeharkatzen dituztenak barne),
    ///   islapen-probe-en estaldura eta material emisiboak.
    /// Pixelak zenbatu egiten dira, ez dira gordetzen (Asset Store-ko aktiboak ageri dira). -eclipseA10IonKapturak-ekin
    /// bakarrik gordetzen dira kasu okerrenen argazkiak, Ion-ek berrikusteko (agenteak ez ditu irekitzen).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string A10Marka = "ECL_A10AUDITORIA";
        private const float A10BuruAltuera = 1.65f;
        private const float A10KameraErradioa = 0.2f;
        private static readonly Vector3 A10Sorbalda = new Vector3(0.45f, 0f, -2.2f);
        private static readonly int[] A10Pitchak = { -60, -30, 0, 15, 30, 45, 60, 85 };

        private sealed class A10Bolumena
        {
            public string Izena;
            public Bounds Kaxa;
            public bool Pasilloa;
        }

        private sealed class A10Puntua
        {
            public Vector3 Oinak;
            public A10Bolumena Bol;
            public float ShHoriz;
            public Color ShKolorea;
            public float ShGoia;
            public float ZoruSh;
            public float DenboraErreala;
            public float Iragazia;
            public float ProbeHurbilena;
            public bool IslapenProbe;
            public float HutsaEz;
            public float HutsaBai;
            public float HutsaEz3P;
            public float HutsaBai3P;
        }

        private sealed class A10Malla
        {
            public Renderer Renderer;
            public Mesh Mesh;
            public bool Ispilua;
        }

        /// <summary>
        /// A10.3: argi bakoitzetik 256 izpi (Fibonacci esfera) ikusten den geometriaren aurka, labean itzala egiten duten renderer-ak bakarrik
        /// (ContributeGI eta itzala botatzen dutenak), bi aldeetatik (queriesHitBackfaces): argia horma edo objektu itxi baten barruan badago,
        /// izpi ia guztiak 0,5 m baino lehen geldituko dira eta hornitutako argiak ez du ezer argituko. Irakurtzeko bakarrik.
        /// </summary>
        private static void A10ArgiIhesa(StringBuilder md, PhysicsScene fisika, Dictionary<Collider, A10Malla> mallak, Transform geometria, Informea informea, string irteera, string aurrizkia)
        {
            Vector3[] norabideak = A10Fibonacci(256);
            bool atzealdeak = Physics.queriesHitBackfaces;
            var lerroak = new List<string> { "izena,mota,modua,itzala,intentsitatea,tartea,x,y,z,ihesa_05m,ihesa_tartea_erdia,distantzia_mediana,blokeatzailea" };
            var harrapatuak = new List<string>();
            var jo = new RaycastHit[64];
            try
            {
                Physics.queriesHitBackfaces = true;
                foreach (Light a in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.enabled && l.type != LightType.Directional))
                {
                    Vector3 p = a.transform.position;
                    var blokeatzaileak = new Dictionary<Renderer, int>();
                    float[] distantziak = A10IzpiDistantziak(fisika, mallak, p, a.range, norabideak, jo, blokeatzaileak);
                    float ihesa = distantziak.Count(x => x >= A10IhesDistantzia) / (float)distantziak.Length;
                    float ihesaErdia = distantziak.Count(x => x >= a.range * 0.5f) / (float)distantziak.Length;
                    float mediana = distantziak.OrderBy(x => x).ElementAt(distantziak.Length / 2);
                    string nagusia = blokeatzaileak.Count == 0 ? "-" : A10Bidea(blokeatzaileak.OrderByDescending(x => x.Value).First().Key.transform, geometria);
                    lerroak.Add(string.Join(",", A10Csv(A10Bidea(a.transform, geometria.parent)), a.type, a.lightmapBakeType, a.shadows, F(a.intensity), F(a.range), F(p.x), F(p.y), F(p.z),
                        A10F3(ihesa), A10F3(ihesaErdia), F(mediana), A10Csv(nagusia)));
                    if (ihesa < A10Harrapatuta)
                    {
                        harrapatuak.Add($"{A10Bidea(a.transform, geometria.parent)} ({a.lightmapBakeType}, itzala {a.shadows}, {F(a.intensity)}) {V(p)}: ihesa 0,5 m-ra {ihesa:P0}, mediana {F(mediana)} m; blokeatzailea {nagusia}");
                    }
                }
            }
            finally
            {
                Physics.queriesHitBackfaces = atzealdeak;
            }

            File.WriteAllLines(Path.Combine(irteera, $"A10_{aurrizkia}_argi_ihesa.csv"), lerroak);
            md.AppendLine();
            md.AppendLine("### Argien ihesa (ikusten den geometria, labean itzala egiten dutenak; izpien % 50 baino gutxiago 0,5 m-tik harago)");
            md.AppendLine();
            md.AppendLine($"- **Harrapatutako argiak:** {harrapatuak.Count} (zerrenda osoa: A10_{aurrizkia}_argi_ihesa.csv)");
            foreach (string h in harrapatuak)
            {
                md.AppendLine($"  - {h}");
            }

            informea.Lerroa($"- **Argi harrapatuak (ihesa < % 50):** {harrapatuak.Count}");
        }

        private sealed class A10Ikuspegia
        {
            public A10Puntua Puntua;
            public string Mota;
            public Vector3 Kokapena;
            public Quaternion Biraketa;
            public float Fov;
            public float HutsaEz;
            public float HutsaBai;
            public float Ezberdin;
        }

        /// <summary>Batchmode: -eclipseMaila 1|2|3 -eclipseIrteera &lt;karpeta&gt; [-eclipseA10Urratsa 3] [-eclipseA10IonKapturak]. Ez du ezer gordetzen.</summary>
        public static void BatchA10Auditoria()
        {
            int kodea = 1;
            Scene aurrebista = default;
            bool atzeAurpegiak = Physics.queriesHitBackfaces;
            try
            {
                MailaDef d = BatchMailaLortu();
                string irteera = A10Argumentua("-eclipseIrteera", null) ?? throw new ArgumentException("Erabili: -eclipseIrteera <karpeta>");
                Directory.CreateDirectory(irteera);
                float urratsa = float.Parse(A10Argumentua("-eclipseA10Urratsa", "3"), CultureInfo.InvariantCulture);
                bool ionKapturak = Environment.GetCommandLineArgs().Contains("-eclipseA10IonKapturak");
                Stopwatch erlojua = Stopwatch.StartNew();
                Debug.Log($"{A10Marka}_HASI {d.Izena} urratsa={urratsa}");

                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: A10 auditoria (irakurtzeko bakarrik)", d.Bidea, d.Erroa);
                var md = new StringBuilder();
                md.AppendLine($"# A10.0 auditoria: {d.Izena}");
                md.AppendLine();
                md.AppendLine($"- **Data:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}; Unity {Application.unityVersion}; {SystemInfo.graphicsDeviceType} ({SystemInfo.graphicsDeviceName})");
                md.AppendLine("- **Modua:** irakurtzeko bakarrik; eszena ez da gordetzen. Pixelak zenbatu egiten dira, ez dira gordetzen.");
                md.AppendLine();

                List<A10Bolumena> bolumenak = A10Bolumenak(erroa, geometria);
                Physics.SyncTransforms();
                List<A10Puntua> puntuak = A10Laginak(bolumenak, urratsa);
                Debug.Log($"{A10Marka}_PUNTUAK {puntuak.Count} ({bolumenak.Count} bolumen)");

                A10Inbentarioa(md, d, erroa, geometria, bolumenak, informea);
                A10LightmapEstatistikak(md, geometria, bolumenak, informea);

                // Renderer-en mailak, kolisio gisa, aurrebista-eszena batean: ikusten den geometriaren aurka izpiak botatzeko.
                aurrebista = EditorSceneManager.NewPreviewScene();
                PhysicsScene fisika = aurrebista.GetPhysicsScene();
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
                Debug.Log($"{A10Marka}_MALLAK {mallak.Count} renderer kolisio gisa ({erlojua.Elapsed.TotalSeconds:0} s)");

                A10ArgiIhesa(md, fisika, mallak, geometria, informea, irteera, d.Aurrizkia);
                A10Kamera(md, puntuak, bolumenak, fisika, mallak, geometria, informea, irteera, d.Aurrizkia);
                A10Argiztapena(md, puntuak, bolumenak, erroa, informea, irteera, d.Aurrizkia);
                List<A10Ikuspegia> ikuspegiak = A10Hutsuneak(md, puntuak, bolumenak, fisika, mallak, geometria, informea, irteera, d.Aurrizkia, erlojua);
                if (ionKapturak)
                {
                    A10IonKapturak(ikuspegiak, irteera, d.Aurrizkia);
                }

                A10PuntuakIdatzi(puntuak, Path.Combine(irteera, $"A10_{d.Aurrizkia}_puntuak.csv"));
                File.WriteAllText(Path.Combine(irteera, $"A10_{d.Aurrizkia}_auditoria.md"), md.ToString());
                informea.Lerroa($"- **Xehetasunak:** {Path.Combine(irteera, $"A10_{d.Aurrizkia}_auditoria.md")} ({erlojua.Elapsed.TotalSeconds:0} s)");
                informea.AmaituOndo($"{puntuak.Count} lagin-puntu, {ikuspegiak.Count} ikuspegi; eszena gorde gabe");
                Debug.Log($"{A10Marka}_OK {d.Izena} {erlojua.Elapsed.TotalSeconds:0} s");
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

        private static string A10Argumentua(string izena, string lehenetsia)
        {
            string[] argumentuak = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(argumentuak, izena);
            return i >= 0 && i + 1 < argumentuak.Length ? argumentuak[i + 1] : lehenetsia;
        }

        // ---------- Bolumenak eta lagin-puntuak ----------

        /// <summary>Salen bolumenak (Gela_* kaxak) eta pasilloenak (Pasilloa_* taldeen renderer-en kaxa, apur bat murriztuta).</summary>
        private static List<A10Bolumena> A10Bolumenak(GameObject erroa, Transform geometria)
        {
            var emaitza = new List<A10Bolumena>();
            foreach (BoxCollider k in erroa.GetComponentsInChildren<BoxCollider>(true).Where(k => k.name.StartsWith("Gela_", StringComparison.Ordinal)))
            {
                Vector3 erdia = k.transform.TransformPoint(k.center);
                Vector3 tamaina = Vector3.Scale(k.size, k.transform.lossyScale);
                emaitza.Add(new A10Bolumena { Izena = k.name.Substring(5), Kaxa = new Bounds(erdia, A10Abs(tamaina)) });
            }

            foreach (Transform t in geometria.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(PasilloAurrizkia, StringComparison.Ordinal)
                         && (t.parent == null || !t.parent.name.StartsWith(PasilloAurrizkia, StringComparison.Ordinal))))
            {
                Renderer[] rr = t.GetComponentsInChildren<Renderer>(false);
                if (rr.Length == 0)
                {
                    continue;
                }

                Bounds b = rr[0].bounds;
                foreach (Renderer r in rr)
                {
                    b.Encapsulate(r.bounds);
                }

                b.Expand(new Vector3(-0.3f, -0.2f, -0.3f));
                emaitza.Add(new A10Bolumena { Izena = t.name, Kaxa = b, Pasilloa = true });
            }

            return emaitza;
        }

        private static Vector3 A10Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>Puntua duen bolumen txikiena (salak pasilloen aurretik).</summary>
        private static A10Bolumena A10BolumenaBilatu(List<A10Bolumena> bolumenak, Vector3 p, float tartea = 0.05f)
        {
            A10Bolumena onena = null;
            float txikiena = float.MaxValue;
            foreach (A10Bolumena b in bolumenak)
            {
                Bounds k = b.Kaxa;
                k.Expand(tartea * 2f);
                if (!k.Contains(p))
                {
                    continue;
                }

                float bolumena = b.Kaxa.size.x * b.Kaxa.size.y * b.Kaxa.size.z * (b.Pasilloa ? 4f : 1f);
                if (bolumena < txikiena)
                {
                    txikiena = bolumena;
                    onena = b;
                }
            }

            return onena;
        }

        /// <summary>Bolumen bakoitzean sareta bat; zutabe bakoitzean goitik behera, oina jartzeko gainazal guztiak (zorua, pasarela, eskailerak).</summary>
        private static List<A10Puntua> A10Laginak(List<A10Bolumena> bolumenak, float urratsa)
        {
            var emaitza = new List<A10Puntua>();
            var jotakoak = new RaycastHit[32];
            foreach (A10Bolumena b in bolumenak)
            {
                Bounds k = b.Kaxa;
                int nx = Mathf.Max(1, Mathf.FloorToInt(k.size.x / urratsa));
                int nz = Mathf.Max(1, Mathf.FloorToInt(k.size.z / urratsa));
                for (int ix = 0; ix < nx; ix++)
                {
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float x = k.min.x + (ix + 0.5f) * k.size.x / nx;
                        float z = k.min.z + (iz + 0.5f) * k.size.z / nz;
                        var goia = new Vector3(x, k.max.y - 0.05f, z);
                        int n = Physics.RaycastNonAlloc(goia, Vector3.down, jotakoak, k.size.y + 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < n; i++)
                        {
                            RaycastHit jo = jotakoak[i];
                            if (jo.normal.y < 0.7f)
                            {
                                continue;
                            }

                            Vector3 oinak = jo.point;
                            if (Physics.CheckCapsule(oinak + Vector3.up * 0.35f, oinak + Vector3.up * 1.5f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            {
                                continue;
                            }

                            if (emaitza.Any(p => (p.Oinak - oinak).sqrMagnitude < 0.36f))
                            {
                                continue;
                            }

                            emaitza.Add(new A10Puntua { Oinak = oinak, Bol = b });
                        }
                    }
                }
            }

            return emaitza;
        }

        private static string A10Maila(A10Puntua p) => p.Oinak.y > 3.5f ? "goia" : p.Oinak.y > 0.6f ? "tartekoa" : "behea";

        private static Vector3 A10KameraKokapena(Vector3 burua, Quaternion biraketa, out float distantzia, out float luzera)
        {
            // A10.4: jokoaren arau bera (EsploratzaileKontrola.KameraKokapena: albokoa eta atzerakoa bi urratsetan).
            luzera = A10Sorbalda.magnitude;
            return Proba.EsploratzaileKontrola.KameraKokapena(burua, biraketa, A10Sorbalda, A10KameraErradioa, Physics.DefaultRaycastLayers, out distantzia);
        }

        private static string A10Bidea(Transform t, Transform geometria)
        {
            var zatiak = new List<string>();
            for (Transform u = t; u != null && u != geometria; u = u.parent)
            {
                zatiak.Add(u.name);
            }

            zatiak.Reverse();
            return string.Join("/", zatiak);
        }

        /// <summary>Bidearen lehen bi mailak (sala/taldea): adib. "Sorgailuak/Sabaiak".</summary>
        private static string A10Taldea(Transform t, Transform geometria)
        {
            string[] zatiak = A10Bidea(t, geometria).Split('/');
            return zatiak.Length >= 2 ? $"{zatiak[0]}/{zatiak[1]}" : zatiak[0];
        }

        // ---------- Inbentarioa ----------

        private static void A10Inbentarioa(StringBuilder md, MailaDef d, GameObject erroa, Transform geometria, List<A10Bolumena> bolumenak, Informea informea)
        {
            md.AppendLine("## 1. Inbentarioa");
            md.AppendLine();
            md.AppendLine($"- **Giro-argia:** {RenderSettings.ambientMode}, kolorea {A10K(RenderSettings.ambientLight)}, intentsitatea {F(RenderSettings.ambientIntensity)}");
            md.AppendLine($"- **Lainoa:** {(RenderSettings.fog ? "bai" : "ez")}, {RenderSettings.fogMode}, dentsitatea {RenderSettings.fogDensity.ToString("0.000", CultureInfo.InvariantCulture)}, kolorea {A10K(RenderSettings.fogColor)}");
            Material zerua = RenderSettings.skybox;
            md.AppendLine($"- **Skybox:** {(zerua != null ? $"{zerua.name} ({zerua.shader.name}; {AssetDatabase.GetAssetPath(zerua)})" : "ez")}; islapen lehenetsia: {RenderSettings.defaultReflectionMode}, intentsitatea {F(RenderSettings.reflectionIntensity)}");
            if (Lightmapping.TryGetLightingSettings(out LightingSettings ls) && ls != null)
            {
                md.AppendLine($"- **Lighting Settings:** {AssetDatabase.GetAssetPath(ls)}: {ls.lightmapper}, {ls.lightmapResolution} texel/m, {ls.lightmapMaxSize} px, padding {ls.lightmapPadding}, errebote {ls.maxBounces}, "
                              + $"lagin zuzen/zeharka/ingurune {ls.directSampleCount}/{ls.indirectSampleCount}/{ls.environmentSampleCount}, probe-biderkatzailea {ls.lightProbeSampleCountMultiplier}, "
                              + $"iragazkia {ls.filteringMode}, AO {ls.ao}, konpresioa {ls.lightmapCompression}, mixed {ls.mixedBakeMode}, norabidea {ls.directionalityMode}, baked GI {ls.bakedGI}, realtime GI {ls.realtimeGI}, autoGenerate {ls.autoGenerate}");
            }

            LightmapData[] mapak = LightmapSettings.lightmaps;
            md.AppendLine($"- **Lightmap-ak:** {mapak.Length} ({LightmapSettings.lightmapsMode}): "
                          + string.Join("; ", mapak.Select((m, i) => m.lightmapColor != null ? $"{i}: {m.lightmapColor.width}x{m.lightmapColor.height} {m.lightmapColor.format}{(m.lightmapDir != null ? " +dir" : string.Empty)}" : $"{i}: falta")));
            md.AppendLine($"- **LightingData:** {(Lightmapping.lightingDataAsset != null ? AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset) : "ez")}; **oklusio-datuak:** {StaticOcclusionCulling.umbraDataSize / 1024} KB");
            NavMeshTriangulation nav = NavMesh.CalculateTriangulation();
            md.AppendLine($"- **NavMesh:** {nav.vertices.Length} erpin, {nav.indices.Length / 3} triangelu");

            // Renderer-ak.
            Renderer[] rendererrak = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int lightmapean = 0, gi = 0, oklusore = 0, okluditu = 0, islapenStatic = 0, probeErabili = 0, rpErabili = 0, itzalik = 0, dinamikoOklusio = 0, ezgaituak = 0;
            long triangeluak = 0;
            var geruzak = new Dictionary<string, int>();
            foreach (Renderer r in rendererrak)
            {
                if (!r.enabled)
                {
                    ezgaituak++;
                    continue;
                }

                StaticEditorFlags fl = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                lightmapean += r.lightmapIndex >= 0 && r.lightmapIndex < 65534 ? 1 : 0;
                gi += (fl & StaticEditorFlags.ContributeGI) != 0 ? 1 : 0;
                oklusore += (fl & StaticEditorFlags.OccluderStatic) != 0 ? 1 : 0;
                okluditu += (fl & StaticEditorFlags.OccludeeStatic) != 0 ? 1 : 0;
                islapenStatic += (fl & StaticEditorFlags.ReflectionProbeStatic) != 0 ? 1 : 0;
                probeErabili += r.lightProbeUsage != LightProbeUsage.Off ? 1 : 0;
                rpErabili += r.reflectionProbeUsage != ReflectionProbeUsage.Off ? 1 : 0;
                itzalik += r.shadowCastingMode != ShadowCastingMode.Off ? 1 : 0;
                dinamikoOklusio += r.allowOcclusionWhenDynamic ? 1 : 0;
                triangeluak += EbidentziaKapturak.Triangeluak(r);
                string geruza = LayerMask.LayerToName(r.gameObject.layer);
                geruzak.TryGetValue(geruza, out int g);
                geruzak[geruza] = g + 1;
            }

            md.AppendLine($"- **Renderer-ak:** {rendererrak.Length} ({ezgaituak} desgaituta), {triangeluak:N0} triangelu; lightmap-ean {lightmapean}; ContributeGI {gi}; Occluder {oklusore}; Occludee {okluditu}; "
                          + $"ReflectionProbeStatic {islapenStatic}; Light Probe erabiltzen {probeErabili}; Reflection Probe erabiltzen {rpErabili}; itzala botatzen {itzalik}; allowOcclusionWhenDynamic {dinamikoOklusio}");
            md.AppendLine($"- **Geruzak:** {string.Join(", ", geruzak.OrderByDescending(x => x.Value).Select(x => $"{(string.IsNullOrEmpty(x.Key) ? "?" : x.Key)} {x.Value}"))}; **LODGroup:** {UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length}");
            informea.Lerroa($"- **Renderer-ak:** {rendererrak.Length}; lightmap-ean {lightmapean}; Occluder {oklusore}; Occludee {okluditu}; oklusio-datuak {StaticOcclusionCulling.umbraDataSize / 1024} KB");

            // Argiak.
            Light[] argiak = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            md.AppendLine($"- **Argiak:** {argiak.Length}: " + string.Join("; ", argiak.GroupBy(a => $"{a.type} {a.lightmapBakeType}{(a.bakingOutput.isBaked ? " (hornituta)" : string.Empty)} itzala={a.shadows}{(a.enabled && a.gameObject.activeInHierarchy ? string.Empty : " desgaituta")}")
                .OrderByDescending(g => g.Count()).Select(g => $"{g.Count()} × {g.Key} [{F(g.Min(a => a.intensity))}–{F(g.Max(a => a.intensity))}, tartea {F(g.Min(a => a.range))}–{F(g.Max(a => a.range))} m]")));
            var argiLerroak = new List<string> { "izena,bolumena,mota,modua,hornituta,intentsitatea,tartea,kolorea,itzala,renderMode,gaituta,x,y,z,kolisio_barruan" };
            var harrapatuak = new List<string>();
            Physics.SyncTransforms();
            foreach (Light a in argiak)
            {
                Vector3 p = a.transform.position;
                A10Bolumena b = A10BolumenaBilatu(bolumenak, p, 0.6f);
                // Kolisio solido baten barruan dagoen argia (adib. barne-horma batean): hornitzean ez du ezer argitzen. Kameraren kolisioak ez dira kontuan hartzen.
                Collider barrukoa = Physics.OverlapSphere(p, 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .FirstOrDefault(k => !(k is MeshCollider mk && A10KameraKolisioaDa(mk)));
                string barrukoIzena = barrukoa == null ? "-" : A10Bidea(barrukoa.transform, geometria.parent);
                if (barrukoa != null && a.enabled && a.gameObject.activeInHierarchy)
                {
                    harrapatuak.Add($"{A10Bidea(a.transform, geometria.parent)} {V(p)} → {barrukoIzena}");
                }

                argiLerroak.Add(string.Join(",", A10Csv(A10Bidea(a.transform, geometria.parent)), A10Csv(b?.Izena ?? "-"), a.type, a.lightmapBakeType, a.bakingOutput.isBaked, F(a.intensity), F(a.range),
                    A10Csv(A10K(a.color)), a.shadows, a.renderMode, a.enabled && a.gameObject.activeInHierarchy, F(p.x), F(p.y), F(p.z), A10Csv(barrukoIzena)));
            }

            md.AppendLine($"- **Argien zerrenda:** A10_{d.Aurrizkia}_argiak.csv");
            md.AppendLine($"- **Kolisio solido baten barruan dauden argi aktiboak:** {harrapatuak.Count}");
            foreach (string h in harrapatuak)
            {
                md.AppendLine($"  - {h}");
            }

            informea.Lerroa($"- **Argiak kolisio solido barruan:** {harrapatuak.Count}");
            File.WriteAllLines(Path.Combine(A10Argumentua("-eclipseIrteera", "."), $"A10_{d.Aurrizkia}_argiak.csv"), argiLerroak);

            // Material emisiboak, aldebikoak eta gardenak.
            var materialak = new Dictionary<Material, List<Renderer>>();
            foreach (Renderer r in rendererrak.Where(x => x.enabled))
            {
                foreach (Material m in r.sharedMaterials.Where(m => m != null))
                {
                    if (!materialak.TryGetValue(m, out List<Renderer> zerrenda))
                    {
                        materialak[m] = zerrenda = new List<Renderer>();
                    }

                    zerrenda.Add(r);
                }
            }

            var emisiboak = new List<string>();
            int aldebiko = 0, garden = 0;
            foreach (KeyValuePair<Material, List<Renderer>> e in materialak.OrderBy(e => e.Key.name, StringComparer.Ordinal))
            {
                Material m = e.Key;
                aldebiko += m.HasProperty("_Cull") && Mathf.Approximately(m.GetFloat("_Cull"), 0f) ? 1 : 0;
                garden += m.HasProperty("_Surface") && Mathf.Approximately(m.GetFloat("_Surface"), 1f) ? 1 : 0;
                bool emisioa = m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.01f;
                if (!emisioa)
                {
                    continue;
                }

                string bidea = AssetDatabase.GetAssetPath(m);
                string jatorria = bidea.StartsWith("Assets/ThirdParty", StringComparison.Ordinal) ? "kit" : bidea.StartsWith("Assets/", StringComparison.Ordinal) ? "propioa" : "instantzia";
                int giRenderer = e.Value.Count(r => (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) != 0);
                emisiboak.Add($"{m.name} ({jatorria}): emisioa {F(m.GetColor("_EmissionColor").maxColorComponent)}, GI-flag {m.globalIlluminationFlags}, {e.Value.Count} renderer ({giRenderer} GI-n)");
            }

            md.AppendLine($"- **Materialak:** {materialak.Count}; aldebikoak (_Cull 0) {aldebiko}; gardenak {garden}; emisiboak {emisiboak.Count}");
            md.AppendLine();
            A10Atala(md, "Material emisiboak", emisiboak);

            // Islapen-probeak.
            ReflectionProbe[] rp = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var rpLerroak = new List<string>();
            foreach (ReflectionProbe p in rp.OrderBy(p => p.name, StringComparer.Ordinal))
            {
                Bounds b = p.bounds;
                A10Bolumena non = A10BolumenaBilatu(bolumenak, b.center, 0.6f);
                float kanpo = non != null ? 1f - A10Ebakidura(b, non.Kaxa) / Mathf.Max(0.001f, b.size.x * b.size.y * b.size.z) : 1f;
                rpLerroak.Add($"{p.name}: {non?.Izena ?? "bolumenik ez"}; {p.mode}, {p.resolution} px, box {(p.boxProjection ? "bai" : "ez")}, garrantzia {p.importance}, nahasketa {F(p.blendDistance)} m, "
                              + $"kaxa {V(b.size)}, kaxaren {Mathf.RoundToInt(kanpo * 100f)} % bere bolumenetik kanpo; testura {(p.bakedTexture != null ? "bai" : "EZ")}{(p.enabled && p.gameObject.activeInHierarchy ? string.Empty : "; desgaituta")}");
            }

            md.AppendLine($"- **Reflection Probe:** {rp.Length}; testurarik gabe {rp.Count(p => p.bakedTexture == null)}; box projection {rp.Count(p => p.boxProjection)}");
            A10Atala(md, "Reflection Probe-ak", rpLerroak);

            // Light Probe-ak bolumenka eta solidoen barruan.
            LightProbes lp = LightmapSettings.lightProbes;
            var probeBolumenka = new Dictionary<string, int>();
            var probeAltuerak = new Dictionary<string, (float Min, float Max)>();
            int barruan = 0, beltzak = 0;
            if (lp != null)
            {
                for (int i = 0; i < lp.count; i++)
                {
                    Vector3 p = lp.positions[i];
                    A10Bolumena b = A10BolumenaBilatu(bolumenak, p, 0.3f);
                    string izena = b?.Izena ?? "bolumenetik kanpo";
                    probeBolumenka.TryGetValue(izena, out int n);
                    probeBolumenka[izena] = n + 1;
                    float altuera = b != null ? p.y - b.Kaxa.min.y : p.y;
                    probeAltuerak[izena] = probeAltuerak.TryGetValue(izena, out var ma) ? (Mathf.Min(ma.Min, altuera), Mathf.Max(ma.Max, altuera)) : (altuera, altuera);
                    barruan += Physics.CheckSphere(p, 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? 1 : 0;
                    SphericalHarmonicsL2 sh = lp.bakedProbes[i];
                    beltzak += Mathf.Abs(sh[0, 0]) + Mathf.Abs(sh[1, 0]) + Mathf.Abs(sh[2, 0]) < 0.001f ? 1 : 0;
                }
            }

            // A10.3: probe atipikoak: L0 luminantzia bere 6 bizilagun hurbilenen (2,5 m-ra) medianaren 3 aldiz baino gehiago (eta > 0,05).
            //    Probe bakar batek bidegurutze oso bat argitzen du interpolazioan (A10.3, M2 J2: probe bat 0,62, bizilagunak 0,07–0,13).
            var atipikoak = new List<string>();
            if (lp != null)
            {
                float[] l0 = new float[lp.count];
                for (int i = 0; i < lp.count; i++)
                {
                    SphericalHarmonicsL2 sh = lp.bakedProbes[i];
                    l0[i] = 0.2126f * sh[0, 0] + 0.7152f * sh[1, 0] + 0.0722f * sh[2, 0];
                }

                for (int i = 0; i < lp.count; i++)
                {
                    Vector3 p = lp.positions[i];
                    List<float> bizilagunak = Enumerable.Range(0, lp.count).Where(j => j != i && (lp.positions[j] - p).sqrMagnitude <= 6.25f)
                        .OrderBy(j => (lp.positions[j] - p).sqrMagnitude).Take(6).Select(j => l0[j]).OrderBy(x => x).ToList();
                    if (bizilagunak.Count < 3)
                    {
                        continue;
                    }

                    float mediana = bizilagunak[bizilagunak.Count / 2];
                    if (l0[i] > 0.05f && l0[i] > 3f * Mathf.Max(mediana, 0.005f))
                    {
                        atipikoak.Add($"probe {i} {V(p)} ({A10BolumenaBilatu(bolumenak, p, 0.3f)?.Izena ?? "-"}): L0 {l0[i]:0.000}, bizilagunen mediana {mediana:0.000} (×{l0[i] / Mathf.Max(mediana, 0.005f):0.0})");
                    }
                }
            }

            md.AppendLine($"- **Light Probe atipikoak (bizilagunen medianaren ×3 baino gehiago):** {atipikoak.Count}");
            foreach (string at in atipikoak.Take(40))
            {
                md.AppendLine($"  - {at}");
            }

            informea.Lerroa($"- **Light Probe atipikoak:** {atipikoak.Count}");
            md.AppendLine($"- **Light Probe:** {lp?.count ?? 0}; kolisio solido baten barruan {barruan}; ia beltzak {beltzak}; probe gabeko bolumenak: "
                          + string.Join(", ", bolumenak.Where(b => !probeBolumenka.ContainsKey(b.Izena)).Select(b => b.Izena)));
            A10Atala(md, "Light Probe-ak bolumenka", probeBolumenka.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key}: {x.Value} (zorutik {F(probeAltuerak[x.Key].Min)}–{F(probeAltuerak[x.Key].Max)} m{(bolumenak.FirstOrDefault(b => b.Izena == x.Key) is A10Bolumena bb ? $"; bolumenaren altuera {F(bb.Kaxa.size.y)} m" : string.Empty)})").ToList());
            informea.Lerroa($"- **Argiak:** {argiak.Length}; **Reflection Probe:** {rp.Length}; **Light Probe:** {lp?.count ?? 0} (solidoan {barruan}, beltzak {beltzak}); **lightmap:** {mapak.Length}");

            // Bolumenak eta datuetan ez dauden taldeak (zaharrak).
            var espero = new HashSet<string>(d.Loturak.Select(l => l.B != null ? $"Pasilloa_{l.A}_{l.B}" : $"Pasilloa_{l.A}_itsua_{l.Gurutzea}"), StringComparer.Ordinal);
            var zaharrak = new List<string>();
            foreach (Transform t in geometria.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(PasilloAurrizkia, StringComparison.Ordinal) && t.parent == geometria))
            {
                if (!espero.Contains(t.name))
                {
                    zaharrak.Add($"{t.name}: {t.GetComponentsInChildren<Renderer>(true).Length} renderer, {t.GetComponentsInChildren<Collider>(true).Length} kolisio, {t.GetComponentsInChildren<Light>(true).Length} argi, {t.GetComponentsInChildren<Transform>(true).Length - 1} transform");
                }
            }

            var gelaIzenak = new HashSet<string>(d.Gelak.Select(g => g.Izena), StringComparer.Ordinal);
            gelaIzenak.UnionWith(espero.Select(e => "C_" + e));
            zaharrak.AddRange(bolumenak.Where(b => !b.Pasilloa && !gelaIzenak.Contains(b.Izena)).Select(b => $"Gela_{b.Izena}: datuetan ez dagoen sala-bolumena"));
            md.AppendLine($"- **Bolumenak:** {bolumenak.Count(b => !b.Pasilloa)} sala, {bolumenak.Count(b => b.Pasilloa)} pasillo; **datuetan ez dauden taldeak:** {zaharrak.Count}");
            A10Atala(md, "Datuetan ez dauden taldeak (zaharrak)", zaharrak);
            A10Atala(md, "Bolumenak", bolumenak.Select(b => $"{b.Izena}: {V(b.Kaxa.min)} → {V(b.Kaxa.max)}").ToList());

            // Bolumen-efektuak (Volume) eszenan.
            Volume[] bolumenEfektuak = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            A10Atala(md, "Volume osagaiak eszenan", bolumenEfektuak.Select(v => $"{v.name}: {(v.isGlobal ? "globala" : "lokala")}, lehentasuna {F(v.priority)}, pisua {F(v.weight)}, profila {(v.sharedProfile != null ? v.sharedProfile.name : "ez")}: "
                                                                                    + (v.sharedProfile != null ? string.Join(", ", v.sharedProfile.components.Select(c => $"{c.GetType().Name}{(c.active ? string.Empty : " (ez)")}")) : string.Empty)).ToList());

            // Pertsonaien renderer-ezarpenak (metadatuak bakarrik).
            var pertsonaiak = new List<string>();
            foreach (string bidea in new[] { "Assets/Resources/Jokalaria/PF_Jokalaria_HypJo.prefab", "Assets/Resources/Npc/PF_Npc_Soldadua.prefab", "Assets/Resources/Npc/PF_Npc_Zientzialaria.prefab", "Assets/Resources/Borroka/PF_Munstroa_Creep.prefab" })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
                if (prefab == null)
                {
                    pertsonaiak.Add($"{bidea}: ez dago");
                    continue;
                }

                pertsonaiak.Add($"{Path.GetFileNameWithoutExtension(bidea)}: " + string.Join("; ", prefab.GetComponentsInChildren<Renderer>(true).GroupBy(r => $"{r.GetType().Name} probe={r.lightProbeUsage} rp={r.reflectionProbeUsage} anchor={(r.probeAnchor != null ? r.probeAnchor.name : "-")} itzala={r.shadowCastingMode} jaso={r.receiveShadows}")
                    .Select(g => $"{g.Count()} × {g.Key}")));
            }

            A10Atala(md, "Pertsonaien renderer-ak (Light/Reflection Probe erabilera)", pertsonaiak);
        }

        // ---------- Lightmap-en balioak (argi-kontrastea eta zona beltzak) ----------

        /// <summary>
        /// Renderer bakoitzaren triangeluen erdiguneetan lightmap-a laginduta (UV2 × lightmapScaleOffset), taldeka (sala/taldea):
        /// p5, p50 eta p95 luminantzia eta beltz-ehunekoa. Lightmap-ak ez dira irakurgarriak: GPU-tik kopiatzen dira (memorian bakarrik).
        /// </summary>
        private static void A10LightmapEstatistikak(StringBuilder md, Transform geometria, List<A10Bolumena> bolumenak, Informea informea)
        {
            LightmapData[] mapak = LightmapSettings.lightmaps;
            var irudiak = new Texture2D[mapak.Length];
            for (int i = 0; i < mapak.Length; i++)
            {
                Texture2D jatorria = mapak[i].lightmapColor;
                if (jatorria == null)
                {
                    continue;
                }

                RenderTexture rt = RenderTexture.GetTemporary(jatorria.width, jatorria.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(jatorria, rt);
                RenderTexture aurrekoa = RenderTexture.active;
                RenderTexture.active = rt;
                var kopia = new Texture2D(jatorria.width, jatorria.height, TextureFormat.RGBAHalf, false, true);
                kopia.ReadPixels(new Rect(0, 0, jatorria.width, jatorria.height), 0, 0, false);
                kopia.Apply(false);
                RenderTexture.active = aurrekoa;
                RenderTexture.ReleaseTemporary(rt);
                irudiak[i] = kopia;
            }

            var taldeak = new Dictionary<string, List<(float Balioa, float Azalera)>>();
            foreach (MeshRenderer r in geometria.GetComponentsInChildren<MeshRenderer>(false))
            {
                int li = r.lightmapIndex;
                MeshFilter iragazkia = r.GetComponent<MeshFilter>();
                Mesh m = iragazkia != null ? iragazkia.sharedMesh : null;
                if (li < 0 || li >= irudiak.Length || irudiak[li] == null || m == null)
                {
                    continue;
                }

                Vector2[] uv = m.uv2;
                if (uv == null || uv.Length == 0)
                {
                    uv = m.uv;
                }

                if (uv == null || uv.Length == 0)
                {
                    continue;
                }

                if (!A10TriangeluCachea.TryGetValue(m, out int[] tri))
                {
                    A10TriangeluCachea[m] = tri = m.triangles;
                }

                Vector4 so = r.lightmapScaleOffset;
                int kopurua = tri.Length / 3;
                int urratsa = Mathf.Max(1, kopurua / 300);
                string taldea = A10Taldea(r.transform, geometria);
                if (!taldeak.TryGetValue(taldea, out List<(float Balioa, float Azalera)> zerrenda))
                {
                    taldeak[taldea] = zerrenda = new List<(float Balioa, float Azalera)>();
                }

                // Barrura begira dauden aurpegiak bakarrik (jokalariak ikusten dituenak), azaleraren arabera haztatuta.
                string sala = taldea.Split('/')[0];
                A10Bolumena bol = bolumenak.FirstOrDefault(b => b.Izena == sala) ?? bolumenak.FirstOrDefault(b => b.Izena == "C_" + sala);
                Vector3[] erpinak = A10Erpinak(m);
                Vector3 ls = r.transform.lossyScale;
                bool ispilua = ls.x * ls.y * ls.z < 0f;
                for (int t = 0; t < kopurua; t += urratsa)
                {
                    Vector3 p0 = r.transform.TransformPoint(erpinak[tri[t * 3]]);
                    Vector3 p1 = r.transform.TransformPoint(erpinak[tri[t * 3 + 1]]);
                    Vector3 p2 = r.transform.TransformPoint(erpinak[tri[t * 3 + 2]]);
                    Vector3 gurutzea = Vector3.Cross(p1 - p0, p2 - p0);
                    float azalera = gurutzea.magnitude * 0.5f;
                    if (azalera < 1e-5f)
                    {
                        continue;
                    }

                    Vector3 normala = (ispilua ? -gurutzea : gurutzea) / (azalera * 2f);
                    Vector3 erdigunea = (p0 + p1 + p2) / 3f;
                    if (bol != null && Vector3.Dot(normala, bol.Kaxa.center - erdigunea) <= 0f)
                    {
                        continue;
                    }

                    // Triangelu handiak (adib. bi triangeluko zoruak) azaleraren arabera hainbat puntutan laginduta.
                    int laginak = Mathf.Clamp(Mathf.CeilToInt(azalera / 0.5f), 1, 64);
                    Vector2 u0 = uv[tri[t * 3]], u1 = uv[tri[t * 3 + 1]], u2 = uv[tri[t * 3 + 2]];
                    for (int k = 0; k < laginak; k++)
                    {
                        float a = laginak == 1 ? 1f / 3f : Mathf.Repeat(0.5f + k * 0.618034f, 1f);
                        float b = laginak == 1 ? 1f / 3f : Mathf.Repeat(0.5f + k * 0.754878f, 1f);
                        if (a + b > 1f)
                        {
                            a = 1f - a;
                            b = 1f - b;
                        }

                        Vector2 c = u0 + (u1 - u0) * a + (u2 - u0) * b;
                        Color balioa = irudiak[li].GetPixelBilinear(c.x * so.x + so.z, c.y * so.y + so.w);
                        zerrenda.Add((A10Lum(balioa), azalera / laginak));
                    }
                }
            }

            foreach (Texture2D t in irudiak.Where(t => t != null))
            {
                UnityEngine.Object.DestroyImmediate(t);
            }

            md.AppendLine();
            md.AppendLine("### Lightmap-en luminantzia taldeka (lineala; barrura begira dauden triangeluak, azaleraren arabera haztatuta)");
            md.AppendLine();
            md.AppendLine("| Taldea | Laginak (azalera) | p5 | p50 | p95 | max | p95/p5 | < 0,01 (azalera %) |");
            md.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
            int ilunak = 0;
            foreach (KeyValuePair<string, List<(float Balioa, float Azalera)>> e in taldeak.Where(e => e.Value.Count >= 20).OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                List<(float Balioa, float Azalera)> l = e.Value.OrderBy(x => x.Balioa).ToList();
                float guztira = l.Sum(x => x.Azalera);
                float P(float q)
                {
                    float metatua = 0f;
                    foreach ((float balioa, float azalera) in l)
                    {
                        metatua += azalera;
                        if (metatua >= q * guztira)
                        {
                            return balioa;
                        }
                    }

                    return l[l.Count - 1].Balioa;
                }

                float p5 = P(0.05f);
                float p95 = P(0.95f);
                float beltzak = l.Where(x => x.Balioa < 0.01f).Sum(x => x.Azalera) * 100f / Mathf.Max(guztira, 1e-6f);
                ilunak += beltzak > 25f ? 1 : 0;
                md.AppendLine($"| {e.Key} | {l.Count} ({F(guztira)} m²) | {A10F3(p5)} | {A10F3(P(0.5f))} | {A10F3(p95)} | {A10F3(l[l.Count - 1].Balioa)} | {(p5 > 0.0001f ? F(p95 / p5) : "∞")} | {F(beltzak)} |");
            }

            informea.Lerroa($"- **Lightmap-ak taldeka:** {taldeak.Count} talde; % 25 baino gehiago beltz dituztenak: {ilunak}");

            // Taldeen parte-hartzea GI-n: lightmap-a, ContributeGI eta Receive GI (Light Probe-ak) renderer kopuruka.
            md.AppendLine();
            md.AppendLine("### GI-parte-hartzea taldeka (renderer-ak: guztira · lightmap-ean · ContributeGI · Receive GI = Light Probes)");
            md.AppendLine();
            foreach (IGrouping<string, MeshRenderer> g in geometria.GetComponentsInChildren<MeshRenderer>(false).GroupBy(x => A10Taldea(x.transform, geometria)).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                int lm = g.Count(x => x.lightmapIndex >= 0 && x.lightmapIndex < 65534);
                int gi = g.Count(x => (GameObjectUtility.GetStaticEditorFlags(x.gameObject) & StaticEditorFlags.ContributeGI) != 0);
                int probe = g.Count(x => x.receiveGI == ReceiveGI.LightProbes);
                if (lm != g.Count() || gi != g.Count())
                {
                    md.AppendLine($"- {g.Key}: {g.Count()} · {lm} · {gi} · {probe}");
                }
            }
        }

        // ---------- Kamera ----------

        private static void A10Kamera(StringBuilder md, List<A10Puntua> puntuak, List<A10Bolumena> bolumenak, PhysicsScene fisika, Dictionary<Collider, A10Malla> mallak, Transform geometria,
            Informea informea, string irteera, string aurrizkia)
        {
            var lerroak = new List<string> { "bolumena,maila,oinak_x,oinak_y,oinak_z,yaw,pitch,kamera_x,kamera_y,kamera_z,distantzia,kanpoan,zeharkatu,hurbil,gainazala" };
            var bolumenka = new Dictionary<string, (int Guztiak, int Kanpoan, int Zeharkatu, int Hurbil)>();
            var gainazalak = new Dictionary<string, int>();
            var gainjarriak = new Collider[8];
            Physics.queriesHitBackfaces = false;
            int guztira = 0, kanpoGuztira = 0, zeharGuztira = 0, hurbilGuztira = 0;
            foreach (A10Puntua p in puntuak)
            {
                Vector3 burua = p.Oinak + Vector3.up * A10BuruAltuera;
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    foreach (int pitch in A10Pitchak)
                    {
                        Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                        Physics.queriesHitBackfaces = false;
                        Vector3 kamera = A10KameraKokapena(burua, q, out float distantzia, out _);
                        bool kanpoan = A10BolumenaBilatu(bolumenak, kamera) == null;
                        Physics.queriesHitBackfaces = true;
                        string gainazala = string.Empty;
                        bool zeharkatu = false;
                        Vector3 norabidea = kamera - burua;
                        if (distantzia > 0.02f && fisika.Raycast(burua, norabidea.normalized, out RaycastHit jo, distantzia, ~0, QueryTriggerInteraction.Ignore))
                        {
                            zeharkatu = true;
                            gainazala = mallak.TryGetValue(jo.collider, out A10Malla a) ? A10Bidea(a.Renderer.transform, geometria) : jo.collider.name;
                        }

                        bool hurbil = fisika.OverlapSphere(kamera, 0.08f, gainjarriak, ~0, QueryTriggerInteraction.Ignore) > 0;
                        Physics.queriesHitBackfaces = false;
                        guztira++;
                        kanpoGuztira += kanpoan ? 1 : 0;
                        zeharGuztira += zeharkatu ? 1 : 0;
                        hurbilGuztira += hurbil ? 1 : 0;
                        bolumenka.TryGetValue(p.Bol.Izena, out var b);
                        bolumenka[p.Bol.Izena] = (b.Guztiak + 1, b.Kanpoan + (kanpoan ? 1 : 0), b.Zeharkatu + (zeharkatu ? 1 : 0), b.Hurbil + (hurbil ? 1 : 0));
                        if (zeharkatu)
                        {
                            gainazalak.TryGetValue(gainazala, out int n);
                            gainazalak[gainazala] = n + 1;
                        }

                        if (kanpoan || zeharkatu || hurbil)
                        {
                            lerroak.Add(string.Join(",", A10Csv(p.Bol.Izena), A10Maila(p), F(p.Oinak.x), F(p.Oinak.y), F(p.Oinak.z), yaw, pitch, F(kamera.x), F(kamera.y), F(kamera.z), F(distantzia),
                                kanpoan, zeharkatu, hurbil, A10Csv(gainazala)));
                        }
                    }
                }
            }

            File.WriteAllLines(Path.Combine(irteera, $"A10_{aurrizkia}_kamera.csv"), lerroak);
            md.AppendLine();
            md.AppendLine("## 2. Hirugarren pertsonako kamera (jokoaren araua)");
            md.AppendLine();
            md.AppendLine($"- **Kamerak:** {guztira} ({puntuak.Count} puntu × 8 yaw × {A10Pitchak.Length} pitch); **barruko bolumenetik kanpo:** {kanpoGuztira} ({A10Ehuneko(kanpoGuztira, guztira)}); "
                          + $"**ikusizko gainazal bat zeharkatuta (kolisiorik ez):** {zeharGuztira} ({A10Ehuneko(zeharGuztira, guztira)}); **near-planoa gainazal batean (< 8 cm):** {hurbilGuztira} ({A10Ehuneko(hurbilGuztira, guztira)})");
            A10Atala(md, "Bolumenka (kanpoan / zeharkatuta / hurbil)", bolumenka.OrderByDescending(x => x.Value.Kanpoan + x.Value.Zeharkatu).Select(x => $"{x.Key}: {x.Value.Guztiak} kamera; kanpoan {x.Value.Kanpoan}; zeharkatuta {x.Value.Zeharkatu}; hurbil {x.Value.Hurbil}").ToList());
            A10Atala(md, "Zeharkatutako gainazalak (taldea)", gainazalak.OrderByDescending(x => x.Value).Take(25).Select(x => $"{x.Key}: {x.Value}").ToList());
            informea.Lerroa($"- **Kamera:** {guztira}; kanpoan {kanpoGuztira}; gainazala zeharkatuta {zeharGuztira}; near-planoa gainazalean {hurbilGuztira}");
        }

        // ---------- Argiztapena lagin-puntuetan ----------

        private static void A10Argiztapena(StringBuilder md, List<A10Puntua> puntuak, List<A10Bolumena> bolumenak, GameObject erroa, Informea informea, string irteera, string aurrizkia)
        {
            LightProbes lp = LightmapSettings.lightProbes;
            Light[] argiak = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(a => a.enabled && a.lightmapBakeType != LightmapBakeType.Baked).ToArray();
            ReflectionProbe[] rp = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(p => p.enabled).ToArray();
            Vector3[] norabideak = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up };
            var emaitzak = new Color[norabideak.Length];
            Vector3[] probeKokapenak = lp != null ? lp.positions : Array.Empty<Vector3>();
            foreach (A10Puntua p in puntuak)
            {
                Vector3 bularra = p.Oinak + Vector3.up * 1.2f;
                LightProbes.GetInterpolatedProbe(bularra, null, out SphericalHarmonicsL2 sh);
                sh.Evaluate(norabideak, emaitzak);
                p.ShHoriz = (A10Lum(emaitzak[0]) + A10Lum(emaitzak[1]) + A10Lum(emaitzak[2]) + A10Lum(emaitzak[3])) * 0.25f;
                // Kolorea (lau norabide horizontalen batez bestekoa): salen nortasun-kolorea mantentzen dela egiaztatzeko.
                p.ShKolorea = (emaitzak[0] + emaitzak[1] + emaitzak[2] + emaitzak[3]) * 0.25f;
                p.ShGoia = A10Lum(emaitzak[4]);
                LightProbes.GetInterpolatedProbe(p.Oinak + Vector3.up * 0.3f, null, out SphericalHarmonicsL2 zorua);
                zorua.Evaluate(norabideak, emaitzak);
                p.ZoruSh = A10Lum(emaitzak[4]);
                p.ProbeHurbilena = probeKokapenak.Length > 0 ? probeKokapenak.Min(k => (k - bularra).magnitude) : -1f;
                p.IslapenProbe = rp.Any(r => r.bounds.Contains(bularra));

                // Denbora errealeko argiak (URP-ren erorketa): ikusgai daudenak eta hormak zeharkatzen dituztenak (itzalik gabe, URP-k ez ditu mozten).
                foreach (Light a in argiak)
                {
                    Vector3 l = a.transform.position - bularra;
                    float d2 = l.sqrMagnitude;
                    float r2 = a.range * a.range;
                    if (a.type == LightType.Directional || d2 >= r2)
                    {
                        continue;
                    }

                    float f = d2 / r2;
                    float leuna = Mathf.Clamp01(1f - f * f);
                    float ahultzea = leuna * leuna / Mathf.Max(d2, 0.0001f);
                    if (a.type == LightType.Spot)
                    {
                        float kanpo = Mathf.Cos(Mathf.Deg2Rad * a.spotAngle * 0.5f);
                        float barne = Mathf.Cos(Mathf.Deg2Rad * a.innerSpotAngle * 0.5f);
                        float k = 1f / Mathf.Max(barne - kanpo, 0.001f);
                        float s = Mathf.Clamp01(Vector3.Dot(a.transform.forward, -l.normalized) * k - kanpo * k);
                        ahultzea *= s * s;
                    }

                    Color c = a.color.linear * a.intensity;
                    if (a.useColorTemperature)
                    {
                        c *= Mathf.CorrelatedColorTemperatureToRGB(a.colorTemperature);
                    }

                    // Gainazal horizontal onenarekiko (pertsonaiaren albo argituena).
                    Vector3 ln = l.normalized;
                    float ndl = Mathf.Max(Mathf.Abs(ln.x), Mathf.Abs(ln.z));
                    float ekarpena = A10Lum(c) * ahultzea * ndl;
                    bool ikusgai = !Physics.Linecast(bularra, a.transform.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (ikusgai)
                    {
                        p.DenboraErreala += ekarpena;
                    }
                    else
                    {
                        p.Iragazia += ekarpena;
                    }
                }
            }

            // Kasko-argiaren betegarria (JokalariArgia): kamera lehenetsian, HypJo-ren bizkarrean.
            Vector3 kameraLokala = new Vector3(0f, A10BuruAltuera, 0f) + A10Sorbalda + new Vector3(0f, 0f, 0.3f);
            float bd2 = (kameraLokala - new Vector3(0f, 1.2f, 0f)).sqrMagnitude;
            float bf = bd2 / (6.5f * 6.5f);
            float betegarria = A10Lum(new Color(0.55f, 0.7f, 0.85f).linear * 0.7f) * Mathf.Pow(Mathf.Clamp01(1f - bf * bf), 2f) / bd2;

            md.AppendLine();
            md.AppendLine("## 3. Argiztapena lagin-puntuetan (lineala, albedo zuriko gainazala)");
            md.AppendLine();
            md.AppendLine("SH: Light Probe-ek pertsonaia dinamiko bati ematen dioten argia (hornitutako argi zuzena + zeharkakoa), 1,2 m-an, lau norabide horizontalen batez bestekoa. "
                          + "Zorua: 0,3 m-an, gora begira (zoruaren argiaren hurbilketa). DE: denbora errealeko argiak, ikusgai. Iragazia: itzalik gabeko argiak hormaren beste aldetik. "
                          + $"Kasko-argiaren betegarriak HypJo-ren bizkarrari {F(betegarria)} ematen dio (kamera lehenetsian); fokua HypJo-ren aurrean dago eta ez du HypJo argitzen.");
            md.AppendLine();
            md.AppendLine("| Bolumena | Puntuak | SH horiz. (min · batez · max) | SH gora | Zorua | DE ikusgai | Iragazia | Probe hurbilena (m) | RP gabe |");
            md.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (IGrouping<string, A10Puntua> g in puntuak.GroupBy(x => x.Bol.Izena).OrderBy(gg => gg.Average(x => x.ShHoriz)))
            {
                md.AppendLine($"| {g.Key} | {g.Count()} | {F(g.Min(p => p.ShHoriz))} · {F(g.Average(p => p.ShHoriz))} · {F(g.Max(p => p.ShHoriz))} | {F(g.Average(p => p.ShGoia))} | {F(g.Average(p => p.ZoruSh))} | "
                              + $"{F(g.Average(p => p.DenboraErreala))} | {F(g.Average(p => p.Iragazia))} | {F(g.Max(p => p.ProbeHurbilena))} | {g.Count(p => !p.IslapenProbe)} |");
            }

            informea.Lerroa($"- **Argiztapena:** SH horizontala batez beste {F(puntuak.Count > 0 ? puntuak.Average(p => p.ShHoriz) : 0f)}; RP gabeko puntuak {puntuak.Count(p => !p.IslapenProbe)}; iragazitako argia duten puntuak {puntuak.Count(p => p.Iragazia > 0.005f)}");
        }

        // ---------- Hutsuneak (errendatuta) ----------

        private static List<A10Ikuspegia> A10Hutsuneak(StringBuilder md, List<A10Puntua> puntuak, List<A10Bolumena> bolumenak, PhysicsScene fisika, Dictionary<Collider, A10Malla> mallak,
            Transform geometria, Informea informea, string irteera, string aurrizkia, Stopwatch erlojua)
        {
            // Argiak itzalita (pixel hutsentzat ez dute eraginik eta errendatzea arintzen dute); eszena ez da gordetzen.
            Light[] argiak = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var piztuta = argiak.Where(a => a.enabled).ToList();
            foreach (Light a in piztuta)
            {
                a.enabled = false;
            }

            var kameraObjektua = new GameObject("A10_Kamera") { hideFlags = HideFlags.HideAndDontSave };
            Camera kamera = kameraObjektua.AddComponent<Camera>();
            kamera.enabled = false;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = new Color(1f, 0f, 1f, 1f);
            kamera.nearClipPlane = 0.05f;
            kamera.farClipPlane = 1000f;
            kamera.allowMSAA = false;
            const int KuboBereizmena = 128;
            const int Zabalera3P = 192;
            const int Altuera3P = 108;
            var kuboRt = new RenderTexture(KuboBereizmena, KuboBereizmena, 24, RenderTextureFormat.ARGB32);
            var rt3P = new RenderTexture(Zabalera3P, Altuera3P, 24, RenderTextureFormat.ARGB32);
            var kuboIrudia = new Texture2D(KuboBereizmena, KuboBereizmena, TextureFormat.RGBA32, false);
            var irudia3P = new Texture2D(Zabalera3P, Altuera3P, TextureFormat.RGBA32, false);
            var ezPixelak = new Color32[KuboBereizmena * KuboBereizmena];
            var baiPixelak = new Color32[KuboBereizmena * KuboBereizmena];
            var ez3P = new Color32[Zabalera3P * Altuera3P];
            var bai3P = new Color32[Zabalera3P * Altuera3P];

            // Lehen errendatzea baztertu (saioko lehena beltz atera daiteke).
            kamera.fieldOfView = 90f;
            kamera.aspect = 1f;
            A10Errendatu(kamera, kuboRt, kuboIrudia, false, ezPixelak);

            var kuboa = new[]
            {
                Quaternion.LookRotation(Vector3.forward, Vector3.up), Quaternion.LookRotation(Vector3.back, Vector3.up),
                Quaternion.LookRotation(Vector3.right, Vector3.up), Quaternion.LookRotation(Vector3.left, Vector3.up),
                Quaternion.LookRotation(Vector3.up, Vector3.back), Quaternion.LookRotation(Vector3.down, Vector3.forward),
            };
            string[] kuboIzenak = { "I(+Z)", "H(-Z)", "E(+X)", "M(-X)", "gora", "behera" };
            var ikuspegiak = new List<A10Ikuspegia>();
            var zuloak = new Dictionary<string, (int Izpiak, HashSet<A10Puntua> Puntuak)>();
            var sailkapena = new Dictionary<string, int>();
            var ezMarraztuak = new Dictionary<string, int>();
            var oklusioak = new Dictionary<string, int>();
            var lerroak = new List<string> { "bolumena,maila,mota,x,y,z,yaw,pitch,fov,hutsa_oklusiorik_gabe,hutsa_oklusioarekin,ezberdin_oklusioa" };
            int zenbakia = 0;
            foreach (A10Puntua p in puntuak)
            {
                zenbakia++;
                if (zenbakia % 40 == 0)
                {
                    Debug.Log($"{A10Marka}_AURRERAPENA {zenbakia}/{puntuak.Count} {erlojua.Elapsed.TotalSeconds:0} s");
                }

                Vector3 begia = p.Oinak + Vector3.up * A10BuruAltuera;
                kamera.fieldOfView = 90f;
                kamera.aspect = 1f;
                float ezBatura = 0f, baiBatura = 0f;
                for (int f = 0; f < kuboa.Length; f++)
                {
                    kamera.transform.SetPositionAndRotation(begia, kuboa[f]);
                    int ez = A10Errendatu(kamera, kuboRt, kuboIrudia, false, ezPixelak);
                    int bai = A10Errendatu(kamera, kuboRt, kuboIrudia, true, baiPixelak);
                    float ezZatia = ez / (float)ezPixelak.Length;
                    float baiZatia = bai / (float)baiPixelak.Length;
                    ezBatura += ezZatia;
                    baiBatura += baiZatia;
                    var ik = new A10Ikuspegia { Puntua = p, Mota = $"begia {kuboIzenak[f]}", Kokapena = begia, Biraketa = kuboa[f], Fov = 90f, HutsaEz = ezZatia, HutsaBai = baiZatia, Ezberdin = A10Ezberdin(ezPixelak, baiPixelak) };
                    ikuspegiak.Add(ik);
                    lerroak.Add(string.Join(",", A10Csv(p.Bol.Izena), A10Maila(p), A10Csv(ik.Mota), F(begia.x), F(begia.y), F(begia.z), "-", "-", "90", F(ezZatia * 100f), F(baiZatia * 100f), F(ik.Ezberdin * 100f)));
                    A10Sailkatu(kamera, KuboBereizmena, KuboBereizmena, ezPixelak, baiPixelak, ez, bai, p, p.Bol, fisika, mallak, geometria, zuloak, sailkapena, ezMarraztuak, oklusioak);
                }

                p.HutsaEz = ezBatura / kuboa.Length;
                p.HutsaBai = baiBatura / kuboa.Length;

                // Hirugarren pertsona: lau yaw, horizontalean eta beherantz begira (kamera gora igotzen da).
                kamera.fieldOfView = 60f;
                kamera.aspect = Zabalera3P / (float)Altuera3P;
                float ez3Batura = 0f, bai3Batura = 0f;
                int kopuru3P = 0;
                for (int yaw = 0; yaw < 360; yaw += 90)
                {
                    foreach (int pitch in new[] { 0, 30, 55 })
                    {
                        Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                        Physics.queriesHitBackfaces = false;
                        Vector3 kokapena = A10KameraKokapena(begia, q, out _, out _);
                        kamera.transform.SetPositionAndRotation(kokapena, q);
                        int ez = A10Errendatu(kamera, rt3P, irudia3P, false, ez3P);
                        int bai = A10Errendatu(kamera, rt3P, irudia3P, true, bai3P);
                        float ezZatia = ez / (float)ez3P.Length;
                        float baiZatia = bai / (float)bai3P.Length;
                        ez3Batura += ezZatia;
                        bai3Batura += baiZatia;
                        kopuru3P++;
                        var ik = new A10Ikuspegia { Puntua = p, Mota = "3P", Kokapena = kokapena, Biraketa = q, Fov = 60f, HutsaEz = ezZatia, HutsaBai = baiZatia, Ezberdin = A10Ezberdin(ez3P, bai3P) };
                        ikuspegiak.Add(ik);
                        lerroak.Add(string.Join(",", A10Csv(p.Bol.Izena), A10Maila(p), "3P", F(kokapena.x), F(kokapena.y), F(kokapena.z), yaw, pitch, "60", F(ezZatia * 100f), F(baiZatia * 100f), F(ik.Ezberdin * 100f)));
                        A10Bolumena bol = A10BolumenaBilatu(bolumenak, kokapena) ?? p.Bol;
                        A10Sailkatu(kamera, Zabalera3P, Altuera3P, ez3P, bai3P, ez, bai, p, bol, fisika, mallak, geometria, zuloak, sailkapena, ezMarraztuak, oklusioak);
                    }
                }

                p.HutsaEz3P = ez3Batura / Mathf.Max(1, kopuru3P);
                p.HutsaBai3P = bai3Batura / Mathf.Max(1, kopuru3P);
            }

            foreach (Light a in piztuta)
            {
                a.enabled = true;
            }

            kuboRt.Release();
            rt3P.Release();
            UnityEngine.Object.DestroyImmediate(kuboIrudia);
            UnityEngine.Object.DestroyImmediate(irudia3P);
            UnityEngine.Object.DestroyImmediate(kameraObjektua);
            File.WriteAllLines(Path.Combine(irteera, $"A10_{aurrizkia}_ikuspegiak.csv"), lerroak);

            const float Muga = 0.005f;
            md.AppendLine();
            md.AppendLine("## 4. Hutsuneak: zerua ikusten den pixelak (magenta), oklusiorik gabe eta oklusio-datuekin");
            md.AppendLine();
            md.AppendLine($"Ikuspegi bat \"hutsuneduna\" da pixelen {Muga * 100f:0.0} % baino gehiago hutsik badaude. Oklusiorik gabe = geometria falta edo atzetik ikusita. "
                          + "Oklusioarekin bakarrik = oklusio-datuek (Umbra) ikusten den geometria ezkutatzen dute.");
            md.AppendLine();
            md.AppendLine("| Bolumena | Maila | Puntuak | Begia: hutsune. (ez · bai) | Begia: % batez (ez · bai) | 3P: hutsune. (ez · bai) | 3P: % batez (ez · bai) | % gehienez (ez · bai) |");
            md.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (IGrouping<string, A10Ikuspegia> g in ikuspegiak.GroupBy(x => $"{x.Puntua.Bol.Izena}|{A10Maila(x.Puntua)}").OrderByDescending(gg => gg.Average(x => x.HutsaBai)))
            {
                List<A10Ikuspegia> begiak = g.Where(i => i.Mota != "3P").ToList();
                List<A10Ikuspegia> hirug = g.Where(i => i.Mota == "3P").ToList();
                string[] zatiak = g.Key.Split('|');
                md.AppendLine($"| {zatiak[0]} | {zatiak[1]} | {g.Select(i => i.Puntua).Distinct().Count()} | {begiak.Count(i => i.HutsaEz > Muga)} · {begiak.Count(i => i.HutsaBai > Muga)} / {begiak.Count} | "
                              + $"{F(begiak.Average(i => i.HutsaEz) * 100f)} · {F(begiak.Average(i => i.HutsaBai) * 100f)} | {hirug.Count(i => i.HutsaEz > Muga)} · {hirug.Count(i => i.HutsaBai > Muga)} / {hirug.Count} | "
                              + $"{(hirug.Count > 0 ? F(hirug.Average(i => i.HutsaEz) * 100f) : "-")} · {(hirug.Count > 0 ? F(hirug.Average(i => i.HutsaBai) * 100f) : "-")} | {F(g.Max(i => i.HutsaEz) * 100f)} · {F(g.Max(i => i.HutsaBai) * 100f)} |");
            }

            int ezHutsuneak = ikuspegiak.Count(i => i.HutsaEz > Muga);
            int baiHutsuneak = ikuspegiak.Count(i => i.HutsaBai > Muga);
            int ezkutatuak = ikuspegiak.Count(i => i.Ezberdin > Muga);
            md.AppendLine();
            md.AppendLine($"- **Guztira:** {ikuspegiak.Count} ikuspegi; hutsunedunak oklusiorik gabe {ezHutsuneak} ({A10Ehuneko(ezHutsuneak, ikuspegiak.Count)}), oklusio-datuekin {baiHutsuneak} ({A10Ehuneko(baiHutsuneak, ikuspegiak.Count)})");
            A10Atala(md, "Izpi hutsen sailkapena (oklusiorik gabe; laginketa 1/16)", sailkapena.OrderByDescending(x => x.Value).Select(x => $"{x.Key}: {x.Value}").ToList());
            A10Atala(md, "Zuloen kokapena: izpia bolumenetik ateratzen den lekua (1 m-ko gelaxkak; izpiak · puntuak)", zuloak.OrderByDescending(x => x.Value.Puntuak.Count * 1000 + x.Value.Izpiak).Take(40)
                .Select(x => $"{x.Key}: {x.Value.Izpiak} izpi · {x.Value.Puntuak.Count} puntu").ToList());
            A10Atala(md, "Atzetik ikusitako edo marraztu gabeko gainazalak (taldea)", ezMarraztuak.OrderByDescending(x => x.Value).Take(25).Select(x => $"{x.Key}: {x.Value}").ToList());
            A10Atala(md, "Oklusio-datuek ezkutatutako gainazalak (taldea; oklusioarekin bakarrik hutsik)", oklusioak.OrderByDescending(x => x.Value).Take(30).Select(x => $"{x.Key}: {x.Value}").ToList());
            A10Atala(md, "Ikuspegi okerrenak (oklusioarekin)", ikuspegiak.OrderByDescending(i => i.HutsaBai).Take(15)
                .Select(i => $"{i.Puntua.Bol.Izena} {A10Maila(i.Puntua)} {i.Mota} {V(i.Kokapena)} yaw/pitch {F(i.Biraketa.eulerAngles.y)}/{F(i.Biraketa.eulerAngles.x)}: oklusiorik gabe {F(i.HutsaEz * 100f)} %, oklusioarekin {F(i.HutsaBai * 100f)} %").ToList());
            A10Atala(md, "Ikuspegi okerrenak (oklusiorik gabe)", ikuspegiak.OrderByDescending(i => i.HutsaEz).Take(15)
                .Select(i => $"{i.Puntua.Bol.Izena} {A10Maila(i.Puntua)} {i.Mota} {V(i.Kokapena)} yaw/pitch {F(i.Biraketa.eulerAngles.y)}/{F(i.Biraketa.eulerAngles.x)}: oklusiorik gabe {F(i.HutsaEz * 100f)} %, oklusioarekin {F(i.HutsaBai * 100f)} %").ToList());
            md.AppendLine($"- **Oklusioak ikusgai dagoen geometria ezkutatzen duen ikuspegiak (pixelen > % {Muga * 100f:0.0} desberdin, zerua izan ala ez):** {ezkutatuak} ({A10Ehuneko(ezkutatuak, ikuspegiak.Count)}); gehienez {F(ikuspegiak.Count > 0 ? ikuspegiak.Max(i => i.Ezberdin) * 100f : 0f)} %");
            informea.Lerroa($"- **Hutsuneak:** {ikuspegiak.Count} ikuspegi; oklusiorik gabe {ezHutsuneak}; oklusio-datuekin {baiHutsuneak}; oklusioak ezkutatutako geometria {ezkutatuak}");
            return ikuspegiak;
        }

        /// <summary>Errendatu eta pixel magentak zenbatu. Pixelak ez dira gordetzen.</summary>
        private static int A10Errendatu(Camera kamera, RenderTexture rt, Texture2D irudia, bool oklusioa, Color32[] pixelak)
        {
            kamera.useOcclusionCulling = oklusioa;
            kamera.targetTexture = rt;
            kamera.Render();
            RenderTexture.active = rt;
            irudia.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            RenderTexture.active = null;
            kamera.targetTexture = null;
            NativeArray<Color32> datuak = irudia.GetPixelData<Color32>(0);
            datuak.CopyTo(pixelak);
            int n = 0;
            for (int i = 0; i < pixelak.Length; i++)
            {
                Color32 c = pixelak[i];
                if (c.r >= 250 && c.g <= 6 && c.b >= 250)
                {
                    n++;
                }
            }

            return n;
        }

        private static bool A10Magenta(Color32 c) => c.r >= 250 && c.g <= 6 && c.b >= 250;

        /// <summary>Oklusiorik gabe eta oklusioarekin desberdin dauden pixelen zatia (kanal batean > 12): oklusioak ezkutatutako geometria.</summary>
        private static float A10Ezberdin(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (Mathf.Abs(a[i].r - b[i].r) > 12 || Mathf.Abs(a[i].g - b[i].g) > 12 || Mathf.Abs(a[i].b - b[i].b) > 12)
                {
                    n++;
                }
            }

            return n / (float)a.Length;
        }

        /// <summary>Pixel hutsen izpiak (laginketa 1/16) renderer-en mailen aurka: zergatik dagoen hutsik eta zein lekutatik irteten den.</summary>
        private static void A10Sailkatu(Camera kamera, int w, int h, Color32[] ez, Color32[] bai, int ezKop, int baiKop, A10Puntua p, A10Bolumena bol, PhysicsScene fisika,
            Dictionary<Collider, A10Malla> mallak, Transform geometria, Dictionary<string, (int Izpiak, HashSet<A10Puntua> Puntuak)> zuloak, Dictionary<string, int> sailkapena,
            Dictionary<string, int> ezMarraztuak, Dictionary<string, int> oklusioak)
        {
            if (ezKop == 0 && baiKop == 0)
            {
                return;
            }

            Physics.queriesHitBackfaces = true;
            for (int y = 1; y < h; y += 4)
            {
                for (int x = 1; x < w; x += 4)
                {
                    int i = y * w + x;
                    bool ezHutsa = A10Magenta(ez[i]);
                    bool baiHutsa = A10Magenta(bai[i]);
                    bool desberdina = Mathf.Abs(ez[i].r - bai[i].r) > 12 || Mathf.Abs(ez[i].g - bai[i].g) > 12 || Mathf.Abs(ez[i].b - bai[i].b) > 12;
                    if (!ezHutsa && !baiHutsa && !desberdina)
                    {
                        continue;
                    }

                    Ray izpia = kamera.ViewportPointToRay(new Vector3((x + 0.5f) / w, (y + 0.5f) / h, 0f));
                    bool jo = fisika.Raycast(izpia.origin, izpia.direction, out RaycastHit hit, 800f, ~0, QueryTriggerInteraction.Ignore);
                    A10Malla malla = jo && mallak.TryGetValue(hit.collider, out A10Malla m) ? m : null;
                    if (ezHutsa)
                    {
                        string mota;
                        if (!jo)
                        {
                            mota = "geometriarik ez (izpiak ez du ezer jotzen)";
                            if (A10Irteera(bol.Kaxa, izpia.origin, izpia.direction, out Vector3 irteera, out string aldea))
                            {
                                string gakoa = $"{bol.Izena} · {aldea} · {A10Gelaxka(irteera, aldea)}";
                                if (!zuloak.TryGetValue(gakoa, out var z))
                                {
                                    z = (0, new HashSet<A10Puntua>());
                                }

                                z.Puntuak.Add(p);
                                zuloak[gakoa] = (z.Izpiak + 1, z.Puntuak);
                            }
                        }
                        else if (malla != null && A10AtzeAurpegia(malla, hit, izpia.direction) && A10Cull(malla, hit.triangleIndex) > 0.5f)
                        {
                            mota = "aurpegi bakarreko gainazala atzetik";
                            string gakoa = $"{A10Taldea(malla.Renderer.transform, geometria)} (atzetik)";
                            ezMarraztuak.TryGetValue(gakoa, out int n);
                            ezMarraztuak[gakoa] = n + 1;
                        }
                        else
                        {
                            mota = "geometria dago baina ez da marraztu";
                            string gakoa = malla != null ? $"{A10Taldea(malla.Renderer.transform, geometria)} ({malla.Renderer.shadowCastingMode}, geruza {LayerMask.LayerToName(malla.Renderer.gameObject.layer)})" : hit.collider.name;
                            ezMarraztuak.TryGetValue(gakoa, out int n);
                            ezMarraztuak[gakoa] = n + 1;
                        }

                        sailkapena.TryGetValue(mota, out int s);
                        sailkapena[mota] = s + 1;
                    }
                    else if (malla != null && !baiHutsa)
                    {
                        // Oklusioarekin beste zerbait ikusten da (ez zerua): oklusio-datuek aurreko objektua ezkutatu dute.
                        string gakoa = $"{A10Bidea(malla.Renderer.transform, geometria)} {V(hit.point)} (atzean geometria)";
                        oklusioak.TryGetValue(gakoa, out int n);
                        oklusioak[gakoa] = n + 1;
                        sailkapena.TryGetValue("oklusio-datuek ezkutatua (atzean geometria)", out int s);
                        sailkapena["oklusio-datuek ezkutatua (atzean geometria)"] = s + 1;
                    }
                    else if (malla != null)
                    {
                        // Oklusiorik gabe marraztuta, oklusioarekin ez: oklusio-datuek ezkutatu dute.
                        string gakoa = A10Taldea(malla.Renderer.transform, geometria);
                        oklusioak.TryGetValue(gakoa, out int n);
                        oklusioak[gakoa] = n + 1;
                        sailkapena.TryGetValue("oklusio-datuek ezkutatua", out int s);
                        sailkapena["oklusio-datuek ezkutatua"] = s + 1;
                    }
                }
            }

            Physics.queriesHitBackfaces = false;
        }

        /// <summary>Izpia kaxatik non ateratzen den (barrutik): aldea eta puntua.</summary>
        private static bool A10Irteera(Bounds k, Vector3 o, Vector3 d, out Vector3 puntua, out string aldea)
        {
            float tx = d.x > 0f ? (k.max.x - o.x) / d.x : d.x < 0f ? (k.min.x - o.x) / d.x : float.MaxValue;
            float ty = d.y > 0f ? (k.max.y - o.y) / d.y : d.y < 0f ? (k.min.y - o.y) / d.y : float.MaxValue;
            float tz = d.z > 0f ? (k.max.z - o.z) / d.z : d.z < 0f ? (k.min.z - o.z) / d.z : float.MaxValue;
            float t = Mathf.Min(tx, Mathf.Min(ty, tz));
            if (t == float.MaxValue)
            {
                puntua = o;
                aldea = string.Empty;
                return false;
            }

            if (t <= 0f)
            {
                puntua = o;
                aldea = "kamera bolumenetik kanpo";
                return true;
            }

            puntua = o + d * t;
            aldea = t == tx ? (d.x > 0f ? "E horma (+X)" : "M horma (-X)") : t == tz ? (d.z > 0f ? "I horma (+Z)" : "H horma (-Z)") : d.y > 0f ? "sabaia" : "zorua";
            return true;
        }

        private static string A10Gelaxka(Vector3 p, string aldea)
        {
            string X() => $"x {Mathf.FloorToInt(p.x)}";
            string Y() => $"y {Mathf.FloorToInt(p.y)}";
            string Z() => $"z {Mathf.FloorToInt(p.z)}";
            return aldea.StartsWith("E", StringComparison.Ordinal) || aldea.StartsWith("M", StringComparison.Ordinal) ? $"{Z()}, {Y()}"
                : aldea.StartsWith("I", StringComparison.Ordinal) || aldea.StartsWith("H", StringComparison.Ordinal) ? $"{X()}, {Y()}" : $"{X()}, {Z()}";
        }

        /// <summary>Jotako triangelua atzetik ikusten den (Unity-ren aurpegi aurrekoak erlojuaren noranzkoan; ispilu-eskalak noranzkoa aldatzen du).</summary>
        private static bool A10AtzeAurpegia(A10Malla a, RaycastHit jo, Vector3 norabidea)
        {
            if (!A10TriangeluCachea.TryGetValue(a.Mesh, out int[] triangeluak))
            {
                A10TriangeluCachea[a.Mesh] = triangeluak = a.Mesh.triangles;
            }

            int i = jo.triangleIndex * 3;
            if (jo.triangleIndex < 0 || i + 2 >= triangeluak.Length)
            {
                return Vector3.Dot(jo.normal, norabidea) > 0f;
            }

            Vector3[] erpinak = A10Erpinak(a.Mesh);
            Transform t = jo.collider.transform;
            Vector3 p0 = t.TransformPoint(erpinak[triangeluak[i]]);
            Vector3 p1 = t.TransformPoint(erpinak[triangeluak[i + 1]]);
            Vector3 p2 = t.TransformPoint(erpinak[triangeluak[i + 2]]);
            bool atzea = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), norabidea) > 0f;
            return a.Ispilua ? !atzea : atzea;
        }

        private static readonly Dictionary<Mesh, Vector3[]> A10ErpinCachea = new Dictionary<Mesh, Vector3[]>();
        private static readonly Dictionary<Mesh, int[]> A10TriangeluCachea = new Dictionary<Mesh, int[]>();

        private static Vector3[] A10Erpinak(Mesh m)
        {
            if (!A10ErpinCachea.TryGetValue(m, out Vector3[] v))
            {
                A10ErpinCachea[m] = v = m.vertices;
            }

            return v;
        }

        /// <summary>Jotako triangeluaren materialaren _Cull (0 = bi aldeak, 2 = atzekoa ezkutatuta). Lehenetsia: 2.</summary>
        private static float A10Cull(A10Malla a, int triangelua)
        {
            if (triangelua < 0)
            {
                return 2f;
            }

            int indizea = triangelua * 3;
            Material[] materialak = a.Renderer.sharedMaterials;
            for (int s = 0; s < a.Mesh.subMeshCount; s++)
            {
                SubMeshDescriptor sm = a.Mesh.GetSubMesh(s);
                if (indizea >= sm.indexStart && indizea < sm.indexStart + sm.indexCount)
                {
                    Material m = s < materialak.Length ? materialak[s] : null;
                    return m != null && m.HasProperty("_Cull") ? m.GetFloat("_Cull") : 2f;
                }
            }

            return 2f;
        }

        // ---------- Ion-entzako argazkiak (agenteak ez ditu irekitzen) ----------

        private static void A10IonKapturak(List<A10Ikuspegia> ikuspegiak, string irteera, string aurrizkia)
        {
            string karpeta = Path.Combine(irteera, $"ION_{aurrizkia}_ez_ireki_agenteak");
            Directory.CreateDirectory(karpeta);
            var kameraObjektua = new GameObject("A10_IonKamera") { hideFlags = HideFlags.HideAndDontSave };
            Camera kamera = kameraObjektua.AddComponent<Camera>();
            kamera.enabled = false;
            kamera.clearFlags = CameraClearFlags.Skybox;
            kamera.nearClipPlane = 0.05f;
            kamera.fieldOfView = 60f;
            kamera.aspect = 16f / 9f;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
            var hautatuak = ikuspegiak.Where(i => i.Mota == "3P").OrderByDescending(i => i.HutsaBai - i.HutsaEz).Take(6)
                .Concat(ikuspegiak.Where(i => i.Mota == "3P").OrderByDescending(i => i.HutsaEz).Take(6)).Distinct().ToList();
            int n = 0;
            foreach (A10Ikuspegia ik in hautatuak)
            {
                kamera.transform.SetPositionAndRotation(ik.Kokapena, ik.Biraketa);
                var irudiak = new List<Texture2D>();
                foreach (bool oklusioa in new[] { true, false })
                {
                    kamera.useOcclusionCulling = oklusioa;
                    kamera.targetTexture = rt;
                    kamera.Render();
                    RenderTexture.active = rt;
                    var irudia = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    irudia.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    irudia.Apply();
                    RenderTexture.active = null;
                    kamera.targetTexture = null;
                    irudiak.Add(irudia);
                }

                Texture2D alboz = EbidentziaKapturak.ProbaAlboz(irudiak[0], irudiak[1]);
                string izena = $"{++n:00}_{ik.Puntua.Bol.Izena}_{A10Maila(ik.Puntua)}_x{Mathf.RoundToInt(ik.Kokapena.x)}_y{Mathf.RoundToInt(ik.Kokapena.y)}_z{Mathf.RoundToInt(ik.Kokapena.z)}"
                               + $"_yaw{Mathf.RoundToInt(ik.Biraketa.eulerAngles.y)}_pitch{Mathf.RoundToInt(ik.Biraketa.eulerAngles.x)}_ezkerra-oklusioa_eskuina-gabe.png";
                File.WriteAllBytes(Path.Combine(karpeta, izena), alboz.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(alboz);
                irudiak.ForEach(i => UnityEngine.Object.DestroyImmediate(i));
            }

            rt.Release();
            UnityEngine.Object.DestroyImmediate(kameraObjektua);
            Debug.Log($"{A10Marka}_ION_KAPTURAK {n} → {karpeta} (agenteak ez ditu irekitzen)");
        }

        // ---------- Laguntzaileak ----------

        private static void A10PuntuakIdatzi(List<A10Puntua> puntuak, string bidea)
        {
            var lerroak = new List<string> { "bolumena,maila,x,y,z,sh_horiz,sh_gora,zorua_sh,denbora_erreala,iragazia,probe_hurbilena,islapen_probe,hutsa_begia_ez,hutsa_begia_bai,hutsa_3p_ez,hutsa_3p_bai,sh_r,sh_g,sh_b" };
            lerroak.AddRange(puntuak.Select(p => string.Join(",", A10Csv(p.Bol.Izena), A10Maila(p), F(p.Oinak.x), F(p.Oinak.y), F(p.Oinak.z), A10F3(p.ShHoriz), A10F3(p.ShGoia), A10F3(p.ZoruSh),
                A10F3(p.DenboraErreala), A10F3(p.Iragazia), F(p.ProbeHurbilena), p.IslapenProbe, F(p.HutsaEz * 100f), F(p.HutsaBai * 100f), F(p.HutsaEz3P * 100f), F(p.HutsaBai3P * 100f), p.ShKolorea.r.ToString("0.0000", CultureInfo.InvariantCulture), p.ShKolorea.g.ToString("0.0000", CultureInfo.InvariantCulture), p.ShKolorea.b.ToString("0.0000", CultureInfo.InvariantCulture))));
            File.WriteAllLines(bidea, lerroak);
        }

        private static float A10Ebakidura(Bounds a, Bounds b)
        {
            Vector3 min = Vector3.Max(a.min, b.min);
            Vector3 max = Vector3.Min(a.max, b.max);
            Vector3 t = Vector3.Max(Vector3.zero, max - min);
            return t.x * t.y * t.z;
        }

        private static float A10Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private static string A10K(Color c) => string.Format(CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", c.r, c.g, c.b);

        private static string A10F3(float f) => f.ToString("0.000", CultureInfo.InvariantCulture);

        private static string A10Ehuneko(int n, int guztira) => guztira > 0 ? $"{(100f * n / guztira).ToString("0.0", CultureInfo.InvariantCulture)} %" : "-";

        private static string A10Csv(string s) => s.Contains(',') || s.Contains('"') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;

        private static void A10Atala(StringBuilder md, string izenburua, ICollection<string> lerroak)
        {
            md.AppendLine();
            md.AppendLine($"### {izenburua}");
            md.AppendLine();
            if (lerroak.Count == 0)
            {
                md.AppendLine("- (bat ere ez)");
                return;
            }

            foreach (string l in lerroak)
            {
                md.AppendLine($"- {l}");
            }
        }
    }
}
