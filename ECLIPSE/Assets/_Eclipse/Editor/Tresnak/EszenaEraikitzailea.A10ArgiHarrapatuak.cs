using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.3: horma edo objektu baten barruan harrapatutako argi hornituak askatzea.
    /// Kausa (A10 auditoria, izpiak ikusten den geometriaren aurka): saletako argi-sareta (Mailak.cs, salaren 1/4 eta 3/4) barne-hormen
    /// sare-lerroan edo apalategi baten barruan geratzen da; argiaren izpien % 0–7 bakarrik ateratzen dira 0,5 m-tik harago eta hornitzean
    /// ez du ezer argitzen (M2 Mantentzea: hiru argi hormen barruan).
    /// Konponketa: kolorea, intentsitate osoa, tartea, modua eta itzala berdinak; posizioa bakarrik.
    /// - Horma mehe batean (bi aldeak libre): bi argitan banatu, alde bakoitzean bat, intentsitatearen erdiarekin (jatorrizkoa mugitu, kopia A10_*_B).
    /// - Bestela: desplazamendu txikieneko posizio librera mugitu, sala beraren barruan.
    /// Hornitutako argiak bakarrik (Baked, itzalarekin): ez dute exekuzioan ezer egiten, beraz ez dago script-erreferentziarik apurtzeko.
    /// Aurrebista lehenetsita; -eclipseAplikatu: Undo talde bakarrean. Eszena ofizialetan -eclipseOfiziala ere behar da. Idenpotentea.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const float A10IhesDistantzia = 0.5f;
        private const float A10Harrapatuta = 0.5f;
        private const float A10Askea = 0.9f;

        public static void BatchA10ArgiHarrapatuak()
        {
            int kodea = 1;
            Scene aurrebista = default;
            bool atzealdeak = Physics.queriesHitBackfaces;
            try
            {
                MailaDef d = BatchMailaLortu();
                string[] argumentuak = Environment.GetCommandLineArgs();
                bool aplikatu = argumentuak.Contains("-eclipseAplikatu");
                bool proba = d.Karpeta.StartsWith(EszenaKarpeta + "Proba/", StringComparison.Ordinal);
                if (aplikatu && !proba && !argumentuak.Contains("-eclipseOfiziala"))
                {
                    throw new InvalidOperationException($"Eszena ofiziala: aplikatzeko -eclipseOfiziala ere behar da (Ionen onespenarekin): {d.Bidea}");
                }

                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                var informea = new Informea(Tresna, A10Marka, $"{d.Izena}: argi harrapatuak ({(aplikatu ? "aplikatu" : "aurrebista")})", d.Bidea, d.Erroa);
                Dictionary<Collider, A10Malla> mallak = A10MallakSortu(eszena, out aurrebista);
                PhysicsScene fisika = aurrebista.GetPhysicsScene();
                Physics.queriesHitBackfaces = true;
                Vector3[] norabideak = A10Fibonacci(256);
                var jo = new RaycastHit[64];
                float Ihesa(Vector3 p, float tartea) => A10IzpiDistantziak(fisika, mallak, p, tartea, norabideak, jo, null).Count(x => x >= A10IhesDistantzia) / (float)norabideak.Length;

                List<BoxCollider> salak = erroa.GetComponentsInChildren<BoxCollider>(true).Where(k => k.name.StartsWith("Gela_", StringComparison.Ordinal)).ToList();
                var lerroak = new List<string>();
                var aldaketak = new List<Action>();
                int banatuak = 0, mugituak = 0, konpondugabeak = 0, aztertuak = 0;
                foreach (Light a in erroa.GetComponentsInChildren<Light>(false)
                             .Where(l => l.enabled && l.type != LightType.Directional && l.lightmapBakeType == LightmapBakeType.Baked && l.shadows != LightShadows.None)
                             .OrderBy(l => l.name, StringComparer.Ordinal))
                {
                    aztertuak++;
                    Vector3 p = a.transform.position;
                    float hasiera = Ihesa(p, a.range);
                    if (hasiera >= A10Harrapatuta)
                    {
                        continue;
                    }

                    string bidea = TresnaLaguntzailea.Bidea(a.transform, erroa.transform);
                    BoxCollider sala = salak.FirstOrDefault(k => k.bounds.Contains(p));
                    Bounds barrua = sala != null ? sala.bounds : new Bounds(p, Vector3.one * 8f);
                    barrua.Expand(-0.4f);
                    bool Barruan(Vector3 q) => barrua.Contains(q);

                    // 1) Horma mehea: bi aldeak libre 0,6 m-ra (X edo Z ardatzean).
                    Vector3? ardatza = null;
                    float onena = 0f;
                    foreach (Vector3 ar in new[] { Vector3.right, Vector3.forward })
                    {
                        Vector3 pa = p + ar * 0.6f, pb = p - ar * 0.6f;
                        if (!Barruan(pa) || !Barruan(pb))
                        {
                            continue;
                        }

                        float ia = Ihesa(pa, a.range), ib = Ihesa(pb, a.range);
                        if (ia >= A10Askea && ib >= A10Askea && Mathf.Min(ia, ib) > onena)
                        {
                            onena = Mathf.Min(ia, ib);
                            ardatza = ar;
                        }
                    }

                    if (ardatza.HasValue)
                    {
                        Vector3 pa = p + ardatza.Value * 0.6f, pb = p - ardatza.Value * 0.6f;
                        float erdia = a.intensity * 0.5f;
                        string kopiaIzena = $"{A10ArgiAurrizkia}{a.name}_B";
                        banatuak++;
                        lerroak.Add($"{bidea} {V(p)}: ihesa {hasiera:P0} → bitan banatu ({(ardatza.Value.x > 0f ? "X" : "Z")} ardatza, horma mehea): "
                                    + $"{V(pa)} eta {kopiaIzena} {V(pb)}, {erdia:0.00} bakoitza (guztira {a.intensity:0.00}); ihesa {onena:P0}");
                        aldaketak.Add(() =>
                        {
                            Undo.RecordObject(a.transform, "A10 argi harrapatua");
                            Undo.RecordObject(a, "A10 argi harrapatua");
                            a.transform.position = pa;
                            a.intensity = erdia;
                            var kopia = new GameObject(kopiaIzena);
                            Undo.RegisterCreatedObjectUndo(kopia, "A10 argi harrapatua");
                            kopia.transform.SetParent(a.transform.parent, false);
                            kopia.transform.position = pb;
                            Light b = Undo.AddComponent<Light>(kopia);
                            EditorUtility.CopySerialized(a, b);
                            GameObjectUtility.SetStaticEditorFlags(kopia, GameObjectUtility.GetStaticEditorFlags(a.gameObject));
                        });
                        continue;
                    }

                    // 2) Desplazamendu txikieneko posizio librea (gora eta 8 norabide horizontaletan), sala beraren barruan.
                    var hautagaiak = new List<Vector3>();
                    foreach (float h in new[] { 0f, 0.25f, 0.5f, -0.25f, -0.5f, -0.75f, -1f })
                    {
                        foreach (float r in new[] { 0f, 0.4f, 0.7f, 1f, 1.4f, 1.9f })
                        {
                            for (int i = 0; i < (r > 0f ? 8 : 1); i++)
                            {
                                float ang = i * Mathf.PI * 0.25f;
                                hautagaiak.Add(new Vector3(Mathf.Cos(ang) * r, h, Mathf.Sin(ang) * r));
                            }
                        }
                    }

                    Vector3? helburua = null;
                    float ihesaBerria = 0f;
                    foreach (Vector3 o in hautagaiak.Where(o => o != Vector3.zero).OrderBy(o => o.magnitude).ThenBy(o => -o.y))
                    {
                        Vector3 q = p + o;
                        if (!Barruan(q))
                        {
                            continue;
                        }

                        float iq = Ihesa(q, a.range);
                        if (iq >= A10Askea)
                        {
                            helburua = q;
                            ihesaBerria = iq;
                            break;
                        }
                    }

                    if (!helburua.HasValue)
                    {
                        konpondugabeak++;
                        lerroak.Add($"{bidea} {V(p)}: ihesa {hasiera:P0} → EZ DA KONPONDU (ez dago posizio librerik 1,9 m-ra): Ionek erabaki");
                        continue;
                    }

                    Vector3 berria = helburua.Value;
                    mugituak++;
                    lerroak.Add($"{bidea} {V(p)}: ihesa {hasiera:P0} → mugitu {V(berria)} ({(berria - p).magnitude:0.00} m); ihesa {ihesaBerria:P0}");
                    aldaketak.Add(() =>
                    {
                        Undo.RecordObject(a.transform, "A10 argi harrapatua");
                        a.transform.position = berria;
                    });
                }

                informea.Lerroa($"- **Aztertutako argi hornituak (itzalarekin):** {aztertuak}; harrapatuak (ihesa < {A10Harrapatuta:P0} {A10IhesDistantzia} m-ra): {banatuak + mugituak + konpondugabeak}");
                informea.Lerroa($"- **Ekintzak:** bitan banatuak {banatuak}; mugituak {mugituak}; konpondu gabeak {konpondugabeak}. Kolorea, intentsitate osoa, tartea, modua eta itzala ez dira aldatzen.");
                informea.Lerroa($"- **Fitxategiak:** {(aldaketak.Count > 0 ? d.Bidea : "ezer ez")}");
                informea.Atala("Argiak", lerroak);
                if (konpondugabeak > 0)
                {
                    Debug.LogWarning($"{A10Marka}_OHARRA {konpondugabeak} argi ez dira konpondu");
                }

                if (!aplikatu || aldaketak.Count == 0)
                {
                    informea.AmaituOndo(aplikatu ? "0 aldaketa (idenpotentea)" : $"aurrebista: {aldaketak.Count} aldaketa");
                    kodea = 0;
                }
                else
                {
                    Undo.SetCurrentGroupName("A10 argi harrapatuak");
                    int taldea = Undo.GetCurrentGroup();
                    aldaketak.ForEach(x => x());
                    Undo.CollapseUndoOperations(taldea);
                    if (!EditorSceneManager.SaveScene(eszena))
                    {
                        throw new InvalidOperationException("Eszena ezin izan da gorde.");
                    }

                    informea.AmaituOndo($"{aldaketak.Count} aldaketa aplikatuta");
                    kodea = 0;
                }
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }
            finally
            {
                Physics.queriesHitBackfaces = atzealdeak;
                if (aurrebista.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(aurrebista);
                }
            }

            EditorApplication.Exit(kodea);
        }

        /// <summary>
        /// A10.3 diagnostikoa (irakurtzeko bakarrik): puntu baten inguruko Light Probe-ak (erradioan) eta haien SH (luminantzia horizontala eta gora),
        /// eta interpolatutako SH sareta batean (1,2 m-ra). -eclipsePuntua x,y,z -eclipseErradioa r.
        /// </summary>
        public static void BatchA10ProbeDiagnostikoa()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                float[] k = A10Argumentua("-eclipsePuntua", "0,0,0").Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var puntua = new Vector3(k[0], k[1], k[2]);
                float erradioa = float.Parse(A10Argumentua("-eclipseErradioa", "4"), System.Globalization.CultureInfo.InvariantCulture);
                LightProbes lp = LightmapSettings.lightProbes;
                if (lp == null)
                {
                    throw new InvalidOperationException("Ez dago Light Probe-rik hornituta");
                }

                Vector3[] norabideak = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up };
                var emaitzak = new Color[norabideak.Length];
                float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                string Balioa(SphericalHarmonicsL2 sh)
                {
                    sh.Evaluate(norabideak, emaitzak);
                    float h = (Lum(emaitzak[0]) + Lum(emaitzak[1]) + Lum(emaitzak[2]) + Lum(emaitzak[3])) * 0.25f;
                    return $"horiz {h:0.000} · gora {Lum(emaitzak[4]):0.000}";
                }

                Debug.Log($"{A10Marka}_PROBEDIAG {d.Izena} {V(puntua)} r={erradioa}: {lp.count} probe guztira");
                for (int i = 0; i < lp.count; i++)
                {
                    if ((lp.positions[i] - puntua).magnitude <= erradioa)
                    {
                        Debug.Log($"{A10Marka}_PROBEDIAG probe {i} {V(lp.positions[i])}: {Balioa(lp.bakedProbes[i])}");
                    }
                }

                for (float dx = -1.5f; dx <= 1.51f; dx += 0.75f)
                {
                    for (float dz = -1.5f; dz <= 1.51f; dz += 0.75f)
                    {
                        Vector3 q = new Vector3(puntua.x + dx, puntua.y + 1.2f, puntua.z + dz);
                        LightProbes.GetInterpolatedProbe(q, null, out SphericalHarmonicsL2 sh);
                        Debug.Log($"{A10Marka}_PROBEDIAG sareta {V(q)}: {Balioa(sh)}");
                    }
                }

                Debug.Log($"{A10Marka}_OK probe-diagnostikoa");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        /// <summary>Esfera unitarioan uniformeki banatutako norabideak (Fibonacci).</summary>
        private static Vector3[] A10Fibonacci(int kopurua)
        {
            var norabideak = new Vector3[kopurua];
            float urrezkoa = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < kopurua; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / kopurua;
                float r = Mathf.Sqrt(1f - y * y);
                norabideak[i] = new Vector3(Mathf.Cos(urrezkoa * i) * r, y, Mathf.Sin(urrezkoa * i) * r);
            }

            return norabideak;
        }

        /// <summary>
        /// Puntu batetik norabide bakoitzean lehen oztoporainoko distantzia (gehienez <paramref name="tartea"/>), labean itzala egiten duten
        /// renderer-ak bakarrik kontuan hartuta (ContributeGI eta itzala botatzen dutenak). Deitzaileak Physics.queriesHitBackfaces aktibatu behar du.
        /// </summary>
        private static float[] A10IzpiDistantziak(PhysicsScene fisika, Dictionary<Collider, A10Malla> mallak, Vector3 p, float tartea, Vector3[] norabideak,
            RaycastHit[] jo, Dictionary<Renderer, int> blokeatzaileak)
        {
            var distantziak = new float[norabideak.Length];
            for (int i = 0; i < norabideak.Length; i++)
            {
                int n = fisika.Raycast(p, norabideak[i], jo, tartea, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float lehena = tartea;
                Renderer lehenR = null;
                for (int k = 0; k < n; k++)
                {
                    if (jo[k].distance >= lehena || !mallak.TryGetValue(jo[k].collider, out A10Malla m) || m.Renderer.shadowCastingMode == ShadowCastingMode.Off
                        || !GameObjectUtility.GetStaticEditorFlags(m.Renderer.gameObject).HasFlag(StaticEditorFlags.ContributeGI))
                    {
                        continue;
                    }

                    lehena = jo[k].distance;
                    lehenR = m.Renderer;
                }

                distantziak[i] = lehena;
                if (blokeatzaileak != null && lehenR != null && lehena < A10IhesDistantzia)
                {
                    blokeatzaileak[lehenR] = blokeatzaileak.TryGetValue(lehenR, out int z) ? z + 1 : 1;
                }
            }

            return distantziak;
        }
    }
}
