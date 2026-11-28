using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.4 (27/11, Ion-ek onartua): erorketa-babesak, sortzailearen pieza berberekin (PF_Barra).
    /// 1. Pasabideetako barandak: MailaDatuak-eko Barandak guztiak MailaBarandaPlanifikatu-rekin planifikatu eta eszenan falta diren piezak eta
    ///    kolisioak bakarrik gehitu (kokapen eta neurri berdineko pieza bat badago, saltatu: muturreko zutoin partekatuak ez dira bikoizten).
    ///    A10.4-n datuetan gehitutako tarteak: M2 Sorgailuak ipar-ekialdeko izkina (2,4 m) eta M1 LabNagusia begiratokia–eskailera (1,05 m).
    /// 2. Eskaileren eskubandak: alboko xaflak 0,35 m-koak dira eta jokalariaren kapsulak (stepOffset 0,3 + skinWidth 0,05) igo egiten ditu
    ///    albora mugitzean (Play-n egiaztatua: M1, M2, M3, 1,3–4,2 m-ko erorketak). Alde ireki bakoitzean: PF_Barra-zko eskubanda inklinatua
    ///    (goikoa 1,08 m, erdikoa 0,55 m, zutoinak ≤ 1,875 m) eta bi kolisio (malda eta azken maila). Horma ondoko aldeak saltatzen dira.
    ///    Plataformako barandaren muturreko zutoinera lotzen da (goian ez da zutoin berririk).
    /// Aurrebista lehenetsita; aplikatu: Undo talde bakarrean. Batch-ean (-eclipseAplikatu) eszena gordetzen da; Editorean ez (Ion-ek gordetzen du).
    /// Idenpotentea: bigarren exekuzioak 0 aldaketa. Jausteko kalterik ez; jokagarritasuna ez da aldatzen.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string A10BarandaMarka = "ECL_A10BARANDAK";
        private const string EskuBandaAurrizkia = "A10_EskuBanda";
        private const float A10Tolerantzia = 0.02f;

        [MenuItem("ECLIPSE/A10/Erorketa-babesak/Aurrebista (eszena irekia)")]
        private static void A10BarandakAurrebistaMenua() => Debug.Log(A10BarandakIrekian(false));

        [MenuItem("ECLIPSE/A10/Erorketa-babesak/Aplikatu (eszena irekia, gorde gabe)")]
        private static void A10BarandakAplikatuMenua() => Debug.Log(A10BarandakIrekian(true));

        /// <summary>Eszena irekiaren izenetik misioa (Mision01/02/03, ofiziala edo proba-kopia).</summary>
        private static string A10BarandakIrekian(bool aplikatu)
        {
            Scene eszena = SceneManager.GetActiveScene();
            foreach (KeyValuePair<string, Func<MailaDef>> m in Mailak)
            {
                MailaDef d = m.Value();
                if (eszena.name == d.Izena)
                {
                    return A10BarandakEditorean(m.Key, aplikatu, System.IO.Path.GetDirectoryName(eszena.path)?.Replace('\\', '/') + "/");
                }
            }

            return $"{A10BarandaMarka}_ERROR ireki misio bat (Mision01/02/03)";
        }

        /// <summary>Batchmode: -eclipseMaila 1|2|3 [-eclipseKarpeta ...] [-eclipseAplikatu].</summary>
        public static void BatchA10Barandak()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                bool aplikatu = Environment.GetCommandLineArgs().Contains("-eclipseAplikatu");
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                A10BarandakExekutatu(d, eszena, aplikatu, out int aldaketak, out bool ondo);
                if (ondo && aplikatu && aldaketak > 0 && !EditorSceneManager.SaveScene(eszena))
                {
                    throw new InvalidOperationException("Eszena ezin izan da gorde.");
                }

                kodea = ondo ? 0 : 1;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10BarandaMarka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        /// <summary>
        /// Editore irekian (Pipeline edo menua): eszena aktiboan, gorde GABE. <paramref name="karpeta"/>: proba-kopia baten karpeta
        /// (adib. Assets/_Eclipse/Eszenak/Proba/A10_4/), hutsik bada ofiziala. Itzultzen du: informearen laburpena.
        /// </summary>
        public static string A10BarandakEditorean(string maila, bool aplikatu, string karpeta = "")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return $"{A10BarandaMarka}_ERROR Play moduan ezin da exekutatu";
            }

            if (!Mailak.TryGetValue(maila, out Func<MailaDef> sortzailea))
            {
                return $"{A10BarandaMarka}_ERROR maila ezezaguna: {maila}";
            }

            MailaDef d = sortzailea();
            if (!string.IsNullOrEmpty(karpeta))
            {
                d.Karpeta = karpeta.TrimEnd('/') + "/";
            }

            Scene eszena = SceneManager.GetActiveScene();
            if (eszena.path != d.Bidea)
            {
                return $"{A10BarandaMarka}_ERROR eszena aktiboa {eszena.path} da; ireki {d.Bidea}";
            }

            return A10BarandakExekutatu(d, eszena, aplikatu, out _, out _);
        }

        private sealed class A10BarandaPieza
        {
            public string Kontainerra;
            public string Izena;
            public Vector3 Posizioa;
            public Quaternion Biraketa = Quaternion.identity;
            public Vector3 Eskala;
            public bool Kolisioa;
            public string Azalpena;
        }

        private static string A10BarandakExekutatu(MailaDef d, Scene eszena, bool aplikatu, out int aldaketak, out bool ondo)
        {
            aldaketak = 0;
            ondo = false;
            var informea = new Informea(Tresna, A10BarandaMarka, $"{d.Izena}: erorketa-babesak A10.4 ({(aplikatu ? "aplikatu" : "aurrebista")})", d.Bidea, d.Erroa);
            var plana = new Plana();
            Dictionary<string, Modulua> m = MailaModuluak(d, plana, false);
            Neurriak n = plana.Erroreak.Count == 0 ? NeurriakLortu(m, plana) : null;
            GameObject erroObjektua = eszena.GetRootGameObjects().FirstOrDefault(o => o.name == d.Erroa);
            if (n == null || erroObjektua == null || !m.TryGetValue(Barra, out Modulua barra))
            {
                informea.Atala("Erroreak", plana.Erroreak.Concat(new[] { erroObjektua == null ? $"{d.Erroa} ez dago eszenan" : "moduluak edo neurriak falta dira" }).ToList());
                informea.AmaituErrorearekin("ezin da planifikatu");
                return $"{A10BarandaMarka}_ERROR ezin da planifikatu";
            }

            // PF_Barra: kubo unitarioa, jatorria erdian eta erroa biratu/eskalatu gabe (bestela barra inklinatuak ez lirateke zuzenak).
            if (Quaternion.Angle(barra.ErroBiraketa, Quaternion.identity) > 0.05f || (barra.ErroEskala - Vector3.one).sqrMagnitude > 1e-6f
                || (barra.Kaxa.size - Vector3.one).sqrMagnitude > 1e-4f || barra.Kaxa.center.sqrMagnitude > 1e-4f)
            {
                informea.AmaituErrorearekin($"PF_Barra ez da kubo unitarioa (kaxa {barra.Kaxa}, biraketa {barra.ErroBiraketa.eulerAngles}, eskala {barra.ErroEskala})");
                return $"{A10BarandaMarka}_ERROR PF_Barra ez da kubo unitarioa";
            }

            Transform erroa = erroObjektua.transform;
            if (!A10Identitatea(erroa))
            {
                informea.AmaituErrorearekin($"{d.Erroa} ez dago jatorrian (posizioa, biraketa edo eskala): koordenatuak ez lirateke zuzenak");
                return $"{A10BarandaMarka}_ERROR erroa ez dago jatorrian";
            }

            Physics.SyncTransforms();
            var sortzeko = new List<A10BarandaPieza>();
            var eguneratzeko = new List<(Transform T, A10BarandaPieza P)>();
            var lerroak = new List<string>();

            // ---------- 1. Pasabideetako barandak (datuetakoak), falta diren piezak ----------
            var s = new SektorePlana { Izena = d.Erroa, Posizioa = Vector3.zero, Geometria = true };
            foreach (MailaBaranda b in d.Barandak)
            {
                MailaBarandaPlanifikatu(s, b, m, n, plana);
            }

            int bat = 0, falta = 0;
            foreach (Pieza p in s.Piezak)
            {
                Transform k = A10Kontainerra(erroa, p.Kontainerra);
                Vector3 zentroa = (k != null ? k.localToWorldMatrix : erroa.localToWorldMatrix).MultiplyPoint3x4(p.Helburua.center);
                if (k != null && A10PiezaBerdina(k, zentroa, p.Helburua.size))
                {
                    bat++;
                    continue;
                }

                falta++;
                sortzeko.Add(new A10BarandaPieza
                {
                    Kontainerra = p.Kontainerra, Posizioa = p.Posizioa, Biraketa = p.Biraketa, Eskala = p.Eskala,
                    Azalpena = $"baranda-pieza {A10V(zentroa)} neurria {A10V(p.Helburua.size)}",
                });
            }

            int kBat = 0, kFalta = 0;
            foreach (KolisioPlana kp in s.Kolisioak)
            {
                Transform k = A10Kontainerra(erroa, kp.Kontainerra);
                Vector3 zentroa = (k != null ? k.localToWorldMatrix : erroa.localToWorldMatrix).MultiplyPoint3x4(kp.Zentroa);
                if (k != null && A10KolisioBerdina(k, zentroa, kp.Tamaina))
                {
                    kBat++;
                    continue;
                }

                kFalta++;
                sortzeko.Add(new A10BarandaPieza
                {
                    Kontainerra = kp.Kontainerra, Posizioa = kp.Zentroa, Eskala = kp.Tamaina, Kolisioa = true,
                    Azalpena = $"baranda-kolisioa {A10V(zentroa)} neurria {A10V(kp.Tamaina)}",
                });
            }

            lerroak.Add($"Pasabideetako barandak: {d.Barandak.Length} tarte datuetan; piezak {bat} badaude / {falta} falta; kolisioak {kBat} badaude / {kFalta} falta");

            // ---------- 2. Eskaileren eskubandak ----------
            float c = n.Panela;
            for (int ei = 0; ei < d.Eskailerak.Length; ei++)
            {
                MailaEskailera e = d.Eskailerak[ei];
                float igoera = e.Y1 - e.Y0;
                int mailak = Mathf.CeilToInt(igoera / 0.2f);
                float maila = igoera / mailak;
                const float Sakonera = 0.3f;
                Vector3 dir = Norabidea(e.Alde);
                var goia = new Vector3(e.X * c, e.Y0, e.Z * c);
                Vector3 behekoErdia = goia - dir * ((mailak - 0.5f) * Sakonera); // 1. mailaren erdia
                string kontainerra = $"{Geometria}/{e.Sala}/{Propak}";
                string kKontainerra = $"{Geometria}/{e.Sala}/{Kolisioak}";
                foreach (int alde in new[] { -1, 1 })
                {
                    Vector3 albo = Vector3.Cross(Vector3.up, dir) * alde;
                    string izena = $"{EskuBandaAurrizkia}_E{ei}_{(alde < 0 ? "L" : "R")}";
                    Vector3 lerroa = albo * (e.Zabalera * 0.5f);
                    if (A10HormaAlboan(goia, dir, albo, e, mailak, maila, Sakonera, out string zergatia))
                    {
                        lerroak.Add($"{izena} ({e.Sala}, {e.Alde}): alde hau hormaren kontra ({zergatia}); ez da behar");
                        continue;
                    }

                    // Barra inklinatuak: 1. mailaren erditik plataformaren ertzera (goia), oinarri-lerroaren gainean 1,08 eta 0,55 m.
                    Vector3 a0 = behekoErdia + lerroa + Vector3.up * maila;
                    Vector3 a1 = goia + lerroa + Vector3.up * igoera;
                    Vector3 u = (a1 - a0).normalized;
                    float luzera = Vector3.Distance(a0, a1);
                    Quaternion q = Quaternion.LookRotation(u, Vector3.Cross(u, albo).normalized * Mathf.Sign(Vector3.Dot(Vector3.Cross(u, albo), Vector3.up)));
                    var piezak = new List<A10BarandaPieza>
                    {
                        new A10BarandaPieza { Izena = $"{izena}_Goikoa", Posizioa = (a0 + a1) * 0.5f + Vector3.up * 1.08f, Biraketa = q, Eskala = new Vector3(0.05f, 0.05f, luzera), Azalpena = "barra inklinatua 1,08 m" },
                        new A10BarandaPieza { Izena = $"{izena}_Erdikoa", Posizioa = (a0 + a1) * 0.5f + Vector3.up * 0.55f, Biraketa = q, Eskala = new Vector3(0.03f, 0.03f, luzera), Azalpena = "barra inklinatua 0,55 m" },
                    };

                    // Zutoinak: behean eta tarteka (≤ 1,875 m horizontalean), mailen erdian; goian plataformako barandaren zutoina dago.
                    float horiz = Vector3.Distance(new Vector3(a0.x, 0f, a0.z), new Vector3(a1.x, 0f, a1.z));
                    int tarteak = Mathf.Max(1, Mathf.CeilToInt(horiz / 1.875f));
                    for (int zi = 0; zi < tarteak; zi++)
                    {
                        float t = (float)zi / tarteak;
                        int mailaI = Mathf.Clamp(Mathf.RoundToInt(t * horiz / Sakonera), 0, mailak - 1); // 0 = 1. maila
                        Vector3 oina = behekoErdia + dir * (mailaI * Sakonera) + lerroa + Vector3.up * ((mailaI + 1) * maila);
                        float tBarra = Mathf.Clamp01(Vector3.Dot(oina - a0, u) / luzera);
                        float goiAltuera = Mathf.Lerp(a0.y, a1.y, tBarra) + 1.08f - oina.y;
                        piezak.Add(new A10BarandaPieza { Izena = $"{izena}_Zutoina{zi}", Posizioa = oina + Vector3.up * (goiAltuera * 0.5f), Eskala = new Vector3(0.05f, goiAltuera, 0.05f), Azalpena = $"zutoina {goiAltuera:0.00} m" });
                    }

                    foreach (A10BarandaPieza p in piezak)
                    {
                        p.Kontainerra = kontainerra;
                    }

                    // Kolisioak: malda osoa (oinarri-lerrotik 1,2 m bertikalki; ardatzarekiko perpendikularrean 1,2·cos θ) eta azken maila (laua).
                    float kosinua = Mathf.Sqrt(1f - u.y * u.y);
                    Vector3 perp = q * Vector3.up;
                    Vector3 maldaZentroa = (a0 + a1) * 0.5f + Vector3.up * 0.6f;
                    piezak.Add(new A10BarandaPieza
                    {
                        Kontainerra = kKontainerra, Izena = $"{izena}_KolisioaMalda", Posizioa = maldaZentroa, Biraketa = q,
                        Eskala = new Vector3(0.12f, 1.2f * kosinua, luzera), Kolisioa = true, Azalpena = $"kolisio inklinatua (perp {perp.y:0.00})",
                    });
                    Vector3 azkenaErdia = goia - dir * (Sakonera * 0.5f) + lerroa + Vector3.up * (igoera + 0.6f);
                    piezak.Add(new A10BarandaPieza
                    {
                        Kontainerra = kKontainerra, Izena = $"{izena}_KolisioaGoia", Posizioa = azkenaErdia,
                        Eskala = XArdatza(e.Alde) ? new Vector3(Sakonera, 1.2f, 0.12f) : new Vector3(0.12f, 1.2f, Sakonera), Kolisioa = true, Azalpena = "kolisioa azken mailan",
                    });

                    int berriak = 0, eguneratuak = 0;
                    foreach (A10BarandaPieza p in piezak)
                    {
                        Transform k = A10Kontainerra(erroa, p.Kontainerra);
                        Transform dagoena = k != null ? SemeaBilatu(k, p.Izena) : null;
                        if (dagoena == null)
                        {
                            sortzeko.Add(p);
                            berriak++;
                        }
                        else if (!A10TransformBerdina(dagoena, p))
                        {
                            eguneratzeko.Add((dagoena, p));
                            eguneratuak++;
                        }
                    }

                    lerroak.Add($"{izena} ({e.Sala}, {e.Alde}, {mailak} maila × {maila:0.000} m, zabalera {e.Zabalera:0.00}): {piezak.Count} objektu; sortzeko {berriak}, eguneratzeko {eguneratuak}; "
                                + $"behea {A10V(a0)}, goia {A10V(a1)}");
                }
            }

            // Izen berriak (pasabideetako piezak sortzailearen eredura: PF_Barra__NNN / Kolisioa__NNN, kontainerreko hurrengo zenbakia).
            var hurrengoak = new Dictionary<string, int>();
            foreach (A10BarandaPieza p in sortzeko.Where(p => p.Izena == null))
            {
                Transform k = A10Kontainerra(erroa, p.Kontainerra);
                string oinarria = p.Kolisioa ? KolisioIzena : barra.Izena;
                string gakoa = $"{p.Kontainerra}/{oinarria}";
                if (!hurrengoak.TryGetValue(gakoa, out int hurrengoa))
                {
                    hurrengoa = k == null ? 0 : k.Cast<Transform>().Select(t => t.name)
                        .Where(iz => iz.StartsWith(oinarria + "__", StringComparison.Ordinal) && int.TryParse(iz.Substring(oinarria.Length + 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                        .Select(iz => int.Parse(iz.Substring(oinarria.Length + 2), CultureInfo.InvariantCulture) + 1).DefaultIfEmpty(0).Max();
                }

                p.Izena = $"{oinarria}__{hurrengoa:000}";
                hurrengoak[gakoa] = hurrengoa + 1;
            }

            aldaketak = sortzeko.Count + eguneratzeko.Count;
            informea.Atala("Laburpena", lerroak);
            informea.Atala("Sortzeko", sortzeko.Select(p => $"{p.Kontainerra}/{p.Izena}: {p.Azalpena}").ToList());
            informea.Atala("Eguneratzeko", eguneratzeko.Select(x => $"{x.P.Kontainerra}/{x.P.Izena}: {x.P.Azalpena}").ToList());
            informea.Lerroa($"- **Aldaketak:** {aldaketak}; **fitxategia:** {(aldaketak > 0 ? d.Bidea : "ezer ez")}");
            if (!aplikatu || aldaketak == 0)
            {
                informea.AmaituOndo(aplikatu ? "0 aldaketa (idenpotentea)" : $"aurrebista: {aldaketak} aldaketa");
                ondo = true;
                return $"{A10BarandaMarka}_{(aplikatu ? "OK" : "AURREBISTA")} {d.Izena}: {aldaketak} aldaketa\n" + string.Join("\n", lerroak)
                       + "\n" + string.Join("\n", sortzeko.Select(p => $"+ {p.Kontainerra}/{p.Izena}: {p.Azalpena}"))
                       + "\n" + string.Join("\n", eguneratzeko.Select(x => $"~ {x.P.Kontainerra}/{x.P.Izena}: {x.P.Azalpena}"));
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName($"A10.4 erorketa-babesak {d.Izena}");
            int taldea = Undo.GetCurrentGroup();
            foreach (A10BarandaPieza p in sortzeko)
            {
                Transform k = A10Kontainerra(erroa, p.Kontainerra) ?? throw new InvalidOperationException($"Kontainerra falta da: {p.Kontainerra}");
                if (!A10Identitatea(k))
                {
                    throw new InvalidOperationException($"Kontainerra ez dago jatorrian: {p.Kontainerra}");
                }

                GameObject objektua;
                if (p.Kolisioa)
                {
                    objektua = new GameObject(p.Izena);
                    objektua.transform.SetParent(k, false);
                    objektua.AddComponent<BoxCollider>();
                    Undo.RegisterCreatedObjectUndo(objektua, p.Izena);
                }
                else
                {
                    objektua = (GameObject)PrefabUtility.InstantiatePrefab(barra.Prefab, eszena);
                    objektua.name = p.Izena;
                    objektua.transform.SetParent(k, false);
                    Undo.RegisterCreatedObjectUndo(objektua, p.Izena);
                }

                A10TransformEzarri(objektua.transform, p);
            }

            foreach ((Transform t, A10BarandaPieza p) in eguneratzeko)
            {
                Undo.RecordObject(t, p.Izena);
                BoxCollider kaxa = t.GetComponent<BoxCollider>();
                if (kaxa != null)
                {
                    Undo.RecordObject(kaxa, p.Izena);
                }

                A10TransformEzarri(t, p);
                if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
            }

            Undo.CollapseUndoOperations(taldea);
            informea.AmaituOndo($"{aldaketak} aldaketa aplikatuta{(EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode ? string.Empty : " (Editorean: eszena ez da gorde)")}");
            Debug.Log($"{A10BarandaMarka}_OK {d.Izena}: {aldaketak} aldaketa aplikatuta");
            ondo = true;
            return $"{A10BarandaMarka}_OK {d.Izena}: {aldaketak} aldaketa aplikatuta\n" + string.Join("\n", lerroak);
        }

        /// <summary>Kolisioa: BoxCollider-aren tamaina = Eskala, objektuaren eskala 1. Pieza bisuala: eskala zuzenean (kubo unitarioa).</summary>
        private static void A10TransformEzarri(Transform t, A10BarandaPieza p)
        {
            t.localPosition = p.Posizioa;
            t.localRotation = p.Biraketa;
            if (p.Kolisioa)
            {
                t.localScale = Vector3.one;
                BoxCollider kaxa = t.GetComponent<BoxCollider>();
                kaxa.center = Vector3.zero;
                kaxa.size = p.Eskala;
            }
            else
            {
                t.localScale = p.Eskala;
            }
        }

        private static bool A10TransformBerdina(Transform t, A10BarandaPieza p)
        {
            bool tr = (t.localPosition - p.Posizioa).sqrMagnitude < 1e-6f && Quaternion.Angle(t.localRotation, p.Biraketa) < 0.05f;
            if (p.Kolisioa)
            {
                BoxCollider kaxa = t.GetComponent<BoxCollider>();
                return tr && kaxa != null && (kaxa.size - p.Eskala).sqrMagnitude < 1e-6f && kaxa.center.sqrMagnitude < 1e-6f && (t.localScale - Vector3.one).sqrMagnitude < 1e-6f;
            }

            return tr && (t.localScale - p.Eskala).sqrMagnitude < 1e-6f;
        }

        /// <summary>Munduko jatorrian, biratu eta eskalatu gabe (kokapen lokalak = munduko koordenatuak).</summary>
        private static bool A10Identitatea(Transform t) =>
            t.position.sqrMagnitude < 1e-6f && Quaternion.Angle(t.rotation, Quaternion.identity) < 0.01f && (t.lossyScale - Vector3.one).sqrMagnitude < 1e-6f;

        private static Transform A10Kontainerra(Transform erroa, string bidea)
        {
            Transform t = erroa;
            foreach (string zatia in bidea.Split('/'))
            {
                t = t != null ? SemeaBilatu(t, zatia) : null;
            }

            return t;
        }

        /// <summary>Kontainerrean renderer-kaxa berdina duen pieza bat (zentroa eta neurria ±2 cm).</summary>
        private static bool A10PiezaBerdina(Transform kontainerra, Vector3 zentroa, Vector3 neurria)
        {
            foreach (Transform t in kontainerra)
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r != null && (r.bounds.center - zentroa).magnitude < A10Tolerantzia && (r.bounds.size - neurria).magnitude < A10Tolerantzia)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Kontainerrean munduko zentro eta neurri berdineko BoxCollider bat (±2 cm).</summary>
        private static bool A10KolisioBerdina(Transform kontainerra, Vector3 zentroa, Vector3 neurria)
        {
            foreach (BoxCollider b in kontainerra.GetComponentsInChildren<BoxCollider>(true))
            {
                if ((b.bounds.center - zentroa).magnitude < A10Tolerantzia && (b.bounds.size - neurria).magnitude < A10Tolerantzia)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Alde hau horma baten kontra dago: mailadiaren % 25, 50 eta 75ean, eskubandaren lekuan (ertzetik 0,1 m kanpora, mailaren gainetik
        /// 0,7–1,3 m) kolisio oztopatzaile bat dago (A10.2-ko kamera-kolisioak eta trigger-ak kanpo). Hiru puntuetan egon behar du.
        /// (Izpi batek ez du balio: horma lodiak mailadiaren ertza ere hartzen du eta izpia horma barrutik hasiko litzateke.)
        /// </summary>
        private static bool A10HormaAlboan(Vector3 goia, Vector3 dir, Vector3 albo, MailaEskailera e, int mailak, float maila, float sakonera, out string zergatia)
        {
            var jotakoak = new List<string>();
            foreach (float zatia in new[] { 0.25f, 0.5f, 0.75f })
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(zatia * mailak), 1, mailak);
                Vector3 zentroa = goia - dir * ((mailak - i + 0.5f) * sakonera) + albo * (e.Zabalera * 0.5f + 0.1f) + Vector3.up * (e.Y0 + i * maila + 1.0f - goia.y);
                Collider oztopoa = Physics.OverlapBox(zentroa, new Vector3(0.1f, 0.3f, 0.1f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .FirstOrDefault(k => !(k is MeshCollider mk && mk.excludeLayers.value == ~0) && !k.name.StartsWith(EskuBandaAurrizkia, StringComparison.Ordinal));
                if (oztopoa == null)
                {
                    zergatia = $"librea % {zatia * 100f:0}-ean";
                    return false;
                }

                jotakoak.Add(oztopoa.name);
            }

            zergatia = string.Join(", ", jotakoak.Distinct());
            return true;
        }

        private static string A10V(Vector3 v) => $"({v.x.ToString("0.00", CultureInfo.InvariantCulture)}, {v.y.ToString("0.00", CultureInfo.InvariantCulture)}, {v.z.ToString("0.00", CultureInfo.InvariantCulture)})";
    }
}
