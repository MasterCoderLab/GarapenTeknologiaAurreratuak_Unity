using Eclipse.Inbentarioak;
using Eclipse.Jokoa;
using Eclipse.Misioak;
using Eclipse.Nabigazioa;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.Hud
{
    public enum HudModua
    {
        Jokoa,
        Mapa,
        Inbentarioa,
    }

    /// <summary>
    /// HUD osoa: Play-n sortzen du LevelManager-ek, eszena aldatu gabe, eta eszenarekin batera desagertzen da.
    /// Esploratzailearen ondoren exekutatzen da: Esc tekla interfazea ixteko bakarrik erabiltzen da fotograma horretan.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class HudKudeatzailea : MonoBehaviour
    {
        private const float TestuTartea = 0.1f;
        private const float SarreraIraupena = 6.6f;

        private LevelManager _kudeatzailea;
        private EsploratzaileKontrola _kontrola;
        private HudFabrika _fabrika;
        private HudMarkatzaileak _markatzaileak;
        private MapaPanela _mapa;
        private InbentarioPanela _inbentarioa;
        private RectTransform _jokoGeruza;
        private CanvasGroup _helburuTaldea;
        private CanvasGroup _sarrera;
        private RectTransform _sarreraRect;
        private float _sarreraDenbora;
        private Text _helburua;
        private Text _fasea;
        private Image _aurrerapena;
        private Text _ibilbidea;
        private Text _nukleoak;
        private Text _irteera;
        private RectTransform _eKaxa;
        private Text _eTestua;
        private Sarrera.KontrolLaguntza _eLaguntza;
        private string _eAbisua;

        /// <summary>A13.1: mapa edo inbentarioa irekita (Sarrera.Kontrolak-ek jokoko ekintzak blokeatzen ditu).</summary>
        public static bool PanelaIrekitaDago { get; private set; }

        /// <summary>A13.1: datu-panelen azken aldaketaren fotograma (aldaketa bikoitzik ez fotograma berean).</summary>
        public static int PanelAldaketaFotograma { get; private set; } = -1;

        /// <summary>A13.1: uneko misioko HUD-a (datu-panelen arteko aldaketarako: mapa, inbentarioa, artxiboa).</summary>
        public static HudKudeatzailea Instantzia { get; private set; }
        private RectTransform _oharKaxa;
        private Text _oharTestua;
        private bool _ibilbideaZikina = true;
        private float _hurrengoTestua;

        public HudModua Modua { get; private set; }

        public HelburuKudeatzailea Helburuak { get; private set; }

        public Canvas Oihala { get; private set; }

        public int MarkatzaileKopurua => _markatzaileak.Ikusgai;

        public int MapaSolairuak => _mapa.SolairuKopurua;

        public System.Collections.Generic.IReadOnlyList<Vector3> MapaIbilbidea => _mapa.IbilbidePuntuak;

        /// <summary>Abisuaren testu logikoa (teklatuaren notazioan, probetarako); pantailan ikonoekin marrazten da (A13.1).</summary>
        public string EAbisua => _eKaxa.gameObject.activeSelf ? _eAbisua : null;

        public string HelburuTestua => _helburua.text;

        public string FaseTestua => _fasea.text;

        public string NukleoTestua => _nukleoak.text;

        /// <summary>A9: inbentarioaren laburpena (armak, objektuak, nukleoak) eta arma-ranuren kopurua: probetarako.</summary>
        public string InbentarioLaburpena => _inbentarioa != null ? _inbentarioa.Laburpena : string.Empty;

        public int InbentarioRanurak => _inbentarioa != null ? _inbentarioa.ArmaRanurak : 0;

        public string IrteeraTestua => _irteera.text;

        public string OharTestua => _oharKaxa.gameObject.activeSelf ? _oharTestua.text : null;

        /// <summary>A8: misioaren sarrera-txartela ikusgai dago (lehen segundoetan bakarrik).</summary>
        public bool SarreraIkusgai => _sarrera != null && _sarrera.gameObject.activeSelf && _sarrera.alpha > 0.01f;

        public string SarreraTestua { get; private set; } = string.Empty;

        /// <summary>A8: helburu-blokearen gardentasuna (sarreran ezkutatuta, gero agertzen da).</summary>
        public float HelburuAlfa => _helburuTaldea != null ? _helburuTaldea.alpha : 1f;

        /// <summary>Jokalaria sortu ondoren deitu behar da. Salbuespena LevelManager-ek harrapatzen du: OnGUI zaharra geratzen da.</summary>
        public static HudKudeatzailea Sortu(LevelManager kudeatzailea)
        {
            var objektua = new GameObject("ECLIPSE_HUD");
            var hud = objektua.AddComponent<HudKudeatzailea>();
            Instantzia = hud;
            PanelaIrekitaDago = false;
            try
            {
                hud.Eraiki(kudeatzailea);
            }
            catch
            {
                Destroy(objektua);
                throw;
            }

            return hud;
        }

        /// <summary>Modua aldatu: mapa eta inbentarioa ez dira batera irekitzen, eta irekita daudela jokalaria geldi dago.</summary>
        public void ModuaEzarri(HudModua modua)
        {
            Modua = modua;
            bool irekita = modua != HudModua.Jokoa;
            PanelaIrekitaDago = irekita;
            _jokoGeruza.gameObject.SetActive(!irekita);
            _mapa.Erakutsi(modua == HudModua.Mapa);
            _inbentarioa.Erakutsi(modua == HudModua.Inbentarioa);
            _kudeatzailea.InterfazeaIrekita = irekita;
            if (_kontrola != null)
            {
                _kontrola.SarreraBlokeatuta = irekita;
            }

            _ibilbideaZikina = true;
            _hurrengoTestua = 0f;
        }

        private void OnEnable()
        {
            GameEvents.HelburuaBeteta += HelburuaBeteta;
        }

        private void OnDisable()
        {
            GameEvents.HelburuaBeteta -= HelburuaBeteta;
        }

        private void OnDestroy()
        {
            _fabrika?.Dispose();
            if (Instantzia == this)
            {
                Instantzia = null;
                PanelaIrekitaDago = false;
            }
        }

        private void HelburuaBeteta(string id)
        {
            // Hesiak ere gertaera honekin ixten dira: ibilbidea Update-n kalkulatzen da, denak eguneratuta daudenean.
            _ibilbideaZikina = true;
            _hurrengoTestua = 0f;
        }

        private void Update()
        {
            // A11: panel narratibo bat irekita: HUD-aren teklak (Tab, M, Esc) ez dira prozesatzen.
            if (!Narratiba.NarratibaKudeatzailea.Irekita)
            {
                Teklak();
            }

            SarreraEguneratu();
            Helburuak.Eguneratu(_ibilbideaZikina);
            _ibilbideaZikina = false;

            if (Modua == HudModua.Jokoa)
            {
                _markatzaileak.Eguneratu(Camera.main, Helburuak);
                TerminalAbisua();
            }

            if (Time.unscaledTime >= _hurrengoTestua)
            {
                _hurrengoTestua = Time.unscaledTime + TestuTartea;
                TestuakEguneratu();
            }

            _inbentarioa.Eguneratu();
            if (Modua == HudModua.Mapa)
            {
                _mapa.Eguneratu();
            }
        }

        private void Teklak()
        {
            if (JokoMenua.PausanDago)
            {
                return;
            }

            // A13.1: mapa (M / Create) eta inbentarioa (Tab / panel taktila), Sarrera.Kontrolak-en bidez. Irekita daudenean, mandoko
            // L1 / R1-ek datu-panelak txandakatzen dituzte (mapa · inbentarioa · artxiboa) eta Esc / ○-k ixten.
            if (PanelAldaketaFotograma == Time.frameCount)
            {
                return;
            }

            if (Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.Mapa))
            {
                Txandakatu(HudModua.Mapa);
                return;
            }

            if (Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.Inbentarioa))
            {
                Txandakatu(HudModua.Inbentarioa);
                return;
            }

            if (Modua == HudModua.Jokoa || PanelAldaketaFotograma == Time.frameCount)
            {
                return;
            }

            if (Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelFitxaHurrengoa))
            {
                DatuPanela(Modua == HudModua.Mapa ? 1 : 2);
            }
            else if (Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelFitxaAurrekoa))
            {
                DatuPanela(Modua == HudModua.Mapa ? 2 : 0);
            }
            else if (Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelAtzera) && !Narratiba.NarratibaKudeatzailea.BerriTxikiItxita)
            {
                ModuaEzarri(HudModua.Jokoa);
                Sarrera.Kontrolak.JokoaEten();
            }

            // A9: 1 / 2 teklak (armak) JokalariArma-k irakurtzen ditu: inbentarioko hautapena hark eguneratzen du.
        }

        private void Txandakatu(HudModua modua)
        {
            bool ixten = Modua == modua;
            ModuaEzarri(ixten ? HudModua.Jokoa : modua);
            if (ixten)
            {
                Sarrera.Kontrolak.JokoaEten();
            }
        }

        /// <summary>
        /// A13.1: datu-panel bat ireki: 0 mapa, 1 inbentarioa, 2 artxiboa (NarratibaKudeatzailea). Mandoan L1/R1-ekin txandakatzen dira;
        /// artxiboak ere honi deitzen dio mapara edo inbentariora itzultzeko.
        /// </summary>
        public void DatuPanela(int indizea)
        {
            // Fotograma berean bigarren aldaketarik ez (artxiboak eta HUD-ak sakatze bera ikus dezakete).
            PanelAldaketaFotograma = Time.frameCount;
            if (indizea == 2)
            {
                Narratiba.NarratibaKudeatzailea n = Narratiba.NarratibaKudeatzailea.Instantzia;
                if (n == null)
                {
                    return;
                }

                ModuaEzarri(HudModua.Jokoa);
                n.ArtxiboaIreki();
                return;
            }

            ModuaEzarri(indizea == 1 ? HudModua.Inbentarioa : HudModua.Mapa);
        }

        private void TerminalAbisua()
        {
            MisioTerminala terminala = Helburuak.TerminalBarruan();
            bool makurtu = terminala == null && Helburuak.MakurtzekoGuneaHurbil;
            _eKaxa.gameObject.SetActive(terminala != null || makurtu);
            if (makurtu)
            {
                // A13.1: ikonoak azken gailuaren arabera (Ctrl eutsi / ○ txandakatu).
                _eAbisua = "[Ctrl]  Makurtu azpitik pasatzeko";
                _eLaguntza.Kolorea(HudKoloreak.Anbarra);
                _eLaguntza.Ezarri("@Makurtu", "@MakurtuTxandakatu", "Makurtu azpitik pasatzeko");
            }

            if (terminala == null)
            {
                return;
            }

            bool aktibo = _kudeatzailea.Logika.Aktibo(terminala.Helburua);
            _eAbisua = aktibo ? $"[E]  {terminala.Izena}" : $"{terminala.Izena}: oraindik ez dago prest";
            _eLaguntza.Kolorea(aktibo ? HudKoloreak.Anbarra : HudKoloreak.Grisa);
            if (aktibo)
            {
                _eLaguntza.Ezarri("@Erabili", terminala.Izena);
            }
            else
            {
                _eLaguntza.Ezarri(_eAbisua);
            }
        }

        private void TestuakEguneratu()
        {
            MisioLogika logika = _kudeatzailea.Logika;
            _helburua.text = logika.Amaituta ? "Misioa beteta: joan irteerara" : logika.UnekoDeskribapena;
            if (logika.Amaituta)
            {
                _fasea.text = "Fase guztiak beteta";
                _aurrerapena.rectTransform.anchorMax = Vector2.one;
            }
            else
            {
                _fasea.text = $"{logika.UnekoFasea + 1}. fasea / {logika.FaseKopurua}   ·   helburuak {logika.FasekoBeteak} / {logika.FasekoGuztiak}";
                _aurrerapena.rectTransform.anchorMax = new Vector2(logika.FasekoGuztiak > 0 ? (float)logika.FasekoBeteak / logika.FasekoGuztiak : 0f, 1f);
            }

            switch (Helburuak.Egoera)
            {
                case BideEgoera.Ondo:
                    _ibilbidea.text = $"{Helburuak.Nagusia.Izena}: {Helburuak.BideLuzera:0} m";
                    _ibilbidea.color = HudKoloreak.Anbarra;
                    break;
                case BideEgoera.BiderikEz:
                    _ibilbidea.text = "Ibilbiderik ez: begiratu mapa (M)";
                    _ibilbidea.color = HudKoloreak.Gorria;
                    break;
                default:
                    _ibilbidea.text = string.Empty;
                    break;
            }

            _nukleoak.text = _kudeatzailea.BildumakGuztira > 0 ? $"Datu-nukleoak: {_kudeatzailea.Bildumak} / {_kudeatzailea.BildumakGuztira}" : string.Empty;
            _irteera.text = logika.Amaituta ? "IRTEERA IREKITA" : "IRTEERA ITXITA";
            _irteera.color = logika.Amaituta ? HudKoloreak.Ziana : new Color(1f, 0.45f, 0.4f);

            string oharra = _kudeatzailea.UnekoOharra;
            _oharKaxa.gameObject.SetActive(oharra != null && Modua == HudModua.Jokoa);
            if (oharra != null)
            {
                _oharTestua.text = oharra;
            }
        }

        private void Eraiki(LevelManager kudeatzailea)
        {
            _kudeatzailea = kudeatzailea;
            CharacterController jokalaria = FindAnyObjectByType<CharacterController>();
            _kontrola = jokalaria != null ? jokalaria.GetComponent<EsploratzaileKontrola>() : null;
            Vector3 hasiera = jokalaria != null ? jokalaria.transform.position : kudeatzailea.SpawnPuntua;
            // A13.2: jokalaria sarrerako esklusan hasten bada (atea itxita), sarea esklusaren kanpotik eraikitzen da.
            hasiera = MisioTrantsizioa.NabigazioHasiera(hasiera);
            NabigazioDatuak datuak = NabigazioEraikitzailea.Eraiki(hasiera);
            Helburuak = new HelburuKudeatzailea(kudeatzailea, datuak, jokalaria != null ? jokalaria.transform : null);

            _fabrika = new HudFabrika();
            Oihala = gameObject.AddComponent<Canvas>();
            Oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            Oihala.sortingOrder = 100;
            var eskalatzailea = gameObject.AddComponent<CanvasScaler>();
            eskalatzailea.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            eskalatzailea.referenceResolution = new Vector2(1920f, 1080f);
            eskalatzailea.matchWidthOrHeight = 0.5f;

            _jokoGeruza = _fabrika.Elementua("Jokoa", transform);
            HudFabrika.Bete(_jokoGeruza);
            _markatzaileak = new HudMarkatzaileak(_fabrika, _jokoGeruza);
            HelburuPanelaSortu();
            AbisuakSortu();
            SarreraSortu();

            _inbentarioa = new InbentarioPanela(_fabrika, transform, _jokoGeruza, GameManager.Saioa, kudeatzailea);
            _mapa = new MapaPanela(_fabrika, transform, Helburuak, kudeatzailea);

            if (_kontrola != null)
            {
                _kontrola.OnGuiEzkutatu = true;
            }

            Helburuak.Eguneratu(true);
            TestuakEguneratu();
        }

        /// <summary>
        /// A8: helburu-bloke txiki eta diskretua goian ezkerrean (belo arina, ezkerreko marra ziana, testu itzaldunak). Misioaren izena ez da
        /// hemen etengabe erakusten: sarrera-txartelak aurkezten du. Kontrolen zerrenda ez dago HUD-ean (menuko KONTROLAK pantailan dago).
        /// </summary>
        private void HelburuPanelaSortu()
        {
            RectTransform panela = HudFabrika.Kokatu(_fabrika.Panela("Helburua", _jokoGeruza, HudKoloreak.Ziana, HudKoloreak.Beloa), Vector2.up, Vector2.up, new Vector2(28f, -28f), new Vector2(560f, 146f));
            _helburuTaldea = panela.gameObject.AddComponent<CanvasGroup>();
            _helburuTaldea.alpha = 0f;
            _helburuTaldea.blocksRaycasts = false;

            Text Lerroa(string izena, int tamaina, Color kolorea, float y, float altuera, FontStyle estiloa = FontStyle.Normal, TextAnchor lerrokatzea = TextAnchor.UpperLeft)
            {
                Text testua = _fabrika.Testua(izena, panela, tamaina, kolorea, lerrokatzea, estiloa, true);
                HudFabrika.Kokatu(testua.rectTransform, Vector2.up, Vector2.up, new Vector2(20f, y), new Vector2(522f, altuera));
                return testua;
            }

            Lerroa("Etiketa", 15, HudKoloreak.Ziana, -10f, 20f, FontStyle.Bold).text = "H E L B U R U A";
            _irteera = Lerroa("Irteera", 15, HudKoloreak.Gorria, -10f, 20f, FontStyle.Bold, TextAnchor.UpperRight);
            _helburua = Lerroa("Deskribapena", 22, HudKoloreak.Zuria, -32f, 52f, FontStyle.Bold);
            _fasea = Lerroa("Fasea", 16, HudKoloreak.Grisa, -86f, 22f);

            Image barra = _fabrika.Irudia("Barra", panela, _fabrika.Karratua, new Color(0.12f, 0.35f, 0.45f, 0.6f));
            HudFabrika.Kokatu(barra.rectTransform, Vector2.up, Vector2.up, new Vector2(20f, -110f), new Vector2(522f, 3f));
            _aurrerapena = _fabrika.Irudia("Aurrerapena", barra.transform, _fabrika.Karratua, HudKoloreak.Ziana);
            RectTransform aurrerapena = _aurrerapena.rectTransform;
            aurrerapena.anchorMin = Vector2.zero;
            aurrerapena.anchorMax = new Vector2(0f, 1f);
            aurrerapena.offsetMin = Vector2.zero;
            aurrerapena.offsetMax = Vector2.zero;

            _ibilbidea = Lerroa("Ibilbidea", 17, HudKoloreak.Anbarra, -118f, 22f, FontStyle.Bold);
            _nukleoak = Lerroa("DatuNukleoak", 16, HudKoloreak.Zuria, -118f, 22f, FontStyle.Normal, TextAnchor.UpperRight);
        }

        /// <summary>
        /// A8: misioaren sarrera-txartela (goian erdian, HypJo eta borroka estali gabe): zenbakia, izena eta deskribapen laburra.
        /// Leunki agertu, segundo batzuk iraun eta desagertzen da; ondoren helburu-blokea agertzen da.
        /// </summary>
        private void SarreraSortu()
        {
            _sarreraRect = HudFabrika.Kokatu(_fabrika.Elementua("Sarrera", _jokoGeruza), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1300f, 230f));
            _sarrera = _sarreraRect.gameObject.AddComponent<CanvasGroup>();
            _sarrera.alpha = 0f;
            _sarrera.blocksRaycasts = false;
            _sarrera.interactable = false;
            // Banda ilun difuminatua testuen atzean: hondo argietan ere irakurgarri (ertz gogorrik gabe).
            Image banda = _fabrika.Irudia("Banda", _sarreraRect, BandaSprite(), new Color(0.01f, 0.03f, 0.05f, 0.62f));
            HudFabrika.Kokatu(banda.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 16f), new Vector2(1450f, 250f));
            string izena = _kudeatzailea.MisioIzena ?? string.Empty;
            int bi = izena.IndexOf(':');
            string zenbakia = bi > 0 ? izena.Substring(0, bi).Trim().ToUpperInvariant() : string.Empty;
            string izenburua = (bi > 0 ? izena.Substring(bi + 1) : izena).Trim().ToUpperInvariant();

            Text Lerroa(string n, string testua, int tamaina, Color kolorea, float y, float altuera, FontStyle estiloa)
            {
                Text t = _fabrika.Testua(n, _sarreraRect, tamaina, kolorea, TextAnchor.MiddleCenter, estiloa, true);
                t.text = testua;
                HudFabrika.Kokatu(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1300f, altuera));
                return t;
            }

            Lerroa("Zenbakia", Tartekatu(zenbakia), 24, HudKoloreak.Ziana, 0f, 34f, FontStyle.Bold);
            Lerroa("Izena", Tartekatu(izenburua), 64, HudKoloreak.Zuria, -32f, 86f, FontStyle.Bold);
            Image marra = _fabrika.Irudia("Marra", _sarreraRect, _fabrika.Karratua, new Color(0.25f, 0.85f, 1f, 0.7f));
            HudFabrika.Kokatu(marra.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(520f, 2f));
            Lerroa("Deskribapena", SarreraDeskribapena(SceneManager.GetActiveScene().name), 24, HudKoloreak.Zuria, -136f, 70f, FontStyle.Normal);
            SarreraTestua = $"{zenbakia} {izenburua}".Trim();
            _sarreraDenbora = 0f;
            Debug.Log($"ECL_HUD_SARRERA {SarreraTestua}");
        }

        private void SarreraEguneratu()
        {
            if (_sarrera == null)
            {
                return;
            }

            _sarreraDenbora += Time.deltaTime;
            float t = _sarreraDenbora;
            float alfa = t < 0.3f ? 0f : t < 1.3f ? t - 0.3f : t < 5f ? 1f : Mathf.Clamp01(1f - (t - 5f) / 1.4f);
            _sarrera.alpha = alfa;
            _sarreraRect.anchoredPosition = new Vector2(0f, -70f - 12f * (1f - alfa));
            _helburuTaldea.alpha = Mathf.Clamp01((t - 5f) / 1.2f);
            if (t > SarreraIraupena && _sarrera.gameObject.activeSelf)
            {
                _sarrera.gameObject.SetActive(false);
            }
        }

        /// <summary>Ertzetan gardena den banda (sinu-profila bi ardatzetan).</summary>
        private Sprite BandaSprite()
        {
            const int w = 64, h = 16;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ECL_SarreraBanda" };
            var p = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float ax = Mathf.Sin((x + 0.5f) / w * Mathf.PI);
                    float ay = Mathf.Sin((y + 0.5f) / h * Mathf.PI);
                    p[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Pow(ax, 0.6f) * Mathf.Pow(ay, 0.8f) * 255f));
                }
            }

            t.SetPixels32(p);
            t.Apply(false, true);
            _fabrika.Erregistratu(t);
            return _fabrika.Erregistratu(Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f)));
        }

        /// <summary>Hitzak letraz letra banatuta (zinema-izenburuak): zenbakiak dauden bezala.</summary>
        private static string Tartekatu(string testua)
        {
            var hitzak = testua.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < hitzak.Length; i++)
            {
                if (!System.Linq.Enumerable.Any(hitzak[i], char.IsDigit))
                {
                    hitzak[i] = string.Join(" ", hitzak[i].ToCharArray());
                }
            }

            return string.Join("   ", hitzak);
        }

        private static string SarreraDeskribapena(string eszena) => eszena switch
        {
            "Mision01_Laborategia" => "Laborategiak isilik daude eta zerbait esnatu da espezimen-tankeetan.\nLortu segurtasun-kodea eta desblokeatu energiarako sarbidea.",
            "Mision02_Energia" => "Energia-sektorea itzalita dago eta sarea moztuta.\nBerrezarri energia-puntuak eta aktibatu sarea erreaktorera iristeko.",
            "Mision03_Erreaktorea" => "Erreaktorea ezegonkor dago eta larrialdi-protokoloa martxan da.\nEgonkortu erreaktorea eta desaktibatu protokoloa estaziotik ihes egiteko.",
            _ => string.Empty,
        };

        private void AbisuakSortu()
        {
            _eKaxa = HudFabrika.Kokatu(_fabrika.Panela("EAbisua", _jokoGeruza, HudKoloreak.Anbarra, HudKoloreak.Beloa), new Vector2(0.5f, 0.27f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 54f));
            _eTestua = _fabrika.Testua("Testua", _eKaxa, 26, HudKoloreak.Anbarra, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            HudFabrika.Bete(_eTestua.rectTransform);
            // A13.1: testua ikonoekin (KontrolLaguntza); Text zaharra ezkutuan (testu logikoa EAbisua-n).
            _eTestua.enabled = false;
            _eLaguntza = Sarrera.KontrolLaguntza.Sortu(_eKaxa, "Laguntza", 24, HudKoloreak.Anbarra, TextAnchor.MiddleCenter, FontStyle.Bold);
            var lrt = (RectTransform)_eLaguntza.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = Vector2.zero;
            _eKaxa.gameObject.SetActive(false);

            _oharKaxa = HudFabrika.Kokatu(_fabrika.Panela("Oharra", _jokoGeruza, HudKoloreak.Zuria, HudKoloreak.Beloa), new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 54f));
            _oharTestua = _fabrika.Testua("Testua", _oharKaxa, 24, HudKoloreak.Zuria, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            HudFabrika.Bete(_oharTestua.rectTransform);
            _oharKaxa.gameObject.SetActive(false);
        }
    }
}
