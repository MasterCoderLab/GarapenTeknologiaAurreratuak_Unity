using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// Jokoaren benetako kontrolak, kodetik hartuta (fitxategia:lerroa). QA tresnak hauek bakarrik erabiltzen ditu: ez da kontrolik asmatzen
    /// eta ez da aldatzen. Teklatua eta sagua kurtsorea blokeatuta dagoenean bakarrik (EsploratzaileProba.cs:304-316, JokalariArma.cs:318).
    /// </summary>
    public static class QaKontrolak
    {
        // EsploratzaileKontrola (Scriptak/Proba/EsploratzaileProba.cs)
        public const Key Aurrera = Key.W;                 // 387, eutsi
        public const Key Atzera = Key.S;                  // 387
        public const Key Ezkerra = Key.A;                 // 386
        public const Key Eskuina = Key.D;                 // 386
        public const Key Korrika = Key.LeftShift;         // 388 (shiftKey: edozein Shift), eutsi
        public const Key Jauzi = Key.Space;               // 385, sakatu
        public const Key Makurtu = Key.LeftCtrl;          // 384, eutsi
        public const Key KameraModua = Key.V;             // 311, 1. / 3. pertsona
        public const Key KurtsoreaAskatu = Key.Escape;    // 298

        // JokalariArma (Scriptak/Borroka/JokalariArma.cs)
        public const Key Arma1 = Key.Digit1;              // 323
        public const Key Arma2 = Key.Digit2;              // 327
        public const Key Arma3 = Key.Digit3;              // A11: katana
        public const Key ArmaAldatu = Key.Q;              // 331 (edo saguaren gurpila)
        public const Key Birkargatu = Key.R;              // 347

        // MisioTerminala (Scriptak/Misioak/MisioTerminala.cs:57)
        public const Key Erabili = Key.E;

        // JokalariArgia (Scriptak/Efektuak/JokalariArgia.cs:68): kaskoaren argia
        public const Key Argia = Key.F;

        // HudKudeatzailea (Scriptak/Hud/HudKudeatzailea.cs:202-210)
        public const Key Mapa = Key.M;
        public const Key Inbentarioa = Key.Tab;
        public const Key PanelaItxi = Key.Escape;

        // JokoMenua (Scriptak/Hud/JokoMenua.cs:168): pausa / jarraitu, HUD panelik irekita ez badago
        public const Key Pausa = Key.Escape;

        // Sagua: ezkerra = tiro (JokalariArma.cs:340-341), eskuina = apuntatu (338), gurpila = arma aldatu (331),
        //        delta = begiratu (EsploratzaileProba.cs:310), ezkerra kurtsorea askatuta = blokeatu (302).
        // Mandoa: ezker-makila = mugitu (EsploratzaileProba.cs:394), eskuin-makila = begiratu (273), South = jauzi (401),
        //         East = makurtu (402) eta atzera menuan (JokoMenua.cs:170), LeftShoulder edo LeftStick = korrika (400),
        //         RT = tiro eta LT = apuntatu (JokalariArma.cs:338-341), West = birkargatu (347), RightShoulder edo gurutzea → = arma aldatu (332),
        //         North = erabili (MisioTerminala.cs:57), gurutzea ↑ = argia (JokalariArgia.cs:69), gurutzea ↓ = inbentarioa (HudKudeatzailea.cs:191),
        //         Select = mapa (185), Start = pausa (JokoMenua.cs:169).

        /// <summary>Ekintza-izena (adib. "Aurrera", "Korrika") edo Input System-eko tekla-izena (adib. "W", "Enter", "Digit1") → Key.</summary>
        public static Key Tekla(string izena)
        {
            string i = izena.Trim();
            FieldInfo eremua = typeof(QaKontrolak).GetField(i, BindingFlags.Public | BindingFlags.Static);
            if (eremua != null && eremua.FieldType == typeof(Key))
            {
                return (Key)eremua.GetValue(null);
            }

            return Enum.Parse<Key>(i, true);
        }

        public static Key[] Teklak(string zerrenda) =>
            string.IsNullOrWhiteSpace(zerrenda) ? Array.Empty<Key>() : zerrenda.Split(new[] { ',', '+', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(Tekla).ToArray();

        /// <summary>"Ezkerra" (tiro), "Eskuina" (apuntatu), "Erdikoa" → MouseButton.</summary>
        public static MouseButton[] SaguBotoiak(string zerrenda) =>
            string.IsNullOrWhiteSpace(zerrenda) ? Array.Empty<MouseButton>() : zerrenda.Split(new[] { ',', '+', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(b => b.Trim().ToLowerInvariant() switch
                {
                    "ezkerra" or "left" or "tiro" => MouseButton.Left,
                    "eskuina" or "right" or "apuntatu" => MouseButton.Right,
                    "erdikoa" or "middle" => MouseButton.Middle,
                    _ => throw new ArgumentException($"Saguaren botoi ezezaguna: {b}"),
                }).ToArray();

        /// <summary>Mandoaren botoiak (Input System-eko GamepadButton izenak: South, East, West, North, LeftShoulder, Start, DpadUp...).</summary>
        public static GamepadButton[] MandoBotoiak(string zerrenda) =>
            string.IsNullOrWhiteSpace(zerrenda) ? Array.Empty<GamepadButton>() : zerrenda.Split(new[] { ',', '+', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(b => Enum.Parse<GamepadButton>(b.Trim(), true)).ToArray();
    }

    /// <summary>
    /// QA (Editorean bakarrik, Eclipse.Editor; ez da build-ean sartzen): teklatu, sagu eta mando birtualak, eta haien "nahi den" egoera.
    /// QaGidaria-k fotograma bakoitzean bidaltzen du (QueueStateEvent): jokoaren eguneraketak prozesatzen du, ez Editorearenak
    /// (Pipeline-ren runtime simulate_key-ek ez bezala). Editorea fokurik gabe dagoenean ere iristeko, Input System-eko ezarpenen kopia bat
    /// erabiltzen da memorian (HudProba-ren teknika bera): IgnoreFocus eta AllDeviceInputAlwaysGoesToGameView. Ez da diskoan ezer gordetzen.
    /// </summary>
    public static class QaSarrera
    {
        public const string Aurrizkia = "ECLIPSE_QA_";

        private static Keyboard _teklatua;
        private static Mouse _sagua;
        private static Gamepad _mandoa;
        private static InputSettings _jatorrizkoa;
        private static InputSettings _qa;
        private static InputSettings _aldatua;
        private static InputSettings.BackgroundBehavior _jatorrizkoBg;
        private static InputSettings.EditorInputBehaviorInPlayMode _jatorrizkoEd;
        private static readonly HashSet<Key> _teklak = new HashSet<Key>();
        private static MouseState _saguEgoera;

        /// <summary>A11.11: saguaren posizioa (pantailako pixelak); null: pantailaren erdia (jokoan, kurtsorea blokeatuta).</summary>
        private static Vector2? _saguPosizioa;
        private static GamepadState _mandoEgoera;
        private static bool _teklatuAldatua;
        private static bool _saguAldatua;
        private static bool _mandoAldatua;
        private static bool _teklatuaErabilia;
        private static bool _saguaErabilia;
        private static bool _mandoaErabilia;

        public static bool EzarpenakAldatuta => _qa != null || _aldatua != null;

        public static IReadOnlyCollection<Key> SakatutakoTeklak => _teklak;

        /// <summary>
        /// Ezarpenak QA-rako (idenpotentea). Input System-ek bere ezarpenak (asset-ik gabe) Play modu aldaketetan suntsitu eta berriz sortzen
        /// ditu (domeinu-birkarga desgaituta): objektua EZ da inoiz ordezkatzen. Asset-ik gabe (ECLIPSE): uneko objektuaren bi eremuak aldatu
        /// eta jatorrizko balioak gorde. Asset bat bada (diskoan ez idazteko): kopia bat ezarri. Ezarpenak suntsituta badaude (hondarra),
        /// lehenetsi berriak lehenik.
        /// </summary>
        public static void EzarpenakAldatu()
        {
            if (EzarpenakAldatuta)
            {
                return;
            }

            InputSettings unekoa = InputSystem.settings;
            if (unekoa == null)
            {
                unekoa = ScriptableObject.CreateInstance<InputSettings>();
                InputSystem.settings = unekoa;
            }

            _jatorrizkoBg = unekoa.backgroundBehavior;
            _jatorrizkoEd = unekoa.editorInputBehaviorInPlayMode;
            if (EditorUtility.IsPersistent(unekoa))
            {
                _jatorrizkoa = unekoa;
                _qa = UnityEngine.Object.Instantiate(unekoa);
                _qa.name = Aurrizkia + "Ezarpenak";
                _qa.hideFlags = HideFlags.DontSave;
                _qa.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                _qa.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings = _qa;
                return;
            }

            _aldatua = unekoa;
            unekoa.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            unekoa.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        /// <summary>
        /// Jatorrizko balioak itzuli. Lekuan aldatutako objektua bizirik badago, bi eremuak; Input System-ek berria sortu badu, ez dago ezer
        /// itzultzeko. Kopia-moduan: uneko ezarpenak gure kopia badira bakarrik itzultzen da jatorrizkoa (edo lehenetsi berriak, suntsituta
        /// badago), eta ez da inoiz Input System-ek erabiltzen duen objekturik suntsitzen.
        /// </summary>
        public static void EzarpenakBerrezarri()
        {
            if (_aldatua != null)
            {
                _aldatua.backgroundBehavior = _jatorrizkoBg;
                _aldatua.editorInputBehaviorInPlayMode = _jatorrizkoEd;
            }

            _aldatua = null;
            if (!ReferenceEquals(_qa, null))
            {
                if (ReferenceEquals(InputSystem.settings, _qa))
                {
                    InputSettings itzultzekoa = _jatorrizkoa;
                    if (itzultzekoa == null)
                    {
                        itzultzekoa = ScriptableObject.CreateInstance<InputSettings>();
                        itzultzekoa.backgroundBehavior = _jatorrizkoBg;
                        itzultzekoa.editorInputBehaviorInPlayMode = _jatorrizkoEd;
                    }

                    InputSystem.settings = itzultzekoa;
                }

                if (_qa != null)
                {
                    UnityEngine.Object.DestroyImmediate(_qa);
                }
            }

            _qa = null;
            _jatorrizkoa = null;
        }

        private static T Gailua<T>(ref T gailua, string izena) where T : InputDevice
        {
            if (gailua == null || !gailua.added)
            {
                gailua = InputSystem.devices.OfType<T>().FirstOrDefault(d => d.name == Aurrizkia + izena) ?? InputSystem.AddDevice<T>(Aurrizkia + izena);
            }

            return gailua;
        }

        public static void Tekla(Key tekla, bool sakatuta)
        {
            _teklatuaErabilia = true;
            if (sakatuta ? _teklak.Add(tekla) : _teklak.Remove(tekla))
            {
                _teklatuAldatua = true;
            }
        }

        public static void SaguBotoia(MouseButton botoia, bool sakatuta)
        {
            _saguaErabilia = true;
            MouseState berria = _saguEgoera.WithButton(botoia, sakatuta);
            if (berria.buttons != _saguEgoera.buttons)
            {
                _saguEgoera.buttons = berria.buttons;
                _saguAldatua = true;
            }
        }

        /// <summary>Fotograma honetako saguaren desplazamendua (pixelak; jokoak Sentikortasuna × delta graduak biratzen ditu).</summary>
        /// <summary>A11.11: saguaren posizioa ezarri (interfazean klik egiteko); null: erdira itzuli.</summary>
        public static void SaguPosizioa(Vector2? pos)
        {
            _saguPosizioa = pos;
            _saguaErabilia = true;
            _saguAldatua = true;
        }

        public static void SaguDelta(Vector2 delta)
        {
            _saguaErabilia = true;
            _saguEgoera.delta += delta;
            _saguAldatua = true;
        }

        public static void Gurpila(float y)
        {
            _saguaErabilia = true;
            _saguEgoera.scroll += new Vector2(0f, y);
            _saguAldatua = true;
        }

        public static void MandoBotoia(GamepadButton botoia, bool sakatuta)
        {
            _mandoaErabilia = true;
            _mandoEgoera = _mandoEgoera.WithButton(botoia, sakatuta);
            _mandoAldatua = true;
        }

        public static void Makilak(Vector2? ezkerra, Vector2? eskuina)
        {
            _mandoaErabilia = true;
            _mandoEgoera.leftStick = ezkerra ?? _mandoEgoera.leftStick;
            _mandoEgoera.rightStick = eskuina ?? _mandoEgoera.rightStick;
            _mandoAldatua = true;
        }

        public static void Gatiluak(float? ezkerra, float? eskuina)
        {
            _mandoaErabilia = true;
            _mandoEgoera.leftTrigger = ezkerra ?? _mandoEgoera.leftTrigger;
            _mandoEgoera.rightTrigger = eskuina ?? _mandoEgoera.rightTrigger;
            _mandoAldatua = true;
        }

        /// <summary>
        /// QaGidaria-k fotograma bakoitzean deitzen du: aldaketak bidali eta erabiltzen ari diren gailu birtualak "current" mantendu
        /// (benetako sagua edo teklatua ukitzen bada, haiek bihurtzen dira current; hurrengo fotograman berriro gureak).
        /// </summary>
        internal static void Bidali()
        {
            if (_teklatuaErabilia)
            {
                Keyboard t = Gailua(ref _teklatua, "Teklatua");
                t.MakeCurrent();
                if (_teklatuAldatua)
                {
                    InputSystem.QueueStateEvent(t, new KeyboardState(_teklak.ToArray()));
                    _teklatuAldatua = false;
                }
            }

            if (_saguaErabilia)
            {
                Mouse s = Gailua(ref _sagua, "Sagua");
                s.MakeCurrent();
                if (_saguAldatua)
                {
                    _saguEgoera.position = _saguPosizioa ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                    InputSystem.QueueStateEvent(s, _saguEgoera);
                    // Delta eta gurpila fotograma bakarrekoak: hurrengo fotograman zero bidali.
                    _saguAldatua = _saguEgoera.delta != Vector2.zero || _saguEgoera.scroll != Vector2.zero;
                    _saguEgoera.delta = Vector2.zero;
                    _saguEgoera.scroll = Vector2.zero;
                }
            }

            if (_mandoaErabilia)
            {
                Gamepad m = Gailua(ref _mandoa, "Mandoa");
                m.MakeCurrent();
                if (_mandoAldatua)
                {
                    InputSystem.QueueStateEvent(m, _mandoEgoera);
                    _mandoAldatua = false;
                }
            }
        }

        /// <summary>Tekla, botoi, makila eta gatilu guztiak askatu (egoera neutroa berehala bidalita).</summary>
        public static void GuztiaAskatu()
        {
            _teklak.Clear();
            _saguEgoera = default;
            _mandoEgoera = default;
            _teklatuAldatua = _saguAldatua = _mandoAldatua = false;
            if (_teklatua != null && _teklatua.added)
            {
                InputSystem.QueueStateEvent(_teklatua, new KeyboardState());
            }

            if (_sagua != null && _sagua.added)
            {
                InputSystem.QueueStateEvent(_sagua, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
            }

            if (_mandoa != null && _mandoa.added)
            {
                InputSystem.QueueStateEvent(_mandoa, new GamepadState());
            }
        }

        /// <summary>
        /// Dena askatu, gailu birtual guztiak kendu (izenaren aurrizkiaz: aurreko saio eten baten hondarrak ere) eta ezarpenak berrezarri.
        /// Kendutako gailuen kopurua itzultzen du. Idenpotentea.
        /// </summary>
        public static int GuztiaKendu()
        {
            GuztiaAskatu();
            List<InputDevice> kentzekoak = InputSystem.devices.Where(d => d.name.StartsWith(Aurrizkia, StringComparison.Ordinal)).ToList();
            foreach (InputDevice g in kentzekoak)
            {
                InputSystem.RemoveDevice(g);
            }

            _teklatua = null;
            _sagua = null;
            _mandoa = null;
            _teklatuaErabilia = _saguaErabilia = _mandoaErabilia = false;
            EzarpenakBerrezarri();
            return kentzekoak.Count;
        }

        public static string[] Gailuak() => InputSystem.devices.Select(d => d.name).ToArray();
    }
}
