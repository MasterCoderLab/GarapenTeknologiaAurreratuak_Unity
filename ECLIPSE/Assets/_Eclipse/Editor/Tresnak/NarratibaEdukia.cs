using System.Collections.Generic;
using Eclipse.Narratiba;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11: narratibaren edukia (iturri bakarra: hemendik sortzen dira Resources/Narratiba-ko aktiboak NarratibaTresna-rekin).
    /// Pertsonaia fikziozkoa: Dr. Ander Iruzkieta (izena eta itxura asmatuak; ez dagokio inongo pertsona errealari). Testuak euskaraz.
    /// Banderak: irakaslea_lagun / irakaslea_zalantza / irakaslea_haserre / irakaslea_etsai, kodea_ezagutzen, dok_commit, protokoloa_ezagutzen.
    /// </summary>
    internal static class NarratibaEdukia
    {
        public const string IrakasleIzena = "Dr. Ander Iruzkieta";
        public const string IrakasleRola = "Irakasle-ikertzailea  ·  2AG3 Garapen Laborategia";

        private static NarratibaEkintza B(params string[] banderak) => new NarratibaEkintza { Banderak = banderak };

        private static ElkarrizketaNodoa N(string id, string testua, string jarraitu = "", bool alerta = false, NarratibaEkintza ekintza = null, string hizlaria = "") =>
            new ElkarrizketaNodoa { Id = id, Testua = testua, Jarraitu = jarraitu, Alerta = alerta, Ekintza = ekintza ?? new NarratibaEkintza(), Hizlaria = hizlaria };

        /// <summary>A14: ariketa-nodoa: galdera, kode-panelean erakusten den kodea eta erantzunak.</summary>
        private static ElkarrizketaNodoa K(string id, string testua, string kodea, params ElkarrizketaErantzuna[] erantzunak) =>
            new ElkarrizketaNodoa { Id = id, Testua = testua, Kodea = kodea, Erantzunak = new List<ElkarrizketaErantzuna>(erantzunak), Ekintza = new NarratibaEkintza() };

        /// <summary>A14.1: irakaslearen lehen ariketa (array bateko handiena).</summary>
        public const string IrakasleKodea1 =
            "public int handiena(int[] zenbakiak) {\n"
            + "    int max = zenbakiak[0];\n"
            + "    for (int z : zenbakiak) {\n"
            + "        if (z > max) {\n"
            + "            max = z;\n"
            + "        }\n"
            + "    }\n"
            + "    return max;\n"
            + "}";

        /// <summary>A14.1: irakaslearen bigarren ariketa (ArrayList bat korritu eta izen bat bilatu).</summary>
        public const string IrakasleKodea2 =
            "public boolean badago(ArrayList<String> ikasleak, String izena) {\n"
            + "    for (String ikaslea : ikasleak) {\n"
            + "        if (ikaslea.equalsIgnoreCase(izena)) {\n"
            + "            return true;\n"
            + "        }\n"
            + "    }\n"
            + "    return false;\n"
            + "}";

        /// <summary>A14.2: XANI-ren XML dokumentua (bi galderetan berbera).</summary>
        public const string XaniXml =
            "<ikasleak>\n"
            + "    <ikaslea>\n"
            + "        <izena>HypJo</izena>\n"
            + "        <taldea>2AG3</taldea>\n"
            + "    </ikaslea>\n"
            + "</ikasleak>";

        /// <summary>A14.2: lehen galdera (DOM: DocumentBuilder eta elementuak etiketaz). Hutsunea: getElementsByTagName.</summary>
        public const string XaniKodea1 = XaniXml + "\n---\n"
            + "DocumentBuilder db = DocumentBuilderFactory.newInstance()\n"
            + "        .newDocumentBuilder();\n"
            + "Document doc = db.parse(new File(\"ikasleak.xml\"));\n"
            + "NodeList ikasleak = doc.______(\"ikaslea\");";

        /// <summary>A14.2: bigarren galdera (getTextContent: edukia, ez etiketa).</summary>
        public const string XaniKodea2 = XaniXml + "\n---\n"
            + "Element ikaslea = (Element) ikasleak.item(0);\n"
            + "String izena = ikaslea.getElementsByTagName(\"izena\")\n"
            + "        .item(0).getTextContent();\n"
            + "String taldea = ikaslea.getElementsByTagName(\"taldea\")\n"
            + "        .item(0).getTextContent();\n"
            + "System.out.println(izena + \" · \" + taldea);";

        public const string XaniIzena = "XANI";
        public const string XaniRola = "Irakaslea (ohia)  ·  Datu Atzipena eta XML";

        // ---------- A14.5 (30/11): Java azterketa (M1), LANA eta datu-basea (M2). Pertsonaiak eta datu-basea fikziozkoak; ariketak simulatuak. ----------
        public const string AzterketaIzena = "2AG3 · AZTERKETA";
        public const string AzterketaRola = "Java azterketa finala  ·  Ikasgelako terminala";
        public const string LanaIzena = "LANA";
        public const string LanaRola = "Irakaslea  ·  Datu-baseak (2AG3)";
        public const string DbIzena = "ECLIPSE-DB";
        public const string DbRola = "Datu-base zerbitzaria  ·  Gorabehera #2711";

        /// <summary>A14.5: 1. ariketa (ArrayList bat foreach batean aldatzea: ConcurrentModificationException).</summary>
        public const string JavaKodea1 =
            "// Izenik gabeko ikasleak zerrendatik kendu.\n"
            + "public void garbitu(ArrayList<String> ikasleak) {\n"
            + "    for (String izena : ikasleak) {\n"
            + "        if (izena.isBlank()) {\n"
            + "            ikasleak.remove(izena);   // ConcurrentModificationException\n"
            + "        }\n"
            + "    }\n"
            + "}";

        /// <summary>A14.5: 2. ariketa (balidazio-akats logikoa: || eta &amp;&amp;).</summary>
        public const string JavaKodea2 =
            "// Nota baliozkoa da 0 eta 10 artean badago (biak barne).\n"
            + "public boolean notaZuzena(double nota) {\n"
            + "    return nota >= 0 || nota <= 10;\n"
            + "}\n\n"
            + "notaZuzena(-5);   // true (okerra!)\n"
            + "notaZuzena(42);   // true (okerra!)";

        /// <summary>A14.5: 3. ariketa (JDBC: Statement eta kateatzea → SQL injekzioa) eta injekzioaren ondoriozko kontsulta.</summary>
        public const string JavaKodea3 =
            "public boolean sartu(Connection kon, String erabiltzailea, String pasahitza)\n"
            + "        throws SQLException {\n"
            + "    String h = hash(pasahitza);\n"
            + "    String sql = \"SELECT id FROM erabiltzaileak WHERE izena = '\"\n"
            + "            + erabiltzailea + \"' AND pasahitza_hash = '\" + h + \"'\";\n"
            + "    Statement st = kon.createStatement();\n"
            + "    ResultSet rs = st.executeQuery(sql);\n"
            + "    return rs.next();\n"
            + "}\n---\n"
            + "-- erabiltzailea:  ' OR '1'='1' --\n"
            + "SELECT id FROM erabiltzaileak\n"
            + " WHERE izena = '' OR '1'='1' -- ' AND pasahitza_hash = '...'";

        /// <summary>A14.5: 3. ariketako konponbide hautagaiak (A, B, C).</summary>
        public const string JavaKodea3Aukerak =
            "// A\n"
            + "String sql = \"SELECT id FROM erabiltzaileak WHERE izena = '\"\n"
            + "    + erabiltzailea.replace(\"'\", \"\")\n"
            + "    + \"' AND pasahitza_hash = '\" + h + \"'\";\n"
            + "Statement st = kon.createStatement();\n---\n"
            + "// B\n"
            + "PreparedStatement ps = kon.prepareStatement(\n"
            + "    \"SELECT id FROM erabiltzaileak WHERE izena = ? AND pasahitza_hash = ?\");\n---\n"
            + "// C\n"
            + "String sql = (\"SELECT id FROM erabiltzaileak WHERE izena = '\"\n"
            + "    + erabiltzailea + \"' AND pasahitza_hash = '\" + h + \"'\").toUpperCase();";

        /// <summary>A14.5: 4. ariketa (PreparedStatement: parametroak lotu; JDBC-n 1etik hasita).</summary>
        public const string JavaKodea4 =
            "PreparedStatement ps = kon.prepareStatement(\n"
            + "    \"SELECT id FROM erabiltzaileak WHERE izena = ? AND pasahitza_hash = ?\");\n"
            + "// ______\n"
            + "ResultSet rs = ps.executeQuery();\n"
            + "return rs.next();";

        /// <summary>A14.5: Statement eta PreparedStatement-en arteko aldea (azterketaren amaiera).</summary>
        public const string JavaKodeaKonparaketa =
            "// OKERRA: Statement. Erabiltzailearen testua SQL kodearen parte da.\n"
            + "Statement st = kon.createStatement();\n"
            + "st.executeQuery(\"SELECT id FROM erabiltzaileak WHERE izena = '\"\n"
            + "    + erabiltzailea + \"'\");\n---\n"
            + "// ZUZENA: PreparedStatement. SQL finkoa; datuak parametro gisa.\n"
            + "PreparedStatement ps = kon.prepareStatement(\n"
            + "    \"SELECT id FROM erabiltzaileak WHERE izena = ? AND pasahitza_hash = ?\");\n"
            + "ps.setString(1, erabiltzailea);\n"
            + "ps.setString(2, h);\n"
            + "ResultSet rs = ps.executeQuery();";

        /// <summary>A14.5: datu-basearen sarbide-erregistroak (injekzioa aurkitzean, M1).</summary>
        public const string SarbideLoga =
            "ordua    | erabiltzailea | ekintza                            | emaitza\n"
            + "---------+---------------+------------------------------------+--------\n"
            + "03:12:41 | ' OR '1'='1'  | saioa hasi (eclipse_app kontua)    | ONARTUA\n"
            + "03:13:02 | eclipse_app   | UPDATE esperimentuak SET emaitza   | 3 err.\n"
            + "03:13:05 | eclipse_app   | DELETE FROM sarbide_erregistroak   | UKATUA\n"
            + "(3 errenkada)";

        /// <summary>A14.5: ECLIPSE-ren datu-base fikziozkoaren eskema (M2).</summary>
        public const string DbEskema =
            "CREATE TABLE sektoreak (id INT PRIMARY KEY, izena VARCHAR(40));\n"
            + "CREATE TABLE zientzialariak (id INT PRIMARY KEY, abizena VARCHAR(40),\n"
            + "    sektorea_id INT REFERENCES sektoreak(id));\n"
            + "CREATE TABLE esperimentuak (id INT PRIMARY KEY, izena VARCHAR(40),\n"
            + "    emaitza VARCHAR(20), zientzialari_id INT REFERENCES zientzialariak(id),\n"
            + "    aldatua DATETIME, aldatzailea VARCHAR(30));\n"
            + "CREATE TABLE erabiltzaileak (id INT PRIMARY KEY, izena VARCHAR(30),\n"
            + "    pasahitza_hash CHAR(64));\n"
            + "CREATE TABLE sarbide_erregistroak (id INT PRIMARY KEY, ordua DATETIME,\n"
            + "    erabiltzaile_id INT REFERENCES erabiltzaileak(id), ekintza VARCHAR(80));";

        public const string DbP1 =
            "-- A\n"
            + "SELECT * FROM esperimentuak;\n---\n"
            + "-- B\n"
            + "SELECT id, izena, emaitza FROM esperimentuak\n"
            + " WHERE aldatzailea = 'eclipse_app' AND aldatua >= '2026-11-27 03:12';\n---\n"
            + "-- C\n"
            + "DELETE FROM esperimentuak WHERE aldatzailea = 'eclipse_app';";

        public const string DbP1Emaitza =
            "id | izena            | emaitza   | aldatua\n"
            + "---+------------------+-----------+--------------------\n"
            + "4  | Esperimentua 004 | EGONKORRA | 2026-11-27 03:13:02\n"
            + "7  | Esperimentua 007 | EZEZTATUA | 2026-11-27 03:13:02\n"
            + "12 | Esperimentua 012 | EGONKORRA | 2026-11-27 03:13:03\n"
            + "(3 errenkada)";

        public const string DbP2 =
            "SELECT e.izena, z.abizena, s.izena AS sektorea\n"
            + "  FROM esperimentuak e\n"
            + "  INNER JOIN zientzialariak z ON ______\n"
            + "  INNER JOIN sektoreak s ON z.sektorea_id = s.id\n"
            + " WHERE e.aldatzailea = 'eclipse_app' AND e.aldatua >= '2026-11-27 03:12';";

        public const string DbP2Emaitza =
            "izena            | abizena | sektorea\n"
            + "-----------------+---------+------------\n"
            + "Esperimentua 004 | Olano   | Erreaktorea\n"
            + "Esperimentua 007 | Zabala  | Laborategia\n"
            + "Esperimentua 012 | Olano   | Erreaktorea\n"
            + "(3 errenkada)";

        public const string DbP3 =
            "-- A\n"
            + "DELETE FROM esperimentuak;\n"
            + "INSERT INTO esperimentuak SELECT * FROM babeskopia.esperimentuak;\n---\n"
            + "-- B\n"
            + "START TRANSACTION;\n"
            + "UPDATE esperimentuak e\n"
            + "  JOIN babeskopia.esperimentuak b ON b.id = e.id\n"
            + "   SET e.emaitza = b.emaitza, e.aldatzailea = 'lana'\n"
            + " WHERE e.aldatzailea = 'eclipse_app' AND e.aldatua >= '2026-11-27 03:12';\n"
            + "-- 3 errenkada aldatuta: egiaztatuta\n"
            + "COMMIT;\n---\n"
            + "-- C\n"
            + "UPDATE esperimentuak SET emaitza = 'ARRISKUTSUA';";

        public const string DbP3Emaitza =
            "id | izena            | emaitza     | egoera\n"
            + "---+------------------+-------------+-----------------\n"
            + "4  | Esperimentua 004 | ARRISKUTSUA | BERRESKURATUA\n"
            + "7  | Esperimentua 007 | AKTIBOA     | BERRESKURATUA\n"
            + "12 | Esperimentua 012 | ARRISKUTSUA | PARAMETRORIK EZ\n"
            + "(3 errenkada · COMMIT ondo)";

        public const string DbOharra =
            "SELECT id, oharrak FROM babeskopia.esperimentuak WHERE id = 4;\n---\n"
            + "id | oharrak\n"
            + "---+-------------------------------------------------------------------\n"
            + "4  | Protocol Zero-ren parametro osoak EZ daude datu-basean.\n"
            + "   | Ikus erreaktoreko dokumentazioa: /erreaktorea/protokoloa_zero.xml\n"
            + "   | Arduraduna: XANI (Datu Atzipena eta XML)\n"
            + "(1 errenkada)";

        /// <summary>
        /// A14.5: LANA-ren erantzun okerraren erreakzioa: hiru jarraipen, bakarra ikusgai akats-kopuruaren arabera (banderak):
        /// 1. akatsa → hurrengo galdera; 2.a → haserre-oihua eta hurrengoa; 3.a → eroaldia (eraldaketa). Partida gorde eta jarraitzean ere bai.
        /// </summary>
        private static ElkarrizketaNodoa LanaOker(string id, string testua, string hurrengoa, string haserrea) =>
            new ElkarrizketaNodoa
            {
                Id = id, Testua = testua, Alerta = true, Ekintza = new NarratibaEkintza(),
                Erantzunak = new List<ElkarrizketaErantzuna>
                {
                    E("Barkatu, LANA...", hurrengoa, B("lana_oker_1"), baldintzaEz: "lana_oker_1"),
                    E("Barkatu... berriz ere.", haserrea, B("lana_oker_2"), "lana_oker_1", "lana_oker_2"),
                    E("LASAI, LANA! BACKUP BAT DAUKAGU!", "eroa_1", B("lana_oker_3"), "lana_oker_2"),
                },
            };

        private static ElkarrizketaErantzuna E(string testua, string hurrengoa, NarratibaEkintza ekintza = null, string baldintza = "", string baldintzaEz = "") =>
            new ElkarrizketaErantzuna { Testua = testua, Hurrengoa = hurrengoa, Ekintza = ekintza ?? new NarratibaEkintza(), Baldintza = baldintza, BaldintzaEz = baldintzaEz };

        public static List<(string Id, string Hizlaria, string Rola, string Hasiera, List<ElkarrizketaNodoa> Nodoak)> Elkarrizketak() =>
            new List<(string, string, string, string, List<ElkarrizketaNodoa>)>
            {
                ("irakaslea_1", IrakasleIzena, IrakasleRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Nor zara zu? Ez, ez esan... Zuk ukitu duzu Java kodea? Erreaktorearen kontrol-sisteman akats larria gertatu da!", "okerrena"),
                    N("okerrena", "Eta okerrena badakizu zein den? Kodeak ez dauka iruzkinik! Hiru mila lerro, eta iruzkin bakar bat ere ez!", "galdera"),
                    new ElkarrizketaNodoa
                    {
                        Id = "galdera", Testua = "Esadazu egia: zuk normalean iruzkinak idazten dituzu?",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Bai, beti dokumentatzen dut nire kodea.", "bai_1", B("irakaslea_lagun")),
                            E("Batzuetan, beharrezkoa denean.", "batzuetan_1", B("irakaslea_zalantza")),
                            E("Ez, ez dut inoiz iruzkinik idazten.", "ez_1", B("irakaslea_haserre")),
                            E("Commit-a ikusi dut: norbaitek babesa desgaitu zuen 02:43an.", "commit_1", B("irakaslea_lagun"), "dok_commit"),
                        },
                    },
                    // A14.1: «Bai» erantzunaren ondoren, bi ariketa (iruzkin zuzena aukeratu). Biak zuzen: lehengo bidea (kodea eta helburua).
                    // Hutsegite bat: erreakzio bereizia eta eraldaketa (lehengo "irakaslea_etsai" gertaera eta borroka, garaitzean kodea lurrean).
                    N("bai_1", "Azkenean, profesional bat instalazio honetan! Baina hitzak merkeak dira. Froga txiki bat: bi metodo, eta bakoitzari dagokion iruzkina aukeratuko duzu.", "ariketa_1"),
                    K("ariketa_1", "Lehenengoa. Zer egiten du metodo honek?", IrakasleKodea1,
                        E("// Arrayko zenbaki guztien batura itzultzen du.", "oker_1a"),
                        E("// Arrayko zenbakirik handiena itzultzen du.", "zuzen_1"),
                        E("// Erreaktorea abiarazten du. Seguruenik.", "oker_1b")),
                    N("zuzen_1", "Hori da! «max» gordetzen du, eta handiagoa aurkitzen duenean ordezkatzen du. Iruzkinak horixe esaten du: ez gehiago, ez gutxiago. Hurrengoa.", "ariketa_2"),
                    N("oker_1a", "Batura?! Non ikusten duzu batuketa bat? «max» aldagaia da, ez «guztira»! Ez... ez, ez, ez...", "eroa_1", alerta: true),
                    N("oker_1b", "Erreaktorea?! Metodo honek ez du ezer abiarazten! Zuk ere... zuk ere iruzkin gezurtiak idazten dituzu?!", "eroa_1", alerta: true),
                    K("ariketa_2", "Bigarrena. ArrayList bat korritzen du. Zer egiten du?", IrakasleKodea2,
                        E("// Ikasle guztiak zerrendatik ezabatzen ditu.", "oker_2b"),
                        E("// Zerrendako lehen ikaslearen izena itzultzen du.", "oker_2a"),
                        E("// Izena zerrendan dagoen ala ez itzultzen du, maiuskulak eta minuskulak bereizi gabe.", "zuzen_2")),
                    N("zuzen_2", "Zuzena: aurkitzen badu, true; bestela, false. Ikusten? Iruzkin on batek ez du kodea errepikatzen: zertarako den azaltzen du.", "bai_2"),
                    N("oker_2a", "Lehen ikaslea?! «boolean» bat itzultzen du, ez String bat! Sinadura irakurtzen ere ez dakizu?!", "eroa_1", alerta: true),
                    N("oker_2b", "Ezabatu?! Ez dago «remove» bakar bat ere! Asmatzen ari zara... ASMATZEN ARI ZARA!", "eroa_1", alerta: true),
                    N("eroa_1", "Iruzkin oker bat iruzkinik eza baino okerragoa da... Hurrengo garatzaileari gezurra esaten diozu. Erreaktoreari gezurra esaten diozu!", "eroa_2", alerta: true),
                    N("eroa_2", "Ahotsak berriro... kodeak oihu egiten du... ZUK EZ DAKIZU KODEA IRAKURTZEN!", "", alerta: true,
                        ekintza: new NarratibaEkintza { Banderak = new[] { "irakaslea_etsai" }, Gertaera = "irakaslea_etsai" }),
                    N("bai_2", "Entzun. Gauean norbaitek ErreaktoreKontrola.java aldatu zuen. Iruzkinik gabe, testik gabe, «konpondu» mezu bakarrarekin.", "bai_3"),
                    N("bai_3", "Zerbitzari-gelako logetan dago froga. Hartu nire sarbide-kodea eta egiaztatu zuk zeuk. Ni hemen geratuko naiz: arbela ez dago amaituta.", "",
                        ekintza: new NarratibaEkintza { Banderak = new[] { "kodea_ezagutzen" }, Dokumentua = "dok_irakaslea_kodea", Helburua = "irakaslea" }),
                    N("batzuetan_1", "Batzuetan?! Kodea ez da zuretzat bakarrik idazten. Bihar beste norbaitek irakurriko du... edo erreaktore batek exekutatuko du!", "batzuetan_2"),
                    new ElkarrizketaNodoa
                    {
                        Id = "batzuetan_2", Testua = "Proba txiki bat. Zer egiten du metodo honek?\n\n    public void abiaraziErreaktorea()",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Erreaktorea abiarazten du, noski.", "batzuetan_3"),
                            E("Ez dakit. Ez dauka iruzkinik.", "batzuetan_4", B("irakaslea_lagun")),
                        },
                    },
                    N("batzuetan_3", "Hori uste zenuen, ezta? Barruan Protokolo Zeroa desgaitzen du! Horregatik behar dira iruzkinak.", "bai_2", ekintza: B("irakaslea_lagun")),
                    N("batzuetan_4", "HORI DA! Ikusten? Iruzkinik gabe, inork ez daki ezer. Zuk ulertu duzu, behintzat.", "bai_2"),
                    N("ez_1", "Inoiz... ez?", "ez_2", alerta: true),
                    N("ez_2", "Zu zara! Zuk idatzi duzu kode hori! Erreaktorea, nire ikasleak, esperimentua... dena zure erruz!", "ez_3", alerta: true),
                    N("ez_3", "Ahotsak entzuten ditut... kodeak hitz egiten dit... IRUZKINIK GABE! IRUZKINIK GABE!", "", alerta: true,
                        ekintza: new NarratibaEkintza { Banderak = new[] { "irakaslea_etsai" }, Gertaera = "irakaslea_etsai" }),
                    N("commit_1", "Ikusi duzu zuk ere? Orduan ez nago zoratuta... Bai: norbaitek esperimentua jarri zuen erreaktorearen segurtasunaren aurretik.", "bai_3"),
                }),
                ("irakaslea_2", IrakasleIzena, IrakasleRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    new ElkarrizketaNodoa
                    {
                        Id = "hasiera", Testua = "Zer gehiago behar duzu? Arbela ia amaituta dago.",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zer da 2AG3 proiektua?", "proiektua"),
                            E("Zer da Protocol Zero?", "protokoloa"),
                            E("Zergatik jarraitzen duzu hemen?", "zergatik"),
                            E("Zergatik Java, eta ez Python?", "java"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("proiektua", "2AG3 ez da gela arrunt bat. Ikasleen praktikak erreaktorearen benetako sisteman exekutatzen dira: Java, datu-baseak, sareak... Kode onak energia sortzen du. Kode txarrak...", "hasiera"),
                    N("protokoloa", "Azken babesa: nukleoa itzali eta instalazioa isolatu. Hiru kontsoletatik egonkortu, eta kontrol-gelan berretsi. Baina norbaitek baldintza bat gehitu zion...", "hasiera",
                        ekintza: B("protokoloa_ezagutzen")),
                    N("zergatik", "Nire ikasleak hemen daude oraindik... nolabait. Sistemaren barruan. Esperimentua gelditzen badugu, haiek ere...", "hasiera", alerta: true),
                    N("java", "Python-ek ez ditu giltzak erabiltzen. Eta erreaktore batek giltzak behar ditu: asko, eta ondo itxita. ...Txantxa bat zen. Gaur ez dago barrerako gogorik.", "hasiera"),
                }),
                // ---------- A14.2 (30/11): XANI (fikziozkoa, parodia; ez dagokio inongo pertsona errealari), M3 iparraldeko kontrol gelan ----------
                // Topaketa: labanarekin hurbiltzen da (XaniKontrola); amaiera guztiek "xani_proba" (terminala erabilgarri).
                ("xani_m3", XaniIzena, XaniRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    // A14.5: LANA-ren datu-basetik berreskuratutako erregistroek erreaktoreko XML-ra eraman dute HypJo (protokoloa_zero.xml).
                    N("hasiera", "Ikasle bat... IKASLE BAT! LANA-ren datu-basetik zatoz, ezta? Protocol Zero-ren XML-a nahi duzu! Baina lehenik... non dago XML fitxategia?!", "hypjo_1", alerta: true),
                    N("hypjo_1", "protokoloa_zero.xml, erregistroek diote zuk daukazula. Lasai... utzi labana hori.", "xani_2", hizlaria: "HypJo"),
                    N("xani_2", "Java gabe ezin zara hemendik atera! DOM erabili behar duzu! Ez al duzu ezer ikasi?", "hypjo_2", alerta: true),
                    N("hypjo_2", "PROGRAMATZAILEA NAIZ NI!", "xani_3", hizlaria: "HypJo"),
                    N("xani_3", "Programatzailea... hi-hi-hi. Denek hori diote, Datu Atzipena gainditu aurretik. Erakutsiko didazu.", "galdera"),
                    new ElkarrizketaNodoa
                    {
                        Id = "galdera", Testua = "Terminal hori ikusten duzu? Han dago ikasleak.xml. Javarekin irakurri behar duzu, nire bi galderei erantzunez. Prest?",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Bai. Erakutsi XML hori.", "prest"),
                            E("XML? Gaur egun JSON erabiltzen da.", "json"),
                            E("Ez daukat denborarik zure jokoetarako.", "denbora"),
                        },
                    },
                    N("prest", "Ondo... ONDO! Terminalera. Eta gogoratu: DocumentBuilder... edo ez. Hi-hi.", "", ekintza: B("xani_proba")),
                    N("json", "JSON?! Giltzak eta komatxoak, eskemarik gabe! Terminalera, ORAIN!", "", alerta: true, ekintza: B("xani_proba")),
                    N("denbora", "Denbora? Hemen ez dago denborarik. Erreaktorea bezala. Terminalera, ikaslea!", "", alerta: true, ekintza: B("xani_proba")),
                }),
                ("xani_2", XaniIzena, XaniRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Zertan zaude? TERMINALERA! ikasleak.xml ez da bere kabuz irakurtzen!", "", alerta: true),
                }),
                // Terminaleko proba (XaniTerminala, XANI hizlari): bi galdera; hutsegiteak hasierara (barre eta berriro); biak zuzen: eroaldia eta
                // "xani_etsai" gertaera (IrakasleEtsaia: aizkora hartu eta buruzagi txikia).
                ("xani_terminala", XaniIzena, XaniRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    K("hasiera", "Lehen galdera: zein metodok itzultzen ditu «ikaslea» elementu guztiak?", XaniKodea1,
                        E("`getElementById", "oker_1a"),
                        E("`getElementsByTagName", "zuzen_1"),
                        E("`findAllXML", "oker_1b")),
                    N("oker_1a", "ById?! XML honek ez du id atributurik! Eta Element bakarra itzultzen du, ez NodeList bat! Berriz!", "hasiera", alerta: true),
                    N("oker_1b", "findAllXML! Hi-hi-hi! Metodo hori zure ametsetan bakarrik dago! Berriz!", "hasiera"),
                    N("zuzen_1", "...Zuzena. Kasualitatea izango zen. Bigarrena!", "galdera_2"),
                    K("galdera_2", "Bigarren galdera: zer idazten du kode honek kontsolan?", XaniKodea2,
                        E("`izena · taldea", "oker_2a"),
                        E("`NullPointerException", "oker_2b"),
                        E("`HypJo · 2AG3", "zuzen_2")),
                    N("oker_2a", "Etiketen izenak?! getTextContent-ek edukia itzultzen du, ez etiketa! Hasieratik, BERRIZ!", "hasiera", alerta: true),
                    N("oker_2b", "Hi-hi... Nire kodean bai, beti. Baina zurean ez: elementu guztiak badaude! Hasieratik!", "hasiera"),
                    N("zuzen_2", "HypJo... 2AG3. Zuzena. Zu... zuk... EZINEZKOA DA!", "eroa_2", alerta: true),
                    N("eroa_2", "NIRE JAVA KODEA GAINDITU DUZU! Ikasle batek!", "eroa_3", alerta: true),
                    N("eroa_3", "XML-A EZ ZENUEN HAIN AZKAR IRAKURRI BEHAR!", "", alerta: true,
                        ekintza: new NarratibaEkintza { Banderak = new[] { "xani_etsai" }, Gertaera = "xani_etsai" }),
                }),
                // ---------- A14.5 (30/11): Java azterketa finala (M1, ikasgelako terminala; Iruzkieta lagun edo garaituta) ----------
                // Lau galdera (hiru ariketa, hirugarrena bi urratsetan): okerrek azalpena eta galdera bera berriz; amaieran injekzioaren arrastoa
                // (sarbide-erregistroak) eta lotura M2-rekin. Banderak: java_azterketa_eginda (helburua "azterketa", NA_-ko gertaera).
                ("java_azterketa", AzterketaIzena, AzterketaRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "AZTERKETA FINALA · JAVA. Hiru ariketa: kode-zatiak zuzendu. Erantzun okerrek ez dute puntu-kenketarik: azalpena eta berriz saiatu.", "a1"),
                    K("a1", "1. ariketa. Metodoak salbuespen bat jaurtitzen du (ikus 5. lerroa). Zein zatik ordezkatzen du for begizta osoa?", JavaKodea1,
                        E("`ikasleak.removeIf(izena -> izena.isBlank());", "a1_zuzen"),
                        E("`try { /* for berbera */ } catch (Exception e) { }", "a1_oker_a"),
                        E("`ikasleak.clear();", "a1_oker_b")),
                    N("a1_zuzen", "Zuzena. removeIf-ek zerrenda modu seguruan aldatzen du (Iterator.remove() ere balio du). foreach batean zerrenda bera aldatzeak salbuespena eragiten du.", "a2"),
                    N("a1_oker_a", "Salbuespena isilarazi? Begizta lehen ezabaketan gelditzen da, eta akatsa ezkutatuta geratzen da. Gainera, catch hutsik bat... ez, mesedez. Berriz.", "a1", alerta: true),
                    N("a1_oker_b", "clear()-ek ikasle GUZTIAK kentzen ditu, ez izenik gabekoak bakarrik. Ikasgela hutsik geratu da. Berriz.", "a1", alerta: true),
                    K("a2", "2. ariketa. notaZuzena(-5) eta notaZuzena(42) true dira. Zein da itzuli behar den baldintza?", JavaKodea2,
                        E("`return nota >= 0 && nota <= 10;", "a2_zuzen"),
                        E("`return nota > 0 && nota < 10;", "a2_oker_a"),
                        E("`return nota == 10;", "a2_oker_b")),
                    N("a2_zuzen", "Zuzena. || erabiliz, edozein zenbakik betetzen du bi baldintzetako bat. && behar da: biak batera.", "a3"),
                    N("a2_oker_a", "Gertu, baina 0 eta 10 kanpoan geratzen dira. Iruzkinak «biak barne» dio: >= eta <= behar dira. Berriz.", "a2", alerta: true),
                    N("a2_oker_b", "Denok hamarreko bat? Irakasle guztien ametsa... baina 7,5 ere nota baliozkoa da. Berriz.", "a2", alerta: true),
                    new ElkarrizketaNodoa
                    {
                        Id = "a3", Kodea = JavaKodea3, Jarraitu = "a3_galdera", Ekintza = new NarratibaEkintza(),
                        Testua = "3. ariketa: saioa hasteko metodoa (JDBC). Norbaitek erabiltzaile gisa  ' OR '1'='1' --  idatzi zuen eta pasahitzik gabe sartu zen. Begiratu zer kontsulta sortzen den.",
                    },
                    K("a3_galdera", "Hiru konponbide proposatu dira. Zein da zuzena?", JavaKodea3Aukerak,
                        E("`A · erabiltzailea.replace(\"'\", \"\")", "a3_oker_a"),
                        E("`B · kon.prepareStatement(\"... izena = ? AND pasahitza_hash = ?\")", "a3_zuzen"),
                        E("`C · (...).toUpperCase()", "a3_oker_c")),
                    N("a3_zuzen", "Zuzena. PreparedStatement-ek SQL agindua aurretik prestatzen du, eta ? bakoitza balio gisa bidaltzen da, inoiz ez SQL kode gisa.", "a4"),
                    N("a3_oker_a", "Komatxoak kenduta, O'Connor izeneko ikaslea ezin da sartu, eta etxeko iragazkiek beti dute zuloren bat. Ez asmatu iragazkirik: parametroak erabili. Berriz.", "a3_galdera", alerta: true),
                    N("a3_oker_c", "Letra larriz idatzitako injekzioa injekzioa da oraindik: ' OR '1'='1' --  bera da. Berriz.", "a3_galdera", alerta: true),
                    K("a4", "Azken zatia: nola lotzen dira datuak ? parametroekin?", JavaKodea4,
                        E("`ps.setString(1, erabiltzailea); ps.setString(2, h);", "a4_zuzen"),
                        E("`ps.setString(0, erabiltzailea); ps.setString(1, h);", "a4_oker_a"),
                        E("`ps.executeQuery(erabiltzailea + h);", "a4_oker_b")),
                    N("a4_oker_a", "JDBC-n parametroak 1etik hasten dira, ez 0tik. SQLException bat, eta saioa itxita. Berriz.", "a4", alerta: true),
                    N("a4_oker_b", "Berriz kateatzen? PreparedStatement batean executeQuery(String) deitzeak SQLException jaurtitzen du... eta irakasleari bihotzekoa. Berriz.", "a4", alerta: true),
                    new ElkarrizketaNodoa
                    {
                        Id = "a4_zuzen", Kodea = JavaKodeaKonparaketa, Jarraitu = "aurkikuntza_1", Ekintza = new NarratibaEkintza(),
                        Testua = "AZTERKETA GAINDITUTA. Statement-ekin, erabiltzaileak idatzitakoa SQL kodearen parte bihurtzen da. PreparedStatement-ekin, datuak datuak dira.",
                    },
                    new ElkarrizketaNodoa
                    {
                        Id = "aurkikuntza_1", Kodea = SarbideLoga, Jarraitu = "aurkikuntza_2", Alerta = true, Ekintza = new NarratibaEkintza(),
                        Testua = "ABISUA: kode bera ECLIPSE-ren datu-base zerbitzarian dago, produkzioan. Sarbide-erregistroak egiaztatzen... Bat-etortzeak aurkitu dira.",
                    },
                    N("aurkikuntza_2", "Ez da ariketa bat... Norbaitek akats hau erabili zuen! 03:12an sartu zen, eta minutu batean esperimentuen erregistroak aldatu zituen.", "aurkikuntza_3", hizlaria: "HypJo"),
                    N("aurkikuntza_3", "Datu-basearen arduraduna: LANA irakaslea (Datu-baseak, 2AG3). Azken kokapena: ENERGIA SEKTOREA, kontrol gela.", "", alerta: true,
                        ekintza: new NarratibaEkintza { Banderak = new[] { "java_azterketa_eginda" }, Dokumentua = "dok_sql_erregistroa" }),
                }),
                // ---------- A14.5: LANA (M2, energia kontrol gela; fikziozkoa, parodia) ----------
                // Azalpena (injekzioa, baimen gehiegi, osotasuna, Protocol Zero) eta lau galdera (PRIMARY KEY, INNER JOIN/FK, pribilegio minimoa,
                // ROLLBACK). Okerrak banderekin pilatzen dira (LanaOker): 2.a haserre-oihua, 3.a eraldaketa ("lana_etsai"). ≤ 2 akats: aliatua.
                ("lana_m2", LanaIzena, LanaRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Ez hurbildu! ...Zu? 2AG3ko ikasle bat? Begiratu hau: esperimentuen taula osoa aldatuta! NORK EGIN DU KONTSULTA HAU?!", "hypjo_1", alerta: true),
                    N("hypjo_1", "Lasai! Java azterketan ikusi dut: saioa hasteko kodeak erabiltzailearen testua SQL kontsultan kateatzen zuen.", "lana_2", hizlaria: "HypJo"),
                    N("lana_2", "Kateatu... Bai. Norbaitek  ' OR '1'='1' --  idatzi zuen erabiltzaile gisa. Baldintza beti egia bihurtu zen, eta «--» ikurrak gainerakoa iruzkin bihurtu zuen. Pasahitzik gabe sartu zen.", "lana_3"),
                    N("lana_3", "Baina injekzio batek ez du instalazio osoa kontrolatzen: kontu horrek egin dezakeena bakarrik egin dezake. Arazoa: eclipse_app kontuak baimen GUZTIAK zituen. SELECT, UPDATE, DELETE... taula guztietan!", "lana_4", alerta: true),
                    N("lana_4", "Horrela aldatu zituzten esperimentuen erregistroak. 004 esperimentua «EGONKORRA» agertzen da orain, eta Protocol Zero-ren parametroak desagertu dira. Datuen osotasuna galduta! Ezin naiz ezertaz fidatu!", "lana_5", alerta: true),
                    N("lana_5", "...Itxaron. Ikasle bat zara, ezta? Lau galdera. Ondo erantzuten badituzu, elkarrekin konponduko dugu. Gaizki... ez dakit zer egingo dudan. Benetan, ez dakit.", "g1"),
                    K("g1", "Lehenengoa. esperimentuak taulan bi errenkadak id = 4 dute. Zer falta zen taulan?", "",
                        E("PRIMARY KEY bat id zutabean: balio bakarra eta ez-nulua.", "g1_zuzen"),
                        E("Ezer ez. DELETE FROM esperimentuak; eta berriz hasi.", "g1_oker_a"),
                        E("id zutabea VARCHAR bihurtu: testuak ez dira errepikatzen.", "g1_oker_b")),
                    N("g1_zuzen", "BAI! Gako nagusiak bikoiztuak eragozten ditu. Ikusten? Ez da hain zaila! Ai, poztu egin nauzu!", "g2"),
                    LanaOker("g1_oker_a", "WHERE GABE DELETE BAT?! BURUA GALDU DUZU?! Taula osoa ezabatuko zenuke, froga guztiekin!", "g2", "haserre_g2"),
                    LanaOker("g1_oker_b", "Testuak ez direla errepikatzen?! Idatzi «HypJo» bi aldiz eta kito! PRIMARY KEY BAT JARTZEA HAIN ZAILA AL DA?!", "g2", "haserre_g2"),
                    K("g2", "Bigarrena. Zer itzultzen du kontsulta honek?",
                        "SELECT e.izena, z.abizena\n  FROM esperimentuak e\n  INNER JOIN zientzialariak z ON e.zientzialari_id = z.id;",
                        E("Zientzialari bat duten esperimentuak bakarrik, bere zientzialariaren abizenarekin.", "g2_zuzen"),
                        E("Bi taulen errenkada guztiak, denak denekin konbinatuta.", "g2_oker_a"),
                        E("Ezer ez: JOIN batek WHERE bat behar du beti.", "g2_oker_b")),
                    N("g2_zuzen", "Zuzena! INNER JOIN-ek bat datozenak bakarrik itzultzen ditu. Eta zientzialari_id kanpo-gako bat da: FOREIGN KEY batek zientzialariak taularekin lotzen du.", "g3"),
                    LanaOker("g2_oker_a", "Hori CROSS JOIN bat da! Biderkadura kartesiarra! Mila esperimentu bider mila zientzialari: zerbitzaria negarrez dago!", "g3", "haserre_g3"),
                    LanaOker("g2_oker_b", "ON-ek egiten du lotura, ez WHERE-k! Nork irakatsi dizu hori?! Ez esan... ez esan ni izan nintzela.", "g3", "haserre_g3"),
                    K("g3", "Hirugarrena. eclipse_app aplikazioak saioak egiaztatu eta esperimentuak irakurri baino ez du behar. Zer baimen eman behar zitzaizkion?", "",
                        E("SELECT bakarrik, behar dituen tauletan: pribilegio minimoa.", "g3_zuzen"),
                        E("ALL PRIVILEGES, etorkizunean zerbait behar badu ere.", "g3_oker_a"),
                        E("root kontua bera: errazagoa da denontzat.", "g3_oker_b")),
                    N("g3_zuzen", "Horixe! Kontu bakoitzak behar duena bakarrik. Irakurtzeko baimena besterik ez balu, injekzioak ezin izango zuen ezer aldatu.", "g4"),
                    LanaOker("g3_oker_a", "Horixe bera egin zuten! Eta orain esperimentu guztiak aldatuta daude! «Etorkizunean»?! Etorkizuna orain da, eta txarra da!", "g4", "haserre_g4"),
                    LanaOker("g3_oker_b", "Root?! Denontzat?! Eta pasahitza «1234», ezta? Ez erantzun. EZ ERANTZUN.", "g4", "haserre_g4"),
                    K("g4", "Laugarrena. Zer gertatzen da ROLLBACK egitean?",
                        "START TRANSACTION;\nUPDATE esperimentuak SET emaitza = 'AMAITUTA' WHERE zientzialari_id = 3;\n-- ERROREA: zerbitzaria berrabiarazi da\nROLLBACK;",
                        E("Transakzioko aldaketak desegiten dira: COMMIT gabe, ez da ezer gordetzen.", "g4_zuzen"),
                        E("UPDATE-a berriz exekutatzen da, badaezpada.", "g4_oker_a"),
                        E("Datu-base osoa ezabatzen da, hutsetik hasteko.", "g4_oker_b")),
                    N("g4_zuzen", "ZUZENA! Transakzio batean, dena ala ezer ez. Horrela ez dira datuak erdizka aldatuta geratzen.", "amaiera"),
                    LanaOker("g4_oker_a", "Berriz?! ROLLBACK ez da «berriz saiatu» botoia! Desegin egiten du!", "amaiera", "haserre_amaiera"),
                    LanaOker("g4_oker_b", "Ezabatu?! Hori DROP DATABASE da, eta inork ez du hori idatziko nire aurrean. INORK!", "amaiera", "haserre_amaiera"),
                    N("haserre_g2", "PreparedStatement erabili behar zenuten! ...Ez, ez zen zuretzat. Arnasa. Hurrengoa.", "g2", alerta: true),
                    N("haserre_g3", "Bi akats! BI! NORK EGIN DU KONTSULTA HAU?! ...Lasai nago. LASAI NAGO. Hurrengoa.", "g3", alerta: true),
                    N("haserre_g4", "Bi akats... Nire datu-basea bezala: osotasunik gabe. Azkena. AZKENA!", "g4", alerta: true),
                    N("haserre_amaiera", "Bi akats. Ados. Ados... Ez naiz eroriko. Gaur ez.", "amaiera", alerta: true),
                    new ElkarrizketaNodoa
                    {
                        Id = "amaiera", Testua = "Lau galdera... Bukatu dugu.", Ekintza = new NarratibaEkintza(),
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Eskerrik asko, LANA. Elkarrekin konponduko dugu.", "lagun_1", baldintzaEz: "lana_oker_1"),
                            E("Hurrengoan hobeto egingo dut.", "lagun_2", baldintza: "lana_oker_1"),
                        },
                    },
                    N("lagun_1", "Azkenean, SQL dakien ikasle bat! Terminal horretan dago gorabehera. Babeskopia egiaztatua daukagu: konpon dezagun... transakzio batean!", "",
                        ekintza: B("lana_lagun")),
                    N("lagun_2", "Ez zara perfektua, baina hemen zaude, eta hori zerbait da. Terminala hor dago. Eta oraingoan, mesedez... WHERE-arekin.", "",
                        ekintza: B("lana_lagun")),
                    N("eroa_1", "Backup bat... BACKUP BAT?! Nork egiaztatu du?! Datuak ustelduta... ni ere ustelduta... ROLLBACK! ROLLBACK EGIN BEHAR DUT!", "eroa_2", alerta: true),
                    N("eroa_2", "EZIN DA DESEGIN! COMMIT EGINDA DAGO! COMMIT EGINDA!", "", alerta: true,
                        ekintza: new NarratibaEkintza { Banderak = new[] { "lana_etsai" }, Gertaera = "lana_etsai" }),
                }),
                // LANA aliatua (lana_lagun ondoren): laburpena, pista eta, gorabehera konpondu ondoren, XML-aren lotura (M3, XANI).
                ("lana_2", LanaIzena, LanaRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    new ElkarrizketaNodoa
                    {
                        Id = "hasiera", Testua = "Zer behar duzu? Datu-basea ez da bere kabuz konponduko.", Ekintza = new NarratibaEkintza(),
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zer gertatu zen zehazki?", "laburpena"),
                            E("Nola konpon dezaket?", "pista", baldintzaEz: "db_azterketa_eginda"),
                            E("Erregistroak berreskuratu ditugu!", "xml", baldintza: "db_azterketa_eginda"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("laburpena", "SQL injekzioa saioa hasteko kodean, eta baimen gehiegi zituen kontu bat. Injekzioa atea izan zen; baimenak, giltza guztiak.", "hasiera"),
                    N("pista", "Hiru urrats: aurkitu aldatutako erregistroak, lotu zientzialari eta sektoreekin JOIN batekin, eta berreskuratu babeskopiatik transakzio batean. WHERE-arekin!", "hasiera"),
                    N("xml", "Bai! Baina Protocol Zero-ren parametroak ez daude datu-basean: erreaktoreko XML dokumentuetan daude. XANI-k zaintzen ditu... Kontuz harekin: XML-arekin obsesionatuta dago.", "hasiera"),
                }),
                // ---------- A14.5: datu-basearen gorabehera (M2, LANA-ren ondoko terminala; LANA lagun edo garaituta egon arte blokeatuta) ----------
                // Hiru urrats: aldatutako erregistroak identifikatu, JOIN bidez lotu eta babeskopiatik transakzio batean berreskuratu. Okerrak: azalpena eta
                // urrats bera. Amaieran: erregistroen zati bat berreskuratuta eta XML-aren lotura (M3). Bandera: db_azterketa_eginda (helburua "datubasea").
                ("db_azterketa", DbIzena, DbRola, "hasiera", new List<ElkarrizketaNodoa>
                {
                    new ElkarrizketaNodoa
                    {
                        Id = "hasiera", Kodea = DbEskema, Jarraitu = "p1", Ekintza = new NarratibaEkintza(),
                        Testua = "GORABEHERA #2711 · Esperimentuen erregistroak aldatuta (eclipse_app, 11-27 03:13). Babeskopia egiaztatua: babeskopia.esperimentuak (11-26 23:00, SHA-256 ondo).",
                    },
                    K("p1", "1. urratsa: aurkitu erasotzaileak aldatutako erregistroak. Zein kontsulta?", DbP1,
                        E("`A · SELECT * FROM esperimentuak;", "p1_oker_a"),
                        E("`B · SELECT ... WHERE aldatzailea = 'eclipse_app' AND aldatua >= ...", "p1_zuzen"),
                        E("`C · DELETE FROM esperimentuak WHERE aldatzailea = 'eclipse_app';", "p1_oker_c")),
                    new ElkarrizketaNodoa
                    {
                        Id = "p1_zuzen", Kodea = DbP1Emaitza, Jarraitu = "p2", Ekintza = new NarratibaEkintza(),
                        Testua = "3 errenkada. Babeskopian, 004 eta 012 ARRISKUTSUA ziren, eta 007 AKTIBOA. Norbaitek arriskua ezkutatu zuen.",
                    },
                    N("p1_oker_a", "1 337 412 errenkada begiz irakurriko dituzu? Iragazi WHERE batekin: kontua eta ordua.", "p1", alerta: true),
                    N("p1_oker_c", "Identifikatu, ez ezabatu! Frogak suntsituko zenituzke. Eta transakziorik gabe, gainera.", "p1", alerta: true),
                    K("p2", "2. urratsa: lotu aldatutako esperimentuak beren zientzialari eta sektorearekin. Zer doa hutsunean?", DbP2,
                        E("`e.zientzialari_id = z.id", "p2_zuzen"),
                        E("`e.id = z.id", "p2_oker_a"),
                        E("`1 = 1", "p2_oker_b")),
                    new ElkarrizketaNodoa
                    {
                        Id = "p2_zuzen", Kodea = DbP2Emaitza, Jarraitu = "p3", Ekintza = new NarratibaEkintza(),
                        Testua = "Kanpo-gakoak lotu ditu. 004 eta 012: Erreaktorea sektorea. Protocol Zero erreaktorearena da.",
                    },
                    N("p2_oker_a", "Esperimentu baten id-a zientzialari baten id-arekin? Zenbaki berdinak, gauza desberdinak. Erabili kanpo-gakoa: zientzialari_id.", "p2", alerta: true),
                    N("p2_oker_b", "1 = 1 injekzioaren trikimailu bera da. Errenkada guztiak guztiekin: biderkadura kartesiarra.", "p2", alerta: true),
                    K("p3", "3. urratsa: berreskuratu erregistroak babeskopia egiaztatutik, modu seguruan. Zein script?", DbP3,
                        E("`A · DELETE FROM esperimentuak; INSERT ... SELECT * FROM babeskopia...", "p3_oker_a"),
                        E("`B · START TRANSACTION; UPDATE ... JOIN babeskopia ... WHERE ...; COMMIT;", "p3_zuzen"),
                        E("`C · UPDATE esperimentuak SET emaitza = 'ARRISKUTSUA';", "p3_oker_c")),
                    new ElkarrizketaNodoa
                    {
                        Id = "p3_zuzen", Kodea = DbP3Emaitza, Jarraitu = "aurkikuntza", Ekintza = new NarratibaEkintza(),
                        Testua = "TRANSAKZIOA ONDO: 3 errenkada berreskuratuta, COMMIT. Baina 004 eta 012 esperimentuen parametroak ez daude babeskopian ere.",
                    },
                    N("p3_oker_a", "WHERE gabe DELETE bat, eta transakziorik gabe: INSERT-ak huts egiten badu, taula hutsik geratzen da. Gainera, 23:00etik aurrerako aldaketa zuzenak galduko lirateke.", "p3", alerta: true),
                    N("p3_oker_c", "WHERE gabe UPDATE: 1 337 412 esperimentu ARRISKUTSUA. Paranoia ez da berreskurapena.", "p3", alerta: true),
                    new ElkarrizketaNodoa
                    {
                        Id = "aurkikuntza", Kodea = DbOharra, Jarraitu = "hypjo", Alerta = true, Ekintza = new NarratibaEkintza(),
                        Testua = "Datu-basean ez dago Protocol Zero-ren egia. Erreaktoreko XML dokumentuetan dago, eta XANI irakasleak zaintzen ditu.",
                    },
                    N("hypjo", "XML... Datu Atzipena... Erreaktorera, beraz. Eta oraingoan ez dut inor kateatzen utziko.", "", hizlaria: "HypJo",
                        ekintza: new NarratibaEkintza { Banderak = new[] { "db_azterketa_eginda" }, Dokumentua = "dok_db_berreskurapena" }),
                }),
                // ---------- A11 (28/11): 1. misioa (Laborategia) ----------
                ("olano_m1", "Dr. Miren Olano", "Ikertzailea · 2AG3 Garapen Laborategia", "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Agintaritzakoa zara? Azkenean! Gauerdian 004 esperimentua abiarazi genuen... eta hiru ordu geroago dena itzali zen.", "menua"),
                    new ElkarrizketaNodoa
                    {
                        Id = "menua", Testua = "Iruzkieta irakasleak ez du lorik egin. Kodean akats larri bat aurkitu duela dio. Hitz egin berarekin, baina kontuz: oso urduri dago.",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zer gertatu zen zehazki?", "gertatua"),
                            E("Non dago zerbitzarien gela?", "zerbitzariak"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("gertatua", "Erreaktorearen tenperatura igotzen hasi zen, eta Protokolo Zeroak ez zuen ezer egin. Sistemak berak ukatu zuen: «esperimentua martxan». "
                        + "Gero... ahotsak entzun genituen aireztapenean.", "menua", alerta: true),
                    N("zerbitzariak", "Laborategi nagusiaren ekialdean. Han dago segurtasun-kodearen terminala, baina sarbide-kodea eskatzen du. Irakasleak dauka.", "menua"),
                }),
                ("goikoetxea_m1", "Sarjentua Goikoetxea", "ECLIPSE · Segurtasuna", "hasiera", new List<ElkarrizketaNodoa>
                {
                    new ElkarrizketaNodoa
                    {
                        Id = "hasiera", Testua = "Gelditu! ...Agintaritzaren agentea? Ez digute zure etorreraren berri eman.",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zein da zuen agindua?", "agindua"),
                            E("Bizirik daudenak atera behar ditut.", "atera"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("agindua", "Argia da: instalazioa zigilatuta, eta inor ez da ateratzen Protocol Zero amaitu arte. Agintaritzaren hitzak dira, ez nireak.", "",
                        ekintza: B("goikoetxea_agindua")),
                    N("atera", "Atera? Esan hori Agintaritzari. Ateak beraiek blokeatu zituzten urrunetik, ez guk.", "", alerta: true, ekintza: B("goikoetxea_agindua")),
                }),
                ("lasa_m1", "Unai Lasa", "Sistemen teknikaria", "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Kontuz kable horiekin. ErreaktoreKontrola.java 02:44an hedatu zen, testik gabe eta berrikuspenik gabe.", "menua"),
                    new ElkarrizketaNodoa
                    {
                        Id = "menua", Testua = "Zer jakin nahi duzu?",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Nork baimendu zuen hedapena?", "baimena"),
                            E("Zer dago zerbitzari hauetan?", "datuak"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("baimena", "Hori da bitxiena. Commit-a ikasle batena da, baina hedapena kanpoko ziurtagiri batekin sinatu zen: AGINTARITZA-ROOT. "
                        + "Ikasle batek ezin du hori lortu.", "menua", alerta: true, ekintza: B("hedapena_kanpotik")),
                    N("datuak", "004 esperimentuaren datuak: sentsoreen erregistroak eta... ikasleen profilak. Ez dakit zertarako behar zituzten.", "menua"),
                }),
                ("zabala_m1", "Dr. Ane Zabala", "Kontrol gelako arduraduna", "hasiera", new List<ElkarrizketaNodoa>
                {
                    new ElkarrizketaNodoa
                    {
                        Id = "hasiera", Testua = "Segurtasun-terminala aktibatzen baduzu, energia sektorerako atea irekiko da. Han sorgailuak daude... eta oraindik esperimentua elikatzen dute.",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zergatik ez duzue energia moztu?", "moztu"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("moztu", "Saiatu ginen. Sistemak ukatu egin zuen: «Agintaritzaren agindua: energia ez eten». Norbaitek nahi du esperimentuak jarraitzea, edozein preziotan.",
                        "", alerta: true, ekintza: B("energia_agindua")),
                }),
                // ---------- A11 (28/11): 2. misioa (Energia) ----------
                ("arana_m2", "Dr. Leire Arana", "Energia-ingeniaria · Sorgailuak", "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Ez tiro egin! ...Zu ez zara horietako bat. Ordu batzuk daramatzat hemen ezkutatuta, sorgailuei eusten.", "egoera"),
                    N("egoera", "Sorgailuek esperimentua elikatzen dute: energiaren laurdenak hiru. Hozte-sistemak ia ezer ez. Erreaktoreak ez du luze iraungo.", "erabakia"),
                    new ElkarrizketaNodoa
                    {
                        Id = "erabakia", Testua = "Hiru energia-puntuak berrezartzen badituzu, energia segurtasun-sistemetara bideratu dezaket. Baina Agintaritzak debekatu egin du. Zer egingo duzu?",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Segurtasuna lehenik. Bideratu energia.", "lehenik", B("m2_arana_konfiantza")),
                            E("Agintaritzaren aginduak betetzen ditut.", "aginduak", B("m2_agintaritza_konfiantza")),
                            E("Agintaritzaren mezua irakurri dut: ez dute erreskaterik bidaliko.", "mezua", B("m2_arana_konfiantza", "m2_gezurra_agerian"), "dok_posta"),
                        },
                    },
                    N("lehenik", "Eskerrik asko. Puntuak berrezarri ahala, hozte-sistemara bideratuko dut energia. Eta, HypJo... kontuz kapitainarekin.", "",
                        ekintza: new NarratibaEkintza { Helburua = "arana" }),
                    N("aginduak", "Ulertzen dut. Baina gogoratu: erreaktoreak eztanda egiten badu, ez da agindurik egongo betetzeko.", "", alerta: true,
                        ekintza: new NarratibaEkintza { Helburua = "arana" }),
                    N("mezua", "Banekien! Etxeberria kapitainak badaki. Lekukorik ez... gu gara lekukoak. Energia segurtasunera bideratuko dut, zure baimenarekin edo gabe.", "",
                        ekintza: new NarratibaEkintza { Helburua = "arana" }),
                }),
                ("etxeberria_m2", "Kapitaina Etxeberria", "ECLIPSE · Segurtasuneko kapitaina", "hasiera", new List<ElkarrizketaNodoa>
                {
                    N("hasiera", "Agintaritzaren agentea. Ondo. Hemen ni naiz agintzen duena, eta agindua argia da: sorgailuek ez dute gelditu behar.", "menua"),
                    new ElkarrizketaNodoa
                    {
                        Id = "menua", Testua = "Zer behar duzu?",
                        Erantzunak = new List<ElkarrizketaErantzuna>
                        {
                            E("Zergatik ez dute gelditu behar?", "zergatik"),
                            E("Badago bizirik gehiago sektore honetan?", "bizirik"),
                            E("Erreskaterik ez, ezta? Lekukorik ez.", "gezurra", null, "dok_posta"),
                            E("Bukatu.", ""),
                        },
                    },
                    N("zergatik", "Esperimentuaren datuak ezin dira galdu. Agintaritzak erreskate-ontzi bat bidali du: datuak eta langileak aterako ditugu. Denok.", "menua",
                        ekintza: B("m2_etxeberria_erreskatea")),
                    N("bizirik", "Ez. Energia sektorean ez dago inor bizirik. Zientzialariak... ez daude jada.", "menua", ekintza: B("m2_etxeberria_bizirik")),
                    N("gezurra", "...Nondik atera duzu hori? Agindu bat da, agentea. Zuk ere agindu berberak dituzu, ezta?", "", alerta: true, ekintza: B("m2_gezurra_agerian")),
                }),
            };

        public static List<DokumentuDatuak> Dokumentuak()
        {
            DokumentuDatuak D(string id, string izenburua, string egilea, string data, DokumentuMota mota, string testua, string pista, NarratibaEkintza ekintza = null)
            {
                var d = UnityEngine.ScriptableObject.CreateInstance<DokumentuDatuak>();
                d.Id = id;
                d.Izenburua = izenburua;
                d.Egilea = egilea;
                d.Data = data;
                d.Mota = mota;
                d.Testua = testua;
                d.Pista = pista;
                d.Ekintza = ekintza ?? new NarratibaEkintza();
                return d;
            }

            var l = new List<DokumentuDatuak>
            {
                D("dok_2ag3_arauak", "2AG3 · Garapen Laborategiko arauak", "A. Iruzkieta", "2026/09/08", DokumentuMota.Oharra,
                    "2AG3  ·  GARAPEN LABORATEGIA\n\n1. Iruzkinik gabeko koderik ez da onartzen.\n2. Metodo publiko guztiek Javadoc-a behar dute.\n"
                    + "3. Testak pasa commit-a egin aurretik.\n4. Erreaktorearen modulua: irakaslearen baimenarekin bakarrik.\n5. «konpondu» ez da commit-mezu bat.\n\n"
                    + "Kode dokumentatu gabea = kode hila.",
                    "Iruzkieta irakasleak iruzkinik gabeko kodea gorroto du: pentsa ondo nola erantzun."),
                D("dok_commit_0243", "Git log · ErreaktoreKontrola.java", "ikaslea07@2ag3", "27/11 · 02:43", DokumentuMota.Kodea,
                    "commit 7f3a9c1\nEgilea: ikaslea07@2ag3\nData:   27/11 02:43\nMezua:  konpondu\n\n"
                    + "-  if (tenperatura > MUGA) {\n-      protokoloZero.aktibatu();\n-  }\n"
                    + "+  if (tenperatura > MUGA && !esperimentuaMartxan) {\n+      protokoloZero.aktibatu();\n+  }\n\n"
                    + "(iruzkinik ez · testik ez · berrikuspenik ez)",
                    "02:43ko commit-ak Protokolo Zeroa blokeatzen du esperimentua martxan dagoen bitartean.", B("dok_commit")),
                D("dok_esperimentua_004", "DOKUMENTUA 004 · 2AG3 · Azken esperimentua", "ikaslea07", "27/11 · 02:51", DokumentuMota.Erregistroa,
                    "Esperimentua kontroletik kanpo dago.\n\nIrakasleak ez du proiektua gelditu nahi. Energia-kontsumoa handitzen ari da eta sistemak ez die gure "
                    + "aginduei erantzuten.\n\nNorbaitek hau aurkitzen badu: gelditu esperimentua. Ez utzi martxan.\n\nEz fidatu sistemaren mezuez.",
                    "Esperimentua energia-sistemari lotuta dago: sorgailuek elikatzen dute (Energia sektorea)."),
                D("dok_irakaslea_kodea", "Iruzkieta irakaslearen oharra", "A. Iruzkieta", "27/11", DokumentuMota.Oharra,
                    "Zerbitzari-gelako sarbidea:\n\n        2AG3-4471\n\nEta mesedez: DOKUMENTATU zure kodea.",
                    "Zerbitzari-gelako sarbide-kodea: 2AG3-4471.", B("kodea_ezagutzen")),
                D("dok_larrialdia", "Larrialdi-transmisioa (berreskuratua)", "ECLIPSE Kontrola (automatikoa)", "27/11 · 03:05", DokumentuMota.Mezua,
                    "LARRIALDIA  ·  1. SEKTOREA\n\nKomunikazioak galduta.\nErreaktorearen tenperatura: %112 eta gora.\n\n"
                    + "PROTOKOLO ZEROA: NUKLEOA EZIN DA ITZALI\n(baldintza: esperimentuaMartxan = true)\n\nLaguntza-eskaera automatikoa bidalita.",
                    "Protokolo Zeroak ezin du nukleoa itzali esperimentua martxan dagoen bitartean."),
            };
            // ---------- A11 (28/11): 1. misioa (Laborategia) ----------
            l.Add(D("dok_ongietorri", "ECLIPSE · Sarrera-esklusa", "ECLIPSE Kontrola (automatikoa)", "27/11 · 03:06", DokumentuMota.Mezua,
                "PROTOKOLO ZEROA · 1. FASEA (ISOLAMENDUA): AKTIBO\n2. fasea (nukleoa itzaltzea): BLOKEATUTA · esperimentua martxan\n\nInstalazioa zigilatuta dago. Kanpoko komunikazioak etenda.\n\nLangile guztiak: geratu zuen lanpostuetan eta itxaron argibideak.\n\n"
                + "Energia sektorerako sarbidea: kontrol gelako segurtasun-terminala (segurtasun-kodea behar da).\n\nAgintaritzaren agente bat bidean da.",
                "Energia sektorea kontrol gelako segurtasun-terminalak irekitzen du; segurtasun-kodea zerbitzarien gelan dago."));
            l.Add(D("dok_zerbitzari_loga", "Hedapen-loga · ErreaktoreKontrola.java", "zerbitzaria-02", "27/11 · 02:44", DokumentuMota.Kodea,
                "[02:43:51] git push origin main   (ikaslea07@2ag3)\n[02:44:02] CI: testak SALTATUTA   (--skip-tests)\n[02:44:05] sinadura: AGINTARITZA-ROOT   ✔\n"
                + "[02:44:07] hedapena: erreaktore-kontrola v4.0.3\n[02:44:09] Protokolo Zeroa: baldintza berria (esperimentuaMartxan)\n\n(iruzkinik ez)",
                "Hedapena Agintaritzaren ziurtagiri batekin sinatu zen, ez ikasle batenarekin.", B("hedapena_kanpotik")));
            l.Add(D("dok_olano_oharra", "Oharra Iruzkieta irakasleari", "M. Olano", "26/11", DokumentuMota.Oharra,
                "Ander:\n\n004 esperimentuak ikasleen sentsore-datuak erabiltzen ditu: bihotz-taupadak, garuneko jarduera, ahotsa...\n"
                + "Nik ez dut hori inon baimendu.\n\nAgintaritzak «ikerketa-protokoloa» dela dio. Ez dut ulertzen zer ikertzen ari diren.\n\n— Miren",
                "004 esperimentuak ikasleen datu biologikoak erabiltzen ditu, inoren baimenik gabe."));
            // ---------- A11 (28/11): 2. misioa (Energia) ----------
            l.Add(D("dok_energia_loga", "Energia-banaketa · Sorgailu nagusia", "SORGAILUAK-01", "27/11 · 05:40", DokumentuMota.Erregistroa,
                "Sorgailu nagusia: %100\n\n→ EXP-004 (2AG3):                 %73\n→ Segurtasun-sistemak:            %4\n→ Hozte-sistema:                    %0\n"
                + "→ Argiztapena eta bizi-euskarria:  %23\n\nAgindua: AGINTARITZA-ROOT (ez aldatu)",
                "Energia gehiena 004 esperimentura doa; hozte-sistemak ez du ezer jasotzen."));
            l.Add(D("dok_posta_agintaritza", "Mezua · Agintaritza → Kap. Etxeberria", "AGINTARITZA (zifratua)", "27/11 · 03:30", DokumentuMota.Mezua,
                "Kapitaina:\n\n1. Esperimentua EZ da gelditu behar. Datuak lehenik.\n2. Ez da erreskaterik egongo. Agentea datu-nukleoaren bila doa.\n"
                + "3. Datuak berreskuratu ondoren: Protokolo Zeroa. Lekukorik ez.\n\nMezu hau irakurri ondoren ezabatu.",
                "Agintaritzak ez du erreskaterik bidaliko: lekukorik ez du nahi.", B("dok_posta")));
            l.Add(D("dok_arana_egunkaria", "Egunkaria · L. Arana", "L. Arana", "27/11 · 04:15", DokumentuMota.Oharra,
                "Aireztapenetik ahotsak entzuten jarraitzen dut. Ikasleen ahotsak. Sistemak haien sentsore-datuekin... zerbait sortu du.\n\n"
                + "Haragia eta kodea. Esperimentuak ez ditu ikasleak hil: eraldatu egin ditu.\n\nIzaki horiek gogoratzen dute nor ziren. Horregatik datoz energiaren bila.",
                "Izakiak esperimentuak eraldatutako ikasleak eta langileak dira."));
            // ---------- A11 (28/11): 3. misioa (Erreaktorea) ----------
            l.Add(D("dok_protocol_zero", "PROTOKOLO ZEROA · Zehaztapena (SAILKATUA)", "Agintaritza", "2026/03/01", DokumentuMota.Kodea,
                "/**\n * Protokolo Zeroa: Agintaritzaren zehaztapena.\n * 004 esperimentuak huts egiten badu:\n *   1. Datu-nukleoa Agintaritzara bidali.\n"
                + " *   2. Nukleoa itzali eta instalazioa isolatu.\n *   3. Lekukorik ez: bizi-euskarria eten.\n */\npublic void protokoloZero() { ... }\n\n"
                + "<color=#5E7380>// Instalazio osoko iruzkin bakarra. Ironikoa.</color>",
                "Protocol Zero ez da segurtasun-neurri bat: lekukoak ezabatzeko agindua da.",
                // Helburua ("egia") ez da hemen betetzen: 2. fasean dago eta dokumentua lehenago irakur daiteke (NA_: bandera-gertaera atzeratua).
                B("egia_ezagutzen")));
            l.Add(D("dok_ikaslea07_azkena", "Azken erregistroa · ikaslea07", "ikaslea07@2ag3", "27/11 · 02:58", DokumentuMota.Erregistroa,
                "Commit-a nik egin nuen. Ziurtagiri bat eman zidaten, eta agindu bat: «babestu esperimentua, edozein preziotan».\n\n"
                + "Ez nuen iruzkinik idatzi. Ez nekien zer idatzi.\n\nBarkatu, Iruzkieta irakaslea. Zuk arrazoi zenuen.",
                "Agintaritzak agindu zuen 02:43ko commit-a.", B("ikaslea07_egia")));
            // ---------- A14.5: Java azterketaren ondoren (M1) eta datu-basearen berreskurapenaren ondoren (M2) ----------
            l.Add(D("dok_sql_erregistroa", "sarbide_erregistroak · 2026-11-27 (esportazioa)", "ECLIPSE-DB (automatikoa)", "27/11 · 03:13", DokumentuMota.Erregistroa,
                "03:12:41  saioa hasi · erabiltzailea: ' OR '1'='1' --   · ONARTUA (eclipse_app kontua)\n"
                + "03:13:02  UPDATE esperimentuak SET emaitza = ...   · 3 errenkada (004, 007, 012)\n"
                + "03:13:05  DELETE FROM sarbide_erregistroak ...      · UKATUA (baimenik ez)\n\n"
                + "Saioa hasteko kodeak erabiltzailearen testua SQL kontsultan kateatzen zuen (Statement). Erasotzaileak WHERE baldintza beti egia "
                + "bihurtu zuen eta pasahitzik gabe sartu zen. eclipse_app kontuak esperimentuak aldatzeko baimena zuen.\n\n"
                + "Arduraduna: LANA irakaslea (Datu-baseak, 2AG3) · Energia sektorea.",
                "Norbaitek SQL injekzioa erabili zuen datu-basean: esperimentuen erregistroak aldatu ziren (LANA, Energia sektorea)."));
            l.Add(D("dok_db_berreskurapena", "Gorabehera #2711 · Berreskurapen-txostena", "LANA / ECLIPSE-DB", "27/11", DokumentuMota.Txostena,
                "1. Aldatutako erregistroak: 004, 007 eta 012 (eclipse_app, 03:13).\n"
                + "2. JOIN: 004 eta 012 Erreaktorea sektoreko esperimentuak dira (Dr. Olano); 007 Laborategiakoa (Dr. Zabala).\n"
                + "3. Berreskurapena babeskopia egiaztatutik (11-26 23:00), transakzio batean: 3 errenkada, COMMIT ondo.\n\n"
                + "Galduta: 004 eta 012 esperimentuen Protocol Zero parametroak. Babeskopiak ere ez ditu.\n"
                + "Oharra (babeskopia, id = 4): «Ikus erreaktoreko dokumentazioa: /erreaktorea/protokoloa_zero.xml · Arduraduna: XANI».\n\n"
                + "Neurriak: PreparedStatement saioa hasteko kodean; eclipse_app kontuari SELECT bakarrik; transakzioak berreskurapenetan.",
                "Protocol Zero-ren parametroak erreaktoreko XML dokumentuetan daude (XANI, Datu Atzipena)."));
            // A11.11: artxiboko metadatuak (kodea, saila, gaia, segurtasun-maila).
            var meta = new (string Id, string Kodea, string Saila, string Gaia, DokumentuMaila Maila)[]
            {
                ("dok_2ag3_arauak", "ECL-2AG3-001", "2AG3 · Garapen Laborategia", "Laborategiko arauak", DokumentuMaila.Arrunta),
                ("dok_commit_0243", "ECL-GIT-7F3A9C1", "2AG3 · Bertsio-kontrola", "ErreaktoreKontrola.java: Protokolo Zeroaren baldintza", DokumentuMaila.Barnekoa),
                ("dok_esperimentua_004", "ECL-EXP-004", "2AG3 · 004 esperimentua", "Esperimentuaren egoera", DokumentuMaila.Konfidentziala),
                ("dok_irakaslea_kodea", "ECL-2AG3-017", "2AG3 · Irakaslegoa", "Zerbitzari-gelako sarbidea", DokumentuMaila.Konfidentziala),
                ("dok_larrialdia", "ECL-SYS-0305", "ECLIPSE · Kontrol zentrala", "Larrialdi-transmisioa", DokumentuMaila.Larrialdia),
                ("dok_ongietorri", "ECL-SYS-0306", "ECLIPSE · Kontrol zentrala", "Instalazioa zigilatuta", DokumentuMaila.Larrialdia),
                ("dok_zerbitzari_loga", "ECL-SRV-0244", "Zerbitzariak · CI/CD", "Hedapen-erregistroa", DokumentuMaila.Barnekoa),
                ("dok_olano_oharra", "ECL-BIO-026", "Biologia laborategia", "004: ikasleen datu biologikoak", DokumentuMaila.Konfidentziala),
                ("dok_energia_loga", "ECL-NRG-0540", "Energia sektorea", "Energia-banaketa", DokumentuMaila.Barnekoa),
                ("dok_posta_agintaritza", "AGT-ZIF-0330", "Agintaritza (kanpokoa)", "Aginduak: Kap. Etxeberria", DokumentuMaila.Sailkatua),
                ("dok_arana_egunkaria", "ECL-NRG-L01", "Energia sektorea · L. Arana", "Egunkari pertsonala", DokumentuMaila.Pertsonala),
                ("dok_protocol_zero", "AGT-PZ-000", "Agintaritza (kanpokoa)", "Protokolo Zeroaren zehaztapena", DokumentuMaila.Sailkatua),
                ("dok_ikaslea07_azkena", "ECL-2AG3-007", "2AG3 · ikaslea07", "Azken erregistroa", DokumentuMaila.Pertsonala),
                ("dok_sql_erregistroa", "ECL-DB-2711", "Datu-baseak · Segurtasuna", "Sarbide-erregistroak: SQL injekzioa", DokumentuMaila.Barnekoa),
                ("dok_db_berreskurapena", "ECL-DB-2711-B", "Datu-baseak · LANA", "Esperimentuen berreskurapena", DokumentuMaila.Konfidentziala),
            };
            foreach ((string id, string kodea, string saila, string gaia, DokumentuMaila maila) in meta)
            {
                DokumentuDatuak d = l.Find(x => x.Id == id);
                if (d != null)
                {
                    d.Kodea = kodea;
                    d.Saila = saila;
                    d.Gaia = gaia;
                    d.Maila = maila;
                }
            }

            l.Find(d => d.Id == "dok_protocol_zero").Ahotsa = "Audioa/A11/Ahotsak/Ahotsa_M3_Egia";
            // A11 audioa: larrialdi-transmisioak sistemaren ahotsa du (espeak-ng, euskara).
            l.Find(d => d.Id == "dok_larrialdia").Ahotsa = "Audioa/A11/Ahotsak/Ahotsa_Sistema_Larrialdia";
            l.Find(d => d.Id == "dok_ongietorri").Ahotsa = "Audioa/A11/Ahotsak/Ahotsa_M1_Iristea";
            return l;
        }
    }
}
