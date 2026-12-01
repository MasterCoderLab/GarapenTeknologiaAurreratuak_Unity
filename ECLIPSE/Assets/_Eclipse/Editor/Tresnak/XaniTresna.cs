using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Narratiba;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A14.2: XANI (irakasle fikziozkoa, parodia; ez dagokio inongo pertsona errealari) eta bere aktiboak, guztiak propioak:
    /// - itxura: Rocketbox Medical_Male_02 (MIT), bata zuri zikina eta bertsio infektatua (a14_xani_testurak.py) → PF_RB_Xani(_Infektatua) aldaerak;
    /// - labana, suhiltzaileen aizkora eta proba-terminala: kodez sortutako mallak (prisma biselatuak eta zilindroak) eta URP materialak;
    /// - AC_Xani (UAL1/UAL2, CC0): zain labanarekin, ibilera formala, hitz egin, haserre eta eraldaketa (aizkora hartu);
    /// - PF_Npc_Xani: NpcElkarrizketa, IrakasleEtsaia ("xani_etsai" → PF_Etsaia_Xani, "xani_garaituta") eta XaniKontrola.
    /// Aurrebista lehenetsita; aplikatu idenpotentea (bigarren exekuzioa: 0 aldaketa). Txostena docs/qa/tresnak. Marka: ECL_XANITRESNA_OK / _ERROR.
    /// </summary>
    public static class XaniTresna
    {
        private const string Tresna = "XaniTresna";
        private const string Marka = "ECL_XANITRESNA";
        public const string Bertsioa = "A14.2-v2";
        public const string DatuKarpeta = "Assets/_Eclipse/Datuak/Xani";
        internal const string MallaKarpeta = DatuKarpeta + "/Mallak";
        internal const string MaterialKarpeta = DatuKarpeta + "/Materialak";
        private const string BaliabideKarpeta = "Assets/Resources/Narratiba/Xani";
        private const string TesturaKarpeta = "Assets/_Eclipse/Datuak/Pertsonaiak/Xani/Testurak";
        internal const string ItxuraKarpeta = "Assets/Resources/Pertsonaiak";
        public const string NpcAurrefab = DatuKarpeta + "/PF_Npc_Xani.prefab";
        public const string TerminalAurrefab = DatuKarpeta + "/PF_Xani_Terminala.prefab";
        private const string Kontrolagailua = DatuKarpeta + "/AC_Xani.controller";
        internal const string LetraBidea = "Assets/Resources/Letrak/SourceCodePro-Regular SDF.asset";

        [MenuItem("ECLIPSE/Narratiba/XANI: aurrebista")]
        private static void MenuAurrebista() => Debug.Log(Editorean(false));

        [MenuItem("ECLIPSE/Narratiba/XANI: aplikatu")]
        private static void MenuAplikatu() => Debug.Log(Editorean(true));

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", DatuKarpeta, "XANI (A14.2)");
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Play modutik kanpo exekutatu");
                }

                if (aplikatu)
                {
                    foreach (string k in new[] { DatuKarpeta, MallaKarpeta, MaterialKarpeta, BaliabideKarpeta })
                    {
                        AtrezzoPiezak.KarpetaZiurtatu(k);
                    }
                }

                Texture2D bata = Testura($"{TesturaKarpeta}/xani_body_color.jpg", aplikatu, aldaketak, egiaztapenak);
                Texture2D bataInf = Testura($"{TesturaKarpeta}/xani_body_infektatua_color.jpg", aplikatu, aldaketak, egiaztapenak);
                var m = Materialak(bata, bataInf, aplikatu, aldaketak, egiaztapenak);
                Mesh labana = MeshGorde("SM_Xani_Labana", LabanaMalla(), aplikatu, aldaketak, egiaztapenak);
                Mesh burua = MeshGorde("SM_Xani_Aizkora_Burua", AizkoraBurua(), aplikatu, aldaketak, egiaztapenak);
                Mesh kirtena = MeshGorde("SM_Xani_Aizkora_Kirtena", AizkoraKirtena(), aplikatu, aldaketak, egiaztapenak);
                Mesh kontsola = MeshGorde("SM_Xani_Terminala", KontsolaMalla(), aplikatu, aldaketak, egiaztapenak);
                Mesh pantaila = MeshGorde("SM_Xani_Terminala_Pantaila", PantailaMalla(), aplikatu, aldaketak, egiaztapenak);
                AnimatorController ac = Kontrolagailua_(aplikatu, aldaketak, egiaztapenak);

                Aurrefab($"{BaliabideKarpeta}/PF_Xani_Labana.prefab", $"{Bertsioa}|labana", aplikatu, aldaketak, egiaztapenak, eszena =>
                    Pieza("PF_Xani_Labana", null, labana, new[] { m["Altzairua"], m["Gomazkoa"] }, eszena));
                Aurrefab($"{BaliabideKarpeta}/PF_Xani_Aizkora.prefab", $"{Bertsioa}|aizkora", aplikatu, aldaketak, egiaztapenak, eszena =>
                {
                    GameObject erroa = Hutsa("PF_Xani_Aizkora", eszena);
                    Pieza("Burua", erroa.transform, burua, new[] { m["Pintura"], m["Altzairua"] }, eszena);
                    Pieza("Kirtena", erroa.transform, kirtena, new[] { m["Horia"], m["Gomazkoa"] }, eszena);
                    return erroa;
                });
                Itxurak(m, aplikatu, aldaketak, egiaztapenak);
                Aurrefab(TerminalAurrefab, $"{Bertsioa}|terminala", aplikatu, aldaketak, egiaztapenak, eszena => Terminala(kontsola, pantaila, m, eszena));
                Aurrefab(NpcAurrefab, $"{Bertsioa}|npc", aplikatu, aldaketak, egiaztapenak, eszena => Npc(ac, m, eszena));

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak);
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }

        // ---------- Testurak eta materialak ----------

        internal static Texture2D Testura(string bidea, bool aplikatu, List<string> a, List<string> e)
        {
            var ti = AssetImporter.GetAtPath(bidea) as TextureImporter ?? throw new FileNotFoundException($"Ez dago {bidea} (a14_xani_testurak.py)");
            bool zuzena = ti.sRGBTexture && ti.maxTextureSize == 1024 && ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.CompressedHQ;
            if (zuzena)
            {
                e.Add($"{bidea}: inportazioa zuzena");
            }
            else
            {
                a.Add($"{bidea}: inportazioa (sRGB, 1024, mip, HQ)");
                if (aplikatu)
                {
                    ti.sRGBTexture = true;
                    ti.maxTextureSize = 1024;
                    ti.mipmapEnabled = true;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(bidea);
        }

        private static Dictionary<string, Material> Materialak(Texture2D bata, Texture2D bataInf, bool aplikatu, List<string> a, List<string> e)
        {
            var d = new Dictionary<string, Material>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("URP Lit ez dago");
            d["Altzairua"] = Materiala("M_Xani_Altzairua", lit, new Color(0.62f, 0.64f, 0.66f), 0.92f, 0.78f, null, aplikatu, a, e);
            d["Gomazkoa"] = Materiala("M_Xani_Gomazkoa", lit, new Color(0.05f, 0.05f, 0.055f), 0f, 0.32f, null, aplikatu, a, e);
            d["Pintura"] = Materiala("M_Xani_Pintura", lit, new Color(0.62f, 0.06f, 0.07f), 0.25f, 0.55f, Color.black, aplikatu, a, e);
            d["Horia"] = Materiala("M_Xani_Horia", lit, new Color(0.85f, 0.62f, 0.1f), 0f, 0.5f, null, aplikatu, a, e);
            d["Kontsola"] = Materiala("M_Xani_Kontsola", lit, new Color(0.16f, 0.18f, 0.2f), 0.7f, 0.45f, null, aplikatu, a, e);
            d["Pantaila"] = Materiala("M_Xani_Pantaila", lit, new Color(0.02f, 0.03f, 0.04f), 0f, 0.85f, new Color(0.15f, 0.55f, 0.7f) * 0.35f, aplikatu, a, e);
            // Itxurak: jatorrizko Rocketbox materialen kopiak, gorputzaren testura berriarekin (normalak eta metal-mapak berberak).
            Material jatorria = JatorrizkoMateriala("PF_RB_Medical_Male_02");
            Material jatorriaInf = JatorrizkoMateriala("PF_RB_Medical_Male_02_Infektatua");
            d["Bata"] = Kopia("M_RB_Xani_body", jatorria, bata, aplikatu, a, e);
            d["BataInf"] = Kopia("M_RB_Xani_body_Infektatua", jatorriaInf, bataInf, aplikatu, a, e);
            return d;
        }

        internal static Material JatorrizkoMateriala(string aurrefab)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>($"{ItxuraKarpeta}/{aurrefab}.prefab") ?? throw new FileNotFoundException(aurrefab);
            return p.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials[0];
        }

        private static Material Materiala(string izena, Shader shader, Color kolorea, float metala, float leuntasuna, Color? emisioa, bool aplikatu, List<string> a, List<string> e)
        {
            string bidea = $"{MaterialKarpeta}/{izena}.mat";
            string sinadura = $"{Bertsioa}|{kolorea}|{metala}|{leuntasuna}|{(emisioa.HasValue ? emisioa.Value.ToString() : "-")}";
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            if (m != null && Sinadura(bidea) == sinadura)
            {
                e.Add($"{bidea}: zuzena");
                return m;
            }

            a.Add($"{bidea}: {(m == null ? "sortu" : "eguneratu")}");
            if (!aplikatu)
            {
                return m ?? new Material(shader);
            }

            bool berria = m == null;
            m ??= new Material(shader);
            m.shader = shader;
            m.SetColor("_BaseColor", kolorea);
            m.SetFloat("_Metallic", metala);
            m.SetFloat("_Smoothness", leuntasuna);
            if (emisioa.HasValue)
            {
                // A12-ko ikasgaia: URP-n emisioa RealtimeEmissive-rekin (EmissiveIsBlack-ek _EMISSION kentzen du); MPB-k pizten du runtime-n.
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emisioa.Value);
            }

            if (berria)
            {
                AssetDatabase.CreateAsset(m, bidea);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }

            SinaduraIdatzi(bidea, sinadura);
            return m;
        }

        internal static Material Kopia(string izena, Material jatorria, Texture2D testura, bool aplikatu, List<string> a, List<string> e, string karpeta = null)
        {
            // A14.5: karpeta aukerakoa (LanaTresna); lehenetsia XANI-rena.
            string bidea = $"{karpeta ?? MaterialKarpeta}/{izena}.mat";
            string sinadura = $"{Bertsioa}|{AssetDatabase.GetAssetPath(jatorria)}|{AssetDatabase.GetAssetPath(testura)}";
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            if (m != null && Sinadura(bidea) == sinadura)
            {
                e.Add($"{bidea}: zuzena");
                return m;
            }

            a.Add($"{bidea}: {(m == null ? "sortu" : "eguneratu")} ({jatorria.name} + {testura.name})");
            if (!aplikatu)
            {
                return m ?? jatorria;
            }

            var berria = new Material(jatorria) { name = izena };
            berria.SetTexture("_BaseMap", testura);
            if (berria.HasProperty("_MainTex"))
            {
                berria.SetTexture("_MainTex", testura);
            }

            if (m == null)
            {
                AssetDatabase.CreateAsset(berria, bidea);
                m = berria;
            }
            else
            {
                EditorUtility.CopySerialized(berria, m);
                m.name = izena;
                EditorUtility.SetDirty(m);
            }

            SinaduraIdatzi(bidea, sinadura);
            return m;
        }

        internal static string Sinadura(string bidea) => AssetImporter.GetAtPath(bidea)?.userData ?? string.Empty;

        internal static void SinaduraIdatzi(string bidea, string sinadura)
        {
            AssetImporter ai = AssetImporter.GetAtPath(bidea);
            if (ai != null && ai.userData != sinadura)
            {
                ai.userData = sinadura;
                ai.SaveAndReimport();
            }
        }

        // ---------- Mallak (kodez: prisma ganbilak ertz zorrotzarekin, kaxak eta zilindroak) ----------

        private sealed class Malla
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Vector3> _n = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly SortedDictionary<int, List<int>> _t = new SortedDictionary<int, List<int>>();

            private List<int> T(int mat)
            {
                if (!_t.TryGetValue(mat, out List<int> l))
                {
                    l = new List<int>();
                    _t[mat] = l;
                }

                return l;
            }

            /// <summary>Aurpegi laua (triangelu-haizea), normala erpinetatik; kanporantz <paramref name="kanpora"/> norabidean.</summary>
            public void Poligonoa(int mat, IList<Vector3> p, Vector3 kanpora)
            {
                Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                bool alderantziz = Vector3.Dot(n, kanpora) < 0f;
                if (alderantziz)
                {
                    n = -n;
                }

                int b = _v.Count;
                Vector3 u = (p[1] - p[0]).normalized;
                Vector3 w = Vector3.Cross(n, u);
                foreach (Vector3 q in p)
                {
                    _v.Add(q);
                    _n.Add(n);
                    _uv.Add(new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, w)) * 4f);
                }

                List<int> l = T(mat);
                for (int i = 1; i < p.Count - 1; i++)
                {
                    if (alderantziz)
                    {
                        l.Add(b);
                        l.Add(b + i + 1);
                        l.Add(b + i);
                    }
                    else
                    {
                        l.Add(b);
                        l.Add(b + i);
                        l.Add(b + i + 1);
                    }
                }
            }

            /// <summary>
            /// Prisma ganbila: <paramref name="profila"/> XY planoan (ganbila), lodiera Z-n erpin bakoitzeko faktorearekin (ertz zorrotza: faktore txikia).
            /// Gero <paramref name="m"/> matrizea (kokapena eta biraketa).
            /// </summary>
            public void Prisma(int mat, Vector2[] profila, float lodiera, Func<Vector2, float> faktorea, Matrix4x4 m)
            {
                int n = profila.Length;
                var aurrea = new Vector3[n];
                var atzea = new Vector3[n];
                Vector2 erdia = profila.Aggregate(Vector2.zero, (s, q) => s + q) / n;
                for (int i = 0; i < n; i++)
                {
                    float z = lodiera * 0.5f * Mathf.Max(0.05f, faktorea(profila[i]));
                    aurrea[i] = m.MultiplyPoint3x4(new Vector3(profila[i].x, profila[i].y, z));
                    atzea[i] = m.MultiplyPoint3x4(new Vector3(profila[i].x, profila[i].y, -z));
                }

                Vector3 zAurrera = m.MultiplyVector(Vector3.forward);
                Poligonoa(mat, aurrea, zAurrera);
                Poligonoa(mat, atzea.Reverse().ToArray(), -zAurrera);
                Vector3 erdia3 = m.MultiplyPoint3x4(new Vector3(erdia.x, erdia.y, 0f));
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 erdiErtza = (aurrea[i] + aurrea[j] + atzea[i] + atzea[j]) * 0.25f;
                    Poligonoa(mat, new[] { aurrea[i], atzea[i], atzea[j], aurrea[j] }, erdiErtza - erdia3);
                }
            }

            public void Kaxa(int mat, Vector3 erdia, Vector3 tamaina, Quaternion biraketa)
            {
                Vector3 h = tamaina * 0.5f;
                Vector3 P(float x, float y, float z) => erdia + biraketa * new Vector3(x * h.x, y * h.y, z * h.z);
                Vector3[] ardatzak = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (Vector3 ar in ardatzak)
                {
                    Vector3 u = Mathf.Abs(ar.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 w = Vector3.Cross(ar, u);
                    Vector3 c = ar;
                    var lau = new[] { c - u - w, c + u - w, c + u + w, c - u + w }.Select(q => P(q.x, q.y, q.z)).ToArray();
                    Poligonoa(mat, lau, biraketa * ar);
                }
            }

            public void Zilindroa(int mat, Vector3 a, Vector3 b, float r, int aldeak = 12)
            {
                Vector3 ardatza = (b - a).normalized;
                Vector3 u = Vector3.Cross(ardatza, Mathf.Abs(ardatza.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 w = Vector3.Cross(ardatza, u);
                var behea = new Vector3[aldeak];
                var goia = new Vector3[aldeak];
                for (int i = 0; i < aldeak; i++)
                {
                    float ang = i * Mathf.PI * 2f / aldeak;
                    Vector3 o = (u * Mathf.Cos(ang) + w * Mathf.Sin(ang)) * r;
                    behea[i] = a + o;
                    goia[i] = b + o;
                }

                for (int i = 0; i < aldeak; i++)
                {
                    int j = (i + 1) % aldeak;
                    Vector3 erdia = (behea[i] + behea[j] + goia[i] + goia[j]) * 0.25f;
                    Vector3 kanpora = erdia - (a + b) * 0.5f - ardatza * Vector3.Dot(erdia - (a + b) * 0.5f, ardatza);
                    Poligonoa(mat, new[] { behea[i], behea[j], goia[j], goia[i] }, kanpora);
                }

                Poligonoa(mat, goia, ardatza);
                Poligonoa(mat, behea.Reverse().ToArray(), -ardatza);
            }

            public Mesh Eraiki(string izena)
            {
                var m = new Mesh { name = izena };
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetUVs(0, _uv);
                int[] gakoak = _t.Keys.ToArray();
                m.subMeshCount = gakoak.Length;
                for (int i = 0; i < gakoak.Length; i++)
                {
                    m.SetTriangles(_t[gakoak[i]], i);
                }

                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>Labana: jatorria heldulekuaren erdian, heldulekua +Y ardatzean; xafla Y-n gora, ahoa +X aldean (ertz zorrotza).</summary>
        private static Mesh LabanaMalla()
        {
            var g = new Malla();
            g.Zilindroa(1, new Vector3(0f, -0.055f, 0f), new Vector3(0f, 0.055f, 0f), 0.0135f, 10);
            g.Zilindroa(0, new Vector3(0f, -0.066f, 0f), new Vector3(0f, -0.055f, 0f), 0.0155f, 10);
            g.Kaxa(0, new Vector3(0.002f, 0.061f, 0f), new Vector3(0.052f, 0.011f, 0.024f), Quaternion.identity);
            Vector2[] xafla = { new Vector2(-0.009f, 0.066f), new Vector2(0.017f, 0.066f), new Vector2(0.0185f, 0.15f), new Vector2(0.0125f, 0.215f),
                new Vector2(-0.004f, 0.277f), new Vector2(-0.009f, 0.24f) };
            g.Prisma(0, xafla, 0.0042f, q => q.x > 0.004f || q.y > 0.26f ? 0.2f : 1f, Matrix4x4.identity);
            return g.Eraiki("SM_Xani_Labana");
        }

        /// <summary>Aizkoraren burua (suhiltzaileena): begia, aho zabala (+X) ertz altzairuduna eta pikoa (−X). Heldulekuaren goiko muturrean.</summary>
        private static Mesh AizkoraBurua()
        {
            var g = new Malla();
            g.Kaxa(0, new Vector3(0f, 0.63f, 0f), new Vector3(0.062f, 0.125f, 0.046f), Quaternion.identity);
            Vector2[] ahoa = { new Vector2(0.03f, 0.592f), new Vector2(0.15f, 0.56f), new Vector2(0.155f, 0.7f), new Vector2(0.03f, 0.668f) };
            g.Prisma(0, ahoa, 0.04f, q => q.x > 0.14f ? 0.18f : 1f, Matrix4x4.identity);
            Vector2[] ertza = { new Vector2(0.148f, 0.56f), new Vector2(0.172f, 0.552f), new Vector2(0.182f, 0.63f), new Vector2(0.172f, 0.708f), new Vector2(0.148f, 0.7f) };
            g.Prisma(1, ertza, 0.008f, q => q.x > 0.17f ? 0.3f : 1f, Matrix4x4.identity);
            Vector2[] pikoa = { new Vector2(-0.03f, 0.602f), new Vector2(-0.03f, 0.66f), new Vector2(-0.16f, 0.642f) };
            g.Prisma(0, pikoa, 0.032f, q => q.x < -0.12f ? 0.25f : 1f, Matrix4x4.identity);
            return g.Eraiki("SM_Xani_Aizkora_Burua");
        }

        /// <summary>Heldulekua: beira-zuntz horia, beheko heldulekua gomazkoa (ukabila hemen: jatorria).</summary>
        private static Mesh AizkoraKirtena()
        {
            var g = new Malla();
            g.Zilindroa(0, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.6f, 0f), 0.0185f, 12);
            g.Zilindroa(1, new Vector3(0f, -0.13f, 0f), new Vector3(0f, 0.09f, 0f), 0.021f, 12);
            g.Zilindroa(1, new Vector3(0f, -0.14f, 0f), new Vector3(0f, -0.13f, 0f), 0.025f, 12);
            return g.Eraiki("SM_Xani_Aizkora_Kirtena");
        }

        /// <summary>Terminal-kontsola zutik: oina, zutabea, mahai makurra eta pantailaren karkasa. Pantaila +Z-ra begira.</summary>
        private static Mesh KontsolaMalla()
        {
            var g = new Malla();
            g.Kaxa(0, new Vector3(0f, 0.025f, 0f), new Vector3(0.64f, 0.05f, 0.52f), Quaternion.identity);
            g.Kaxa(0, new Vector3(0f, 0.48f, -0.04f), new Vector3(0.24f, 0.86f, 0.22f), Quaternion.identity);
            g.Kaxa(0, new Vector3(0f, 0.93f, 0.04f), new Vector3(0.68f, 0.06f, 0.42f), Quaternion.Euler(-22f, 0f, 0f));
            g.Kaxa(0, new Vector3(0f, 1.24f, -0.1f), new Vector3(0.58f, 0.4f, 0.06f), Quaternion.Euler(-12f, 0f, 0f));
            // v2: pantailaren euskarria mahaitik (lehen pantaila airean zegoen).
            g.Kaxa(0, new Vector3(0f, 1.0f, -0.13f), new Vector3(0.07f, 0.2f, 0.045f), Quaternion.identity);
            return g.Eraiki("SM_Xani_Terminala");
        }

        private static Mesh PantailaMalla()
        {
            var g = new Malla();
            g.Kaxa(0, new Vector3(0f, 1.243f, -0.066f), new Vector3(0.52f, 0.34f, 0.006f), Quaternion.Euler(-12f, 0f, 0f));
            return g.Eraiki("SM_Xani_Terminala_Pantaila");
        }

        private static Mesh MeshGorde(string izena, Mesh mesh, bool aplikatu, List<string> a, List<string> e)
        {
            string bidea = $"{MallaKarpeta}/{izena}.asset";
            var zaharra = AssetDatabase.LoadAssetAtPath<Mesh>(bidea);
            bool berdina = zaharra != null && zaharra.vertexCount == mesh.vertexCount && zaharra.subMeshCount == mesh.subMeshCount
                           && zaharra.vertices.SequenceEqual(mesh.vertices) && zaharra.triangles.SequenceEqual(mesh.triangles);
            if (berdina)
            {
                e.Add($"{bidea}: zuzena ({mesh.triangles.Length / 3} triangelu)");
                return zaharra;
            }

            a.Add($"{bidea}: {(zaharra != null ? "eguneratu" : "sortu")} ({mesh.vertexCount} erpin, {mesh.triangles.Length / 3} triangelu)");
            if (!aplikatu)
            {
                return zaharra != null ? zaharra : mesh;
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

        // ---------- Animator-a ----------

        private static AnimatorController Kontrolagailua_(bool aplikatu, List<string> a, List<string> e)
        {
            var def = new AnimKontrolDef
            {
                Parametroak = new[]
                {
                    ("Abiadura", AnimatorControllerParameterType.Float), ("HitzEgiten", AnimatorControllerParameterType.Bool),
                    ("Haserre", AnimatorControllerParameterType.Bool), ("Eraldatu", AnimatorControllerParameterType.Trigger),
                },
                Geruzak = new[]
                {
                    new AnimGeruzaDef
                    {
                        Izena = "Oinarria", Lehenetsia = "Mugimendua",
                        Egoerak = new[]
                        {
                            // Zain: besoa altxatuta (zuzia bezala) → labana erakutsiz. Ibilera formala, mantso (irakaslea, baina urduri).
                            new AnimEgoeraDef
                            {
                                Izena = "Mugimendua", Parametroa = "Abiadura", Kokapena = new Vector3(300f, 0f),
                                Umeak = new[] { new AnimUmeDef { Klipa = "Idle_Torch_Loop", Atalasea = 0f }, new AnimUmeDef { Klipa = "Walk_Formal_Loop", Atalasea = 1.15f } },
                            },
                            new AnimEgoeraDef { Izena = "Hitz", Klipa = "Idle_Talking_Loop", Abiadura = 1.15f, Kokapena = new Vector3(560f, 60f) },
                            new AnimEgoeraDef { Izena = "Hitz_Haserre", Klipa = "Idle_No_Loop", Abiadura = 1.25f, Kokapena = new Vector3(560f, 180f) },
                            // Eraldaketa (IrakasleEtsaia, "Eraldatu"): buruko mina → ezetz → aizkora hartu (PickUp_Table) → zonbi-jarrera. ≈ 2,6 s.
                            new AnimEgoeraDef { Izena = "Eraldatu_Mina", Klipa = "Hit_Head", Abiadura = 0.8f, Kokapena = new Vector3(820f, -60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Ezetz", Klipa = "Idle_No_Loop", Abiadura = 1.6f, Kokapena = new Vector3(820f, 60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Hartu", Klipa = "PickUp_Table", Abiadura = 0.9f, Kokapena = new Vector3(820f, 180f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Zain", Klipa = "Zombie_Idle_Loop", Kokapena = new Vector3(820f, 300f) },
                        },
                        Trantsizioak = new[]
                        {
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.25f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz_Haserre", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.If, 0f) }, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Hitz", Nora = "Mugimendua", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = "Hitz_Haserre", Nora = "Mugimendua", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Eraldatu_Mina", Baldintzak = new[] { ("Eraldatu", AnimatorConditionMode.If, 0f) }, Iraupena = 0.12f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Mina", Nora = "Eraldatu_Ezetz", Irteera = 0.9f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Ezetz", Nora = "Eraldatu_Hartu", Irteera = 0.6f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Hartu", Nora = "Eraldatu_Zain", Irteera = 0.92f, Iraupena = 0.25f },
                        },
                    },
                },
            };
            Dictionary<string, AnimationClip> klipak = JokalariBisualTresna.UalKlipak();
            if (AnimatorEraikitzailea.Egiaztatu(Kontrolagailua, def, k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
            {
                a.Add($"Animator Controller: {Kontrolagailua}");
            }
            else
            {
                e.Add($"{Kontrolagailua}: zuzena");
            }

            return ac;
        }

        // ---------- Aurrefabrikatuak ----------

        internal static void Aurrefab(string bidea, string sinadura, bool aplikatu, List<string> a, List<string> e, Func<Scene, GameObject> eraiki)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(bidea) != null && Sinadura(bidea) == sinadura)
            {
                e.Add($"{bidea}: zuzena");
                return;
            }

            a.Add($"{bidea}: {(AssetDatabase.LoadAssetAtPath<GameObject>(bidea) == null ? "sortu" : "eguneratu")}");
            if (!aplikatu)
            {
                return;
            }

            Scene eszena = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject erroa = eraiki(eszena);
                PrefabUtility.SaveAsPrefabAsset(erroa, bidea);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(eszena);
            }

            SinaduraIdatzi(bidea, sinadura);
        }

        internal static GameObject Hutsa(string izena, Scene eszena)
        {
            var o = new GameObject(izena);
            SceneManager.MoveGameObjectToScene(o, eszena);
            return o;
        }

        internal static GameObject Pieza(string izena, Transform gurasoa, Mesh mesh, Material[] materialak, Scene eszena)
        {
            var o = new GameObject(izena);
            if (gurasoa != null)
            {
                o.transform.SetParent(gurasoa, false);
            }
            else
            {
                SceneManager.MoveGameObjectToScene(o, eszena);
            }

            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterials = materialak.Take(mesh.subMeshCount).ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return o;
        }

        /// <summary>XANI-ren itxurak (NpcItxura: "Xani" eta "Xani_Infektatua"): Medical_Male_02 aldaerak, gorputzaren materiala ordezkatuta.</summary>
        private static void Itxurak(Dictionary<string, Material> m, bool aplikatu, List<string> a, List<string> e)
        {
            foreach ((string iturria, string helburua, string mat) in new[] { ("PF_RB_Medical_Male_02", "PF_RB_Xani", "Bata"), ("PF_RB_Medical_Male_02_Infektatua", "PF_RB_Xani_Infektatua", "BataInf") })
            {
                string bidea = $"{ItxuraKarpeta}/{helburua}.prefab";
                Aurrefab(bidea, $"{Bertsioa}|{iturria}|{AssetDatabase.GetAssetPath(m[mat])}", aplikatu, a, e, eszena =>
                {
                    GameObject jatorria = AssetDatabase.LoadAssetAtPath<GameObject>($"{ItxuraKarpeta}/{iturria}.prefab") ?? throw new FileNotFoundException(iturria);
                    var o = (GameObject)PrefabUtility.InstantiatePrefab(jatorria, eszena);
                    o.name = helburua;
                    SkinnedMeshRenderer r = o.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    Material[] materialak = r.sharedMaterials;
                    materialak[0] = m[mat];
                    r.sharedMaterials = materialak;
                    return o;
                });
            }
        }

        private static GameObject Terminala(Mesh kontsola, Mesh pantaila, Dictionary<string, Material> m, Scene eszena)
        {
            GameObject erroa = Hutsa("PF_Xani_Terminala", eszena);
            Pieza("Gorputza", erroa.transform, kontsola, new[] { m["Kontsola"] }, eszena);
            GameObject p = Pieza("Pantaila", erroa.transform, pantaila, new[] { m["Pantaila"] }, eszena);
            var kolisioa = erroa.AddComponent<BoxCollider>();
            kolisioa.center = new Vector3(0f, 0.72f, -0.02f);
            kolisioa.size = new Vector3(0.68f, 1.46f, 0.5f);
            var oztopoa = erroa.AddComponent<NavMeshObstacle>();
            oztopoa.shape = NavMeshObstacleShape.Box;
            oztopoa.center = kolisioa.center;
            oztopoa.size = kolisioa.size;
            oztopoa.carving = true;
            oztopoa.carveOnlyStationary = true;
            // Pantailako testua (TMP 3D, propioa): fitxategia eta proba.
            TMP_FontAsset letra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LetraBidea);
            var t = new GameObject("Testua");
            t.transform.SetParent(erroa.transform, false);
            // Pantaila −12° makurtuta dago (goia atzerantz); testua Y-n 180° biratuta dagoenez, makurdura zeinua aldatuta.
            t.transform.localPosition = new Vector3(0f, 1.25f, -0.055f);
            t.transform.localRotation = Quaternion.Euler(12f, 180f, 0f);
            var tmp = t.AddComponent<TextMeshPro>();
            if (letra != null)
            {
                tmp.font = letra;
            }

            // v2: pantaila iluna da eta testuak darama distira (lehen, pantaila anbarra osoan erre eta testua ez zen irakurtzen).
            tmp.text = "<color=#FFD27A>ikasleak.xml</color>\n<size=58%><color=#9FB4C0>XANI · DATU ATZIPENA</color></size>";
            tmp.fontSize = 0.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.44f, 0.28f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var terminala = erroa.AddComponent<XaniTerminala>();
            terminala.Konfiguratu(AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_xani_terminala.asset")
                                  ?? throw new FileNotFoundException("EL_xani_terminala (NarratibaTresna lehenengo)"), p.GetComponent<MeshRenderer>());
            return erroa;
        }

        private static GameObject Npc(AnimatorController ac, Dictionary<string, Material> m, Scene eszena)
        {
            GameObject erroa = Hutsa("Xani", eszena);
            var kapsula = erroa.AddComponent<CapsuleCollider>();
            kapsula.center = new Vector3(0f, 0.9f, 0f);
            kapsula.height = 1.8f;
            kapsula.radius = 0.3f;
            var eredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JokalariBisualTresna.Ual), eszena);
            eredua.name = "Eredua";
            eredua.transform.SetParent(erroa.transform, false);
            eredua.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animator an = eredua.GetComponent<Animator>() ?? eredua.AddComponent<Animator>();
            an.avatar = AssetDatabase.LoadAllAssetsAtPath(JokalariBisualTresna.Ual).OfType<Avatar>().First();
            an.runtimeAnimatorController = ac;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (Renderer r in eredua.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(m["Kontsola"], r.sharedMaterials.Length).ToArray();
            }

            Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
            var npc = erroa.AddComponent<NpcElkarrizketa>();
            npc.Konfiguratu(AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_xani_m3.asset"), "XANI", burua, 2.6f, XaniTerminala.EtsaiBandera,
                AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_xani_2.asset"), XaniTerminala.ProbaBandera);
            // Buruzagi txikia: 650 bizitza (familiaren profila bera); saririk ez (garaipenak protokoloaren terminala askatzen du).
            var eraldaketa = erroa.AddComponent<IrakasleEtsaia>();
            eraldaketa.Konfiguratu(null, null, 650f, XaniTerminala.EtsaiBandera);
            eraldaketa.EtsaiaKonfiguratu("Borroka/PF_Etsaia_Xani", XaniKontrola.GaraituaBandera, "Xani_Eraldatua");
            erroa.AddComponent<XaniKontrola>();
            return erroa;
        }
    }
}
