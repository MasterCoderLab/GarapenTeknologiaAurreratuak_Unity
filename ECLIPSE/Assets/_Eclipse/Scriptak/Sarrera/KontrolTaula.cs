using System.Collections.Generic;

namespace Eclipse.Sarrera
{
    /// <summary>
    /// A13.1: jokoaren ekintza guztiak. Bakoitzak Input System-eko InputAction bat du (<see cref="Kontrolak"/>), teklatu eta saguko
    /// loturekin eta DualSense mandoaren loturekin (mandoak Gamepad oinarrizko bideak erabiltzen ditu: DualSense, Xbox edo birtuala).
    /// </summary>
    public enum Ekintza
    {
        MugituTeklatua,
        MugituMandoa,
        BegiratuSagua,
        BegiratuMandoa,
        Korrika,
        KorrikaTxandakatu,
        Makurtu,
        MakurtuTxandakatu,
        Jauzi,
        Apuntatu,
        Tiro,
        Birkargatu,
        ArmaHurrengoa,
        ArmaEmp,
        ArmaFusila,
        ArmaKatana,
        Erabili,
        KaskoArgia,
        KameraModua,
        Mapa,
        Inbentarioa,
        Artxiboa,
        Pausa,
        PanelAtzera,
        PanelOnartu,
        PanelGora,
        PanelBehera,
        PanelEzkerra,
        PanelEskuina,
        PanelFitxaAurrekoa,
        PanelFitxaHurrengoa,
        Saltatu,
    }

    /// <summary>Ekintza baten balio-mota (InputActionType-ren baliokidea, logika hutsa Input System-en menpe egon gabe).</summary>
    public enum EkintzaMota
    {
        Botoia,
        Bektorea,
        Delta,
    }

    /// <summary>Ekintza baten definizioa: mota, loturak (Input System-eko bideak) eta jokoan kurtsorea blokeatuta behar duen teklatu/saguan.</summary>
    public sealed class EkintzaDef
    {
        public EkintzaDef(Ekintza ekintza, EkintzaMota mota, string[] teklatua, string[] mandoa, bool jokoa)
        {
            Ekintza = ekintza;
            Mota = mota;
            Teklatua = teklatua;
            Mandoa = mandoa;
            Jokoa = jokoa;
        }

        public Ekintza Ekintza { get; }

        public EkintzaMota Mota { get; }

        /// <summary>Teklatu eta saguko loturak. "2DVector:goia,behea,ezkerra,eskuina" konposatu bat da (WASD).</summary>
        public string[] Teklatua { get; }

        /// <summary>Mandoko loturak (Gamepad / DualShockGamepad bideak).</summary>
        public string[] Mandoa { get; }

        /// <summary>Jokoko ekintza: teklatu eta saguarekin kurtsorea blokeatuta dagoenean bakarrik (lehengo portaera); mandoarekin beti.</summary>
        public bool Jokoa { get; }
    }

    /// <summary>
    /// KONTROLAK pantailako lerro bat: izena eta bi zatien zatiak (PC eta PS5). Zati bakoitza: "@Ekintza" (ekintza horren benetako loturak,
    /// gailu-motaren arabera), Input System-eko bide bat ("&lt;Gamepad&gt;/buttonSouth", menuko UI moduluaren loturetarako) edo testu hutsa.
    /// </summary>
    public sealed class KontrolLerroa
    {
        public KontrolLerroa(string izena, string[] pc, string[] ps5)
        {
            Izena = izena;
            Pc = pc;
            Ps5 = ps5;
        }

        public string Izena { get; }

        public string[] Pc { get; }

        public string[] Ps5 { get; }
    }

