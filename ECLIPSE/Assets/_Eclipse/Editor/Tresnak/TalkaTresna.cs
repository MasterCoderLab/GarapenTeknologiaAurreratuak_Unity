using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Eclipse.Misioak;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A14.3: talka osagarriak M1–M3-rako (Resources/Talkak/TK_&lt;eszena&gt;), runtime-n <see cref="TalkaOsagarriKargatzailea"/>-k jartzen ditu.
    /// Auditoriak (A14Talkak, Play) aurkitutako akats errealak bakarrik, arau gutxi batzuekin:
    /// - Pasilloetako eraztun-panelak (Profile1: Wall1, Wall2, Wall3): ikusten dena kolisio-kaxa baino 11–14 cm barrurago; Wall3-n kamera sartzen zen.
    /// - Horma-elkarguneak (WallIntersection, pasilloaren ahoa saletan): 23–25 cm. Erdian pasilloaren irekidura dute.
    /// - Zutabe meheak (PF_Zutabea, bertikalak bakarrik): kolisiorik ez. Kapsula, "Ignore Raycast" geruzan (A10: kamera-jauzirik ez).
    ///   Etzanak (M1-eko LabNagusia-ko habeak, 22–30 m, pasabidearen gainean buruaren parean, 7 cm) ez: ez blokeatzeko (v2).
    /// - Hodiak (PF_PH_Hodia_Luzea/Balbula, A11-ko aurrefabrikatu propioak, runtime-n jarriak): aurrefabrikatuan bertan kapsula bat (ukondoa ez).
    /// Metodoa, jatorrizko mallarekin (eszenaren aurrebista-kopia; eszena ez da ukitzen): panel eta hormetan, ardatz meheenean izpiak 5 cm-ko
    /// sareta batean eta gelaxka beteak laukizuzenetan bilduta (kaxa konposatuak, irekidurak libre); zutabe eta hodietan, kapsula muga-kaxatik.
    /// Bere kolisio fisikoa duten piezak ez dira ukitzen. Aurrebista lehenetsita; aplikatu idenpotentea (sinadura berdina: 0 aldaketa).
    /// Txostena docs/qa/tresnak. Marka: ECL_TALKATRESNA_OK / _ERROR.
    /// </summary>
    public static class TalkaTresna
    {
        private const string Tresna = "TalkaTresna";
        private const string Marka = "ECL_TALKATRESNA";
        private const string Bertsioa = "A14.3-v2";
        private const string DatuKarpeta = "Assets/Resources/Talkak";
        private const float Gelaxka = 0.05f;
        private const int GehienezKaxak = 48;

        /// <summary>A11-ko hodi-aurrefabrikatu propioak (PolyHaven CC0 mallak): runtime-n jartzen dira, eszenan ez daude.</summary>
        public static readonly string[] Aurrefabak =
        {
            "Assets/_Eclipse/Prefabak/A11/Atrezzoa/PF_PH_Hodia_Luzea.prefab",
            "Assets/_Eclipse/Prefabak/A11/Atrezzoa/PF_PH_Hodia_Balbula.prefab",
        };

        public static readonly string[] Eszenak =
        {
            "Assets/_Eclipse/Eszenak/Mision01_Laborategia.unity",
            "Assets/_Eclipse/Eszenak/Mision02_Energia.unity",
            "Assets/_Eclipse/Eszenak/Mision03_Erreaktorea.unity",
        };

        private enum Metodoa
        {
            Proiekzioa,
            Kapsula,
        }

        private sealed class Araua
        {
            public Araua(string izena, Func<MeshFilter, bool> bai, Metodoa metodoa, bool kameraEz)
            {
                Izena = izena;
                Bai = bai;
                Metodoa = metodoa;
                KameraEz = kameraEz;
            }

            public string Izena { get; }
            public Func<MeshFilter, bool> Bai { get; }
            public Metodoa Metodoa { get; }
            public bool KameraEz { get; }
        }

        private static readonly Araua[] Arauak =
        {
            new Araua("Pasillo-panelak (Profile1: Wall1/Wall2/Wall3)",
                mf => (mf.name == "Wall1" || mf.name == "Wall2" || mf.name == "Wall3") && mf.transform.parent != null
                      && mf.transform.parent.name.StartsWith("Profile1", StringComparison.Ordinal), Metodoa.Proiekzioa, false),
            new Araua("Horma-elkarguneak (WallIntersection)", mf => mf.name.StartsWith("WallIntersection", StringComparison.Ordinal), Metodoa.Proiekzioa, false),
            new Araua("Zutabe meheak (PF_Zutabea)", mf => mf.name.StartsWith("PF_Zutabea", StringComparison.Ordinal), Metodoa.Kapsula, true),
        };

        [MenuItem("ECLIPSE/Talkak/Aurrebista (M1–M3, ez du ezer aldatzen)")]
        private static void MenuAurrebista() => Debug.Log(Exekutatu(false));

        [MenuItem("ECLIPSE/Talkak/Aplikatu (M1–M3)")]
        private static void MenuAplikatu() => Debug.Log(Exekutatu(true));

        /// <summary>Eszena guztietan (edo izenean <paramref name="iragazkia"/> dutenetan) kalkulatu; aplikatu: datu-aktiboak sortu edo eguneratu.</summary>
        public static string Exekutatu(bool aplikatu, string iragazkia = null)
        {
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", DatuKarpeta, "Talka osagarriak M1–M3 (A14.3)");
            var lerroak = new List<string>();
            int aldaketak = 0;
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Play moduan ezin da exekutatu (eszenen aurrebista-kopiak Editoreko moduan).");
                }

                foreach (string bidea in Eszenak.Where(b => string.IsNullOrEmpty(iragazkia) || b.Contains(iragazkia)))
                {
                    string eszena = Path.GetFileNameWithoutExtension(bidea);
                    (List<TalkaOsagarriak.Elementua> elementuak, List<string> xehetasuna) = Kalkulatu(bidea);
                    string sinadura = Sinadura(elementuak);
                    string aktiboa = $"{DatuKarpeta}/TK_{eszena}.asset";
                    var lehengoa = AssetDatabase.LoadAssetAtPath<TalkaOsagarriak>(aktiboa);
                    bool berdina = lehengoa != null && lehengoa.Sinadura == sinadura;
                    int kaxak = elementuak.Count(e => e.Mota == TalkaOsagarriak.TalkaMota.Kaxa);
                    lerroak.Add($"{eszena}: {elementuak.Count} elementu ({kaxak} kaxa, {elementuak.Count - kaxak} kapsula) → "
                                + (berdina ? "aldaketarik ez" : lehengoa == null ? "berria" : "eguneratu"));
                    lerroak.AddRange(xehetasuna.Select(x => "  " + x));
                    if (berdina)
                    {
                        continue;
                    }

                    aldaketak++;
                    if (!aplikatu)
                    {
                        continue;
                    }

                    if (!AssetDatabase.IsValidFolder(DatuKarpeta))
                    {
                        AssetDatabase.CreateFolder("Assets/Resources", "Talkak");
                    }

                    TalkaOsagarriak datuak = lehengoa != null ? lehengoa : ScriptableObject.CreateInstance<TalkaOsagarriak>();
                    datuak.Ezarri(eszena, sinadura, elementuak);
                    if (lehengoa == null)
                    {
                        AssetDatabase.CreateAsset(datuak, aktiboa);
                    }
                    else
                    {
                        EditorUtility.SetDirty(datuak);
                    }
                }

                if (string.IsNullOrEmpty(iragazkia))
                {
                    foreach (string bidea in Aurrefabak)
                    {
                        string emaitza = AurrefabKapsula(bidea, aplikatu);
                        lerroak.Add(emaitza);
                        aldaketak += emaitza.Contains("aldaketarik ez") ? 0 : 1;
                    }
                }

                if (aplikatu && aldaketak > 0)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", lerroak);
                informea.AmaituOndo($"{aldaketak} aldaketa");
                return $"{Marka}_OK {aldaketak} aldaketa\n" + string.Join("\n", lerroak);
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", lerroak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }

        private static (List<TalkaOsagarriak.Elementua>, List<string>) Kalkulatu(string bidea)
        {
            var elementuak = new List<TalkaOsagarriak.Elementua>();
            var kontagailuak = Arauak.ToDictionary(a => a, _ => (piezak: 0, kolisioaDu: 0, elementuak: 0, lodituak: 0, etzanak: 0));
            Scene aurre = EditorSceneManager.OpenPreviewScene(bidea);
            try
            {
                List<MeshFilter> mallak = aurre.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))
                    .Where(mf => mf.sharedMesh != null && mf.gameObject.activeInHierarchy && mf.TryGetComponent(out MeshRenderer r) && r.enabled).ToList();
                foreach (MeshFilter mf in mallak)
                {
                    Araua araua = Arauak.FirstOrDefault(a => a.Bai(mf));
                    if (araua == null)
                    {
                        continue;
                    }

                    (int piezak, int kolisioaDu, int kop, int lodituak, int etzanak) k = kontagailuak[araua];
                    k.piezak++;
                    if (mf.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger && c.excludeLayers.value != ~0))
                    {
                        k.kolisioaDu++;
                        kontagailuak[araua] = k;
                        continue;
                    }

                    string iturria = Bidea(mf.transform);
                    if (araua.Metodoa == Metodoa.Kapsula)
                    {
                        Transform t = mf.transform;
                        Bounds lb = mf.sharedMesh.bounds;
                        Vector3 tamaina = Vector3.Scale(lb.size, Abs(t.lossyScale));
                        (int ardatza, float erradioa, float altuera) = TalkaGeometria.Kapsula(tamaina);
                        Vector3 ardatzMundua = t.rotation * (ardatza == 0 ? Vector3.right : ardatza == 1 ? Vector3.up : Vector3.forward);
                        if (araua.KameraEz && Mathf.Abs(ardatzMundua.y) < 0.9f)
                        {
                            // Zutabe-aurrefabrikatu bera habe etzan gisa: ez da ukitzen (ikus goian).
                            k.etzanak++;
                            kontagailuak[araua] = k;
                            continue;
                        }

                        elementuak.Add(new TalkaOsagarriak.Elementua
                        {
                            Iturria = iturria, Mota = TalkaOsagarriak.TalkaMota.Kapsula, Kokapena = t.TransformPoint(lb.center), Biraketa = t.rotation,
                            Tamaina = new Vector3(erradioa, altuera, 0f), Norabidea = ardatza, KameraEz = araua.KameraEz,
                        });
                        k.kop++;
                    }
                    else
                    {
                        int lehen = elementuak.Count;
                        bool lodia = Proiekzioa(mf, iturria, araua.KameraEz, Gelaxka, elementuak);
                        if (elementuak.Count - lehen > GehienezKaxak)
                        {
                            elementuak.RemoveRange(lehen, elementuak.Count - lehen);
                            Proiekzioa(mf, iturria, araua.KameraEz, Gelaxka * 2f, elementuak);
                            lodia = true;
                        }

                        k.kop += elementuak.Count - lehen;
                        k.lodituak += lodia ? 1 : 0;
                    }

                    kontagailuak[araua] = k;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurre);
            }

            elementuak.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(a.Iturria, b.Iturria);
                return c != 0 ? c : a.Kokapena.sqrMagnitude.CompareTo(b.Kokapena.sqrMagnitude);
            });
            var xehetasuna = kontagailuak.Select(kv =>
                $"{kv.Key.Izena}: {kv.Value.piezak} pieza, {kv.Value.kolisioaDu} bere kolisioarekin (ukitu gabe), {kv.Value.elementuak} talka"
                + (kv.Value.lodituak > 0 ? $" ({kv.Value.lodituak} pieza 10 cm-ko saretan)" : string.Empty)
                + (kv.Value.etzanak > 0 ? $", {kv.Value.etzanak} etzan ukitu gabe" : string.Empty)
                + (kv.Key.KameraEz ? " · Ignore Raycast" : string.Empty)).ToList();
            return (elementuak, xehetasuna);
        }

        /// <summary>
        /// Panel eta hormak: ardatz meheenean izpiak (aurretik eta atzetik) gelaxka bakoitzean; beteak laukizuzenetan bildu eta laukizuzen
        /// bakoitzerako kaxa bat, ardatz meheko sakonera izpiek jotako gainazaletara estututa. False: sareta xehea; true: gelaxka lodiagoa.
        /// </summary>
        private static bool Proiekzioa(MeshFilter mf, string iturria, bool kameraEz, float gelaxka, List<TalkaOsagarriak.Elementua> elementuak)
        {
            Transform t = mf.transform;
            Mesh m = mf.sharedMesh;
            Bounds lb = m.bounds;
            Vector3 eskala = Abs(t.lossyScale);
            Vector3 tamaina = Vector3.Scale(lb.size, eskala);
            int a = TalkaGeometria.ArdatzMeheena(tamaina);
            int ua = (a + 1) % 3, va = (a + 2) % 3;
            int nu = Mathf.Max(1, Mathf.CeilToInt(tamaina[ua] / gelaxka)), nv = Mathf.Max(1, Mathf.CeilToInt(tamaina[va] / gelaxka));
            var beteak = new bool[nu, nv];
            var behea = new float[nu, nv];
            var goia = new float[nu, nv];
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            try
            {
                mc.sharedMesh = m;
                float tartea = lb.size[a] * 0.05f + 0.01f;
                for (int i = 0; i < nu; i++)
                {
                    for (int j = 0; j < nv; j++)
                    {
                        Vector3 p = lb.center;
                        p[ua] = lb.min[ua] + (i + 0.5f) * lb.size[ua] / nu;
                        p[va] = lb.min[va] + (j + 0.5f) * lb.size[va] / nv;
                        Vector3 hasiera = p, amaiera = p;
                        hasiera[a] = lb.min[a] - tartea;
                        amaiera[a] = lb.max[a] + tartea;
                        Vector3 h = t.TransformPoint(hasiera), e = t.TransformPoint(amaiera);
                        float luzera = (e - h).magnitude;
                        bool aurrera = mc.Raycast(new Ray(h, (e - h) / luzera), out RaycastHit j1, luzera);
                        bool atzera = mc.Raycast(new Ray(e, (h - e) / luzera), out RaycastHit j2, luzera);
                        if (!aurrera && !atzera)
                        {
                            continue;
                        }

                        beteak[i, j] = true;
                        behea[i, j] = aurrera ? t.InverseTransformPoint(j1.point)[a] : lb.min[a];
                        goia[i, j] = atzera ? t.InverseTransformPoint(j2.point)[a] : lb.max[a];
                        if (goia[i, j] < behea[i, j])
                        {
                            (behea[i, j], goia[i, j]) = (goia[i, j], behea[i, j]);
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mc);
            }

            foreach (TalkaGeometria.Laukizuzena l in TalkaGeometria.Laukizuzenak(beteak))
            {
                float b = float.MaxValue, g = float.MinValue;
                for (int i = l.U0; i <= l.U1; i++)
                {
                    for (int j = l.V0; j <= l.V1; j++)
                    {
                        b = Mathf.Min(b, behea[i, j]);
                        g = Mathf.Max(g, goia[i, j]);
                    }
                }

                // Gutxienez 4 cm-ko lodiera (munduan): gainazal bakarreko piezetan ere kolisio egonkorra.
                float gutxienez = 0.04f / Mathf.Max(1e-4f, eskala[a]);
                if (g - b < gutxienez)
                {
                    float erdia = (b + g) * 0.5f;
                    b = erdia - gutxienez * 0.5f;
                    g = erdia + gutxienez * 0.5f;
                }

                Vector3 erdigunea = lb.center, neurria = Vector3.zero;
                erdigunea[ua] = lb.min[ua] + (l.U0 + l.U1 + 1) * 0.5f * lb.size[ua] / nu;
                erdigunea[va] = lb.min[va] + (l.V0 + l.V1 + 1) * 0.5f * lb.size[va] / nv;
                erdigunea[a] = (b + g) * 0.5f;
                neurria[ua] = (l.U1 - l.U0 + 1) * lb.size[ua] / nu;
                neurria[va] = (l.V1 - l.V0 + 1) * lb.size[va] / nv;
                neurria[a] = g - b;
                elementuak.Add(new TalkaOsagarriak.Elementua
                {
                    Iturria = iturria, Mota = TalkaOsagarriak.TalkaMota.Kaxa, Kokapena = t.TransformPoint(erdigunea), Biraketa = t.rotation,
                    Tamaina = Vector3.Scale(neurria, eskala), KameraEz = kameraEz,
                });
            }

            return gelaxka > Gelaxka;
        }

        /// <summary>Aurrefabrikatuko malla bakoitzari kapsula bat (muga-kaxatik), lehendik kolisiorik ez badu. Idenpotentea (neurri berdinak: ezer ez).</summary>
        private static string AurrefabKapsula(string bidea, bool aplikatu)
        {
            GameObject erroa = PrefabUtility.LoadPrefabContents(bidea);
            try
            {
                var aldaketak = new List<string>();
                foreach (MeshFilter mf in erroa.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null))
                {
                    Bounds lb = mf.sharedMesh.bounds;
                    (int ardatza, float erradioa, float altuera) = TalkaGeometria.Kapsula(lb.size);
                    Collider[] badaude = mf.GetComponents<Collider>();
                    CapsuleCollider gurea = badaude.OfType<CapsuleCollider>().FirstOrDefault();
                    if (badaude.Length > 0 && gurea == null)
                    {
                        continue;
                    }

                    if (gurea != null && gurea.direction == ardatza && Mathf.Abs(gurea.radius - erradioa) < 0.001f && Mathf.Abs(gurea.height - altuera) < 0.001f
                        && (gurea.center - lb.center).sqrMagnitude < 1e-6f)
                    {
                        continue;
                    }

                    aldaketak.Add($"{mf.name}: kapsula ardatza {"XYZ"[ardatza]}, r {erradioa:0.000}, h {altuera:0.000} (lokala)");
                    if (aplikatu)
                    {
                        gurea ??= mf.gameObject.AddComponent<CapsuleCollider>();
                        gurea.direction = ardatza;
                        gurea.radius = erradioa;
                        gurea.height = altuera;
                        gurea.center = lb.center;
                    }
                }

                if (aplikatu && aldaketak.Count > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(erroa, bidea);
                }

                return $"{Path.GetFileNameWithoutExtension(bidea)}: " + (aldaketak.Count == 0 ? "aldaketarik ez" : string.Join("; ", aldaketak));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(erroa);
            }
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static string Bidea(Transform t)
        {
            var zatiak = new List<string>();
            for (Transform u = t; u != null; u = u.parent)
            {
                zatiak.Insert(0, u.name);
            }

            return string.Join("/", zatiak);
        }

        private static string Sinadura(List<TalkaOsagarriak.Elementua> elementuak)
        {
            var sb = new StringBuilder(Bertsioa);
            foreach (TalkaOsagarriak.Elementua e in elementuak)
            {
                sb.Append('|').Append(e.Iturria).Append(';').Append((int)e.Mota).Append(';').Append(e.Norabidea).Append(';').Append(e.KameraEz ? 1 : 0);
                foreach (float f in new[] { e.Kokapena.x, e.Kokapena.y, e.Kokapena.z, e.Biraketa.x, e.Biraketa.y, e.Biraketa.z, e.Biraketa.w, e.Tamaina.x, e.Tamaina.y, e.Tamaina.z })
                {
                    sb.Append(';').Append(Mathf.RoundToInt(f * 1000f).ToString(CultureInfo.InvariantCulture));
                }
            }

            using SHA1 sha = SHA1.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", string.Empty);
        }
    }
}
