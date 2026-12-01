using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Eclipse.Proba
{
    /// <summary>
    /// Behin-behineko esploratzailea, eszena probatzeko: ez da protagonista. Play-n bakarrik sortzen da
    /// 01_Instalazioa eszenan, eta ezer ez da gordetzen eszenan. Kontrolatzailea build guztietan dago:
    /// misioetan LevelManager-ek sortzen du jokalaria.
    /// </summary>
    public static class EsploratzaileAbiarazlea
    {
        private const string Marka = "ECL_ESPLORATZAILEA";
        private const string Eszena = "01_Instalazioa";
        private const string Sarrera = "Sektorea1/Gela_S1_Sarrera";
        private const string Korridorea = "Sektorea1/Gela_S1_Korridorea";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Abiarazi()
        {
            if (SceneManager.GetActiveScene().name != Eszena)
            {
                return;
            }

            // Benetako jokalaria dagoenean, esploratzailea ez da sortzen.
            if (Object.FindAnyObjectByType<CharacterController>() != null)
            {
                Debug.Log($"{Marka}_OK CharacterController bat badago eszenan: ez da esploratzailerik sortu.");
                return;
            }

            GameObject sarrera = GameObject.Find(Sarrera);
            GameObject korridorea = GameObject.Find(Korridorea);
            if (sarrera == null || korridorea == null)
            {
                Debug.LogError($"{Marka}_ERROR Ez da aurkitu {Sarrera} edo {Korridorea}.");
                return;
            }

            Physics.SyncTransforms();
            if (!PosizioSeguruaBilatu(sarrera.transform.position, out Vector3 posizioa))
            {
                Debug.LogError($"{Marka}_ERROR Ez da posizio segururik aurkitu Sarreran.");
                return;
            }

            Vector3 norabidea = korridorea.transform.position - posizioa;
            norabidea.y = 0f;
            EsploratzaileKontrola.Sortu(posizioa, Quaternion.LookRotation(norabidea));
            Debug.Log($"{Marka}_OK Esploratzailea sortuta: {posizioa}, korridorerantz begira.");
        }

        /// <summary>
        /// Gelaren erditik hasi eta inguruan bilatu: benetako kolisioekin egiaztatzen da zorua dagoela eta kapsula sartzen dela.
        /// </summary>
        private static bool PosizioSeguruaBilatu(Vector3 erdia, out Vector3 posizioa)
        {
            for (int erradioa = 0; erradioa <= 4; erradioa++)
            {
                for (int x = -erradioa; x <= erradioa; x++)
                {
                    for (int z = -erradioa; z <= erradioa; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) == erradioa
                            && EsploratzaileKontrola.PosizioaLibre(erdia + new Vector3(x, 0f, z), out posizioa))
                        {
                            return true;
                        }
                    }
                }
            }

            posizioa = erdia;
            return false;
        }
    }

    /// <summary>
    /// Mugimendua, begirada eta bi kamera-moduak. Sarrera Input System-etik zuzenean (proiektuan hori bakarrik dago aktibo).
    /// Itxura: HypJo v2 (<see cref="Jokalaria.JokalariBisuala"/>), eta kargatu ezin bada, kapsula zaharra.
    /// </summary>
    public sealed class EsploratzaileKontrola : MonoBehaviour, Jokalaria.IJokalariEgoera
    {
        private const float Altuera = 1.8f;
        private const float MakurAltuera = 1.1f;
        private const float BegiTartea = 0.15f;
        private const float AltueraAbiadura = 5f;
        private const float MakurAbiadura = 1.5f;
        private const float JauziAbiadura = 6.26f;
        private const float Erradioa = 0.3f;
        private const float Abiadura = 3f;
        private const float KorrikaAbiadura = 6f;
        private const float Grabitatea = -19.6f;
        /// <summary>Saguaren sentikortasuna (gradu/pixel), aukeretako biderkatzailearekin (A7).</summary>
        private static float Sentikortasuna => 0.1f * Jokoa.JokoAukerak.Sentikortasuna;

        /// <summary>Mandoaren eskuineko makila: gradu/segundo gehienez (A7).</summary>
        private const float MandoBegirada = 170f;
        private const float KameraErradioa = 0.2f;

        /// <summary>Kamera hirugarren pertsonan, buruaren espazioan: sorbaldaren gainetik (A2). Aurrekoa, erreferentzia gisa: (0, 0, -3), erdian.</summary>
        private static readonly Vector3 SorbaldaDesplazamendua = new Vector3(0.45f, 0f, -2.2f);

        /// <summary>Kamera burutik hau baino hurbilago (horma baten kontra): eredua ezkutatu.</summary>
        private const float KameraHurbilMuga = 0.8f;
        private const float ErorketaMuga = -10f;
        private const int IgnoreRaycastGeruza = 2;

        private CharacterController _kontrolagailua;
        private Transform _burua;
        private Camera _kamera;
        private Renderer _gorputza;
        private Jokalaria.JokalariBisuala _bisuala;
        private Vector3 _hasiera;
        private Quaternion _hasierakoBiraketa;
        private float _pitch;
        private float _atzerakada;
        private float _abiaduraY;
        private bool _hirugarrena;
        private bool _sarreraBlokeatuta;
        private bool _makurtuNahi;
        private float _altuera = Altuera;

        /// <summary>Interfaze bat irekita: ez mugitu, ez begiratu, kurtsorea askatu. Ixtean kurtsorea berriz hartzen da.</summary>
        public bool SarreraBlokeatuta
        {
            get => _sarreraBlokeatuta;
            set
            {
                if (_sarreraBlokeatuta != value)
                {
                    _sarreraBlokeatuta = value;
                    KurtsoreaBlokeatu(!value);
                }
            }
        }

        public float UnekoAltuera => _altuera;

        /// <summary>CharacterController-aren azken abiadura (geruza bisualerako; irakurtzeko bakarrik).</summary>
        public Vector3 UnekoAbiadura => _kontrolagailua != null ? _kontrolagailua.velocity : Vector3.zero;

        public bool Lurrean => _kontrolagailua != null && _kontrolagailua.isGrounded;

        public bool HirugarrenPertsona => _hirugarrena;

        public float BegiradaYaw => transform.eulerAngles.y;

        /// <summary>Begiradaren pitch-a gradutan: positiboa = gora (armaren apuntaturako).</summary>
        public float BegiradaPitch => -_pitch;

        /// <summary>
        /// Hirugarren pertsonako kameraren lekua buruaren espazioan. Lehenetsia: sorbalda. Armak apuntatzean hurbiltzen du;
        /// SphereCast-a berdin aplikatzen da.
        /// </summary>
        public Vector3 KameraDesplazamendua { get; set; } = SorbaldaDesplazamendua;

        public static Vector3 SorbaldaLehenetsia => SorbaldaDesplazamendua;

        public Camera Kamera => _kamera;

        /// <summary>HypJo-ren geruza bisuala, edo null kapsula erabiltzen bada.</summary>
        public Jokalaria.JokalariBisuala Bisuala => _bisuala;

        /// <summary>Makurtuta edo zutitzen: oraindik ezin da korrika egin ez jauzi.</summary>
        public bool Makurtuta => _makurtuNahi || _altuera < Altuera;

        /// <summary>Teklatutik kanpo makurtzeko (probak). Teklatua irakurtzen den fotograman, teklak agintzen du.</summary>
        public void MakurtuEzarri(bool makurtu) => _makurtuNahi = makurtu;

        /// <summary>Oin-posizio honetan zutik jar daiteke: makurtuta dagoen kapsularen gainean ez dago ezer.</summary>
        public static bool ZutikLibre(Vector3 oinak)
        {
            return !Physics.CheckCapsule(
                oinak + Vector3.up * (MakurAltuera - Erradioa),
                oinak + Vector3.up * (Altuera - Erradioa + 0.05f),
                Erradioa - 0.01f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>HUD berriak bere kontrol-laguntza du: OnGUI lerroa ez marraztu.</summary>
        public bool OnGuiEzkutatu { get; set; }

        public static EsploratzaileKontrola Sortu(Vector3 posizioa, Quaternion biraketa)
        {
            var objektua = new GameObject("Esploratzailea_Proba") { layer = IgnoreRaycastGeruza };
            objektua.transform.SetPositionAndRotation(posizioa, biraketa);
            return objektua.AddComponent<EsploratzaileKontrola>();
        }

        /// <summary>A13.2: begiradaren pitch-a ezarri (esklusaz iristean, irteerako begirada berarekin).</summary>
        public void PitchEzarri(float pitch)
        {
            _pitch = Mathf.Clamp(-pitch, -85f, 85f);
            if (_burua != null)
            {
                _burua.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        /// <summary>Oin-posizio batean: azpian zorua dago eta kapsula ez du ezerekin talka egiten.</summary>
        public static bool PosizioaLibre(Vector3 oinak, out Vector3 zuzendua)
        {
            zuzendua = oinak;
            if (!Physics.Raycast(oinak + Vector3.up, Vector3.down, out RaycastHit jo, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            zuzendua = jo.point;
            Vector3 behea = zuzendua + Vector3.up * (Erradioa + 0.05f);
            Vector3 goia = zuzendua + Vector3.up * (Altuera - Erradioa + 0.05f);
            return !Physics.CheckCapsule(behea, goia, Erradioa, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void Awake()
        {
            _hasiera = transform.position;
            _hasierakoBiraketa = transform.rotation;

            _kontrolagailua = gameObject.AddComponent<CharacterController>();
            _kontrolagailua.height = Altuera;
            _kontrolagailua.radius = Erradioa;
            _kontrolagailua.center = Vector3.up * (Altuera * 0.5f);
            _kontrolagailua.skinWidth = 0.05f;
            _kontrolagailua.stepOffset = 0.3f;
            _kontrolagailua.minMoveDistance = 0f;

            // HypJo v2; kargatu ezin bada, kapsula zaharra (ordezko funtzionala).
            _bisuala = Jokalaria.JokalariBisuala.Sortu(transform, this);
            if (_bisuala == null)
            {
                KapsulaSortu();
            }

            _burua = new GameObject("Burua").transform;
            _burua.SetParent(transform, false);
            _burua.localPosition = Vector3.up * (Altuera - BegiTartea);

            _kamera = Camera.main;
            if (_kamera == null)
            {
                var kameraObjektua = new GameObject("Esploratzailea_Kamera") { tag = "MainCamera" };
                _kamera = kameraObjektua.AddComponent<Camera>();
                kameraObjektua.AddComponent<AudioListener>();
            }

            // Eszenako kamera berrerabili: Play amaitzean jatorrizko egoerara itzultzen da.
            _kamera.nearClipPlane = 0.05f;
            _kamera.transform.SetParent(_burua, false);
            Efektuak.PostProzesua.Aplikatu(_kamera);
            // A12: HypJo beti hirugarren pertsonan hasten da (partida berria, jarraitu, intro ondoren, misio-aldaketa); V-k aldatzen du.
            KameraModuaEzarri(true);
            KurtsoreaBlokeatu(true);
        }

        private void Update()
        {
            if (Hud.JokoMenua.PausanDago)
            {
                return;
            }

            if (_atzerakada > 0f)
            {
                float r = Mathf.Min(_atzerakada, 7f * Time.deltaTime);
                _atzerakada -= r;
                _pitch = Mathf.Clamp(_pitch + r, -85f, 85f);
                _burua.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            // A13.1: mandoa Input System-eko ekintzen bidez (Sarrera.Kontrolak): eskuineko makila, zona hil eta sentikortasun bereiziekin
            // (horizontala eta bertikala). Makilak mugitzean kurtsorea blokeatzen da (jokoan sartzeko), A7-n bezala.
            if (!_sarreraBlokeatuta)
            {
                Vector2 begira = Sarrera.Kontrolak.BegiradaMandoa();
                if (begira.sqrMagnitude > 0f)
                {
                    Vector2 graduak = Sarrera.KontrolLogika.MandoBegirada(begira, MandoBegirada, Jokoa.JokoAukerak.MandoSentikortasunaH,
                        Jokoa.JokoAukerak.MandoSentikortasunaV, Time.deltaTime);
                    Begiratu(graduak / Sentikortasuna);
                }

                if (Cursor.lockState != CursorLockMode.Locked && (Sarrera.Kontrolak.MugimenduaMandoa().sqrMagnitude > 0.01f || begira.sqrMagnitude > 0.01f))
                {
                    KurtsoreaBlokeatu(true);
                }
            }

            if (_sarreraBlokeatuta)
            {
                // Grabitatea bakarrik: jokalaria ez da airean geratzen.
                Mugitu();
                return;
            }

            Keyboard teklatua = Keyboard.current;
            Mouse sagua = Mouse.current;
            // A11.11: Esc-ek panel narratibo bat itxi badu fotograma honetan (edo aurrekoan), ez askatu kurtsorea.
            if (teklatua != null && teklatua.escapeKey.wasPressedThisFrame && !Narratiba.NarratibaKudeatzailea.BerriTxikiItxita)
            {
                KurtsoreaBlokeatu(false);
            }
            else if (sagua != null && Cursor.lockState != CursorLockMode.Locked && sagua.leftButton.wasPressedThisFrame)
            {
                KurtsoreaBlokeatu(true);
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Begiratu(Sarrera.Kontrolak.BegiradaSagua());
            }

            // V (kurtsorea blokeatuta) edo R3: kamera-modua.
            if (Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.KameraModua))
            {
                KameraModuaEzarri(!_hirugarrena);
            }

            Mugitu();
        }

        private float _dardaraIndarra, _dardaraAmaiera, _dardaraIraupena = 0.1f;

        /// <summary>A11: kameraren dardara laburra hirugarren pertsonan (adib. katanaren kolpeak). Gainjartzean indartsuena gordetzen da.</summary>
        /// <summary>A12: hirugarren pertsonara itzuli (berpiztean). Lehen pertsona V-rekin bakarrik aukeratzen da.</summary>
        public void HirugarrenPertsonaEzarri() => KameraModuaEzarri(true);

        public void Dardara(float indarra, float iraupena)
        {
            if (Time.time >= _dardaraAmaiera || indarra >= _dardaraIndarra)
            {
                _dardaraIndarra = indarra;
                _dardaraIraupena = Mathf.Max(0.01f, iraupena);
                _dardaraAmaiera = Time.time + _dardaraIraupena;
            }

            // A13.1: kameraren dardara bakoitzak bibrazio proportzionala mandoan (katanaren kolpeak, nagusiaren lur-jotzeak...).
            // Dardararen indarra 0,03–0,12 da: 0,12 → motor baxua osoa.
            float b = Mathf.Clamp01(indarra / 0.12f);
            Sarrera.Kontrolak.Bibratu(b, b * 0.5f, Mathf.Min(iraupena, 0.6f));
        }

        private void LateUpdate()
        {
            if (!_hirugarrena)
            {
                return;
            }

            // Kamera sorbaldaren atzean, baina horma baten aurretik geldituta. Trigger-ak (Gela_*) ez dira kontuan hartzen.
            // A10.4: bi urratseko araua (KameraKokapena, inoiz ez A9-koa baino okerrago).
            Vector3 kokapena = KameraKokapena(_burua.position, _burua.rotation, KameraDesplazamendua, KameraErradioa, Physics.DefaultRaycastLayers, out float distantzia);
            if (Time.time < _dardaraAmaiera)
            {
                // Perlin zarata (leuna), amaierarantz ahultzen da.
                float u = (_dardaraAmaiera - Time.time) / _dardaraIraupena;
                float a = 2f * _dardaraIndarra * u * u;
                kokapena += _burua.rotation * new Vector3((Mathf.PerlinNoise(Time.time * 37f, 0.3f) - 0.5f) * a, (Mathf.PerlinNoise(0.7f, Time.time * 41f) - 0.5f) * a, 0f);
            }

            _kamera.transform.SetPositionAndRotation(kokapena, _burua.rotation);
            if (_bisuala != null)
            {
                _bisuala.KameraHurbil(distantzia < KameraHurbilMuga);
            }
        }

        /// <summary>
        /// Hirugarren pertsonako kameraren kokapena (A10.4). Lehengo araua: SphereCast bakarra burutik sorbaldako helburura (diagonalean);
        /// albo batean horma bat bazegoen, kamera burura hurbiltzen zen (M2-ko ekialdeko pasabidean 0,7 m-ra, eta eredua ezkutatzen zen).
        /// Arau berria, bi urratsetan: 1) albokoa (x, y) burutik; horma batek mozten badu, pibota hormaren aurrean geratzen da;
        /// 2) atzerakoa (z) pibotetik. Berria erabiltzen da urrunago badago, burutik kamerarako bidea libre badago eta kamera ezer ukitu
        /// gabe badago; bestela lehengoa. Beraz, ez da inoiz lehengoa baino okerragoa, eta espazio irekian berdin-berdina da.
        /// </summary>
        public static Vector3 KameraKokapena(Vector3 burua, Quaternion biraketa, Vector3 desplazamendua, float erradioa, int maskara, out float distantzia)
        {
            Vector3 zaharra = burua + KameraMugatu(burua, biraketa * desplazamendua, erradioa, maskara);
            float dZaharra = Vector3.Distance(burua, zaharra);
            Vector3 pibota = burua + KameraMugatu(burua, biraketa * new Vector3(desplazamendua.x, desplazamendua.y, 0f), erradioa, maskara);
            Vector3 berria = pibota + KameraMugatu(pibota, biraketa * new Vector3(0f, 0f, desplazamendua.z), erradioa, maskara);
            Vector3 tartea = berria - burua;
            float dBerria = tartea.magnitude;
            bool baliozkoa = dBerria > dZaharra + 0.01f
                             && !Physics.SphereCast(burua, erradioa, tartea / dBerria, out _, dBerria, maskara, QueryTriggerInteraction.Ignore)
                             && !Physics.CheckSphere(berria, erradioa * 0.5f, maskara, QueryTriggerInteraction.Ignore);
            distantzia = baliozkoa ? dBerria : dZaharra;
            return baliozkoa ? berria : zaharra;
        }

        /// <summary>Jatorritik bektorearen norabidean SphereCast: talka badago, talkaren aurretik 5 cm; bestela bektore osoa.</summary>
        private static Vector3 KameraMugatu(Vector3 jatorria, Vector3 bektorea, float erradioa, int maskara)
        {
            float luzera = bektorea.magnitude;
            if (luzera < 1e-4f)
            {
                return Vector3.zero;
            }

            Vector3 norabidea = bektorea / luzera;
            return Physics.SphereCast(jatorria, erradioa, norabidea, out RaycastHit jo, luzera, maskara, QueryTriggerInteraction.Ignore)
                ? norabidea * Mathf.Max(jo.distance - 0.05f, 0f)
                : bektorea;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnGUI()
        {
            if (OnGuiEzkutatu)
            {
                return;
            }

            string kurtsorea = Cursor.lockState == CursorLockMode.Locked ? "Esc: kurtsorea askatu" : "Egin klik jokoan kurtsorea hartzeko";
            GUI.Label(new Rect(10f, 10f, 700f, 24f), $"WASD: mugitu  |  Shift: korrika  |  Ctrl: makurtu  |  Zuriunea: jauzi  |  V: kamera ({(_hirugarrena ? "3." : "1.")} pertsona)  |  {kurtsorea}");
        }

        /// <summary>Armaren atzerakada (A7): begirada gora "graduak", %70 berez berreskuratzen da.</summary>
        /// <summary>A11: mugimendu-abiaduraren biderkatzailea (katanaren erasoan motelago). 1 = normala.</summary>
        public float AbiaduraBiderkatzailea { get; set; } = 1f;

        /// <summary>A12: jokalaria hilda: ez du mugimendu-sarrerarik onartzen (begiratu bai). JokalariBizitza-k ezartzen du.</summary>
        public bool Hilda { get; set; }

        /// <summary>A11: kanpoko desplazamendu bat (katanaren urratsa) CharacterController-arekin: hormak errespetatzen ditu.</summary>
        public void KanpoMugimendua(Vector3 desplazamendua)
        {
            if (_kontrolagailua != null && _kontrolagailua.enabled && desplazamendua.sqrMagnitude > 0f)
            {
                _kontrolagailua.Move(desplazamendua);
            }
        }

        public void Atzerakada(float graduak)
        {
            _pitch = Mathf.Clamp(_pitch - graduak, -85f, 85f);
            _burua.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            _atzerakada += graduak * 0.7f;
        }

        private void Begiratu(Vector2 delta)
        {
            transform.Rotate(0f, delta.x * Sentikortasuna, 0f);
            _pitch = Mathf.Clamp(_pitch - delta.y * Sentikortasuna, -85f, 85f);
            _burua.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>A13.1: makurtu-txandaka mandoan (○); teklatuan Ctrl eutsi (lehen bezala).</summary>
        private bool _makurtuTxandaka;

        private void Mugitu()
        {
            var sarrera = Vector2.zero;
            bool korrika = false;
            bool jauzi = false;
            if (!_sarreraBlokeatuta && !Hud.JokoMenua.PausanDago)
            {
                // Teklatua kurtsorea blokeatuta dagoenean bakarrik (Kontrolak-ek iragazten du), mandoa beti.
                Vector2 makila = Sarrera.Kontrolak.MugimenduaMandoa();
                sarrera = Vector2.ClampMagnitude(Sarrera.Kontrolak.MugimenduaTeklatua() + makila, 1f);
                if (Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.MakurtuTxandakatu))
                {
                    _makurtuTxandaka = !_makurtuTxandaka;
                }

                _makurtuNahi = Sarrera.Kontrolak.Eutsi(Sarrera.Ekintza.Makurtu) || _makurtuTxandaka;
                korrika = Sarrera.Kontrolak.Eutsi(Sarrera.Ekintza.Korrika) || Sarrera.Kontrolak.KorrikaMandoa(makila);
                jauzi = Sarrera.Kontrolak.Sakatu(Sarrera.Ekintza.Jauzi);
                if (korrika && _makurtuTxandaka && sarrera.sqrMagnitude > 0.04f)
                {
                    // Korrika hastean, txandakako makurtzea uzten da (ohiko portaera mandoetan).
                    _makurtuTxandaka = false;
                }
            }

            if (Hilda)
            {
                sarrera = Vector2.zero;
                korrika = false;
                jauzi = false;
                _makurtuTxandaka = false;
            }

            AltueraEguneratu();
            bool makurtuta = Makurtuta;
            Vector3 norabidea = Vector3.ClampMagnitude(transform.right * sarrera.x + transform.forward * sarrera.y, 1f);
            if (_kontrolagailua.isGrounded)
            {
                _abiaduraY = jauzi && !makurtuta ? JauziAbiadura : -2f;
            }
            else
            {
                _abiaduraY += Grabitatea * Time.deltaTime;
            }

            float lurAbiadura = (makurtuta ? MakurAbiadura : korrika ? KorrikaAbiadura : Abiadura) * Mathf.Clamp01(AbiaduraBiderkatzailea);
            CollisionFlags talkak = _kontrolagailua.Move((norabidea * lurAbiadura + Vector3.up * _abiaduraY) * Time.deltaTime);
            if ((talkak & CollisionFlags.Above) != 0 && _abiaduraY > 0f)
            {
                // Burua jo du: jauzia hor amaitzen da.
                _abiaduraY = 0f;
            }

            if (transform.position.y < ErorketaMuga)
            {
                Debug.LogWarning($"{name}: eszenatik erori da {transform.position} puntuan; hasierara itzuli da.");
                _kontrolagailua.enabled = false;
                transform.SetPositionAndRotation(_hasiera, _hasierakoBiraketa);
                _kontrolagailua.enabled = true;
                _abiaduraY = 0f;
            }
        }

        /// <summary>Altuera pixkanaka aldatzen da, oinak lekuan direla. Gainean zerbait badago, ez da zutitzen, tekla askatuta ere.</summary>
        private void AltueraEguneratu()
        {
            float helburua = _makurtuNahi || (_altuera < Altuera && !ZutikLibre(transform.position)) ? MakurAltuera : Altuera;
            if (Mathf.Approximately(_altuera, helburua))
            {
                return;
            }

            _altuera = Mathf.MoveTowards(_altuera, helburua, AltueraAbiadura * Time.deltaTime);
            _kontrolagailua.height = _altuera;
            _kontrolagailua.center = Vector3.up * (_altuera * 0.5f);
            if (_gorputza != null)
            {
                _gorputza.transform.localPosition = Vector3.up * (_altuera * 0.5f);
                _gorputza.transform.localScale = new Vector3(Erradioa * 2f, _altuera * 0.5f, Erradioa * 2f);
            }

            _burua.localPosition = Vector3.up * (_altuera - BegiTartea);
        }

        /// <summary>Itxura zaharra: talkarik gabeko kapsula. HypJo kargatu ezin denean bakarrik.</summary>
        private void KapsulaSortu()
        {
            GameObject gorputza = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            DestroyImmediate(gorputza.GetComponent<Collider>());
            gorputza.name = "Gorputza";
            gorputza.layer = IgnoreRaycastGeruza;
            gorputza.transform.SetParent(transform, false);
            gorputza.transform.localPosition = Vector3.up * (Altuera * 0.5f);
            gorputza.transform.localScale = new Vector3(Erradioa * 2f, Altuera * 0.5f, Erradioa * 2f);
            _gorputza = gorputza.GetComponent<Renderer>();
        }

        private void KameraModuaEzarri(bool hirugarrena)
        {
            _hirugarrena = hirugarrena;
            if (_gorputza != null)
            {
                _gorputza.enabled = hirugarrena;
            }

            if (_bisuala != null)
            {
                _bisuala.KameraHurbil(false);
                _bisuala.PertsonaModua(hirugarrena);
            }

            if (!hirugarrena)
            {
                // Lehen pertsona: kamera kapsularen barruan dago, beraz ezin du hormarik zeharkatu.
                _kamera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        private static void KurtsoreaBlokeatu(bool blokeatu)
        {
            Cursor.lockState = blokeatu ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !blokeatu;
        }
    }
}
