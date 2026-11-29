using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Npc;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SlotMota = Eclipse.Npc.RocketboxLogika.SlotMota;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12.12: infekzio aurreratuko aldaerak (Testurak_&lt;aldaera&gt;/deformazioa.json duten aldaerak, adib. "Aurreratua"):
    /// - Malla deformatua (&lt;avatarra&gt;_&lt;aldaera&gt;_Malla_ECL_A12_12.asset): oinarrizko malla sortuaren kopia, slot opakuetako erpinak normalaren
    ///   norabidean mugituta (<see cref="RocketboxLogika.Desplazamendua"/>: hazkinak eta argaltzeak, lotura-posean); normalak berriz kalkulatuta
    ///   deformatutako eremuan bakarrik (josturak soldatuta, jatorrizko normalak gainerakoan).
    /// - Inplanteak eta pieza organikoak (Datuak/Pertsonaiak/Infektatuak/Piezak/SM_*.fbx, Blender-en sortuak, propioak): hezur humanoideen ume
    ///   gisa, transformazio lokala lotura-posetik kalkulatuta (azaleko puntua eta normala mallaren espazioan → hezurraren espazioan), beraz
    ///   edozein animaziotan azalari itsatsita.
    /// - Materialak (Infektatuak/Materialak/M_Inp_*): metala, argi ziana (emisioa), hezurra, haragia (testura propioa) eta kablea.
    /// Aldaeraren normal- eta metal-mapak (Testurak_&lt;aldaera&gt;/&lt;slota&gt;_normal|metallic.png) oinarrikoen ordez erabiltzen dira, badaude.
    /// </summary>
    public static partial class RocketboxTresna
    {
        internal const string AldaeraMallaBertsioa = "ECL_A12_12";
        internal const string InfektatuKarpeta = "Assets/_Eclipse/Datuak/Pertsonaiak/Infektatuak";
        internal const string PiezaKarpeta = InfektatuKarpeta + "/Piezak";
        internal const string InpMatKarpeta = InfektatuKarpeta + "/Materialak";
        internal const string InplanteAurrizkia = "Aurreratua_";

        [Serializable]
        internal sealed class Deformazioa
        {
            public string avatarra;
            public int bertsioa;
            public Hazkina[] hazkinak;
            public Inplantea[] inplanteak;
        }

        [Serializable]
        internal sealed class Hazkina
        {
            public float[] p;
            public float r;
            public float h;
        }

        [Serializable]
        internal sealed class Inplantea
        {
            public string pieza;
            public string hezurra;
            public float[] p;
            public float[] n;
            public float[] gora;
            public float eskala = 1f;
        }

        private static Vector3 V(float[] a) => a != null && a.Length == 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        internal static Deformazioa DeformazioaKargatu(string karpeta, string aldaera)
        {
            string f = $"{karpeta}/Testurak_{aldaera}/deformazioa.json";
            if (!File.Exists(f))
            {
                return null;
            }

            Deformazioa d = JsonUtility.FromJson<Deformazioa>(File.ReadAllText(f));
            if (d == null || d.hazkinak == null || d.inplanteak == null)
            {
                throw new InvalidOperationException($"{f}: JSON baliogabea");
            }

            return d;
        }

        /// <summary>Piezen FBX-ak (materialik eta animaziorik gabe) eta inplanteen materialak; idenpotentea.</summary>
        private static Dictionary<string, Material> InplanteMaterialak(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            foreach (string fbx in Directory.Exists(PiezaKarpeta) ? Directory.GetFiles(PiezaKarpeta, "SM_*.fbx") : new string[0])
            {
                string bidea = fbx.Replace('\\', '/');
                var mi = (ModelImporter)AssetImporter.GetAtPath(bidea);
                if (mi == null)
                {
                    continue;
                }

                bool zuzena = mi.materialImportMode == ModelImporterMaterialImportMode.None && mi.animationType == ModelImporterAnimationType.None
                              && !mi.importAnimation && !mi.importCameras && !mi.importLights && !mi.isReadable && Mathf.Approximately(mi.globalScale, 1f);
                if (zuzena)
                {
                    continue;
                }

                aldaketak.Add($"Pieza: {bidea} → materialik, animaziorik eta irakurketarik gabe");
                if (aplikatu)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.animationType = ModelImporterAnimationType.None;
                    mi.importAnimation = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.isReadable = false;
                    mi.globalScale = 1f;
                    mi.SaveAndReimport();
                }
            }

            foreach (string t in new[] { "T_Inp_Haragia_color.png", "T_Inp_Haragia_normal.png" })
            {
                string bidea = $"{InfektatuKarpeta}/Testurak/{t}";
                var ti = AssetImporter.GetAtPath(bidea) as TextureImporter;
                bool normala = t.Contains("_normal");
                if (ti == null || ti.textureType == (normala ? TextureImporterType.NormalMap : TextureImporterType.Default) && ti.maxTextureSize == 1024)
                {
                    continue;
                }

                aldaketak.Add($"Testura: {bidea} → {(normala ? "NormalMap" : "Default")}, max 1024");
                if (aplikatu)
                {
                    ti.textureType = normala ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.maxTextureSize = 1024;
                    ti.SaveAndReimport();
                }
            }

            if (aplikatu && !AssetDatabase.IsValidFolder(InpMatKarpeta))
            {
                AssetDatabase.CreateFolder(InfektatuKarpeta, "Materialak");
            }

            var emaitza = new Dictionary<string, Material>();
            foreach (string mota in new[] { "Metala", "Argia", "Hezurra", "Haragia", "Kablea" })
            {
                emaitza[mota] = InpMateriala(mota, aplikatu, aldaketak);
            }

            egiaztapenak.Add($"Inplanteen materialak: {string.Join(", ", emaitza.Where(kv => kv.Value != null).Select(kv => kv.Value.name))}");
            return emaitza;
        }

        private static Material InpMateriala(string mota, bool aplikatu, List<string> aldaketak)
        {
            string bidea = $"{InpMatKarpeta}/M_Inp_{mota}.mat";
            Texture2D kolorea = mota == "Haragia" ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{InfektatuKarpeta}/Testurak/T_Inp_Haragia_color.png") : null;
            Texture2D normala = mota == "Haragia" ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{InfektatuKarpeta}/Testurak/T_Inp_Haragia_normal.png") : null;
            (Color oina, float metala, float leuna, Color emisioa) = mota switch
            {
                "Metala" => (new Color(0.075f, 0.08f, 0.085f), 0.85f, 0.55f, Color.black),
                // Esperimentuaren argia (nagusiaren inplanteen zian bera, ahulagoa): etsaiak ilunpean bereizteko ere bai.
                "Argia" => (new Color(0.03f, 0.16f, 0.19f), 0f, 0.6f, new Color(0.22f, 0.95f, 1.15f) * 1.5f),
                "Hezurra" => (new Color(0.56f, 0.5f, 0.4f), 0f, 0.32f, Color.black),
                "Haragia" => (Color.white, 0f, 0.6f, Color.black),
                _ => (new Color(0.025f, 0.025f, 0.03f), 0.2f, 0.42f, Color.black),
            };
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            bool emisiokoa = emisioa.maxColorComponent > 0f;
            bool zuzena = m != null && m.shader == lit && m.GetColor("_BaseColor") == oina && Mathf.Approximately(m.GetFloat("_Metallic"), metala)
                          && Mathf.Approximately(m.GetFloat("_Smoothness"), leuna) && m.GetTexture("_BaseMap") == kolorea && m.GetTexture("_BumpMap") == normala
                          && m.IsKeywordEnabled("_EMISSION") == emisiokoa && (!emisiokoa || m.GetColor("_EmissionColor") == emisioa);
            if (zuzena)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea}");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = $"M_Inp_{mota}" };
            m.shader = lit;
            m.SetFloat("_WorkflowMode", 1f);
            m.SetFloat("_Surface", 0f);
            m.SetColor("_BaseColor", oina);
            m.SetTexture("_BaseMap", kolorea);
            m.SetTexture("_BumpMap", normala);
            m.SetFloat("_Metallic", metala);
            m.SetFloat("_Smoothness", leuna);
            if (emisiokoa)
            {
                m.SetColor("_EmissionColor", emisioa);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            UnityEditor.BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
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

        /// <summary>Deformatutako posizioak, normalak eta tangenteak (oinarrizko mallatik; slot opakuak bakarrik).</summary>
        internal static (Vector3[] Pos, Vector3[] Nor, Vector4[] Tan, int Mugituak, float Max) Deformatu(Mesh j, string[] slotOrdena, Deformazioa d)
        {
            Vector3[] pos = j.vertices;
            Vector3[] nor = j.normals;
            Vector4[] tan = j.tangents;
            int n = pos.Length;
            var hazkinak = d.hazkinak.Select(h => (V(h.p), h.r, h.h)).ToList();
            var opakua = new bool[n];
            var trisOpakuak = new List<int>();
            for (int s = 0; s < j.subMeshCount && s < slotOrdena.Length; s++)
            {
                if (RocketboxLogika.Mota(slotOrdena[s]) != SlotMota.Opakua)
                {
                    continue;
                }

                int[] t = j.GetTriangles(s);
                trisOpakuak.AddRange(t);
                foreach (int v in t)
                {
                    opakua[v] = true;
                }
            }

            var desp = new float[n];
            var berriak = (Vector3[])pos.Clone();
            int mugituak = 0;
            float max = 0f;
            for (int i = 0; i < n; i++)
            {
                if (!opakua[i])
                {
                    continue;
                }

                desp[i] = RocketboxLogika.Desplazamendua(pos[i], hazkinak);
                if (Mathf.Abs(desp[i]) > 1e-5f)
                {
                    berriak[i] = pos[i] + nor[i] * desp[i];
                    mugituak++;
                    max = Mathf.Max(max, Mathf.Abs(desp[i]));
                }
            }

            // Normal berriak (azaleraren arabera haztatuta) eta josturak soldatuta (posizio bera eta jatorrizko normal antzekoa).
            var kalk = new Vector3[n];
            for (int k = 0; k < trisOpakuak.Count; k += 3)
            {
                int a = trisOpakuak[k], b = trisOpakuak[k + 1], c = trisOpakuak[k + 2];
                Vector3 fn = Vector3.Cross(berriak[b] - berriak[a], berriak[c] - berriak[a]);
                kalk[a] += fn;
                kalk[b] += fn;
                kalk[c] += fn;
            }

            var taldeak = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                if (!opakua[i])
                {
                    continue;
                }

                var g = new Vector3Int(Mathf.RoundToInt(pos[i].x * 1e4f), Mathf.RoundToInt(pos[i].y * 1e4f), Mathf.RoundToInt(pos[i].z * 1e4f));
                if (!taldeak.TryGetValue(g, out List<int> l))
                {
                    taldeak[g] = l = new List<int>();
                }

                l.Add(i);
            }

            var soldatuak = (Vector3[])kalk.Clone();
            foreach (List<int> l in taldeak.Values.Where(l => l.Count > 1))
            {
                foreach (int i in l)
                {
                    Vector3 s = Vector3.zero;
                    foreach (int k in l)
                    {
                        if (Vector3.Dot(nor[i], nor[k]) > 0.7f)
                        {
                            s += kalk[k];
                        }
                    }

                    soldatuak[i] = s;
                }
            }

            // Pisua: erpina edo bere taldea mugitu bada (eremuaren ertzean normal-aldaketa leuna).
            var norBerriak = (Vector3[])nor.Clone();
            var tanBerriak = tan != null && tan.Length == n ? (Vector4[])tan.Clone() : null;
            for (int i = 0; i < n; i++)
            {
                if (!opakua[i] || soldatuak[i].sqrMagnitude < 1e-14f)
                {
                    continue;
                }

                float w = Mathf.Clamp01(Mathf.Abs(desp[i]) / 0.002f);
                if (w <= 0f)
                {
                    continue;
                }

                Vector3 nb = Vector3.Slerp(nor[i], soldatuak[i].normalized, w).normalized;
                if (tanBerriak != null)
                {
                    Vector3 tb = Quaternion.FromToRotation(nor[i], nb) * new Vector3(tan[i].x, tan[i].y, tan[i].z);
                    tanBerriak[i] = new Vector4(tb.x, tb.y, tb.z, tan[i].w);
                }

                norBerriak[i] = nb;
            }

            return (berriak, norBerriak, tanBerriak, mugituak, max);
        }

        private static Mesh AldaeraMalla(string karpeta, string izena, string aldaera, Mesh oinarria, string[] slotOrdena, Deformazioa d, bool aplikatu,
            List<string> aldaketak)
        {
            string mallaIzena = $"{izena}_{aldaera}_Malla_{AldaeraMallaBertsioa}";
            string bidea = $"{karpeta}/{mallaIzena}.asset";
            Mesh dagoena = AssetDatabase.LoadAssetAtPath<Mesh>(bidea);
            if (oinarria == null)
            {
                aldaketak.Add($"Malla deformatua: {bidea} (oinarrizko malla sortu ondoren)");
                return dagoena;
            }

            (Vector3[] pos, Vector3[] nor, Vector4[] tan, int mugituak, float max) = Deformatu(oinarria, slotOrdena, d);
            bool zuzena = dagoena != null && dagoena.name == mallaIzena && dagoena.vertexCount == pos.Length && dagoena.subMeshCount == oinarria.subMeshCount;
            if (zuzena)
            {
                Vector3[] e = dagoena.vertices;
                for (int i = 0; i < e.Length && zuzena; i++)
                {
                    zuzena = (e[i] - pos[i]).sqrMagnitude < 1e-12f;
                }
            }

            if (zuzena)
            {
                return dagoena;
            }

            aldaketak.Add($"Malla deformatua {(dagoena == null ? "berria" : "eguneratua")}: {bidea} ({mugituak} erpin mugituta, gehienez {max * 100f:0.0} cm)");
            if (!aplikatu)
            {
                return dagoena;
            }

            Mesh m = dagoena != null ? dagoena : new Mesh();
            m.Clear();
            m.name = mallaIzena;
            var triangeluak = Enumerable.Range(0, oinarria.subMeshCount).Select(s => oinarria.GetTriangles(s)).ToList();
            Bete(m, oinarria, new List<int>(), triangeluak, new HashSet<int>());
            m.vertices = pos;
            m.normals = nor;
            if (tan != null)
            {
                m.tangents = tan;
            }

            m.RecalculateBounds();
            if (dagoena == null)
            {
                AssetDatabase.CreateAsset(m, bidea);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }

            return m;
        }

        /// <summary>Inplante baten transformazio lokala bere hezurrarekiko (lotura-posetik): kokapena, biraketa (+Z normala, +Y gora) eta eskala.</summary>
        private static bool InplanteLokala(Inplantea inp, Animator an, SkinnedMeshRenderer r, Mesh malla, out Transform hezurra, out Vector3 lp,
            out Quaternion lq, out Vector3 ls)
        {
            hezurra = null;
            lp = Vector3.zero;
            lq = Quaternion.identity;
            ls = Vector3.one;
            if (!Enum.TryParse(inp.hezurra, out HumanBodyBones h) || an == null)
            {
                return false;
            }

            hezurra = an.GetBoneTransform(h);
            int bi = hezurra != null ? Array.IndexOf(r.bones, hezurra) : -1;
            if (bi < 0 || bi >= malla.bindposes.Length)
            {
                return false;
            }

            Matrix4x4 bp = malla.bindposes[bi];
            lp = bp.MultiplyPoint3x4(V(inp.p));
            Vector3 ln = bp.MultiplyVector(V(inp.n)).normalized;
            Vector3 lg = Vector3.ProjectOnPlane(bp.MultiplyVector(V(inp.gora)), ln);
            if (lg.sqrMagnitude < 1e-8f)
            {
                lg = Vector3.ProjectOnPlane(Mathf.Abs(ln.y) < 0.9f ? Vector3.up : Vector3.right, ln);
            }

            lq = Quaternion.LookRotation(ln, lg.normalized);
            ls = Vector3.one * (inp.eskala * bp.MultiplyVector(Vector3.right).magnitude);
            return true;
        }

        private static Mesh[] PiezaMallak(string pieza) =>
            AssetDatabase.LoadAllAssetsAtPath($"{PiezaKarpeta}/{pieza}.fbx").OfType<Mesh>().Where(m => m.name.StartsWith(pieza + "__", StringComparison.Ordinal))
                .OrderBy(m => m.name, StringComparer.Ordinal).ToArray();

        private static string PiezaMota(Mesh m) => m.name.Substring(m.name.IndexOf("__", StringComparison.Ordinal) + 2);

        /// <summary>Inplanteak aurrefabrikatuaren instantzian (hezurren umeak). Itzultzen du jarritako piezen kopurua.</summary>
        private static int InplanteakJarri(GameObject instantzia, SkinnedMeshRenderer r, Mesh malla, Deformazioa d, Dictionary<string, Material> mats)
        {
            Animator an = instantzia.GetComponent<Animator>();
            int jarriak = 0;
            for (int k = 0; k < d.inplanteak.Length; k++)
            {
                Inplantea inp = d.inplanteak[k];
                if (!InplanteLokala(inp, an, r, malla, out Transform hezurra, out Vector3 lp, out Quaternion lq, out Vector3 ls))
                {
                    throw new InvalidOperationException($"{instantzia.name}: inplantea {inp.pieza} ({inp.hezurra}) ezin da kokatu");
                }

                Mesh[] mallak = PiezaMallak(inp.pieza);
                if (mallak.Length == 0)
                {
                    throw new InvalidOperationException($"Ez dago piezarik: {PiezaKarpeta}/{inp.pieza}.fbx");
                }

                var o = new GameObject($"{InplanteAurrizkia}{k:00}_{inp.pieza}");
                o.transform.SetParent(hezurra, false);
                o.transform.localPosition = lp;
                o.transform.localRotation = lq;
                o.transform.localScale = ls;
                foreach (Mesh pm in mallak)
                {
                    string mota = PiezaMota(pm);
                    var c = new GameObject(pm.name);
                    c.transform.SetParent(o.transform, false);
                    c.AddComponent<MeshFilter>().sharedMesh = pm;
                    var mr = c.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mats.TryGetValue(mota, out Material mat) ? mat : null;
                    mr.shadowCastingMode = mota == "Argia" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                    mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                }

                jarriak++;
            }

            return jarriak;
        }

        /// <summary>Aurrefabrikatu batek inplante zuzenak dituen (izena, hezurra, transformazioa, mallak eta materialak).</summary>
        private static bool InplanteakZuzenak(GameObject aurrefab, Mesh malla, Deformazioa d, Dictionary<string, Material> mats)
        {
            GameObject inst = UnityEngine.Object.Instantiate(aurrefab);
            try
            {
                Animator an = inst.GetComponent<Animator>();
                SkinnedMeshRenderer r = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.gameObject.activeSelf && x.sharedMesh == malla);
                if (an == null || r == null)
                {
                    return false;
                }

                var aurkituak = inst.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(InplanteAurrizkia, StringComparison.Ordinal)).ToList();
                if (aurkituak.Count != d.inplanteak.Length)
                {
                    return false;
                }

                for (int k = 0; k < d.inplanteak.Length; k++)
                {
                    Inplantea inp = d.inplanteak[k];
                    Transform o = aurkituak.FirstOrDefault(t => t.name == $"{InplanteAurrizkia}{k:00}_{inp.pieza}");
                    if (o == null || !InplanteLokala(inp, an, r, malla, out Transform hezurra, out Vector3 lp, out Quaternion lq, out Vector3 ls)
                        || o.parent != hezurra || (o.localPosition - lp).sqrMagnitude > 1e-10f || Quaternion.Angle(o.localRotation, lq) > 0.01f
                        || (o.localScale - ls).sqrMagnitude > 1e-10f)
                    {
                        return false;
                    }

                    Mesh[] mallak = PiezaMallak(inp.pieza);
                    var umeak = o.GetComponentsInChildren<MeshFilter>(true);
                    if (umeak.Length != mallak.Length || !mallak.All(pm => umeak.Any(u => u.sharedMesh == pm
                            && u.GetComponent<MeshRenderer>().sharedMaterial == (mats.TryGetValue(PiezaMota(pm), out Material m) ? m : null))))
                    {
                        return false;
                    }
                }

                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }
    }
}
