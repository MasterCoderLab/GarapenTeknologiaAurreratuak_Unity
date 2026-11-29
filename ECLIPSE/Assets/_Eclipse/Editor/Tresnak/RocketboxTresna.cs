using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Npc;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using SlotMota = Eclipse.Npc.RocketboxLogika.SlotMota;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12.2: Microsoft Rocketbox avatarrak (MIT) pertsonaia gisa: FBX Humanoid gisa (Bip01, esportaziotik avatarra, animaziorik gabe,
    /// materialik inportatu gabe), URP/Lit materialak bihurtutako testuretatik eta Resources/Pertsonaiak/PF_RB_&lt;avatarra&gt; aurrefabrikatua
    /// (NpcItxura-k erabiltzen du). Esparrua: Datuak/Pertsonaiak/Rocketbox/&lt;avatarra&gt;/ (FBX + Testurak/, a12_11_rb_testurak.py-k prestatuak).
    /// A12.11 (Ion-en berrikuspena: ile metalikoak, zati beltzak, betileak, bisera, aurpegi-itzalak): material bera ez zaie slot guztiei aplikatzen
    /// (<see cref="RocketboxLogika.Mota"/>):
    /// - Azala/arropa: opakua, leuntasuna mapa espekularretik.
    /// - Ilea eta betileak: bi pasaldi azken submesh-ean: alfa-mozketa (0,5, sakonera idazten du, itzalak) eta alfa-nahasketa (ertz leunak,
    ///   itzalik gabe); leuntasun txikia eta inguruneko islarik gabe (ertz-angeluetan Fresnel-ak zerua islatzen zuen: ile "metalikoa").
    /// - Betaurrekoak eta bisera: gardenak, isla espekularra mantenduta.
    /// - Malla sortua (&lt;avatarra&gt;_Malla_ECL_A12_11.asset): betaurrekoak eta bisera bi aldekoak (URP Lit-ek ez ditu atzeko aurpegien
    ///   normalak biratzen); ile-txartelen normalak kanporantz (Rocketbox-en biraketa askotan barrurantz: marra beltzak) eta bi aldeak marraztuta.
    /// - Normal-mapak DirectX konbentzioan (m154_head_normal: berdea alderantziz jatorrizkoan) → TextureImporter.flipGreenChannel.
    /// - Ilearen testurak: estaldura mipmap-etan mantenduta (alphaTestReferenceValue = mozketa).
    /// - Lanpostuaren arabera ezkutatutako slotak (RocketboxLogika.Ezkutatua: irakaslearen esteteskopioa) ez dira mallan sartzen.
    /// A12.12: deformazioa.json duten aldaerak (infekzio aurreratua): malla deformatua, inplanteak eta aldaeraren normal/metal-mapak
    /// (RocketboxTresna.Aurreratua.cs).
    /// Aurrebista lehenetsia; idenpotentea; informea docs/qa/tresnak-en; marka ECL_ROCKETBOX_OK / _ERROR.
    /// </summary>
    public static partial class RocketboxTresna
    {
        private const string Tresna = "RocketboxTresna";
        private const string Marka = "ECL_ROCKETBOX";
        internal const string Karpeta = "Assets/_Eclipse/Datuak/Pertsonaiak/Rocketbox";
        internal const string ResKarpeta = "Assets/Resources/Pertsonaiak";

        /// <summary>Malla sortuaren bertsioa (mallaren izenean): logika aldatzen bada, bertsioa igo eta mallak berriz sortzen dira.</summary>
        internal const string MallaBertsioa = "ECL_A12_11";

        /// <summary>Ilearen alfa-mozketa (lehen pasaldia) eta mipmap-en estaldura-erreferentzia.</summary>
        internal const float IleMozketa = 0.5f;

        internal const float IleLeuntasuna = 0.2f;
        internal const string LeunaAtzizkia = "_Leuna";

        /// <summary>
        /// Pertsonaia nagusiak (izendunak, elkarrizketetan gertutik ikusten direnak): aurpegia 2048. Gainerakoak (bigarren mailakoak): kolorea
        /// 1024, normala eta metalikoa 512. Testura-tamaina garrantzi bisualaren arabera (Ion, A12).
        /// </summary>
        internal static readonly string[] Nagusiak = { "Medical_Female_02", "Medical_Female_01", "Medical_Male_01", "Medical_Male_03", "Construction_Female_01" };

        private static readonly Dictionary<string, bool> DirectXCache = new Dictionary<string, bool>();

        internal static int TamainaMax(string avatarra, string testura)
        {
            bool nagusia = Array.IndexOf(Nagusiak, avatarra) >= 0;
            bool kolorea = testura.EndsWith("_color.jpg", StringComparison.Ordinal) || testura.EndsWith("_opacity_color.png", StringComparison.Ordinal);
            bool aurpegia = testura.Contains("_head_");
            if (nagusia)
            {
                return kolorea && aurpegia ? 2048 : 1024;
            }

            return kolorea ? 1024 : 512;
        }

        [MenuItem("ECLIPSE/Pertsonaiak/Rocketbox: aurrebista")]
        private static void MenuAurrebista() => Editorean(false);

        [MenuItem("ECLIPSE/Pertsonaiak/Rocketbox: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Rocketbox avatarrak inportatu (Humanoid), mallak, materialak eta aurrefabrikatuak sortu?", "Aplikatu", "Utzi"))
            {
                Editorean(true);
            }
        }

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Pertsonaiak (A12.2, A12.11, A12.12)");
            DirectXCache.Clear();
            try
            {
                if (!AssetDatabase.IsValidFolder(Karpeta))
                {
                    throw new InvalidOperationException($"Ez dago {Karpeta}");
                }

                if (aplikatu && !AssetDatabase.IsValidFolder(ResKarpeta))
                {
                    AssetDatabase.CreateFolder("Assets/Resources", "Pertsonaiak");
                    aldaketak.Add($"Karpeta berria: {ResKarpeta}");
                }

                // A12.12: infektatu aurreratuen piezak eta materialak (avatarren aurretik: aurrefabrikatuek erabiltzen dituzte).
                Dictionary<string, Material> inpMat = InplanteMaterialak(aplikatu, aldaketak, egiaztapenak);
                foreach (string karpeta in AssetDatabase.GetSubFolders(Karpeta))
                {
                    Avatarra(karpeta, aplikatu, aldaketak, egiaztapenak, inpMat);
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak.Concat(egiaztapenak));
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }

        private static void Avatarra(string karpeta, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak, Dictionary<string, Material> inpMat)
        {
            string izena = Path.GetFileName(karpeta);
            string fbx = $"{karpeta}/{izena}.fbx";
            if (!File.Exists(fbx))
            {
                egiaztapenak.Add($"{izena}: FBX-rik ez, saltatuta");
                return;
            }

            // 1. Testurak: normalak NormalMap (DirectX bada, berdea biratuta); metalikoa lineala; alfadunak estaldura mantenduta.
            string[] aldaerak = AssetDatabase.GetSubFolders(karpeta).Select(Path.GetFileName)
                .Where(d => d.StartsWith("Testurak_", StringComparison.Ordinal)).Select(d => d.Substring("Testurak_".Length)).ToArray();
            foreach (string t in AssetDatabase.FindAssets("t:Texture2D", new[] { karpeta }).Select(AssetDatabase.GUIDToAssetPath)
                         .Where(t => t.Contains("/Testurak")))
            {
                TesturaEzarri(t, izena, aplikatu, aldaketak, egiaztapenak);
            }

            // 2. FBX: Humanoid, avatarra ereduetatik, animaziorik eta materialik gabe.
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            bool fbxZuzena = mi.animationType == ModelImporterAnimationType.Human && mi.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel
                             && !mi.importAnimation && mi.materialImportMode == ModelImporterMaterialImportMode.None && !mi.importBlendShapes
                             && !mi.importCameras && !mi.importLights;
            if (!fbxZuzena)
            {
                aldaketak.Add($"FBX: {fbx} → Humanoid, animaziorik eta materialik gabe");
                if (aplikatu)
                {
                    mi.animationType = ModelImporterAnimationType.Human;
                    mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    mi.importAnimation = false;
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importBlendShapes = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.SaveAndReimport();
                }
            }

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            GameObject eredua = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (avatar != null)
            {
                egiaztapenak.Add($"{izena}: Avatar valid={avatar.isValid} human={avatar.isHuman}");
            }

            if (eredua == null || (aplikatu && (avatar == null || !avatar.isValid || !avatar.isHuman)))
            {
                if (aplikatu)
                {
                    throw new InvalidOperationException($"{izena}: avatar humanoide baliogabea");
                }

                return;
            }

            // 3. Slotak (testuretatik: materialik ez inportatzean sharedMaterials hutsik dago; SubmeshSlotak-ek FBX-eko izenekin lotzen ditu).
            SkinnedMeshRenderer sm = eredua.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name.Contains("hipoly"))
                                     ?? eredua.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
            if (sm == null)
            {
                throw new InvalidOperationException($"{izena}: SkinnedMeshRenderer-ik ez");
            }

            var slotak = new List<string>();
            foreach (string t in AssetDatabase.FindAssets("_color t:Texture2D", new[] { karpeta + "/Testurak" }).Select(AssetDatabase.GUIDToAssetPath)
                         .Where(t => Path.GetDirectoryName(t)?.Replace('\\', '/') == karpeta + "/Testurak"))
            {
                string f = Path.GetFileNameWithoutExtension(t);
                slotak.Add(f.Replace("_opacity_color", "_opacity").Replace("_color", string.Empty));
            }

            slotak = slotak.Distinct().ToList();

            // 4. Malla sortua (submesh-ordena eta bi aldeko geometria) eta materialak (motaren arabera; ileak bi pasaldi).
            Mesh jatorria = sm.sharedMesh;
            string[] submeshSlotak = SubmeshSlotak(fbx, jatorria, slotak, aplikatu, aldaketak);
            Mesh malla = Malla(karpeta, izena, jatorria, submeshSlotak, aplikatu, aldaketak, out string[] slotOrdena);
            egiaztapenak.Add($"{izena}: slotak {string.Join(",", slotOrdena.Select(s => $"{s}({RocketboxLogika.Mota(s)})"))}");
            Aurrefabrikatua(izena, null, eredua, avatar, jatorria, malla, slotOrdena, Materialak(karpeta, slotak, aplikatu, aldaketak, null),
                aplikatu, aldaketak, egiaztapenak);
            foreach (string aldaera in aldaerak)
            {
                // A12.12: deformazioa.json duen aldaerak malla deformatua eta inplanteak ditu.
                Deformazioa d = DeformazioaKargatu(karpeta, aldaera);
                Mesh aldaeraMalla = d != null ? AldaeraMalla(karpeta, izena, aldaera, malla, slotOrdena, d, aplikatu, aldaketak) : malla;
                Aurrefabrikatua(izena, aldaera, eredua, avatar, jatorria, aldaeraMalla, slotOrdena, Materialak(karpeta, slotak, aplikatu, aldaketak, aldaera),
                    aplikatu, aldaketak, egiaztapenak, d, inpMat);
            }
        }

        private static Dictionary<string, Material> Materialak(string karpeta, List<string> slotak, bool aplikatu, List<string> aldaketak, string aldaera)
        {
            var materialak = new Dictionary<string, Material>();
            foreach (string slota in slotak.Where(x => !RocketboxLogika.Ezkutatua(x)))
            {
                SlotMota mota = RocketboxLogika.Mota(slota);
                materialak[slota] = Materiala(karpeta, slota, mota, false, aplikatu, aldaketak, aldaera);
                if (mota == SlotMota.Ilea)
                {
                    materialak[slota + LeunaAtzizkia] = Materiala(karpeta, slota, mota, true, aplikatu, aldaketak, aldaera);
                }
            }

            return materialak;
        }

        /// <summary>Aurrefabrikatuaren material-izenak: submesh bakoitzeko bat eta, azkena ilea bada, bere bigarren pasaldia (ertz leunak).</summary>
        private static string[] MaterialGakoak(string[] slotOrdena)
        {
            var gakoak = slotOrdena.ToList();
            if (slotOrdena.Length > 0 && RocketboxLogika.Mota(slotOrdena[slotOrdena.Length - 1]) == SlotMota.Ilea)
            {
                gakoak.Add(slotOrdena[slotOrdena.Length - 1] + LeunaAtzizkia);
            }

            return gakoak.ToArray();
        }

        private static void TesturaEzarri(string t, string izena, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(t);
            bool normala = t.EndsWith("_normal.png", StringComparison.Ordinal);
            bool lineala = normala || t.EndsWith("_metallic.png", StringComparison.Ordinal);
            bool alfa = t.EndsWith("_opacity_color.png", StringComparison.Ordinal);
            TextureImporterType mota = normala ? TextureImporterType.NormalMap : TextureImporterType.Default;
            // Aldaerak (adib. infektatua: etsaiak, borrokan urrunetik): kolorea 1024.
            int tamaina = t.Contains("/Testurak_") ? 1024 : TamainaMax(izena, t);
            bool biratu = normala && DirectXDa(t);
            if (biratu)
            {
                egiaztapenak.Add($"{izena}: {Path.GetFileName(t)} DirectX konbentzioan (berdea alderantziz) → flipGreenChannel");
            }

            bool zuzena = ti.textureType == mota && ti.sRGBTexture == !lineala && ti.alphaIsTransparency == alfa && ti.maxTextureSize == tamaina
                          && (!normala || ti.flipGreenChannel == biratu) && ti.mipMapsPreserveCoverage == alfa
                          && (!alfa || Mathf.Approximately(ti.alphaTestReferenceValue, IleMozketa));
            if (zuzena)
            {
                return;
            }

            aldaketak.Add($"Testura: {t} → {mota}{(lineala ? ", lineala" : string.Empty)}{(alfa ? ", alfa (estaldura " + IleMozketa + ")" : string.Empty)}"
                          + $"{(biratu ? ", berdea biratuta" : string.Empty)}, max {tamaina}");
            if (aplikatu)
            {
                ti.maxTextureSize = tamaina;
                ti.textureType = mota;
                ti.sRGBTexture = !lineala;
                ti.alphaIsTransparency = alfa;
                ti.mipMapsPreserveCoverage = alfa;
                if (alfa)
                {
                    ti.alphaTestReferenceValue = IleMozketa;
                }

                if (normala)
                {
                    ti.flipGreenChannel = biratu;
                }

                ti.SaveAndReimport();
            }
        }

        /// <summary>Normal-mapa DirectX konbentzioan dagoen (diskoko PNG-tik, 256×256 laginduta; <see cref="RocketboxLogika.NormalKorrelazioa"/>).</summary>
        private static bool DirectXDa(string bidea)
        {
            if (DirectXCache.TryGetValue(bidea, out bool emaitza))
            {
                return emaitza;
            }

            var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!tx.LoadImage(File.ReadAllBytes(bidea)))
                {
                    throw new InvalidOperationException($"Ezin da irakurri {bidea}");
                }

                // Bereizmen osoan: m154_head_normal-en alderantzizko berdea xehetasun finetan dago (1024: +0,28; 256-ra laginduta: −0,01).
                Color32[] px = tx.GetPixels32();
                int w = tx.width, h = tx.height;
                var r = new float[w * h];
                var g = new float[w * h];
                for (int y = 0; y < h; y++)
                {
                    // Irudi-espazioa: goiko errenkada lehenik (Unity-ren GetPixels32: beheko errenkada lehenik).
                    int sy = h - 1 - y;
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[sy * w + x];
                        r[y * w + x] = c.r / 255f * 2f - 1f;
                        g[y * w + x] = c.g / 255f * 2f - 1f;
                    }
                }

                emaitza = RocketboxLogika.DirectXDa(RocketboxLogika.NormalKorrelazioa(r, g, w, h));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tx);
            }

            DirectXCache[bidea] = emaitza;
            return emaitza;
        }

        /// <summary>
        /// Malla sortua: FBX-eko mallaren kopia, submesh-ak <see cref="RocketboxLogika.Ordena"/>-ren arabera (ilea azkena) eta slot gardenak bi
        /// aldekoak (<see cref="RocketboxLogika.AldeBikoa"/>: erpin bikoiztuak normal eta bitangente alderantzizkoekin; pisuak eta UV-ak kopiatuta).
        /// FBX-a ez da ukitzen. Idenpotentea: izena (bertsioa), erpin- eta indize-kopuruak berdinak badira, ez da berriz idazten.
        /// </summary>
        private static Mesh Malla(string karpeta, string izena, Mesh jatorria, string[] submeshSlotak, bool aplikatu, List<string> aldaketak,
            out string[] slotOrdena)
        {
            SlotMota[] motak = submeshSlotak.Select(RocketboxLogika.Mota).ToArray();
            // Ezkutatutako slotak (adib. irakaslearen esteteskopioa) mallatik kanpo.
            int[] ordena = RocketboxLogika.Ordena(motak).Where(i => !RocketboxLogika.Ezkutatua(submeshSlotak[i])).ToArray();
            slotOrdena = ordena.Select(i => submeshSlotak[i]).ToArray();
            // Fitxategi-izenean bertsioa: Unity-k .asset-aren objektu nagusia fitxategiaren izenarekin berrizendatzen du.
            string mallaIzena = $"{izena}_Malla_{MallaBertsioa}";
            string bidea = $"{karpeta}/{mallaIzena}.asset";
            int n = jatorria.vertexCount;
            var gehigarriak = new List<int>();
            var triangeluak = new List<int[]>();
            var ileErpinak = new HashSet<int>();
            foreach (int i in ordena)
            {
                int[] t = jatorria.GetTriangles(i);
                if (RocketboxLogika.BiAldekoa(motak[i]))
                {
                    (int[] jatorriak, int[] biak) = RocketboxLogika.AldeBikoa(t, n + gehigarriak.Count);
                    gehigarriak.AddRange(jatorriak);
                    t = biak;
                }
                else if (motak[i] == SlotMota.Ilea)
                {
                    ileErpinak.UnionWith(t);
                }

                triangeluak.Add(t);
            }

            Mesh dagoena = AssetDatabase.LoadAssetAtPath<Mesh>(bidea);
            bool zuzena = dagoena != null && dagoena.name == mallaIzena && dagoena.vertexCount == n + gehigarriak.Count
                          && dagoena.subMeshCount == triangeluak.Count
                          && Enumerable.Range(0, triangeluak.Count).All(i => dagoena.GetIndexCount(i) == triangeluak[i].Length);
            if (zuzena)
            {
                return dagoena;
            }

            aldaketak.Add($"Malla {(dagoena == null ? "berria" : "eguneratua")}: {bidea} ({n} + {gehigarriak.Count} erpin; ordena {string.Join(",", slotOrdena)};"
                          + $" bi aldekoak: {string.Join(",", slotOrdena.Where(s => RocketboxLogika.BiAldekoa(RocketboxLogika.Mota(s))))};"
                          + $" ile-normalak kanporantz: {ileErpinak.Count} erpin)");
            if (!aplikatu)
            {
                return dagoena;
            }

            Mesh m = dagoena != null ? dagoena : new Mesh();
            m.Clear();
            m.name = mallaIzena;
            Bete(m, jatorria, gehigarriak, triangeluak, ileErpinak);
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

        private static void Bete(Mesh m, Mesh j, List<int> gehigarriak, List<int[]> triangeluak, HashSet<int> ileErpinak)
        {
            int n = j.vertexCount;
            T[] Luzatu<T>(T[] a, Func<T, T> f)
            {
                if (a == null || a.Length != n)
                {
                    return null;
                }

                var r = new T[n + gehigarriak.Count];
                Array.Copy(a, r, n);
                for (int k = 0; k < gehigarriak.Count; k++)
                {
                    r[n + k] = f(a[gehigarriak[k]]);
                }

                return r;
            }

            m.indexFormat = n + gehigarriak.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            Vector3[] posizioak = j.vertices;
            m.vertices = Luzatu(posizioak, v => v);
            Vector3[] normalak = Luzatu(j.normals, v => -v);
            if (normalak != null)
            {
                // Ilea: normalak kanporantz (ilearen erdigunetik); bi aldeak material berarekin (Cull Off), ertz-argiztapen berdina.
                if (ileErpinak.Count > 0)
                {
                    Vector3 erdia = Vector3.zero;
                    foreach (int v in ileErpinak)
                    {
                        erdia += posizioak[v];
                    }

                    erdia /= ileErpinak.Count;
                    foreach (int v in ileErpinak)
                    {
                        normalak[v] = RocketboxLogika.KanporantzNormala(normalak[v], posizioak[v], erdia);
                    }
                }

                m.normals = normalak;
            }

            Vector4[] tangenteak = Luzatu(j.tangents, v => new Vector4(v.x, v.y, v.z, -v.w));
            if (tangenteak != null)
            {
                m.tangents = tangenteak;
            }

            for (int c = 0; c < 8; c++)
            {
                if (!j.HasVertexAttribute(VertexAttribute.TexCoord0 + c))
                {
                    continue;
                }

                var uv = new List<Vector4>();
                j.GetUVs(c, uv);
                var uvBerria = new List<Vector4>(uv);
                foreach (int k in gehigarriak)
                {
                    uvBerria.Add(uv[k]);
                }

                m.SetUVs(c, uvBerria);
            }

            Color32[] koloreak = j.HasVertexAttribute(VertexAttribute.Color) ? Luzatu(j.colors32, v => v) : null;
            if (koloreak != null)
            {
                m.colors32 = koloreak;
            }

            // Pisuak (influentzia-kopuru osoarekin).
            NativeArray<byte> erpinekoJ = j.GetBonesPerVertex();
            NativeArray<BoneWeight1> pisuakJ = j.GetAllBoneWeights();
            var hasiera = new int[n];
            for (int i = 0, a = 0; i < n; i++)
            {
                hasiera[i] = a;
                a += erpinekoJ[i];
            }

            var erpineko = new NativeArray<byte>(n + gehigarriak.Count, Allocator.Temp);
            var pisuak = new List<BoneWeight1>(pisuakJ.Length * 2);
            for (int i = 0; i < n + gehigarriak.Count; i++)
            {
                int iturria = i < n ? i : gehigarriak[i - n];
                erpineko[i] = erpinekoJ[iturria];
                for (int k = 0; k < erpinekoJ[iturria]; k++)
                {
                    pisuak.Add(pisuakJ[hasiera[iturria] + k]);
                }
            }

            var pisuakN = new NativeArray<BoneWeight1>(pisuak.ToArray(), Allocator.Temp);
            m.SetBoneWeights(erpineko, pisuakN);
            erpineko.Dispose();
            pisuakN.Dispose();
            m.bindposes = j.bindposes;
            m.subMeshCount = triangeluak.Count;
            for (int i = 0; i < triangeluak.Count; i++)
            {
                m.SetTriangles(triangeluak[i], i, false);
            }

            m.RecalculateBounds();
        }

        private static void Aurrefabrikatua(string izena, string aldaera, GameObject eredua, Avatar avatar, Mesh jatorria, Mesh malla, string[] slotOrdena,
            Dictionary<string, Material> materialak, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak, Deformazioa deformazioa = null,
            Dictionary<string, Material> inpMat = null)
        {
            string atzizkia = aldaera == null ? string.Empty : "_" + aldaera;
            string aurrefab = $"{ResKarpeta}/PF_RB_{izena}{atzizkia}.prefab";
            string[] gakoak = MaterialGakoak(slotOrdena);
            GameObject dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(aurrefab);
            bool aurrefabZuzena = dagoena != null && malla != null && dagoena.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r =>
                r.gameObject.activeSelf && r.sharedMesh == malla
                && r.sharedMaterials.Select(m => m != null ? m.name : "").SequenceEqual(gakoak.Select(s => "M_RB_" + s + atzizkia)));
            // A12.12: inplanteak (aldaera aurreratuak) ere zuzenak izan behar dute.
            if (aurrefabZuzena && deformazioa != null)
            {
                aurrefabZuzena = InplanteakZuzenak(dagoena, malla, deformazioa, inpMat);
            }

            if (aurrefabZuzena)
            {
                egiaztapenak.Add($"{izena}{atzizkia}: aurrefabrikatua zuzena ({aurrefab}); {malla.triangles.Length / 3} triangelu, materialak {gakoak.Length}"
                                 + (deformazioa != null ? $", inplanteak {deformazioa.inplanteak.Length}" : string.Empty));
                return;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "eguneratua")}: {aurrefab} (materialak {string.Join(",", gakoak)})");
            if (!aplikatu)
            {
                return;
            }

            var instantzia = (GameObject)PrefabUtility.InstantiatePrefab(eredua);
            try
            {
                instantzia.name = $"PF_RB_{izena}{atzizkia}";
                foreach (SkinnedMeshRenderer r in instantzia.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool nagusia = r.sharedMesh == jatorria;
                    r.gameObject.SetActive(nagusia);
                    if (nagusia)
                    {
                        r.sharedMesh = malla;
                        r.sharedMaterials = gakoak.Select(s => materialak.TryGetValue(s, out Material m) ? m : null).ToArray();
                        r.updateWhenOffscreen = false;
                        r.skinnedMotionVectors = false;
                    }
                }

                foreach (MeshRenderer r in instantzia.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.gameObject.SetActive(false);
                }

                Animator an = instantzia.GetComponent<Animator>();
                if (an != null)
                {
                    an.avatar = avatar;
                    an.applyRootMotion = false;
                }

                if (deformazioa != null)
                {
                    SkinnedMeshRenderer nagusia = instantzia.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh == malla);
                    int jarriak = InplanteakJarri(instantzia, nagusia, malla, deformazioa, inpMat ?? new Dictionary<string, Material>());
                    egiaztapenak.Add($"{izena}{atzizkia}: {jarriak} inplante hezurretan");
                }

                PrefabUtility.SaveAsPrefabAsset(instantzia, aurrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instantzia);
            }
        }

        /// <summary>
        /// Submesh bakoitzaren slota. Unity-ren submesh-ordena ez dator bat ModelImporter-en m_Materials zerrendarekin (alfabetikoa) ezta
        /// Blender-en slot-ordenarekin ere (A12.2: Medical_Female_02, Business_Female_02, Construction_Male_01). Ordena benetakoa Unity-tik
        /// ateratzen da: materialak behin-behinean barruan inportatuta (diskoan fitxategirik sortu gabe), submesh bakoitzaren izena irakurri,
        /// inportatzailea berrezarri eta slotak.txt-n gorde (hurrengo exekuzioetan, inportatu gabe). A12.11: Blender-eko slot bakoitzeko
        /// triangelu-kopuruarekin egiaztatua (11 avatarrak bat datoz).
        /// </summary>
        private static string[] SubmeshSlotak(string fbx, Mesh mesh, List<string> slotak, bool aplikatu, List<string> aldaketak)
        {
            string fitx = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fbx)) ?? string.Empty, "slotak.txt");
            string[] izenak = File.Exists(fitx) ? File.ReadAllLines(fitx).Where(l => l.Length > 0).ToArray() : null;
            if (izenak == null || izenak.Length != mesh.subMeshCount)
            {
                aldaketak.Add($"Submesh-ordena Unity-tik: {fitx}");
                if (!aplikatu)
                {
                    izenak = Array.Empty<string>();
                }
                else
                {
                    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
                    ModelImporterMaterialImportMode modua = mi.materialImportMode;
                    ModelImporterMaterialLocation lekua = mi.materialLocation;
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    mi.SaveAndReimport();
                    SkinnedMeshRenderer r = AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .OrderByDescending(x => x.sharedMesh != null ? x.sharedMesh.triangles.Length : 0).First();
                    izenak = r.sharedMaterials.Select(m => m != null ? m.name : string.Empty).ToArray();
                    mi.materialImportMode = modua;
                    mi.materialLocation = lekua;
                    mi.SaveAndReimport();
                    File.WriteAllText(fitx, string.Join("\n", izenak) + "\n");
                }
            }

            var emaitza = new string[mesh.subMeshCount];
            for (int i = 0; i < emaitza.Length; i++)
            {
                string izena = i < izenak.Length ? izenak[i] : string.Empty;
                emaitza[i] = slotak.FirstOrDefault(s => s == izena) ?? slotak.FirstOrDefault(s => s == izena + "_opacity")
                             ?? slotak.FirstOrDefault(s => !string.IsNullOrEmpty(izena) && s.StartsWith(izena, StringComparison.Ordinal))
                             ?? (i < slotak.Count ? slotak[i] : slotak.FirstOrDefault());
            }

            return emaitza;
        }

        /// <summary>
        /// Slot baten materiala bere motaren arabera (A12.11). <paramref name="leuna"/>: ilearen bigarren pasaldia (alfa-nahasketa, ertz leunak).
        /// URP-ren material-balidazioa (BaseShaderGUI + LitGUI, inspektoreak egiten duen bera) aplikatzen da: gako-hitzak, ilara, nahasketa, itzalak.
        /// </summary>
        private static Material Materiala(string karpeta, string slota, SlotMota mota, bool leuna, bool aplikatu, List<string> aldaketak, string aldaera)
        {
            string atzizkia = (leuna ? LeunaAtzizkia : string.Empty) + (aldaera == null ? string.Empty : "_" + aldaera);
            string bidea = $"{karpeta}/M_RB_{slota}{atzizkia}.mat";
            bool alfaTestura = mota != SlotMota.Opakua;
            string oinarria = alfaTestura && slota.EndsWith("_opacity", StringComparison.Ordinal) ? slota.Substring(0, slota.Length - "_opacity".Length) : slota;
            string koloreIzena = alfaTestura ? oinarria + "_opacity_color.png" : slota + "_color.jpg";
            Texture2D kolorea = (aldaera != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/Testurak_{aldaera}/{koloreIzena}") : null)
                                ?? Testura(karpeta, koloreIzena);
            // A12.12: aldaeraren normal- eta metal-mapak (adib. aurreratua: haragi-koskorrak eta leuntasun hezea), badaude.
            Texture2D AldaerarenA(string f) => aldaera != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/Testurak_{aldaera}/{f}") : null;
            Texture2D normala = mota == SlotMota.Opakua || mota == SlotMota.Betaurrekoak
                ? AldaerarenA(slota + "_normal.png") ?? Testura(karpeta, slota + "_normal.png") ?? Testura(karpeta, oinarria + "_normal.png")
                : null;
            Texture2D metala = mota == SlotMota.Opakua
                ? AldaerarenA(slota + "_metallic.png") ?? Testura(karpeta, slota + "_metallic.png") ?? Testura(karpeta, oinarria + "_metallic.png")
                : null;
            // A12.9: aldaeraren emisio-mapa (adib. Esperimentua: zain zian distiratsuak).
            Texture2D emisioa = aldaera != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/Testurak_{aldaera}/{slota}_emission.png") : null;
            bool gardena = (mota == SlotMota.Ilea && leuna) || mota == SlotMota.Betaurrekoak || mota == SlotMota.Bisera;
            float leuntasuna = mota switch
            {
                SlotMota.Ilea => IleLeuntasuna,
                SlotMota.Betaurrekoak => 0.9f,
                SlotMota.Bisera => 0.92f,
                _ => metala != null ? 1f : 0.3f,
            };
            var balioak = new Dictionary<string, float>
            {
                ["_WorkflowMode"] = 1f,
                ["_Surface"] = gardena ? 1f : 0f,
                ["_Blend"] = 0f,
                ["_AlphaClip"] = mota == SlotMota.Ilea && !leuna ? 1f : 0f,
                ["_Cutoff"] = IleMozketa,
                // Betaurrekoak eta bisera: bi aldeko geometria mallan bertan (atzeko aurpegiak ezkutatuta). Ilea: bi aldeak (normalak kanporantz).
                ["_Cull"] = mota == SlotMota.Ilea ? 0f : 2f,
                ["_Smoothness"] = leuntasuna,
                ["_Metallic"] = 0f,
                ["_SpecularHighlights"] = 1f,
                // Ilea: inguruneko islarik ez (ertz-angeluetan Fresnel-ak zerua edo zundak islatzen zituen).
                ["_EnvironmentReflections"] = mota == SlotMota.Ilea ? 0f : 1f,
                // Betaurrekoak eta bisera: isla espekularra gardentasunarekin ez da itzaltzen (beira). Ilearen ertzetan, bai.
                ["_BlendModePreserveSpecular"] = mota == SlotMota.Betaurrekoak || mota == SlotMota.Bisera ? 1f : 0f,
                ["_ReceiveShadows"] = 1f,
                ["_BumpScale"] = 1f,
            };
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            bool zuzena = m != null && m.shader == lit && m.GetTexture("_BaseMap") == kolorea && m.GetTexture("_BumpMap") == normala
                          && m.GetTexture("_MetallicGlossMap") == metala && m.GetTexture("_EmissionMap") == emisioa
                          && m.IsKeywordEnabled("_EMISSION") == (emisioa != null)
                          && balioak.All(kv => m.HasProperty(kv.Key) && Mathf.Approximately(m.GetFloat(kv.Key), kv.Value))
                          && m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") == gardena
                          && m.IsKeywordEnabled("_ALPHATEST_ON") == (balioak["_AlphaClip"] > 0.5f);
            if (zuzena)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea} ({mota}{(leuna ? ", ertz leunak" : string.Empty)})");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = $"M_RB_{slota}{atzizkia}" };
            m.shader = lit;
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", kolorea);
            foreach (KeyValuePair<string, float> kv in balioak)
            {
                m.SetFloat(kv.Key, kv.Value);
            }

            m.SetTexture("_MetallicGlossMap", metala);
            m.SetTexture("_BumpMap", normala);
            if (emisioa != null)
            {
                m.SetTexture("_EmissionMap", emisioa);
                m.SetColor("_EmissionColor", Color.white * 2.4f);
                // URP-k EmissiveIsBlack eta None-rekin _EMISSION kentzen du balidazioan; RealtimeEmissive (proiektuko LitMateriala bezala).
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.SetTexture("_EmissionMap", null);
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            // URP-ren balidazioa (Lit inspektoreak egiten duena): gako-hitzak (_NORMALMAP, _METALLICSPECGLOSSMAP, _ALPHATEST_ON,
            // _SURFACE_TYPE_TRANSPARENT, _ENVIRONMENTREFLECTIONS_OFF...), ilara, nahasketa-faktoreak, ZWrite eta ShadowCaster pasaldia.
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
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

        private static Texture2D Testura(string karpeta, string izena) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{karpeta}/Testurak/{izena}");
    }
}
