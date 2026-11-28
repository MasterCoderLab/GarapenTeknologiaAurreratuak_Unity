using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Hud;
using Eclipse.Inbentarioak;
using Eclipse.Jokoa;
using Eclipse.Misioak;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Eclipse.Narratiba
{
    /// <summary>Gertu dagoen elementu narratibo bat (NPC-a edo dokumentua): E teklarekin erabiltzen da.</summary>
    public interface INarratibaElementua
    {
        string Etiketa { get; }
        Vector3 Kokapena { get; }
        float Erradioa { get; }
        bool Erabilgarria { get; }
        void Erabili(NarratibaKudeatzailea kudeatzailea);
    }

    /// <summary>
    /// A11: narratibaren kudeatzailea (eszena bakoitzean bat, behar denean sortua): elkarrizketak (erretratu bizia, idazmakina-efektua,
    /// erantzunak 1-4 edo ↑↓ + E), dokumentuak eta ARTXIBOA (J: dokumentuak, pistak, erabakiak), eta gertu dauden elementuen abisua
    /// "[E] ...". Panel bat irekita dagoenean jokoa pausatzen da (timeScale 0) eta jokalariaren sarrera blokeatzen da. Ekintzen munduko
    /// zatia hemen exekutatzen da: misio-helburua (LevelManager.HelburuaBete) eta gertaerak (<see cref="Gertaera"/>).
    /// Interfazea HudFabrika-rekin (HUD-aren paleta eta letra-tipo berak). Euskaraz.
    /// </summary>
    public sealed class NarratibaKudeatzailea : MonoBehaviour
    {
        private const string Marka = "ECL_NARRATIBA";
        private const float IdazAbiadura = 70f; // karaktere/s
        private const string UiKarpeta = "Audioa/A11/UI/";
        private const string IrakasleAhotsa = "Audioa/A11/Ahotsak/Ahotsa_Irakaslea_";
        private int _soinuKaraktereak;
        private static NarratibaKudeatzailea _instantzia;
        private static readonly List<INarratibaElementua> Elementuak = new List<INarratibaElementua>();

        private enum Modua
        {
            Ezer,
            Elkarrizketa,
            Artxiboa,
        }

        private enum Fitxa
        {
            Dokumentuak,
            Pistak,
            Erabakiak,
        }

        /// <summary>Panel narratibo bat irekita (beste interfazeek sarrera ez hartzeko: JokoMenua, HudKudeatzailea, terminalak).</summary>
        public static bool Irekita => _instantzia != null && _instantzia._modua != Modua.Ezer;

        /// <summary>
        /// A11.11: panela itxi den fotograma. Panela ixten duen tekla (Esc, E, B) fotograma berean beste sistema batek ere irakur dezake
        /// (Update-en ordena): jokalariaren kontrolak (Esc → kurtsorea askatu) eta armak (klik) honekin baztertzen dute.
        /// </summary>
        public static int ItxiFotograma { get; private set; } = -10;

        /// <summary>A11.11: panela fotograma honetan edo aurrekoan itxi da (sarrera hori ez prozesatu).</summary>
        public static bool BerriTxikiItxita => Time.frameCount - ItxiFotograma <= 1;

        /// <summary>Narratibaren gertaera bat (adib. "irakaslea_etsai"): NPC-ek eta eszenek entzuten dute.</summary>
        public static event Action<string> Gertaera;

        public static NarratibaKudeatzailea Instantzia
        {
            get
            {
                if (_instantzia == null)
                {
                    _instantzia = new GameObject("NarratibaKudeatzailea").AddComponent<NarratibaKudeatzailea>();
                }

                return _instantzia;
            }
        }

        public static NarratibaEgoera Egoera => GameManager.Saioa.Narratiba;

        public static void Erregistratu(INarratibaElementua e)
        {
            if (e != null && !Elementuak.Contains(e))
            {
                Elementuak.Add(e);
                _ = Instantzia;
            }
        }

        public static void Kendu(INarratibaElementua e) => Elementuak.Remove(e);

        /// <summary>
        /// Domeinua birkargatu gabe Play-n sartzean (proiektuaren ezarpena) estatikoak ez dira berrabiarazten: aurreko saioko elementu
        /// suntsituak eta harpidedunak garbitu.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void EstatikoakGarbitu()
        {
            Elementuak.Clear();
            _instantzia = null;
            Gertaera = null;
            ItxiFotograma = -10;
        }

        // ---------- Egoera ----------
        private Modua _modua = Modua.Ezer;
        private ElkarrizketaLogika _elkarrizketa;
        private NpcElkarrizketa _npc;
        private string _idazteko = string.Empty;
        private float _idatzita;
        private int _hautatua;

        /// <summary>Erantzunak noiztik dauden ikusgai (denbora erreala): E-k ez ditu berehala baieztatzen (E errepikatuz ez aukeratzeko).</summary>
        private float _erantzunakNoiz = float.MaxValue;
        private const float BaieztatzeTartea = 0.35f;
        private Fitxa _fitxa = Fitxa.Dokumentuak;
        private int _dokHautatua;
        private float _aurrekoDenbora = 1f;
        private INarratibaElementua _hurbilena;
        private readonly List<Canvas> _ezkutatuak = new List<Canvas>();
        private readonly Dictionary<string, DokumentuDatuak> _dokumentuak = new Dictionary<string, DokumentuDatuak>();

        // ---------- Interfazea ----------
        private HudFabrika _f;
        private Canvas _oihala;
        private RectTransform _abisua;
        private Text _abisuTestua;
        private RectTransform _elkPanela;
        private Image _elkMarra;
        private RawImage _erretratua;
        private Text _hizlaria;
        private Text _rola;
        private Text _testua;
        private Text _erantzunak;
        private Text _elkLaguntza;
        // A11.11: artxiboa TextMeshPro-rekin (ArtxiboPanela): fitxa bakoitzeko hautapena, ikusita-markaren denbora, makilaren errepikapena
        // eta kurtsorearen aurreko egoera (artxiboan sagua askatzen da klik egiteko).
        private ArtxiboPanela _artxiboa;
        private int _pistaHautatua;
        private int _erabakiHautatua;
        private string _ikusten;
        private float _ikusiNoiztik;
        private float _makilaHurrengoa;
        private CursorLockMode _aurrekoKurtsorea = CursorLockMode.Locked;
        private int _dokumentuGuztiak = -1;

        /// <summary>Probetarako: uneko elkarrizketa (null: ez dago).</summary>
        public ElkarrizketaLogika UnekoElkarrizketa => _elkarrizketa;

        /// <summary>Probetarako: erakusten den testua (idazmakinak erakutsitakoa).</summary>
        public string ErakutsitakoTestua => _testua != null ? _testua.text : string.Empty;

        /// <summary>A11.11 probetarako: artxiboa irekita, uneko fitxa, hautapena eta gorputzaren korritzea (1 goian, 0 behean).</summary>
        public bool ArtxiboaIrekita => _modua == Modua.Artxiboa;

        public string ArtxiboFitxa => _fitxa.ToString();

        public int ArtxiboHautatua => Hautatua;

        public float ArtxiboKorritzea => _artxiboa != null ? _artxiboa.Korritzea : 1f;

        public bool ArtxiboKorritzekoa => _artxiboa != null && _artxiboa.Korritzekoa;

        /// <summary>Probetarako: artxiboan hautatutako dokumentua.</summary>
        public string HautatutakoDokumentua => _dokHautatua >= 0 && _dokHautatua < Egoera.Dokumentuak.Count ? Egoera.Dokumentuak[_dokHautatua] : null;

        private void Awake()
        {
            if (_instantzia != null && _instantzia != this)
            {
                Destroy(gameObject);
                return;
            }

            _instantzia = this;
            foreach (DokumentuDatuak d in Resources.LoadAll<DokumentuDatuak>("Narratiba"))
            {
                if (!string.IsNullOrEmpty(d.Id))
                {
                    _dokumentuak[d.Id] = d;
                }
            }

            InterfazeaSortu();
        }

        private void OnDestroy()
        {
            if (_instantzia == this)
            {
                if (_modua != Modua.Ezer)
                {
                    Time.timeScale = _aurrekoDenbora;
                }

                _instantzia = null;
            }

            _f?.Dispose();
        }

        /// <summary>A11.11: inbentariorako laburpena (aurkitutako dokumentuak, ikusi gabeak, pistak eta erabakiak) eta nola ireki.</summary>
        public static string ArtxiboLaburpena()
        {
            NarratibaEgoera e = Egoera;
            int guztira = Resources.LoadAll<DokumentuDatuak>("Narratiba").Length;
            int pistak = Resources.LoadAll<DokumentuDatuak>("Narratiba").Count(d => !string.IsNullOrEmpty(d.Pista) && e.Irakurrita(d.Id));
            int berriak = e.IkusiGabeak;
            return $"DOKUMENTUAK <b>{e.Dokumentuak.Count}/{guztira}</b>{(berriak > 0 ? $"  <color=#FFB833>● {berriak} berri</color>" : string.Empty)}"
                   + $"   ·   PISTAK <b>{pistak}</b>   ·   ERABAKIAK <b>{e.Erabakiak.Count}</b>        <color=#5E7380>[J] / [Gurutzea ←]  Ireki</color>";
        }

        public DokumentuDatuak Dokumentua(string id) => !string.IsNullOrEmpty(id) && _dokumentuak.TryGetValue(id, out DokumentuDatuak d) ? d : null;

        // ---------- API ----------

        /// <summary>Elkarrizketa hasi NPC batekin (npc null izan daiteke: irratia, intercom-a).</summary>
        public bool ElkarrizketaHasi(ElkarrizketaDatuak datuak, NpcElkarrizketa npc)
        {
            if (datuak == null || _modua != Modua.Ezer)
            {
                return false;
            }

            _elkarrizketa = new ElkarrizketaLogika(datuak, Egoera);
            _npc = npc;
            if (_elkarrizketa.Amaituta)
            {
                Debug.LogWarning($"{Marka}_OHARRA {datuak.Id}: hasierako nodorik ez ({datuak.Hasiera}).");
                _elkarrizketa = null;
                return false;
            }

            Ireki(Modua.Elkarrizketa);
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Elkarrizketa_Ireki", 0.7f);
            _npc?.ElkarrizketaHasi(this);
            NodoaErakutsi();
            Debug.Log($"{Marka}_ELKARRIZKETA {datuak.Id} hasita");
            return true;
        }

        /// <summary>Dokumentu bat irakurri: artxibora gehitu (lehen aldian ekintza) eta artxiboa ireki hartan.</summary>
        public bool DokumentuaIrakurri(DokumentuDatuak d)
        {
            if (d == null || _modua == Modua.Elkarrizketa)
            {
                return false;
            }

            _dokumentuak[d.Id] = d;
            bool berria = Egoera.DokumentuaGehitu(d.Id);
            if (berria)
            {
                EkintzaExekutatu(d.Ekintza, true);
                Debug.Log($"{Marka}_DOKUMENTUA {d.Id} irakurrita (berria)");
            }

            // A11 audioa: datu-sarrera; pista berria bada, aurkikuntzaren txilina; ahotsa badu, sistemaren mezua.
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Dokumentua", 0.75f);
            if (berria && !string.IsNullOrEmpty(d.Pista))
            {
                SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Pista", 0.6f);
            }

            SoinuLaguntzailea.Ahotsa(SoinuLaguntzailea.Klipa(d.Ahotsa), 0.9f);

            _fitxa = Fitxa.Dokumentuak;
            _dokHautatua = Mathf.Max(0, Egoera.Dokumentuak.ToList().IndexOf(d.Id));
            if (_modua != Modua.Artxiboa)
            {
                Ireki(Modua.Artxiboa);
            }

            ArtxiboaEguneratu();
            return true;
        }

        public void ArtxiboaIreki()
        {
            if (_modua != Modua.Ezer)
            {
                return;
            }

            _dokHautatua = Mathf.Max(0, Egoera.Dokumentuak.Count - 1);
            Ireki(Modua.Artxiboa);
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Dokumentua", 0.6f);
            ArtxiboaEguneratu();
        }

        /// <summary>Uneko panela itxi.</summary>
        public void Itxi()
        {
            if (_modua == Modua.Ezer)
            {
                return;
            }

            bool artxiboa = _modua == Modua.Artxiboa;
            if (_modua == Modua.Elkarrizketa)
            {
                // Itxi aurretik, exekutatu gabeko munduko ekintzak.
                foreach (NarratibaEkintza e in _elkarrizketa?.Ekintzak() ?? new List<NarratibaEkintza>())
                {
                    EkintzaExekutatu(e, false);
                }

                // A11.12: elkarrizketa ixtean (amaitu, Esc, urrundu) bere ahotsa eten.
                if (_elkAhotsa)
                {
                    SoinuLaguntzailea.AhotsaGelditu();
                    _elkAhotsa = false;
                }

                NpcElkarrizketa npc = _npc;
                _npc = null;
                string id = _elkarrizketa?.Datuak != null ? _elkarrizketa.Datuak.Id : "?";
                _elkarrizketa = null;
                npc?.ElkarrizketaAmaitu();
                Debug.Log($"{Marka}_ELKARRIZKETA {id} amaituta");
            }

            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Elkarrizketa_Itxi", 0.6f);
            SoinuLaguntzailea.AhotsaGelditu();
            _modua = Modua.Ezer;
            _elkPanela.gameObject.SetActive(false);
            _artxiboa.Erakutsi(false);
            if (artxiboa)
            {
                // Sagua berriro blokeatu (artxiboan askatuta zegoen klik egiteko).
                Cursor.lockState = _aurrekoKurtsorea;
                Cursor.visible = _aurrekoKurtsorea != CursorLockMode.Locked;
            }

            ItxiFotograma = Time.frameCount;
            HudakEzkutatu(false);
            Time.timeScale = _aurrekoDenbora;
            EsploratzaileKontrola j = FindAnyObjectByType<EsploratzaileKontrola>();
            if (j != null)
            {
                j.SarreraBlokeatuta = false;
                j.OnGuiEzkutatu = false;
            }
        }

        /// <summary>Elkarrizketan erantzun bat aukeratu (probetarako ere: sarrera errealaren baliokidea, interfazearen bidez).</summary>
        public bool Erantzun(int indizea)
        {
            if (_modua != Modua.Elkarrizketa || _elkarrizketa == null)
            {
                return false;
            }

            if (!IdazketaAmaituta())
            {
                _idatzita = _idazteko.Length;
                return true;
            }

            if (!_elkarrizketa.Aukeratu(indizea))
            {
                return false;
            }

            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Baieztatu", 0.7f);

            MunduEkintzak();
            if (_elkarrizketa.Amaituta)
            {
                Itxi();
                return true;
            }

            NodoaErakutsi();
            return true;
        }

        /// <summary>Elkarrizketan jarraitu (erantzunik gabeko nodoa) edo idazketa osatu.</summary>
        public bool Jarraitu()
        {
            if (_modua != Modua.Elkarrizketa || _elkarrizketa == null)
            {
                return false;
            }

            if (!IdazketaAmaituta())
            {
                _idatzita = _idazteko.Length;
                return true;
            }

            if (_elkarrizketa.Erantzunak.Count > 0)
            {
                // E-z baieztatzeko, erantzunak gutxienez BaieztatzeTartea ikusgai (zenbakiek, berriz, berehala aukeratzen dute).
                return Time.unscaledTime - _erantzunakNoiz >= BaieztatzeTartea && Erantzun(_hautatua);
            }

            _elkarrizketa.Aurrera();
            MunduEkintzak();
            if (_elkarrizketa.Amaituta)
            {
                Itxi();
                return true;
            }

            NodoaErakutsi();
            return true;
        }

        // ---------- Barnekoa ----------

        private void Ireki(Modua modua)
        {
            _modua = modua;
            _aurrekoDenbora = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            EsploratzaileKontrola j = FindAnyObjectByType<EsploratzaileKontrola>();
            if (j != null)
            {
                j.SarreraBlokeatuta = true;
                j.OnGuiEzkutatu = true;
            }

            _elkPanela.gameObject.SetActive(modua == Modua.Elkarrizketa);
            _artxiboa.Erakutsi(modua == Modua.Artxiboa);
            if (modua == Modua.Artxiboa)
            {
                // A11.11: saguarekin zerrendan, fitxetan eta botoietan klik egiteko: kurtsorea askatu (itxitakoan berreskuratzen da).
                _aurrekoKurtsorea = Cursor.lockState;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (EventSystem.current == null)
                {
                    var es = new GameObject("EventSystem");
                    es.AddComponent<EventSystem>();
                    es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                }

                EventSystem.current.SetSelectedGameObject(null);
                _ikusten = null;
            }

            _abisua.gameObject.SetActive(false);
            HudakEzkutatu(true);
        }

        /// <summary>Borroka-HUDa eta misioaren HUDa ezkutatu panel narratiboa irekita dagoen bitartean (gainjartzerik ez: A11 kapturak).</summary>
        private void HudakEzkutatu(bool ezkutatu)
        {
            if (!ezkutatu)
            {
                foreach (Canvas c in _ezkutatuak)
                {
                    if (c != null)
                    {
                        c.enabled = true;
                    }
                }

                _ezkutatuak.Clear();
                return;
            }

            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (c.enabled && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c != _oihala
                    && (c.GetComponentInParent<Borroka.BorrokaHud>() != null || c.GetComponentInParent<HudKudeatzailea>() != null))
                {
                    c.enabled = false;
                    _ezkutatuak.Add(c);
                }
            }
        }

        private void MunduEkintzak()
        {
            foreach (NarratibaEkintza e in _elkarrizketa.Ekintzak())
            {
                EkintzaExekutatu(e, false);
            }
        }

        /// <summary>Ekintza exekutatu. <paramref name="egoeraBarne"/>: banderak eta dokumentua ere (dokumentuetan; elkarrizketetan logikak egiten du).</summary>
        private void EkintzaExekutatu(NarratibaEkintza e, bool egoeraBarne)
        {
            if (e == null)
            {
                return;
            }

            if (egoeraBarne)
            {
                Egoera.Aplikatu(e);
            }

            if (!string.IsNullOrEmpty(e.Helburua))
            {
                LevelManager kudeatzailea = FindAnyObjectByType<LevelManager>();
                BeteEmaitza emaitza = kudeatzailea != null ? kudeatzailea.HelburuaBete(e.Helburua) : BeteEmaitza.Ezezaguna;
                Debug.Log($"{Marka}_HELBURUA {e.Helburua}: {emaitza}");
            }

            if (!string.IsNullOrEmpty(e.Gertaera))
            {
                Debug.Log($"{Marka}_GERTAERA {e.Gertaera}");
                Gertaera?.Invoke(e.Gertaera);
            }
        }

        private bool IdazketaAmaituta() => _idatzita >= _idazteko.Length;

        private void NodoaErakutsi()
        {
            ElkarrizketaNodoa n = _elkarrizketa.Unekoa;
            bool jokalaria = _elkarrizketa.Hizlaria == "HypJo";
            _hizlaria.text = jokalaria ? "HYPJO" : _elkarrizketa.Hizlaria.ToUpperInvariant();
            _rola.text = jokalaria ? "Segurtasun- eta sistema-teknikaria" : _elkarrizketa.Datuak.Rola;
            Color kolorea = n.Alerta ? HudKoloreak.Gorria : jokalaria ? HudKoloreak.Anbarra : HudKoloreak.Ziana;
            _hizlaria.color = kolorea;
            _elkMarra.color = kolorea;
            _idazteko = n.Testua ?? string.Empty;
            _idatzita = 0f;
            _soinuKaraktereak = 0;
            _hautatua = 0;
            _erretratua.enabled = !jokalaria && _npc != null && _npc.Erretratua != null;
            _erretratua.texture = _erretratua.enabled ? _npc.Erretratua : null;
            _npc?.NodoaAldatu(n.Alerta);
            // A11.12: nodoaren ahotsa (Piper). Aurrekoa beti eten (ez da gainjartzen); klipik ez badago, marmarra (A).
            AudioClip ahotsa = jokalaria ? null : SoinuLaguntzailea.ElkarrizketaKlipa(_elkarrizketa.Datuak != null ? _elkarrizketa.Datuak.Id : null, n.Id);
            if (_elkAhotsa || ahotsa != null)
            {
                SoinuLaguntzailea.AhotsaGelditu();
            }

            _elkAhotsa = ahotsa != null;
            if (_elkAhotsa)
            {
                SoinuLaguntzailea.Ahotsa(ahotsa, n.Alerta ? 1f : 0.95f);
            }

            ErantzunakEguneratu();
        }

        /// <summary>A11.12: uneko nodoak ahots grabatua du (marmarra ez da jotzen).</summary>
        private bool _elkAhotsa;

        /// <summary>Probetarako: elkarrizketako ahotsa entzuten ari den.</summary>
        public bool ElkarrizketaAhotsa => _elkAhotsa && SoinuLaguntzailea.AhotsaEntzuten;

        private void ErantzunakEguneratu()
        {
            IReadOnlyList<ElkarrizketaErantzuna> e = _elkarrizketa.Erantzunak;
            if (e.Count == 0 || !IdazketaAmaituta())
            {
                _erantzunakNoiz = float.MaxValue;
                _erantzunak.text = string.Empty;
                _elkLaguntza.text = IdazketaAmaituta() ? "[E]  Jarraitu" : "[E]  Saltatu";
                return;
            }

            if (_erantzunakNoiz == float.MaxValue)
            {
                _erantzunakNoiz = Time.unscaledTime;
            }

            _erantzunak.text = string.Join("\n", e.Select((x, i) =>
                i == _hautatua ? $"<color=#FFB833>►  {i + 1}.  {x.Testua}</color>" : $"<color=#8FA3AE>     {i + 1}.  {x.Testua}</color>"));
            _elkLaguntza.text = "[1-4]  Erantzun     [↑↓]  Hautatu     [E]  Baieztatu";
        }

        private void Update()
        {
            if (_modua == Modua.Elkarrizketa)
            {
                ElkarrizketaSarrera();
            }
            else if (_modua == Modua.Artxiboa)
            {
                ArtxiboSarrera();
            }
            else
            {
                AbisuaEtaErabilera();
            }
        }

        private void ElkarrizketaSarrera()
        {
            bool aurrekoaOsoa = IdazketaAmaituta();
            _idatzita = Mathf.Min(_idazteko.Length, _idatzita + Time.unscaledDeltaTime * IdazAbiadura);
            _testua.text = _idazteko.Substring(0, Mathf.FloorToInt(_idatzita));
            IdazketaSoinua();
            if (!aurrekoaOsoa && IdazketaAmaituta())
            {
                ErantzunakEguneratu();
            }

            Keyboard t = Keyboard.current;
            Gamepad m = Gamepad.current;
            int erantzunKop = _elkarrizketa.Erantzunak.Count;
            if (IdazketaAmaituta() && erantzunKop > 0)
            {
                int aurrekoa = _hautatua;
                if ((t != null && (t.downArrowKey.wasPressedThisFrame || t.sKey.wasPressedThisFrame)) || (m != null && m.dpad.down.wasPressedThisFrame))
                {
                    _hautatua = (_hautatua + 1) % erantzunKop;
                }
                else if ((t != null && (t.upArrowKey.wasPressedThisFrame || t.wKey.wasPressedThisFrame)) || (m != null && m.dpad.up.wasPressedThisFrame))
                {
                    _hautatua = (_hautatua + erantzunKop - 1) % erantzunKop;
                }

                if (aurrekoa != _hautatua)
                {
                    SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Aukera", 0.6f);
                    ErantzunakEguneratu();
                }

                if (t != null)
                {
                    Key[] zenbakiak = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
                    for (int i = 0; i < Mathf.Min(4, erantzunKop); i++)
                    {
                        if (t[zenbakiak[i]].wasPressedThisFrame)
                        {
                            Erantzun(i);
                            return;
                        }
                    }
                }
            }

            bool jarraitu = (t != null && (t.eKey.wasPressedThisFrame || t.enterKey.wasPressedThisFrame || t.spaceKey.wasPressedThisFrame))
                            || (m != null && (m.buttonSouth.wasPressedThisFrame || m.buttonNorth.wasPressedThisFrame));
            if (jarraitu)
            {
                Jarraitu();
            }
        }

        private void ArtxiboSarrera()
        {
            Keyboard t = Keyboard.current;
            Gamepad m = Gamepad.current;
            _artxiboa.Animatu();
            IkusitaEgiaztatu();
            bool itxi = (t != null && (t.escapeKey.wasPressedThisFrame || t.jKey.wasPressedThisFrame || t.eKey.wasPressedThisFrame))
                        || (m != null && (m.buttonEast.wasPressedThisFrame || m.selectButton.wasPressedThisFrame));
            if (itxi)
            {
                Itxi();
                return;
            }

            // Ezkerreko makila: errepikapena (0,2 s) zerrendan mugitzeko.
            bool makilaBehera = false;
            bool makilaGora = false;
            float ly = m != null ? m.leftStick.ReadValue().y : 0f;
            if (Mathf.Abs(ly) > 0.6f)
            {
                if (Time.unscaledTime >= _makilaHurrengoa)
                {
                    makilaBehera = ly < 0f;
                    makilaGora = ly > 0f;
                    _makilaHurrengoa = Time.unscaledTime + 0.22f;
                }
            }
            else
            {
                _makilaHurrengoa = 0f;
            }

            bool behera = (t != null && (t.downArrowKey.wasPressedThisFrame || t.sKey.wasPressedThisFrame)) || (m != null && m.dpad.down.wasPressedThisFrame) || makilaBehera;
            bool gora = (t != null && (t.upArrowKey.wasPressedThisFrame || t.wKey.wasPressedThisFrame)) || (m != null && m.dpad.up.wasPressedThisFrame) || makilaGora;
            bool eskuina = (t != null && (t.rightArrowKey.wasPressedThisFrame || t.dKey.wasPressedThisFrame)) || (m != null && (m.dpad.right.wasPressedThisFrame || m.rightShoulder.wasPressedThisFrame));
            bool ezkerra = (t != null && (t.leftArrowKey.wasPressedThisFrame || t.aKey.wasPressedThisFrame)) || (m != null && (m.dpad.left.wasPressedThisFrame || m.leftShoulder.wasPressedThisFrame));
            if (behera || gora)
            {
                HautapenaMugitu(behera ? 1 : -1, true);
            }

            if (eskuina || ezkerra)
            {
                FitxaAldatu(((int)_fitxa + (eskuina ? 1 : 2)) % 3);
            }

            // Gorputza korritu: PgUp/PgDn (teklatua) eta eskuineko makila (mandoa); gurpila ScrollRect-ek berak.
            float korritu = 0f;
            if (t != null)
            {
                korritu += t.pageDownKey.wasPressedThisFrame ? 320f : 0f;
                korritu -= t.pageUpKey.wasPressedThisFrame ? 320f : 0f;
            }

            if (m != null)
            {
                float ry = m.rightStick.ReadValue().y;
                if (Mathf.Abs(ry) > 0.2f)
                {
                    korritu -= ry * 950f * Time.unscaledDeltaTime;
                }
            }

            if (!Mathf.Approximately(korritu, 0f))
            {
                _artxiboa.Korritu(korritu);
            }
        }

        /// <summary>Uneko fitxako zerrendaren elementu-kopurua.</summary>
        private int ZerrendaKopurua() => _fitxa == Fitxa.Dokumentuak ? Egoera.Dokumentuak.Count : _fitxa == Fitxa.Pistak ? Pistak().Count : Egoera.Erabakiak.Count;

        private int Hautatua
        {
            get => _fitxa == Fitxa.Dokumentuak ? _dokHautatua : _fitxa == Fitxa.Pistak ? _pistaHautatua : _erabakiHautatua;
            set
            {
                if (_fitxa == Fitxa.Dokumentuak)
                {
                    _dokHautatua = value;
                }
                else if (_fitxa == Fitxa.Pistak)
                {
                    _pistaHautatua = value;
                }
                else
                {
                    _erabakiHautatua = value;
                }
            }
        }

        /// <summary>Zerrendan mugitu (±1): teklatua, mandoa eta oineko botoiak. Biraka: geziekin bai; botoiekin ez.</summary>
        private void HautapenaMugitu(int norabidea, bool biraka)
        {
            int kop = ZerrendaKopurua();
            if (kop == 0)
            {
                return;
            }

            int berria = biraka ? (Hautatua + norabidea + kop) % kop : Mathf.Clamp(Hautatua + norabidea, 0, kop - 1);
            if (berria == Hautatua)
            {
                return;
            }

            Hautatua = berria;
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Aukera", 0.5f);
            SoinuLaguntzailea.AhotsaGelditu();
            ArtxiboaEguneratu();
        }

        private void HautapenaEzarri(int i)
        {
            if (i < 0 || i >= ZerrendaKopurua() || i == Hautatua)
            {
                return;
            }

            Hautatua = i;
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Aukera", 0.5f);
            SoinuLaguntzailea.AhotsaGelditu();
            ArtxiboaEguneratu();
        }

        private void FitxaAldatu(int f)
        {
            if (f == (int)_fitxa)
            {
                return;
            }

            _fitxa = (Fitxa)f;
            SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Fitxa", 0.7f);
            ArtxiboaEguneratu();
        }

        /// <summary>Dokumentua segundo batez pantailan → ikusita (zerrendako "BERRIA" kentzen da, korritzea mantenduz).</summary>
        private void IkusitaEgiaztatu()
        {
            string id = _fitxa == Fitxa.Dokumentuak ? HautatutakoDokumentua : null;
            if (id != _ikusten)
            {
                _ikusten = id;
                _ikusiNoiztik = Time.unscaledTime;
                return;
            }

            if (id != null && Time.unscaledTime - _ikusiNoiztik > 1.0f && Egoera.IkusitaMarkatu(id))
            {
                ArtxiboaEguneratu(false);
            }
        }

        private List<DokumentuDatuak> Pistak() => Egoera.Dokumentuak.Select(Dokumentua).Where(d => d != null && !string.IsNullOrEmpty(d.Pista)).ToList();

        private void AbisuaEtaErabilera()
        {
            EsploratzaileKontrola j = FindAnyObjectByType<EsploratzaileKontrola>();
            _hurbilena = null;
            if (j != null && !JokoMenua.PausanDago && !j.SarreraBlokeatuta)
            {
                float onena = float.MaxValue;
                foreach (INarratibaElementua e in Elementuak)
                {
                    if (e == null || (e is UnityEngine.Object o && o == null) || !e.Erabilgarria)
                    {
                        continue;
                    }

                    float d = Vector3.Distance(j.transform.position, e.Kokapena);
                    if (d <= e.Erradioa && d < onena)
                    {
                        onena = d;
                        _hurbilena = e;
                    }
                }
            }

            _abisua.gameObject.SetActive(_hurbilena != null);
            if (_hurbilena != null)
            {
                _abisuTestua.text = $"[E]  {_hurbilena.Etiketa}";
            }

            Keyboard t = Keyboard.current;
            Gamepad m = Gamepad.current;
            if (_hurbilena != null && ((t != null && t.eKey.wasPressedThisFrame) || (m != null && m.buttonNorth.wasPressedThisFrame)))
            {
                _hurbilena.Erabili(this);
            }
            else if (j != null && !JokoMenua.PausanDago && ((t != null && t.jKey.wasPressedThisFrame) || (m != null && m.dpad.left.wasPressedThisFrame)))
            {
                // A11.11: mandoan gurutzea ← (librea: ↑ linterna, → arma, ↓ inbentarioa).
                ArtxiboaIreki();
            }
        }

        /// <summary>
        /// Idazmakinaren soinua: NPC-ak "silabak" (irakaslearen ahotsa, tonu aldakorra; alertan altuago), HypJo-k klik leunak.
        /// Hiru karaktereko bat (zuriuneak eta puntuazioa salbu).
        /// </summary>
        private void IdazketaSoinua()
        {
            int erakutsiak = Mathf.FloorToInt(_idatzita);
            if (erakutsiak <= _soinuKaraktereak || erakutsiak == 0)
            {
                return;
            }

            char c = _idazteko[erakutsiak - 1];
            int aurrekoa = _soinuKaraktereak;
            _soinuKaraktereak = erakutsiak;
            if (!char.IsLetterOrDigit(c) || erakutsiak / 3 == aurrekoa / 3)
            {
                return;
            }

            ElkarrizketaNodoa n = _elkarrizketa?.Unekoa;
            bool jokalaria = _elkarrizketa != null && _elkarrizketa.Hizlaria == "HypJo";
            if (_elkAhotsa)
            {
                return;
            }

            if (jokalaria)
            {
                SoinuLaguntzailea.Jo2D(UiKarpeta + "UI_Idazketa_" + UnityEngine.Random.Range(1, 4), 0.5f, UnityEngine.Random.Range(0.95f, 1.05f));
                return;
            }

            AudioClip[] silabak = SoinuLaguntzailea.Multzoa(IrakasleAhotsa, 6);
            if (silabak.Length == 0)
            {
                return;
            }

            bool alerta = n != null && n.Alerta;
            SoinuLaguntzailea.Jo2D(silabak[UnityEngine.Random.Range(0, silabak.Length)], alerta ? 0.75f : 0.5f,
                UnityEngine.Random.Range(0.88f, 1.06f) * (alerta ? 1.18f : 1f), SoinuMota.Ahotsa);
        }

        private void ArtxiboaEguneratu(bool korrituGora = true)
        {
            IReadOnlyList<string> doks = Egoera.Dokumentuak;
            List<DokumentuDatuak> pistak = Pistak();
            IReadOnlyList<string> erabakiak = Egoera.Erabakiak;
            if (_dokumentuGuztiak < 0)
            {
                _dokumentuGuztiak = Resources.LoadAll<DokumentuDatuak>("Narratiba").Length;
            }

            var sarrerak = new List<ArtxiboPanela.Sarrera>();
            var e = new ArtxiboPanela.Edukia();
            string kontagailua;
            if (_fitxa == Fitxa.Dokumentuak)
            {
                int berriak = Egoera.IkusiGabeak;
                kontagailua = $"AURKITUTA {doks.Count}/{Mathf.Max(doks.Count, _dokumentuGuztiak)}{(berriak > 0 ? $"   <color=#FFB833>● {berriak} BERRI</color>" : string.Empty)}";
                foreach (string id in doks)
                {
                    DokumentuDatuak d = Dokumentua(id);
                    sarrerak.Add(d == null
                        ? new ArtxiboPanela.Sarrera(id, string.Empty, ArtxiboPanela.Grisa, !Egoera.Ikusita(id), false, false)
                        : new ArtxiboPanela.Sarrera(d.Izenburua, $"{Kodea(d)}  ·  {MotaIzena(d.Mota)}  ·  {d.Data}", MailaKolorea(d.Maila), !Egoera.Ikusita(id),
                            !string.IsNullOrEmpty(d.Pista), !string.IsNullOrEmpty(d.Ahotsa)));
                }

                if (doks.Count == 0)
                {
                    e.Izenburua = "Ez dago dokumenturik";
                    e.Gorputza = "Instalazioko terminalak, oharrak eta mezuak irakurtzean hemen gordetzen dira.\n\n[E] terminal edo dokumentu baten ondoan.";
                    e.GorputzKolorea = ArtxiboPanela.Grisa;
                }
                else
                {
                    _dokHautatua = Mathf.Clamp(_dokHautatua, 0, doks.Count - 1);
                    DokumentuDatuak d = Dokumentua(doks[_dokHautatua]);
                    if (d == null)
                    {
                        e.Izenburua = doks[_dokHautatua];
                        e.Gorputza = "(eduki gabea)";
                    }
                    else
                    {
                        e.MailaTestua = $"{MailaIzena(d.Maila)}   ·   {Kodea(d)}";
                        e.MailaKolorea = MailaKolorea(d.Maila);
                        e.MailaKliska = d.Maila == DokumentuMaila.Larrialdia || d.Maila == DokumentuMaila.Sailkatua;
                        e.Izenburua = d.Izenburua;
                        e.Datuak = new[]
                        {
                            $"<color=#5E8A99>EGILEA</color>  {d.Egilea,-30}  <color=#5E8A99>DATA</color>  {d.Data}",
                            $"<color=#5E8A99>SAILA </color>  {(string.IsNullOrEmpty(d.Saila) ? "—" : d.Saila),-30}  <color=#5E8A99>MOTA</color>  {MotaIzena(d.Mota)}",
                            $"<color=#5E8A99>GAIA  </color>  {(string.IsNullOrEmpty(d.Gaia) ? d.Izenburua : d.Gaia)}",
                        };
                        e.Gorputza = d.Testua;
                        e.GorputzKolorea = d.Mota == DokumentuMota.Kodea || d.Mota == DokumentuMota.Erregistroa ? new Color(0.62f, 1f, 0.72f) : ArtxiboPanela.TestuArgia;
                        e.Pista = d.Pista;
                        e.Ahotsa = !string.IsNullOrEmpty(d.Ahotsa);
                    }
                }
            }
            else if (_fitxa == Fitxa.Pistak)
            {
                kontagailua = $"{pistak.Count} PISTA";
                foreach (DokumentuDatuak d in pistak)
                {
                    sarrerak.Add(new ArtxiboPanela.Sarrera(d.Pista, $"{Kodea(d)}  ·  {d.Izenburua}", ArtxiboPanela.Anbarra, false, false, false));
                }

                if (pistak.Count == 0)
                {
                    e.Izenburua = "Oraindik ez dago pistarik";
                    e.Gorputza = "Dokumentuetako pistak hemen biltzen dira.";
                    e.GorputzKolorea = ArtxiboPanela.Grisa;
                }
                else
                {
                    _pistaHautatua = Mathf.Clamp(_pistaHautatua, 0, pistak.Count - 1);
                    DokumentuDatuak d = pistak[_pistaHautatua];
                    e.MailaTestua = $"PISTA {_pistaHautatua + 1}/{pistak.Count}";
                    e.MailaKolorea = ArtxiboPanela.Anbarra;
                    e.Izenburua = d.Pista;
                    e.Datuak = new[] { $"<color=#5E8A99>ITURRIA</color>  {d.Izenburua}", $"<color=#5E8A99>KODEA  </color>  {Kodea(d)}   ·   {d.Data}" };
                    e.Gorputza = "<color=#5E7380>Dokumentuaren zatia:</color>\n\n" + d.Testua;
                    e.GorputzKolorea = ArtxiboPanela.TestuArgia;
                }
            }
            else
            {
                kontagailua = $"{erabakiak.Count} ERABAKI";
                foreach (string er in erabakiak)
                {
                    sarrerak.Add(new ArtxiboPanela.Sarrera(ErabakiTestua(er), ErabakiIturria(er), ArtxiboPanela.Ziana, false, false, false));
                }

                if (erabakiak.Count == 0)
                {
                    e.Izenburua = "Oraindik ez duzu erabakirik hartu";
                    e.Gorputza = "Elkarrizketetan hartutako erabakiak hemen gordetzen dira, eta istorioa aldatzen dute.";
                    e.GorputzKolorea = ArtxiboPanela.Grisa;
                }
                else
                {
                    _erabakiHautatua = Mathf.Clamp(_erabakiHautatua, 0, erabakiak.Count - 1);
                    string er = erabakiak[_erabakiHautatua];
                    e.MailaTestua = $"ERABAKIA {_erabakiHautatua + 1}/{erabakiak.Count}";
                    e.MailaKolorea = ArtxiboPanela.Ziana;
                    e.Izenburua = ErabakiTestua(er);
                    e.Datuak = new[] { $"<color=#5E8A99>ELKARRIZKETA</color>  {ErabakiIturria(er)}" };
                    e.Gorputza = "Erabaki honek elkarrizketen eta misioen jarraipena aldatzen du.";
                    e.GorputzKolorea = ArtxiboPanela.TestuArgia;
                }
            }

            int hautatua = _fitxa == Fitxa.Dokumentuak ? _dokHautatua : _fitxa == Fitxa.Pistak ? _pistaHautatua : _erabakiHautatua;
            _artxiboa.Eguneratu((int)_fitxa, new[] { doks.Count, pistak.Count, erabakiak.Count }, kontagailua, sarrerak, hautatua, e, korrituGora);
        }

        private static string Kodea(DokumentuDatuak d) => !string.IsNullOrEmpty(d.Kodea) ? d.Kodea : d.Id.Replace("dok_", "DOK-").ToUpperInvariant();

        /// <summary>Erabakiaren formatua: "elkarrizketa/nodoa: erantzuna" (ErabakiaGorde).</summary>
        private static string ErabakiTestua(string erabakia) => erabakia.Substring(erabakia.IndexOf(':') + 1).Trim();

        private static string ErabakiIturria(string erabakia)
        {
            int i = erabakia.IndexOf(':');
            return i > 0 ? erabakia.Substring(0, i).Replace('_', ' ') : string.Empty;
        }

        private static string MailaIzena(DokumentuMaila m) => m switch
        {
            DokumentuMaila.Barnekoa => "BARNEKOA",
            DokumentuMaila.Pertsonala => "PERTSONALA",
            DokumentuMaila.Konfidentziala => "KONFIDENTZIALA",
            DokumentuMaila.Sailkatua => "SAILKATUA · AGINTARITZA",
            DokumentuMaila.Larrialdia => "LARRIALDIA",
            _ => "ARRUNTA",
        };

        private static Color MailaKolorea(DokumentuMaila m) => m switch
        {
            DokumentuMaila.Barnekoa => ArtxiboPanela.Ziana,
            DokumentuMaila.Pertsonala => ArtxiboPanela.Berdea,
            DokumentuMaila.Konfidentziala => ArtxiboPanela.Anbarra,
            DokumentuMaila.Sailkatua => ArtxiboPanela.Gorria,
            DokumentuMaila.Larrialdia => ArtxiboPanela.Gorria,
            _ => new Color(0.55f, 0.66f, 0.72f),
        };

        private static string MotaIzena(DokumentuMota m) => m switch
        {
            DokumentuMota.Mezua => "MEZUA",
            DokumentuMota.Txostena => "TXOSTENA",
            DokumentuMota.Kodea => "KODEA",
            DokumentuMota.Oharra => "OHARRA",
            _ => "ERREGISTROA",
        };

        private void InterfazeaSortu()
        {
            _f = new HudFabrika();
            _oihala = gameObject.AddComponent<Canvas>();
            _oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            _oihala.sortingOrder = 70;
            var eskalatzailea = gameObject.AddComponent<CanvasScaler>();
            eskalatzailea.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            eskalatzailea.referenceResolution = new Vector2(1920f, 1080f);
            eskalatzailea.matchWidthOrHeight = 0.5f;
            Transform erroa = transform;

            // Abisua: "[E] Hitz egin: ..." (beheko erdian, terminalen abisuaren gainean).
            _abisua = HudFabrika.Kokatu(_f.Panela("Abisua", erroa, HudKoloreak.Anbarra, HudKoloreak.FondoIluna), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 250f), new Vector2(640f, 54f));
            _abisuTestua = _f.Testua("Testua", _abisua, 26, HudKoloreak.Anbarra, TextAnchor.MiddleCenter, FontStyle.Bold);
            HudFabrika.Bete(_abisuTestua.rectTransform);
            _abisua.gameObject.SetActive(false);

            // Elkarrizketa: beheko panela.
            _elkPanela = HudFabrika.Kokatu(_f.Panela("Elkarrizketa", erroa, HudKoloreak.Ziana, HudKoloreak.FondoIluna), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(1560f, 340f));
            _elkMarra = _elkPanela.Find("Marra").GetComponent<Image>();
            RectTransform markoa = HudFabrika.Kokatu(_f.Irudia("ErretratuMarkoa", _elkPanela, _f.Karratua, HudKoloreak.ZianIluna).rectTransform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -26f), new Vector2(238f, 238f));
            var erretratuObj = _f.Elementua("Erretratua", markoa);
            HudFabrika.Kokatu(erretratuObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(228f, 228f));
            _erretratua = erretratuObj.gameObject.AddComponent<RawImage>();
            _erretratua.raycastTarget = false;
            _hizlaria = _f.Testua("Hizlaria", _elkPanela, 34, HudKoloreak.Ziana, TextAnchor.UpperLeft, FontStyle.Bold, true);
            HudFabrika.Kokatu(_hizlaria.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, -22f), new Vector2(760f, 44f));
            _rola = _f.Testua("Rola", _elkPanela, 20, HudKoloreak.Grisa);
            HudFabrika.Kokatu(_rola.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(292f, -66f), new Vector2(760f, 28f));
            _testua = _f.Testua("Testua", _elkPanela, 27, HudKoloreak.Zuria, TextAnchor.UpperLeft, FontStyle.Normal, true);
            _testua.supportRichText = true;
            HudFabrika.Kokatu(_testua.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(292f, -104f), new Vector2(720f, 210f));
            _erantzunak = _f.Testua("Erantzunak", _elkPanela, 25, HudKoloreak.Grisa);
            _erantzunak.supportRichText = true;
            _erantzunak.lineSpacing = 1.25f;
            HudFabrika.Kokatu(_erantzunak.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -40f), new Vector2(520f, 250f));
            _elkLaguntza = _f.Testua("Laguntza", _elkPanela, 19, HudKoloreak.ZianIluna, TextAnchor.LowerRight);
            HudFabrika.Kokatu(_elkLaguntza.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 14f), new Vector2(700f, 28f));
            _elkPanela.gameObject.SetActive(false);

            // A11.11: artxiboa (TextMeshPro): saguaren ekintzak hemen lotzen dira; teklatua eta mandoa ArtxiboSarrera-n.
            _artxiboa = new ArtxiboPanela(erroa);
            _artxiboa.Hautatu += HautapenaEzarri;
            _artxiboa.FitxaAukeratu += FitxaAldatu;
            _artxiboa.Mugitu += d => HautapenaMugitu(d, false);
            _artxiboa.Itxi += Itxi;
        }
    }
}
