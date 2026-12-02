using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Misioak;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12.6: misio bakoitzeko etsai-banaketa (MisioEdukia: _etsaiAurrefab eta _etsaiKopurua), Ion-en progresioaren arabera:
    /// M1 lehen infektatuak (2, lasaitasuna eta elkarrizketak mantenduz); M2 infektatua + azkarra + soldadu ustela (5 markatzaileak, soldadu aliatuekin; tentsio handiagoa);
    /// M3 Creep nagusi (6 markatzailetik 4) + azkarra + soldadu ustela. Eszenak ez dira ukitzen (Resources/Misioak/ME_* bakarrik).
    /// A12.12: progresio bisuala: M1 infektatu berriak; M2 berriak eta aurreratuak; M3 aurreratuak (familia-kopuruak eta profilak berdin).
    /// A14.6: etsai gehigarriak (Resources/Misioak/EG_*, MisioEtsaiGehigarriak): pasilloak, segadak eta gela industrialak; ikus Gehigarriak.
    /// Aurrebista lehenetsia; idenpotentea; informea docs/qa/tresnak-en; marka ECL_MISIOETSAIAK_OK.
    /// </summary>
    public static class MisioEtsaiakTresna
    {
        private const string Tresna = "MisioEtsaiakTresna";
        private const string Marka = "ECL_MISIOETSAIAK";

        internal static readonly (string Asset, string Aurrefabak, int Kopurua)[] Banaketa =
        {
            ("Assets/Resources/Misioak/ME_Mision01_Laborategia.asset", "Borroka/PF_Etsaia_Infektatua", 2),
            // M2: 5 markatzaileak (A12.8: sorgailuen aretoan borroka bateratua soldadu aliatuekin). A12.12: 4. eta 5. markatzaileak infekzio
            // aurreratukoak (lehen: infektatua eta azkarra; familia-kopuru berak: 2 infektatu, 2 azkar, soldadu ustel 1).
            ("Assets/Resources/Misioak/ME_Mision02_Energia.asset",
                "Borroka/PF_Etsaia_Infektatua;Borroka/PF_Etsaia_Azkarra;Borroka/PF_Etsaia_SoldaduUstela;Borroka/PF_Etsaia_Infektatua_Aurreratua;Borroka/PF_Etsaia_Azkarra_Aurreratua", -1),
            // M3 (erreaktorea, esperimentuaren bihotza): azkarra infekzio aurreratukoa (A12.12).
            ("Assets/Resources/Misioak/ME_Mision03_Erreaktorea.asset",
                "Borroka/PF_Munstroa_Creep;Borroka/PF_Etsaia_Azkarra_Aurreratua;Borroka/PF_Munstroa_Creep_Azkarra;Borroka/PF_Etsaia_SoldaduUstela;Borroka/PF_Munstroa_Creep_Bortitza", -1),
        };

        private const string Inf = "Borroka/PF_Etsaia_Infektatua";
        private const string InfA = "Borroka/PF_Etsaia_Infektatua_Aurreratua";
        private const string Azk = "Borroka/PF_Etsaia_Azkarra";
        private const string AzkA = "Borroka/PF_Etsaia_Azkarra_Aurreratua";
        private const string Ust = "Borroka/PF_Etsaia_SoldaduUstela";
        private const string Creep = "Borroka/PF_Munstroa_Creep";
        private const string CreepAzk = "Borroka/PF_Munstroa_Creep_Azkarra";
        private const string CreepBor = "Borroka/PF_Munstroa_Creep_Bortitza";

        /// <summary>
        /// A14.6: etsai gehigarriak (Resources/Misioak/EG_*), markatzaileez gain. Gelen eta pasilloen bolumenetatik (a146/m*_inbentarioa.txt,
        /// metadatuak) eta Play-ko egiaztapenetatik (NavMesh, bidea, bolumen librea, ikusmen-lerroa). Irizpideak:
        /// - tuneletan eta pasilloetan bakarka; gurutzeetan segadak alboko pasilloetan (ikusmen-lerrorik ez hurbildu arte); gela industrialetan taldeak;
        /// - familia nahasiak (infektatuak, Creep-ak, soldadu ustelak); intentsitatea erreaktorerantz (M2: irteerarantz) handitzen da;
        /// - eskolta aliatua batzen den lekuetatik aurrera (M2: J2; M3: J1) borrokak elkarrekin; aliatuak ikusten ez dituen lekuetan hasieran;
        /// - elkarrizketa-guneak, azterketak, LANA eta XANI babestuta (Babestuak); M3-ko azken borrokaren aretoa ez da ukitzen;
        /// - M1: hasierako narratiba bere horretan; bi infektatu irteerako blokeoaren atzean.
        /// </summary>
        internal static readonly (string Eszena, (string Taldea, int Intentsitatea, string Aurrefab, float X, float Z, float Yaw)[] Etsaiak,
            (MisioEtsaiGehigarriak.BaliabideMota Mota, float X, float Z, int Kopurua)[] Baliabideak)[] Gehigarriak =
        {
            ("Mision01_Laborategia", new[]
            {
                ("Irteera_Pasilloa", 2, Inf, 84.4f, 93.0f, 0f),
                ("Irteera_Gela", 2, Inf, 80.5f, 84.0f, 45f),
            }, new (MisioEtsaiGehigarriak.BaliabideMota, float, float, int)[0]),
            ("Mision02_Energia", new[]
            {
                ("Sarbide_Tunela", 1, Inf, 24.0f, 43.1f, 270f),
                ("J3_Segada", 2, Azk, 40.5f, 16.9f, 270f),
                ("J3_Segada", 2, InfA, 31.0f, 16.9f, 90f),
                ("Fusibleak2", 2, Ust, 29.0f, -4.5f, 45f),
                ("J4_J5_Tunela", 3, Inf, 66.5f, 16.9f, 270f),
                ("J4_J5_Tunela", 3, AzkA, 77.0f, 16.9f, 270f),
                ("J5_Segada", 3, Creep, 84.4f, 6.5f, 0f),
                ("Bobinak", 3, Ust, 90.0f, 44.0f, 225f),
                ("Irteera", 4, InfA, 80.6f, 76.0f, 180f),
                ("Irteera", 4, Ust, 77.0f, 81.0f, 180f),
                ("Irteera", 4, CreepAzk, 74.5f, 86.5f, 135f),
            }, new[]
            {
                (MisioEtsaiGehigarriak.BaliabideMota.Kita, 31.5f, 2.5f, 0),
                (MisioEtsaiGehigarriak.BaliabideMota.Fusila, 73.5f, 65.0f, 30),
                (MisioEtsaiGehigarriak.BaliabideMota.Emp, 75.0f, 66.2f, 8),
                (MisioEtsaiGehigarriak.BaliabideMota.Kita, 76.5f, 65.0f, 0),
            }),
            ("Mision03_Erreaktorea", new[]
            {
                ("Deskontaminazio_Tunela", 1, InfA, 26.0f, 39.4f, 270f),
                // Gelako atrezzotik libre (A146Egiaztapena.LekuLibreak) eta J1-eko aliatuen ikusmen-lerrotik kanpo (atearen iparraldean).
                ("Deskontaminazioa", 1, AzkA, 37.9f, 42.4f, 180f),
                // QA (A146Egiaztapena + A13Bot): fusilaren zarata 32 m-ra iristen da (hormak zeharkatuta); J3-ko borrokak J5 eta erreaktoreko
                // taldeak erakartzen zituen. Soldadu ustelak erreaktorearen ondoan bakarrik (I4); J3 eta J5 infektatuak, J5-ekoa 32 m-tik kanpo.
                ("J3_Segada", 2, InfA, 48.0f, 13.1f, 90f),
                ("J3_Segada", 2, AzkA, 60.5f, 13.1f, 270f),
                ("Kontrola2", 2, InfA, 25.0f, 9.5f, 45f),
                ("J5_Segada", 3, Creep, 76.9f, 21.0f, 180f),
                ("J5_Segada", 3, AzkA, 88.0f, 13.1f, 270f),
                ("Mantentzea", 3, CreepBor, 106.9f, 9.0f, 0f),
                // QA: erreaktorearen inguruko eraztun osoak (iparra, J4, ekialdea, J6) erreaktoreko borrokara jotzen zuen (7 etsai batera, bota 5 aldiz hil):
                // azken borrokarako bi pasilloak zaintzen dituztenak bakarrik geratzen dira (J4 eta J6).
                ("J4_Atarian", 4, Creep, 76.9f, 63.5f, 180f),
                ("J6", 4, Ust, 106.9f, 36.5f, 180f),
            }, new[]
            {
                (MisioEtsaiGehigarriak.BaliabideMota.Kita, 34.0f, 9.0f, 0),
                (MisioEtsaiGehigarriak.BaliabideMota.Emp, 34.0f, 17.0f, 8),
                (MisioEtsaiGehigarriak.BaliabideMota.Fusila, 75.6f, 45.8f, 30),
                (MisioEtsaiGehigarriak.BaliabideMota.Emp, 78.2f, 45.8f, 8),
                (MisioEtsaiGehigarriak.BaliabideMota.Kita, 76.9f, 44.6f, 0),
            }),
        };

        /// <summary>A14.6: babestutako guneak (elkarrizketak, azterketak, LANA, XANI, azken borroka): etsai gehigarririk ez erradio horretan.</summary>
        internal static readonly (string Eszena, string Izena, float X, float Z, float Erradioa)[] Babestuak =
        {
            ("Mision01_Laborategia", "Iruzkieta / 2AG3 ikasgela", 70.0f, 4.2f, 25f),
            ("Mision01_Laborategia", "Java azterketa", 66.6f, 10.6f, 20f),
            ("Mision01_Laborategia", "Olano", 62.5f, 2.5f, 20f),
            ("Mision01_Laborategia", "Goikoetxea", 41.3f, 5.6f, 20f),
            ("Mision01_Laborategia", "Lasa", 71.2f, 43.1f, 20f),
            ("Mision01_Laborategia", "Zabala", 56.5f, 102.7f, 20f),
            ("Mision02_Energia", "LANA", 65.5f, 68.5f, 15f),
            ("Mision02_Energia", "DB azterketa", 64.9f, 70.6f, 15f),
            ("Mision02_Energia", "Arana", 52.5f, 63.5f, 20f),
            ("Mision02_Energia", "Etxeberria", 58.1f, 65.6f, 20f),
            ("Mision02_Energia", "Sarea terminala", 58.1f, 69.2f, 15f),
            ("Mision03_Erreaktorea", "XANI", 27.0f, 60.0f, 18f),
            ("Mision03_Erreaktorea", "XANI terminala", 25.4f, 62.6f, 18f),
            ("Mision03_Erreaktorea", "Protokoloa", 30.0f, 65.4f, 18f),
            ("Mision03_Erreaktorea", "Azken borroka (aretoa)", 106.9f, 58.1f, 14f),
        };

        private const string EgKarpeta = "Assets/Resources/" + MisioEtsaiGehigarriak.Karpeta;

        /// <summary>A14.6: EG_* aktiboak sortu edo eguneratu (sinadura berdina: ezer ez).</summary>
        private static void GehigarriakAplikatu(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            foreach ((string eszena, var etsaiak, var baliabideak) in Gehigarriak)
            {
                var lista = new List<MisioEtsaiGehigarriak.Kokapena>();
                foreach ((string taldea, int intentsitatea, string aurrefab, float x, float z, float yaw) in etsaiak)
                {
                    if (Resources.Load<GameObject>(aurrefab) == null)
                    {
                        throw new InvalidOperationException($"Ez dago Resources/{aurrefab} ({eszena}/{taldea})");
                    }

                    if (intentsitatea < 1 || intentsitatea > 4)
                    {
                        throw new InvalidOperationException($"{eszena}/{taldea}: intentsitatea 1–4");
                    }

                    foreach ((string e, string izena, float bx, float bz, float r) in Babestuak)
                    {
                        float d = new Vector2(x - bx, z - bz).magnitude;
                        if (e == eszena && d < r)
                        {
                            throw new InvalidOperationException($"{eszena}/{taldea} ({x}, {z}): {izena}-tik {d:0.0} m (< {r} m)");
                        }
                    }

                    lista.Add(new MisioEtsaiGehigarriak.Kokapena
                    {
                        Taldea = taldea, Intentsitatea = intentsitatea, Aurrefab = aurrefab, Lekua = new Vector3(x, 0f, z), Yaw = yaw,
                    });
                }

                List<MisioEtsaiGehigarriak.Baliabidea> gordelekuak = baliabideak
                    .Select(b => new MisioEtsaiGehigarriak.Baliabidea { Mota = b.Mota, Lekua = new Vector3(b.X, 0f, b.Z), Kopurua = b.Kopurua }).ToList();
                string bidea = $"{EgKarpeta}/EG_{eszena}.asset";
                var berria = ScriptableObject.CreateInstance<MisioEtsaiGehigarriak>();
                berria.Ezarri(eszena, lista, gordelekuak);
                var dagoena = AssetDatabase.LoadAssetAtPath<MisioEtsaiGehigarriak>(bidea);
                string laburpena = $"{lista.Count} etsai ({string.Join(", ", lista.GroupBy(k => k.Intentsitatea).OrderBy(g => g.Key).Select(g => $"I{g.Key}: {g.Count()}"))}), {gordelekuak.Count} gordeleku";
                if (dagoena != null && dagoena.Sinadura() == berria.Sinadura())
                {
                    egiaztapenak.Add($"{bidea}: zuzena ({laburpena})");
                    UnityEngine.Object.DestroyImmediate(berria);
                    continue;
                }

                aldaketak.Add($"{bidea}: {(dagoena == null ? "berria" : "eguneratua")} ({laburpena})");
                if (!aplikatu)
                {
                    UnityEngine.Object.DestroyImmediate(berria);
                    continue;
                }

                if (dagoena == null)
                {
                    AssetDatabase.CreateAsset(berria, bidea);
                }
                else
                {
                    Undo.RecordObject(dagoena, Tresna);
                    dagoena.Ezarri(eszena, lista, gordelekuak);
                    EditorUtility.SetDirty(dagoena);
                    UnityEngine.Object.DestroyImmediate(berria);
                }
            }
        }

        [MenuItem("ECLIPSE/Misioak/Etsai-banaketa (A12): aurrebista")]
        private static void MenuAurrebista() => Editorean(false);

        [MenuItem("ECLIPSE/Misioak/Etsai-banaketa (A12): aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Misioetako etsai-banaketa aldatu (ME_* aktiboak; eszenak ez)?", "Aplikatu", "Utzi"))
            {
                Editorean(true);
            }
        }

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", "Resources/Misioak/ME_* eta EG_*", "Etsai-banaketa (A12.6) eta etsai gehigarriak (A14.6)");
            try
            {
                foreach ((string asset, string aurrefabak, int kopurua) in Banaketa)
                {
                    foreach (string b in aurrefabak.Split(';'))
                    {
                        if (Resources.Load<GameObject>(b) == null)
                        {
                            throw new InvalidOperationException($"Ez dago Resources/{b}");
                        }
                    }

                    var o = AssetDatabase.LoadAssetAtPath<ScriptableObject>(asset) ?? throw new InvalidOperationException($"Ez dago {asset}");
                    var so = new SerializedObject(o);
                    SerializedProperty a = so.FindProperty("_etsaiAurrefab"), k = so.FindProperty("_etsaiKopurua");
                    if (a.stringValue == aurrefabak && k.intValue == kopurua)
                    {
                        egiaztapenak.Add($"{asset}: zuzena ({kopurua}; {aurrefabak})");
                        continue;
                    }

                    aldaketak.Add($"{asset}: '{a.stringValue}' ({k.intValue}) → '{aurrefabak}' ({kopurua})");
                    if (aplikatu)
                    {
                        Undo.RecordObject(o, Tresna);
                        a.stringValue = aurrefabak;
                        k.intValue = kopurua;
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(o);
                    }
                }

                GehigarriakAplikatu(aplikatu, aldaketak, egiaztapenak);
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
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }
    }
}
