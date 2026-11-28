using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.3: argiztapen-proben bankua. Proba-kopietan aplikatzen da; eszena ofizialetan aurrebista bakarrik, edo -eclipseOfiziala-rekin
    /// (Ionen onespenarekin) 1–3 urratsak, Lighting Settings ofizialak ukitu gabe.
    /// Teknika bakoitzak A10.0-n neurtutako kausa bat du:
    /// - Pasillo itzaliak (HodiArgia.Iluna): larrialdi-argi ahulak (4tik 1, 0,45), pasilloaren kolorearekin, denbora errealean kit-eko lanparak bezala.
    /// - Sala gorriak: betegarri neutro ahula (hornitua) gako-argi bakoitzaren ondoan (% 30), gorria nagusi puntu guztietan.
    /// - Sorgailuak: hornitutako argiak sorgailuen inguruan, bobinen emisio-kolorearekin (giro-argia emisioarekin koherente).
    /// - Ezarpenak: bankuaren Lighting Settings propioa, ofizialaren balioekin (16 texel/m, 2 errebote); esperimentuak aukerakoak.
    /// Aurrebista lehenetsita; -eclipseAplikatu: Undo talde bakarrean aplikatu eta gorde. Idenpotentea (izenez: A10_*).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string A10ArgiAurrizkia = "A10_";

        public static void BatchA10ArgiProba()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                bool aplikatu = Environment.GetCommandLineArgs().Contains("-eclipseAplikatu");
                bool ofiziala = !d.Karpeta.StartsWith(EszenaKarpeta + "Proba/", StringComparison.Ordinal);
                if (ofiziala && aplikatu && !Environment.GetCommandLineArgs().Contains("-eclipseOfiziala"))
                {
                    throw new InvalidOperationException($"Eszena ofiziala: aplikatzeko -eclipseOfiziala ere behar da (Ionen onespenarekin): {d.Bidea}");
                }
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                Transform argiak = SemeaBilatu(erroa.transform, "Argiak") ?? erroa.transform;
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: argiztapen-bankua ({(aplikatu ? "aplikatu" : "aurrebista")})", d.Bidea, d.Erroa);
                var lerroak = new List<string>();
                var aldaketak = new List<Action>();

                // 1) Pasilloak: Iluna → 4 sekziotik 1 piztu, intentsitatea 0,45, pasilloaren kolorea; denbora errealean, itzalik gabe (kit-eko lanparak bezala).
                //    Esperimentuak: -eclipseA10PasilloMixed (piztutako guztiak Mixed: A10.3-n zeharkako argiak ez du eraginik, pasilloak labetik kanpo daudelako)
                //    eta -eclipseA10PasilloItzalak (itzal leunak: itzalik gabeko argiek labean hormak zeharkatzen ez dituztela egiaztatzeko).
                LightShadows pasilloItzala = Environment.GetCommandLineArgs().Contains("-eclipseA10PasilloItzalak") ? LightShadows.Soft : LightShadows.None;
                LightmapBakeType pasilloModua = Environment.GetCommandLineArgs().Contains("-eclipseA10PasilloMixed") ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;
                int larrialdi = 0, mixed = 0;
                foreach (MailaLotura l in d.Loturak.Where(x => x.B != null))
                {
                    Transform pasilloa = geometria.Find($"Pasilloa_{l.A}_{l.B}");
                    if (pasilloa == null)
                    {
                        continue;
                    }

                    List<Light> lanparak = pasilloa.GetComponentsInChildren<Light>(true).Where(a => a.type == LightType.Point).ToList();
                    if (lanparak.Count == 0)
                    {
                        continue;
                    }

                    Bounds b = new Bounds(lanparak[0].transform.position, Vector3.zero);
                    lanparak.ForEach(a => b.Encapsulate(a.transform.position));
                    bool xArdatza = b.size.x >= b.size.z;
                    lanparak = lanparak.OrderBy(a => xArdatza ? a.transform.position.x : a.transform.position.z).ToList();
                    for (int i = 0; i < lanparak.Count; i++)
                    {
                        Light a = lanparak[i];
                        bool larrialdia = l.Argia == HodiArgia.Iluna && i % 4 == 1;
                        bool piztu = a.enabled || larrialdia;
                        if (!piztu)
                        {
                            continue;
                        }

                        float intentsitatea = larrialdia && !a.enabled ? 0.45f : a.intensity;
                        Color kolorea = larrialdia && !a.enabled ? l.Kolorea : a.color;
                        if (a.enabled && a.lightmapBakeType == pasilloModua && Mathf.Approximately(a.intensity, intentsitatea) && a.shadows == pasilloItzala)
                        {
                            continue;
                        }

                        larrialdi += larrialdia && !a.enabled ? 1 : 0;
                        mixed++;
                        lerroak.Add($"{TresnaLaguntzailea.Bidea(a.transform, erroa.transform)}: {(a.enabled ? "piztuta" : "larrialdia")} → {pasilloModua}, {intentsitatea:0.00}, kolorea {A10K(kolorea)}, itzala {pasilloItzala}");
                        aldaketak.Add(() =>
                        {
                            Undo.RecordObject(a, "A10 pasillo-argia");
                            a.enabled = true;
                            a.intensity = intentsitatea;
                            a.color = kolorea;
                            a.lightmapBakeType = pasilloModua;
                            a.shadows = pasilloItzala;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(a);
                        });
                    }
                }

                // 2) Sala gorriak: betegarri neutro ahula (4200 K) salako gako-argi bakoitzaren ondoan (10 cm beherago), haren % 30 eta tarte berarekin.
                //    Gako-argiaren banaketa jarraitzen du: puntu guztietan gorria nagusi (betegarria / gakoa = 0,3). Lehenago harrapatutako gako-argiak
                //    BatchA10ArgiHarrapatuak-ek askatzen ditu (exekutatu aurretik). Gainerako A10_Betegarria_* zaharrak kendu egiten dira.
                //    -eclipseA10BetegarririkEz (esperimentua): betegarririk gabe, teknika bakoitzaren eragina bereizteko.
                int betegarriak = 0;
                var nahiak = new HashSet<string>(StringComparer.Ordinal);
                bool betegarririkEz = Environment.GetCommandLineArgs().Contains("-eclipseA10BetegarririkEz");
                foreach (MailaGela g in d.Gelak.Where(x => !betegarririkEz && x.Kolorea.r >= 0.9f && x.Kolorea.g <= 0.3f))
                {
                    foreach (Light k in argiak.GetComponentsInChildren<Light>(false)
                                 .Where(l => l.enabled && (l.name.StartsWith($"Argia_{g.Izena}_", StringComparison.Ordinal) || l.name.StartsWith($"{A10ArgiAurrizkia}Argia_{g.Izena}_", StringComparison.Ordinal)))
                                 .OrderBy(l => l.name, StringComparer.Ordinal))
                    {
                        string izena = $"{A10ArgiAurrizkia}Betegarria_{k.name}";
                        nahiak.Add(izena);
                        float intentsitatea = k.intensity * 0.3f;
                        float tartea = k.range;
                        // 10 cm beherago: posizio berean dauden bi argi hornituk emaitza okerra ematen dute (A10.3, J6: gorria bikoiztuta).
                        Vector3 posizioa = k.transform.position + Vector3.down * 0.1f;
                        if (A10ArgiaBerdina(argiak.Find(izena), posizioa, intentsitatea, tartea))
                        {
                            continue;
                        }

                        betegarriak++;
                        lerroak.Add($"{izena}: {V(posizioa)}, 4200 K, {intentsitatea:0.00}, tartea {tartea:0.0} m (gako-argia {k.name}: {k.intensity:0.00}, {k.lightmapBakeType}, kolorea {A10K(k.color)})");
                        aldaketak.Add(() => A10ArgiaSortu(argiak, izena, posizioa, Mathf.CorrelatedColorTemperatureToRGB(4200f), intentsitatea, tartea));
                    }
                }

                foreach (Transform t in argiak.Cast<Transform>().Where(t => t.name.StartsWith($"{A10ArgiAurrizkia}Betegarria_", StringComparison.Ordinal) && !nahiak.Contains(t.name)).ToList())
                {
                    betegarriak++;
                    lerroak.Add($"{t.name}: kendu (gako-argiaren ondoko betegarriak ordezkatzen du)");
                    aldaketak.Add(() => Undo.DestroyObjectImmediate(t.gameObject));
                }

                // 3) Sorgailuak: bobinen inguruan hornitutako 4 argi, bobinen emisio-kolorearekin.
                int sorgailuArgiak = 0;
                var bobinak = geometria.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("PF_Bobina", StringComparison.Ordinal)).ToList();
                foreach (IGrouping<Vector2Int, MeshRenderer> sorgailua in bobinak.GroupBy(r => new Vector2Int(Mathf.RoundToInt(r.bounds.center.x * 2f), Mathf.RoundToInt(r.bounds.center.z * 2f))))
                {
                    Bounds bs = sorgailua.First().bounds;
                    foreach (MeshRenderer r in sorgailua)
                    {
                        bs.Encapsulate(r.bounds);
                    }

                    Material m = sorgailua.First().sharedMaterial;
                    Color emisioa = m != null && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : new Color(1f, 0.6f, 0.2f);
                    Color kolorea = emisioa.maxColorComponent > 0f ? emisioa / emisioa.maxColorComponent : emisioa;
                    float erradioa = Mathf.Max(bs.extents.x, bs.extents.z) + 0.35f;
                    for (int i = 0; i < 4; i++)
                    {
                        float angelua = (i + 0.5f) * Mathf.PI * 0.5f;
                        var posizioa = new Vector3(bs.center.x + Mathf.Cos(angelua) * erradioa, bs.center.y, bs.center.z + Mathf.Sin(angelua) * erradioa);
                        string izena = $"{A10ArgiAurrizkia}Sorgailua_{sorgailua.Key.x}_{sorgailua.Key.y}_{i}";
                        if (A10ArgiaBerdina(argiak.Find(izena), posizioa, 0.55f, 6.5f))
                        {
                            continue;
                        }

                        sorgailuArgiak++;
                        lerroak.Add($"{izena}: {V(posizioa)}, kolorea {A10K(kolorea)} (bobinaren emisioa), 0.55, tartea 6.5 m");
                        aldaketak.Add(() => A10ArgiaSortu(argiak, izena, posizioa, kolorea, 0.55f, 6.5f));
                    }
                }

                // 4) Ezarpenak (bankuan bakarrik): bankuaren Lighting Settings propioa (ofizialak ez dira ukitzen). Erreboteak: jatorrizkoak (2); A10.3-n 3 probatuta:
                //    gainazalak +% 1, salen SH +% 2, pasilloak +% 0 → ez da aldatzen (-eclipseA10Errebote N: esperimentua).
                string ezarpenBidea = $"{d.Karpeta}{d.Izena}_A10.lighting";
                LightingSettings ezarpenak = Lightmapping.TryGetLightingSettings(out LightingSettings unekoa) ? unekoa : null;
                float texel = float.Parse(A10Argumentua("-eclipseA10Texel", ezarpenak != null ? ezarpenak.lightmapResolution.ToString(System.Globalization.CultureInfo.InvariantCulture) : "16"), System.Globalization.CultureInfo.InvariantCulture);
                int errebote = int.Parse(A10Argumentua("-eclipseA10Errebote", ezarpenak != null ? ezarpenak.maxBounces.ToString(System.Globalization.CultureInfo.InvariantCulture) : "2"), System.Globalization.CultureInfo.InvariantCulture);
                // -eclipseA10ProbeBiderkatzailea N (esperimentua): probe-en lagin-biderkatzailea (A10.3: J1/J2 bidegurutzeetako probe-zarata).
                float biderkatzailea = float.Parse(A10Argumentua("-eclipseA10ProbeBiderkatzailea", ezarpenak != null ? ezarpenak.lightProbeSampleCountMultiplier.ToString(System.Globalization.CultureInfo.InvariantCulture) : "4"), System.Globalization.CultureInfo.InvariantCulture);
                // -eclipseA10ZeharkakoLaginak N (esperimentua): zeharkako laginak (A10.3: probe atipikoak, A9-n ere badaude).
                int zeharkakoak = int.Parse(A10Argumentua("-eclipseA10ZeharkakoLaginak", ezarpenak != null ? ezarpenak.indirectSampleCount.ToString(System.Globalization.CultureInfo.InvariantCulture) : "128"), System.Globalization.CultureInfo.InvariantCulture);
                bool ezarpenBerriak = !ofiziala && (ezarpenak == null || AssetDatabase.GetAssetPath(ezarpenak) != ezarpenBidea || ezarpenak.maxBounces != errebote || !Mathf.Approximately(ezarpenak.lightmapResolution, texel)
                                                    || !Mathf.Approximately(ezarpenak.lightProbeSampleCountMultiplier, biderkatzailea) || ezarpenak.indirectSampleCount != zeharkakoak);
                if (ezarpenBerriak)
                {
                    lerroak.Add($"Lighting Settings: {ezarpenBidea} ({(ezarpenak != null ? AssetDatabase.GetAssetPath(ezarpenak) : "ez dago")}-ren kopia), errebote {errebote}, {texel} texel/m, probe-biderkatzailea {biderkatzailea}, zeharkako laginak {zeharkakoak}");
                    aldaketak.Add(() =>
                    {
                        LightingSettings berria = AssetDatabase.LoadAssetAtPath<LightingSettings>(ezarpenBidea);
                        if (berria == null)
                        {
                            berria = ezarpenak != null ? UnityEngine.Object.Instantiate(ezarpenak) : new LightingSettings();
                            berria.name = Path.GetFileNameWithoutExtension(ezarpenBidea);
                            AssetDatabase.CreateAsset(berria, ezarpenBidea);
                        }

                        berria.maxBounces = errebote;
                        berria.lightProbeSampleCountMultiplier = biderkatzailea;
                        berria.indirectSampleCount = zeharkakoak;
                        berria.lightmapResolution = texel;
                        EditorUtility.SetDirty(berria);
                        Lightmapping.lightingSettings = berria;
                    });
                }

                informea.Lerroa($"- **Aldaketak:** pasilloetako lanparak ({pasilloModua}) {mixed} (horietatik larrialdi berriak {larrialdi}); sala gorrietako betegarriak {betegarriak}; sorgailuen argiak {sorgailuArgiak}; ezarpenak {(ezarpenBerriak ? "bai" : "ez")}");
                informea.Lerroa($"- **Fitxategiak:** {(aldaketak.Count > 0 ? $"{d.Bidea}{(ezarpenBerriak ? $", {ezarpenBidea}" : string.Empty)}" : "ezer ez")}");
                informea.Atala("Aldaketen zerrenda", lerroak);
                if (!aplikatu || aldaketak.Count == 0)
                {
                    informea.AmaituOndo(aplikatu ? "0 aldaketa (idenpotentea)" : $"aurrebista: {aldaketak.Count} aldaketa");
                    kodea = 0;
                }
                else
                {
                    Undo.SetCurrentGroupName("A10 argiztapen-bankua");
                    int taldea = Undo.GetCurrentGroup();
                    aldaketak.ForEach(x => x());
                    Undo.CollapseUndoOperations(taldea);
                    if (!EditorSceneManager.SaveScene(eszena))
                    {
                        throw new InvalidOperationException("Eszena ezin izan da gorde.");
                    }

                    AssetDatabase.SaveAssets();
                    informea.AmaituOndo($"{aldaketak.Count} aldaketa aplikatuta");
                    kodea = 0;
                }
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        /// <summary>
        /// ProbeJartzailea (goi-mailako probe-ak barne) eszena batean. Aurrebista lehenetsita (ez da gordetzen); -eclipseAplikatu: aplikatu eta gorde;
        /// eszena ofizialetan -eclipseOfiziala ere behar da. BatchMailaPrestatu-k beti aplikatzen du eta beste urrats batzuk ere egiten ditu.
        /// </summary>
        public static void BatchA10Probeak()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string[] argumentuak = Environment.GetCommandLineArgs();
                bool aplikatu = argumentuak.Contains("-eclipseAplikatu");
                bool ofiziala = !d.Karpeta.StartsWith(EszenaKarpeta + "Proba/", StringComparison.Ordinal);
                if (ofiziala && aplikatu && !argumentuak.Contains("-eclipseOfiziala"))
                {
                    throw new InvalidOperationException($"Eszena ofiziala: aplikatzeko -eclipseOfiziala ere behar da (Ionen onespenarekin): {d.Bidea}");
                }

                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                bool ondo = ProbeJartzailea.AurrebistaErroan(erroa);
                if (ondo && aplikatu)
                {
                    ondo = ProbeJartzailea.AplikatuErroan(erroa) && EditorSceneManager.SaveScene(eszena);
                }

                kodea = ondo ? 0 : 1;
                Debug.Log($"{A10Marka}_{(ondo ? "OK" : "ERROR")} {d.Izena}: probe-ak ({(aplikatu ? "aplikatu" : "aurrebista, ez da gorde")})");
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        private static bool A10ArgiaBerdina(Transform t, Vector3 posizioa, float intentsitatea, float tartea)
        {
            Light a = t != null ? t.GetComponent<Light>() : null;
            return a != null && (t.position - posizioa).sqrMagnitude < 1e-4f && Mathf.Abs(a.intensity - intentsitatea) < 1e-3f && Mathf.Abs(a.range - tartea) < 1e-3f
                   && a.lightmapBakeType == LightmapBakeType.Baked;
        }

        private static void A10ArgiaSortu(Transform gurasoa, string izena, Vector3 posizioa, Color kolorea, float intentsitatea, float tartea)
        {
            Transform badago = gurasoa.Find(izena);
            GameObject objektua = badago != null ? badago.gameObject : new GameObject(izena);
            if (badago == null)
            {
                Undo.RegisterCreatedObjectUndo(objektua, "A10 argia");
                objektua.transform.SetParent(gurasoa, true);
            }

            Light a = objektua.GetComponent<Light>();
            if (a == null)
            {
                a = Undo.AddComponent<Light>(objektua);
            }

            Undo.RecordObject(a, izena);
            Undo.RecordObject(objektua.transform, izena);
            objektua.transform.position = posizioa;
            a.type = LightType.Point;
            a.color = kolorea;
            a.intensity = intentsitatea;
            a.range = tartea;
            a.lightmapBakeType = LightmapBakeType.Baked;
            a.shadows = LightShadows.Soft;
        }
    }
}