    /// <summary>
    /// A13.1: kontrolen iturri bakarra. Hemendik eraikitzen da InputActionAsset-a (<see cref="Kontrolak"/>) eta hemendik marrazten da
    /// AUKERAK › KONTROLAK pantaila: erakusten diren asignazioak jokoak erabiltzen dituenak dira.
    /// DualSense diseinua: ezkerreko makila mugitu, eskuinekoa begiratu, L2 apuntatu/blokeatu, R2 tiro/eraso, □ birkargatu, △ erabili,
    /// ✕ jauzi, ○ makurtu (txandakatu), L1 korrika (eutsi) edo L3 (txandakatu), R1 hurrengo arma, gurutzea ← ↑ → EMP/fusila/katana,
    /// gurutzea ↓ kasko-argia, R3 kamera, Create mapa, panel taktila inbentarioa, Options pausa. Paneletan L1/R1 fitxak.
    /// </summary>
    public static class KontrolTaula
    {
        public const string Wasd = "2DVector:<Keyboard>/w,<Keyboard>/s,<Keyboard>/a,<Keyboard>/d";

        private static readonly string[] Ezer = new string[0];

        public static readonly IReadOnlyList<EkintzaDef> Definizioak = new[]
        {
            Def(Ekintza.MugituTeklatua, EkintzaMota.Bektorea, new[] { Wasd }, Ezer, true),
            Def(Ekintza.MugituMandoa, EkintzaMota.Bektorea, Ezer, new[] { "<Gamepad>/leftStick" }, true),
            Def(Ekintza.BegiratuSagua, EkintzaMota.Delta, new[] { "<Mouse>/delta" }, Ezer, true),
            Def(Ekintza.BegiratuMandoa, EkintzaMota.Bektorea, Ezer, new[] { "<Gamepad>/rightStick" }, true),
            Def(Ekintza.Korrika, EkintzaMota.Botoia, new[] { "<Keyboard>/shift" }, new[] { "<Gamepad>/leftShoulder" }, true),
            Def(Ekintza.KorrikaTxandakatu, EkintzaMota.Botoia, Ezer, new[] { "<Gamepad>/leftStickPress" }, true),
            Def(Ekintza.Makurtu, EkintzaMota.Botoia, new[] { "<Keyboard>/leftCtrl" }, Ezer, true),
            Def(Ekintza.MakurtuTxandakatu, EkintzaMota.Botoia, Ezer, new[] { "<Gamepad>/buttonEast" }, true),
            Def(Ekintza.Jauzi, EkintzaMota.Botoia, new[] { "<Keyboard>/space" }, new[] { "<Gamepad>/buttonSouth" }, true),
            Def(Ekintza.Apuntatu, EkintzaMota.Botoia, new[] { "<Mouse>/rightButton" }, new[] { "<Gamepad>/leftTrigger" }, true),
            Def(Ekintza.Tiro, EkintzaMota.Botoia, new[] { "<Mouse>/leftButton" }, new[] { "<Gamepad>/rightTrigger" }, true),
            Def(Ekintza.Birkargatu, EkintzaMota.Botoia, new[] { "<Keyboard>/r" }, new[] { "<Gamepad>/buttonWest" }, true),
            Def(Ekintza.ArmaHurrengoa, EkintzaMota.Botoia, new[] { "<Keyboard>/q" }, new[] { "<Gamepad>/rightShoulder" }, true),
            Def(Ekintza.ArmaEmp, EkintzaMota.Botoia, new[] { "<Keyboard>/1" }, new[] { "<Gamepad>/dpad/left" }, true),
            Def(Ekintza.ArmaFusila, EkintzaMota.Botoia, new[] { "<Keyboard>/2" }, new[] { "<Gamepad>/dpad/up" }, true),
            Def(Ekintza.ArmaKatana, EkintzaMota.Botoia, new[] { "<Keyboard>/3" }, new[] { "<Gamepad>/dpad/right" }, true),
            Def(Ekintza.Erabili, EkintzaMota.Botoia, new[] { "<Keyboard>/e" }, new[] { "<Gamepad>/buttonNorth" }, false),
            Def(Ekintza.KaskoArgia, EkintzaMota.Botoia, new[] { "<Keyboard>/f" }, new[] { "<Gamepad>/dpad/down" }, false),
            Def(Ekintza.KameraModua, EkintzaMota.Botoia, new[] { "<Keyboard>/v" }, new[] { "<Gamepad>/rightStickPress" }, true),
            Def(Ekintza.Mapa, EkintzaMota.Botoia, new[] { "<Keyboard>/m" }, new[] { "<Gamepad>/select" }, false),
            Def(Ekintza.Inbentarioa, EkintzaMota.Botoia, new[] { "<Keyboard>/tab" }, new[] { "<DualShockGamepad>/touchpadButton" }, false),
            Def(Ekintza.Artxiboa, EkintzaMota.Botoia, new[] { "<Keyboard>/j" }, Ezer, false),
            Def(Ekintza.Pausa, EkintzaMota.Botoia, new[] { "<Keyboard>/escape" }, new[] { "<Gamepad>/start" }, false),
            Def(Ekintza.PanelAtzera, EkintzaMota.Botoia, new[] { "<Keyboard>/escape" }, new[] { "<Gamepad>/buttonEast" }, false),
            Def(Ekintza.PanelOnartu, EkintzaMota.Botoia, new[] { "<Keyboard>/e", "<Keyboard>/enter", "<Keyboard>/space" }, new[] { "<Gamepad>/buttonSouth", "<Gamepad>/buttonNorth" }, false),
            Def(Ekintza.PanelGora, EkintzaMota.Botoia, new[] { "<Keyboard>/upArrow", "<Keyboard>/w" }, new[] { "<Gamepad>/dpad/up" }, false),
            Def(Ekintza.PanelBehera, EkintzaMota.Botoia, new[] { "<Keyboard>/downArrow", "<Keyboard>/s" }, new[] { "<Gamepad>/dpad/down" }, false),
            Def(Ekintza.PanelEzkerra, EkintzaMota.Botoia, new[] { "<Keyboard>/leftArrow", "<Keyboard>/a" }, new[] { "<Gamepad>/dpad/left" }, false),
            Def(Ekintza.PanelEskuina, EkintzaMota.Botoia, new[] { "<Keyboard>/rightArrow", "<Keyboard>/d" }, new[] { "<Gamepad>/dpad/right" }, false),
            Def(Ekintza.PanelFitxaAurrekoa, EkintzaMota.Botoia, Ezer, new[] { "<Gamepad>/leftShoulder" }, false),
            Def(Ekintza.PanelFitxaHurrengoa, EkintzaMota.Botoia, Ezer, new[] { "<Gamepad>/rightShoulder" }, false),
            Def(Ekintza.Saltatu, EkintzaMota.Botoia, new[] { "<Keyboard>/escape", "<Keyboard>/space", "<Keyboard>/e" }, new[] { "<Gamepad>/buttonEast", "<Gamepad>/start" }, false),
        };

