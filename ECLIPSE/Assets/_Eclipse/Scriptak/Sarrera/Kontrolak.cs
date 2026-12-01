using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Eclipse.Sarrera
{
    /// <summary>
    /// A13.1: jokoaren sarrera Unity Input System-eko ekintzen bidez (InputActionAsset bat, <see cref="KontrolTaula"/>-tik eraikia):
    /// teklatua eta sagua (lehengo portaera berdina) eta DualSense mandoa (edo beste edozein Gamepad). Zerbitzu hauek ematen ditu:
    /// - ekintzen irakurketa (<see cref="Sakatu"/>, <see cref="Eutsi"/>, <see cref="Askatu"/>), jokoko ekintzetan teklatua eta sagua
    ///   kurtsorea blokeatuta dagoenean bakarrik (lehen bezala) eta panel bat ixtean fotograma bateko etenarekin;
    /// - makilak zona hil eta sentikortasun bereiziekin (aukeretan doigarriak);
    /// - azken gailua (HUD-eko laguntzak eta kurtsorea), <see cref="GailuaAldatu"/> gertaerarekin;
    /// - bibrazioa (USB bidezko DualSense-an eta bibrazioa onartzen duten mandoetan), aukeretako intentsitatearekin.
    /// </summary>
    public static class Kontrolak
    {
        private const string Marka = "ECL_KONTROLAK";

        private static InputActionAsset _asset;
        private static InputAction[] _ekintzak;
        private static Exekutatzailea _exekutatzailea;
        private static int _etenAmaiera = -1;
        private static bool _korrikaTxandaka;
        private static float _bBaxua, _bAltua, _bAmaiera;
        private static Gamepad _bibratzen;

        /// <summary>Azken erabilitako gailu-mota. Hasieran: mandoa konektatuta badago, mandoa; bestela teklatua.</summary>
        public static GailuMota AzkenGailua { get; private set; } = GailuMota.Teklatua;

        /// <summary>Azken erabilitako mandoa (edo null).</summary>
        public static Gamepad AzkenMandoa { get; private set; }

        /// <summary>Gailu-mota aldatzean (HUD-eko laguntzak berriz marrazteko).</summary>
        public static event Action<GailuMota> GailuaAldatu;

        public static bool MandoModuan => AzkenGailua == GailuMota.Mandoa;

        /// <summary>Ekintza-asset-a (KONTROLAK pantailak benetako loturak hemendik irakurtzen ditu).</summary>
        public static InputActionAsset Asset
        {
            get
            {
                Hasieratu();
                return _asset;
            }
        }

        public static InputAction A(Ekintza e)
        {
            Hasieratu();
            return _ekintzak[(int)e];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Berrezarri()
        {
            // Domeinu-birkargarik gabe (Enter Play Mode Options) estatikoak bizirik daude: saio bakoitza hutsetik.
            Itzali();
            AzkenGailua = GailuMota.Teklatua;
            AzkenMandoa = null;
            GailuaAldatu = null;
            _etenAmaiera = -1;
            _korrikaTxandaka = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Abiarazi()
        {
            Hasieratu();
            if (_exekutatzailea == null)
            {
                var o = new GameObject("ECLIPSE_Kontrolak") { hideFlags = HideFlags.HideInHierarchy };
                UnityEngine.Object.DontDestroyOnLoad(o);
                _exekutatzailea = o.AddComponent<Exekutatzailea>();
            }

            if (Gamepad.all.Count > 0 && Keyboard.current == null)
            {
                AzkenGailua = GailuMota.Mandoa;
            }

            DualSenseLinuxZubia.Hasieratu();
            Debug.Log($"{Marka}_OK {_ekintzak.Length} ekintza, mandoak: {Gamepad.all.Count}, azken gailua: {AzkenGailua}");
        }

        private static void Hasieratu()
        {
            if (_asset != null)
            {
                return;
            }

            _asset = Sortu();
            _ekintzak = new InputAction[Enum.GetValues(typeof(Ekintza)).Length];
            InputActionMap mapa = _asset.FindActionMap("Jokoa", true);
            foreach (Ekintza e in Enum.GetValues(typeof(Ekintza)))
            {
                _ekintzak[(int)e] = mapa.FindAction(e.ToString(), true);
            }

            if (Application.isPlaying)
            {
                _asset.Enable();
                InputSystem.onAfterUpdate -= OndorenEguneratu;
                InputSystem.onAfterUpdate += OndorenEguneratu;
                SceneManager.sceneLoaded -= EszenaKargatuta;
                SceneManager.sceneLoaded += EszenaKargatuta;
            }
        }

        /// <summary>Asset-a taulatik eraiki (kodean: iturri bakarra). Kontrol-eskemak dokumentaziorako eta KONTROLAK pantailarako.</summary>
        internal static InputActionAsset Sortu()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "ECLIPSE_Kontrolak";
            asset.hideFlags = HideFlags.DontSave;
            InputActionMap mapa = asset.AddActionMap("Jokoa");
            foreach (EkintzaDef def in KontrolTaula.Definizioak)
            {
                InputActionType mota = def.Mota == EkintzaMota.Botoia ? InputActionType.Button
                    : def.Mota == EkintzaMota.Delta ? InputActionType.PassThrough : InputActionType.Value;
                InputAction a = mapa.AddAction(def.Ekintza.ToString(), mota, expectedControlLayout: def.Mota == EkintzaMota.Botoia ? "Button" : "Vector2");
                foreach (string b in def.Teklatua)
                {
                    if (b.StartsWith("2DVector:", StringComparison.Ordinal))
                    {
                        string[] z = b.Substring(9).Split(',');
                        a.AddCompositeBinding("2DVector")
                            .With("Up", z[0], "Teklatua")
                            .With("Down", z[1], "Teklatua")
                            .With("Left", z[2], "Teklatua")
                            .With("Right", z[3], "Teklatua");
                    }
                    else
                    {
                        a.AddBinding(b, groups: "Teklatua");
                    }
                }

                foreach (string b in def.Mandoa)
                {
                    a.AddBinding(b, groups: "Mandoa");
                }
            }

            asset.AddControlScheme("Teklatua").WithBindingGroup("Teklatua").WithRequiredDevice<Keyboard>().WithOptionalDevice<Mouse>();
            asset.AddControlScheme("Mandoa").WithBindingGroup("Mandoa").WithRequiredDevice<Gamepad>();
            return asset;
        }

        private static void Itzali()
        {
            InputSystem.onAfterUpdate -= OndorenEguneratu;
            SceneManager.sceneLoaded -= EszenaKargatuta;
            BibrazioaGelditu();
            if (_asset != null)
            {
                _asset.Disable();
                UnityEngine.Object.Destroy(_asset);
            }

            _asset = null;
            _ekintzak = null;
            DualSenseLinuxZubia.Itzali();
        }

        // ---------- Irakurketa ----------

        /// <summary>Panel bat ixtean: fotograma honetan eta hurrengoan jokoko ekintzek ez dute sarrerarik hartzen (○ itxi → makurtu ez dadin).</summary>
        public static void JokoaEten(int fotogramak = 1)
        {
            _etenAmaiera = Mathf.Max(_etenAmaiera, Time.frameCount + Mathf.Max(0, fotogramak));
        }

        public static bool JokoaEtenda => Time.frameCount <= _etenAmaiera;

        /// <summary>Ekintza fotograma honetan sakatu da (jokoko ekintzetan: mandoa beti; teklatua eta sagua, kurtsorea blokeatuta).</summary>
        public static bool Sakatu(Ekintza e)
        {
            InputAction a = A(e);
            return a.WasPressedThisFrame() && Onartua(e, a);
        }

        public static bool Eutsi(Ekintza e)
        {
            InputAction a = A(e);
            return a.IsPressed() && Onartua(e, a);
        }

        public static bool Askatu(Ekintza e)
        {
            InputAction a = A(e);
            return a.WasReleasedThisFrame() && Onartua(e, a, false);
        }

        /// <summary>Iragazkirik gabe: edozein gailutatik sakatu den (panel eta menuetan).</summary>
        public static bool SakatuEdonon(Ekintza e) => A(e).WasPressedThisFrame();

        /// <summary>Ekintza mandoko kontrol batekin sakatu den fotograma honetan (adib. Options pausarako; Esc beste bide batetik doa).</summary>
        public static bool SakatuMandoarekin(Ekintza e)
        {
            foreach (InputControl c in A(e).controls)
            {
                if (c.device is Gamepad && c is ButtonControl b && b.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Interfaze bat irekita (pausa, HUD-eko mapa edo inbentarioa, elkarrizketa edo artxiboa): jokoko ekintzak ez dira irakurtzen
        /// (adib. gurutzea ↓ panelean ez da kasko-argia). Panelen ekintzak eta Mapa/Inbentarioa/Artxiboa bai.
        /// </summary>
        public static bool InterfazeaIrekita => Hud.JokoMenua.PausanDago || Narratiba.NarratibaKudeatzailea.Irekita || Hud.HudKudeatzailea.PanelaIrekitaDago;

        private static bool Onartua(Ekintza e, InputAction a, bool etena = true)
        {
            if (e < Ekintza.Pausa && etena && JokoaEtenda)
            {
                return false;
            }

            if (e < Ekintza.Mapa && InterfazeaIrekita)
            {
                return false;
            }

            if (!KontrolTaula.Def(e).Jokoa)
            {
                return true;
            }

            InputDevice d = a.activeControl?.device;
            return !(d is Keyboard || d is Pointer) || Cursor.lockState == CursorLockMode.Locked;
        }

        /// <summary>WASD (kurtsorea blokeatuta dagoenean bakarrik, lehen bezala).</summary>
        public static Vector2 MugimenduaTeklatua()
        {
            if (JokoaEtenda || Cursor.lockState != CursorLockMode.Locked)
            {
                return Vector2.zero;
            }

            return Vector2.ClampMagnitude(A(Ekintza.MugituTeklatua).ReadValue<Vector2>(), 1f);
        }

        /// <summary>Ezkerreko makila, aukeretako zona hilarekin.</summary>
        public static Vector2 MugimenduaMandoa() => Makila(Ekintza.MugituMandoa, Jokoa.JokoAukerak.EzkerZonaHila);

        /// <summary>Eskuineko makila, aukeretako zona hilarekin (sentikortasuna deitzaileak aplikatzen du: <see cref="KontrolLogika.MandoBegirada"/>).</summary>
        public static Vector2 BegiradaMandoa() => Makila(Ekintza.BegiratuMandoa, Jokoa.JokoAukerak.EskuinZonaHila);

        /// <summary>Saguaren mugimendua fotograma honetan (pixelak).</summary>
        public static Vector2 BegiradaSagua()
        {
            if (JokoaEtenda)
            {
                return Vector2.zero;
            }

            Vector2 batura = Vector2.zero;
            foreach (InputControl c in A(Ekintza.BegiratuSagua).controls)
            {
                if (c is Vector2Control v)
                {
                    batura += v.ReadValue();
                }
            }

            return batura;
        }

        /// <summary>Saguaren gurpila (arma-aldaketa): fotograma honetan biratu den.</summary>
        public static bool ArmaGurpila()
        {
            Mouse s = Mouse.current;
            return !JokoaEtenda && s != null && Cursor.lockState == CursorLockMode.Locked && Mathf.Abs(s.scroll.ReadValue().y) > 0.1f;
        }

        /// <summary>
        /// Makila baten balioa: lotutako makila guztietatik handiena, prozesatu gabe (Input System-en zona hil orokorra saihestuta) eta gero
        /// aukeretako zona hil erradiala aplikatuta (makila bakoitzak berea).
        /// </summary>
        private static Vector2 Makila(Ekintza e, float zonaHila)
        {
            if (JokoaEtenda)
            {
                return Vector2.zero;
            }

            Vector2 onena = Vector2.zero;
            foreach (InputControl c in A(e).controls)
            {
                if (c is StickControl s)
                {
                    Vector2 v = s.ReadUnprocessedValue();
                    if (v.sqrMagnitude > onena.sqrMagnitude)
                    {
                        onena = v;
                    }
                }
            }

            return KontrolLogika.ZonaHila(onena, zonaHila);
        }

        /// <summary>
        /// Korrika mandoarekin: L1 eutsita, edo L3 sakatuta (txandakatu; makila askatzean bukatzen da). Teklatuan Shift eutsita (lehen bezala).
        /// </summary>
        public static bool KorrikaMandoa(Vector2 makila)
        {
            if (Sakatu(Ekintza.KorrikaTxandakatu))
            {
                _korrikaTxandaka = !_korrikaTxandaka;
            }

            if (makila.sqrMagnitude < 0.04f)
            {
                _korrikaTxandaka = false;
            }

            return _korrikaTxandaka || EutsiMandoarekin(Ekintza.Korrika);
        }

        /// <summary>Ekintza mandoko kontrol batekin eutsita dagoen (teklatukoa kontuan hartu gabe).</summary>
        public static bool EutsiMandoarekin(Ekintza e)
        {
            if (JokoaEtenda)
            {
                return false;
            }

            foreach (InputControl c in A(e).controls)
            {
                if (c.device is Gamepad && c is ButtonControl b && b.isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        // ---------- Gailuak ----------

        private static void OndorenEguneratu()
        {
            if (InputState.currentUpdateType == InputUpdateType.Editor)
            {
                return;
            }

            Gamepad aktiboa = null;
            foreach (Gamepad g in Gamepad.all)
            {
                if (g.added && MandoJarduera(g))
                {
                    aktiboa = g;
                    break;
                }
            }

            bool teklatua = TeklatuJarduera();
            if (aktiboa != null)
            {
                AzkenMandoa = aktiboa;
            }

            GailuMota berria = KontrolLogika.Erabaki(AzkenGailua, aktiboa != null, teklatua);
            if (berria != AzkenGailua)
            {
                AzkenGailua = berria;
                Debug.Log($"{Marka}_GAILUA {berria} ({(berria == GailuMota.Mandoa && AzkenMandoa != null ? AzkenMandoa.displayName : "teklatua/sagua")})");
                GailuaAldatu?.Invoke(berria);
            }
        }

        private static bool MandoJarduera(Gamepad g)
        {
            if (g.leftStick.ReadUnprocessedValue().magnitude > KontrolLogika.MakilaAldaketa
                || g.rightStick.ReadUnprocessedValue().magnitude > KontrolLogika.MakilaAldaketa
                || g.leftTrigger.ReadValue() > 0.4f || g.rightTrigger.ReadValue() > 0.4f)
            {
                return true;
            }

            foreach (InputControl c in g.allControls)
            {
                if (c is ButtonControl b && !(c.parent is StickControl) && b.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TeklatuJarduera()
        {
            Keyboard t = Keyboard.current;
            if (t != null && t.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            Mouse s = Mouse.current;
            return s != null && (s.leftButton.wasPressedThisFrame || s.rightButton.wasPressedThisFrame
                                 || s.delta.ReadValue().sqrMagnitude > KontrolLogika.SaguAldaketa * KontrolLogika.SaguAldaketa);
        }

        private static void EszenaKargatuta(Scene eszena, LoadSceneMode modua)
        {
            BibrazioaGelditu();
            _korrikaTxandaka = false;
        }

        /// <summary>KONTROLAK pantailarako: konektatutako mandoa eta haren aukerak (euskaraz).</summary>
        public static string MandoEgoera()
        {
            Gamepad g = AzkenMandoa != null && AzkenMandoa.added ? AzkenMandoa : Gamepad.current;
            if (g == null)
            {
                return "Ez dago mandorik konektatuta. DualSense: USB kablea edo Bluetooth.";
            }

            string izena = DualSenseHid(g) ? "DualSense (HID)"
                : DualSenseLinuxZubia.ZubiBirtuala(g) ? "DualSense (Linux, joystick bidez)"
                : g is DualShockGamepad ? "PlayStation mandoa"
                : g.displayName;
            string bibrazioa = DualSenseHid(g) ? "bibrazioa: USB bidez" : DualSenseLinuxZubia.ZubiBirtuala(g) ? "bibraziorik gabe" : "bibrazioa: mandoaren arabera";
            string taktila = PanelTaktilaEskuragarri ? "panel taktila: bai" : "panel taktila: ez (erabili R1 mapan)";
            return $"Mandoa: {izena}  ·  {bibrazioa}  ·  {taktila}";
        }

        /// <summary>DualSense HID bidez (Windows, macOS, edo Linux hidraw baimenarekin): panel taktila eta USB bidezko bibrazioa.</summary>
        public static bool DualSenseHid(Gamepad g) => g != null && g is DualShockGamepad && g.GetType().Name.Contains("DualSense");

        /// <summary>Panel taktila erabil daiteke (DualSense/DualShock HID bidez; Linux-eko joystick-zubian ez).</summary>
        public static bool PanelTaktilaEskuragarri
        {
            get
            {
                Gamepad g = AzkenMandoa != null && AzkenMandoa.added ? AzkenMandoa : Gamepad.current;
                return g is DualShockGamepad && !DualSenseLinuxZubia.ZubiBirtuala(g) && g.layout != "DualShockGamepad";
            }
        }

        // ---------- Bibrazioa ----------

        /// <summary>
        /// Bibrazioa: motor baxua (astuna) eta altua (zorrotza) 0–1, iraupena segundotan (denbora errealean). Aukeretako intentsitatearekin
        /// biderkatzen da; 0 bada, ezer ez. Mandoak onartzen ez badu, Input System-ek komandoari ez ikusiarena egiten dio.
        /// </summary>
        public static void Bibratu(float baxua, float altua, float iraupena)
        {
            if (!Application.isPlaying || AzkenGailua != GailuMota.Mandoa)
            {
                return;
            }

            float orain = Time.unscaledTime;
            (_bBaxua, _bAltua, _bAmaiera) = KontrolLogika.BibrazioaKonbinatu(_bBaxua, _bAltua, _bAmaiera, orain, baxua, altua, iraupena, Jokoa.JokoAukerak.Bibrazioa);
            Gamepad g = AzkenMandoa != null && AzkenMandoa.added ? AzkenMandoa : Gamepad.current;
            if (g == null || orain >= _bAmaiera)
            {
                return;
            }

            if (_bibratzen != null && _bibratzen != g && _bibratzen.added)
            {
                _bibratzen.SetMotorSpeeds(0f, 0f);
            }

            _bibratzen = g;
            g.SetMotorSpeeds(_bBaxua, _bAltua);
        }

        private static float _probaAmaiera;

        /// <summary>A13.1: AUKERAK-en bibrazioa aldatzean, proba laburra (menuan ere: pausak ez du eteten).</summary>
        public static void BibrazioProba()
        {
            Gamepad g = AzkenMandoa != null && AzkenMandoa.added ? AzkenMandoa : Gamepad.current;
            float k = Jokoa.JokoAukerak.Bibrazioa;
            if (g == null || k <= 0f)
            {
                return;
            }

            _bibratzen = g;
            _bBaxua = 0.6f * k;
            _bAltua = 0.6f * k;
            _bAmaiera = Time.unscaledTime + 0.25f;
            _probaAmaiera = _bAmaiera;
            g.SetMotorSpeeds(_bBaxua, _bAltua);
        }

        public static void BibrazioaGelditu()
        {
            _bBaxua = _bAltua = _bAmaiera = 0f;
            if (_bibratzen != null && _bibratzen.added)
            {
                _bibratzen.SetMotorSpeeds(0f, 0f);
            }

            _bibratzen = null;
        }

        private static void BibrazioaEguneratu()
        {
            if (_bibratzen == null)
            {
                return;
            }

            bool proba = Time.unscaledTime < _probaAmaiera;
            if (!_bibratzen.added || Time.unscaledTime >= _bAmaiera || (Hud.JokoMenua.PausanDago && !proba) || Jokoa.JokoAukerak.Bibrazioa <= 0f)
            {
                BibrazioaGelditu();
            }
        }

        /// <summary>Eszena guztietan bizi den laguntzailea: bibrazioaren denbora eta fokua galtzean gelditu.</summary>
        private sealed class Exekutatzailea : MonoBehaviour
        {
            private void Update() => BibrazioaEguneratu();

            private void OnApplicationFocus(bool fokua)
            {
                if (!fokua)
                {
                    BibrazioaGelditu();
                }
            }

            private void OnApplicationPause(bool pausa)
            {
                if (pausa)
                {
                    BibrazioaGelditu();
                }
            }

            private void OnDestroy()
            {
                if (_exekutatzailea == this)
                {
                    _exekutatzailea = null;
                    Itzali();
                }
            }
        }

        /// <summary>Probetarako: lotura guztien bideak ekintza baten.</summary>
        public static List<string> Loturak(Ekintza e)
        {
            var l = new List<string>();
            foreach (InputBinding b in A(e).bindings)
            {
                if (!b.isComposite)
                {
                    l.Add(b.effectivePath);
                }
            }

            return l;
        }
    }
}
