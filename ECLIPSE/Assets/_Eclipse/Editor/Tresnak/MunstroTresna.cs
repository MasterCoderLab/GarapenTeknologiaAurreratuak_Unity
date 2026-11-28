using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A6: munstro jokagarria, PF_Etsaia_Desmenbragarria-ren aldaera (kalte-zonak, odola, EMP txundidura eta desmenbratzea heredatzen ditu).
    /// Eredua: Quaternius UAL manikia (CC0), munstro bihurtuta asset propioekin: besaurre eta esku luzeagoak, atzaparrak, bizkarreko eta
    /// sorbaldako arantzak, begi distiratsuak, larru heze prozedurala, jarrera makurtua (MunstroJarrera) eta ahotsa (MunstroSoinuak, SoX).
    /// Mugimendua: makurtuta, bilatzean trostan (zarata entzunda), sprint-ean jarraitzen, ezpata-kolpea atzapar-kolpe gisa. Tiro jarraituek ez dute geldiarazten
    /// (txundi-tartea). Aldaerak (Bortitza, Azkarra) honen aldaerak dira, parametro eta eskala desberdinekin.
    /// Aurrebista lehenetsita; Aplikatu idenpotentea; informea docs/qa/tresnak/-n; marka ECL_MUNSTROTRESNA_OK/ERROR.
    /// </summary>
    public static partial class MunstroTresna
    {
        private const string Tresna = "MunstroTresna";
        private const string Marka = "ECL_MUNSTROTRESNA";
        private const string DatuKarpeta = "Assets/_Eclipse/Datuak/Munstroa";
        private const string ResKarpeta = "Assets/Resources/Borroka";
        private const string AudioKarpeta = "Assets/_Eclipse/Audioa/Borroka";
        private const string Kontrolagailua = DatuKarpeta + "/AC_Munstroa.controller";
        private const string LarruTestura = DatuKarpeta + "/T_Munstro_Larrua.png";
        private const string LarruNormala = DatuKarpeta + "/T_Munstro_Larrua_N.png";

        /// <summary>UV-proiekzioaren dentsitatea (errepikapenak metroko).</summary>
        private const float UvDentsitatea = 2.2f;
        internal const string ResBidea = "Borroka/PF_Munstroa";
        internal const string Aurrefab = ResKarpeta + "/PF_Munstroa.prefab";

        /// <summary>Bertsio-marka: geometria edo konfigurazioa aldatzean igo, tresnak berreraiki dezan.</summary>
        private const string Bertsioa = "MunstroBertsioa_5";

        internal const float Bizitza = 150f;
        internal const float ErasoKaltea = 22f;
        internal const float JarraituAbiadura = 5f;
        internal const float BilatuAbiadura = 2.8f;
        internal const float TxundiTartea = 1.3f;
        internal const float IkusDistantzia = 20f;

        /// <summary>Hezur-eskalak (uniformeak; umeak ere eskalatzen dira): beso eta esku luzeak, lepo luzea.</summary>
        internal static readonly (HumanBodyBones Hezurra, float Eskala)[] Eskalak =
        {
            (HumanBodyBones.LeftUpperArm, 1.08f), (HumanBodyBones.RightUpperArm, 1.08f),
            (HumanBodyBones.LeftLowerArm, 1.2f), (HumanBodyBones.RightLowerArm, 1.2f),
            (HumanBodyBones.LeftHand, 1.18f), (HumanBodyBones.RightHand, 1.18f),
            (HumanBodyBones.Neck, 1.12f), (HumanBodyBones.Head, 0.88f),
        };

        /// <summary>Munstro-motak (PF_Munstroa-ren aldaerak): bizitza, erasoa, abiadurak, txundi-tartea, ereduaren eskala eta larruaren tindua.</summary>
        internal sealed class Aldaera
        {
            public string Izena;
            public float Bizitza;
            public float ErasoKaltea;
            public float Jarraitu;
            public float Bilatu;
            public float TxundiTartea;
            public float Eskala;
            public Color Tindua;
            public string Bertsioa;

            public string ResBidea => $"Borroka/PF_Munstroa_{Izena}";

            public string Aurrefab => $"{ResKarpeta}/PF_Munstroa_{Izena}.prefab";
        }

        internal static readonly Aldaera[] Aldaerak =
        {
            // Arina: hauskorra baina jokalariaren korrikaldia baino azkarragoa (ezin da ihes egin: aurre egin behar zaio).
            new Aldaera { Izena = "Azkarra", Bizitza = 90f, ErasoKaltea = 14f, Jarraitu = 6.3f, Bilatu = 3.4f, TxundiTartea = 0.9f, Eskala = 0.9f, Tindua = new Color(0.78f, 0.86f, 0.72f), Bertsioa = "AldaeraBertsioa_1" },
            // Bortitza: handia, motela eta gogorra; kolpe bakoitzak asko kentzen du eta ia ez da txunditzen.
            new Aldaera { Izena = "Bortitza", Bizitza = 320f, ErasoKaltea = 34f, Jarraitu = 4f, Bilatu = 2.2f, TxundiTartea = 3f, Eskala = 1.22f, Tindua = new Color(0.72f, 0.5f, 0.48f), Bertsioa = "AldaeraBertsioa_1" },
        };

        internal static readonly string[] Soinuak = { "Orroa1", "Orroa2", "Erasoa1", "Erasoa2", "Mina1", "Mina2", "Heriotza" };

        internal static AnimKontrolDef Definizioa()
        {
            AnimKontrolDef d = NpcTresna.DesmenDefinizioa();
            foreach (AnimEgoeraDef e in d.Geruzak[0].Egoerak)
            {
                switch (e.Izena)
                {
                    case "Mugimendua":
                        e.Umeak = new[]
                        {
                            new AnimUmeDef { Klipa = "Idle_Loop", Atalasea = 0f },
                            new AnimUmeDef { Klipa = "Walk_Loop", Atalasea = 0.975f },
                            new AnimUmeDef { Klipa = "Jog_Fwd_Loop", Atalasea = 3.2f },
                            new AnimUmeDef { Klipa = "Sprint_Loop", Atalasea = JarraituAbiadura },
                        };
                        break;
                    case "Eraso":
                        e.Klipa = "Sword_Attack";
                        break;
                    case "Kaltea":
                        e.Klipa = "Hit_Head";
                        break;
                }
            }

            return d;
        }

        [MenuItem("ECLIPSE/Borroka/Munstroa: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Borroka/Munstroa: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "PF_Munstroa (eta haren materialak, malla, Animator-a) sortu edo eguneratu? Misioak ez dira ukitzen.", "Aplikatu", "Utzi"))
            {
                Exekutatu(true);
            }
        }

        /// <summary>Batchmode: aurrebista; -eclipseAplikatu-rekin, aplikatu.</summary>
        public static void BatchMunstroTresna()
        {
            EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);
        }

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Aurrefab, "Munstroa (A6)");
            try
            {
                if (!AssetDatabase.IsValidFolder(DatuKarpeta))
                {
                    aldaketak.Add($"Karpeta berria: {DatuKarpeta}");
                    if (aplikatu)
                    {
                        AssetDatabase.CreateFolder("Assets/_Eclipse/Datuak", "Munstroa");
                    }
                }

                (byte[] kolorePng, byte[] normalPng) = LarruPng();
                Texture2D testura = TesturaEgiaztatu(LarruTestura, kolorePng, false, aplikatu, aldaketak);
                Texture2D normala = TesturaEgiaztatu(LarruNormala, normalPng, true, aplikatu, aldaketak);
                Material larrua = BorrokaTresna.LitMateriala("M_Munstro_Larrua", Color.white, 0f, 0.5f, null, aplikatu, aldaketak, DatuKarpeta);
                Mapak(larrua, testura, normala, aplikatu, aldaketak);
                Material giharra = BorrokaTresna.LitMateriala("M_Munstro_Giharra", new Color(0.55f, 0.2f, 0.18f), 0f, 0.72f, null, aplikatu, aldaketak, DatuKarpeta);
                Mapak(giharra, testura, normala, aplikatu, aldaketak);
                Material pustula = BorrokaTresna.LitMateriala("M_Munstro_Pustula", new Color(0.25f, 0.12f, 0.02f), 0f, 0.85f, new Color(0.9f, 0.3f, 0.05f), aplikatu, aldaketak, DatuKarpeta);
                Mesh gorputza = GorputzMalla(aplikatu, aldaketak);
                Material zelula = BorrokaTresna.LitMateriala("M_EmpZelula", new Color(0.05f, 0.12f, 0.15f), 0.6f, 0.8f, new Color(0.35f, 2.2f, 2.8f), aplikatu, aldaketak, DatuKarpeta);
                AudioClip zelulaSoinua = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioKarpeta}/SFX_Emp_Birkarga.wav") ?? throw new InvalidOperationException("SFX_Emp_Birkarga.wav falta da");

                Material hezurra = BorrokaTresna.LitMateriala("M_Munstro_Hezurra", new Color(0.6f, 0.55f, 0.46f), 0f, 0.45f, null, aplikatu, aldaketak, DatuKarpeta);
                Material begiak = BorrokaTresna.LitMateriala("M_Munstro_Begiak", new Color(0.1f, 0.05f, 0f), 0f, 0.9f, new Color(3f, 1.45f, 0.25f), aplikatu, aldaketak, DatuKarpeta);
                Mesh atzaparra = EszenaPropioa.MeshGorde("SM_Munstro_Atzaparra", AtzaparMalla(), aplikatu, aldaketak, DatuKarpeta);

                Dictionary<string, AnimationClip> klipak = JokalariBisualTresna.UalKlipak();
                if (AnimatorEraikitzailea.Egiaztatu(Kontrolagailua, Definizioa(), k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
                {
                    aldaketak.Add($"Animator Controller: {Kontrolagailua} (zelatan/sprint, atzapar-kolpea, kolpea, hil, narrastaka)");
                }

                var soinuak = Soinuak.ToDictionary(s => s, s => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioKarpeta}/SFX_Munstro_{s}.wav")
                                                                 ?? throw new InvalidOperationException($"Soinua falta da: SFX_Munstro_{s}.wav"));
                if (aplikatu && (larrua == null || giharra == null || pustula == null || zelula == null || hezurra == null || begiak == null || atzaparra == null || gorputza == null || ac == null))
                {
                    AssetDatabase.SaveAssets();
                    throw new InvalidOperationException("Aktiboak ez dira sortu (materialak, malla edo Animator-a)");
                }

                var materialak = new Materialak { Larrua = larrua, Giharra = giharra, Hezurra = hezurra, Begiak = begiak, Pustula = pustula, Zelula = zelula, ZelulaSoinua = zelulaSoinua };
                Aurrefabrikatua(ac, materialak, gorputza, atzaparra, soinuak, aplikatu, aldaketak, egiaztapenak);
                CreepExekutatu(soinuak, materialak, aplikatu, aldaketak, egiaztapenak);
                foreach (Aldaera a in Aldaerak)
                {
                    Material tindatua = BorrokaTresna.LitMateriala($"M_Munstro_Larrua_{a.Izena}", a.Tindua, 0f, 0.5f, null, aplikatu, aldaketak, DatuKarpeta);
                    Mapak(tindatua, testura, normala, aplikatu, aldaketak);
                    AldaeraAurrefabrikatua(a, tindatua, aplikatu, aldaketak, egiaztapenak);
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

        // ---------- Larrua (testura prozedurala, determinista) ----------

        private sealed class Materialak
        {
            public Material Larrua;
            public Material Giharra;
            public Material Hezurra;
            public Material Begiak;
            public Material Pustula;
            public Material Zelula;
            public AudioClip ZelulaSoinua;
        }

        private static Texture2D TesturaEgiaztatu(string bidea, byte[] berria, bool normalMapa, bool aplikatu, List<string> aldaketak)
        {
            bool berdina = File.Exists(bidea) && File.ReadAllBytes(bidea).SequenceEqual(berria);
            if (!berdina)
            {
                aldaketak.Add($"Testura {(File.Exists(bidea) ? "eguneratua" : "berria")}: {bidea}");
                if (aplikatu)
                {
                    File.WriteAllBytes(bidea, berria);
                    AssetDatabase.ImportAsset(bidea, ImportAssetOptions.ForceUpdate);
                }
            }

            var inportatzailea = AssetImporter.GetAtPath(bidea) as TextureImporter;
            TextureImporterType mota = normalMapa ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (inportatzailea != null && inportatzailea.textureType != mota)
            {
                aldaketak.Add($"Testura-inportazioa: {bidea} → {mota}");
                if (aplikatu)
                {
                    inportatzailea.textureType = mota;
                    inportatzailea.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(bidea);
        }

        private static void Mapak(Material m, Texture2D kolorea, Texture2D normala, bool aplikatu, List<string> aldaketak)
        {
            if (m == null || (m.GetTexture("_BaseMap") == kolorea && m.GetTexture("_BumpMap") == normala && m.IsKeywordEnabled("_NORMALMAP")))
            {
                return;
            }

            aldaketak.Add($"{m.name}: _BaseMap eta _BumpMap");
            if (aplikatu)
            {
                m.SetTexture("_BaseMap", kolorea);
                m.SetTexture("_MainTex", kolorea);
                m.SetTexture("_BumpMap", normala);
                m.SetFloat("_BumpScale", 1.2f);
                m.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(m);
            }
        }

        /// <summary>Larru hezea: oinarri gorri-grisa, ubeldurak, orban zurbilak eta zain ilunak (Perlin, hazi finkoak), eta altueratik normal-mapa.</summary>
        private static (byte[] Kolorea, byte[] Normala) LarruPng()
        {
            const int N = 512;
            var oinarria = new Color(0.44f, 0.31f, 0.29f);
            var iluna = new Color(0.2f, 0.12f, 0.12f);
            var zurbila = new Color(0.62f, 0.53f, 0.49f);
            var zaina = new Color(0.36f, 0.08f, 0.1f);
            var altuera = new float[N * N];
            var pixelak = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N;
                    float v = y / (float)N;
                    float fbm = 0f, anp = 0.5f, maiz = 5f;
                    for (int o = 0; o < 4; o++)
                    {
                        fbm += anp * Mathf.PerlinNoise(u * maiz + 13.1f * o, v * maiz + 7.7f * o);
                        anp *= 0.5f;
                        maiz *= 2.1f;
                    }

                    float orbanak = Mathf.PerlinNoise(u * 3f + 5.3f, v * 3f + 9.1f);
                    float zainak = 1f - Mathf.Clamp01(Mathf.Abs(Mathf.PerlinNoise(u * 7f + 31.7f, v * 7f + 11.3f) - 0.5f) * 28f);
                    float zimurrak = Mathf.PerlinNoise(u * 48f + 3.3f, v * 48f + 1.9f);
                    Color c = Color.Lerp(iluna, oinarria, Mathf.Clamp01(fbm * 1.4f - 0.1f));
                    c = Color.Lerp(c, zurbila, Mathf.SmoothStep(0.6f, 0.82f, orbanak) * 0.55f);
                    c = Color.Lerp(c, zaina, zainak * 0.4f);
                    pixelak[y * N + x] = c;
                    altuera[y * N + x] = fbm * 0.7f + zainak * 0.15f + zimurrak * 0.3f;
                }
            }

            var normalak = new Color[N * N];
            const float Indarra = 3.5f;
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = altuera[y * N + (x + 1) % N] - altuera[y * N + (x + N - 1) % N];
                    float dy = altuera[((y + 1) % N) * N + x] - altuera[((y + N - 1) % N) * N + x];
                    Vector3 n = new Vector3(-dx * Indarra, -dy * Indarra, 1f).normalized;
                    normalak[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }

            return (Png(N, pixelak), Png(N, normalak));
        }

        private static byte[] Png(int n, Color[] pixelak)
        {
            var irudia = new Texture2D(n, n, TextureFormat.RGB24, false);
            irudia.SetPixels(pixelak);
            irudia.Apply();
            byte[] png = irudia.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(irudia);
            return png;
        }

        // ---------- Gorputza: manikiaren malla, UV-ekin (jatorrizkoak 0 dira) ----------

        /// <summary>
        /// UAL manikiaren mallaren kopia (CC0), UV-ak kutxa-proiekzioz (normal nagusiaren ardatzaren arabera) eta tangenteekin: larruaren
        /// testura eta normal-mapa ikus daitezen. Hezurrak, pisuak eta bindpose-ak ez dira aldatzen.
        /// </summary>
        private static Mesh GorputzMalla(bool aplikatu, List<string> aldaketak)
        {
            Mesh jatorria = AssetDatabase.LoadAllAssetsAtPath(JokalariBisualTresna.Ual).OfType<Mesh>().FirstOrDefault()
                            ?? throw new InvalidOperationException($"Manikiaren malla falta da: {JokalariBisualTresna.Ual}");
            Mesh m = UnityEngine.Object.Instantiate(jatorria);
            Vector3[] erpinak = m.vertices;
            Vector3[] normalak = m.normals;
            var uv = new Vector2[erpinak.Length];
            for (int i = 0; i < erpinak.Length; i++)
            {
                Vector3 p = erpinak[i] * UvDentsitatea;
                Vector3 n = normalak[i];
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                uv[i] = ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
            }

            m.uv = uv;
            m.RecalculateTangents();
            return MeshGordeSinpleki("SM_Munstro_Gorputza", m, aplikatu, aldaketak);
        }

        /// <summary>MeshGorde bezala, UV2-rik gabe (malla larrukatua: argi-mapetan ez da sartzen).</summary>
        private static Mesh MeshGordeSinpleki(string izena, Mesh mesh, bool aplikatu, List<string> aldaketak)
        {
            string bidea = $"{DatuKarpeta}/{izena}.asset";
            mesh.name = izena;
            var zaharra = AssetDatabase.LoadAssetAtPath<Mesh>(bidea);
            if (zaharra != null && zaharra.vertexCount == mesh.vertexCount && zaharra.uv.SequenceEqual(mesh.uv) && zaharra.bindposes.SequenceEqual(mesh.bindposes))
            {
                return zaharra;
            }

            aldaketak.Add($"{bidea}: {(zaharra != null ? "eguneratu" : "sortu")}");
            if (!aplikatu)
            {
                return zaharra;
            }

            if (zaharra == null)
            {
                AssetDatabase.CreateAsset(mesh, bidea);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, zaharra);
            EditorUtility.SetDirty(zaharra);
            return zaharra;
        }

        // ---------- Atzaparra (konoa, apur bat okertua) ----------

        /// <summary>Kono kurbatua, +Y luzeran (0..1), oinarriaren erradioa 1: atzaparrak eta arantzak (eskala bakoitzean).</summary>
        private static Mesh AtzaparMalla()
        {
            const int Aldeak = 8;
            const int Zatiak = 5;
            var erpinak = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int z = 0; z <= Zatiak; z++)
            {
                float t = z / (float)Zatiak;
                float r = 1f - t;
                // Kurbadura: muturra aurrera (+Z) okertzen da, atzapar baten moduan.
                float okerra = 0.35f * t * t;
                for (int a = 0; a <= Aldeak; a++)
                {
                    float ang = a / (float)Aldeak * Mathf.PI * 2f;
                    erpinak.Add(new Vector3(Mathf.Cos(ang) * r, t, Mathf.Sin(ang) * r + okerra));
                    uv.Add(new Vector2(a / (float)Aldeak, t));
                }
            }

            for (int z = 0; z < Zatiak; z++)
            {
                for (int a = 0; a < Aldeak; a++)
                {
                    int i = z * (Aldeak + 1) + a;
                    int j = i + Aldeak + 1;
                    tri.AddRange(new[] { i, j, i + 1, i + 1, j, j + 1 });
                }
            }

            var malla = new Mesh { name = "SM_Munstro_Atzaparra" };
            malla.SetVertices(erpinak);
            malla.SetUVs(0, uv);
            malla.SetTriangles(tri, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            return malla;
        }

        // ---------- Aurrefabrikatua ----------

        private static void Aurrefabrikatua(AnimatorController ac, Materialak mat, Mesh gorputza, Mesh atzaparra,
            Dictionary<string, AudioClip> soinuak, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var oinarria = AssetDatabase.LoadAssetAtPath<GameObject>(NpcTresna.DesmenAurrefab)
                           ?? throw new InvalidOperationException($"Oinarria falta da: {NpcTresna.DesmenAurrefab} (NpcTresna aplikatu)");
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab);
            var ezberdinak = new List<string>();
            if (dagoena == null)
            {
                ezberdinak.Add("ez dago");
            }
            else
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(dagoena) != oinarria) ezberdinak.Add("ez da PF_Etsaia_Desmenbragarria-ren aldaera");
                if (dagoena.transform.Find(Bertsioa) == null) ezberdinak.Add(Bertsioa);
                Animator an = dagoena.GetComponentInChildren<Animator>();
                if (an == null || an.runtimeAnimatorController != ac) ezberdinak.Add("Animator");
                if (dagoena.GetComponent<MunstroJarrera>() == null) ezberdinak.Add("MunstroJarrera");
                if (dagoena.GetComponent<MunstroSoinuak>() == null) ezberdinak.Add("MunstroSoinuak");
                if (dagoena.GetComponent<MunstroHarrapakina>() == null) ezberdinak.Add("MunstroHarrapakina");
                Etsaia e = dagoena.GetComponent<Etsaia>();
                if (e == null || !Mathf.Approximately(new SerializedObject(e).FindProperty("_bizitza").floatValue, Bizitza)) ezberdinak.Add("bizitza");
                if (dagoena.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.sharedMesh != gorputza || r.sharedMaterials.FirstOrDefault() != mat.Larrua)) ezberdinak.Add("gorputza");
            }

            if (ezberdinak.Count == 0)
            {
                egiaztapenak.Add($"Munstroa zuzena: {Aurrefab} ({Bertsioa})");
                return;
            }

            aldaketak.Add($"Aldaera {(dagoena == null ? "berria" : "berreraikia")}: {Aurrefab} ({string.Join(", ", ezberdinak)})");
            if (!aplikatu)
            {
                return;
            }

            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var instantzia = (GameObject)PrefabUtility.InstantiatePrefab(oinarria, aurrebista);
                instantzia.name = "PF_Munstroa";
                instantzia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Etsaia etsaia = instantzia.GetComponent<Etsaia>();
                var so = new SerializedObject(etsaia);
                so.FindProperty("_bizitza").floatValue = Bizitza;
                so.FindProperty("_erasoKaltea").floatValue = ErasoKaltea;
                so.FindProperty("_jarraituAbiadura").floatValue = JarraituAbiadura;
                so.FindProperty("_bilatuAbiadura").floatValue = BilatuAbiadura;
                so.FindProperty("_txundiTartea").floatValue = TxundiTartea;
                so.FindProperty("_ikusDistantzia").floatValue = IkusDistantzia;
                so.ApplyModifiedPropertiesWithoutUndo();
                instantzia.GetComponent<NavMeshAgent>().speed = JarraituAbiadura;

                Animator an = instantzia.GetComponentInChildren<Animator>();
                an.runtimeAnimatorController = ac;
                foreach (SkinnedMeshRenderer r in instantzia.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    r.sharedMesh = gorputza;
                    // M_Main → larrua; M_Joints (artikulazioak) → gihar bustia.
                    r.sharedMaterials = Enumerable.Range(0, r.sharedMaterials.Length).Select(i => i == 0 ? mat.Larrua : mat.Giharra).ToArray();
                }

                Gehigarriak(an, instantzia.transform, mat, atzaparra);
                // Eskalak gehigarrien ondoren: atzaparrak eskuekin batera hazten dira.
                foreach ((HumanBodyBones h, float eskala) in Eskalak)
                {
                    Transform t = an.GetBoneTransform(h) ?? throw new InvalidOperationException($"Hezurra falta da: {h}");
                    t.localScale = Vector3.one * eskala;
                }

                var iturria = instantzia.AddComponent<AudioSource>();
                iturria.playOnAwake = false;
                iturria.spatialBlend = 1f;
                iturria.rolloffMode = AudioRolloffMode.Logarithmic;
                iturria.minDistance = 2.5f;
                iturria.maxDistance = 35f;
                instantzia.AddComponent<MunstroSoinuak>().Konfiguratu(etsaia, iturria,
                    new[] { soinuak["Orroa1"], soinuak["Orroa2"] }, new[] { soinuak["Erasoa1"], soinuak["Erasoa2"] },
                    new[] { soinuak["Mina1"], soinuak["Mina2"] }, new[] { soinuak["Heriotza"] });
                instantzia.AddComponent<MunstroJarrera>().Konfiguratu(an, etsaia);
                instantzia.AddComponent<MunstroHarrapakina>().Konfiguratu(etsaia, mat.Zelula, mat.ZelulaSoinua, 8);
                new GameObject(Bertsioa).transform.SetParent(instantzia.transform, false);
                PrefabUtility.SaveAsPrefabAsset(instantzia, Aurrefab, out bool gordeta);
                if (!gordeta)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {Aurrefab}");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }

            egiaztapenak.Add($"Munstroa gordeta: {Aurrefab}");
        }

        private static void AldaeraAurrefabrikatua(Aldaera a, Material larrua, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var oinarria = AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab);
            if (oinarria == null)
            {
                aldaketak.Add($"Aldaera berria: {a.Aurrefab} (PF_Munstroa sortu ondoren)");
                return;
            }

            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(a.Aurrefab);
            var ezberdinak = new List<string>();
            if (dagoena == null)
            {
                ezberdinak.Add("ez dago");
            }
            else
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(dagoena) != oinarria) ezberdinak.Add("ez da PF_Munstroa-ren aldaera");
                if (dagoena.transform.Find(a.Bertsioa) == null) ezberdinak.Add(a.Bertsioa);
                Etsaia e = dagoena.GetComponent<Etsaia>();
                if (e == null || !Mathf.Approximately(new SerializedObject(e).FindProperty("_bizitza").floatValue, a.Bizitza)) ezberdinak.Add("bizitza");
                if (dagoena.GetComponentInChildren<SkinnedMeshRenderer>(true)?.sharedMaterials.FirstOrDefault() != larrua) ezberdinak.Add("larrua");
            }

            if (ezberdinak.Count == 0)
            {
                egiaztapenak.Add($"Aldaera zuzena: {a.Aurrefab}");
                return;
            }

            aldaketak.Add($"Aldaera {(dagoena == null ? "berria" : "berreraikia")}: {a.Aurrefab} ({string.Join(", ", ezberdinak)})");
            if (!aplikatu)
            {
                return;
            }

            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var instantzia = (GameObject)PrefabUtility.InstantiatePrefab(oinarria, aurrebista);
                instantzia.name = $"PF_Munstroa_{a.Izena}";
                var so = new SerializedObject(instantzia.GetComponent<Etsaia>());
                so.FindProperty("_bizitza").floatValue = a.Bizitza;
                so.FindProperty("_erasoKaltea").floatValue = a.ErasoKaltea;
                so.FindProperty("_jarraituAbiadura").floatValue = a.Jarraitu;
                so.FindProperty("_bilatuAbiadura").floatValue = a.Bilatu;
                so.FindProperty("_txundiTartea").floatValue = a.TxundiTartea;
                so.ApplyModifiedPropertiesWithoutUndo();
                NavMeshAgent agentea = instantzia.GetComponent<NavMeshAgent>();
                agentea.speed = a.Jarraitu;
                agentea.height = 1.8f * a.Eskala;
                var kapsula = instantzia.GetComponent<CapsuleCollider>();
                kapsula.center = new Vector3(0f, 0.9f * a.Eskala, 0f);
                kapsula.height = 1.8f * a.Eskala;
                kapsula.radius = Mathf.Min(0.4f, 0.3f * a.Eskala);
                Animator an = instantzia.GetComponentInChildren<Animator>();
                an.transform.localScale = Vector3.one * a.Eskala;
                foreach (SkinnedMeshRenderer r in instantzia.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Material[] m = r.sharedMaterials;
                    m[0] = larrua;
                    r.sharedMaterials = m;
                }

                new GameObject(a.Bertsioa).transform.SetParent(instantzia.transform, false);
                PrefabUtility.SaveAsPrefabAsset(instantzia, a.Aurrefab, out bool gordeta);
                if (!gordeta)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {a.Aurrefab}");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }

            egiaztapenak.Add($"Aldaera gordeta: {a.Aurrefab}");
        }

        /// <summary>Atzaparrak (hatz bakoitzeko bat, erdiko falangean), arantzak bizkarrean eta sorbaldetan, begiak buruan. Geruza: ereduarena.</summary>
        private static void Gehigarriak(Animator an, Transform erroa, Materialak mat, Mesh atzaparra)
        {
            Material hezurra = mat.Hezurra;
            Material begiak = mat.Begiak;
            Transform H(HumanBodyBones h) => an.GetBoneTransform(h) ?? throw new InvalidOperationException($"Hezurra falta da: {h}");
            int geruza = an.gameObject.layer;
            Vector3 aurrera = erroa.forward;
            Vector3 eskuina = erroa.right;
            Vector3 gora = erroa.up;

            void Konoa(string izena, Transform gurasoa, Vector3 oina, Vector3 norabidea, float luzera, float erradioa, Vector3 okerra)
            {
                var o = new GameObject(izena) { layer = geruza };
                o.transform.SetParent(gurasoa, false);
                o.transform.position = oina;
                // +Y norabidean, +Z okerdurarantz (malla +Z-rantz okertzen da).
                o.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(okerra, norabidea).normalized, norabidea);
                Vector3 g = gurasoa.lossyScale;
                o.transform.localScale = new Vector3(erradioa / g.x, luzera / g.y, erradioa / g.z);
                o.AddComponent<MeshFilter>().sharedMesh = atzaparra;
                o.AddComponent<MeshRenderer>().sharedMaterial = hezurra;
            }

            // Atzaparrak: erdiko falangetik, hatzaren norabidean, behera okertuta.
            foreach ((string alde, HumanBodyBones[] hatzak) in new[]
                     {
                         ("E", new[] { HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftRingIntermediate }),
                         ("S", new[] { HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightRingIntermediate }),
                     })
            {
                foreach (HumanBodyBones h in hatzak)
                {
                    Transform falangea = H(h);
                    Transform umea = falangea.childCount > 0 ? falangea.GetChild(0) : null;
                    Vector3 norabidea = umea != null ? (umea.position - falangea.position).normalized : (falangea.position - falangea.parent.position).normalized;
                    Konoa($"Munstro_Atzaparra_{alde}_{h}", falangea, falangea.position, norabidea, 0.11f, 0.012f, -gora);
                }
            }

            // Arantzak: bizkarrezurrean behetik gora, atzerantz eta gorantz; sorbaldetan, gora eta kanpora.
            Transform bizkarra = H(HumanBodyBones.Spine);
            Transform bularra = H(HumanBodyBones.Chest);
            Transform goikoa = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? bularra;
            (Transform Hezurra, float Albo, float Luzera)[] arantzak =
            {
                (bizkarra, 0f, 0.13f), (bularra, -0.05f, 0.17f), (bularra, 0.05f, 0.17f), (goikoa, -0.07f, 0.21f), (goikoa, 0.07f, 0.21f), (goikoa, 0f, 0.15f),
            };
            for (int i = 0; i < arantzak.Length; i++)
            {
                (Transform h, float albo, float luzera) = arantzak[i];
                Vector3 oina = h.position - aurrera * 0.07f + eskuina * albo + gora * (goikoa == h && Mathf.Approximately(albo, 0f) ? 0.1f : 0f);
                Vector3 norabidea = (-aurrera * 0.75f + gora * 0.6f + eskuina * albo * 2.5f).normalized;
                Konoa($"Munstro_Arantza_{i:00}", h, oina, norabidea, luzera, 0.022f, gora);
            }

            foreach ((string alde, HumanBodyBones h, float zeinua) in new[] { ("E", HumanBodyBones.LeftUpperArm, -1f), ("S", HumanBodyBones.RightUpperArm, 1f) })
            {
                Transform besoa = H(h);
                Vector3 norabidea = (gora * 0.85f + eskuina * zeinua * 0.35f - aurrera * 0.3f).normalized;
                Konoa($"Munstro_Arantza_Sorbalda_{alde}", besoa, besoa.position + gora * 0.03f, norabidea, 0.12f, 0.02f, -aurrera);
            }

            // Besaurreetako arantzak (ukondotik eskumuturrera, atzerantz).
            foreach ((string alde, HumanBodyBones h, float zeinua) in new[] { ("E", HumanBodyBones.LeftLowerArm, -1f), ("S", HumanBodyBones.RightLowerArm, 1f) })
            {
                Transform besaurrea = H(h);
                Transform eskua = besaurrea.GetChild(0);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 oina = Vector3.Lerp(besaurrea.position, eskua.position, 0.3f + i * 0.35f) - aurrera * 0.03f;
                    Konoa($"Munstro_Arantza_Besoa_{alde}{i}", besaurrea, oina, (-aurrera * 0.8f + gora * 0.45f + eskuina * zeinua * 0.2f).normalized, 0.09f - i * 0.015f, 0.014f, gora);
                }
            }

            Mesh esfera = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            // Pustulak bizkarrean: distira laranja ahula (iluntasunean silueta irakurtzeko).
            (Transform H, Vector3 Desp, float R)[] pustulak =
            {
                (bularra, -aurrera * 0.1f + eskuina * 0.09f + gora * 0.02f, 0.018f), (bularra, -aurrera * 0.09f - eskuina * 0.1f - gora * 0.04f, 0.015f),
                (goikoa, -aurrera * 0.11f + eskuina * 0.12f + gora * 0.06f, 0.016f), (bizkarra, -aurrera * 0.09f - eskuina * 0.06f, 0.014f),
            };
            for (int i = 0; i < pustulak.Length; i++)
            {
                (Transform ph, Vector3 desp, float r) = pustulak[i];
                var o = new GameObject($"Munstro_Pustula_{i}") { layer = geruza };
                o.transform.SetParent(ph, false);
                o.transform.position = ph.position + desp;
                Vector3 g = ph.lossyScale;
                o.transform.localScale = new Vector3(r * 2f / g.x, r * 1.6f / g.y, r * 2f / g.z);
                o.AddComponent<MeshFilter>().sharedMesh = esfera;
                var pr = o.AddComponent<MeshRenderer>();
                pr.sharedMaterial = mat.Pustula;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Begiak: buruaren aurrealdean, distira laranja (GI-rik gabe, argirik gabe).
            Transform burua = H(HumanBodyBones.Head);
            foreach (float albo in new[] { -1f, 1f })
            {
                var o = new GameObject($"Munstro_Begia_{(albo < 0f ? "E" : "S")}") { layer = geruza };
                o.transform.SetParent(burua, false);
                o.transform.position = burua.position + gora * 0.1f + aurrera * 0.095f + eskuina * albo * 0.036f;
                o.transform.rotation = erroa.rotation;
                Vector3 g = burua.lossyScale;
                o.transform.localScale = new Vector3(0.026f / g.x, 0.018f / g.y, 0.02f / g.z);
                o.AddComponent<MeshFilter>().sharedMesh = esfera;
                var r = o.AddComponent<MeshRenderer>();
                r.sharedMaterial = begiak;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
