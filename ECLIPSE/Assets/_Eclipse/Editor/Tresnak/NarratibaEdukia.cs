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
                    N("bai_1", "Azkenean, profesional bat instalazio honetan! Ikasle guztiek horrela egin beharko lukete...", "bai_2"),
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
