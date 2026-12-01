using System.Collections.Generic;
using System.Linq;
using Eclipse.Jokoa;
using Eclipse.Misioak;
using Eclipse.Zinematika;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.Hud
{
    /// <summary>
    /// A7: jokoaren menuak (runtime-n sortuak, eszenetan ezer gorde gabe), HUD-aren estiloarekin:
    /// - Hasiera (00_Hasiera): ECLIPSE — PROTOCOL ZERO; JARRAITU (partida gordea badago), PARTIDA BERRIA (gordea ezabatzeko baieztapena),
    ///   AUKERAK, KONTROLAK, IRTEN.
    /// - Misioetan pausa (Esc / mandoko Start): JARRAITU, PARTIDA GORDE, AUKERAK, KONTROLAK, MISIOA BERRABIARAZI, MENU NAGUSIRA.
    /// - Amaierako zinematika bukatzean: garaipen-pantaila.
    /// Saguarekin, teklatuarekin (geziak/Enter) eta mandoarekin (gurutzea, A, B atzera) nabiga daiteke.
    /// </summary>
    public sealed class JokoMenua : MonoBehaviour
    {
        public const string HasieraEszena = "00_Hasiera";
        public const string LehenMisioa = "Mision01_Laborategia";

        /// <summary>A11: sarrera-zinematika (HypJo-ren iritsiera). Build-eko eszena-zerrendan badago bakarrik erabiltzen da (Ion-en baimena:
        /// ProjectSettings); bestela partida berria zuzenean lehen misioan hasten da, lehen bezala. JARRAITU-k ez du sarrera erakusten.</summary>
        public const string SarreraEszena = "A11_Sarrera";

        private static string HasierakoEszena() => Application.CanStreamedLevelBeLoaded(SarreraEszena) ? SarreraEszena : LehenMisioa;
        private const string Marka = "ECL_MENUA";

        private enum Modua
        {
            Bat,
            Hasiera,
            Misioa,
            Amaiera,
        }

        private static JokoMenua _instantzia;
        private HudFabrika _fabrika;
        private Canvas _oihala;
        private RectTransform _panela;
        private Modua _modua;
        private bool _pausan;
        private ZinematikaAmaiera _zinematika;
        private bool _garaipena;
        private bool _hudIrekita;
        private HudKudeatzailea _hud;
        private System.Action _atzera;
        private readonly List<Button> _botoiak = new List<Button>();
        private Canvas _iluntzeOihala;
        private Image _iluntzea;
        private float _iluntzeAlfa;

        public static JokoMenua Instantzia => _instantzia;

        /// <summary>Jokoa pausan (arma, kamera eta interakzioa geldirik).</summary>
        public static bool PausanDago => _instantzia != null && _instantzia._pausan;

        public bool Pausan => _pausan;

        public bool GaraipenaErakutsita => _garaipena;

        public string Pantaila { get; private set; } = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (modua != LoadSceneMode.Single)
            {
                return;
            }

            Modua m = eszena.name == HasieraEszena ? Modua.Hasiera
                : eszena.name.StartsWith("Mision0", System.StringComparison.Ordinal) ? Modua.Misioa
                : eszena.name.Contains("AmaieraZinematika") ? Modua.Amaiera
                : Modua.Bat;
            if (m == Modua.Bat && _instantzia == null)
            {
                return;
            }

            if (_instantzia == null)
            {
                var o = new GameObject("ECLIPSE_JokoMenua");
                DontDestroyOnLoad(o);
                _instantzia = o.AddComponent<JokoMenua>();
            }

            _instantzia.EszenaBerria(m);
        }

        private void Awake()
        {
            _fabrika = new HudFabrika();
            var oihalObj = new GameObject("Menua_Oihala", typeof(RectTransform));
            oihalObj.transform.SetParent(transform, false);
            _oihala = oihalObj.AddComponent<Canvas>();
            _oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            _oihala.sortingOrder = 500;
            var eskalatzailea = oihalObj.AddComponent<CanvasScaler>();
            eskalatzailea.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            eskalatzailea.referenceResolution = new Vector2(1920f, 1080f);
            eskalatzailea.matchWidthOrHeight = 0.5f;
            oihalObj.AddComponent<GraphicRaycaster>();
            // A8: eszena-trantsizioa: eszena bakoitza beltzetik hasten da eta leunki argitzen (oihal bereizia, kapturetan eta menuan eragin gabe).
            var iluntzeObj = new GameObject("Iluntzea_Oihala", typeof(RectTransform));
            iluntzeObj.transform.SetParent(transform, false);
            _iluntzeOihala = iluntzeObj.AddComponent<Canvas>();
            _iluntzeOihala.renderMode = RenderMode.ScreenSpaceOverlay;
            _iluntzeOihala.sortingOrder = 900;
            _iluntzea = _fabrika.Irudia("Beltza", iluntzeObj.transform, _fabrika.Karratua, Color.black);
            HudFabrika.Bete(_iluntzea.rectTransform);
            _iluntzeOihala.enabled = false;
            JokoAukerak.Aplikatu();
        }

        private void OnDestroy()
        {
            _fabrika?.Dispose();
            if (_instantzia == this)
            {
                _instantzia = null;
            }
        }

        private void EszenaBerria(Modua m)
        {
            _modua = m;
            // A13.2: esklusaz iristean iluntze laburra bakarrik (ez pantaila beltz luzerik).
            float? esklusa = MisioTrantsizioa.IluntzeHasieraHartu();
            _iluntzeAlfa = m != Modua.Bat ? esklusa ?? 1f : 0f;
            _pausan = false;
            _garaipena = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Garbitu();
            if (m == Modua.Hasiera)
            {
                Efektuak.PostProzesua.Aplikatu(Camera.main);
                GertaeraSistema();
                HasieraPantaila();
                Kurtsorea(true);
            }

            _zinematika = m == Modua.Amaiera ? FindAnyObjectByType<ZinematikaAmaiera>() : null;
            if (m == Modua.Amaiera)
            {
                // A8: zinematikak jokoaren itxura bera (postprozesua: ACES, bloom, bineta, alea).
                Efektuak.PostProzesua.Aplikatu(Camera.main);
            }
        }

        private void Update()
        {
            if (_iluntzeOihala != null && (_iluntzeAlfa > 0f || _iluntzeOihala.enabled))
            {
                _iluntzeAlfa = Mathf.MoveTowards(_iluntzeAlfa, 0f, Time.unscaledDeltaTime / 0.9f);
                _iluntzea.color = new Color(0f, 0f, 0f, _iluntzeAlfa);
                _iluntzeOihala.enabled = _iluntzeAlfa > 0.001f;
            }

            // A13.1: Input System-eko ekintzak (Sarrera.Kontrolak): pausa Esc / Options, atzera Esc / ○.
            Keyboard teklatua = Keyboard.current;
            bool esc = teklatua != null && teklatua.escapeKey.wasPressedThisFrame;
            bool start = Sarrera.Kontrolak.SakatuMandoarekin(Sarrera.Ekintza.Pausa);
            bool atzera = Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelAtzera);
            if (_modua == Modua.Misioa && (start || (esc && !_hudIrekita)) && _atzera == null && !MisioTrantsizioa.Aktiboa)
            {
                if (_pausan)
                {
                    Jarraitu();
                }
                else
                {
                    Pausatu();
                }
            }
            else if (_atzera != null && atzera)
            {
                _atzera();
            }

            if (_modua == Modua.Amaiera && !_garaipena)
            {
                _zinematika ??= FindAnyObjectByType<ZinematikaAmaiera>();
                if (_zinematika != null && _zinematika.Amaituta)
                {
                    GaraipenPantaila();
                }
            }

            // Teklatua/mandoa: hautapenik ez badago, lehen botoia hautatu (nabigazioa beti dabil). A13.1: mandoa erabiltzean beti.
            Gamepad mandoa = Gamepad.current;
            if (_botoiak.Count > 0 && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null
                && (Sarrera.Kontrolak.MandoModuan || (mandoa != null && mandoa.leftStick.ReadValue().sqrMagnitude > 0.2f)
                    || (teklatua != null && (teklatua.downArrowKey.wasPressedThisFrame || teklatua.upArrowKey.wasPressedThisFrame))))
            {
                Button lehena = _hautatzekoa != null && _hautatzekoa.interactable ? _hautatzekoa : _botoiak.Find(b => b != null && b.interactable);
                if (lehena != null)
                {
                    EventSystem.current.SetSelectedGameObject(lehena.gameObject);
                }
            }

            // A13.1: AUKERAK-eko fitxak: L1 / R1 (mandoa) edo Tab (teklatua).
            if ((Pantaila == "Aukerak" || Pantaila == "Kontrolak") && _aukeraItzuli != null
                && (Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelFitxaAurrekoa) || Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.PanelFitxaHurrengoa)
                    || (teklatua != null && teklatua.tabKey.wasPressedThisFrame)))
            {
                JokoAukerak.Gorde();
                AukerakPantaila(_aukeraItzuli, Pantaila == "Aukerak" ? 1 : 0);
            }

            HautapenaNabarmendu();

            // A13.1: menuetan kurtsorea ezkutuan mandoarekin nabigatzean (sagua mugitzean berriro agertzen da).
            if (_panela != null && Cursor.lockState == CursorLockMode.None)
            {
                bool ikusgai = !Sarrera.Kontrolak.MandoModuan;
                if (Cursor.visible != ikusgai)
                {
                    Cursor.visible = ikusgai;
                }
            }
        }

        private void LateUpdate()
        {
            if (_modua == Modua.Misioa)
            {
                _hud ??= FindAnyObjectByType<HudKudeatzailea>();
                // A11: panel narratibo bat irekita dagoenean (elkarrizketa, artxiboa) Esc-ek hura ixten du, ez du pausatzen.
                _hudIrekita = (_hud != null && _hud.Modua != HudModua.Jokoa) || Narratiba.NarratibaKudeatzailea.Irekita;
            }
        }

        // ---------- Pantailak ----------

        private void HasieraPantaila()
        {
            _atzera = null;
            RectTransform p = PantailaSortu("Hasiera", 0.22f);
            Izenburua(p, "E C L I P S E", 120, new Vector2(0.5f, 0.74f), HudKoloreak.Zuria);
            Text azpia = Testua(p, "P R O T O C O L   Z E R O", 34, new Vector2(0.5f, 0.655f), HudKoloreak.Ziana, FontStyle.Bold);
            azpia.rectTransform.sizeDelta = new Vector2(1400f, 50f);
            Testua(p, "Ikerketa-estazioa isilik dago. Zerbait esnatu da laborategietan.", 24, new Vector2(0.5f, 0.6f), HudKoloreak.Grisa);
            GordetzeDatuak gordea = JokoGordeketa.Kargatu();
            // A9: partida osatuta (garaipena): JARRAITU desgaituta; berriro jokatzeko, PARTIDA BERRIA (baieztapenik gabe).
            bool osatuta = gordea != null && gordea.Amaituta;
            Button jarraitu = Botoia(p, "JARRAITU", 0, () => JokoGordetzailea.Instantzia.Jarraitu(Kargatu));
            Desgaitu(jarraitu, gordea == null || osatuta);
            string egoera = gordea == null ? "Ez dago partida gorderik"
                : osatuta ? $"Partida osatuta  ·  {gordea.Puntuak.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ")} puntu  ·  {gordea.Data}"
                : $"{MisioIzena(gordea.Eszena)}  ·  {gordea.Data}";
            Testua(p, egoera, 18, new Vector2(0.5f, 0.505f), osatuta ? HudKoloreak.Ziana : HudKoloreak.Grisa);
            Botoia(p, "PARTIDA BERRIA", 1, () =>
            {
                if (JokoGordeketa.Badago() && !osatuta)
                {
                    Baieztapena("Partida gordea ezabatu eta berria hasi?", () =>
                    {
                        JokoGordetzailea.Instantzia.PartidaBerria();
                        Kargatu(HasierakoEszena());
                    }, HasieraPantaila);
                }
                else
                {
                    JokoGordetzailea.Instantzia.PartidaBerria();
                    Kargatu(HasierakoEszena());
                }
            });
            Botoia(p, "AUKERAK", 2, () => AukerakPantaila(HasieraPantaila, 0));
            Botoia(p, "KONTROLAK", 3, () => AukerakPantaila(HasieraPantaila, 1));
            Botoia(p, "IRTEN", 4, Irten);
            Testua(p, "ECLIPSE · DAM 2AG3 · Tolosaldea LHII · 2026", 16, new Vector2(0.5f, 0.04f), HudKoloreak.Grisa);
            Hautatu(gordea != null && !osatuta ? jarraitu : _botoiak[1]);
            EzkerreraLerrokatu(p, 0.25f);
            Debug.Log($"{Marka}_HASIERA {_botoiak.Count} botoi, partida gordea: {(gordea != null ? gordea.Eszena : "ez")}");
        }

        /// <summary>Hasierako pantaila: zutabea ezkerrean (atzealdeko tankea eskuinean geratzen da) eta belo ilun bat irakurgarritasunerako.</summary>
        private void EzkerreraLerrokatu(RectTransform p, float x)
        {
            Image beloa = _fabrika.Irudia("Beloa", p, _fabrika.Karratua, new Color(0.005f, 0.012f, 0.02f, 0.55f));
            beloa.rectTransform.anchorMin = new Vector2(0f, 0f);
            beloa.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            beloa.rectTransform.offsetMin = Vector2.zero;
            beloa.rectTransform.offsetMax = Vector2.zero;
            beloa.transform.SetAsFirstSibling();
            foreach (RectTransform r in p)
            {
                if (r.name == "Banda" || r.name == "Beloa")
                {
                    continue;
                }

                r.anchorMin = new Vector2(x, r.anchorMin.y);
                r.anchorMax = new Vector2(x, r.anchorMax.y);
            }
        }

        private void Pausatu()
        {
            _pausan = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            GertaeraSistema();
            PausaPantaila();
            Kurtsorea(true);
            Debug.Log($"{Marka}_PAUSA");
        }

        private void PausaPantaila()
        {
            _atzera = null;
            RectTransform p = PantailaSortu("Pausa", 0.78f);
            Izenburua(p, "PAUSA", 80, new Vector2(0.5f, 0.8f), HudKoloreak.Zuria);
            Testua(p, MisioIzena(SceneManager.GetActiveScene().name), 24, new Vector2(0.5f, 0.73f), HudKoloreak.Ziana);
            Botoia(p, "JARRAITU", 0, Jarraitu);
            Botoia(p, "PARTIDA GORDE", 1, () => BorrokaMezua(JokoGordetzailea.Instantzia.OraingoaGorde() ? "PARTIDA GORDETA" : "EZIN IZAN DA GORDE"));
            Botoia(p, "AUKERAK", 2, () => AukerakPantaila(PausaPantaila, 0));
            Botoia(p, "KONTROLAK", 3, () => AukerakPantaila(PausaPantaila, 1));
            Botoia(p, "MISIOA BERRABIARAZI", 4, () => Baieztapena("Misioa hasieratik berrabiarazi? (azken gordeketa mantentzen da)", () => Kargatu(SceneManager.GetActiveScene().name), PausaPantaila));
            Botoia(p, "MENU NAGUSIRA", 5, () => Baieztapena("Menu nagusira itzuli? Gorde gabeko aurrerapena galduko da.", () => Kargatu(HasieraEszena), PausaPantaila));
            Hautatu(_botoiak[0]);
        }

        private void Jarraitu()
        {
            _pausan = false;
            _atzera = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Garbitu();
            Kurtsorea(false);
        }

        private void GaraipenPantaila()
        {
            _garaipena = true;
            _atzera = null;
            GertaeraSistema();
            // A8: zinematikaren oihalak (iluntzea eta «JARRAITUKO DU…») itzali: garaipena behin bakarrik eta testurik gainjarri gabe.
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (c.isRootCanvas && c != _oihala)
                {
                    c.enabled = false;
                }
            }

            RectTransform p = PantailaSortu("Garaipena", 0.94f);
            Izenburua(p, "ESTAZIOTIK IHES EGIN DUZU", 84, new Vector2(0.5f, 0.8f), HudKoloreak.Ziana);
            // A11.12: istorioarekin bat (esperimentuaren blokeoa kenduta → Protocol Zero-k nukleoa itzali du) eta epilogo laburra erabakien arabera.
            Testua(p, "Hiru misioak beteta: esperimentuaren blokeoa kenduta, Protocol Zero-k nukleoa itzali du eta ECLIPSE atzean geratu da.", 26, new Vector2(0.5f, 0.715f), HudKoloreak.Zuria)
                .rectTransform.sizeDelta = new Vector2(1600f, 50f);
            Testua(p, Epilogoa(), 20, new Vector2(0.5f, 0.655f), HudKoloreak.Grisa).rectTransform.sizeDelta = new Vector2(1600f, 60f);
            EstatistikakErakutsi(p);
            Botoia(p, "HASIERARA", 1, () => Kargatu(HasieraEszena), 0.2f);
            Botoia(p, "IRTEN", 2, Irten, 0.12f);
            Hautatu(_botoiak[0]);
            Kurtsorea(true);
            Debug.Log($"{Marka}_GARAIPENA");
        }

        /// <summary>A11.12: epilogoa narratibaren banderetatik (irakaslea, M2-ko erabakia, egia). Banderarik ez badago, lerro neutroa.</summary>
        private static string Epilogoa()
        {
            Narratiba.NarratibaEgoera n = Inbentarioak.GameManager.Saioa?.Narratiba;
            if (n == null)
            {
                return "Agintaritzaren txostenak dio: «Datuak berreskuratuta. Lekukorik ez».";
            }

            string irakaslea = n.Bandera("irakaslea_lagun") ? "Iruzkieta irakaslea bizirik dago eta lekuko izango da."
                : n.Bandera("irakaslea_garaituta") || n.Bandera("irakaslea_etsai") ? "Iruzkieta irakaslea ez zen itzuli."
                : "Inork ez daki zer gertatu zen 2AG3 ikasgelan.";
            string m2 = n.Bandera("m2_gezurra_agerian") ? "Etxeberriaren gezurra agerian geratu da."
                : n.Bandera("m2_arana_konfiantza") ? "Aranak zuri esker hozte-sistema salbatu zuen."
                : n.Bandera("m2_agintaritza_konfiantza") ? "Agintaritzaren aginduak bete zenituen, azkenera arte."
                : string.Empty;
            string egia = n.Bandera("egia_ezagutzen") ? "Protocol Zero-ren egia zurekin doa." : "Protocol Zero-ren egia ezkutuan geratu da.";
            return string.Join(" ", new[] { irakaslea, m2, egia }.Where(x => x.Length > 0));
        }

        /// <summary>A8: partidaren estatistikak garaipen-pantailan (panel bereizia): puntuak, etsaiak, konbo handiena, misioak, denbora, heriotzak.</summary>
        private void EstatistikakErakutsi(RectTransform p)
        {
            JokoEstatistikak e = JokoEstatistikak.Instantzia;
            Inbentarioak.GameSession saioa = Inbentarioak.GameManager.Saioa;
            int osatuak = saioa.Guztirak.Count(kv => kv.Value > 0 && saioa.EszenakoBildutakoak(kv.Key) >= kv.Value);
            Image panela = _fabrika.Irudia("Estatistikak", p, _fabrika.Karratua, new Color(0.03f, 0.08f, 0.11f, 0.7f));
            HudFabrika.Kokatu(panela.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 344f));
            Image marra = _fabrika.Irudia("Marra", panela.transform, _fabrika.Karratua, HudKoloreak.Ziana);
            HudFabrika.Kokatu(marra.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880f, 2f));
            Text Lerroa(string testua, int tamaina, Color k, float y, TextAnchor l, float x, FontStyle s = FontStyle.Normal)
            {
                Text t = _fabrika.Testua("Lerroa", panela.transform, tamaina, k, l, s, true);
                t.text = testua;
                HudFabrika.Kokatu(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(380f, 40f));
                return t;
            }

            Lerroa("P A R T I D A R E N   E S T A T I S T I K A K", 18, HudKoloreak.Ziana, -18f, TextAnchor.MiddleCenter, 0f, FontStyle.Bold).rectTransform.sizeDelta = new Vector2(860f, 30f);
            Lerroa(e.Logika.Puntuak.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ") + " PUNTU", 52, HudKoloreak.Zuria, -52f, TextAnchor.MiddleCenter, 0f, FontStyle.Bold).rectTransform.sizeDelta = new Vector2(860f, 70f);
            var lerroak = new[]
            {
                ("Etsai deuseztatuak", $"{e.Logika.Hilketak}"),
                ("Konbo handiena", $"x{e.Logika.KonboMax}"),
                ("Misioak beteta", $"{e.Logika.Misioak} / 3"),
                ("Helburuak", $"{e.Logika.Helburuak}"),
                // A9: datu-nukleoak eta misioko bilduma osatuak.
                ("Datu-nukleoak", saioa.NukleoakGuztira > 0 ? $"{saioa.DatuNukleoak} / {saioa.NukleoakGuztira}" : $"{saioa.DatuNukleoak}"),
                ("Bilduma osatuak", $"{osatuak} / 3"),
                ("Denbora", e.DenboraTestua),
                ("Heriotzak", $"{e.Heriotzak}"),
            };
            for (int i = 0; i < lerroak.Length; i++)
            {
                float y = -136f - (i / 2) * 50f;
                float x = i % 2 == 0 ? -215f : 215f;
                Lerroa(lerroak[i].Item1, 22, HudKoloreak.Grisa, y, TextAnchor.MiddleLeft, x - 10f);
                Lerroa(lerroak[i].Item2, 26, HudKoloreak.Anbarra, y, TextAnchor.MiddleRight, x + 10f, FontStyle.Bold).rectTransform.sizeDelta = new Vector2(360f, 40f);
            }

            Debug.Log($"{Marka}_ESTATISTIKAK puntuak {e.Logika.Puntuak}, hilketak {e.Logika.Hilketak}, konboa x{e.Logika.KonboMax}, misioak {e.Logika.Misioak}, nukleoak {saioa.DatuNukleoak}/{saioa.NukleoakGuztira} (bildumak {osatuak}), denbora {e.DenboraTestua}, heriotzak {e.Heriotzak}");
        }

        private System.Action _aukeraItzuli;
        private Button _hautatzekoa;
        private GameObject _nabarmendua;

        /// <summary>
        /// A13.1: hautatutako botoia (teklatuarekin edo mandoarekin nabigatzean) argi ikusteko: ertz ziana (Outline) eta fondo argiagoa.
        /// Lehen tindua fondo ilunaren gainean biderkatzen zen eta ia ez zen ikusten.
        /// </summary>
        private void HautapenaNabarmendu()
        {
            GameObject h = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (h == _nabarmendua)
            {
                return;
            }

            Nabarmendu(_nabarmendua, false);
            _nabarmendua = h != null && _oihala != null && h.transform.IsChildOf(_oihala.transform) ? h : null;
            Nabarmendu(_nabarmendua, true);
        }

        private static void Nabarmendu(GameObject o, bool bai)
        {
            if (o == null || !o.TryGetComponent(out Image irudia))
            {
                return;
            }

            if (!o.TryGetComponent(out Outline ertza))
            {
                if (!bai)
                {
                    return;
                }

                ertza = o.AddComponent<Outline>();
                ertza.effectColor = new Color(0.35f, 0.9f, 1f, 0.95f);
                ertza.effectDistance = new Vector2(3f, -3f);
                ertza.useGraphicAlpha = false;
            }

            ertza.enabled = bai;
        }

        /// <summary>
        /// AUKERAK, bi fitxatan (A13.1): 0 OROKORRAK (soinua, A/B aukerak, distira, pantaila eta kalitatea) eta 1 KONTROLAK (saguaren eta
        /// mandoaren sentikortasuna, makilen zona hilak eta bibrazioa, eta bi atal bereizi: PC — TEKLATUA ETA SAGUA eta PS5 — DUALSENSE MANDOA,
        /// benetako loturekin eta PlayStation-en ikonoekin). Fitxak: L1 / R1, Tab edo klik.
        /// </summary>
        private void AukerakPantaila(System.Action itzuli, int fitxa)
        {
            _aukeraItzuli = itzuli;
            RectTransform p = PantailaSortu(fitxa == 1 ? "Kontrolak" : "Aukerak", _modua == Modua.Hasiera ? 0.9f : 0.93f);
            _atzera = () =>
            {
                JokoAukerak.Gorde();
                _aukeraItzuli = null;
                itzuli();
            };
            Izenburua(p, "AUKERAK", 62, new Vector2(0.5f, 0.94f), HudKoloreak.Zuria);
            Button orokorrak = FitxaBotoia(p, "OROKORRAK", 0.41f, fitxa == 0, () => AukerakPantaila(itzuli, 0));
            Button kontrolak = FitxaBotoia(p, "KONTROLAK", 0.59f, fitxa == 1, () => AukerakPantaila(itzuli, 1));
            Sarrera.KontrolLaguntza aurrekoa = Sarrera.KontrolLaguntza.Sortu(p, "FitxaAurrekoa", 18, HudKoloreak.Grisa, TextAnchor.MiddleRight);
            aurrekoa.Ezarri("@PanelFitxaAurrekoa");
            Ainguratu(aurrekoa, new Vector2(0.318f, 0.872f));
            Sarrera.KontrolLaguntza hurrengoa = Sarrera.KontrolLaguntza.Sortu(p, "FitxaHurrengoa", 18, HudKoloreak.Grisa, TextAnchor.MiddleLeft);
            hurrengoa.Ezarri("@PanelFitxaHurrengoa", "<Keyboard>/tab");
            Ainguratu(hurrengoa, new Vector2(0.682f, 0.872f));
            _hautatzekoa = null;
            if (fitxa == 1)
            {
                KontrolakFitxa(p);
            }
            else
            {
                OrokorrakFitxa(p);
            }

            Botoia(p, "ATZERA", 6, _atzera, 0.048f);
            Hautatu(_hautatzekoa != null ? _hautatzekoa : fitxa == 1 ? kontrolak : orokorrak);
        }

        private void OrokorrakFitxa(RectTransform p)
        {
            int lerroa = 0;
            Aukera(p, lerroa++, "BOLUMEN OROKORRA", () => $"{Mathf.RoundToInt(JokoAukerak.Orokorra * 100)} %", d => JokoAukerak.Orokorra += d * 0.1f);
            Aukera(p, lerroa++, "MUSIKA ETA GIROA", () => $"{Mathf.RoundToInt(JokoAukerak.Musika * 100)} %", d => JokoAukerak.Musika += d * 0.1f);
            Aukera(p, lerroa++, "EFEKTUAK", () => $"{Mathf.RoundToInt(JokoAukerak.Efektuak * 100)} %", d => JokoAukerak.Efektuak += d * 0.1f);
            // A11 audioa: A/B/C konparaketa (v1 = lehengo soinuak, v2 = sintesia, v3 = grabazio errealak).
            Aukera(p, lerroa++, "SOINU-BERTSIOA (A/B/C)", () => SoinuLaguntzailea.BertsioIzena, d => SoinuLaguntzailea.BertsioaAldatu(d < 0 ? -1 : 1));
            // A11.10: katanaren erasoak A/B (UAL2 berriak / A11-ko lehenak).
            Aukera(p, lerroa++, "KATANA-ERASOAK (A/B)", () => JokoAukerak.KatanaUal2 ? "UAL2 · BERRIAK" : "UAL1 · LEHENGOAK", _ => JokoAukerak.KatanaUal2 = !JokoAukerak.KatanaUal2);
            // A11.11: ibilera A/B (B: urrats laburragoak, abiadura berean; hurrengo kargan aplikatzen da).
            Aukera(p, lerroa++, "IBILERA (A/B)", () => JokoAukerak.IbileraB ? "B · ERRITMO NATURALA" : "A · LEHENGOA", _ => JokoAukerak.IbileraB = !JokoAukerak.IbileraB);
            // A11.12: ahotsak A/B (B: Piper + HiTZ/Aholab, elkarrizketak barne; A: espeak-ng eta marmarra). Hurrengo ahotsetik aurrera.
            Aukera(p, lerroa++, "AHOTSAK (A/B)", () => JokoAukerak.AhotsakPiper ? "B · PIPER (HITZ)" : "A · ESPEAK", _ => JokoAukerak.AhotsakPiper = !JokoAukerak.AhotsakPiper);
            // A9: distira (gela ilunetan ikusgarritasuna); 0 = diseinatutako giroa.
            Aukera(p, lerroa++, "DISTIRA", () => JokoAukerak.Distira == 0f ? "0 (LEHENETSIA)" : JokoAukerak.Distira.ToString("+0.00;-0.00", System.Globalization.CultureInfo.InvariantCulture),
                d =>
                {
                    JokoAukerak.Distira += d * 0.15f;
                    Efektuak.PostProzesua.DistiraEguneratu();
                });
            // A14.4: kasko-argia: automatikoa (ilunegi dagoenean), eskuzkoa (F / gurutzea ↓) edo itzalita.
            Aukera(p, lerroa++, "KASKO-ARGIA", () => Efektuak.KaskoArgiLogika.Izena(JokoAukerak.KaskoArgia),
                d => JokoAukerak.KaskoArgia = Efektuak.KaskoArgiLogika.Hurrengoa(JokoAukerak.KaskoArgia, d));
            Aukera(p, lerroa++, "PANTAILA", () => JokoAukerak.PantailaOsoa ? "PANTAILA OSOA" : "LEIHOA", _ => JokoAukerak.PantailaOsoa = !JokoAukerak.PantailaOsoa);
            Resolution[] bereizmenak = Screen.resolutions;
            Aukera(p, lerroa++, "BEREIZMENA", () =>
            {
                int i = JokoAukerak.Bereizmena;
                return i >= 0 && i < bereizmenak.Length ? $"{bereizmenak[i].width} × {bereizmenak[i].height}" : $"{Screen.width} × {Screen.height}";
            }, d =>
            {
                if (bereizmenak.Length > 0)
                {
                    int i = JokoAukerak.Bereizmena < 0 ? bereizmenak.Length - 1 : JokoAukerak.Bereizmena;
                    JokoAukerak.Bereizmena = Mathf.Clamp(i + d, 0, bereizmenak.Length - 1);
                }
            });
            Aukera(p, lerroa++, "KALITATE GRAFIKOA", () => QualitySettings.names[Mathf.Clamp(JokoAukerak.Kalitatea, 0, QualitySettings.names.Length - 1)].ToUpperInvariant(),
                d => JokoAukerak.Kalitatea = Mathf.Clamp(JokoAukerak.Kalitatea + d, 0, QualitySettings.names.Length - 1));
        }

        /// <summary>
        /// A13.1: KONTROLAK fitxa. Goian doikuntzak (bi zutabe), mandoaren egoera, eta behean bi atal bereizi: PC — TEKLATUA ETA SAGUA eta
        /// PS5 — DUALSENSE MANDOA. Lerro bakoitzaren ikonoak Sarrera.KontrolTaula-tik eta jokoak erabiltzen dituen ekintzetatik datoz.
        /// </summary>
        private void KontrolakFitxa(RectTransform p)
        {
            System.Globalization.CultureInfo ic = System.Globalization.CultureInfo.InvariantCulture;
            AukeraTxikia(p, 0.05f, 0.812f, "SAGUAREN SENTIKORTASUNA", () => JokoAukerak.Sentikortasuna.ToString("0.0", ic), d => JokoAukerak.Sentikortasuna += d * 0.1f);
            AukeraTxikia(p, 0.05f, 0.772f, "MANDOA: SENTIKORTASUN HORIZONTALA", () => JokoAukerak.MandoSentikortasunaH.ToString("0.0", ic), d => JokoAukerak.MandoSentikortasunaH += d * 0.1f);
            AukeraTxikia(p, 0.05f, 0.732f, "MANDOA: SENTIKORTASUN BERTIKALA", () => JokoAukerak.MandoSentikortasunaV.ToString("0.0", ic), d => JokoAukerak.MandoSentikortasunaV += d * 0.1f);
            AukeraTxikia(p, 0.53f, 0.812f, "EZKERREKO MAKILA: ZONA HILA", () => $"{Mathf.RoundToInt(JokoAukerak.EzkerZonaHila * 100)} %", d => JokoAukerak.EzkerZonaHila += d * 0.01f);
            AukeraTxikia(p, 0.53f, 0.772f, "ESKUINEKO MAKILA: ZONA HILA", () => $"{Mathf.RoundToInt(JokoAukerak.EskuinZonaHila * 100)} %", d => JokoAukerak.EskuinZonaHila += d * 0.01f);
            AukeraTxikia(p, 0.53f, 0.732f, "BIBRAZIOA", () => JokoAukerak.Bibrazioa <= 0f ? "ITZALITA" : $"{Mathf.RoundToInt(JokoAukerak.Bibrazioa * 100)} %",
                d =>
                {
                    JokoAukerak.Bibrazioa += d * 0.1f;
                    Sarrera.Kontrolak.BibrazioProba();
                });
            Text egoera = Testua(p, Sarrera.Kontrolak.MandoEgoera(), 18, new Vector2(0.5f, 0.693f), HudKoloreak.Grisa);
            egoera.rectTransform.sizeDelta = new Vector2(1700f, 28f);
            KontrolAtala(p, "PC — TEKLATUA ETA SAGUA", 0.035f, 0.485f, Sarrera.GailuMota.Teklatua);
            KontrolAtala(p, "PS5 — DUALSENSE MANDOA", 0.515f, 0.965f, Sarrera.GailuMota.Mandoa);
            Text oharra = Testua(p, "Parada: blokeatu kolpea iristear dagoela · kontraerasoa: eraso paradaren ondoren.  Panel taktila eta bibrazioa: DualSense USB bidez "
                                    + "(Linux-en udev araua behar da; bestela L1 / R1 mapan).", 15, new Vector2(0.5f, 0.107f), HudKoloreak.Grisa);
            oharra.rectTransform.sizeDelta = new Vector2(1780f, 24f);
        }

        /// <summary>A13.1: kontrol-atal bat (PC edo PS5): goiburua eta lerroak, ikonoak gailu-mota finkoarekin.</summary>
        private void KontrolAtala(RectTransform p, string izenburua, float x0, float x1, Sarrera.GailuMota mota)
        {
            const float Goia = 0.668f;
            const float Behea = 0.135f;
            const float Goiburua = 40f;
            bool ps5 = mota == Sarrera.GailuMota.Mandoa;
            Image fondoa = _fabrika.Irudia($"Atala_{mota}", p, _fabrika.Karratua, new Color(0.012f, 0.03f, 0.045f, 0.9f));
            fondoa.rectTransform.anchorMin = new Vector2(x0, Behea);
            fondoa.rectTransform.anchorMax = new Vector2(x1, Goia);
            fondoa.rectTransform.offsetMin = Vector2.zero;
            fondoa.rectTransform.offsetMax = Vector2.zero;
            Image goiburua = _fabrika.Irudia("Goiburua", fondoa.transform, _fabrika.Karratua, ps5 ? new Color(0.05f, 0.16f, 0.32f, 0.95f) : new Color(0.05f, 0.17f, 0.22f, 0.95f));
            goiburua.rectTransform.anchorMin = new Vector2(0f, 1f);
            goiburua.rectTransform.anchorMax = new Vector2(1f, 1f);
            goiburua.rectTransform.pivot = new Vector2(0.5f, 1f);
            goiburua.rectTransform.offsetMin = new Vector2(0f, -Goiburua);
            goiburua.rectTransform.offsetMax = Vector2.zero;
            Text titulua = _fabrika.Testua("Titulua", goiburua.transform, 23, HudKoloreak.Zuria, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            titulua.text = izenburua;
            HudFabrika.Bete(titulua.rectTransform);
            titulua.rectTransform.offsetMin = new Vector2(18f, 0f);
            Image marra = _fabrika.Irudia("Marra", goiburua.transform, _fabrika.Karratua, ps5 ? new Color(0.45f, 0.62f, 1f) : HudKoloreak.Ziana);
            marra.rectTransform.anchorMin = new Vector2(0f, 0f);
            marra.rectTransform.anchorMax = new Vector2(0f, 1f);
            marra.rectTransform.pivot = new Vector2(0f, 0.5f);
            marra.rectTransform.sizeDelta = new Vector2(5f, 0f);
            marra.rectTransform.anchoredPosition = Vector2.zero;

            // Lerroak: goiburuaren azpiko eremua (aingura erlatiboak, edozein bereizmenetan atalaren barruan).
            var eremua = (RectTransform)_fabrika.Elementua("Lerroak", fondoa.transform);
            eremua.anchorMin = Vector2.zero;
            eremua.anchorMax = Vector2.one;
            eremua.offsetMin = new Vector2(0f, 6f);
            eremua.offsetMax = new Vector2(0f, -Goiburua - 4f);
            IReadOnlyList<Sarrera.KontrolLerroa> lerroak = Sarrera.KontrolTaula.Lerroak;
            int n = lerroak.Count;
            for (int i = 0; i < n; i++)
            {
                float goia = 1f - (float)i / n;
                float behea = 1f - (float)(i + 1) / n;
                var lerroa = (RectTransform)_fabrika.Elementua($"Lerroa_{i:00}", eremua);
                lerroa.anchorMin = new Vector2(0f, behea);
                lerroa.anchorMax = new Vector2(1f, goia);
                lerroa.offsetMin = Vector2.zero;
                lerroa.offsetMax = Vector2.zero;
                if (i % 2 == 1)
                {
                    Image zerrenda = _fabrika.Irudia("Zerrenda", lerroa, _fabrika.Karratua, new Color(1f, 1f, 1f, 0.035f));
                    HudFabrika.Bete(zerrenda.rectTransform);
                    zerrenda.rectTransform.offsetMin = new Vector2(4f, 0f);
                    zerrenda.rectTransform.offsetMax = new Vector2(-4f, 0f);
                }

                Text izena = _fabrika.Testua("Ekintza", lerroa, 18, HudKoloreak.Zuria, TextAnchor.MiddleLeft);
                izena.text = lerroak[i].Izena;
                izena.rectTransform.anchorMin = new Vector2(0f, 0f);
                izena.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                izena.rectTransform.offsetMin = new Vector2(18f, 0f);
                izena.rectTransform.offsetMax = Vector2.zero;
                Sarrera.KontrolLaguntza ikonoak = Sarrera.KontrolLaguntza.Sortu(lerroa, "Loturak", 18, HudKoloreak.Ziana, TextAnchor.MiddleLeft);
                ikonoak.Behartu(mota);
                ikonoak.Ezarri(ps5 ? lerroak[i].Ps5 : lerroak[i].Pc);
                var irt = (RectTransform)ikonoak.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
            }
        }

        private Button FitxaBotoia(RectTransform p, string testua, float x, bool aktiboa, System.Action ekintza)
        {
            Image fondoa = _fabrika.Irudia($"Fitxa_{testua}", p, _fabrika.Karratua, aktiboa ? new Color(0.06f, 0.2f, 0.27f, 0.95f) : new Color(0.03f, 0.08f, 0.11f, 0.75f));
            fondoa.raycastTarget = true;
            HudFabrika.Kokatu(fondoa.rectTransform, new Vector2(x, 0.872f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 52f));
            var botoia = fondoa.gameObject.AddComponent<Button>();
            ColorBlock k = botoia.colors;
            k.highlightedColor = new Color(0.55f, 0.9f, 1f);
            k.selectedColor = new Color(0.55f, 0.9f, 1f);
            k.pressedColor = new Color(0.3f, 0.7f, 0.85f);
            botoia.colors = k;
            botoia.onClick.AddListener(() =>
            {
                if (!aktiboa)
                {
                    JokoAukerak.Gorde();
                    ekintza();
                }
            });
            Image marra = _fabrika.Irudia("Marra", fondoa.transform, _fabrika.Karratua, aktiboa ? HudKoloreak.Ziana : new Color(0.25f, 0.4f, 0.48f, 0.6f));
            HudFabrika.Kokatu(marra.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300f, aktiboa ? 4f : 2f));
            Text t = _fabrika.Testua("Testua", fondoa.transform, 26, aktiboa ? HudKoloreak.Zuria : HudKoloreak.Grisa, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.text = testua;
            HudFabrika.Bete(t.rectTransform);
            _botoiak.Add(botoia);
            return botoia;
        }

        /// <summary>A13.1: aukera-lerro trinkoa (KONTROLAK fitxan, bi zutabetan): izena, &lt; balioa &gt;.</summary>
        private void AukeraTxikia(RectTransform p, float x0, float y, string izena, System.Func<string> balioa, System.Action<int> aldatu)
        {
            Text izenT = _fabrika.Testua("Izena", p, 20, HudKoloreak.Zuria, TextAnchor.MiddleLeft, FontStyle.Bold);
            izenT.text = izena;
            HudFabrika.Kokatu(izenT.rectTransform, new Vector2(x0, y), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(500f, 32f));
            Text balioT = _fabrika.Testua("Balioa", p, 21, HudKoloreak.Ziana, TextAnchor.MiddleCenter);
            balioT.text = balioa();
            HudFabrika.Kokatu(balioT.rectTransform, new Vector2(x0 + 0.33f, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 32f));
            foreach ((string sinboloa, float dx, int d) in new[] { ("<", 0.285f, -1), (">", 0.375f, 1) })
            {
                Image f = _fabrika.Irudia($"Aukera_{izena}_{sinboloa}", p, _fabrika.Karratua, new Color(0.03f, 0.08f, 0.11f, 0.75f));
                f.raycastTarget = true;
                HudFabrika.Kokatu(f.rectTransform, new Vector2(x0 + dx, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 38f));
                var b = f.gameObject.AddComponent<Button>();
                ColorBlock k = b.colors;
                k.highlightedColor = new Color(0.55f, 0.9f, 1f);
                k.selectedColor = new Color(0.55f, 0.9f, 1f);
                b.colors = k;
                b.onClick.AddListener(() =>
                {
                    aldatu(d);
                    balioT.text = balioa();
                });
                Text s = _fabrika.Testua("Sinboloa", f.transform, 26, HudKoloreak.Ziana, TextAnchor.MiddleCenter, FontStyle.Bold);
                s.text = sinboloa;
                HudFabrika.Bete(s.rectTransform);
                _botoiak.Add(b);
                if (_hautatzekoa == null && d > 0)
                {
                    _hautatzekoa = b;
                }
            }
        }

        private static void Ainguratu(Sarrera.KontrolLaguntza l, Vector2 aingura)
        {
            var rt = (RectTransform)l.transform;
            rt.anchorMin = rt.anchorMax = aingura;
            rt.anchoredPosition = Vector2.zero;
        }

        private void Baieztapena(string galdera, System.Action bai, System.Action ez)
        {
            RectTransform p = PantailaSortu("Baieztapena", 0.9f);
            _atzera = ez;
            Izenburua(p, "ZIUR ZAUDE?", 64, new Vector2(0.5f, 0.66f), HudKoloreak.Anbarra);
            Testua(p, galdera, 28, new Vector2(0.5f, 0.57f), HudKoloreak.Zuria).rectTransform.sizeDelta = new Vector2(1500f, 80f);
            Botoia(p, "BAI", 1, () => bai());
            Botoia(p, "EZ", 2, () => ez());
            Hautatu(_botoiak[1]);
        }

        // ---------- Laguntzaileak ----------

        private static string MisioIzena(string eszena) => eszena switch
        {
            "Mision01_Laborategia" => "1. MISIOA · LABORATEGIA",
            "Mision02_Energia" => "2. MISIOA · ENERGIA",
            "Mision03_Erreaktorea" => "3. MISIOA · ERREAKTOREA",
            _ => eszena,
        };

        private static void BorrokaMezua(string testua) => Borroka.BorrokaHud.MezuaErakutsi(testua);

        private RectTransform PantailaSortu(string izena, float opakutasuna)
        {
            Garbitu();
            Pantaila = izena;
            Image fondoa = _fabrika.Irudia(izena, _oihala.transform, _fabrika.Karratua, new Color(0.01f, 0.02f, 0.035f, opakutasuna));
            fondoa.raycastTarget = true;
            HudFabrika.Bete(fondoa.rectTransform);
            _panela = fondoa.rectTransform;
            // Goiko eta beheko marra finak (zinema-bandak).
            foreach (float y in new[] { 0.985f, 0.015f })
            {
                Image m = _fabrika.Irudia("Banda", _panela, _fabrika.Karratua, new Color(0.25f, 0.85f, 1f, 0.25f));
                HudFabrika.Kokatu(m.rectTransform, new Vector2(0.5f, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1820f, 2f));
            }

            return _panela;
        }

        private void Garbitu()
        {
            _botoiak.Clear();
            if (_panela != null)
            {
                Destroy(_panela.gameObject);
                _panela = null;
                Pantaila = string.Empty;
            }
        }

        private void Izenburua(RectTransform p, string testua, int tamaina, Vector2 aingura, Color kolorea)
        {
            Text t = _fabrika.Testua("Izenburua", p, tamaina, kolorea, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            t.text = testua;
            HudFabrika.Kokatu(t.rectTransform, aingura, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, tamaina * 1.4f));
        }

        private Text Testua(RectTransform p, string testua, int tamaina, Vector2 aingura, Color kolorea, FontStyle estiloa = FontStyle.Normal)
        {
            Text t = _fabrika.Testua("Testua", p, tamaina, kolorea, TextAnchor.MiddleCenter, estiloa);
            t.text = testua;
            HudFabrika.Kokatu(t.rectTransform, aingura, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, tamaina * 1.6f));
            return t;
        }

        /// <summary>Botoia zutabe nagusian (indizea: lerroa goitik behera).</summary>
        private Button Botoia(RectTransform gurasoa, string testua, int indizea, System.Action ekintza, float y0 = -1f)
        {
            float y = y0 >= 0f ? y0 : 0.45f - indizea * 0.075f;
            Image fondoa = _fabrika.Irudia($"Botoia_{testua}", gurasoa, _fabrika.Karratua, new Color(0.03f, 0.08f, 0.11f, 0.75f));
            fondoa.raycastTarget = true;
            HudFabrika.Kokatu(fondoa.rectTransform, new Vector2(0.5f, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 64f));
            var botoia = fondoa.gameObject.AddComponent<Button>();
            ColorBlock k = botoia.colors;
            k.normalColor = Color.white;
            k.highlightedColor = new Color(0.55f, 0.9f, 1f);
            k.selectedColor = new Color(0.55f, 0.9f, 1f);
            k.pressedColor = new Color(0.3f, 0.7f, 0.85f);
            k.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.5f);
            botoia.colors = k;
            botoia.onClick.AddListener(() => ekintza());
            Image marra = _fabrika.Irudia("Marra", fondoa.transform, _fabrika.Karratua, HudKoloreak.Ziana);
            HudFabrika.Kokatu(marra.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 64f));
            Text t = _fabrika.Testua("Testua", fondoa.transform, 30, HudKoloreak.Zuria, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.text = testua;
            HudFabrika.Bete(t.rectTransform);
            _botoiak.Add(botoia);
            return botoia;
        }

        /// <summary>A9: desgaitutako botoia ikusiz ere desgaituta (testu grisa eta marra itzalia); Button-ek atzealdea bakarrik tindatzen du.</summary>
        private static void Desgaitu(Button botoia, bool desgaituta)
        {
            botoia.interactable = !desgaituta;
            foreach (Text t in botoia.GetComponentsInChildren<Text>(true))
            {
                t.color = desgaituta ? new Color(0.5f, 0.56f, 0.6f, 0.55f) : HudKoloreak.Zuria;
            }

            Transform marra = botoia.transform.Find("Marra");
            if (marra != null && marra.TryGetComponent(out Image irudia))
            {
                irudia.color = desgaituta ? new Color(0.25f, 0.4f, 0.48f, 0.45f) : HudKoloreak.Ziana;
            }
        }

        /// <summary>Aukera-lerroa: izena, balioa eta &lt; &gt; botoiak (saguarekin, edo hautatuta ezker/eskuin teklekin/mandoarekin).</summary>
        private void Aukera(RectTransform p, int lerroa, string izena, System.Func<string> balioa, System.Action<int> aldatu)
        {
            // A11: 10 lerro (soinu-bertsioa eta katana-erasoak gehituta): tartea 0,075 → 0,062, azken lerroa (0,20) ATZERA (0,12) botoiaren gainetik.
            float y = 0.79f - lerroa * 0.052f; // A13.1: fitxen azpian; A14.4: 12 lerro (kasko-argia), azkena 0,218-an, ATZERA-ren gainetik
            Text izenT = Testua(p, izena, 26, new Vector2(0.36f, y), HudKoloreak.Zuria, FontStyle.Bold);
            izenT.alignment = TextAnchor.MiddleLeft;
            Text balioT = Testua(p, balioa(), 26, new Vector2(0.64f, y), HudKoloreak.Ziana);
            void Aldatu(int d)
            {
                aldatu(d);
                JokoAukerak.Aplikatu(izena == "PANTAILA" || izena == "BEREIZMENA" || izena == "KALITATE GRAFIKOA");
                balioT.text = balioa();
            }

            foreach ((string sinboloa, float x, int d) in new[] { ("<", 0.55f, -1), (">", 0.73f, 1) })
            {
                Image f = _fabrika.Irudia($"Aukera_{izena}_{sinboloa}", p, _fabrika.Karratua, new Color(0.03f, 0.08f, 0.11f, 0.75f));
                f.raycastTarget = true;
                HudFabrika.Kokatu(f.rectTransform, new Vector2(x, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 48f));
                var b = f.gameObject.AddComponent<Button>();
                ColorBlock k = b.colors;
                k.highlightedColor = new Color(0.55f, 0.9f, 1f);
                k.selectedColor = new Color(0.55f, 0.9f, 1f);
                b.colors = k;
                b.onClick.AddListener(() => Aldatu(d));
                Text s = _fabrika.Testua("Sinboloa", f.transform, 30, HudKoloreak.Ziana, TextAnchor.MiddleCenter, FontStyle.Bold);
                s.text = sinboloa;
                HudFabrika.Bete(s.rectTransform);
                _botoiak.Add(b);
            }
        }

        private static void Hautatu(Button b)
        {
            if (EventSystem.current != null && b != null)
            {
                EventSystem.current.SetSelectedGameObject(b.gameObject);
            }
        }

        private static void GertaeraSistema()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var o = new GameObject("EventSystem");
            DontDestroyOnLoad(o);
            o.AddComponent<EventSystem>();
            o.AddComponent<InputSystemUIInputModule>();
        }

        private static void Kurtsorea(bool askatuta)
        {
            Cursor.lockState = askatuta ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = askatuta;
        }

        private static void Kargatu(string eszena)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_instantzia != null)
            {
                _instantzia._atzera = null;
            }

            Debug.Log($"{Marka}_KARGATU {eszena}");
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(EditorEszenaBidea(eszena), new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(eszena);
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editorean: eszenaren bidea izenetik. A11.10: lehenik build-zerrendan (A11_Sarrera Proba/A11-n dago; lehen bidea finkoa zen eta
        /// "LoadSceneAsyncInPlayMode expects a valid full path" errorearekin menua geldirik geratzen zen); bestela lehengo karpetak.
        /// </summary>
        private static string EditorEszenaBidea(string eszena)
        {
            foreach (UnityEditor.EditorBuildSettingsScene s in UnityEditor.EditorBuildSettings.scenes)
            {
                if (System.IO.Path.GetFileNameWithoutExtension(s.path) == eszena)
                {
                    return s.path;
                }
            }

            return eszena.Contains("AmaieraZinematika") ? $"Assets/_Eclipse/Eszenak/Proba/{eszena}.unity" : $"Assets/_Eclipse/Eszenak/{eszena}.unity";
        }
#endif

        private static void Irten()
        {
            Debug.Log($"{Marka}_IRTEN");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
