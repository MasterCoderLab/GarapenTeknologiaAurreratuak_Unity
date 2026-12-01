using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Misioak;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A13.2: segurtasun-esklusaren aurrefabrikatua (Resources/Misioak/PF_Esklusa) geometria eta material propioekin: malla biselatuak
    /// (kodez), URP Lit materialak testura prozeduralekin (Datuak/Esklusa/Testurak, a13_esklusa_testurak.py), TextMeshPro kartelak eta
    /// pantailak euskaraz, argiak, faro birakaria, deskontaminazio-lainoa, soinu-iturriak, kolisionatzaileak eta NavMeshObstacle.
    /// Bi ate berdin (atzekoa eta aurrekoa, 180°-ra), malla berak partekatuta. Aurrebista / Aplikatu; idenpotentea (bertsio-marka eta
    /// aktiboen konparazioa). Marka: ECL_ESKLUSATRESNA_OK / _ERROR.
    /// </summary>
    public static class EsklusaTresna
    {
        private const string Tresna = "EsklusaTresna";
        private const string Marka = "ECL_ESKLUSATRESNA";
        public const string Bertsioa = "A13.2-v2";
        private const string Erroa = "Assets/_Eclipse/Datuak/Esklusa";
        private const string TesturaKarpeta = Erroa + "/Testurak";
        private const string MaterialKarpeta = Erroa + "/Materialak";
        private const string MallaKarpeta = Erroa + "/Mallak";
        public const string AurrefabBidea = "Assets/Resources/Misioak/PF_Esklusa.prefab";
        private const string LetraBidea = "Assets/Resources/Letrak/Montserrat-Bold SDF.asset";

        // Materialen indizeak (Eraikitzailea-ren azpimallak).
        private const int Panela = 0;
        private const int Metala = 1;
        private const int Hazard = 2;
        private const int Kautxua = 3;
        private const int PanelaIluna = 4;
        private const int Adierazlea = 5;
        private const int ArgiPanela = 6;
        private const int FaroKupula = 7;

        [MenuItem("ECLIPSE/Misioak/Esklusa (A13.2): aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Misioak/Esklusa (A13.2): aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        /// <summary>Pipeline-tik: itzultzen du aldaketa-kopurua (-1 errorea).</summary>
        public static int Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", AurrefabBidea, "Esklusa (A13.2)");
            try
            {
                foreach (string k in new[] { MaterialKarpeta, MallaKarpeta, "Assets/Resources/Misioak" })
                {
                    if (!AssetDatabase.IsValidFolder(k))
                    {
                        aldaketak.Add($"Karpeta: {k}");
                        if (aplikatu)
                        {
                            Directory.CreateDirectory(k);
                            AssetDatabase.Refresh();
                        }
                    }
                }

                Testurak(aplikatu, aldaketak);
                Material[] mat = Materialak(aplikatu, aldaketak);
                Material lainoa = LainoMateriala(aplikatu, aldaketak);
                Dictionary<string, (Mesh mesh, Material[] materialak)> meshak = Meshak(mat, aplikatu, aldaketak);

                var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(AurrefabBidea);
                Esklusa e = dagoena != null ? dagoena.GetComponent<Esklusa>() : null;
                bool aurrefabOndo = e != null && e.Bertsioa == Bertsioa && aldaketak.Count == 0;
                if (!aurrefabOndo)
                {
                    aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "eguneratua")}: {AurrefabBidea} ({Bertsioa})");
                    if (aplikatu)
                    {
                        AurrefabEraiki(meshak, mat, lainoa);
                    }
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                GameObject gordea = AssetDatabase.LoadAssetAtPath<GameObject>(AurrefabBidea);
                if (gordea != null)
                {
                    int tri = gordea.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);
                    int nulak = gordea.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Count(m => m == null);
                    egiaztapenak.Add($"{AurrefabBidea}: {gordea.GetComponentsInChildren<Transform>(true).Length} objektu, {tri} triangelu, "
                                     + $"{gordea.GetComponentsInChildren<Light>(true).Length} argi, {gordea.GetComponentsInChildren<Collider>(true).Length} kolisionatzaile, "
                                     + $"{gordea.GetComponentsInChildren<TextMeshPro>(true).Length} testu, material nulu {nulak}");
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return aldaketak.Count;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return -1;
            }
        }

        // ---------- Testurak eta materialak ----------

        private static void Testurak(bool aplikatu, List<string> a)
        {
            foreach (string bidea in Directory.GetFiles(TesturaKarpeta, "*.png").Select(p => p.Replace('\\', '/')))
            {
                var ti = AssetImporter.GetAtPath(bidea) as TextureImporter;
                if (ti == null)
                {
                    a.Add($"Inportatu gabe: {bidea}");
                    continue;
                }

                string izena = Path.GetFileNameWithoutExtension(bidea);
                bool normala = izena.EndsWith("_Normala", StringComparison.Ordinal);
                bool maskara = izena.EndsWith("_Maskara", StringComparison.Ordinal);
                bool laino = izena == "T_Esklusa_Lainoa";
                TextureImporterType mota = normala ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool srgb = !normala && !maskara;
                TextureImporterAlphaSource alfa = maskara || laino ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                int tamaina = laino ? 128 : 1024;
                TextureWrapMode bilketa = laino ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                bool ondo = ti.textureType == mota && ti.sRGBTexture == srgb && ti.alphaSource == alfa && ti.mipmapEnabled && ti.maxTextureSize == tamaina
                            && ti.anisoLevel == 4 && ti.wrapMode == bilketa && ti.alphaIsTransparency == laino;
                if (ondo)
                {
                    continue;
                }

                a.Add($"Testura-inportazioa: {bidea}");
                if (!aplikatu)
                {
                    continue;
                }

                ti.textureType = mota;
                ti.sRGBTexture = srgb;
                ti.alphaSource = alfa;
                ti.alphaIsTransparency = laino;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = tamaina;
                ti.anisoLevel = 4;
                ti.wrapMode = bilketa;
                ti.SaveAndReimport();
            }
        }

        private static Texture2D T(string izena) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TesturaKarpeta}/{izena}.png");

        private static Material[] Materialak(bool aplikatu, List<string> a)
        {
            Color iluna = new Color(0.55f, 0.57f, 0.6f);
            return new[]
            {
                LitMateriala("M_Esklusa_Panela", T("T_Esklusa_Panela_Albedo"), T("T_Esklusa_Panela_Normala"), T("T_Esklusa_Panela_Maskara"), Color.white, 0f, 1f, Color.black, aplikatu, a),
                LitMateriala("M_Esklusa_Metala", null, null, null, new Color(0.52f, 0.54f, 0.57f), 0.85f, 0.6f, Color.black, aplikatu, a),
                LitMateriala("M_Esklusa_Hazard", T("T_Esklusa_Hazard_Albedo"), T("T_Esklusa_Hazard_Normala"), T("T_Esklusa_Hazard_Maskara"), Color.white, 0f, 1f, Color.black, aplikatu, a),
                LitMateriala("M_Esklusa_Kautxua", null, null, null, new Color(0.035f, 0.037f, 0.04f), 0f, 0.35f, Color.black, aplikatu, a),
                LitMateriala("M_Esklusa_PanelaIluna", T("T_Esklusa_Panela_Albedo"), T("T_Esklusa_Panela_Normala"), T("T_Esklusa_Panela_Maskara"), iluna, 0f, 1f, Color.black, aplikatu, a),
                LitMateriala("M_Esklusa_Adierazlea", null, null, null, new Color(0.12f, 0.12f, 0.12f), 0f, 0.5f, new Color(1f, 0.1f, 0.06f) * 2f, aplikatu, a),
                LitMateriala("M_Esklusa_Argia", null, null, null, Color.white, 0f, 0.2f, new Color(2.2f, 2.4f, 2.6f), aplikatu, a),
                LitMateriala("M_Esklusa_Faroa", null, null, null, new Color(0.5f, 0.3f, 0.06f), 0f, 0.7f, new Color(2.6f, 1.25f, 0.15f), aplikatu, a),
            };
        }

        private static Material LitMateriala(string izena, Texture2D albedo, Texture2D normala, Texture2D maskara, Color oinarria, float metala, float leuntasuna,
            Color emisioa, bool aplikatu, List<string> a)
        {
            string bidea = $"{MaterialKarpeta}/{izena}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            bool emititzen = emisioa.maxColorComponent > 0f;
            bool ondo = m != null && m.shader != null && m.shader.name == "Universal Render Pipeline/Lit"
                        && m.GetTexture("_BaseMap") == albedo && m.GetTexture("_BumpMap") == normala && m.GetTexture("_MetallicGlossMap") == maskara
                        && m.GetColor("_BaseColor") == oinarria && Mathf.Abs(m.GetFloat("_Metallic") - metala) < 1e-3f
                        && Mathf.Abs(m.GetFloat("_Smoothness") - leuntasuna) < 1e-3f && m.IsKeywordEnabled("_EMISSION") == emititzen
                        && (!emititzen || m.GetColor("_EmissionColor") == emisioa);
            if (ondo)
            {
                return m;
            }

            a.Add($"{bidea}: {(m != null ? "eguneratu" : "sortu")}");
            if (!aplikatu)
            {
                return m;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("URP/Lit shader-a ez da aurkitu.");
            bool berria = m == null;
            m ??= new Material(shader);
            m.shader = shader;
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", oinarria);
            m.SetTexture("_BumpMap", normala);
            m.SetFloat("_BumpScale", 1f);
            m.SetTexture("_MetallicGlossMap", maskara);
            m.SetFloat("_Metallic", metala);
            m.SetFloat("_Smoothness", leuntasuna);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            Gakoa(m, "_NORMALMAP", normala != null);
            Gakoa(m, "_METALLICSPECGLOSSMAP", maskara != null);
            Gakoa(m, "_EMISSION", emititzen);
            m.SetColor("_EmissionColor", emisioa);
            m.globalIlluminationFlags = emititzen ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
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

        private static void Gakoa(Material m, string gakoa, bool aktibo)
        {
            if (aktibo)
            {
                m.EnableKeyword(gakoa);
            }
            else
            {
                m.DisableKeyword(gakoa);
            }
        }

        private static Material LainoMateriala(bool aplikatu, List<string> a)
        {
            string bidea = $"{MaterialKarpeta}/M_Esklusa_Lainoa.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            Texture2D t = T("T_Esklusa_Lainoa");
            Color k = new Color(0.82f, 0.86f, 0.9f, 0.24f);
            bool ondo = m != null && m.shader != null && m.shader.name == "Universal Render Pipeline/Particles/Unlit" && m.GetTexture("_BaseMap") == t
                        && m.GetColor("_BaseColor") == k && m.renderQueue == 3000;
            if (ondo)
            {
                return m;
            }

            a.Add($"{bidea}: {(m != null ? "eguneratu" : "sortu")}");
            if (!aplikatu)
            {
                return m;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? throw new InvalidOperationException("URP Particles/Unlit ez da aurkitu.");
            bool berria = m == null;
            m ??= new Material(shader);
            m.shader = shader;
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", k);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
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

        // ---------- Mallak ----------

        /// <summary>Malla-eraikitzailea: kaxa biselatuak eta zilindroak, UV-ak metrotan (kutxa-proiekzioa), material bakoitzeko azpimalla.</summary>
        private sealed class Eraikitzailea
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Vector3> _n = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly SortedDictionary<int, List<int>> _t = new SortedDictionary<int, List<int>>();
            public float UvEskala = 0.5f;
            public bool Ispilua;

            private Vector3 P(Vector3 p) => Ispilua ? new Vector3(-p.x, p.y, p.z) : p;

            private Vector3 N(Vector3 n) => Ispilua ? new Vector3(-n.x, n.y, n.z) : n;

            private int Erpina(Vector3 p, Vector3 n, float uvEskala)
            {
                p = P(p);
                n = N(n);
                Vector3 an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                Vector2 uv = an.x >= an.y && an.x >= an.z ? new Vector2(p.z, p.y) : an.y >= an.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                _v.Add(p);
                _n.Add(n.normalized);
                _uv.Add(uv * uvEskala);
                return _v.Count - 1;
            }

            private List<int> Zerrenda(int mat)
            {
                if (!_t.TryGetValue(mat, out List<int> l))
                {
                    l = new List<int>();
                    _t[mat] = l;
                }

                return l;
            }

            private void Triangelua(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 n, float uvEskala)
            {
                Vector3 pa = P(a), pb = P(b), pc = P(c), pn = N(n);
                bool alderantziz = Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), pn) < 0f;
                int ia = Erpina(a, n, uvEskala), ib = Erpina(b, n, uvEskala), ic = Erpina(c, n, uvEskala);
                List<int> l = Zerrenda(mat);
                if (alderantziz)
                {
                    l.Add(ia);
                    l.Add(ic);
                    l.Add(ib);
                }
                else
                {
                    l.Add(ia);
                    l.Add(ib);
                    l.Add(ic);
                }
            }

            private void Laukia(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float uvEskala)
            {
                Triangelua(mat, a, b, c, n, uvEskala);
                Triangelua(mat, a, c, d, n, uvEskala);
            }

            /// <summary>Kaxa biselatua (bisela = 0: kaxa arrunta). Erdigunea eta biraketa eraikitzailearen sisteman.</summary>
            public void Kaxa(int mat, Vector3 erdia, Vector3 tamaina, float bisela = 0f, Quaternion? biraketa = null, float uvEskala = -1f)
            {
                Quaternion q = biraketa ?? Quaternion.identity;
                float s = uvEskala > 0f ? uvEskala : UvEskala;
                Vector3 h = tamaina * 0.5f;
                float b = Mathf.Clamp(bisela, 0f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
                Vector3 e = h - Vector3.one * b;
                Vector3 W(Vector3 p) => erdia + q * p;
                Vector3 WN(Vector3 n) => q * n;
                // Aurpegiak.
                for (int ardatza = 0; ardatza < 3; ardatza++)
                {
                    foreach (float z in new[] { 1f, -1f })
                    {
                        int u = (ardatza + 1) % 3, v = (ardatza + 2) % 3;
                        Vector3 n = Vector3.zero;
                        n[ardatza] = z;
                        Vector3 Pt(float pu, float pv)
                        {
                            Vector3 p = Vector3.zero;
                            p[ardatza] = z * h[ardatza];
                            p[u] = pu * e[u];
                            p[v] = pv * e[v];
                            return W(p);
                        }

                        Laukia(mat, Pt(-1, -1), Pt(1, -1), Pt(1, 1), Pt(-1, 1), WN(n), s);
                    }
                }

                if (b <= 0f)
                {
                    return;
                }

                // Ertzetako biselak.
                for (int i = 0; i < 3; i++)
                {
                    for (int j = i + 1; j < 3; j++)
                    {
                        int k = 3 - i - j;
                        foreach (float si in new[] { 1f, -1f })
                        {
                            foreach (float sj in new[] { 1f, -1f })
                            {
                                Vector3 Pt(bool aldeI, float pk)
                                {
                                    Vector3 p = Vector3.zero;
                                    p[i] = si * (aldeI ? h[i] : e[i]);
                                    p[j] = sj * (aldeI ? e[j] : h[j]);
                                    p[k] = pk * e[k];
                                    return W(p);
                                }

                                Vector3 n = Vector3.zero;
                                n[i] = si;
                                n[j] = sj;
                                Laukia(mat, Pt(true, -1), Pt(true, 1), Pt(false, 1), Pt(false, -1), WN(n.normalized), s);
                            }
                        }
                    }
                }

                // Izkinak.
                foreach (float sx in new[] { 1f, -1f })
                {
                    foreach (float sy in new[] { 1f, -1f })
                    {
                        foreach (float sz in new[] { 1f, -1f })
                        {
                            Vector3 a = W(new Vector3(sx * h.x, sy * e.y, sz * e.z));
                            Vector3 bb = W(new Vector3(sx * e.x, sy * h.y, sz * e.z));
                            Vector3 c = W(new Vector3(sx * e.x, sy * e.y, sz * h.z));
                            Triangelua(mat, a, bb, c, WN(new Vector3(sx, sy, sz).normalized), s);
                        }
                    }
                }
            }

            /// <summary>Zilindroa a-tik b-ra (alboak normal leunekin eta tapak).</summary>
            public void Zilindroa(int mat, Vector3 a, Vector3 b, float r, int aldeak = 12)
            {
                Vector3 ardatza = (b - a).normalized;
                Vector3 o1 = Vector3.Cross(ardatza, Mathf.Abs(ardatza.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 o2 = Vector3.Cross(ardatza, o1);
                float luzera = Vector3.Distance(a, b);
                List<int> l = Zerrenda(mat);
                for (int i = 0; i < aldeak; i++)
                {
                    float a0 = i * Mathf.PI * 2f / aldeak, a1 = (i + 1) * Mathf.PI * 2f / aldeak;
                    Vector3 n0 = o1 * Mathf.Cos(a0) + o2 * Mathf.Sin(a0);
                    Vector3 n1 = o1 * Mathf.Cos(a1) + o2 * Mathf.Sin(a1);
                    int i0 = SideErpina(a + n0 * r, n0, new Vector2(a0 * r, 0f));
                    int i1 = SideErpina(a + n1 * r, n1, new Vector2(a1 * r, 0f));
                    int i2 = SideErpina(b + n1 * r, n1, new Vector2(a1 * r, luzera));
                    int i3 = SideErpina(b + n0 * r, n0, new Vector2(a0 * r, luzera));
                    bool alderantziz = Vector3.Dot(Vector3.Cross(P(a + n1 * r) - P(a + n0 * r), P(b + n1 * r) - P(a + n0 * r)), N(n0 + n1)) < 0f;
                    if (alderantziz)
                    {
                        l.AddRange(new[] { i0, i2, i1, i0, i3, i2 });
                    }
                    else
                    {
                        l.AddRange(new[] { i0, i1, i2, i0, i2, i3 });
                    }

                    Triangelua(mat, a, a + n1 * r, a + n0 * r, -ardatza, UvEskala);
                    Triangelua(mat, b, b + n0 * r, b + n1 * r, ardatza, UvEskala);
                }
            }

            private int SideErpina(Vector3 p, Vector3 n, Vector2 uv)
            {
                _v.Add(P(p));
                _n.Add(N(n).normalized);
                _uv.Add(uv * UvEskala);
                return _v.Count - 1;
            }

            public (Mesh mesh, int[] materialak) Eraiki(string izena)
            {
                var m = new Mesh { name = izena };
                m.indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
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
                return (m, gakoak);
            }
        }

        private static Dictionary<string, (Mesh mesh, Material[] materialak)> Meshak(Material[] mat, bool aplikatu, List<string> a)
        {
            var emaitza = new Dictionary<string, (Mesh, Material[])>();
            void Gorde(string izena, Eraikitzailea e)
            {
                (Mesh m, int[] indizeak) = e.Eraiki(izena);
                Mesh gordea = MeshGorde(izena, m, aplikatu, a);
                emaitza[izena] = (gordea, indizeak.Select(i => mat[i]).ToArray());
            }

            // --- Gorputza (moduluaren sisteman): zorua, hormak, sabaia, saihetsak, hodiak, toberak, kontsola.
            float l = EsklusaLogika.BarneLuzera * 0.5f;
            var g = new Eraikitzailea();
            g.Kaxa(PanelaIluna, new Vector3(0f, 0.015f, 0f), new Vector3(3.6f, 0.03f, 4.2f), 0f, null, 1f);
            foreach (float z in new[] { -l + 0.12f, l - 0.12f })
            {
                g.Kaxa(Hazard, new Vector3(0f, 0.032f, z), new Vector3(3.4f, 0.006f, 0.2f), 0f, null, 1f);
            }

            foreach (float x in new[] { -1.95f, 1.95f })
            {
                g.Kaxa(Panela, new Vector3(x, 1.6f, 0f), new Vector3(0.3f, 3.2f, 4.2f));
                foreach (float z in new[] { -1.4f, -0.47f, 0.47f, 1.4f })
                {
                    g.Kaxa(Metala, new Vector3(Mathf.Sign(x) * 1.77f, 1.6f, z), new Vector3(0.08f, 3.1f, 0.14f), 0.015f);
                }

                g.Kaxa(Metala, new Vector3(Mathf.Sign(x) * 1.76f, 1.05f, 0f), new Vector3(0.05f, 0.1f, 4.0f), 0.01f);
                foreach (float z in new[] { -1.4f, 0f, 1.4f })
                {
                    g.Kaxa(PanelaIluna, new Vector3(Mathf.Sign(x) * 2.16f, 1.65f, z), new Vector3(0.12f, 3.3f, 0.22f), 0.02f);
                }

                g.Zilindroa(Metala, new Vector3(Mathf.Sign(x) * 2.2f, 2.45f, -l + 0.05f), new Vector3(Mathf.Sign(x) * 2.2f, 2.45f, l - 0.05f), 0.07f, 12);
                g.Zilindroa(Metala, new Vector3(Mathf.Sign(x) * 2.2f, 0.55f, -l + 0.05f), new Vector3(Mathf.Sign(x) * 2.2f, 0.55f, l - 0.05f), 0.05f, 10);
                foreach (float z in new[] { -1.5f, -0.5f, 0.5f, 1.5f })
                {
                    g.Zilindroa(Metala, new Vector3(Mathf.Sign(x) * 1.55f, 3.2f, z), new Vector3(Mathf.Sign(x) * 1.55f, 3.07f, z), 0.04f, 10);
                }
            }

            g.Kaxa(PanelaIluna, new Vector3(0f, 3.35f, 0f), new Vector3(4.2f, 0.3f, 4.2f));
            g.Kaxa(Metala, new Vector3(0f, 3.52f, 0f), new Vector3(4.3f, 0.04f, 4.3f), 0.01f);
            foreach (float x in new[] { -0.9f, 0.9f })
            {
                g.Kaxa(Kautxua, new Vector3(x, 3.17f, 0f), new Vector3(0.34f, 0.06f, 3.6f), 0.01f);
            }

            g.Kaxa(Metala, new Vector3(1.66f, 1.35f, 0f), new Vector3(0.24f, 0.75f, 1.1f), 0.02f);
            g.Kaxa(Kautxua, new Vector3(1.535f, 1.42f, 0f), new Vector3(0.02f, 0.5f, 0.85f));
            Gorde("SM_Esklusa_Gorputza", g);

            // --- Markoa (atearen sisteman: −Z kanpoaldea, +Z ganbera).
            var mk = new Eraikitzailea();
            foreach (float x in new[] { -1.75f, 1.75f })
            {
                mk.Kaxa(Panela, new Vector3(x, 1.775f, 0f), new Vector3(1.1f, 3.55f, 0.45f), 0.03f);
            }

            mk.Kaxa(Panela, new Vector3(0f, 3.125f, 0f), new Vector3(2.4f, 0.85f, 0.45f), 0.02f);
            mk.Kaxa(Metala, new Vector3(0f, 3.57f, 0f), new Vector3(4.6f, 0.04f, 0.5f), 0.01f);
            mk.Kaxa(Hazard, new Vector3(0f, 0.015f, 0f), new Vector3(2.4f, 0.03f, 0.45f), 0f, null, 1f);
            foreach (float f in new[] { -1f, 1f })
            {
                float zf = f * 0.232f;
                foreach (float x in new[] { -1.31f, 1.31f })
                {
                    mk.Kaxa(Hazard, new Vector3(x, 1.375f, zf), new Vector3(0.22f, 2.65f, 0.02f), 0f, null, 1f);
                }

                mk.Kaxa(Hazard, new Vector3(0f, 2.81f, zf), new Vector3(2.84f, 0.22f, 0.02f), 0f, null, 1f);
                // Kanpoaldean (f = −1) pantaila eta kartela handiak; barruan (f = +1) ganberaren sabaiaren azpian (3,2 m) eta hormatik kanpo.
                if (f < 0f)
                {
                    mk.Kaxa(Kautxua, new Vector3(1.78f, 1.62f, f * 0.24f), new Vector3(0.56f, 0.36f, 0.03f), 0.005f);
                    mk.Kaxa(Kautxua, new Vector3(0f, 3.2f, f * 0.236f), new Vector3(2.3f, 0.46f, 0.025f), 0.005f);
                }
                else
                {
                    mk.Kaxa(Kautxua, new Vector3(1.6f, 2.1f, f * 0.24f), new Vector3(0.36f, 0.22f, 0.03f), 0.004f);
                    mk.Kaxa(Kautxua, new Vector3(0f, 2.96f, f * 0.236f), new Vector3(2.3f, 0.3f, 0.025f), 0.004f);
                }
                foreach (float x in new[] { -1.95f, -1.55f, 1.55f, 1.95f })
                {
                    foreach (float y in new[] { 0.35f, 3.3f })
                    {
                        mk.Zilindroa(Metala, new Vector3(x, y, f * 0.225f), new Vector3(x, y, f * 0.245f), 0.035f, 8);
                    }
                }
            }

            mk.Kaxa(Metala, new Vector3(-1.78f, 1.25f, -0.25f), new Vector3(0.4f, 0.55f, 0.05f), 0.01f);
            // Faroaren oina (lintelaren gainean, kanpoaldean).
            mk.Zilindroa(Kautxua, new Vector3(0f, 3.59f, -0.1f), new Vector3(0f, 3.65f, -0.1f), 0.1f, 14);
            Gorde("SM_Esklusa_Markoa", mk);

            // --- Ate-orriak (orriaren erdigunean): eskuinekoa (x 0..1,2) eta ezkerrekoa ispiluan.
            foreach (bool ispilua in new[] { false, true })
            {
                var o = new Eraikitzailea { Ispilua = ispilua };
                o.Kaxa(Panela, Vector3.zero, new Vector3(1.2f, 2.75f, 0.16f), 0.015f);
                o.Kaxa(Kautxua, new Vector3(-0.585f, 0f, 0f), new Vector3(0.03f, 2.7f, 0.17f));
                foreach (float f in new[] { -1f, 1f })
                {
                    o.Kaxa(Hazard, new Vector3(-0.47f, 0f, f * 0.082f), new Vector3(0.2f, 2.6f, 0.006f), 0f, null, 1f);
                    foreach (float y in new[] { -0.85f, 0f, 0.85f })
                    {
                        o.Kaxa(Metala, new Vector3(0.1f, y, f * 0.09f), new Vector3(0.9f, 0.1f, 0.03f), 0.008f);
                    }

                    o.Kaxa(Kautxua, new Vector3(0.25f, 0.55f, f * 0.083f), new Vector3(0.3f, 0.12f, 0.01f));
                }

                Gorde(ispilua ? "SM_Esklusa_OrriaEzkerra" : "SM_Esklusa_OrriaEskuina", o);
            }

            // --- Blokeo-barra eta mihiak.
            var br = new Eraikitzailea();
            br.Kaxa(Metala, Vector3.zero, new Vector3(2.3f, 0.16f, 0.08f), 0.01f);
            foreach (float x in new[] { -1.05f, 1.05f })
            {
                br.Kaxa(Hazard, new Vector3(x, 0f, -0.041f), new Vector3(0.18f, 0.16f, 0.004f), 0f, null, 1f);
            }

            foreach (float x in new[] { -0.6f, 0.6f })
            {
                br.Kaxa(Kautxua, new Vector3(x, 0f, 0f), new Vector3(0.08f, 0.22f, 0.1f), 0.01f);
            }

            Gorde("SM_Esklusa_Barra", br);
            var mh = new Eraikitzailea();
            mh.Zilindroa(Metala, new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0.15f, 0f), 0.04f, 10);
            Gorde("SM_Esklusa_Mihia", mh);

            // --- Adierazleak (MaterialPropertyBlock-ekin margotuak): zutabeetako zerrendak, botoia eta irekiduraren goiko marra.
            var ad = new Eraikitzailea();
            foreach (float f in new[] { -1f, 1f })
            {
                // Kanpoan zutabeen kanpoko ertzean; barruan, ganberatik ikusten den zatian (hormak x ±1,8-tik aurrera estaltzen du).
                foreach (float x in f < 0f ? new[] { -1.98f, 1.98f } : new[] { -1.62f, 1.62f })
                {
                    ad.Kaxa(Adierazlea, new Vector3(x, f < 0f ? 1.6f : 1.15f, f * 0.236f), new Vector3(0.07f, f < 0f ? 1.3f : 1.1f, 0.012f));
                }

                ad.Kaxa(Adierazlea, new Vector3(0f, 2.69f, f * 0.18f), new Vector3(2.2f, 0.02f, 0.04f));
            }

            ad.Kaxa(Adierazlea, new Vector3(-1.78f, 1.32f, -0.279f), new Vector3(0.12f, 0.12f, 0.012f));
            Gorde("SM_Esklusa_Adierazleak", ad);

            var fk = new Eraikitzailea();
            fk.Zilindroa(FaroKupula, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.13f, 0f), 0.075f, 14);
            Gorde("SM_Esklusa_FaroKupula", fk);

            // --- Lepoa (atearen sisteman, kanpoaldera: z −0,225 … −1,425): alboak, sabaia eta hormarako uztaia.
            var lp = new Eraikitzailea();
            foreach (float x in new[] { -1.95f, 1.95f })
            {
                lp.Kaxa(PanelaIluna, new Vector3(x, 1.75f, -0.825f), new Vector3(0.3f, 3.5f, 1.2f), 0.01f);
                lp.Kaxa(Metala, new Vector3(Mathf.Sign(x) * 2.2f, 1.75f, -1.39f), new Vector3(0.16f, 3.5f, 0.06f), 0.01f);
                lp.Zilindroa(Metala, new Vector3(Mathf.Sign(x) * 2.13f, 2.45f, -0.24f), new Vector3(Mathf.Sign(x) * 2.13f, 2.45f, -1.36f), 0.07f, 12);
            }

            lp.Kaxa(PanelaIluna, new Vector3(0f, 3.35f, -0.825f), new Vector3(4.2f, 0.3f, 1.2f), 0.01f);
            lp.Kaxa(Metala, new Vector3(0f, 3.45f, -1.39f), new Vector3(4.6f, 0.2f, 0.06f), 0.01f);
            Gorde("SM_Esklusa_Lepoa", lp);

            // --- Barneko argi-panelak (emisiboak).
            var ap = new Eraikitzailea();
            foreach (float x in new[] { -0.9f, 0.9f })
            {
                ap.Kaxa(ArgiPanela, new Vector3(x, 3.135f, 0f), new Vector3(0.2f, 0.02f, 3.4f));
            }

            Gorde("SM_Esklusa_ArgiPanelak", ap);
            return emaitza;
        }

        private static Mesh MeshGorde(string izena, Mesh mesh, bool aplikatu, List<string> a)
        {
            string bidea = $"{MallaKarpeta}/{izena}.asset";
            var zaharra = AssetDatabase.LoadAssetAtPath<Mesh>(bidea);
            bool berdina = zaharra != null && zaharra.vertexCount == mesh.vertexCount && zaharra.subMeshCount == mesh.subMeshCount
                           && zaharra.vertices.SequenceEqual(mesh.vertices) && zaharra.triangles.SequenceEqual(mesh.triangles)
                           && zaharra.uv.SequenceEqual(mesh.uv);
            if (berdina)
            {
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

        // ---------- Aurrefabrikatua ----------

        private static void AurrefabEraiki(Dictionary<string, (Mesh mesh, Material[] materialak)> meshak, Material[] mat, Material lainoa)
        {
            TMP_FontAsset letra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LetraBidea) ?? throw new FileNotFoundException(LetraBidea);
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject("PF_Esklusa");
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                Esklusa e = erroa.AddComponent<Esklusa>();
                e.BertsioaEzarri(Bertsioa);
                NavMeshObstacle oztopoa = erroa.AddComponent<NavMeshObstacle>();
                oztopoa.shape = NavMeshObstacleShape.Box;
                oztopoa.carving = true;
                oztopoa.carveOnlyStationary = true;
                oztopoa.center = new Vector3(0f, 1.75f, 0f);
                oztopoa.size = new Vector3(4.7f, 3.5f, 6.4f);

                GameObject gorputza = MeshObj("Gorputza", erroa.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_Gorputza"]);
                Kolisioa(gorputza, new Vector3(0f, 0.015f, 0f), new Vector3(3.6f, 0.03f, 4.2f));
                Kolisioa(gorputza, new Vector3(-1.95f, 1.6f, 0f), new Vector3(0.3f, 3.2f, 4.2f));
                Kolisioa(gorputza, new Vector3(1.95f, 1.6f, 0f), new Vector3(0.3f, 3.2f, 4.2f));
                Kolisioa(gorputza, new Vector3(0f, 3.35f, 0f), new Vector3(4.2f, 0.3f, 4.2f));
                Kolisioa(gorputza, new Vector3(1.66f, 1.35f, 0f), new Vector3(0.24f, 0.75f, 1.1f));

                float zAte = EsklusaLogika.BarneLuzera * 0.5f + EsklusaLogika.MarkoSakonera * 0.5f;
                AteaEraiki("Atzekoa", erroa.transform, new Vector3(0f, 0f, -zAte), Quaternion.identity, meshak, letra);
                AteaEraiki("Aurrekoa", erroa.transform, new Vector3(0f, 0f, zAte), Quaternion.Euler(0f, 180f, 0f), meshak, letra);

                var barrua = new GameObject("Barrua");
                barrua.transform.SetParent(erroa.transform, false);
                MeshObj("Panela_Argiak", barrua.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_ArgiPanelak"]);
                Argia("Argia_1", barrua.transform, new Vector3(0f, 2.85f, -0.9f), LightType.Point, 4.6f, 1.8f, new Color(0.82f, 0.92f, 1f), LightShadows.Soft);
                Argia("Argia_2", barrua.transform, new Vector3(0f, 2.85f, 0.9f), LightType.Point, 4.6f, 1.4f, new Color(0.82f, 0.92f, 1f), LightShadows.None);
                var kontsola = new GameObject("Kontsola");
                kontsola.transform.SetParent(barrua.transform, false);
                Testua("Pantaila", kontsola.transform, letra, new Vector3(1.52f, 1.42f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.78f, 0.44f), 1.1f,
                    new Color(0.6f, 0.92f, 1f), TextAlignmentOptions.Center, "ESKLUSA");
                Lainoa(barrua.transform, lainoa);
                Soinua(barrua, 1f, 14f);

                PrefabUtility.SaveAsPrefabAsset(erroa, AurrefabBidea, out bool ondo);
                if (!ondo)
                {
                    throw new IOException($"Ezin izan da gorde {AurrefabBidea}");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }
        }

        private static void AteaEraiki(string izena, Transform gurasoa, Vector3 pos, Quaternion bira, Dictionary<string, (Mesh mesh, Material[] materialak)> meshak, TMP_FontAsset letra)
        {
            var a = new GameObject(izena);
            a.transform.SetParent(gurasoa, false);
            a.transform.SetLocalPositionAndRotation(pos, bira);
            GameObject markoa = MeshObj("Markoa", a.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_Markoa"]);
            Kolisioa(markoa, new Vector3(-1.75f, 1.775f, 0f), new Vector3(1.1f, 3.55f, 0.45f));
            Kolisioa(markoa, new Vector3(1.75f, 1.775f, 0f), new Vector3(1.1f, 3.55f, 0.45f));
            Kolisioa(markoa, new Vector3(0f, 3.125f, 0f), new Vector3(2.4f, 0.85f, 0.45f));
            foreach ((string orria, string mesh, float x) in new[] { ("Orria_Eskuina", "SM_Esklusa_OrriaEskuina", 0.6f), ("Orria_Ezkerra", "SM_Esklusa_OrriaEzkerra", -0.6f) })
            {
                GameObject o = MeshObj(orria, a.transform, new Vector3(x, 1.395f, 0f), Quaternion.identity, meshak[mesh]);
                Kolisioa(o, Vector3.zero, new Vector3(1.2f, 2.75f, 0.16f));
                var rb = o.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.None;
            }

            MeshObj("Barra", a.transform, new Vector3(0f, 1.35f, -0.13f), Quaternion.identity, meshak["SM_Esklusa_Barra"]);
            MeshObj("Mihia_Eskuina", a.transform, new Vector3(0.3f, 2.72f, 0f), Quaternion.identity, meshak["SM_Esklusa_Mihia"]);
            MeshObj("Mihia_Ezkerra", a.transform, new Vector3(-0.3f, 2.72f, 0f), Quaternion.identity, meshak["SM_Esklusa_Mihia"]);
            MeshObj("Adierazlea", a.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_Adierazleak"]);
            Argia("Argia", a.transform, new Vector3(0f, 2.95f, -0.75f), LightType.Point, 3.6f, 1.3f, new Color(1f, 0.1f, 0.06f), LightShadows.None);
            var faroa = new GameObject("Faroa");
            faroa.transform.SetParent(a.transform, false);
            faroa.transform.localPosition = new Vector3(0f, 3.65f, -0.1f);
            MeshObj("Kupula", faroa.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_FaroKupula"]);
            Light faroArgia = Argia("Argia", faroa.transform, new Vector3(0f, 0.07f, 0f), LightType.Spot, 8f, 4f, new Color(1f, 0.55f, 0.1f), LightShadows.None);
            faroArgia.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            faroArgia.spotAngle = 48f;
            faroArgia.innerSpotAngle = 20f;
            faroArgia.enabled = false;
            // Kartelak (lintelean) eta egoera-pantailak (eskuineko zutabean), bi aldeetan. Kanpoaldea −Z: TMP-a identitatearekin irakurtzen da.
            Testua("Kartela_Kanpoa", a.transform, letra, new Vector3(0f, 3.2f, -0.252f), Quaternion.identity, new Vector2(2.15f, 0.4f), 2.6f,
                new Color(0.55f, 0.92f, 1f), TextAlignmentOptions.Center, "SEKTOREA");
            Testua("Kartela_Barrua", a.transform, letra, new Vector3(0f, 2.96f, 0.252f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2.15f, 0.24f), 2f,
                new Color(0.55f, 0.92f, 1f), TextAlignmentOptions.Center, "SEKTOREA").textWrappingMode = TextWrappingModes.NoWrap;
            Testua("Pantaila_Kanpoa", a.transform, letra, new Vector3(1.78f, 1.62f, -0.259f), Quaternion.identity, new Vector2(0.5f, 0.28f), 1.2f,
                Color.white, TextAlignmentOptions.Center, "EGOERA");
            Testua("Pantaila_Barrua", a.transform, letra, new Vector3(1.6f, 2.1f, 0.259f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.32f, 0.17f), 0.9f,
                Color.white, TextAlignmentOptions.Center, "EGOERA");
            GameObject lepoa = MeshObj("Lepoa", a.transform, Vector3.zero, Quaternion.identity, meshak["SM_Esklusa_Lepoa"]);
            Kolisioa(lepoa, new Vector3(-1.95f, 1.75f, -0.825f), new Vector3(0.3f, 3.5f, 1.2f));
            Kolisioa(lepoa, new Vector3(1.95f, 1.75f, -0.825f), new Vector3(0.3f, 3.5f, 1.2f));
            Kolisioa(lepoa, new Vector3(0f, 3.35f, -0.825f), new Vector3(4.2f, 0.3f, 1.2f));
            Soinua(a, 2f, 26f);
        }

        private static GameObject MeshObj(string izena, Transform gurasoa, Vector3 pos, Quaternion bira, (Mesh mesh, Material[] materialak) m)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.SetLocalPositionAndRotation(pos, bira);
            o.AddComponent<MeshFilter>().sharedMesh = m.mesh;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterials = m.materialak;
            r.shadowCastingMode = ShadowCastingMode.On;
            // Argi-sondak (lehenetsiak): misioetako argi horneatuak sonden bidez iristen zaizkio kanpoaldeari; barrua ganberako argiek argitzen dute.
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            return o;
        }

        private static void Kolisioa(GameObject o, Vector3 erdia, Vector3 tamaina)
        {
            var c = o.AddComponent<BoxCollider>();
            c.center = erdia;
            c.size = tamaina;
        }

        private static Light Argia(string izena, Transform gurasoa, Vector3 pos, LightType mota, float tartea, float intentsitatea, Color kolorea, LightShadows itzalak)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = pos;
            var l = o.AddComponent<Light>();
            l.type = mota;
            l.range = tartea;
            l.intensity = intentsitatea;
            l.color = kolorea;
            l.shadows = itzalak;
            l.shadowNearPlane = 0.15f;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.renderMode = LightRenderMode.Auto;
            return l;
        }

        private static TextMeshPro Testua(string izena, Transform gurasoa, TMP_FontAsset letra, Vector3 pos, Quaternion bira, Vector2 tamaina, float max,
            Color kolorea, TextAlignmentOptions lerrokatzea, string testua)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, false);
            var t = o.AddComponent<TextMeshPro>();
            t.font = letra;
            t.text = testua;
            t.color = kolorea;
            t.alignment = lerrokatzea;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.2f;
            t.fontSizeMax = max;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.richText = true;
            var rt = (RectTransform)o.transform;
            rt.sizeDelta = tamaina;
            rt.SetLocalPositionAndRotation(pos, bira);
            return t;
        }

        private static void Lainoa(Transform gurasoa, Material materiala)
        {
            var o = new GameObject("Lainoa");
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = new Vector3(0f, 3.0f, 0f);
            var ps = o.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            main.startColor = new Color(0.85f, 0.88f, 0.92f, 0.5f);
            main.gravityModifier = 0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 140;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 46f;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(3.1f, 0.1f, 3.8f);
            sh.rotation = new Vector3(90f, 0f, 0f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = materiala;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void Soinua(GameObject o, float min, float max)
        {
            var s = o.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = min;
            s.maxDistance = max;
            s.dopplerLevel = 0f;
            s.volume = 1f;
        }
    }
}
