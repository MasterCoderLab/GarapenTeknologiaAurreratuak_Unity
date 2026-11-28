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
            _iluntzeAlfa = m != Modua.Bat ? 1f : 0f;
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

            Keyboard teklatua = Keyboard.current;
            Gamepad mandoa = Gamepad.current;
            bool esc = teklatua != null && teklatua.escapeKey.wasPressedThisFrame;
            bool start = mandoa != null && mandoa.startButton.wasPressedThisFrame;
            bool atzera = esc || (mandoa != null && mandoa.buttonEast.wasPressedThisFrame);
            if (_modua == Modua.Misioa && (start || (esc && !_hudIrekita)) && _atzera == null)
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

            // Teklatua/mandoa: hautapenik ez badago, lehen botoia hautatu (nabigazioa beti dabil).
            if (_botoiak.Count > 0 && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null
                && ((mandoa != null && mandoa.leftStick.ReadValue().sqrMagnitude > 0.2f) || (teklatua != null && (teklatua.downArrowKey.wasPressedThisFrame || teklatua.upArrowKey.wasPressedThisFrame))))
            {
                Button lehena = _botoiak.Find(b => b != null && b.interactable);
                if (lehena != null)
                {
                    EventSystem.current.SetSelectedGameObject(lehena.gameObject);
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
            Botoia(p, "AUKERAK", 2, () => AukerakPantaila(HasieraPantaila));
            Botoia(p, "KONTROLAK", 3, () => KontrolakPantaila(HasieraPantaila));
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
            Botoia(p, "AUKERAK", 2, () => AukerakPantaila(PausaPantaila));
            Botoia(p, "KONTROLAK", 3, () => KontrolakPantaila(PausaPantaila));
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

        private void AukerakPantaila(System.Action itzuli)
        {
            RectTransform p = PantailaSortu("Aukerak", _modua == Modua.Hasiera ? 0.84f : 0.88f);
            _atzera = () =>
            {
                JokoAukerak.Gorde();
                itzuli();
            };
            Izenburua(p, "AUKERAK", 72, new Vector2(0.5f, 0.86f), HudKoloreak.Zuria);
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
            Aukera(p, lerroa++, "KAMERAREN SENTIKORTASUNA", () => $"{JokoAukerak.Sentikortasuna:0.0}", d => JokoAukerak.Sentikortasuna += d * 0.1f);
            // A9: distira (gela ilunetan ikusgarritasuna); 0 = diseinatutako giroa.
            Aukera(p, lerroa++, "DISTIRA", () => JokoAukerak.Distira == 0f ? "0 (LEHENETSIA)" : JokoAukerak.Distira.ToString("+0.00;-0.00", System.Globalization.CultureInfo.InvariantCulture),
                d =>
                {
                    JokoAukerak.Distira += d * 0.15f;
                    Efektuak.PostProzesua.DistiraEguneratu();
                });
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
            Botoia(p, "ATZERA", 6, _atzera, 0.12f);
            Hautatu(_botoiak[0]);
        }

        private void KontrolakPantaila(System.Action itzuli)
        {
            RectTransform p = PantailaSortu("Kontrolak", _modua == Modua.Hasiera ? 0.84f : 0.88f);
            _atzera = itzuli;
            Izenburua(p, "KONTROLAK", 72, new Vector2(0.5f, 0.86f), HudKoloreak.Zuria);
            // A9: taularen atzean panel iluna: erdiko zutabea menuko tankearen distiraren gainean irakurgarri.
            Image taulaFondoa = _fabrika.Irudia("TaulaFondoa", p, _fabrika.Karratua, new Color(0.01f, 0.02f, 0.03f, 0.8f));
            HudFabrika.Kokatu(taulaFondoa.rectTransform, new Vector2(0.515f, 0.486f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 690f));
            string[,] taula =
            {
                { "EKINTZA", "TEKLATUA ETA SAGUA", "MANDOA (XBOX / XINPUT)" },
                { "Mugitu", "W A S D", "Ezkerreko makila" },
                { "Begiratu", "Sagua", "Eskuineko makila" },
                { "Korrika", "Shift", "LB / L3" },
                { "Makurtu", "Ctrl", "B" },
                { "Jauzi", "Zuriunea", "A" },
                { "Apuntatu", "Eskuin-klika", "LT" },
                { "Tiro", "Ezker-klika", "RT" },
                { "Birkargatu", "R", "X" },
                { "Arma aldatu (EMP / fusila)", "1 · 2 · Q · gurpila", "RB · Gurutzea →" },
                { "Erabili (terminalak)", "E", "Y" },
                { "Mapa / Inbentarioa", "M / Tab", "View / Gurutzea ↓" },
                { "Kamera (1. / 3. pertsona)", "V", "—" },
                { "Kasko-argia", "F", "Gurutzea ↑" },
                { "Pausa · Atzera", "Esc", "Start · B" },
            };
            for (int i = 0; i < taula.GetLength(0); i++)
            {
                // A9: 16 lerro (arma-aldaketa barne): tarte estuagoa, oharraren eta ATZERA botoiaren gainetik.
                float y = 0.775f - i * 0.0385f;
                Color k = i == 0 ? HudKoloreak.Ziana : HudKoloreak.Zuria;
                FontStyle e = i == 0 ? FontStyle.Bold : FontStyle.Normal;
                Testua(p, taula[i, 0], 23, new Vector2(0.27f, y), k, e);
                Testua(p, taula[i, 1], 23, new Vector2(0.52f, y), k, e);
                Testua(p, taula[i, 2], 23, new Vector2(0.76f, y), k, e);
            }

            Testua(p, "Mandoa Unity Input System-en bidez: teklatua eta sagua probatuta; mandoa ez da fisikoki probatu.", 18, new Vector2(0.5f, 0.145f), HudKoloreak.Grisa);
            Botoia(p, "ATZERA", 6, _atzera, 0.08f);
            Hautatu(_botoiak[0]);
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
            float y = 0.76f - lerroa * 0.052f; // A11.12: 12 lerro (IBILERA eta AHOTSAK A/B gehituta)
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