        /// <summary>AUKERAK › KONTROLAK: bi ataletan (PC eta PS5) erakusten diren lerroak, ordena honetan.</summary>
        public static readonly IReadOnlyList<KontrolLerroa> Lerroak = new[]
        {
            L("Mugitu", Z("@MugituTeklatua"), Z("@MugituMandoa")),
            L("Begiratu", Z("@BegiratuSagua"), Z("@BegiratuMandoa")),
            L("Korrika", Z("@Korrika", "eutsi"), Z("@Korrika", "eutsi ·", "@KorrikaTxandakatu", "sakatu")),
            L("Makurtu", Z("@Makurtu", "eutsi"), Z("@MakurtuTxandakatu", "txandakatu")),
            L("Jauzi", Z("@Jauzi"), Z("@Jauzi")),
            L("Erabili: ateak, terminalak, NPCak", Z("@Erabili"), Z("@Erabili")),
            L("Apuntatu · katana: blokeatu eta parada", Z("@Apuntatu"), Z("@Apuntatu")),
            L("Tiro · katana: ukitu konboa, eutsi astuna", Z("@Tiro"), Z("@Tiro")),
            L("Birkargatu", Z("@Birkargatu"), Z("@Birkargatu")),
            L("EMP · fusila · katana", Z("@ArmaEmp", "@ArmaFusila", "@ArmaKatana"), Z("@ArmaEmp", "@ArmaFusila", "@ArmaKatana")),
            L("Hurrengo arma", Z("@ArmaHurrengoa", "<Mouse>/scroll"), Z("@ArmaHurrengoa")),
            L("Kasko-argia", Z("@KaskoArgia"), Z("@KaskoArgia")),
            L("Kamera: 1. / 3. pertsona", Z("@KameraModua"), Z("@KameraModua")),
            L("Mapa · inbentarioa · artxiboa", Z("@Mapa", "@Inbentarioa", "@Artxiboa"), Z("@Mapa", "@Inbentarioa", "· fitxak", "@PanelFitxaAurrekoa", "@PanelFitxaHurrengoa")),
            L("Panelak: fitxak · korritu · itxi", Z("<Keyboard>/a", "<Keyboard>/d", "PgUp · PgDn ·", "@PanelAtzera"), Z("@PanelEzkerra", "@PanelEskuina", "@BegiratuMandoa", "@PanelAtzera")),
            L("Elkarrizketa: hautatu · erantzun", Z("<Keyboard>/upArrow", "<Keyboard>/downArrow", "1–4 ·", "<Keyboard>/e"), Z("<Gamepad>/dpad/up", "<Gamepad>/dpad/down", "<Gamepad>/buttonSouth")),
            L("Pausa: gorde eta jarraitu", Z("@Pausa"), Z("@Pausa")),
            L("Menuak: nabigatu · onartu · atzera", Z("<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/enter", "<Keyboard>/escape", "sagua"), Z("<Gamepad>/dpad", "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast")),
            L("Zinematika saltatu", Z("<Keyboard>/escape", "<Keyboard>/space"), Z("@Saltatu")),
        };

