using System.Collections.Generic;
using Eclipse.Borroka;
using Eclipse.Npc;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.Efektuak
{
    /// <summary>
    /// A8: HypJo-ren kasko-argia (fokua, begiradaren norabidean, bularraren parean) eta kamerako betegarri ahula: pasilloetan eta borrokan
    /// bidea, HypJo-ren silueta eta etsaiak ikusteko, argiztapen orokorra ukitu gabe (bake-rik gabe). F teklak edo mandoko gurutzeak (gora)
    /// pizten/itzaltzen du. Fokuak itzalak ditu (hormak ez ditu zeharkatzen); betegarriak ez.
    /// A12.12 (<see cref="PertsonaiArgiak"/>): betegarriak pertsonaiak bakarrik argitzen ditu (lehen hormak eta zorua ere bai) eta indartsuagoa da;
    /// hurbilen dauden lau pertsonaiek betegarri bana (aurretik) eta ertz-argi bana (atzetik eta goitik) dute, pertsonaiak bakarrik argituta;
    /// elkarrizketetan kasko-argia leuntzen da (aurpegiak ez erre).
    /// </summary>
    public sealed class JokalariArgia : MonoBehaviour
    {
        private const string Marka = "ECL_ARGIA";
        private EsploratzaileKontrola _kontrola;
        private Light _fokua;
        private Light _betegarria;
        private float _kaskoOinarria = 5.5f;
        private float _kaskoBiderkatzailea = 1f;
        private float _kaskoHelburua = 1f;

        /// <summary>A12.12: kamerako betegarria (pertsonaiak bakarrik): intentsitatea eta irismena.</summary>
        public const float BetegarriIntentsitatea = 1.8f;
        public const float BetegarriIrismena = 9f;

        /// <summary>A12.12: pertsonaia bakoitzaren ertz-argia (puntuala, atzetik eta goitik, pertsonaiak bakarrik).</summary>
        public const float ErtzIntentsitatea = 0.7f;

        /// <summary>A12.12: pertsonaia-betegarri bakoitzaren intentsitatea (puntuala, 2,4 m, pertsonaiak bakarrik).</summary>
        public const float PertsonaiBetegarria = 0.45f;

        private readonly Light[] _pertsonaiak = new Light[PertsonaiArgiak.BetegarriKopurua];
        private readonly Light[] _ertzak = new Light[PertsonaiArgiak.BetegarriKopurua];
        private readonly Transform[] _helburuak = new Transform[PertsonaiArgiak.BetegarriKopurua];
        private readonly float[] _pisuak = new float[PertsonaiArgiak.BetegarriKopurua];
        private readonly List<(Transform Bularra, float Distantzia)> _hautagaiak = new List<(Transform, float)>();
        private float _hurrengoBilaketa;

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
            // A12.12: pertsonaiak bakarrik (lehen 0,7 eta 6,5 m, dena argitzen zuen): ingurunea lehen bezain ilun, pertsonaiak irakurgarriago.
            _betegarria.intensity = BetegarriIntentsitatea;
            _betegarria.range = BetegarriIrismena;
            _betegarria.shadows = LightShadows.None;
            PertsonaiArgiak.PertsonaiakBakarrik(_betegarria);
            _kaskoOinarria = _fokua.intensity;
            for (int i = 0; i < _pertsonaiak.Length; i++)
            {
                _pertsonaiak[i] = new GameObject($"PertsonaiBetegarria_{i}") { layer = 2 }.AddComponent<Light>();
                _pertsonaiak[i].transform.SetParent(transform, false);
                _pertsonaiak[i].type = LightType.Point;
                _pertsonaiak[i].color = new Color(0.78f, 0.84f, 0.92f);
                _pertsonaiak[i].range = 2.4f;
                _pertsonaiak[i].intensity = 0f;
                _pertsonaiak[i].shadows = LightShadows.None;
                PertsonaiArgiak.PertsonaiakBakarrik(_pertsonaiak[i]);
                _pertsonaiak[i].enabled = false;
                _ertzak[i] = new GameObject($"PertsonaiErtzArgia_{i}") { layer = 2 }.AddComponent<Light>();
                _ertzak[i].transform.SetParent(transform, false);
                _ertzak[i].type = LightType.Point;
                _ertzak[i].color = new Color(0.62f, 0.74f, 0.9f);
                _ertzak[i].range = 2.2f;
                _ertzak[i].intensity = 0f;
                _ertzak[i].shadows = LightShadows.None;
                PertsonaiArgiak.PertsonaiakBakarrik(_ertzak[i]);
                _ertzak[i].enabled = false;
            }

            PertsonaiArgiak.Markatu(kontrola.gameObject);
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

        /// <summary>A12.12: elkarrizketan kasko-argia leundu (<see cref="PertsonaiArgiak.ElkarrizketaKaskoa"/>), elkarrizketa-argiak ordezkatzen du.</summary>
        public void Elkarrizketa(bool aktibo) => _kaskoHelburua = aktibo ? PertsonaiArgiak.ElkarrizketaKaskoa : 1f;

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
            // A12.12: elkarrizketan jokoa gelditzen da (timeScale): denbora eskalatu gabea.
            _kaskoBiderkatzailea = Mathf.MoveTowards(_kaskoBiderkatzailea, _kaskoHelburua, Time.unscaledDeltaTime / 0.35f);
            _fokua.intensity = _kaskoOinarria * _kaskoBiderkatzailea;
            PertsonaiBetegarriak(kamera);
        }

        /// <summary>
        /// A12.12: hurbilen dauden pertsonaiei (etsaiak, NPC-ak, aliatuak; bizirik eta kameraren aurrean) betegarri ahul bana, pertsonaiaren eta
        /// kameraren artean: uniformeak eta siluetak irakurgarri 8 m-raino, 14 m-tik aurrera ilunpean. Kasko-argiarekin batera pizten/itzaltzen da.
        /// </summary>
        private void PertsonaiBetegarriak(Camera kamera)
        {
            if (kamera == null || _pertsonaiak[0] == null)
            {
                return;
            }

            if (Time.unscaledTime >= _hurrengoBilaketa)
            {
                _hurrengoBilaketa = Time.unscaledTime + 0.25f;
                Hautatu(kamera);
            }

            bool piztuta = Piztuta;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _pertsonaiak.Length; i++)
            {
                Light l = _pertsonaiak[i];
                Transform h = _helburuak[i];
                float helburua = piztuta && h != null ? _pisuak[i] * PertsonaiBetegarria : 0f;
                l.intensity = Mathf.MoveTowards(l.intensity, helburua, PertsonaiBetegarria * dt / 0.3f);
                l.enabled = l.intensity > 0.001f;
                Light e = _ertzak[i];
                // Ertza kasko-argiaren menpe ez: pertsonaien silueta beti (urrunekoak ilunpean, BetegarriPisua).
                float ertzHelburua = h != null ? _pisuak[i] * ErtzIntentsitatea : 0f;
                e.intensity = Mathf.MoveTowards(e.intensity, ertzHelburua, ErtzIntentsitatea * dt / 0.3f);
                e.enabled = e.intensity > 0.001f;
                if (h != null)
                {
                    l.transform.position = PertsonaiArgiak.BetegarriKokapena(h.position, kamera.transform.position);
                    e.transform.position = PertsonaiArgiak.ErtzKokapena(h.position, kamera.transform.position);
                }
            }
        }

        private void Hautatu(Camera kamera)
        {
            _hautagaiak.Clear();
            Vector3 j = transform.position;
            Vector3 kf = kamera.transform.forward;
            void Gehitu(Component c, Animator an)
            {
                Transform b = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Chest) : null;
                Vector3 p = b != null ? b.position : c.transform.position + Vector3.up * 1.2f;
                float d = Vector3.Distance(j, p);
                if (d < PertsonaiArgiak.BetegarriMuga && Vector3.Dot(kf, p - kamera.transform.position) > 0.2f)
                {
                    _hautagaiak.Add((b != null ? b : c.transform, d));
                }
            }

            foreach (Etsaia e in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
            {
                if (e.Bizirik)
                {
                    Gehitu(e, e.GetComponentInChildren<Animator>());
                }
            }

            foreach (NpcKontrola n in FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude))
            {
                if (n.Bizirik)
                {
                    Gehitu(n, n.GetComponentInChildren<Animator>());
                }
            }

            _hautagaiak.Sort((a, b) => a.Distantzia.CompareTo(b.Distantzia));
            int n2 = Mathf.Min(_hautagaiak.Count, _pertsonaiak.Length);
            // Egonkortasuna: lehendik argitutako pertsonaiek beren betegarria mantentzen dute (jauzirik ez).
            var berriak = new Transform[_pertsonaiak.Length];
            var pisuak = new float[_pertsonaiak.Length];
            var esleituak = new bool[n2];
            for (int i = 0; i < _pertsonaiak.Length; i++)
            {
                for (int k = 0; k < n2; k++)
                {
                    if (!esleituak[k] && _hautagaiak[k].Bularra == _helburuak[i])
                    {
                        berriak[i] = _hautagaiak[k].Bularra;
                        pisuak[i] = PertsonaiArgiak.BetegarriPisua(_hautagaiak[k].Distantzia);
                        esleituak[k] = true;
                    }
                }
            }

            for (int k = 0; k < n2; k++)
            {
                if (esleituak[k])
                {
                    continue;
                }

                for (int i = 0; i < _pertsonaiak.Length; i++)
                {
                    if (berriak[i] == null)
                    {
                        berriak[i] = _hautagaiak[k].Bularra;
                        pisuak[i] = PertsonaiArgiak.BetegarriPisua(_hautagaiak[k].Distantzia);
                        _pertsonaiak[i].intensity = 0f;
                        _ertzak[i].intensity = 0f;
                        break;
                    }
                }
            }

            for (int i = 0; i < _pertsonaiak.Length; i++)
            {
                _helburuak[i] = berriak[i];
                _pisuak[i] = pisuak[i];
            }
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
