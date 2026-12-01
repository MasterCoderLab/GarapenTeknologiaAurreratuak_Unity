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
    /// A14.4: hiru modu (AUKERAK, <see cref="KaskoArgiModua"/>): automatikoa (<see cref="KaskoArgiLogika"/>, inguruaren argitasuna
    /// <see cref="InguruArgitasuna"/>-rekin), eskuzkoa eta itzalita. Itxura: cookie propioa (erdigune leuna, eraztun ahula), ertz leunagoak,
    /// pizte/itzaltze leunak eta gainazal hurbiletan intentsitate txikiagoa (metalen distira proportzionatua, hormaren aurrean ez erre).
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

        /// <summary>A14.4: fokuaren itxura (A8: 62°/26°, 16 m, 5,5).</summary>
        public const float KonoKanpo = 58f;
        public const float KonoBarne = 14f;
        public const float Irismena = 18f;
        public const float Intentsitatea = 6.2f;

        /// <summary>A14.4: pizte- eta itzaltze-denborak (s, eskalatu gabeak).</summary>
        public const float PizteDenbora = 0.22f;
        public const float ItzaltzeDenbora = 0.3f;

        /// <summary>A14.4: gainazal hurbiletan (hormak, metalak) intentsitatearen gutxienekoa eta distantzia (m) noiztik.</summary>
        public const float HurbilGutxienez = 0.35f;
        public const float HurbilHasiera = 1.6f;

        /// <summary>A14.4: inguruaren neurketa-tartea (s).</summary>
        public const float NeurketaTartea = 0.2f;

        public const string CookieBidea = "Argiak/T_KaskoArgia_Cookie";

        /// <summary>
        /// A14.4: HypJo-ren bizkar-argia (HypJo bakarrik, kameraren eta bizkarraren artean, goitik): hirugarren pertsonan bizkarra irakurgarri
        /// ilunean (A14.4 neurketa, gela propio ilunean, kamera-ikuspegia: lehen mediana 0,004; 4,0-rekin 0,016 eta p90 0,12, ingurunea aldatu gabe
        /// 0,009). Kasko-argiarekin osoa, itzalita % 60.
        /// </summary>
        public const float BizkarIntentsitatea = 4.0f;
        public const float BizkarItzalita = 0.6f;
        public const float BizkarIrismena = 3.2f;

        private KaskoArgiLogika _logika;
        private readonly List<Light> _ingurukoak = new List<Light>();
        private readonly Color[] _lanTaula = new Color[5];
        private float _hurrengoArgiBilaketa;
        private float _hurrengoNeurketa;
        private float _argitasuna;
        private float _piztea;
        private float _hurbilFaktorea = 1f;
        private Light _bizkarra;
        private int _markatuak;
        private float _hurrengoMarkaketa;

        /// <summary>Erabaki logikoa (piztuta edo pizten); fokua itzaltzen ari den bitartean false.</summary>
        public bool Piztuta => _logika != null && _logika.Piztuta;

        /// <summary>A14.4: azken neurketako inguruaren argitasuna (kasko-argia kanpo).</summary>
        public float Argitasuna => _argitasuna;

        /// <summary>A14.4: 0 (itzalita) … 1 (guztiz piztuta), trantsizioa barne.</summary>
        public float Piztea => _piztea;

        public KaskoArgiLogika Logika => _logika;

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
            // A14.4: LED zuri apur bat hotza (lehen urdinagoa), konoa estuago eta barnekoa askoz txikiago: ertz leunak, cookie-ak forma ematen dio.
            _fokua.color = new Color(0.9f, 0.95f, 1f);
            _fokua.intensity = Intentsitatea;
            _fokua.range = Irismena;
            _fokua.spotAngle = KonoKanpo;
            _fokua.innerSpotAngle = KonoBarne;
            _fokua.shadows = LightShadows.Soft;
            _fokua.shadowStrength = 0.9f;
            _fokua.shadowNearPlane = 0.2f;
            _fokua.renderMode = LightRenderMode.ForcePixel;
            _fokua.cookie = Resources.Load<Texture2D>(CookieBidea);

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
            _markatuak = PertsonaiArgiak.MarkatuJokalaria(kontrola.gameObject);
            _bizkarra = new GameObject("HypJo_BizkarArgia") { layer = 2 }.AddComponent<Light>();
            _bizkarra.transform.SetParent(transform, false);
            _bizkarra.type = LightType.Point;
            _bizkarra.color = new Color(0.62f, 0.74f, 0.92f);
            _bizkarra.range = BizkarIrismena;
            _bizkarra.intensity = 0f;
            _bizkarra.shadows = LightShadows.None;
            PertsonaiArgiak.JokalariaBakarrik(_bizkarra);
            ArgiakBilatu();
            _argitasuna = NeurtuOrain();
            _logika = new KaskoArgiLogika(Jokoa.JokoAukerak.KaskoArgia, _argitasuna);
            _piztea = _logika.Piztuta ? 1f : 0f;
            Debug.Log($"{Marka}_MODUA {KaskoArgiLogika.Izena(_logika.Modua)} argitasuna {_argitasuna:0.000} → {(_logika.Piztuta ? "piztuta" : "itzalita")}"
                      + $" cookie {(_fokua.cookie != null ? "bai" : "EZ")}");
            Kokatu();
        }

        /// <summary>Inguruko argiak (denbora errealekoak eta mistoak, ingurunea argitzen dutenak), 2 s-ro berritua.</summary>
        private void ArgiakBilatu()
        {
            _ingurukoak.Clear();
            foreach (Light a in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (a != _fokua && a != _betegarria && InguruArgitasuna.Kontuan(a, transform))
                {
                    _ingurukoak.Add(a);
                }
            }

            _hurrengoArgiBilaketa = Time.unscaledTime + 2f;
        }

        private float NeurtuOrain() => InguruArgitasuna.Neurtu(transform.position + Vector3.up * 1.3f, _ingurukoak, _lanTaula, out _, out _);

        private void Update()
        {
            if (Hud.JokoMenua.PausanDago || _fokua == null || _logika == null)
            {
                return;
            }

            // A14.4: modua AUKERAK-etik (jokoan bertan aldatu daiteke).
            if (_logika.Modua != Jokoa.JokoAukerak.KaskoArgia)
            {
                _logika.ModuaEzarri(Jokoa.JokoAukerak.KaskoArgia);
                Debug.Log($"{Marka}_MODUA {KaskoArgiLogika.Izena(_logika.Modua)} → {(_logika.Piztuta ? "piztuta" : "itzalita")}");
            }

            if (Time.unscaledTime >= _hurrengoArgiBilaketa)
            {
                ArgiakBilatu();
            }

            if (Time.unscaledTime >= _hurrengoNeurketa)
            {
                float dt = NeurketaTartea + Mathf.Max(0f, Time.unscaledTime - _hurrengoNeurketa);
                _hurrengoNeurketa = Time.unscaledTime + NeurketaTartea;
                _argitasuna = NeurtuOrain();
                if (_logika.Eguneratu(dt, _argitasuna))
                {
                    Debug.Log($"{Marka}_AUTO_{(_logika.Piztuta ? "PIZTUTA" : "ITZALITA")} argitasuna {_argitasuna:0.000}");
                }
            }

            // A13.1: F edo gurutzea ↓ (Sarrera.Kontrolak; panel bat irekita dagoenean ez).
            if (Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.KaskoArgia))
            {
                Sakatu();
            }
        }

        /// <summary>Tekla/mandoa: moduaren arabera txandakatu edo (itzalitan) oharra.</summary>
        private void Sakatu()
        {
            if (!_logika.Sakatu())
            {
                Borroka.BorrokaHud.MezuaErakutsi("KASKO-ARGIA DESGAITUTA  ·  AUKERAK");
                Debug.Log($"{Marka}_DESGAITUTA");
                return;
            }

            bool auto = _logika.Modua == KaskoArgiModua.Automatikoa;
            Borroka.BorrokaHud.MezuaErakutsi((_logika.Piztuta ? "KASKO-ARGIA PIZTUTA" : "KASKO-ARGIA ITZALITA") + (auto ? "  ·  ESKUZ" : string.Empty));
            Debug.Log($"{Marka}_{(_logika.Piztuta ? "PIZTUTA" : "ITZALITA")}{(auto ? " (automatikoa gainidatzita)" : string.Empty)}");
        }

        /// <summary>A12.12: elkarrizketan kasko-argia leundu (<see cref="PertsonaiArgiak.ElkarrizketaKaskoa"/>), elkarrizketa-argiak ordezkatzen du.</summary>
        public void Elkarrizketa(bool aktibo) => _kaskoHelburua = aktibo ? PertsonaiArgiak.ElkarrizketaKaskoa : 1f;

        /// <summary>Kanpotik (probak, QA): egoera hau eskuz ezarri (automatikoan gainidatzita; itzalitan ez da pizten).</summary>
        public void Piztu(bool piztu)
        {
            if (_logika != null && _logika.Piztuta != piztu)
            {
                Sakatu();
            }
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
            float dt = Time.unscaledDeltaTime;
            _kaskoBiderkatzailea = Mathf.MoveTowards(_kaskoBiderkatzailea, _kaskoHelburua, dt / 0.35f);
            // A14.4: pizte/itzaltze leunak (smoothstep) eta gainazal hurbilean intentsitate txikiagoa (distira ez erre).
            bool piztu = _logika != null && _logika.Piztuta;
            _piztea = Mathf.MoveTowards(_piztea, piztu ? 1f : 0f, dt / (piztu ? PizteDenbora : ItzaltzeDenbora));
            float kurba = _piztea * _piztea * (3f - 2f * _piztea);
            float hurbilHelburua = HurbilFaktorea(_fokua.transform.position, _fokua.transform.forward);
            _hurbilFaktorea = Mathf.MoveTowards(_hurbilFaktorea, hurbilHelburua, dt * 2.5f);
            _fokua.intensity = _kaskoOinarria * _kaskoBiderkatzailea * kurba * _hurbilFaktorea;
            _fokua.enabled = _piztea > 0.001f;
            _betegarria.intensity = BetegarriIntentsitatea * kurba;
            _betegarria.enabled = _piztea > 0.001f;
            BizkarArgia(kamera, kurba);
            PertsonaiBetegarriak(kamera);
        }

        /// <summary>A14.4: HypJo-ren bizkar-argia: bularraren atzean kamerarantz 1,1 m eta 0,5 m gorago; lehen pertsonan itzalita.</summary>
        private void BizkarArgia(Camera kamera, float kurba)
        {
            if (_bizkarra == null)
            {
                return;
            }

            if (Time.unscaledTime >= _hurrengoMarkaketa)
            {
                // Armak eta bisualak alda daitezke (fusila, katana): errendatzaile berriak HypJo-ren geruzan.
                _hurrengoMarkaketa = Time.unscaledTime + 1f;
                int n = GetComponentsInChildren<Renderer>(true).Length;
                if (n != _markatuak)
                {
                    _markatuak = PertsonaiArgiak.MarkatuJokalaria(gameObject);
                }
            }

            bool hirugarrena = _kontrola != null && _kontrola.HirugarrenPertsona && kamera != null;
            _bizkarra.enabled = hirugarrena;
            if (!hirugarrena)
            {
                return;
            }

            Vector3 bularra = transform.position + Vector3.up * 1.35f;
            Vector3 kamerara = kamera.transform.position - bularra;
            kamerara.y = 0f;
            kamerara = kamerara.sqrMagnitude > 1e-4f ? kamerara.normalized : -transform.forward;
            _bizkarra.transform.position = bularra + kamerara * 1.1f + Vector3.up * 0.5f;
            _bizkarra.intensity = BizkarIntentsitatea * Mathf.Lerp(BizkarItzalita, 1f, kurba);
        }

        /// <summary>
        /// A14.4: fokuaren aurrean gainazal bat <see cref="HurbilHasiera"/> baino hurbilago badago, intentsitatea jaitsi (0,35 m-ra
        /// <see cref="HurbilGutxienez"/>): hormaren edo metalaren aurrean argi-gunea eta islak ez dira erretzen.
        /// </summary>
        public static float HurbilFaktorea(Vector3 jatorria, Vector3 norabidea)
        {
            return Physics.Raycast(jatorria, norabidea, out RaycastHit jo, HurbilHasiera, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? Mathf.Lerp(HurbilGutxienez, 1f, Mathf.InverseLerp(0.35f, HurbilHasiera, jo.distance))
                : 1f;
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