        private static readonly Dictionary<Ekintza, EkintzaDef> Indizea = IndizeaSortu();

        public static EkintzaDef Def(Ekintza e) => Indizea[e];

        private static Dictionary<Ekintza, EkintzaDef> IndizeaSortu()
        {
            var d = new Dictionary<Ekintza, EkintzaDef>();
            foreach (EkintzaDef def in Definizioak)
            {
                d[def.Ekintza] = def;
            }

            return d;
        }

        private static EkintzaDef Def(Ekintza e, EkintzaMota mota, string[] teklatua, string[] mandoa, bool jokoa) => new EkintzaDef(e, mota, teklatua, mandoa, jokoa);

        private static KontrolLerroa L(string izena, string[] pc, string[] ps5) => new KontrolLerroa(izena, pc, ps5);

        private static string[] Z(params string[] zatiak) => zatiak;

        /// <summary>
        /// Gatazkak: testuinguru berean (jokoa) bi ekintzak lotura bera badute. Panel-ekintzak beste testuinguru batekoak dira (jokoa geldirik
        /// dagoenean irakurtzen dira) eta Atzera/Pausa nahita partekatzen dute Esc. Probetarako: gatazka-zerrenda (hutsik = ondo).
        /// </summary>
        public static List<string> JokoGatazkak()
        {
            var ikusiak = new Dictionary<string, Ekintza>();
            var gatazkak = new List<string>();
            foreach (EkintzaDef def in Definizioak)
            {
                if (def.Ekintza >= Ekintza.PanelAtzera)
                {
                    continue;
                }

                foreach (string bidea in Bideak(def))
                {
                    if (ikusiak.TryGetValue(bidea, out Ekintza beste))
                    {
                        gatazkak.Add($"{bidea}: {beste} / {def.Ekintza}");
                    }
                    else
                    {
                        ikusiak[bidea] = def.Ekintza;
                    }
                }
            }

            return gatazkak;
        }

        /// <summary>Definizio baten bide guztiak (konposatuen zatiak barne).</summary>
        public static IEnumerable<string> Bideak(EkintzaDef def)
        {
            foreach (string b in def.Teklatua)
            {
                if (b.StartsWith("2DVector:", System.StringComparison.Ordinal))
                {
                    foreach (string zatia in b.Substring(9).Split(','))
                    {
                        yield return zatia;
                    }
                }
                else
                {
                    yield return b;
                }
            }

            foreach (string b in def.Mandoa)
            {
                yield return b;
            }
        }
    }
}
