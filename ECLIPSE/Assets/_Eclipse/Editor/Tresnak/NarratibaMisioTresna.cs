using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Narratiba;
using Eclipse.Npc;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11 (28/11): misioen geruza narratiboa (Resources/Narratiba/NA_&lt;eszena&gt;.asset) sortzen du, NarratibaMisioKargatzailea-k
    /// runtime-n aplika dezan. Misioen .unity fitxategiak ez dira ukitzen. Aurretik: NarratibaTresna (EL_/DOK_), bankuko piezak
    /// (PF_A11_Ikasgela2AG3, PF_A11_Irakaslea, PF_A11_HormaTerminala) eta ate-seinale berrien materialak (EszenaPropioa.SeinaleaPrefab).
    /// Posizioak M1-en neurtuta (Gela_* kaxak eta hormen raycast-ak; metadatuak bakarrik: A11Gelak, A11Ateak, A11Hormak scriptak).
    /// Aurrebista / Aplikatu; idenpotentea (EditorJsonUtility konparazioa). Marka: ECL_NARRATIBAMISIOTRESNA_OK / _ERROR.
    /// </summary>
    public static class NarratibaMisioTresna
    {
        private const string Tresna = "NarratibaMisioTresna";
        private const string Marka = "ECL_NARRATIBAMISIOTRESNA";
        private const string SeinaleMaterialak = "Assets/_Eclipse/Prefabak/Propioak/Materialak";
        private const string Ahotsak = "Audioa/A11/Ahotsak/";

        [MenuItem("ECLIPSE/Narratiba/Misioen geruza narratiboa: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Narratiba/Misioen geruza narratiboa: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", NarratibaTresna.Karpeta, "Misioen geruza narratiboa (A11)");
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Play modutik kanpo exekutatu");
                }

                string narratiba = NarratibaTresna.Editorean(aplikatu);
                egiaztapenak.Add($"NarratibaTresna ({(aplikatu ? "aplikatu" : "aurrebista")}): {narratiba}");
                (string multzoa, string irakaslea) = IkasgelaTresna.MisioAurrefabrikatuak(aplikatu, aldaketak, egiaztapenak);
                string terminala = IkasgelaTresna.HormaTerminala(aplikatu, aldaketak, egiaztapenak);
                IkasgelaTresna.GelaMultzoak(aplikatu, aldaketak, egiaztapenak);
                var aurrefab = new Dictionary<string, GameObject>
                {
                    ["multzoa"] = AssetDatabase.LoadAssetAtPath<GameObject>(multzoa),
                    ["zerbitzariak"] = AssetDatabase.LoadAssetAtPath<GameObject>(IkasgelaTresna.ZerbitzariMultzoa),
                    ["kontrola"] = AssetDatabase.LoadAssetAtPath<GameObject>(IkasgelaTresna.KontrolMultzoa),
                    ["mantentzea"] = AssetDatabase.LoadAssetAtPath<GameObject>(IkasgelaTresna.MantentzeMultzoa),
                    ["irakaslea"] = AssetDatabase.LoadAssetAtPath<GameObject>(irakaslea),
                    ["terminala"] = AssetDatabase.LoadAssetAtPath<GameObject>(terminala),
                    ["zientzialaria"] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Npc/PF_Npc_Zientzialaria.prefab"),
                    // A14.2: XANI eta bere terminala (XaniTresna-k sortuak; aurretik exekutatu behar da).
                    ["xani"] = AssetDatabase.LoadAssetAtPath<GameObject>(XaniTresna.NpcAurrefab),
                    ["xani_terminala"] = AssetDatabase.LoadAssetAtPath<GameObject>(XaniTresna.TerminalAurrefab),
                    // A14.5: LANA eta azterketa-terminalak (LanaTresna-k sortuak; aurretik exekutatu behar da).
                    ["lana"] = AssetDatabase.LoadAssetAtPath<GameObject>(LanaTresna.NpcAurrefab),
                    ["java_terminala"] = AssetDatabase.LoadAssetAtPath<GameObject>(LanaTresna.JavaTerminala),
                    ["db_terminala"] = AssetDatabase.LoadAssetAtPath<GameObject>(LanaTresna.DbTerminala),
                };

                foreach (Misioa m in Misioak())
                {
                    MisioaIdatzi(m, aurrefab, aplikatu, aldaketak, egiaztapenak);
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

        // ---------- Edukia ----------

        private sealed class Misioa
        {
            public string Eszena;
            public (string Id, string Izena, string Jatorrizkoa, string Berria)[] Gelak = Array.Empty<(string, string, string, string)>();
            public List<NarratibaMisioa.Fasea> Faseak = new List<NarratibaMisioa.Fasea>();
            public List<NarratibaMisioa.Ezkutatu> Ezkutatu = new List<NarratibaMisioa.Ezkutatu>();
            public List<(string Aurrefab, string Izena, Vector3 Lekua, float Yaw)> Piezak = new List<(string, string, Vector3, float)>();
            public List<(string Id, string Aurrefab, Vector3 Lekua, float Yaw)> Dokumentuak = new List<(string, string, Vector3, float)>();
            public List<NarratibaMisioa.Npc> Npcak = new List<NarratibaMisioa.Npc>();
            public List<(string Aurrefab, Vector3 Lekua, float Yaw)> NpcBerriak = new List<(string, Vector3, float)>();
            public List<NarratibaMisioa.TerminalBaldintza> Baldintzak = new List<NarratibaMisioa.TerminalBaldintza>();
            public List<NarratibaMisioa.Gertaera> Gertaerak = new List<NarratibaMisioa.Gertaera>();
        }

        private static NarratibaMisioa.Fasea F(string deskribapena, params string[] helburuak) =>
            new NarratibaMisioa.Fasea { Deskribapena = deskribapena, Helburuak = helburuak };

        private static NarratibaMisioa.Npc Esleitu(string izena, string elkarrizketa, NpcRola rola, Vector3 lekua, float erradioa = 6f) =>
            new NarratibaMisioa.Npc { Izena = izena, Elkarrizketa = elkarrizketa, Esleitu = true, Rola = rola, Lekua = lekua, BilaketaErradioa = erradioa };

        private static NarratibaMisioa.Gertaera G(string abiarazlea, float atzerapena, string ahotsa, string mezua) =>
            new NarratibaMisioa.Gertaera { Abiarazlea = abiarazlea, Atzerapena = atzerapena, Ahotsa = ahotsa == null ? null : Ahotsak + ahotsa, Mezua = mezua };

        private static List<Misioa> Misioak()
        {
            // ---------- 1. misioa: Laborategia (neurriak: Gela_Lab1 x 60,1–71,1 z 0,1–11,1; ekialdeko horma x 71,08) ----------
            // Ikasgela (multzoa): arbela ekialdeko hormaren kontra, z 3,6 erdian, yaw 270 (gela mendebaldera). Patruilen puntuak (65/67, 7)
            // libre geratzen dira (mahaiak z 0,8–5,6 artean). Erdiko apala (Rack__000) ezkutatzen da lekua egiteko.
            var m1 = new Misioa
            {
                Eszena = "Mision01_Laborategia",
                Gelak = new[]
                {
                    ("Esnatzea", "SARRERA-ESKLUSA", "ESNATZEA", "ESKLUSA"),
                    ("Harrera", "HARRERA", null, null),
                    ("Mantentzea", "MANTENTZE-TUNELAK", null, null),
                    ("J1", "ATARI NAGUSIA", "J1", "ATARIA"),
                    ("J2", "IKASGELEN KORRIDOREA", "J2", "IKASGELAK"),
                    ("J3", "LABORATEGIEN KORRIDOREA", "J3", "LABORATEGIAK"),
                    ("J4", "ZERBITZUEN KORRIDOREA", "J4", "ZERBITZUAK"),
                    ("J5", "IPARRALDEKO KORRIDOREA", "J5", "IPARRA"),
                    ("J6", "ENERGIA-SARBIDEA", null, null),
                    ("Lab1", "2AG3 IKASGELA", "LAB1", "2AG3"),
                    ("Biologia", "BIOLOGIA LABORATEGIA", null, null),
                    ("LabNagusia", "GARAPEN LABORATEGIA", "LABNAGUSIA", "GARAPENA"),
                    ("Zerbitzariak", "ZERBITZARIEN GELA", null, null),
                    ("Biltegia", "BILTEGIA", null, null),
                    ("Borroka", "PROBA-ARETOA", "BORROKA", "PROBAK"),
                    ("Kontrola", "KONTROL GELA", null, null),
                    ("Irteera", "IRTEERA · ENERGIA SEKTOREA", null, null),
                    ("1AG3", "1AG3 · SISTEMAK ETA SAREAK · ZIGILATUTA", "ITSUA", "1AG3"),
                },
                Faseak =
                {
                    // A14.5: Java azterketa finala (ikasgelako terminala) derrigorrezkoa: helburua "azterketa" (bandera-gertaera, ikus behean).
                    F("Ikertu gertatutakoa: hitz egin 2AG3ko irakaslearekin, gainditu Java azterketa ikasgelan eta lortu segurtasun-kodea zerbitzarien gelan",
                        "irakaslea", "azterketa", "kodea"),
                    F("Aktibatu segurtasun-terminala kontrol gelan", "segurtasuna"),
                },
                // A11.11: A5-eko ohe medikoak (atrezzo propioa) arbelaren aurrean eta irakaslearen lekuan zeuden (metadatuak: x 70,0–70,9, z 3,8–8,6).
                Ezkutatu =
                {
                    new NarratibaMisioa.Ezkutatu { Gela = "Lab1", Izena = "Rack__000" },
                    new NarratibaMisioa.Ezkutatu { Gela = "Lab1", Izena = "PF_At_OheMedikoa_Gela_Lab1" },
                },
                // A11.11: gelen nortasuna (A11GelaHutsunea.BilatuJokoan, Play-n: runtime-eko atrezzoa barne; horma jarraitua, bolumen librea,
                // ate/terminal/NPC-etatik urrun). Mantentzean ez dago leku librerik (multzoa ez da jartzen).
                Piezak =
                {
                    ("multzoa", "Ikasgela_2AG3", new Vector3(71.05f, 0f, 3.6f), 270f),
                    ("zerbitzariak", "Zerbitzariak_Lerroa", new Vector3(77.94f, 0f, 39.70f), 270f),
                    ("kontrola", "Kontrola_Postua_1", new Vector3(53.63f, 0f, 96.90f), 90f),
                    // A14.5: Java azterketaren terminala ikasgelako iparraldeko hormaren aurrean (A145Lekuak: librea, ateetatik 5 m), hegoaldera begira.
                    ("java_terminala", "Java_Azterketa_Terminala", new Vector3(66.6f, 0f, 10.6f), 180f),
                },
                Dokumentuak =
                {
                    ("dok_ongietorri", "terminala", new Vector3(0.19f, 0f, 5.5f), 90f),
                    ("dok_olano_oharra", "terminala", new Vector3(63.5f, 0f, 0.19f), 0f),
                    ("dok_zerbitzari_loga", "terminala", new Vector3(78.56f, 0f, 44f), 270f),
                    ("dok_larrialdia", "terminala", new Vector3(52.69f, 0f, 99.5f), 90f),
                },
                Npcak =
                {
                    Esleitu("Dr. Miren Olano", "olano_m1", NpcRola.Zientzialaria, new Vector3(62.5f, 0f, 2.5f)),
                    Esleitu("Sarjentua Goikoetxea", "goikoetxea_m1", NpcRola.Soldadua, new Vector3(41.3f, 0f, 5.6f), 8f),
                    Esleitu("Unai Lasa", "lasa_m1", NpcRola.Zientzialaria, new Vector3(71.2f, 0f, 43.1f)),
                    Esleitu("Dr. Ane Zabala", "zabala_m1", NpcRola.Zientzialaria, new Vector3(56.5f, 0f, 102.7f)),
                    // Irakaslea (aurrefabrikatuak elkarrizketak eta IrakasleEtsaia ditu): arbelaren aurrean, idazten (multzoaren (0,6; 0; 1,1), arbelari begira).
                    new NarratibaMisioa.Npc { Izena = "Dr. Ander Iruzkieta", Esleitu = false, Lekua = new Vector3(69.95f, 0f, 4.2f), Yaw = 90f, GaraipenHelburua = "irakaslea" },
                },
                NpcBerriak = { ("irakaslea", new Vector3(69.95f, 0f, 4.2f), 90f) },
                Baldintzak =
                {
                    new NarratibaMisioa.TerminalBaldintza { Helburua = "kodea", Bandera = "kodea_ezagutzen", Mezua = "SARBIDE-KODEA BEHAR DA  ·  2AG3 ikasgelako irakasleak dauka" },
                },
                Gertaerak =
                {
                    G("hasiera", 2.5f, "Ahotsa_M1_Iristea", "SARRERA-ESKLUSA  ·  PROTOCOL ZERO (ISOLAMENDUA): INSTALAZIOA ZIGILATUTA"),
                    G("hasiera", 16f, "Ahotsa_M1_Agintaritza", "AGINTARITZA: segurtasun-kodea zerbitzarien gelan dago"),
                    // A14.5: azterketa (Iruzkieta lagun edo garaituta, ikasgelako terminala) → helburua. Mezua helburua bete eta 1,5 s geroago
                    // (gordetze automatikoaren "PARTIDA GORDETA"-ren ondoren; helburu-gertaera ez da kargatzean errepikatzen).
                    new NarratibaMisioa.Gertaera { Abiarazlea = "bandera:java_azterketa_eginda", Helburua = "azterketa" },
                    G("helburua:azterketa", 1.5f, null, "AZTERKETA GAINDITUTA  ·  Norbaitek akats bera erabili zuen ECLIPSE-ren datu-basean (Energia sektorea, LANA)"),
                },
            };

            // ---------- 2. misioa: Energia (izen ikusgaiak eta helburu narratiboen testuak; id-ak ez dira aldatzen) ----------
            var m2 = new Misioa
            {
                Eszena = "Mision02_Energia",
                Gelak = new[]
                {
                    ("Sarbidea", "SARBIDEA", null, null),
                    ("J1", "GURUTZE NAGUSIA", "J1", "GURUTZEA"),
                    ("J2", "IPARRALDEKO KORRIDOREA", "J2", "IPARRA"),
                    ("J3", "HEGOALDEKO KORRIDOREA", "J3", "HEGOA"),
                    ("J4", "TURBINEN KORRIDOREA", "J4", "TURBINAK"),
                    ("J5", "EKIALDEKO KORRIDOREA", "J5", "EKIALDEA"),
                    ("J6", "IRTEERA-ESKLUSA", "J6", "ESKLUSA"),
                    ("Sorgailuak", "SORGAILUEN ARETOA", null, null),
                    ("Kontrola", "ENERGIA KONTROL GELA", null, null),
                    ("Biltegia", "ARMATEGIA ETA BILTEGIA", null, null),
                    ("Hodiak", "HODI-GELA", null, null),
                    ("Fusibleak1", "FUSIBLE-GELA A", null, null),
                    ("Fusibleak2", "FUSIBLE-GELA B", null, null),
                    ("Bobinak", "BOBINEN GELA", null, null),
                    ("Osagaiak", "OSAGAIEN BILTEGIA", null, null),
                    ("Mantentzea", "MANTENTZE-TUNELAK", null, null),
                    ("Irteera", "IRTEERA · ERREAKTOREA", null, null),
                },
                Faseak =
                {
                    // A14.5: LANA eta datu-basearen gorabehera kontrol gelan (aliatua edo garaituta: biek osatzen dute "lana").
                    F("Kontrol gelan: hitz egin ingeniariarekin eta LANA-rekin, konpondu datu-basea eta berrezarri hiru energia-puntuak",
                        "arana", "lana", "datubasea", "fusibleak1", "fusibleak2", "pasabidea"),
                    F("Itzuli energia kontrol gelara eta aktibatu sarea", "sarea"),
                },
                // Neurriak: Gela_Kontrola x 48,9–67,4 z 60,1–71,1 (mendebaldeko horma x 48,92); Sorgailuak mendebaldea x 48,92; Bobinak ekialdea x 93,58.
                Dokumentuak =
                {
                    ("dok_posta_agintaritza", "terminala", new Vector3(48.94f, 0f, 66f), 90f),
                    ("dok_energia_loga", "terminala", new Vector3(48.94f, 0f, 40f), 90f),
                    ("dok_arana_egunkaria", "terminala", new Vector3(93.56f, 0f, 40f), 270f),
                },
                Npcak =
                {
                    new NarratibaMisioa.Npc { Izena = "Dr. Leire Arana", Elkarrizketa = "arana_m2", Esleitu = false },
                    Esleitu("Kapitaina Etxeberria", "etxeberria_m2", NpcRola.Soldadua, new Vector3(58.1f, 0f, 65.6f), 8f),
                    // A14.5: LANA (aurrefabrikatuak NpcElkarrizketa eta IrakasleEtsaia ditu): bere terminalaren ondoan, gelaren erdirantz begira.
                    new NarratibaMisioa.Npc
                    {
                        Izena = "LANA", Elkarrizketa = "lana_m2", Ondorengoa = "lana_2", OndorengoBandera = "lana_lagun", EzkutatuBandera = "lana_etsai",
                        Esleitu = false, Erradioa = 2.4f, GaraipenHelburua = "lana",
                    },
                },
                // A14.5: LANA NavMesh nagusian (A145NavMesh.NpcLekua: bide osoa Arana eta terminalera, ertzetik 1,4 m), terminaletik 2,2 m, hego-mendebaldera
                // begira (jokalaria handik dator). Lehen (63,3; 70,0) apalategiaren eta hormaren arteko zuloan zegoen: NavMesh uharte bat, eta infektatuak ezin zuen mugitu.
                NpcBerriak = { ("zientzialaria", new Vector3(52.5f, 0f, 63.5f), 90f), ("lana", new Vector3(65.5f, 0f, 68.5f), 225f) },
                // A14.5: datu-basearen terminala iparraldeko hormaren aurrean (A145Lekuak: librea, 6 m), hegoaldera begira.
                Piezak = { ("db_terminala", "DB_Gorabehera_Terminala", new Vector3(64.9f, 0f, 70.6f), 180f) },
                Gertaerak =
                {
                    G("hasiera", 3f, "Ahotsa_M2_Agintaritza", "AGINTARITZA: ez moztu energia. Datuak behar ditugu."),
                    G("dokumentua:dok_posta_agintaritza", 0.5f, null, "Agintaritzak ez du erreskaterik bidaliko"),
                    G("helburua:pasabidea", 1f, null, "Sorgailu nagusia martxan"),
                    // A14.5: LANA aliatua edo garaituta → "lana"; gorabehera konponduta → "datubasea" eta M3-rekin lotura (XML, XANI).
                    new NarratibaMisioa.Gertaera { Abiarazlea = "bandera:lana_lagun", Helburua = "lana" },
                    new NarratibaMisioa.Gertaera { Abiarazlea = "bandera:lana_garaituta", Helburua = "lana" },
                    new NarratibaMisioa.Gertaera { Abiarazlea = "bandera:db_azterketa_eginda", Helburua = "datubasea" },
                    G("helburua:datubasea", 1.5f, null, "ERREGISTROAK BERRESKURATUTA  ·  Protocol Zero-ren parametroak erreaktoreko XML dokumentuetan daude (XANI)"),
                },
            };

            // ---------- 3. misioa: Erreaktorea ----------
            var m3 = new Misioa
            {
                Eszena = "Mision03_Erreaktorea",
                Gelak = new[]
                {
                    ("Segurtasuna", "SEGURTASUN-ESKLUSA", null, null),
                    ("Deskontaminazioa", "DESKONTAMINAZIOA", null, null),
                    ("J1", "ERREAKTORE-ATARIA", "J1", "ATARIA"),
                    ("J2", "IPARRALDEKO ERAZTUNA", "J2", "IPARRA"),
                    ("J3", "HEGOALDEKO ERAZTUNA", "J3", "HEGOA"),
                    ("J4", "IPAR-EKIALDEKO ERAZTUNA", "J4", "IPAR-EKIALDEA"),
                    ("J5", "HEGO-EKIALDEKO ERAZTUNA", "J5", "HEGO-EKIALDEA"),
                    ("J6", "EKIALDEKO ERAZTUNA", "J6", "EKIALDEA"),
                    ("Erreaktorea", "ERREAKTORE-NUKLEOA", null, null),
                    ("Kontrola1", "IPARRALDEKO KONTROL GELA", "KONTROLA1", "IPAR-KONTROLA"),
                    ("Kontrola2", "HEGOALDEKO KONTROL GELA", "KONTROLA2", "HEGO-KONTROLA"),
                    ("Mantentzea", "MANTENTZE-TUNELAK", null, null),
                    ("AzkenBorroka", "HANGARRA", "AZKENBORROKA", "HANGARRA"),
                    ("Irteera", "IHES-ONTZIA", null, null),
                },
                Faseak =
                {
                    F("Egonkortu erreaktorea hiru kontsoletatik", "behea", "iparra", "hegoa"),
                    F("Ezagutu Protocol Zero-ren egia eta desaktibatu esperimentuaren blokeoa iparraldeko kontrol gelan", "egia", "protokoloa"),
                },
                // Neurriak: Kontrola1 eta Kontrola2 mendebaldeko horma x 22,67.
                Dokumentuak =
                {
                    ("dok_protocol_zero", "terminala", new Vector3(22.69f, 0f, 61f), 90f),
                    ("dok_ikaslea07_azkena", "terminala", new Vector3(22.69f, 0f, 13f), 90f),
                },
                // A14.2: XANI iparraldeko kontrol gelan (Kontrola1: x 22,6–37,4, z 56,4–67,4), sarrerari begira; bere terminala zoru librean
                // (A14M3Diag: x 25–30, z 59–62 librea), ekialdera begira. Protokoloaren terminala XANI garaitu arte blokeatuta.
                Npcak =
                {
                    new NarratibaMisioa.Npc
                    {
                        Izena = "XANI", Elkarrizketa = "xani_m3", Ondorengoa = "xani_2", OndorengoBandera = "xani_proba", EzkutatuBandera = "xani_etsai",
                        Esleitu = false, Erradioa = 2.6f,
                    },
                },
                NpcBerriak = { ("xani", new Vector3(27f, 0f, 60f), 90f) },
                Piezak = { ("xani_terminala", "Xani_Terminala", new Vector3(25.4f, 0f, 62.6f), 90f) },
                Baldintzak =
                {
                    new NarratibaMisioa.TerminalBaldintza { Helburua = "protokoloa", Bandera = "xani_garaituta", Mezua = "TERMINALA BLOKEATUTA  ·  XANI-k ez dizu utziko: gainditu bere Java proba" },
                },
                Gertaerak =
                {
                    G("hasiera", 3f, "Ahotsa_M3_Agintaritza", "AGINTARITZA: berreskuratu datu-nukleoa eta irten"),
                    G("dokumentua:dok_protocol_zero", 0.5f, null, "PROTOCOL ZERO: lekukorik ez. Agintaritzak engainatu zaitu."),
                    // "egia" 2. fasean dago: gertaera itxaroten geratzen da helburua aktibo egon arte (dokumentua lehenago irakurri bada ere).
                    new NarratibaMisioa.Gertaera { Abiarazlea = "bandera:egia_ezagutzen", Helburua = "egia" },
                    G("helburua:protokoloa", 1f, null, "Blokeoa desaktibatuta: Protocol Zero nukleoa itzaltzen eta bizi-euskarria eteten ari da (lekukorik ez). Ihes egin hangarretik!"),
                },
            };

            return new List<Misioa> { m1, m2, m3 };
        }

        // ---------- Idazketa ----------

        private static Material SeinaleMateriala(string testua, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            string bidea = $"{SeinaleMaterialak}/M_Seinalea_{testua}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            if (m != null)
            {
                return m;
            }

            aldaketak.Add($"Seinale berria: {bidea}");
            if (!aplikatu)
            {
                return null;
            }

            EszenaPropioa.SeinaleaPrefab(testua);
            AssetDatabase.SaveAssets();
            m = AssetDatabase.LoadAssetAtPath<Material>(bidea) ?? throw new IOException($"Ez da sortu {bidea}");
            return m;
        }

        /// <summary>A11.11: sailaren kolorea (kartelen zerrenda): ikasgelak eta laborategiak ziana, zerbitzuak eta kontrola anbarra,
        /// energia laranja, erreaktorea gorria, irteerak berdea, korridoreak grisa.</summary>
        private static Color SailKolorea(string id)
        {
            string l = id.ToLowerInvariant();
            if (l.Contains("lab") || l.Contains("ag3") || l.Contains("biologia") || l.Contains("ikasgela"))
            {
                return new Color(0.25f, 0.85f, 1f);
            }

            if (l.Contains("zerbitzari") || l.Contains("kontrola") || l.Contains("segurtasun") || l.Contains("harrera"))
            {
                return new Color(1f, 0.72f, 0.2f);
            }

            if (l.Contains("energia") || l.Contains("sorgailu") || l.Contains("fusible") || l.Contains("bobina") || l.Contains("hodi") || l.Contains("osagai") || l.Contains("sarbide"))
            {
                return new Color(1f, 0.52f, 0.14f);
            }

            if (l.Contains("erreaktore") || l.Contains("borroka") || l.Contains("deskontaminazio"))
            {
                return new Color(1f, 0.33f, 0.28f);
            }

            if (l.Contains("irteera") || l.Contains("ihes") || l.Contains("esnatze") || l.Contains("hangar"))
            {
                return new Color(0.45f, 0.95f, 0.6f);
            }

            return new Color(0.75f, 0.8f, 0.85f);
        }

        private static void MisioaIdatzi(Misioa d, Dictionary<string, GameObject> aurrefab, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var gelak = new List<NarratibaMisioa.GelaIzena>();
            foreach ((string id, string izena, string jatorrizkoa, string berria) in d.Gelak)
            {
                Material j = null, b = null;
                if (jatorrizkoa != null)
                {
                    j = AssetDatabase.LoadAssetAtPath<Material>($"{SeinaleMaterialak}/M_Seinalea_{jatorrizkoa}.mat")
                        ?? throw new FileNotFoundException($"Ez dago M_Seinalea_{jatorrizkoa}");
                    b = SeinaleMateriala(berria, aplikatu, aldaketak, egiaztapenak);
                }

                // A11.11: kartel fisikoak ate-seinale guztietan: aldaketarik gabeko geletan ere (M_Seinalea_<ID> badago), testu berarekin.
                string idLarria = id.ToUpperInvariant();
                Material jFisikoa = j ?? AssetDatabase.LoadAssetAtPath<Material>($"{SeinaleMaterialak}/M_Seinalea_{idLarria}.mat");
                gelak.Add(new NarratibaMisioa.GelaIzena
                {
                    Id = id, Izena = izena, Jatorrizkoa = jFisikoa, Berria = b, Kodea = berria ?? jatorrizkoa ?? idLarria,
                    JatorrizkoId = jatorrizkoa ?? idLarria, Kolorea = SailKolorea(id),
                });
            }

            // A14.2: aurrefabrikatu bat falta bada (adib. XaniTresna exekutatu gabe), aplikatzean errore argia (ez NPC hutsik).
            GameObject Behar(string gakoa) => aurrefab[gakoa] != null || !aplikatu ? aurrefab[gakoa] : throw new FileNotFoundException($"Aurrefabrikatua falta da: {gakoa}");
            var piezak = d.Piezak.Select(p => new NarratibaMisioa.Pieza { Izena = p.Izena, Aurrefab = Behar(p.Aurrefab), Lekua = p.Lekua, Yaw = p.Yaw }).ToList();
            var dokumentuak = d.Dokumentuak.Select(x =>
            {
                if (!File.Exists($"{NarratibaTresna.Karpeta}/DOK_{x.Id}.asset") && aplikatu)
                {
                    throw new FileNotFoundException($"Ez dago DOK_{x.Id}");
                }

                return new NarratibaMisioa.Dokumentua { Id = x.Id, Aurrefab = aurrefab[x.Aurrefab], Lekua = x.Lekua, Yaw = x.Yaw };
            }).ToList();
            var npcak = d.Npcak.ToList();
            int npcBerria = 0;
            foreach (NarratibaMisioa.Npc n in npcak.Where(n => !n.Esleitu))
            {
                (string a, Vector3 l, float y) = d.NpcBerriak[npcBerria++];
                n.Aurrefab = Behar(a);
                n.Lekua = l;
                n.Yaw = y;
            }

            var datuak = ScriptableObject.CreateInstance<NarratibaMisioa>();
            datuak.name = $"NA_{d.Eszena}";
            datuak.Ezarri(d.Eszena, gelak, d.Faseak, d.Ezkutatu, piezak, new List<NarratibaMisioa.Testua>(), dokumentuak, npcak, d.Baldintzak, d.Gertaerak);
            datuak.SeinaleKartelaEzarri(AssetDatabase.LoadAssetAtPath<GameObject>(A11AtrezzoTresna.SeinaleBidea));
            string bidea = $"{NarratibaTresna.Karpeta}/NA_{d.Eszena}.asset";
            var dagoena = AssetDatabase.LoadAssetAtPath<NarratibaMisioa>(bidea);
            if (dagoena != null && EditorJsonUtility.ToJson(dagoena) == EditorJsonUtility.ToJson(datuak))
            {
                egiaztapenak.Add($"{bidea}: eguneratuta ({gelak.Count} gela, {d.Faseak.Count} fase, {piezak.Count} pieza, {dokumentuak.Count} dokumentu, {npcak.Count} NPC)");
                UnityEngine.Object.DestroyImmediate(datuak);
                return;
            }

            aldaketak.Add($"{(dagoena == null ? "Berria" : "Eguneratua")}: {bidea} ({gelak.Count} gela, {d.Faseak.Count} fase, {piezak.Count} pieza, {dokumentuak.Count} dokumentu, {npcak.Count} NPC, "
                          + $"{d.Gertaerak.Count} gertaera)");
            if (!aplikatu)
            {
                UnityEngine.Object.DestroyImmediate(datuak);
                return;
            }

            if (dagoena == null)
            {
                AssetDatabase.CreateAsset(datuak, bidea);
            }
            else
            {
                EditorUtility.CopySerialized(datuak, dagoena);
                dagoena.name = $"NA_{d.Eszena}";
                EditorUtility.SetDirty(dagoena);
                UnityEngine.Object.DestroyImmediate(datuak);
            }
        }
    }
}
