using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.Misioak
{
    /// <summary>Terminala edo kontrol-puntua: jokalaria trigger-aren barruan dagoela, E teklak helburua betetzen du.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class MisioTerminala : MonoBehaviour
    {
        private static readonly Color Itxaroten = new Color(1f, 0.25f, 0.15f);
        private static readonly Color Aktibo = new Color(1f, 0.75f, 0.15f);
        private static readonly Color Eginda = new Color(0.2f, 1f, 0.4f);

        [SerializeField] private string _helburua;
        [SerializeField] private string _izena;
        [SerializeField] private LevelManager _kudeatzailea;
        [SerializeField] private Light _adierazlea;

        private Collider _barrukoa;
        private BoxCollider _kaxa;

        public string Helburua => _helburua;

        public string Izena => _izena;

        /// <summary>
        /// Kaxak ere gainjarri behar dira: CharacterController-a desaktibatzeak (adib. erorketa baten ondoren hasierara itzultzean)
        /// ez du OnTriggerExit pizten, eta bestela urrutitik erabil liteke terminala.
        /// </summary>
        public bool JokalariaBarruan => _barrukoa != null && _barrukoa.enabled && _kaxa != null && _kaxa.bounds.Intersects(_barrukoa.bounds);

        private void Awake()
        {
            _kaxa = GetComponent<BoxCollider>();
        }

        private void OnEnable()
        {
            GameEvents.HelburuaBeteta += HelburuaAldatuta;
        }

        private void OnDisable()
        {
            GameEvents.HelburuaBeteta -= HelburuaAldatuta;
        }

        private void Start()
        {
            AdierazleaEguneratu();
        }

        private void Update()
        {
            Keyboard teklatua = Keyboard.current;
            UnityEngine.InputSystem.Gamepad mandoa = UnityEngine.InputSystem.Gamepad.current;
            bool erabili = (teklatua != null && teklatua.eKey.wasPressedThisFrame) || (mandoa != null && mandoa.buttonNorth.wasPressedThisFrame);
            if (JokalariaBarruan && erabili && !Hud.JokoMenua.PausanDago && !Narratiba.NarratibaKudeatzailea.Irekita
                && (_kudeatzailea == null || !_kudeatzailea.InterfazeaIrekita))
            {
                Erabili();
            }
        }

        /// <summary>
        /// A11: baldintza narratiboa (NarratibaMisioKargatzailea-k ezartzen du misio-eszenan): helburuaren id-a jaso eta, terminala oraindik
        /// erabili ezin bada, jokalariari erakusteko mezua itzultzen du (adib. sarbide-kodea falta). Null: baldintzarik ez.
        /// </summary>
        public static System.Func<string, string> Baldintza;

        public BeteEmaitza Erabili()
        {
            string blokeoa = Baldintza?.Invoke(_helburua);
            if (!string.IsNullOrEmpty(blokeoa) && (_kudeatzailea == null || _kudeatzailea.Aktiboa(_helburua)))
            {
                Borroka.BorrokaHud.MezuaErakutsi(blokeoa);
                TerminalSoinua("Terminala_Ukatuta");
                return BeteEmaitza.EzDagokio;
            }

            BeteEmaitza emaitza = _kudeatzailea != null ? _kudeatzailea.HelburuaBete(_helburua) : BeteEmaitza.Ezezaguna;
            if (emaitza == BeteEmaitza.Onartua)
            {
                TerminalSoinua("Terminala_Erabili");
            }

            return emaitza;
        }

        /// <summary>A11.10 audioa v3: terminalaren erantzuna (onartua / ukatua). v1-v2: isilik, lehen bezala.</summary>
        private static void TerminalSoinua(string izena)
        {
            if (Jokoa.SoinuLaguntzailea.Bertsioa >= 3)
            {
                Jokoa.SoinuLaguntzailea.Jo2D(Jokoa.SoinuLaguntzailea.V3Karpeta + "Interfazea/" + izena, 0.75f);
            }
        }

        private void OnTriggerEnter(Collider beste)
        {
            if (beste is CharacterController)
            {
                _barrukoa = beste;
            }
        }

        private void OnTriggerStay(Collider beste)
        {
            OnTriggerEnter(beste);
        }

        private void OnTriggerExit(Collider beste)
        {
            if (beste is CharacterController)
            {
                _barrukoa = null;
            }
        }

        private void HelburuaAldatuta(string id)
        {
            AdierazleaEguneratu();
        }

        private void AdierazleaEguneratu()
        {
            if (_adierazlea == null || _kudeatzailea == null || _kudeatzailea.Logika == null)
            {
                return;
            }

            MisioLogika logika = _kudeatzailea.Logika;
            _adierazlea.color = logika.BetetaDago(_helburua) ? Eginda : logika.Aktibo(_helburua) ? Aktibo : Itxaroten;
        }

        private void OnGUI()
        {
            if (!JokalariaBarruan || _kudeatzailea == null || _kudeatzailea.HudAktibo || _kudeatzailea.Logika == null || _kudeatzailea.Logika.BetetaDago(_helburua))
            {
                return;
            }

            GUI.Label(new Rect(Screen.width * 0.5f - 200f, Screen.height * 0.65f, 400f, 24f), $"[E] {_izena}");
        }

#if UNITY_EDITOR
        public bool Konfiguratu(string helburua, string izena, LevelManager kudeatzailea, Light adierazlea)
        {
            if (_helburua == helburua && _izena == izena && _kudeatzailea == kudeatzailea && _adierazlea == adierazlea)
            {
                return false;
            }

            _helburua = helburua;
            _izena = izena;
            _kudeatzailea = kudeatzailea;
            _adierazlea = adierazlea;
            return true;
        }
#endif
    }
}
