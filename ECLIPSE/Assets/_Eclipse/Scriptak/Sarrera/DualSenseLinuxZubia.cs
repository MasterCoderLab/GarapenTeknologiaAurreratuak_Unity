using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace Eclipse.Sarrera
{
    /// <summary>
    /// A13.1: DualSense Linux-en, hidraw baimenik gabe. Unity 6000.4+-ek DualSense USB HID bidez ezagutzen du (DualSenseGamepadHID), baina
    /// Fedora-n /dev/hidraw* root-arena da (udev araurik gabe). Orduan Unity-k mandoa "Linux" interfazeko joystick orokor gisa ematen du
    /// (SDL eraikitzailea: Stick, RotateX/RotateY, Z/RotateZ, Hat, A/B/X/Y...), eta Gamepad-eko loturek ez dute erantzuten.
    /// Zubi honek joystick horren egoera irakurtzen du Input System-en eguneratze bakoitzaren ondoren eta PlayStation mando birtual bati
    /// (DualShockGamepad, GamepadState) idazten dio: ekintzek, menuek eta HUD-ak DualSense arrunt bat ikusten dute.
    /// Linux-eko gamepad APIa (hid-playstation): ✕ = BTN_SOUTH (A), ○ = BTN_EAST (B), △ = BTN_NORTH (X), □ = BTN_WEST (Y), L1/R1 = TL/TR,
    /// L2/R2 = Z/RotateZ ardatzak (−1 askatuta), Create = Select, Options = Start, L3/R3 = ThumbLeft/ThumbRight, gurutzea = Hat.
    /// Mandoa jada Gamepad bada (HID edo "standard gamepad"), zubiak ez du ezer egiten.
    /// </summary>
    public static class DualSenseLinuxZubia
    {
        public const string IzenBirtuala = "ECLIPSE_DualSense_Linux";
        private const string Marka = "ECL_DUALSENSE_LINUX";

        private static readonly Dictionary<int, DualShockGamepad> Zubiak = new Dictionary<int, DualShockGamepad>();
        private static readonly Dictionary<int, bool> GatiluakPrest = new Dictionary<int, bool>();
        private static bool _aktibo;

        public static int ZubiKopurua => Zubiak.Count;

        public static void Hasieratu()
        {
            if (_aktibo)
            {
                return;
            }

            _aktibo = true;
            InputSystem.onDeviceChange += GailuaAldatuta;
            InputSystem.onAfterUpdate += Eguneratu;
            foreach (InputDevice d in InputSystem.devices)
            {
                GailuaAldatuta(d, InputDeviceChange.Added);
            }
        }

        public static void Itzali()
        {
            if (!_aktibo)
            {
                return;
            }

            _aktibo = false;
            InputSystem.onDeviceChange -= GailuaAldatuta;
            InputSystem.onAfterUpdate -= Eguneratu;
            foreach (DualShockGamepad b in Zubiak.Values)
            {
                if (b != null && b.added)
                {
                    InputSystem.RemoveDevice(b);
                }
            }

            Zubiak.Clear();
            GatiluakPrest.Clear();
        }

        /// <summary>Linux-eko DualSense joystick bat den (Gamepad ez dena): interfazea "Linux" eta izenean DualSense.</summary>
        public static bool JoystickDualSense(InputDevice d)
        {
            // Joystick edo SDL eraikitzailearen gailu orokorra (deviceClass-aren arabera); Gamepad bada, Unity-k berak mapatzen du.
            if (d == null || d is Gamepad || ZubiBirtuala(d))
            {
                return false;
            }

            InputDeviceDescription desk = d.description;
            string izena = $"{desk.manufacturer} {desk.product} {d.displayName}";
            return desk.interfaceName == "Linux" && izena.IndexOf("DualSense", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool ZubiBirtuala(InputDevice d) => d != null && d.name.StartsWith(IzenBirtuala, System.StringComparison.Ordinal);

        private static void GailuaAldatuta(InputDevice d, InputDeviceChange aldaketa)
        {
            if (!JoystickDualSense(d))
            {
                return;
            }

            if (aldaketa == InputDeviceChange.Added || aldaketa == InputDeviceChange.Reconnected)
            {
                if (!Zubiak.ContainsKey(d.deviceId))
                {
                    var birtuala = InputSystem.AddDevice<DualShockGamepad>($"{IzenBirtuala}_{d.deviceId}");
                    Zubiak[d.deviceId] = birtuala;
                    GatiluakPrest[d.deviceId] = false;
                    Debug.Log($"{Marka}_OK {d.displayName} ({d.layout}) → {birtuala.name}. Funtzio aurreratuetarako (bibrazioa, panel taktila) ikusi docs/qa/A13_berrikuspena.md (udev araua).");
                }
            }
            else if (aldaketa == InputDeviceChange.Removed || aldaketa == InputDeviceChange.Disconnected)
            {
                if (Zubiak.TryGetValue(d.deviceId, out DualShockGamepad b))
                {
                    if (b != null && b.added)
                    {
                        InputSystem.RemoveDevice(b);
                    }

                    Zubiak.Remove(d.deviceId);
                    GatiluakPrest.Remove(d.deviceId);
                    Debug.Log($"{Marka}_KENDUTA {d.displayName}");
                }
            }
        }

        private static void Eguneratu()
        {
            if (Zubiak.Count == 0 || InputState.currentUpdateType == InputUpdateType.Editor)
            {
                return;
            }

            foreach (KeyValuePair<int, DualShockGamepad> kv in Zubiak)
            {
                InputDevice iturria = InputSystem.GetDeviceById(kv.Key);
                if (iturria == null || kv.Value == null || !kv.Value.added)
                {
                    continue;
                }

                bool prest = GatiluakPrest.TryGetValue(kv.Key, out bool p) && p;
                GamepadState egoera = Itzuli(iturria, ref prest);
                GatiluakPrest[kv.Key] = prest;
                InputState.Change(kv.Value, egoera);
            }
        }

        /// <summary>
        /// Joystick-aren kontrolak (izenez) → GamepadState. Gatiluak: SDL-k −1..1 ematen du (−1 askatuta); lehen egoera osoa 0 da (erdi
        /// sakatuta irudituko luke), beraz gatilu bakoitzak atseden-balioa (&lt; −0,9) behin eman arte 0 balio du.
        /// </summary>
        public static GamepadState Itzuli(InputDevice j, ref bool gatiluakPrest)
        {
            var e = new GamepadState();
            Vector2 ezkerra = Bektorea(j, "stick");
            Vector2 eskuina = new Vector2(Ardatza(j, "rotatex"), -Ardatza(j, "rotatey"));
            // SDL eraikitzaileak "rotatey" ez du alderantzikatzen (Y bakarrik): makila gora = balio negatiboa.
            e.leftStick = ezkerra;
            e.rightStick = eskuina;
            float z = Ardatza(j, "z");
            float rz = Ardatza(j, "rotatez");
            if (!gatiluakPrest && (z < -0.9f || rz < -0.9f))
            {
                gatiluakPrest = true;
            }

            e.leftTrigger = gatiluakPrest ? Mathf.Clamp01((z + 1f) * 0.5f) : 0f;
            e.rightTrigger = gatiluakPrest ? Mathf.Clamp01((rz + 1f) * 0.5f) : 0f;
            Botoia(ref e, j, "a", GamepadButton.South);
            Botoia(ref e, j, "b", GamepadButton.East);
            Botoia(ref e, j, "x", GamepadButton.North);
            Botoia(ref e, j, "y", GamepadButton.West);
            Botoia(ref e, j, "triggerleft", GamepadButton.LeftShoulder);
            Botoia(ref e, j, "triggerright", GamepadButton.RightShoulder);
            Botoia(ref e, j, "select", GamepadButton.Select);
            Botoia(ref e, j, "start", GamepadButton.Start);
            Botoia(ref e, j, "thumbleft", GamepadButton.LeftStick);
            Botoia(ref e, j, "thumbright", GamepadButton.RightStick);
            if (j.TryGetChildControl("hat") is DpadControl hat)
            {
                // SDL-ren hat-a int gisa dator (−1 / 0 / 1). Input System-ek INT formatua float-era bihurtzean −1 eta 1 galtzen ditu
                // (int.MaxValue-rekin normalizatzen du: 0,4999999998 → 0,5f), eta Dpad-eko botoiek ez lukete ezer emango. Horregatik
                // egoera gordina irakurtzen da (CopyState) eta zeinua bakarrik erabiltzen da.
                if (HatGordina(j, hat, out int hx, out int hy))
                {
                    Ezarri(ref e, GamepadButton.DpadUp, hy < 0);
                    Ezarri(ref e, GamepadButton.DpadDown, hy > 0);
                    Ezarri(ref e, GamepadButton.DpadLeft, hx < 0);
                    Ezarri(ref e, GamepadButton.DpadRight, hx > 0);
                }
                else
                {
                    Ezarri(ref e, GamepadButton.DpadUp, hat.up.isPressed);
                    Ezarri(ref e, GamepadButton.DpadDown, hat.down.isPressed);
                    Ezarri(ref e, GamepadButton.DpadLeft, hat.left.isPressed);
                    Ezarri(ref e, GamepadButton.DpadRight, hat.right.isPressed);
                }
            }

            // L2/R2 botoi digitalak (TriggerLeft2/TriggerRight2) ere badaude: ardatzik ez badago, haiek erabili.
            if (j.TryGetChildControl("z") == null && j.TryGetChildControl("triggerleft2") is ButtonControl l2)
            {
                e.leftTrigger = l2.isPressed ? 1f : 0f;
            }

            if (j.TryGetChildControl("rotatez") == null && j.TryGetChildControl("triggerright2") is ButtonControl r2)
            {
                e.rightTrigger = r2.isPressed ? 1f : 0f;
            }

            return e;
        }

        /// <summary>LJOY egoera gordina (SDL joystick-ak): 32 int, hat-aren balioak zuzenean irakurtzeko (unsafe koderik gabe).</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct LjoyEgoera : IInputStateTypeInfo
        {
#pragma warning disable 0649
            public int I00, I01, I02, I03, I04, I05, I06, I07, I08, I09, I10, I11, I12, I13, I14, I15;
            public int I16, I17, I18, I19, I20, I21, I22, I23, I24, I25, I26, I27, I28, I29, I30, I31;
#pragma warning restore 0649

            public FourCC format => new FourCC('L', 'J', 'O', 'Y');
        }

        /// <summary>Hat-aren X eta Y balio gordinak (int), gailuaren egoeratik. False: formatua ez da LJOY edo desplazamendua ez da egokia.</summary>
        public static bool HatGordina(InputDevice j, DpadControl hat, out int x, out int y)
        {
            x = y = 0;
            if (j.stateBlock.format != new FourCC('L', 'J', 'O', 'Y'))
            {
                return false;
            }

            uint oinarria = j.stateBlock.byteOffset;
            uint ox = hat.left.stateBlock.byteOffset - oinarria;
            uint oy = hat.up.stateBlock.byteOffset - oinarria;
            if (ox % 4 != 0 || oy % 4 != 0 || ox / 4 >= 32 || oy / 4 >= 32)
            {
                return false;
            }

            j.CopyState(out LjoyEgoera egoera);
            Span<int> balioak = MemoryMarshal.Cast<LjoyEgoera, int>(MemoryMarshal.CreateSpan(ref egoera, 1));
            x = balioak[(int)(ox / 4)];
            y = balioak[(int)(oy / 4)];
            return true;
        }

        private static Vector2 Bektorea(InputDevice j, string izena) => j.TryGetChildControl(izena) is Vector2Control v ? v.ReadValue() : Vector2.zero;

        private static float Ardatza(InputDevice j, string izena) => j.TryGetChildControl(izena) is AxisControl a ? a.ReadValue() : 0f;

        private static void Botoia(ref GamepadState e, InputDevice j, string izena, GamepadButton botoia)
        {
            if (j.TryGetChildControl(izena) is ButtonControl b)
            {
                Ezarri(ref e, botoia, b.isPressed);
            }
        }

        private static void Ezarri(ref GamepadState e, GamepadButton botoia, bool sakatuta)
        {
            if (sakatuta)
            {
                e.buttons |= (uint)(1 << (int)botoia);
            }
        }
    }
}
