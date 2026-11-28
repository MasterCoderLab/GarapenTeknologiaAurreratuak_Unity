using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11.11: ikasgelako eta gelen nortasunerako atrezzoa (Datuak/A11/Atrezzoa): Poly Haven-eko modeloak (CC0, glTF 1k → FBX Blender-en,
    /// triangelu gutxiagorekin) eta diseinu propioko ekipamendua (IM_*: mahaia, monitorea, teklatua, dorrea, zerbitzari-armairua...).
    /// <list type="bullet">
    /// <item>Testurak: normalak NormalMap gisa; _ms (MetallicSmoothness) lineal; gehienez 1024.</item>
    /// <item>FBX-ak: animaziorik, kamerarik eta argirik gabe; materialak izenez birmapatuta URP materialetara (M_PH_*, M_IM_*).</item>
    /// <item>Aurrefabrikatuak (Prefabak/A11/Atrezzoa): zati hautatuak, talka-kutxa handienetan; bertsio-marka (idenpotentea).</item>
    /// </list>
    /// Aurrebista / Aplikatu; eszenarik ez da ukitzen. Marka: ECL_ATREZZOA_OK / _ERROR.
    /// </summary>
    public static class A11AtrezzoTresna
    {
        private const string Tresna = "A11AtrezzoTresna";
        private const string Marka = "ECL_ATREZZOA";
        internal const string Karpeta = "Assets/_Eclipse/Datuak/A11/Atrezzoa";
        internal const string PhKarpeta = Karpeta + "/PolyHaven";
        internal const string PropioKarpeta = Karpeta + "/Propioak";
        internal const string MatKarpeta = Karpeta + "/Materialak";
        internal const string AurrefabKarpeta = "Assets/_Eclipse/Prefabak/A11/Atrezzoa";
        private const string Bertsioa = "Bertsioa_A1111_v6";

        private sealed class Def
        {
            public string Izena;
            public string Fbx;
            public string[] Zatiak;
            public bool Kolisioa;

            /// <summary>Iturriaren eskala zuzentzeko (adib. steel_frame_shelves_01: glTF-a ×10 dator).</summary>
            public float Eskala = 1f;

            /// <summary>Talka-kutxa pertsonalizatua (erdia, tamaina); null: mugak osoak. Aulkia: eserlekua bakarrik (gainean ez zutik geratzeko).</summary>
            public Bounds? Kutxa;
        }

        private static Def Ph(string izena, string id, bool kolisioa, params string[] zatiak) =>
            new Def { Izena = "PF_PH_" + izena, Fbx = $"{PhKarpeta}/{id}/PH_{id}.fbx", Zatiak = zatiak, Kolisioa = kolisioa };

        private static Def Im(string izena, bool kolisioa) => new Def { Izena = "PF_" + izena, Fbx = $"{PropioKarpeta}/{izena}.fbx", Zatiak = Array.Empty<string>(), Kolisioa = kolisioa };

        /// <summary>Aurrefabrikatuen zerrenda (izena → iturria eta zatiak). Ikasgela eta gelen tresnek izen hauek erabiltzen dituzte.</summary>
        private static readonly Def[] Defs =
        {
            Im("IM_IkasMahaia", true), Im("IM_Monitorea", false), Im("IM_Teklatua", false), Im("IM_Sagua", false), Im("IM_Dorrea", true),
            Im("IM_Zerbitzaria", true), Im("IM_Kableak_Mahaia", false), Im("IM_KableBabesa", false), Im("IM_Arbela", true), Im("IM_IragarkiTaula", false), Im("IM_Seinalea", false),
            Ph("IrakasleMahaia", "metal_office_desk", true), new Def { Izena = "PF_PH_Aulkia", Fbx = $"{PhKarpeta}/SchoolChair_01/PH_SchoolChair_01.fbx", Zatiak = Array.Empty<string>(), Kolisioa = true, Kutxa = new Bounds(new Vector3(0f, 0.24f, 0.02f), new Vector3(0.48f, 0.48f, 0.5f)) }, new Def { Izena = "PF_PH_Apalategia", Fbx = $"{PhKarpeta}/steel_frame_shelves_01/PH_steel_frame_shelves_01.fbx", Zatiak = Array.Empty<string>(), Kolisioa = true, Eskala = 0.1f },
            Ph("TresnaKutxa", "metal_toolbox", true), Ph("Fluoreszentea", "mounted_fluorescent_lights", false, "mounted_fluorescent_lights_d"),
            Ph("Kablea_Luzea", "modular_electric_cables", false, "cable_straight_long"),
            Ph("Kablea_Bikoitza", "modular_electric_cables", false, "cable_double_alt_long"),
            Ph("Kablea_Biraketa", "modular_electric_cables", false, "cable_double_turn_long"),
            Ph("Kablea_Muntaia", "modular_electric_cables", false, "cable_double_mount"),
            Ph("Etengailua", "modular_electric_cables", false, "cable_lightswitch_double"),
            Ph("Entxufea", "modular_electric_cables", false, "cable_plug_4x"),
            Ph("KableKutxa", "modular_electric_cables", false, "cable_box_4way"),
            Ph("EtengailuNagusia", "modular_electric_cables", false, "cable_switch"),
            Ph("Hodia_Luzea", "modular_industrial_pipes_01", false, "modular_industrial_pipes_01_pipe02"),
            Ph("Hodia_Balbula", "modular_industrial_pipes_01", false, "modular_industrial_pipes_01_pipe08"),
            Ph("Hodia_Ukondoa", "modular_industrial_pipes_01", false, "modular_industrial_pipes_01_pipe04"),
            Ph("AireHodia", "modular_airduct_rectangular_01", false, "modular_airduct_rectangular_01_tripple_01"),
            Ph("AireHodia_Ukondoa", "modular_airduct_rectangular_01", false, "modular_airduct_rectangular_01_bend_01"),
            Ph("Aireztagailua", "modular_airduct_rectangular_01", false, "modular_airduct_rectangular_01_vent_01"),
            Ph("KoadroElektrikoa", "power_box_01", false), Ph("Kamera", "security_camera_01", false),
            Ph("ZirkuituPlaka", "circuit_board", false), Ph("Multimetroa", "retro_multimeter", false), Ph("Instrumentua", "vintage_spacecraft_instrument", false),
            Ph("PaperMultzoa", "office_notepads", false, "office_notepads_a4_stack"), Ph("PaperOrria", "office_notepads", false, "office_notepads_a4_b"),
            Ph("OharItsaskorrak", "office_notepads", false, "office_notepads_sticky_stack"), Ph("BlokHoria", "office_notepads", false, "office_notepads_yellow_pad"),
            Ph("Arbelatxoa", "clipboard", false), Ph("BoligrafoOntzia", "stationery_supplies", false, "stationery_supplies_pencilcup"),
            Ph("Boligrafoa", "stationery_supplies", false, "stationery_supplies_pen_blue"), Ph("Arkatza", "stationery_supplies", false, "stationery_supplies_pencil_used"),
            Ph("Koadernoa", "binder_notebook", false, "binder_notebook_closed"), Ph("KoadernoIrekia", "binder_notebook", false, "binder_notebook"),
            Ph("Aliateak", "pliers", false), Ph("Torlojutzea", "flathead_screwdriver", false),
        };

        /// <summary>Diseinu propioko materialak: (kolorea, metala, leuntasuna, emisioa).</summary>
        private static readonly Dictionary<string, (Color Kolorea, float Metala, float Leuntasuna, Color? Emisioa)> ImMaterialak =
            new Dictionary<string, (Color, float, float, Color?)>
            {
                ["M_IM_Laminatua"] = (new Color(0.16f, 0.175f, 0.19f), 0f, 0.42f, null),
                ["M_IM_Altzairua"] = (new Color(0.07f, 0.075f, 0.085f), 0.85f, 0.55f, null),
                ["M_IM_AltzairuArgia"] = (new Color(0.25f, 0.27f, 0.29f), 0.8f, 0.6f, null),
                ["M_IM_Plastikoa"] = (new Color(0.035f, 0.037f, 0.042f), 0f, 0.5f, null),
                ["M_IM_Teklak"] = (new Color(0.06f, 0.063f, 0.07f), 0f, 0.35f, null),
                ["M_IM_Pantaila"] = (new Color(0.01f, 0.015f, 0.02f), 0f, 0.92f, new Color(0.006f, 0.014f, 0.018f)),
                ["M_IM_Led_Berdea"] = (new Color(0.2f, 1f, 0.45f), 0f, 0.7f, new Color(0.6f, 3f, 1.35f)),
                ["M_IM_Led_Ziana"] = (new Color(0.2f, 0.85f, 1f), 0f, 0.7f, new Color(0.6f, 2.55f, 3f)),
                ["M_IM_Led_Anbarra"] = (new Color(1f, 0.65f, 0.15f), 0f, 0.7f, new Color(3f, 1.95f, 0.45f)),
                ["M_IM_Kablea"] = (new Color(0.02f, 0.02f, 0.022f), 0f, 0.3f, null),
                ["M_IM_Kable_Urdina"] = (new Color(0.05f, 0.22f, 0.55f), 0f, 0.45f, null),
                ["M_IM_Kable_Horia"] = (new Color(0.75f, 0.55f, 0.08f), 0f, 0.45f, null),
                ["M_IM_Babesa"] = (new Color(0.55f, 0.42f, 0.06f), 0f, 0.35f, null),
                ["M_IM_Arbela"] = (new Color(0.03f, 0.045f, 0.045f), 0f, 0.15f, null),
                ["M_IM_Aluminioa"] = (new Color(0.55f, 0.57f, 0.6f), 1f, 0.62f, null),
                ["M_IM_Panela"] = (new Color(0.11f, 0.12f, 0.13f), 0.6f, 0.45f, null),
                ["M_IM_SeinaleArgia"] = (new Color(0.05f, 0.065f, 0.08f), 0f, 0.35f, new Color(0.03f, 0.045f, 0.06f)),
                ["M_IM_SeinaleKolorea"] = (new Color(0.25f, 0.85f, 1f), 0f, 0.4f, new Color(0.4f, 1.36f, 1.6f)),
            };

        [MenuItem("ECLIPSE/A11/Atrezzoa: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/A11/Atrezzoa: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        /// <summary>Aurrefabrikatu baten bidea (izena PF_... gabe edo harekin).</summary>
        internal static string Bidea(string izena) => $"{AurrefabKarpeta}/{(izena.StartsWith("PF_", StringComparison.Ordinal) ? izena : "PF_" + izena)}.prefab";

        /// <summary>Aurrefabrikatua kargatu (null: ez dago; ikasgelaren tresnak primitiboetara itzultzen da).</summary>
        internal static GameObject Kargatu(string izena) => AssetDatabase.LoadAssetAtPath<GameObject>(Bidea(izena));

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Atrezzoa A11.11 (Poly Haven CC0 + propioa)");
            try
            {
                if (!AssetDatabase.IsValidFolder(PhKarpeta) || !AssetDatabase.IsValidFolder(PropioKarpeta))
                {
                    throw new DirectoryNotFoundException($"Ez dago {PhKarpeta} edo {PropioKarpeta}");
                }

                AtrezzoPiezak.KarpetaZiurtatu(MatKarpeta);
                AtrezzoPiezak.KarpetaZiurtatu(AurrefabKarpeta);
                Testurak(aplikatu, aldaketak);
                var materialak = new Dictionary<string, Material>();
                foreach (string fbx in Fbxak())
                {
                    Modeloa(fbx, aplikatu, aldaketak, materialak);
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                int berriak = 0;
                foreach (Def d in Defs)
                {
                    berriak += Aurrefabrikatua(d, aplikatu, aldaketak, egiaztapenak) ? 1 : 0;
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                berriak += SeinaleKartela(aplikatu, aldaketak, egiaztapenak) ? 1 : 0;
                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                egiaztapenak.Insert(0, $"{Defs.Length} aurrefabrikatu definituta; {materialak.Count} material; {Fbxak().Count()} FBX");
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

        private static IEnumerable<string> Fbxak() =>
            AssetDatabase.FindAssets("t:Model", new[] { PhKarpeta, PropioKarpeta }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p, StringComparer.Ordinal);

        private static void Testurak(bool aplikatu, List<string> aldaketak)
        {
            foreach (string bidea in AssetDatabase.FindAssets("t:Texture2D", new[] { PhKarpeta }).Select(AssetDatabase.GUIDToAssetPath))
            {
                if (!(AssetImporter.GetAtPath(bidea) is TextureImporter ti))
                {
                    continue;
                }

                string izena = Path.GetFileNameWithoutExtension(bidea);
                bool normala = izena.Contains("_nor_");
                bool ms = izena.EndsWith("_ms_512", StringComparison.Ordinal);
                bool zuzena = ti.maxTextureSize == 1024 && ti.mipmapEnabled
                              && (normala ? ti.textureType == TextureImporterType.NormalMap : ti.textureType == TextureImporterType.Default)
                              && ti.sRGBTexture == !(normala || ms);
                if (zuzena)
                {
                    continue;
                }

                aldaketak.Add($"Testura: {bidea} ({(normala ? "normala" : ms ? "MetallicSmoothness, lineala" : "kolorea")})");
                if (aplikatu)
                {
                    ti.textureType = normala ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.sRGBTexture = !(normala || ms);
                    ti.alphaSource = ms ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                    ti.maxTextureSize = 1024;
                    ti.mipmapEnabled = true;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void Modeloa(string fbx, bool aplikatu, List<string> aldaketak, Dictionary<string, Material> materialak)
        {
            var inp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            string karpeta = Path.GetDirectoryName(fbx).Replace('\\', '/');
            bool propioa = karpeta == PropioKarpeta;
            string id = propioa ? null : Path.GetFileName(karpeta);
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> mapak = inp.GetExternalObjectMap();
            var behar = new Dictionary<string, Material>();
            foreach (string izena in MaterialIzenak(fbx))
            {
                Material m = propioa ? ImMateriala(izena, aplikatu, aldaketak) : PhMateriala(izena, id, karpeta, aplikatu, aldaketak);
                behar[izena] = m;
                if (m != null)
                {
                    materialak[m.name] = m;
                }
            }

            bool mapaOndo = behar.All(kv => kv.Value != null && mapak.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), out Object o) && o == kv.Value);
            bool zuzena = !inp.importAnimation && inp.animationType == ModelImporterAnimationType.None && !inp.importCameras && !inp.importLights
                          && Mathf.Approximately(inp.globalScale, 1f) && inp.useFileScale && !inp.addCollider && !inp.isReadable && mapaOndo;
            if (zuzena)
            {
                return;
            }

            aldaketak.Add($"Modeloa: {fbx} (animaziorik gabe; {behar.Count} material URP-ra)");
            if (!aplikatu)
            {
                return;
            }

            inp.importAnimation = false;
            inp.animationType = ModelImporterAnimationType.None;
            inp.importCameras = false;
            inp.importLights = false;
            inp.globalScale = 1f;
            inp.useFileScale = true;
            inp.addCollider = false;
            inp.isReadable = false;
            inp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (KeyValuePair<string, Material> kv in behar.Where(kv => kv.Value != null))
            {
                inp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            }

            inp.SaveAndReimport();
        }

        /// <summary>FBX-aren material-izenak (inportatutako mallen materialetatik; birmapatu aurretik edo ondoren).</summary>
        private static IEnumerable<string> MaterialIzenak(string fbx)
        {
            var izenak = new HashSet<string>();
            foreach (Renderer r in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<GameObject>().SelectMany(g => g.GetComponents<Renderer>()))
            {
                foreach (Material m in r.sharedMaterials.Where(m => m != null))
                {
                    izenak.Add(m.name.StartsWith("M_PH_", StringComparison.Ordinal) ? m.name.Substring(5) : m.name);
                }
            }

            return izenak.OrderBy(s => s, StringComparer.Ordinal);
        }

        private static Material ImMateriala(string izena, bool aplikatu, List<string> aldaketak)
        {
            if (!ImMaterialak.TryGetValue(izena, out (Color Kolorea, float Metala, float Leuntasuna, Color? Emisioa) d))
            {
                throw new InvalidDataException($"Material propio ezezaguna: {izena}");
            }

            return BorrokaTresna.LitMateriala(izena, d.Kolorea, d.Metala, d.Leuntasuna, d.Emisioa, aplikatu, aldaketak, MatKarpeta);
        }

        /// <summary>Poly Haven materiala: testurak materialaren izenez (bestela modeloarenez); "_glass" beira ilun gardena (fluoreszenteena argitsua).</summary>
        private static Material PhMateriala(string izena, string id, string karpeta, bool aplikatu, List<string> aldaketak)
        {
            string bidea = $"{MatKarpeta}/M_PH_{izena}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            string oinarria = File.Exists($"{karpeta}/{izena}_diff_1k.jpg") ? izena : id;
            var dif = AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/{oinarria}_diff_1k.jpg");
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/{oinarria}_nor_gl_1k.jpg");
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/{oinarria}_ms_512.png");
            bool beira = izena.EndsWith("_glass", StringComparison.Ordinal);
            bool argia = beira && id == "mounted_fluorescent_lights";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            bool zuzena = m != null && m.shader == lit && (beira && !argia ? m.GetTexture("_BaseMap") == null : m.GetTexture("_BaseMap") == dif)
                          && (beira || (m.GetTexture("_BumpMap") == nor && m.GetTexture("_MetallicGlossMap") == ms))
                          && m.IsKeywordEnabled("_EMISSION") == argia && Mathf.Approximately(m.GetFloat("_Surface"), beira && !argia ? 1f : 0f);
            if (zuzena)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea} ({(argia ? "argitsua" : beira ? "beira" : "PBR testurak")})");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = $"M_PH_{izena}" };
            m.shader = lit;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.renderQueue = -1;
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (beira && !argia)
            {
                m.SetTexture("_BaseMap", null);
                m.SetTexture("_BumpMap", null);
                m.SetTexture("_MetallicGlossMap", null);
                m.DisableKeyword("_NORMALMAP");
                m.DisableKeyword("_METALLICSPECGLOSSMAP");
                m.SetColor("_BaseColor", new Color(0.55f, 0.62f, 0.68f, 0.28f));
                m.SetFloat("_Smoothness", 0.95f);
                m.SetFloat("_Surface", 1f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.renderQueue = (int)RenderQueue.Transparent;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                m.SetTexture("_BaseMap", dif);
                m.SetTexture("_BumpMap", argia ? null : nor);
                m.SetTexture("_MetallicGlossMap", argia ? null : ms);
                if (nor != null && !argia)
                {
                    m.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    m.DisableKeyword("_NORMALMAP");
                }

                if (ms != null && !argia)
                {
                    m.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    m.DisableKeyword("_METALLICSPECGLOSSMAP");
                }

                if (argia)
                {
                    m.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f));
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", new Color(1.7f, 1.85f, 2.0f));
                    m.SetTexture("_EmissionMap", null);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }

            if (berria)
            {
                AssetDatabase.CreateAsset(m, bidea);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }

            return m;
        }

        /// <summary>Aurrefabrikatua sortu (zatiak eta materialak FBX-tik; talka-kutxa nahi bada). True: aldaketa bat dago.</summary>
        private static bool Aurrefabrikatua(Def d, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            string bidea = Bidea(d.Izena);
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
            if (dagoena != null && dagoena.transform.Find(Bertsioa) != null)
            {
                return false;
            }

            var modeloa = AssetDatabase.LoadAssetAtPath<GameObject>(d.Fbx);
            if (modeloa == null)
            {
                if (aplikatu)
                {
                    throw new FileNotFoundException($"Ez dago modeloa: {d.Fbx}");
                }

                aldaketak.Add($"Aurrefabrikatua: {bidea} (modeloa inportatu ondoren)");
                return true;
            }

            MeshFilter[] mfak = modeloa.GetComponentsInChildren<MeshFilter>(true);
            MeshFilter[] hautatuak = d.Zatiak.Length == 0 ? mfak : mfak.Where(mf => d.Zatiak.Contains(mf.name)).ToArray();
            if (hautatuak.Length == 0)
            {
                throw new InvalidDataException($"{d.Izena}: ez dago zatirik [{string.Join(", ", d.Zatiak)}] ({d.Fbx}: {string.Join(", ", mfak.Select(m => m.name))})");
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "eguneratua")}: {bidea} ({hautatuak.Length} zati)");
            if (!aplikatu)
            {
                return true;
            }

            var erroa = new GameObject(Path.GetFileNameWithoutExtension(bidea));
            try
            {
                var mugak = new Bounds();
                bool lehena = true;
                int tri = 0;
                foreach (MeshFilter mf in hautatuak)
                {
                    var zatia = new GameObject(mf.name);
                    zatia.transform.SetParent(erroa.transform, false);
                    // Zati bakarreko multzoetan (zatiak jatorrian zentratuta) eta modelo osoetan, eraldaketa modeloaren erroarekiko.
                    Matrix4x4 erl = modeloa.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    zatia.transform.localPosition = d.Zatiak.Length > 0 ? Vector3.zero : (Vector3)erl.GetColumn(3) * d.Eskala;
                    zatia.transform.localRotation = d.Zatiak.Length > 0 ? Quaternion.identity : erl.rotation;
                    zatia.transform.localScale = erl.lossyScale * d.Eskala;
                    zatia.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var mr = zatia.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                    if (mr.sharedMaterials.Any(m => m == null || !m.name.StartsWith("M_", StringComparison.Ordinal)))
                    {
                        throw new InvalidDataException($"{d.Izena}/{mf.name}: material birmapatu gabea [{string.Join(", ", mr.sharedMaterials.Select(m => m != null ? m.name : "NULL"))}]");
                    }

                    for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                    {
                        tri += (int)mf.sharedMesh.GetIndexCount(sm) / 3;
                    }

                    Bounds b = mf.sharedMesh.bounds;
                    foreach (Vector3 ertza in Ertzak(b))
                    {
                        Vector3 p = zatia.transform.localPosition + zatia.transform.localRotation * Vector3.Scale(ertza, zatia.transform.localScale);
                        if (lehena)
                        {
                            mugak = new Bounds(p, Vector3.zero);
                            lehena = false;
                        }
                        else
                        {
                            mugak.Encapsulate(p);
                        }
                    }
                }

                if (d.Kolisioa)
                {
                    var bc = erroa.AddComponent<BoxCollider>();
                    bc.center = d.Kutxa?.center ?? mugak.center;
                    bc.size = d.Kutxa?.size ?? mugak.size;
                }

                var marka = new GameObject(Bertsioa) { tag = "EditorOnly" };
                marka.transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, bidea, out bool ondo);
                if (!ondo)
                {
                    throw new IOException($"Ezin izan da gorde {bidea}");
                }

                egiaztapenak.Add($"{Path.GetFileName(bidea)}: {hautatuak.Length} zati, {tri} tri, tamaina {mugak.size.x:0.00}×{mugak.size.y:0.00}×{mugak.size.z:0.00} m{(d.Kolisioa ? ", talka-kutxa" : string.Empty)}");
                return true;
            }
            finally
            {
                Object.DestroyImmediate(erroa);
            }
        }

        internal const string SeinaleBidea = AurrefabKarpeta + "/PF_A11_SeinaleKartela.prefab";

        /// <summary>
        /// Seinale-kartela: PF_IM_Seinalea (plaka) + hiru TextMeshPro 3D (kodea, izena, id) + SeinaleKartela osagaia. Aurrealdea +Z;
        /// testuak panelaren aurrean (Z 0,089), 180° biratuta (TMP-k -Z aldera erakusten du). Tamaina automatikoa laukizuzenen barruan.
        /// </summary>
        private static bool SeinaleKartela(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(SeinaleBidea);
            if (dagoena != null && dagoena.transform.Find(Bertsioa) != null)
            {
                return false;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "eguneratua")}: {SeinaleBidea}");
            GameObject plaka = Kargatu("IM_Seinalea");
            if (!aplikatu || plaka == null)
            {
                return true;
            }

            var erroa = new GameObject("PF_A11_SeinaleKartela");
            try
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(plaka);
                p.transform.SetParent(erroa.transform, false);
                TMP_FontAsset lodia = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(A11LetraTresna.Helmuga + "/Montserrat-Bold SDF.asset");
                TMP_FontAsset erdia = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(A11LetraTresna.Helmuga + "/Montserrat-SemiBold SDF.asset");
                TMP_FontAsset kodea = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(A11LetraTresna.Helmuga + "/SourceCodePro-Semibold SDF.asset");
                TextMeshPro T(string izena, TMP_FontAsset letra, Vector2 erdigunea, Vector2 tamaina, Color kolorea, TextAlignmentOptions l, float max)
                {
                    var o = new GameObject(izena, typeof(RectTransform));
                    o.transform.SetParent(erroa.transform, false);
                    var t = o.AddComponent<TextMeshPro>();
                    t.font = letra;
                    t.text = izena;
                    t.color = kolorea;
                    t.alignment = l;
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 0.2f;
                    t.fontSizeMax = max;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.overflowMode = TextOverflowModes.Ellipsis;
                    var rt = (RectTransform)o.transform;
                    rt.sizeDelta = tamaina;
                    rt.localPosition = new Vector3(erdigunea.x, erdigunea.y, 0.0895f);
                    rt.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    return t;
                }

                // Aurrealdetik begiratuta ikuslearen ezkerra X lokal POSITIBOA da (FBX-aren X ispilatua; kapturekin egiaztatuta): kolore-zerrenda
                // +1,1-ean; testuak haren barruko ertzetik (+0,98) hasten dira.
                TextMeshPro k = T("Kodea", lodia, new Vector2(0.34f, 0.06f), new Vector2(1.28f, 0.25f), new Color(0.93f, 0.97f, 1f), TextAlignmentOptions.Left, 3.2f);
                TextMeshPro iz = T("Izena", erdia, new Vector2(-0.01f, -0.135f), new Vector2(1.98f, 0.1f), new Color(0.62f, 0.76f, 0.84f), TextAlignmentOptions.Left, 1.2f);
                TextMeshPro id = T("Id", kodea, new Vector2(-0.82f, 0.14f), new Vector2(0.55f, 0.08f), new Color(0.42f, 0.5f, 0.55f), TextAlignmentOptions.Right, 0.9f);
                erroa.AddComponent<Eclipse.Narratiba.SeinaleKartela>().Konfiguratu(k, iz, id, p.GetComponentInChildren<MeshRenderer>());
                new GameObject(Bertsioa) { tag = "EditorOnly" }.transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, SeinaleBidea, out bool ondo);
                if (!ondo)
                {
                    throw new IOException($"Ezin izan da gorde {SeinaleBidea}");
                }

                egiaztapenak.Add($"{Path.GetFileName(SeinaleBidea)}: plaka + 3 TMP testu (kodea, izena, id)");
                return true;
            }
            finally
            {
                Object.DestroyImmediate(erroa);
            }
        }

        private static IEnumerable<Vector3> Ertzak(Bounds b)
        {
            for (int i = 0; i < 8; i++)
            {
                yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            }
        }
    }
}
