using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.Efektuak
{
    /// <summary>
    /// A8: HypJo-ren kasko-argia (fokua, begiradaren norabidean, bularraren parean) eta kamerako betegarri ahula: pasilloetan eta borrokan
    /// bidea, HypJo-ren silueta eta etsaiak ikusteko, argiztapen orokorra ukitu gabe (bake-rik gabe). F teklak edo mandoko gurutzeak (gora)
    /// pizten/itzaltzen du. Fokuak itzalak ditu (hormak ez ditu zeharkatzen); betegarriak ez.
    /// </summary>
    public sealed class JokalariArgia : MonoBehaviour
    {
        private const string Marka = "ECL_ARGIA";
        private EsploratzaileKontrola _kontrola;
        private Light _fokua;
        private Light _betegarria;

        public bool Piztuta => _fokua != null && _fokua.enabled;

        public static JokalariArgia Gehitu(EsploratzaileKontrola kontrola)
        {
            if (kontrola.TryGetComponent(out JokalariArgia badago))
            {
                return badago;
            }

            var a = kontrola.gameObject.AddComponent<JokalariArgia>();
            a.Eraiki(kontrola);
            return a;
        }

        private void Eraiki(EsploratzaileKontrola kontrola)
        {
            _kontrola = kontrola;
            _fokua = new GameObject("KaskoArgia") { layer = 2 }.AddComponent<Light>();
            _fokua.transform.SetParent(transform, false);
            _fokua.type = LightType.Spot;
            _fokua.color = new Color(0.86f, 0.94f, 1f);
            _fokua.intensity = 5.5f;
            _fokua.range = 16f;
            _fokua.spotAngle = 62f;
            _fokua.innerSpotAngle = 26f;
            _fokua.shadows = LightShadows.Soft;
            _fokua.shadowStrength = 0.85f;
            _fokua.shadowNearPlane = 0.2f;
            _fokua.renderMode = LightRenderMode.ForcePixel;

            Camera kamera = kontrola.Kamera;
            _betegarria = new GameObject("KameraBetegarria") { layer = 2 }.AddComponent<Light>();
            _betegarria.transform.SetParent(kamera != null ? kamera.transform : transform, false);
            _betegarria.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            _betegarria.type = LightType.Point;
            _betegarria.color = new Color(0.55f, 0.7f, 0.85f);
            _betegarria.intensity = 0.7f;
            _betegarria.range = 6.5f;
            _betegarria.shadows = LightShadows.None;
            Kokatu();
        }

        private void Update()
        {
            if (Hud.JokoMenua.PausanDago || _fokua == null)
            {
                return;
            }

            bool tekla = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            bool mandoa = Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame;
            if (tekla || mandoa)
            {
                Piztu(!Piztuta);
            }
        }

        public void Piztu(bool piztu)
        {
            _fokua.enabled = piztu;
            _betegarria.enabled = piztu;
            Borroka.BorrokaHud.MezuaErakutsi(piztu ? "KASKO-ARGIA PIZTUTA" : "KASKO-ARGIA ITZALITA");
            Debug.Log($"{Marka}_{(piztu ? "PIZTUTA" : "ITZALITA")}");
        }

        private void LateUpdate() => Kokatu();

        /// <summary>
        /// Fokua bularraren parean (HypJo-ren aurrean, bizkarra argitu gabe) eta begiradaren norabidean. A10.4: horma baten kontra, fokua
        /// hormaren aurrean geratzen da (FokuAurrerapena); lehen 0,45 m aurrera zegoen beti eta hormaz bestaldera pasatzen zen (hormako
        /// argi-gunea desagertu eta ondoko gela argitzen zuen; M2-n 6 hormatik 5etan neurtua).
        /// </summary>
        private void Kokatu()
        {
            if (_fokua == null)
            {
                return;
            }

            Camera kamera = _kontrola != null ? _kontrola.Kamera : null;
            Vector3 bularra = transform.position + transform.rotation * new Vector3(0.18f, 1.5f, 0f);
            Vector3 aurrera = transform.rotation * Vector3.forward;
            _fokua.transform.position = bularra + aurrera * FokuAurrerapena(bularra, aurrera, FokuAurrera, Physics.DefaultRaycastLayers);
            _fokua.transform.rotation = kamera != null ? kamera.transform.rotation : transform.rotation;
        }

        /// <summary>Fokua bularretik aurrera, horma hurbilik ez dagoenean (A8-ko balioa).</summary>
        public const float FokuAurrera = 0.45f;

        /// <summary>Hormaren kolisiotik utzi beharreko tartea: kit-eko hormen azal bisuala kolisioa baino ~13 cm barrurago dago.</summary>
        public const float HormaTartea = 0.25f;

        /// <summary>
        /// Fokuaren aurrerapena bularretik: <paramref name="nahi"/>, edo aurrean horma bat badago, kolisiotik <see cref="HormaTartea"/> lehenago
        /// (gutxienez 0,05 m). Jokalaria Ignore Raycast geruzan dago: ez du bere burua jotzen.
        /// </summary>
        public static float FokuAurrerapena(Vector3 bularra, Vector3 aurrera, float nahi, int maskara)
        {
            return Physics.Raycast(bularra, aurrera, out RaycastHit jo, nahi + HormaTartea, maskara, QueryTriggerInteraction.Ignore)
                ? Mathf.Clamp(jo.distance - HormaTartea, 0.05f, nahi)
                : nahi;
        }
    }
}
