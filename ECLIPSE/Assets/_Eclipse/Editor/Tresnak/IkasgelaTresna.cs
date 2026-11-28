using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Efektuak;
using Eclipse.Jokoa;
using Eclipse.Narratiba;
using Eclipse.Proba;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using P = Eclipse.EditorTresnak.AtrezzoPiezak;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: "2AG3 · Garapen Laborategia" ikasgelaren proba-bankua (Eszenak/Proba/A11/A11_Ikasgela.unity), aktibo propioekin bakarrik
    /// (kapturak baimenduta): gela industrial iluna eta sarbide-pasilloa, altzariak (AtrezzoPiezak-en eraikitzailearekin, Prefabak/A11),
    /// monitoreetako Java kodea eta arbela (munduko testu errealak), seinaleak (2AG3, 1AG3, Zerbitzarien Gela), irakasle fikziozkoa
    /// (Quaternius UAL manikia CC0, bata eta betaurrekoak, AC_Irakaslea: idatzi/hitz egin; NpcElkarrizketa eta IrakasleEtsaia),
    /// dokumentuak (DokumentuBilgarria), jokalaria (BorrokaProbaAbiarazlea: EMP eta katana), argiak denbora errealean eta NavMesh-a.
    /// Aurrebista / Aplikatu; idenpotentea (bertsio-marka eszenan: berdina bada, 0 aldaketa). Eszena irekita eta zikina badago, ez du ezer egiten.
    /// Marka: ECL_IKASGELA_OK / _ERROR.
    /// </summary>
    public static partial class IkasgelaTresna
    {
        private const string Tresna = "IkasgelaTresna";
        private const string Marka = "ECL_IKASGELA";
        internal const string Eszena = "Assets/_Eclipse/Eszenak/Proba/A11/A11_Ikasgela.unity";
        private const string NavMeshBidea = "Assets/_Eclipse/Eszenak/Proba/A11/A11_Ikasgela_NavMesh.asset";
        internal const string PiezaKarpeta = "Assets/_Eclipse/Prefabak/A11";
        internal const string DatuKarpeta = "Assets/_Eclipse/Datuak/A11";
        private const string Kontrolagailua = DatuKarpeta + "/AC_Irakaslea.controller";
        private const string Bertsioa = "A11_Ikasgela_v11";

        [MenuItem("ECLIPSE/A11/Ikasgela (2AG3): aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/A11/Ikasgela (2AG3): aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "2AG3 ikasgelaren proba-eszena sortu edo eguneratu (Eszenak/Proba/A11)?", "Aplikatu", "Utzi"))
            {
                Exekutatu(true);
            }
        }

        public static void BatchIkasgela() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        // ---------- Materialak eta piezak ----------

        private static Dictionary<string, Material> A11Materialak(bool aplikatu, List<string> aldaketak)
        {
            string k = DatuKarpeta + "/Materialak";
            if (aplikatu)
            {
                P.KarpetaZiurtatu(k);
            }

            Material L(string izena, Color kolorea, float metala, float leuntasuna, Color? emisioa = null) =>
                BorrokaTresna.LitMateriala(izena, kolorea, metala, leuntasuna, emisioa, aplikatu, aldaketak, k);

            return new Dictionary<string, Material>
            {
                ["a11_zorua"] = L("M_A11_Zorua", new Color(0.11f, 0.12f, 0.14f), 0.3f, 0.5f),
                ["a11_horma"] = L("M_A11_Horma", new Color(0.2f, 0.22f, 0.25f), 0.2f, 0.3f),
                ["a11_sabaia"] = L("M_A11_Sabaia", new Color(0.07f, 0.08f, 0.09f), 0.2f, 0.2f),
                ["a11_arbela"] = L("M_A11_Arbela", new Color(0.05f, 0.075f, 0.07f), 0f, 0.2f),
                ["a11_markoa"] = L("M_A11_Markoa", new Color(0.5f, 0.52f, 0.55f), 0.9f, 0.6f),
                ["a11_leihoa"] = L("M_A11_Leihoa", new Color(0.02f, 0.04f, 0.08f), 0f, 0.9f, new Color(0.04f, 0.09f, 0.18f) * 1.5f),
                ["a11_pantaila"] = L("M_A11_Pantaila", new Color(0.01f, 0.02f, 0.03f), 0f, 0.9f, new Color(0.01f, 0.03f, 0.05f)),
                ["a11_pantaila_ziana"] = L("M_A11_PantailaZiana", new Color(0.05f, 0.2f, 0.25f), 0f, 0.9f, new Color(0.25f, 0.85f, 1f) * 0.8f),
                ["a11_argi_zuria"] = L("M_A11_ArgiZuria", new Color(0.9f, 0.95f, 1f), 0f, 0.5f, new Color(0.9f, 0.95f, 1f) * 2.2f),
                ["a11_karpeta"] = L("M_A11_Karpeta", new Color(0.85f, 0.45f, 0.1f), 0f, 0.35f),
                ["a11_bata"] = L("M_A11_Bata", new Color(0.78f, 0.76f, 0.7f), 0f, 0.3f),
                ["a11_ilea"] = L("M_A11_Ilea", new Color(0.24f, 0.24f, 0.25f), 0f, 0.25f),
                ["a11_seinalea"] = L("M_A11_Seinalea", new Color(0.04f, 0.05f, 0.06f), 0.4f, 0.5f),
                ["a11_juntak"] = L("M_A11_Juntak", new Color(0.1f, 0.11f, 0.13f), 0.25f, 0.45f),
            };
        }

        private static List<P.PiezaDef> Piezak()
        {
            var l = new List<P.PiezaDef>();
            // Ikaslearen mahaia: erabiltzailea +Z aldean; bi monitore (pantaila iluna: kodea munduko testuan), teklatuak eta dorrea.
            var mahaia = new List<P.Zatia>
            {
                P.K(0, 0.745f, 0, 1.6f, 0.03f, 0.8f, "iluna"), P.K(0, 0.45f, -0.38f, 1.5f, 0.5f, 0.02f, "iluna"),
                P.K(0.55f, 0.24f, -0.15f, 0.2f, 0.45f, 0.42f, "iluna"), P.K(0.55f, 0.42f, 0.065f, 0.02f, 0.02f, 0.005f, "argi_ziana"),
            };
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    mahaia.Add(P.K(sx * 0.76f, 0.37f, sz * 0.36f, 0.05f, 0.74f, 0.05f, "altzairua"));
                }

                mahaia.Add(P.K(sx * 0.38f, 1.02f, -0.2f, 0.56f, 0.34f, 0.03f, "iluna"));
                mahaia.Add(P.Q(sx * 0.38f, 1.02f, -0.183f, 0.52f, 0.3f, "a11_pantaila"));
                mahaia.Add(P.K(sx * 0.38f, 0.82f, -0.22f, 0.06f, 0.14f, 0.06f, "iluna"));
                mahaia.Add(P.K(sx * 0.38f, 0.765f, -0.2f, 0.22f, 0.012f, 0.16f, "iluna"));
                mahaia.Add(P.Q(sx * 0.38f, 0.762f, 0.12f, 0.42f, 0.14f, "teklatua", true));
            }

            l.Add(new P.PiezaDef { Izena = "PF_A11_IkasMahaia", Sektorea = "A11", Oina = new Vector3(1.6f, 1.2f, 0.8f), Zatiak = mahaia.ToArray() });

            // Aulkia: eserlekua, bizkarra, zutabea eta oina (bost besoko izarra).
            var aulkia = new List<P.Zatia>
            {
                P.K(0, 0.47f, 0, 0.46f, 0.06f, 0.44f, "kautxua"), P.K(0, 0.84f, -0.21f, 0.44f, 0.55f, 0.05f, "kautxua", 8f),
                P.Z(0, 0.25f, 0, 0.05f, 0.42f, "altzairua"), P.K(0, 0.6f, -0.2f, 0.05f, 0.25f, 0.03f, "altzairua"),
            };
            for (int i = 0; i < 5; i++)
            {
                aulkia.Add(P.K(0, 0.04f, 0, 0.05f, 0.04f, 0.3f, "iluna", 0f, i * 72f));
            }

            l.Add(new P.PiezaDef { Izena = "PF_A11_Aulkia", Sektorea = "A11", Oina = new Vector3(0.6f, 1.1f, 0.6f), Zatiak = aulkia.ToArray() });

            // Zerbitzari-armairua: LED zerrendak aurrean (+Z).
            var zerbitzaria = new List<P.Zatia> { P.K(0, 1.0f, 0, 0.7f, 2.0f, 0.95f, "iluna"), P.K(0, 1.0f, 0.478f, 0.62f, 1.9f, 0.004f, "altzairua") };
            string[] ledak = { "argi_berdea", "argi_ziana", "argi_berdea", "argi_anbarra", "argi_berdea", "argi_ziana" };
            for (int i = 0; i < 12; i++)
            {
                float h = 0.25f + i * 0.14f;
                zerbitzaria.Add(P.K(0, h, 0.482f, 0.6f, 0.11f, 0.004f, "iluna"));
                zerbitzaria.Add(P.K(-0.24f, h, 0.486f, 0.06f, 0.012f, 0.004f, ledak[i % ledak.Length]));
                zerbitzaria.Add(P.K(-0.16f, h, 0.486f, 0.03f, 0.012f, 0.004f, ledak[(i + 2) % ledak.Length]));
            }

            l.Add(new P.PiezaDef { Izena = "PF_A11_Zerbitzaria", Sektorea = "A11", Oina = new Vector3(0.7f, 2.0f, 0.95f), Zatiak = zerbitzaria.ToArray() });

            // Arbela handia (6,4 × 2,3 m): gainazala, markoa eta erretilua (+Z aurrealdea).
            l.Add(new P.PiezaDef
            {
                Izena = "PF_A11_Arbela", Sektorea = "A11", Oina = new Vector3(6.6f, 2.9f, 0.2f),
                Zatiak = new[]
                {
                    P.K(0, 1.65f, 0, 6.4f, 2.3f, 0.04f, "a11_arbela"), P.K(0, 2.83f, 0.01f, 6.5f, 0.06f, 0.07f, "a11_markoa"),
                    P.K(0, 0.47f, 0.01f, 6.5f, 0.06f, 0.07f, "a11_markoa"), P.K(-3.22f, 1.65f, 0.01f, 0.06f, 2.42f, 0.07f, "a11_markoa"),
                    P.K(3.22f, 1.65f, 0.01f, 0.06f, 2.42f, 0.07f, "a11_markoa"), P.K(0, 0.5f, 0.07f, 6.2f, 0.03f, 0.1f, "a11_markoa"),
                    P.K(-1.4f, 0.53f, 0.08f, 0.12f, 0.02f, 0.02f, "zuria"), P.K(-1.1f, 0.53f, 0.08f, 0.1f, 0.02f, 0.02f, "argi_gorria"),
                },
            });

            // Irakaslearen mahaia: monitore bat (terminala: commit-aren loga) eta paperak.
            l.Add(new P.PiezaDef
            {
                Izena = "PF_A11_IrakasleMahaia", Sektorea = "A11", Oina = new Vector3(2.0f, 1.3f, 0.9f),
                Zatiak = new[]
                {
                    P.K(0, 0.76f, 0, 2.0f, 0.05f, 0.9f, "iluna"), P.K(0, 0.37f, -0.25f, 1.9f, 0.72f, 0.38f, "iluna"),
                    P.K(-0.94f, 0.37f, 0.38f, 0.06f, 0.72f, 0.06f, "altzairua"), P.K(0.94f, 0.37f, 0.38f, 0.06f, 0.72f, 0.06f, "altzairua"),
                    P.K(0.45f, 1.06f, -0.2f, 0.6f, 0.38f, 0.03f, "iluna"), P.Q(0.45f, 1.06f, -0.183f, 0.56f, 0.34f, "a11_pantaila"),
                    P.K(0.45f, 0.84f, -0.22f, 0.07f, 0.14f, 0.06f, "iluna"), P.Q(0.45f, 0.787f, 0.12f, 0.44f, 0.15f, "teklatua", true),
                    P.K(-0.5f, 0.79f, 0.05f, 0.32f, 0.02f, 0.24f, "zuria"), P.K(-0.46f, 0.805f, 0.08f, 0.3f, 0.01f, 0.22f, "a11_karpeta", 0f, 12f),
                    P.Z(-0.15f, 0.83f, 0.2f, 0.08f, 0.1f, "iluna"),
                },
            });

            l.Add(new P.PiezaDef
            {
                Izena = "PF_A11_Tableta", Sektorea = "A11", Oina = new Vector3(0.3f, 0.05f, 0.22f),
                Zatiak = new[] { P.K(0, 0.008f, 0, 0.26f, 0.012f, 0.19f, "iluna"), P.Q(0, 0.0145f, 0, 0.23f, 0.16f, "a11_pantaila_ziana", true) },
            });

            // Hormako panela (seinaleak eta kartelak): testua munduko canvas batean.
            l.Add(new P.PiezaDef
            {
                Izena = "PF_A11_SeinalePanela", Sektorea = "A11", Oina = new Vector3(2.6f, 0.6f, 0.08f),
                Zatiak = new[] { P.K(0, 0, 0, 2.6f, 0.6f, 0.06f, "a11_seinalea"), P.K(-1.27f, 0, 0.035f, 0.05f, 0.6f, 0.01f, "argi_anbarra") },
            });
            return l;
        }

        // ---------- Exekuzioa ----------

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Eszena, "2AG3 ikasgela (A11)");
            try
            {
                Scene unekoa = SceneManager.GetActiveScene();
                if (unekoa.isDirty || EditorApplication.isPlaying)
                {
                    throw new InvalidOperationException($"Uneko eszena zikina dago edo Play moduan: {unekoa.path}. Gorde edo baztertu lehenik.");
                }

                Dictionary<string, Material> mats = P.Materialak(aplikatu, aldaketak);
                foreach (KeyValuePair<string, Material> kv in A11Materialak(aplikatu, aldaketak))
                {
                    mats[kv.Key] = kv.Value;
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                    P.KarpetaZiurtatu(PiezaKarpeta);
                }

                var piezak = new Dictionary<string, GameObject>();
                foreach (P.PiezaDef def in Piezak())
                {
                    piezak[def.Izena] = P.AurrefabrikatuaSortu(def, mats, aplikatu, aldaketak, PiezaKarpeta);
                }

                AnimatorController ac = KontrolagailuaPrestatu(aplikatu, aldaketak);
                bool eszenaOndo = File.Exists(Eszena) && EszenakoBertsioa() == Bertsioa;
                if (eszenaOndo)
                {
                    egiaztapenak.Add($"{Eszena}: eguneratuta ({Bertsioa})");
                }
                else
                {
                    aldaketak.Add($"Eszena {(File.Exists(Eszena) ? "berreraikia" : "berria")}: {Eszena} ({Bertsioa})");
                    if (aplikatu)
                    {
                        string aurrekoa = unekoa.path;
                        egiaztapenak.AddRange(EszenaEraiki(piezak, mats, ac, string.Join(",", piezak.Keys)));
                        if (!string.IsNullOrEmpty(aurrekoa) && aurrekoa != Eszena && File.Exists(aurrekoa))
                        {
                            EditorSceneManager.OpenScene(aurrekoa, OpenSceneMode.Single);
                        }
                    }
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

        /// <summary>Eszenako bertsio-marka ("Bertsioa_..." objektuaren izena), eszena ireki gabe (irakurri bakarrik: m_Name lerroa).</summary>
        private static string EszenakoBertsioa()
        {
            const string Aurrizkia = "m_Name: Bertsioa_";
            string lerroa = File.ReadLines(Eszena).Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith(Aurrizkia, StringComparison.Ordinal));
            return lerroa?.Substring(Aurrizkia.Length);
        }

        private static AnimatorController KontrolagailuaPrestatu(bool aplikatu, List<string> aldaketak)
        {
            var def = new AnimKontrolDef
            {
                // A11.11: "Begira" (jokalaria hurbil: idazteari utzi eta besoak gurutzatuta begiratu) eta "Haserre" (alerta-nodoak: ezetz keinua).
                Parametroak = new[]
                {
                    ("HitzEgiten", AnimatorControllerParameterType.Bool), ("Eraldatu", AnimatorControllerParameterType.Trigger),
                    ("Begira", AnimatorControllerParameterType.Bool), ("Haserre", AnimatorControllerParameterType.Bool),
                },
                Geruzak = new[]
                {
                    new AnimGeruzaDef
                    {
                        Izena = "Oinarria", Lehenetsia = "Idatzi",
                        Egoerak = new[]
                        {
                            new AnimEgoeraDef { Izena = "Idatzi", Klipa = "Interact", Abiadura = 0.75f, Kokapena = new Vector3(300f, 0f) },
                            new AnimEgoeraDef { Izena = "Pentsatu", Klipa = "Idle_Loop", Kokapena = new Vector3(300f, 120f) },
                            new AnimEgoeraDef { Izena = "Hitz", Klipa = "Idle_Talking_Loop", Kokapena = new Vector3(560f, 60f) },
                            new AnimEgoeraDef { Izena = "Hitz_Haserre", Klipa = "Idle_No_Loop", Abiadura = 1.1f, Kokapena = new Vector3(560f, 180f) },
                            new AnimEgoeraDef { Izena = "Begira", Klipa = "Idle_FoldArms_Loop", Kokapena = new Vector3(300f, 240f) },
                            // A11.10: eraldaketa (IrakasleEtsaia, "Eraldatu" trigger-a): buruko min bat-batekoa → buruarekin ezetz (borrokan) →
                            // atzaparkadak → zonbi-jarrera, etsaia agertu arte (UAL1/UAL2, CC0). ≈ 3,4 s. Hit_Knockback ez: lurrera botatzen zuen
                            // eta hurrengo egoeran bat-batean zutitzen zen (kapturak).
                            new AnimEgoeraDef { Izena = "Eraldatu_Mina", Klipa = "Hit_Head", Abiadura = 0.8f, Kokapena = new Vector3(820f, -60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Ezetz", Klipa = "Idle_No_Loop", Abiadura = 1.5f, Kokapena = new Vector3(820f, 60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Atzaparrak", Klipa = "Zombie_Scratch", Abiadura = 1.1f, Kokapena = new Vector3(820f, 180f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Zain", Klipa = "Zombie_Idle_Loop", Kokapena = new Vector3(820f, 300f) },
                        },
                        Trantsizioak = new[]
                        {
                            new AnimTrantsizioDef { Nondik = "Idatzi", Nora = "Pentsatu", Irteera = 0.95f, Iraupena = 0.3f },
                            new AnimTrantsizioDef { Nondik = "Pentsatu", Nora = "Idatzi", Irteera = 1.6f, Iraupena = 0.3f },
                            new AnimTrantsizioDef { Nondik = "Idatzi", Nora = "Begira", Baldintzak = new[] { ("Begira", AnimatorConditionMode.If, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = "Pentsatu", Nora = "Begira", Baldintzak = new[] { ("Begira", AnimatorConditionMode.If, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = "Begira", Nora = "Idatzi", Baldintzak = new[] { ("Begira", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.4f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.25f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz_Haserre", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.If, 0f) }, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Hitz", Nora = "Idatzi", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.4f },
                            new AnimTrantsizioDef { Nondik = "Hitz_Haserre", Nora = "Idatzi", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.4f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Eraldatu_Mina", Baldintzak = new[] { ("Eraldatu", AnimatorConditionMode.If, 0f) }, Iraupena = 0.12f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Mina", Nora = "Eraldatu_Ezetz", Irteera = 0.9f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Ezetz", Nora = "Eraldatu_Atzaparrak", Irteera = 0.95f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Atzaparrak", Nora = "Eraldatu_Zain", Irteera = 0.95f, Iraupena = 0.2f },
                        },
                    },
                },
            };
            // A11.10: UAL1 + UAL2 (eraldaketaren klipak).
            Dictionary<string, AnimationClip> klipak = JokalariBisualTresna.UalKlipak();
            if (aplikatu)
            {
                P.KarpetaZiurtatu(DatuKarpeta);
            }

            if (AnimatorEraikitzailea.Egiaztatu(Kontrolagailua, def, k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
            {
                aldaketak.Add($"Animator Controller {(aplikatu ? "eraikia" : "eraikiko litzateke")}: {Kontrolagailua}");
            }

            return ac;
        }

        // ---------- Eszena ----------

        private static List<string> EszenaEraiki(Dictionary<string, GameObject> piezak, Dictionary<string, Material> m, AnimatorController ac, string piezaZerrenda)
        {
            var e = new List<string>();
            Scene eszena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.045f, 0.06f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.04f);
            RenderSettings.skybox = null;
            var erroa = new GameObject("Ikasgela_2AG3").transform;
            var marka = new GameObject($"Bertsioa_{Bertsioa}") { tag = "EditorOnly" };
            marka.transform.SetParent(erroa, false);

            // --- Geometria: zorua, sabaia, hormak (atea hegoaldean), sarbide-pasilloa eta leihoak (mendebaldean) ---
            Transform g = new GameObject("Geometria").transform;
            g.SetParent(erroa, false);
            Kutxa(g, "Zorua", new Vector3(7f, -0.05f, 3.3f), new Vector3(14.4f, 0.1f, 13.8f), m["a11_zorua"]);
            Kutxa(g, "Sabaia", new Vector3(7f, 3.65f, 3.3f), new Vector3(14.4f, 0.1f, 13.8f), m["a11_sabaia"]);
            Kutxa(g, "Horma_Iparra", new Vector3(7f, 1.8f, 10.1f), new Vector3(14.4f, 3.6f, 0.2f), m["a11_horma"]);
            Kutxa(g, "Horma_Ekialdea", new Vector3(14.1f, 1.8f, 5f), new Vector3(0.2f, 3.6f, 10.4f), m["a11_horma"]);
            Kutxa(g, "Horma_Mendebaldea", new Vector3(-0.1f, 1.8f, 5f), new Vector3(0.2f, 3.6f, 10.4f), m["a11_horma"]);
            Kutxa(g, "Horma_Hegoa_Ezk", new Vector3(0.7f, 1.8f, -0.1f), new Vector3(1.8f, 3.6f, 0.2f), m["a11_horma"]);
            Kutxa(g, "Horma_Hegoa_Esk", new Vector3(8.6f, 1.8f, -0.1f), new Vector3(11.2f, 3.6f, 0.2f), m["a11_horma"]);
            Kutxa(g, "Atalburua", new Vector3(2.3f, 3.0f, -0.1f), new Vector3(1.4f, 1.2f, 0.2f), m["a11_horma"]);
            Kutxa(g, "Pasilloa_Mendebaldea", new Vector3(0.9f, 1.8f, -1.8f), new Vector3(0.2f, 3.6f, 3.6f), m["a11_horma"]);
            Kutxa(g, "Pasilloa_Ekialdea", new Vector3(3.7f, 1.8f, -1.8f), new Vector3(0.2f, 3.6f, 3.6f), m["a11_horma"]);
            Kutxa(g, "Pasilloa_Hegoa", new Vector3(2.3f, 1.8f, -3.7f), new Vector3(3.0f, 3.6f, 0.2f), m["a11_horma"]);
            foreach (float z in new[] { 2.5f, 5f, 7.5f })
            {
                Kutxa(g, $"Leihoa_{z:0.0}", new Vector3(0.015f, 1.95f, z), new Vector3(0.02f, 1.6f, 1.9f), m["a11_leihoa"], false);
                Kutxa(g, $"Leihoa_{z:0.0}_Markoa_Goi", new Vector3(0.04f, 2.77f, z), new Vector3(0.06f, 0.06f, 2.0f), m["a11_markoa"], false);
                Kutxa(g, $"Leihoa_{z:0.0}_Markoa_Behe", new Vector3(0.04f, 1.13f, z), new Vector3(0.06f, 0.06f, 2.0f), m["a11_markoa"], false);
                Kutxa(g, $"Leihoa_{z:0.0}_Markoa_Erdi", new Vector3(0.04f, 1.95f, z), new Vector3(0.06f, 1.6f, 0.05f), m["a11_markoa"], false);
            }

            // --- Argiak (denbora errealean: banku honek ez du horneatzen) ---
            Transform a = new GameObject("Argiak").transform;
            a.SetParent(erroa, false);
            int n = 0;
            bool atrezzoa = AtrezzoaPrest;
            var lanparak = new List<Vector3>();
            foreach (float x in new[] { 3.5f, 7f, 10.5f })
            {
                foreach (float z in new[] { 3.5f, 6.8f })
                {
                    lanparak.Add(new Vector3(x, 0f, z));
                    if (!atrezzoa)
                    {
                        Kutxa(a, $"Lanpara_{n}", new Vector3(x, 3.58f, z), new Vector3(1.2f, 0.04f, 0.3f), m["a11_argi_zuria"], false);
                    }

                    Argia(a, $"Argia_{n}", new Vector3(x, 3.25f, z), Quaternion.identity, LightType.Point, new Color(0.82f, 0.9f, 1f), 1.6f, 7f,
                        Mathf.Approximately(x, 7f) ? LightShadows.Soft : LightShadows.None);
                    n++;
                }
            }

            if (atrezzoa)
            {
                // A11.11: Poly Haven-eko fluoreszenteak (4 hodi argi-puntu bakoitzeko) sabaiaren azpian.
                Fluoreszenteak(a, lanparak, 3.6f);
            }

            Argia(a, "Argia_Arbela", new Vector3(7f, 3.4f, 7.4f), Quaternion.LookRotation(new Vector3(7f, 1.6f, 10f) - new Vector3(7f, 3.4f, 7.4f)), LightType.Spot,
                new Color(0.9f, 0.95f, 1f), 7f, 7f, LightShadows.Soft, 75f);
            Light larrialdia = Argia(a, "Argia_Larrialdia", new Vector3(2.3f, 2.9f, 0.45f), Quaternion.identity, LightType.Point, new Color(1f, 0.12f, 0.08f), 1.4f, 5f, LightShadows.None);
            larrialdia.gameObject.AddComponent<ArgiPultsua>();
            Argia(a, "Argia_Pasilloa", new Vector3(2.3f, 3.2f, -2.0f), Quaternion.identity, LightType.Point, new Color(0.6f, 0.8f, 1f), 1.3f, 5f, LightShadows.None);
            Argia(a, "Argia_Leihoak", new Vector3(0.7f, 2.0f, 5f), Quaternion.identity, LightType.Point, new Color(0.4f, 0.55f, 1f), 0.7f, 6f, LightShadows.None);

            // --- A11 audioa: giro-iturri espazialak eta erreberberazio-guneak ---
            Transform soinuak = new GameObject("Soinuak").transform;
            soinuak.SetParent(erroa, false);
            foreach (float z in new[] { 2.2f, 3.1f, 6.7f, 7.6f })
            {
                Iturria(soinuak, $"Giroa_Zerbitzaria_{z:0.0}", new Vector3(13.3f, 1.0f, z), "Giro3D_Zerbitzaria", 0.55f, 1.2f, 9f);
            }

            foreach (float x in new[] { 3.5f, 7f, 10.5f })
            {
                Iturria(soinuak, $"Giroa_Fluoreszentea_{x:0.0}", new Vector3(x, 3.4f, 5.1f), "Giro3D_Fluoreszentea", 0.22f, 1f, 7f);
            }

            Iturria(soinuak, "Giroa_Alarma", new Vector3(2.3f, 2.9f, 0.45f), "Giro3D_Alarma", 0.32f, 1.5f, 12f);
            foreach (float z in new[] { 2.5f, 5f, 7.5f })
            {
                Iturria(soinuak, $"Giroa_Euria_{z:0.0}", new Vector3(0.3f, 2.0f, z), "Giro3D_Euria", 0.38f, 1.5f, 10f);
            }

            Erreberberazioa(soinuak, "Erreberberazioa_Ikasgela", new Vector3(7f, 1.8f, 5f), 6f, 9f, AudioReverbPreset.Room);
            Erreberberazioa(soinuak, "Erreberberazioa_Pasilloa", new Vector3(2.3f, 1.8f, -1.8f), 1.5f, 3f, AudioReverbPreset.Hallway);

            // --- Altzariak ---
            Transform alt = new GameObject("Altzariak").transform;
            alt.SetParent(erroa, false);
            GameObject arbelaObj = atrezzoa ? Jarri("IM_Arbela", alt, new Vector3(7f, 0f, 9.99f), new Vector3(0f, 180f, 0f))
                : Instantziatu(piezak["PF_A11_Arbela"], alt, new Vector3(7f, 0f, 9.98f), 180f);
            GameObject irakMahaia = null;
            GameObject irakMonitorea = null;
            if (atrezzoa)
            {
                (Transform irakTaldea, GameObject irakMon) = IrakasleGunea(alt, new Vector3(10.4f, 0f, 8.4f), 0f);
                irakMahaia = irakTaldea.gameObject;
                irakMonitorea = irakMon;
            }
            else
            {
                irakMahaia = Instantziatu(piezak["PF_A11_IrakasleMahaia"], alt, new Vector3(10.2f, 0f, 8.3f), 180f);
            }

            var ikasMahaiak = new List<GameObject>();
            string[] kodeak = atrezzoa ? PantailaTestuak() : JavaKodeak();
            int pantaila = 0;
            foreach (float z in new[] { 2.4f, 4.4f, 6.4f })
            {
                foreach (float x in new[] { 3.2f, 7f, 10.8f })
                {
                    if (atrezzoa)
                    {
                        // A11.11: lanpostu osoa (mahaia, monitoreak, teklatuak, saguak, dorreak, aulkiak eta kableak); ikasleak hegoaldean.
                        bool tabletaMahaia = Mathf.Approximately(x, 10.8f) && Mathf.Approximately(z, 4.4f);
                        ikasMahaiak.Add(IkasPostua(alt, $"Postua_{ikasMahaiak.Count}", new Vector3(x, 0f, z), 180f, kodeak, ref pantaila,
                            Mathf.RoundToInt(x * 10f + z * 100f), !tabletaMahaia && ((int)(x + z) % 2 == 0)).gameObject);
                        continue;
                    }

                    GameObject mahaia = Instantziatu(piezak["PF_A11_IkasMahaia"], alt, new Vector3(x, 0f, z), 180f);
                    ikasMahaiak.Add(mahaia);
                    Instantziatu(piezak["PF_A11_Aulkia"], alt, new Vector3(x - 0.38f, 0f, z - 0.72f), (x * 7f + z * 13f) % 24f - 12f);
                    Instantziatu(piezak["PF_A11_Aulkia"], alt, new Vector3(x + 0.38f, 0f, z - 0.72f), (x * 11f + z * 5f) % 24f - 12f);
                    // Monitoreak: mahaia 180° biratuta → pantailak hegoaldera (ikaslearengana); testua iparrerantz begiratuta irakurtzen da.
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        Vector3 p = new Vector3(x - sx * 0.38f, 1.02f, z + 0.183f - 0.004f);
                        MunduTestua(mahaia.transform, $"Kodea_{pantaila}", p, Quaternion.identity, new Vector2(0.5f, 0.28f), kodeak[pantaila % kodeak.Length], 18,
                            new Color(0.62f, 1f, 0.72f), TextAnchor.UpperLeft, 0.0007f);
                        pantaila++;
                    }
                }
            }

            if (atrezzoa)
            {
                // A11.11: zerbitzari-gunea (ekialdeko horma), sentsore-laborategiko mahaia eta apalategia (ipar-mendebaldea), sabaiko
                // aire-hodia, koadro elektrikoa eta etengailua (hegoaldeko horma), segurtasun-kamera, tresna-kutxa eta zoruko kable-babesak.
                ZerbitzariGunea(alt, new Vector3(13.49f, 0f, 2.7f), -90f, 3, true);
                ZerbitzariGunea(alt, new Vector3(13.49f, 0f, 6.9f), -90f, 2, false);
                SentsoreMahaia(alt, new Vector3(0.45f, 0f, 9.0f), 90f);
                Apalategia(alt, new Vector3(1.65f, 0f, 9.74f), 180f);
                AireHodia(alt, 0f, 14.4f, 1.15f, 3.6f);
                KoadroElektrikoa(alt, new Vector3(0.8f, 0f, 0f), 0f, 3.6f);
                Jarri("PF_PH_Etengailua", alt, new Vector3(1.42f, 1.05f, 0.0f), Vector3.zero);
                Jarri("PF_PH_Kamera", alt, new Vector3(13.7f, 3.3f, 9.7f), new Vector3(20f, -135f, 0f));
                Jarri("PF_PH_TresnaKutxa", alt, new Vector3(12.45f, 0f, 4.55f), new Vector3(0f, 35f, 0f));
                foreach (float zb in new[] { 3.06f, 5.06f, 7.06f })
                {
                    KableBabesak(alt, $"KableBabesak_{zb:0}", 2.4f, 12.9f, zb);
                }
            }
            else
            {
                foreach (float z in new[] { 2.2f, 3.1f, 6.7f, 7.6f })
                {
                    Instantziatu(piezak["PF_A11_Zerbitzaria"], alt, new Vector3(13.45f, 0f, z), -90f);
                }
            }

            // --- Testuak: arbela, seinaleak, kartelak ---
            Transform t = new GameObject("Testuak").transform;
            t.SetParent(erroa, false);
            if (atrezzoa)
            {
                ArbelaTestuakLokal(arbelaObj.transform);
            }
            else
            {
                ArbelaTestuak(t);
            }

            if (atrezzoa)
            {
                // A11.11: kartel fisikoak (plaka eta TMP testuak) testu flotagarrien ordez: goiburua arbelaren gainean, sarrera atearen gainean
                // (pasillora) eta pasilloko norabideak (1AG3 itxita, zerbitzariak).
                Color ziana = new Color(0.25f, 0.85f, 1f);
                Kartela(t, "Kartela_Goiburua", new Vector3(7f, 3.22f, 9.995f), 180f, 1f, "2AG3", "GARAPEN LABORATEGIA · PROTOCOL ZERO", "LAB1", ziana);
                Kartela(t, "Kartela_Sarrera", new Vector3(2.3f, 2.95f, -0.2f), 180f, 0.9f, "2AG3", "GARAPEN LABORATEGIA", "LAB1", ziana);
                Kartela(t, "Kartela_1AG3", new Vector3(1.0f, 2.2f, -1.6f), 90f, 0.75f, "◄  1AG3", "SISTEMAK ETA SAREAK · ZIGILATUTA", "ITSUA", ziana);
                Kartela(t, "Kartela_Zerbitzariak", new Vector3(3.6f, 2.2f, -1.6f), -90f, 0.75f, "ZERBITZARIAK  ►", "ZERBITZARIEN GELA", "ZERBITZARIAK", new Color(1f, 0.72f, 0.2f));
            }

            GameObject sarrera = atrezzoa ? null : Instantziatu(piezak["PF_A11_SeinalePanela"], t, new Vector3(2.3f, 2.75f, -0.24f), 180f);
            if (!atrezzoa)
            {
                MunduTestua(sarrera.transform, "Testua_Kodea", new Vector3(1.75f, 2.75f, -0.28f), Quaternion.identity, new Vector2(1.2f, 0.5f),
                    "<b>2AG3</b>", 110, new Color(0.93f, 0.97f, 1f), TextAnchor.MiddleCenter, 0.0035f);
                MunduTestua(sarrera.transform, "Testua_Izena", new Vector3(2.85f, 2.75f, -0.28f), Quaternion.identity, new Vector2(1.25f, 0.4f),
                    "GARAPEN\nLABORATEGIA", 50, new Color(0.62f, 0.7f, 0.75f), TextAnchor.MiddleLeft, 0.0035f);
                MunduTestua(t, "Seinalea_Barrua", new Vector3(7f, 3.18f, 9.98f), Quaternion.identity, new Vector2(6.4f, 0.4f),
                    "2AG3  ·  GARAPEN LABORATEGIA  ·  PROTOCOL ZERO", 64, new Color(0.25f, 0.85f, 1f), TextAnchor.MiddleCenter, 0.004f);
                // Pasilloko hormetako seinaleak: aurrealdea pasillora (mendebaldeko horma: +X; ekialdekoa: -X).
                MunduTestua(t, "Seinalea_1AG3", new Vector3(1.01f, 2.2f, -1.6f), Quaternion.Euler(0f, -90f, 0f), new Vector2(3.0f, 0.4f),
                    "◄  1AG3  ·  SISTEMAK ETA SAREAK", 54, new Color(1f, 0.72f, 0.2f), TextAnchor.MiddleCenter, 0.004f);
                MunduTestua(t, "Seinalea_Zerbitzariak", new Vector3(3.59f, 2.2f, -1.6f), Quaternion.Euler(0f, 90f, 0f), new Vector2(3.0f, 0.4f),
                    "ZERBITZARIEN GELA  ►", 54, new Color(1f, 0.72f, 0.2f), TextAnchor.MiddleCenter, 0.004f);

            }

            // --- Narratiba: dokumentuak ---
            Transform d = new GameObject("Narratiba").transform;
            d.SetParent(erroa, false);
            DokumentuDatuak Dok(string id) => AssetDatabase.LoadAssetAtPath<DokumentuDatuak>($"{NarratibaTresna.Karpeta}/DOK_{id}.asset")
                                                ?? throw new FileNotFoundException($"Ez dago DOK_{id}: exekutatu NarratibaTresna");
            const string CommitTestua = "<color=#FFB833>$ git log -1</color>\ncommit <b>7f3a9c1</b>\nEgilea: ikaslea07@2ag3\nData:   27/11 02:43\nMezua:  <color=#FF6B5A>konpondu</color>\n\n<color=#5E7380>[E] irakurri</color>";
            if (atrezzoa)
            {
                // A11.11: arauak iragarki-taulan (hegoaldeko horma, ordutegia eta commit-mezuen kartelekin); tableta lanpostuaren aurrealdean;
                // commit-terminala irakaslearen monitorean (irakaslearen aldetik irakurtzen da: mahaiaren eta arbelaren artean).
                IragarkiTaula(d, new Vector3(5.8f, 1.6f, 0f), 0f, m);
                Bilgarria(d, "Dok_Arauak", new Vector3(5.5f, 0.95f, 0.55f), Dok("dok_2ag3_arauak"), LedTxikia(d, new Vector3(6.3f, 1.18f, 0.035f), m["a11_pantaila_ziana"]));
                GameObject tableta = Instantziatu(piezak["PF_A11_Tableta"], d, new Vector3(10.8f, 0.752f, 4.1f), 196f);
                Bilgarria(d, "Dok_Esperimentua", new Vector3(10.8f, 0.8f, 4.1f), Dok("dok_esperimentua_004"), tableta.GetComponent<Renderer>());
                PantailaTestua(irakMonitorea, "Terminala_Commit", CommitTestua, 20);
                Vector3 bp = irakMahaia.transform.TransformPoint(new Vector3(0.45f, 0.95f, 0.78f));
                Bilgarria(d, "Dok_Commit", bp, Dok("dok_commit_0243"), LedTxikia(d, irakMahaia.transform.TransformPoint(new Vector3(0.75f, 0.8f, -0.05f)), m["a11_pantaila_ziana"]));
            }
            else
            {
                GameObject kartela = Instantziatu(piezak["PF_A11_SeinalePanela"], d, new Vector3(4.6f, 1.65f, 0.04f), 0f);
                kartela.transform.localScale = new Vector3(0.42f, 1.9f, 1f);
                MunduTestua(d, "Kartela_Arauak", new Vector3(4.6f, 1.65f, 0.08f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.0f, 1.08f),
                    "<b><color=#40D9FF>2AG3 · ARAUAK</color></b>\n\n1. Iruzkinik gabeko koderik ez.\n2. Javadoc-a derrigorrezkoa.\n3. Testak commit aurretik.\n"
                    + "4. Erreaktorea: irakaslearen baimenarekin.\n5. «konpondu» ez da commit-mezu bat.", 34, new Color(0.88f, 0.94f, 1f), TextAnchor.UpperLeft, 0.0018f);
                Bilgarria(d, "Dok_Arauak", new Vector3(4.6f, 1.2f, 0.25f), Dok("dok_2ag3_arauak"), LedTxikia(d, new Vector3(5.0f, 1.08f, 0.09f), m["a11_pantaila_ziana"]));
                GameObject tableta = Instantziatu(piezak["PF_A11_Tableta"], d, new Vector3(10.55f, 0.76f, 4.25f), 23f);
                Bilgarria(d, "Dok_Esperimentua", new Vector3(10.55f, 0.8f, 4.25f), Dok("dok_esperimentua_004"), tableta.GetComponent<Renderer>());
                Vector3 terminala = new Vector3(10.2f - 0.45f, 1.06f, 8.3f + 0.183f + 0.004f);
                MunduTestua(irakMahaia.transform, "Terminala_Commit", new Vector3(terminala.x, terminala.y, terminala.z - 0.008f), Quaternion.identity, new Vector2(0.54f, 0.32f),
                    CommitTestua, 20, new Color(0.62f, 1f, 0.72f), TextAnchor.UpperLeft, 0.0007f);
                Bilgarria(d, "Dok_Commit", new Vector3(9.75f, 0.9f, 7.7f), Dok("dok_commit_0243"), LedTxikia(d, new Vector3(10.6f, 0.86f, 8.0f), m["a11_pantaila_ziana"]));
            }
            // Pasilloko larrialdi-terminala (hormako pantaila): sistemaren ahotsa euskaraz (A11 audioa).
            Kutxa(d, "Terminala_Larrialdia", new Vector3(3.56f, 1.55f, -2.4f), new Vector3(0.06f, 0.5f, 0.8f), m["iluna"]);
            MunduTestua(d, "Terminala_Larrialdia_Testua", new Vector3(3.525f, 1.55f, -2.4f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.74f, 0.44f),
                "<color=#FF6B5A><b>LARRIALDIA</b></color>\n1. SEKTOREA\n\n<color=#FFB833>TRANSMISIOA (1)</color>\n<color=#5E7380>[E] entzun</color>", 46,
                new Color(0.88f, 0.94f, 1f), TextAnchor.MiddleCenter, 0.0012f);
            Bilgarria(d, "Dok_Larrialdia", new Vector3(3.2f, 1.2f, -2.4f), Dok("dok_larrialdia"), LedTxikia(d, new Vector3(3.52f, 1.25f, -2.0f), m["a11_pantaila_ziana"]));

            // --- Irakaslea ---
            GameObject irakaslea = IrakasleaSortu(d, ac, m, piezak["PF_A11_Tableta"], Dok("dok_irakaslea_kodea"));
            e.Add($"Irakaslea: {irakaslea.transform.position} ({NarratibaEdukia.IrakasleIzena})");

            // --- Jokalaria ---
            var spawn = new GameObject("Spawn").transform;
            spawn.SetParent(erroa, false);
            spawn.SetPositionAndRotation(new Vector3(2.3f, 0.05f, -2.7f), Quaternion.identity);
            var abiarazlea = new GameObject("Abiarazlea").AddComponent<BorrokaProbaAbiarazlea>();
            abiarazlea.transform.SetParent(erroa, false);
            var so = new SerializedObject(abiarazlea);
            so.FindProperty("_spawn").objectReferenceValue = spawn;
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- NavMesh (etsai eraldatuarentzat) ---
            var nabigazioa = new GameObject("Nabigazioa");
            nabigazioa.transform.SetParent(erroa, false);
            var gainazala = nabigazioa.AddComponent<NavMeshSurface>();
            gainazala.collectObjects = CollectObjects.All;
            gainazala.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            gainazala.layerMask = ~(1 << 2);
            gainazala.BuildNavMesh();
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshBidea) != null)
            {
                AssetDatabase.DeleteAsset(NavMeshBidea);
            }

            P.KarpetaZiurtatu(Path.GetDirectoryName(Eszena).Replace('\\', '/'));
            AssetDatabase.CreateAsset(gainazala.navMeshData, NavMeshBidea);
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            e.Add($"NavMesh: {tri.indices.Length / 3} triangelu");
            e.Add($"Altzariak: {ikasMahaiak.Count} mahai, {pantaila} monitore kodearekin, 4 zerbitzari; dokumentuak 3 (+1 irakaslearen saria)");
            if (!EditorSceneManager.SaveScene(eszena, Eszena))
            {
                throw new IOException($"Ezin izan da gorde {Eszena}");
            }

            e.Add($"Eszena gordeta: {Eszena}");
            return e;
        }

        private static GameObject IrakasleaSortu(Transform gurasoa, AnimatorController ac, Dictionary<string, Material> m, GameObject sariAurrefab, DokumentuDatuak saria)
        {
            var erroa = new GameObject("Irakaslea_Iruzkieta");
            erroa.transform.SetParent(gurasoa, false);
            erroa.transform.SetPositionAndRotation(new Vector3(7f, 0f, 8.85f), Quaternion.identity);
            var kapsula = erroa.AddComponent<CapsuleCollider>();
            kapsula.center = new Vector3(0f, 0.9f, 0f);
            kapsula.height = 1.8f;
            kapsula.radius = 0.3f;
            var eredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JokalariBisualTresna.Ual), erroa.scene);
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
                r.sharedMaterials = r.sharedMaterials.Length == 2 ? new[] { m["a11_bata"], m["a11_juntak"] } : Enumerable.Repeat(m["a11_bata"], r.sharedMaterials.Length).ToArray();
            }

            // Osagarriak (hezurrei lotuta, atseden-posean kokatuta): betaurrekoak, ilea, txartela eta bataren beheko zatia.
            Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
            Transform aldaka = an.GetBoneTransform(HumanBodyBones.Hips);
            Transform bularra = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            Vector3 aurrera = erroa.transform.forward;
            Vector3 eskuina = erroa.transform.right;
            if (burua != null)
            {
                Vector3 begiak = burua.position + Vector3.up * 0.075f + aurrera * 0.105f;
                foreach (float s in new[] { -1f, 1f })
                {
                    Osagarria(burua, $"Betaurrekoa_{(s < 0 ? "E" : "Es")}", PrimitiveType.Cube, begiak + eskuina * (s * 0.036f), new Vector3(0.052f, 0.032f, 0.008f), m["iluna"]);
                }

                Osagarria(burua, "Betaurrekoak_Zubia", PrimitiveType.Cube, begiak, new Vector3(0.022f, 0.006f, 0.006f), m["iluna"]);
                Osagarria(burua, "Ilea", PrimitiveType.Sphere, burua.position + Vector3.up * 0.13f - aurrera * 0.025f, new Vector3(0.2f, 0.12f, 0.22f), m["a11_ilea"]);
            }

            if (bularra != null)
            {
                Osagarria(bularra, "Txartela", PrimitiveType.Cube, bularra.position + aurrera * 0.13f + eskuina * 0.08f, new Vector3(0.05f, 0.07f, 0.006f), m["a11_pantaila_ziana"]);
            }

            var npc = erroa.AddComponent<NpcElkarrizketa>();
            npc.Konfiguratu(AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_irakaslea_1.asset"), NarratibaEdukia.IrakasleIzena, burua, 2.6f,
                "irakaslea_etsai", AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_irakaslea_2.asset"), "irakaslea_lagun");
            // Bizitza: 360 (3 konbo osoren bat; buruzagi txikia). Oreka-parametroa: Ion-ek doitzeko.
            erroa.AddComponent<IrakasleEtsaia>().Konfiguratu(saria, sariAurrefab, 360f);
            // A11.11: hurbiltzean idazteari utzi eta jokalariari begiratu (marmarrarekin).
            erroa.AddComponent<IrakasleJarrera>();
            return erroa;
        }

        private static void Osagarria(Transform hezurra, string izena, PrimitiveType mota, Vector3 lekua, Vector3 eskala, Material materiala)
        {
            GameObject o = GameObject.CreatePrimitive(mota);
            o.name = izena;
            UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.position = lekua;
            o.transform.rotation = hezurra.root.rotation;
            o.transform.localScale = eskala;
            o.transform.SetParent(hezurra, true);
            o.GetComponent<Renderer>().sharedMaterial = materiala;
        }

        // ---------- Laguntzaileak ----------

        private static GameObject Kutxa(Transform gurasoa, string izena, Vector3 lekua, Vector3 tamaina, Material materiala, bool kolisioa = true)
        {
            GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = izena;
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = lekua;
            o.transform.localScale = tamaina;
            o.GetComponent<Renderer>().sharedMaterial = materiala;
            if (!kolisioa)
            {
                UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            }

            GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return o;
        }

        private static void Iturria(Transform gurasoa, string izena, Vector3 lekua, string klipa, float bolumena, float gutxienekoa, float gehienekoa)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.position = lekua;
            o.AddComponent<GiroIturria>().Konfiguratu("Audioa/A11/Giro3D/" + klipa, bolumena, gutxienekoa, gehienekoa);
        }

        private static void Erreberberazioa(Transform gurasoa, string izena, Vector3 lekua, float gutxienekoa, float gehienekoa, AudioReverbPreset aurrezarpena)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.position = lekua;
            var gunea = o.AddComponent<AudioReverbZone>();
            gunea.minDistance = gutxienekoa;
            gunea.maxDistance = gehienekoa;
            gunea.reverbPreset = aurrezarpena;
        }

        private static Light Argia(Transform gurasoa, string izena, Vector3 lekua, Quaternion bira, LightType mota, Color kolorea, float intentsitatea, float tartea,
            LightShadows itzalak, float angelua = 60f)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.SetPositionAndRotation(lekua, bira);
            var l = o.AddComponent<Light>();
            l.type = mota;
            l.color = kolorea;
            l.intensity = intentsitatea;
            l.range = tartea;
            l.shadows = itzalak;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            if (mota == LightType.Spot)
            {
                l.spotAngle = angelua;
                l.innerSpotAngle = angelua * 0.55f;
            }

            return l;
        }

        private static GameObject Instantziatu(GameObject aurrefab, Transform gurasoa, Vector3 lekua, float yaw)
        {
            if (aurrefab == null)
            {
                throw new InvalidOperationException("Pieza falta da (aurrebistan bakarrik gerta daiteke)");
            }

            var o = (GameObject)PrefabUtility.InstantiatePrefab(aurrefab, gurasoa.gameObject.scene);
            o.transform.SetParent(gurasoa, false);
            o.transform.SetPositionAndRotation(lekua, Quaternion.Euler(0f, yaw, 0f));
            return o;
        }

        private static Renderer LedTxikia(Transform gurasoa, Vector3 lekua, Material materiala) =>
            Kutxa(gurasoa, "Adierazlea", lekua, new Vector3(0.05f, 0.02f, 0.01f), materiala, false).GetComponent<Renderer>();

        private static void Bilgarria(Transform gurasoa, string izena, Vector3 lekua, DokumentuDatuak dok, Renderer adierazlea)
        {
            var o = new GameObject(izena);
            o.transform.SetParent(gurasoa, false);
            o.transform.position = lekua;
            o.AddComponent<DokumentuBilgarria>().Konfiguratu(dok, adierazlea, 1.9f);
        }

        /// <summary>Munduko testua (canvas argigabea, LegacyRuntime letra-tipoa): pantailak, arbela eta seinaleak. Aurrealdea +Z-rantz begiratuta irakurtzen da.</summary>
        private static Text MunduTestua(Transform gurasoa, string izena, Vector3 lekua, Quaternion bira, Vector2 tamainaM, string testua, int letra, Color kolorea,
            TextAnchor lerrokatzea, float pixelM)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, true);
            var oihala = o.AddComponent<Canvas>();
            oihala.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)o.transform;
            rt.sizeDelta = tamainaM / pixelM;
            rt.SetPositionAndRotation(lekua, bira);
            rt.localScale = Vector3.one * pixelM;
            if (o.transform.parent != null)
            {
                Vector3 s = o.transform.parent.lossyScale;
                rt.localScale = new Vector3(pixelM / s.x, pixelM / s.y, pixelM / s.z);
            }

            var to = new GameObject("Testua", typeof(RectTransform));
            to.transform.SetParent(o.transform, false);
            var trt = (RectTransform)to.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var t = to.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = letra;
            t.color = kolorea;
            t.alignment = lerrokatzea;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            // v2: tamaina automatikoa (sartzen ez bada, txikiagoa): Truncate-k testu osoa ezkutatzen zuen (kapturak, 27/11).
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = letra;
            t.raycastTarget = false;
            t.text = testua;
            return t;
        }

        private static void ArbelaTestuak(Transform t)
        {
            Color klera = new Color(0.9f, 0.93f, 0.9f);
            const float Z = 9.955f;
            MunduTestua(t, "Arbela_Izenburua", new Vector3(7f, 2.58f, Z), Quaternion.identity, new Vector2(5.8f, 0.42f),
                "P R O T O C O L   Z E R O", 120, new Color(0.25f, 0.85f, 1f), TextAnchor.MiddleCenter, 0.0028f);
            MunduTestua(t, "Arbela_Kodea", new Vector3(5.3f, 1.62f, Z), Quaternion.identity, new Vector2(2.75f, 1.7f),
                "<color=#FFB833>public void</color> abiaraziErreaktorea() {\n   <color=#FFB833>if</color> (t > MUGA && <color=#FF6B5A>!esperimentuaMartxan</color>)   <color=#FF6B5A><b>← ???</b></color>\n"
                + "       protokoloZero.aktibatu();\n   nukleoa.potentzia(1.4);\n}\n\n<color=#FF6B5A><b>// NON DAGO IRUZKINA ???</b></color>\n<color=#7FBF7F>/** Javadoc: zer, zergatik, nork */</color>",
                64, klera, TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(t, "Arbela_Diagrama", new Vector3(8.6f, 1.98f, Z), Quaternion.identity, new Vector2(2.7f, 0.95f),
                "[ NUKLEOA ] ──► [ SORGAILUAK ] ──► [ SAREA ]\n      │                                                  ▲\n"
                + "      └──── <color=#FF6B5A>esperimentua (2AG3)</color> ────┘", 52, klera, TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(t, "Arbela_Formulak", new Vector3(8.6f, 1.12f, Z), Quaternion.identity, new Vector2(1.9f, 0.8f),
                "P(t) = P0 · e^(λt)\nΔT > MUGA  =>  PZ.aktibatu()\nλ = ln2 / T½      Q = m·c·ΔT", 58, new Color(1f, 0.92f, 0.6f), TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(t, "Arbela_Abisua", new Vector3(8.9f, 0.78f, Z), Quaternion.identity, new Vector2(2.3f, 0.3f),
                "<b>IRUZKINAK DERRIGORREZKOAK!!!</b>", 70, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter, 0.0022f);
        }

        /// <summary>Monitoreetako kodea (Java, SQL, git, testak): euskarazko iruzkinekin, edo nahita iruzkinik gabe (commit txarra).</summary>
        private static string[] JavaKodeak()
        {
            const string K = "<color=#FF9E4A>";
            const string I = "<color=#6FA36F>";
            const string S = "<color=#E6C07B>";
            const string A = "</color>";
            return new[]
            {
                $"{K}public class{A} ErreaktoreKontrola {{\n  {I}// Tenperatura-muga (°C){A}\n  {K}private static final double{A} MUGA = 980.0;\n\n"
                + $"  {I}/** Protokolo Zeroa behar den egiaztatu. */{A}\n  {K}public boolean{A} babesaBehar({K}double{A} t) {{\n    {K}return{A} t > MUGA;\n  }}\n}}",
                $"{K}public void{A} abiaraziErreaktorea() {{\n  {K}if{A} (tenperatura > MUGA && !esperimentuaMartxan) {{\n    protokoloZero.aktibatu();\n  }}\n"
                + "  nukleoa.potentzia(1.4);\n  sorgailuak.forEach(s -> s.konektatu());\n}",
                $"{I}-- 1AG3 · Datu-baseak{A}\n{K}SELECT{A} izena, ebaluazioa\n{K}FROM{A} ikasleak\n{K}WHERE{A} taldea = {S}'2AG3'{A}\n{K}ORDER BY{A} ebaluazioa {K}DESC{A};",
                $"$ git log --oneline\n{S}7f3a9c1{A} konpondu\n{S}2b81e0d{A} Javadoc-a gehitu\n{S}9c44f12{A} testak: ErreaktoreKontrolaTest\n{S}a1d3e77{A} hasierako bertsioa",
                $"@Test\n{K}void{A} babesaAktibatzenDa() {{\n  {K}var{A} k = {K}new{A} ErreaktoreKontrola();\n  assertTrue(k.babesaBehar(1000));\n}}\n\n{S}12 test OK  ·  1 HUTS{A}",
                $"> sistema.egoera\nNUKLEOA ........ {S}112 %  [!]{A}\nSORGAILUAK ..... KONEKTATUTA\nPROTOKOLO ZEROA  <color=#FF6B5A>BLOKEATUTA{A}\nESPERIMENTUA ... MARTXAN",
                $"{I}/**\n * Sorgailu baten potentzia.\n * @param id sorgailuaren identifikatzailea\n * @return potentzia (MW)\n */{A}\n{K}public double{A} potentzia({K}int{A} id) {{ ... }}",
                $"{I}// TODO: iruzkinak idatzi\n// TODO: testak\n// TODO: irakasleari galdetu{A}\n{K}public class{A} Esperimentua {K}extends{A} Thread {{\n  {K}public void{A} run() {{\n    {K}while{A} (true) xurgatu();\n  }}\n}}",
            };
        }
    }
}
