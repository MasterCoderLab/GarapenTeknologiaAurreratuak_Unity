using System;
using System.Linq;
using Eclipse.Inbentarioak;
using Eclipse.Jokalaria;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.Borroka
{
    /// <summary>Azken tiroaren emaitza (HUD, probak eta, geroago, estatistikak).</summary>
    public readonly struct TiroInfo
    {
        public TiroInfo(Vector3 inpaktua, IKalteHartzailea jo, KalteZona zona, bool oztopatuta, Collider kolisioa)
        {
            Inpaktua = inpaktua;
            Jo = jo;
            Zona = zona;
            Oztopatuta = oztopatuta;
            Kolisioa = kolisioa;
        }

        public Vector3 Inpaktua { get; }

        /// <summary>Kaltea jaso duena, edo null (horma edo hutsunea).</summary>
        public IKalteHartzailea Jo { get; }

        public KalteZona Zona { get; }

        /// <summary>Erretikulak zerbait jotzen zuen, baina muturretik ez zegoen bide librerik (horma hurbil batek gelditu du).</summary>
        public bool Oztopatuta { get; }

        public Collider Kolisioa { get; }
    }

    /// <summary>A9: jokalariaren armak, inbentarioko bizkor-sarbideen ordenan (1 EMP pistola, 2 fusila).</summary>
    public enum ArmaMota
    {
        Emp = 0,
        Fusila = 1,

        /// <summary>A11: katana (gorputzez gorputzeko borroka). HypJo-k beti darama, bizkarreko zorroan.</summary>
        Katana = 2,
    }

    /// <summary>
    /// Jokalariaren armak (ArmaLogika-ren egokitzailea): EMP pistola (A3-A8) eta, A9-tik, fusila (Sci-Fi AK, CC BY). Sarrera: eskuineko botoia
    /// apuntatu, ezkerrekoa tiro (fusila automatikoa: sakatuta eutsi), R birkargatu, 1 / 2 / Q / gurpila arma aldatu (mandoan RB edo gurutzea →).
    /// Tiroa erretikulatik (kameraren erdigunetik) kalkulatzen da, eta muturretik inpakturako lerroa egiaztatzen da: hormen ondoan ez dago
    /// tirorik horma zeharkatzen duenik. Bi armek kalte-bide bera dute (IKalteHartzailea): NPC-ek jokalariaren erasoa bezala jasotzen dute.
    /// Armak inbentarioan daude (GameSession); fusilaren munizioa misio batetik bestera saioan gordetzen da.
    /// </summary>
    public sealed class JokalariArma : MonoBehaviour
    {
        /// <summary>A6: EMP pistola v2 (HypJo-ren paleta). Ez badago, aurrekoa (babeskopia) kargatzen da.</summary>
        public const string PistolaBidea = "Borroka/PF_EmpPistola_v2";

        /// <summary>Aurreko pistola (A3): babeskopia gisa gordetzen da.</summary>
        public const string PistolaBideaZaharra = "Borroka/PF_EmpPistola";

        /// <summary>A9: jokalariaren fusila (FusilaTresna).</summary>
        public const string FusilBidea = "Borroka/PF_Fusila_Jokalaria";

        /// <summary>A9: fusilaren bala bakoitzaren kaltea (0,11 s-ko kadentzia: ~118 kalte/s; EMP-ak ~83).</summary>
        public const float FusilKaltea = 13f;

        private const string Marka = "ECL_BORROKA";
        private const float Irismena = 80f;
        private const float OinarriKaltea = 25f;
        private const float ZarataErradioa = 25f;
        private const float FusilZarata = 32f;
        private const int ArmaGeruza = 1;
        private const float AldaketaDenbora = 0.35f;

        /// <summary>Apuntatzean kamera: sorbaldatik hurbilago.</summary>
        public static readonly Vector3 ApuntuDesplazamendua = new Vector3(0.6f, 0.05f, -1.3f);

        private static readonly int ApuntatzenId = Animator.StringToHash("Apuntatzen");
        private static readonly int ApuntuPitchId = Animator.StringToHash("ApuntuPitch");
        private static readonly int TiroId = Animator.StringToHash("Tiro");
        private static readonly int BirkargaId = Animator.StringToHash("Birkarga");

        private EsploratzaileKontrola _kontrola;
        private JokalariBizitza _bizitza;
        private BorrokaHud _hud;
        private EmpPistolaBisuala _pistola;
        private EmpPistolaBisuala _fusila;
        private JokalariFusilIK _fusilIK;
        private JokalariKatana _katana;
        private Animator _an;
        private Transform _eskua;
        private Transform _besaurrea;
        private Transform _bularra;
        private Vector3 _azkenApuntua;
        private float _aldaketaAmaiera;

        /// <summary>Heldulekua ukabilaren erdian: eskumuturretik besaurrearen norabidean (m). Kapturekin doitua.</summary>
        private const float HelduDistantzia = 0.075f;

        /// <summary>EMP pistolaren logika (A3-tik; probek eta gordeketak izen honekin erabiltzen dute).</summary>
        public ArmaLogika Logika { get; } = new ArmaLogika();

        /// <summary>A9: fusilaren logika: 30 balako kargadorea, automatikoa, larrialdiko kargarik gabe.</summary>
        public ArmaLogika FusilLogika { get; } = new ArmaLogika(kargadorea: GameSession.FusilKargadoreHasiera, erreserba: GameSession.FusilErreserbaHasiera,
            erreserbaGehienez: 180, kadentzia: 0.11f, birkargaDenbora: 2.2f, larrialdiKarga: false);

        public ArmaMota Aktiboa { get; private set; } = ArmaMota.Emp;

        public bool FusilaDu { get; private set; }

        /// <summary>A11: katana (null: aurrefabrikaturik gabe).</summary>
        public JokalariKatana KatanaOsagaia => _katana;

        public bool KatanaDu => _katana != null;

        /// <summary>Esku artean dagoen armaren logika (HUD-a, robotak).</summary>
        public ArmaLogika UnekoLogika => Aktiboa == ArmaMota.Fusila ? FusilLogika : Logika;

        public bool Apuntatzen { get; private set; }

        public EmpPistolaBisuala Pistola => _pistola;

        /// <summary>A9: fusilaren eredua eta efektuak (EMP pistolaren osagai bisual bera).</summary>
        public EmpPistolaBisuala Fusila => _fusila;

        /// <summary>A9: fusilaren ezkerreko eskuaren euskarria, fusilaren espazioan (IK-a).</summary>
        public Vector3 FusilEskuEzkerra { get; private set; } = new Vector3(0f, 0.06f, 0.41f);

        /// <summary>A9: arma aldatzen ari da (tiro egin gabe).</summary>
        public bool Aldatzen => Time.time < _aldaketaAmaiera;

        /// <summary>A9: azken tiroaren unea (Time.time): fusila apuntatu gabe ere tiroaren norabidean altxatzeko.</summary>
        public float AzkenTiroDenbora { get; private set; } = float.NegativeInfinity;

        public TiroInfo AzkenTiroa { get; private set; }

        public event Action<TiroInfo> TiroEginda;

        /// <summary>Jokalariari arma eta bizitza gehitu (proba-eszena; misioetan, Ion-ek onartu ondoren).</summary>
        public static JokalariArma Gehitu(EsploratzaileKontrola kontrola, bool berpiztuAutomatikoki)
        {
            BorrokaHud hud = BorrokaHud.Sortu();
            var bizitza = kontrola.gameObject.AddComponent<JokalariBizitza>();
            bizitza.Konfiguratu(kontrola, hud);
            bizitza.BerpiztuAutomatikoki = berpiztuAutomatikoki;
            var arma = kontrola.gameObject.AddComponent<JokalariArma>();
            arma.Konfiguratu(kontrola, bizitza, hud);
            Efektuak.JokalariArgia.Gehitu(kontrola);
            // A11: oinatsak (zoru metalikoa) eta lurreratzea.
            Jokalaria.OinatsSoinuak.Gehitu(kontrola);
            // A11 (28/11): kapa eta txanoa erretiratuta (Ion-en erabaki artistikoa). JokalariKapa eta haren baliabideak babeskopia gisa
            // gordetzen dira, baina jokoan ez dira gehitzen.
            return arma;
        }

        private void Konfiguratu(EsploratzaileKontrola kontrola, JokalariBizitza bizitza, BorrokaHud hud)
        {
            _kontrola = kontrola;
            _bizitza = bizitza;
            _hud = hud;
            JokalariBisuala bisuala = kontrola.Bisuala;
            _an = bisuala != null ? bisuala.Animatzailea : null;
            Transform eskua = _an != null ? _an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            _eskua = eskua;
            _besaurrea = _an != null ? _an.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
            _bularra = _an != null ? _an.GetBoneTransform(HumanBodyBones.UpperChest) ?? _an.GetBoneTransform(HumanBodyBones.Chest) : null;
            GameObject pistola = Resources.Load<GameObject>(PistolaBidea);
            if (pistola == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA Ez dago Resources/{PistolaBidea}: aurreko pistola erabiltzen da ({PistolaBideaZaharra}).");
                pistola = Resources.Load<GameObject>(PistolaBideaZaharra);
            }

            PistolaEreduaJarri(pistola);

            if (_an != null)
            {
                _an.SetLayerWeight(ArmaGeruza, 1f);
                _fusilIK = _an.gameObject.AddComponent<JokalariFusilIK>();
                _fusilIK.Konfiguratu(this, _an);
            }

            // A9: armak inbentarioan: EMP-a 1. ranuran beti; fusila, saioan badago (aurreko misioan lortua), bere munizioarekin.
            GameSession saioa = GameManager.Saioa;
            if (!saioa.Inbentarioa.Badago(ElementuDatuak.EmpPistolaId))
            {
                saioa.Inbentarioa.Gehitu(ElementuDatuak.EmpPistola);
            }

            if (saioa.Inbentarioa.Badago(ElementuDatuak.FusilaId) && FusilaJarri())
            {
                FusilLogika.EgoeraEzarri(saioa.FusilKargadorea, saioa.FusilErreserba);
            }

            // A11: katana (3. arma), HypJo-ren arma pertsonala: beti dago, bizkarreko zorroan.
            _katana = JokalariKatana.Gehitu(this, kontrola, _an);
            if (_katana != null)
            {
                if (_an != null)
                {
                    _an.gameObject.AddComponent<JokalariKatanaIK>().Konfiguratu(_katana, this, _an);
                }

                if (!saioa.Inbentarioa.Badago(ElementuDatuak.KatanaId))
                {
                    saioa.Inbentarioa.Gehitu(ElementuDatuak.Katana);
                }
            }

            BizkorraHautatu(ArmaMota.Emp);
            Debug.Log($"{Marka}_ARMA_OK EMP pistola: {Logika.Kargadorean}/{Logika.Erreserba}, eredua {_pistola != null}; fusila {FusilaDu}"
                      + (FusilaDu ? $" {FusilLogika.Kargadorean}/{FusilLogika.Erreserba}" : string.Empty));
        }

        /// <summary>
        /// Pistolaren eredua jarri edo ordezkatu (eskuineko eskuko "Arma_Eskuina" aingura): aurrekoa ezabatzen da eta arma-logika ez da aldatzen.
        /// Probetan eta etorkizuneko ereduentzat (A5: EMP v2). Aurrefabrikatuak EmpPistolaBisuala behar du. False: ezin izan da jarri.
        /// </summary>
        public bool PistolaEreduaJarri(GameObject aurrefab)
        {
            Transform aingura = _eskua != null ? _eskua.Find("Arma_Eskuina") : null;
            if (aingura == null || aurrefab == null || aurrefab.GetComponent<EmpPistolaBisuala>() == null)
            {
                Debug.LogWarning($"{Marka}_ARMA_ERROR Pistolaren eredua ez da jarri (aingura {aingura != null}, aurrefab {aurrefab != null}): tiroak kameratik.");
                return false;
            }

            if (_pistola != null)
            {
                // Destroy fotogramaren amaieran gertatzen da: lehenago askatu, errendatzaileen zerrendan ager ez dadin.
                _pistola.transform.SetParent(null, false);
                _pistola.gameObject.SetActive(false);
                Destroy(_pistola.gameObject);
            }

            GameObject pistola = Instantiate(aurrefab, aingura, false);
            pistola.name = aurrefab.name;
            GeruzaEzarri(pistola);
            _pistola = pistola.GetComponent<EmpPistolaBisuala>();
            _kontrola.Bisuala?.ErrendatzaileakEguneratu();
            return true;
        }

        private void GeruzaEzarri(GameObject o)
        {
            foreach (Transform t in o.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = _kontrola.gameObject.layer;
            }
        }

        /// <summary>A9: fusilaren eredua sortu (bizkarrean, hautatu arte). False: ez dago aurrefabrikaturik edo eredu bisualik.</summary>
        private bool FusilaJarri()
        {
            if (FusilaDu)
            {
                return true;
            }

            GameObject aurrefab = Resources.Load<GameObject>(FusilBidea);
            Transform gurasoa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            if (aurrefab == null || aurrefab.GetComponent<EmpPistolaBisuala>() == null)
            {
                Debug.LogWarning($"{Marka}_ARMA_ERROR Ez dago Resources/{FusilBidea} (FusilaTresna aplikatu): fusilik gabe.");
                return false;
            }

            GameObject fusila = Instantiate(aurrefab, gurasoa, false);
            fusila.name = aurrefab.name;
            GeruzaEzarri(fusila);
            _fusila = fusila.GetComponent<EmpPistolaBisuala>();
            Transform euskarria = fusila.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EskuEzkerra");
            if (euskarria != null)
            {
                FusilEskuEzkerra = fusila.transform.InverseTransformPoint(euskarria.position);
            }

            FusilaDu = true;
            _kontrola.Bisuala?.ErrendatzaileakEguneratu();
            return true;
        }

        /// <summary>A9: fusila lortu (armategiko bilketa edo partida gordea): inbentarioko 2. ranuran eta, aukeran, eskura. False: lehendik zuen edo ezin da sortu.</summary>
        public bool FusilaLortu(bool hautatu = true)
        {
            if (FusilaDu || !FusilaJarri())
            {
                return false;
            }

            Inbentarioa inbentarioa = GameManager.Saioa.Inbentarioa;
            if (!inbentarioa.Badago(ElementuDatuak.FusilaId))
            {
                inbentarioa.Gehitu(ElementuDatuak.Fusila);
            }

            if (hautatu)
            {
                ArmaAldatu(ArmaMota.Fusila);
            }

            Debug.Log($"{Marka}_FUSILA_LORTUTA {FusilLogika.Kargadorean}/{FusilLogika.Erreserba}");
            return true;
        }

        /// <summary>A9: arma aldatu (fusila ez badu, ez). False: jada esku artean edo ez dauka.</summary>
        public bool ArmaAldatu(ArmaMota mota)
        {
            if (mota == Aktiboa)
            {
                return false;
            }

            if (mota == ArmaMota.Katana && !KatanaDu)
            {
                return false;
            }

            if (mota == ArmaMota.Fusila && !FusilaDu)
            {
                BorrokaHud.MezuaErakutsi("FUSILA: OINDIK EZ DUZU (ENERGIA-SEKTOREKO ARMATEGIA)", new Color(0.6f, 0.7f, 0.76f));
                return false;
            }

            // A11: katana gorde edo atera; katanarekin ez dago apuntatzerik.
            if (Aktiboa == ArmaMota.Katana)
            {
                _katana.Gorde();
            }

            Aktiboa = mota;
            _aldaketaAmaiera = Time.time + AldaketaDenbora;
            // A11 audioa v2: arma-aldaketa (oihala + kliska).
            if (Jokoa.SoinuLaguntzailea.V2)
            {
                Jokoa.SoinuLaguntzailea.Jo2D(Jokoa.SoinuLaguntzailea.V2Karpeta + "Armak/Arma_Aldaketa", 0.5f, UnityEngine.Random.Range(0.95f, 1.05f));
            }
            BizkorraHautatu(mota);
            if (mota == ArmaMota.Katana)
            {
                Apuntatu(false);
                _katana.Atera();
            }

            Bisuala(mota)?.Hutsik();
            Debug.Log($"{Marka}_ARMA_ALDATUTA {mota} {UnekoLogika.Kargadorean}/{UnekoLogika.Erreserba}");
            return true;
        }

        /// <summary>Q / gurpila: hurrengo arma erabilgarria (EMP → fusila → katana → EMP).</summary>
        private void Txandakatu()
        {
            if (Aldatzen)
            {
                return;
            }

            ArmaMota hurrengoa = Aktiboa;
            for (int i = 0; i < 3; i++)
            {
                hurrengoa = (ArmaMota)(((int)hurrengoa + 1) % 3);
                if (hurrengoa == ArmaMota.Emp || (hurrengoa == ArmaMota.Fusila && FusilaDu) || (hurrengoa == ArmaMota.Katana && KatanaDu))
                {
                    break;
                }
            }

            if (hurrengoa != Aktiboa)
            {
                ArmaAldatu(hurrengoa);
            }
        }

        /// <summary>A11: bizkor-sarbidea armaren elementutik (ranura ez dago ordenaren menpe: katana fusila baino lehen sar daiteke).</summary>
        private static void BizkorraHautatu(ArmaMota mota)
        {
            string id = mota == ArmaMota.Fusila ? ElementuDatuak.FusilaId : mota == ArmaMota.Katana ? ElementuDatuak.KatanaId : ElementuDatuak.EmpPistolaId;
            Inbentarioa inbentarioa = GameManager.Saioa.Inbentarioa;
            for (int i = 0; i < inbentarioa.Bizkorrak.Count; i++)
            {
                if (!inbentarioa.Bizkorrak[i].Hutsik && inbentarioa.Bizkorrak[i].Elementua.Id == id)
                {
                    inbentarioa.BizkorraHautatu(i);
                    return;
                }
            }
        }

        /// <summary>A11: katanaren kolpea (JokalariKatana-tik): HUD-eko markatzailea eta inguruko etsaiak adi (zarata txikia).</summary>
        public void KatanaKolpea(IKalteHartzailea hartzailea)
        {
            if (_hud != null && hartzailea != null)
            {
                _hud.Jo(!hartzailea.Bizirik);
            }

            foreach (Etsaia etsaia in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
            {
                if (Vector3.Distance(etsaia.transform.position, transform.position) <= 7f)
                {
                    etsaia.Entzun(transform.position);
                }
            }
        }

        private EmpPistolaBisuala Bisuala(ArmaMota mota) => mota == ArmaMota.Fusila ? _fusila : mota == ArmaMota.Katana ? null : _pistola;

        private void Update()
        {
            Logika.Eguneratu(Time.time);
            FusilLogika.Eguneratu(Time.time);
            Mouse sagua = Mouse.current;
            Keyboard teklatua = Keyboard.current;
            Gamepad mandoa = Gamepad.current;
            bool katanaEguneratuta = false;
            bool jokoan = _kontrola != null && _kontrola.enabled && !_kontrola.SarreraBlokeatuta && !Hud.JokoMenua.PausanDago && (_bizitza == null || _bizitza.Bizirik)
                          && !Narratiba.NarratibaKudeatzailea.BerriTxikiItxita;
            bool sagua1 = jokoan && Cursor.lockState == CursorLockMode.Locked && sagua != null && teklatua != null;
            bool mando1 = jokoan && mandoa != null;
            if (sagua1 || mando1)
            {
                // A9: arma-aldaketa: 1 / 2, Q edo gurpila; mandoan RB edo gurutzea →.
                if (sagua1 && teklatua.digit1Key.wasPressedThisFrame)
                {
                    ArmaAldatu(ArmaMota.Emp);
                }
                else if (sagua1 && teklatua.digit2Key.wasPressedThisFrame)
                {
                    ArmaAldatu(ArmaMota.Fusila);
                }
                else if (sagua1 && teklatua.digit3Key.wasPressedThisFrame)
                {
                    ArmaAldatu(ArmaMota.Katana);
                }
                else if ((sagua1 && (teklatua.qKey.wasPressedThisFrame || Mathf.Abs(sagua.scroll.ReadValue().y) > 0.1f))
                         || (mando1 && (mandoa.rightShoulder.wasPressedThisFrame || mandoa.dpad.right.wasPressedThisFrame)))
                {
                    Txandakatu();
                }

                // A11: katana: ezkerreko botoia / RT: ukitu = eraso arina (konboa), eutsi = karga eta eraso astuna.
                if (Aktiboa == ArmaMota.Katana && _katana != null)
                {
                    Apuntatu(false);
                    bool kSakatu = (sagua1 && sagua.leftButton.wasPressedThisFrame) || (mando1 && mandoa.rightTrigger.wasPressedThisFrame);
                    bool kEutsi = (sagua1 && sagua.leftButton.isPressed) || (mando1 && mandoa.rightTrigger.ReadValue() > 0.5f);
                    bool kAskatu = (sagua1 && sagua.leftButton.wasReleasedThisFrame) || (mando1 && mandoa.rightTrigger.wasReleasedThisFrame);
                    // A12.1: blokeoa: eskuineko botoia / LT (katanarekin ez dago apuntatzerik; su-armekin apuntatzen jarraitzen du).
                    bool kBlokeoa = (sagua1 && sagua.rightButton.isPressed) || (mando1 && mandoa.leftTrigger.ReadValue() > 0.5f);
                    if (_katana.Logika.Egoera == KatanaEgoera.Gordeta && !Aldatzen)
                    {
                        _katana.Atera();
                    }

                    _katana.Eguneratu(kSakatu, kEutsi, kAskatu, kBlokeoa);
                    katanaEguneratuta = true;
                }
                else
                {
                    // A7: sagua edo mandoa (LT apuntatu, RT tiro, X birkargatu).
                    bool apuntatu = (sagua1 && sagua.rightButton.isPressed) || (mando1 && mandoa.leftTrigger.ReadValue() > 0.5f);
                    Apuntatu(apuntatu);
                    bool sakatuta = (sagua1 && sagua.leftButton.wasPressedThisFrame) || (mando1 && mandoa.rightTrigger.wasPressedThisFrame);
                    bool eutsita = (sagua1 && sagua.leftButton.isPressed) || (mando1 && mandoa.rightTrigger.ReadValue() > 0.5f);
                    if (sakatuta || (Aktiboa == ArmaMota.Fusila && eutsita))
                    {
                        TiroEgin(sakatuta);
                    }

                    if ((sagua1 && teklatua.rKey.wasPressedThisFrame) || (mando1 && mandoa.buttonWest.wasPressedThisFrame))
                    {
                        Birkargatu();
                    }
                }
            }
            else if (_bizitza != null && !_bizitza.Bizirik)
            {
                Apuntatu(false);
                if (_katana != null && _katana.Logika.Egoera != KatanaEgoera.Gordeta)
                {
                    _katana.Berrezarri();
                }
            }

            // A11: katana ez aktibo (edo sarrerarik gabe): logika eta pisuak aurrera (gordetzea amaitu, geruzak itzali).
            if (_katana != null && !katanaEguneratuta)
            {
                _katana.Eguneratu(false, false, false, false);
            }

            if (_an != null && _kontrola != null)
            {
                _an.SetBool(ApuntatzenId, Apuntatzen);
                _an.SetFloat(ApuntuPitchId, _kontrola.BegiradaPitch, 0.08f, Time.deltaTime);
            }

            if (FusilaDu)
            {
                GameSession saioa = GameManager.Saioa;
                saioa.FusilKargadorea = FusilLogika.Kargadorean;
                saioa.FusilErreserba = FusilLogika.Erreserba;
            }

            if (_hud != null)
            {
                _hud.ErretikulaIkusgai(_kontrola == null || (!_kontrola.SarreraBlokeatuta && !Hud.JokoMenua.PausanDago));
                _hud.ArmaEzarri(Aktiboa, FusilaDu);
                _hud.Eguneratu(Aktiboa == ArmaMota.Katana ? null : UnekoLogika, _bizitza != null ? _bizitza.Logika : null, Apuntatzen);
                if (Aktiboa == ArmaMota.Katana && _katana != null)
                {
                    _hud.KatanaDefentsa(_katana.Defentsa, _katana.KontraEskuragarri);
                }

            }
        }

        private void LateUpdate()
        {
            if (_eskua == null || _besaurrea == null)
            {
                return;
            }

            // A9: esku artekoa ez dena: pistola gordeta (ezkutatuta), fusila bizkarrean.
            if (_pistola != null && _pistola.gameObject.activeSelf != (Aktiboa == ArmaMota.Emp))
            {
                _pistola.gameObject.SetActive(Aktiboa == ArmaMota.Emp);
            }

            if (_fusila != null)
            {
                if (Aktiboa == ArmaMota.Fusila && _fusilIK != null && _fusilIK.PoseaPrest)
                {
                    _fusila.transform.SetPositionAndRotation(_fusilIK.Posea.position, _fusilIK.Posea.rotation);
                }
                else
                {
                    FusilaBizkarrean();
                }
            }

            _fusilIK?.HezurrakGorde();
            if (_pistola == null || Aktiboa != ArmaMota.Emp)
            {
                return;
            }

            // Pose hezurretatik (Mixamo-ren ardatz lokalen menpe egon gabe): heldulekua ukabilean, kanoia besaurrearen norabidean;
            // apuntatzean, erretikularen puntura (tiroaren lerroa eta eredua bat datoz).
            Vector3 besoa = (_eskua.position - _besaurrea.position).normalized;
            Vector3 heldulekua = _eskua.position + besoa * HelduDistantzia;
            Vector3 aurrera = besoa;
            if (Apuntatzen)
            {
                Vector3 norabidea = ApuntuPuntua() - heldulekua;
                if (norabidea.sqrMagnitude > 0.01f)
                {
                    aurrera = norabidea.normalized;
                }
            }

            Vector3 gora = Vector3.ProjectOnPlane(Vector3.up, aurrera);
            _pistola.transform.SetPositionAndRotation(heldulekua, Quaternion.LookRotation(aurrera, gora.sqrMagnitude > 1e-4f ? gora : Vector3.forward));
        }

        /// <summary>A9: fusila bizkarrean, diagonalean (kanoia goian eta eskuinean), alboa bizkarraren kontra.</summary>
        private void FusilaBizkarrean()
        {
            Transform erroa = _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            Vector3 aurrera = erroa.forward;
            // A11: katana eskuineko sorbaldaren gainean dago: fusila beste diagonalean (kanoia ezkerrean) eta zorroaren kanpoaldean.
            Vector3 kanoia = (erroa.up * 0.92f + erroa.right * (KatanaDu ? -0.4f : 0.4f)).normalized;
            Vector3 erdia = (_bularra != null ? _bularra.position : erroa.position + Vector3.up * 1.35f) - aurrera * (KatanaDu ? 0.24f : 0.19f) - erroa.up * 0.05f;
            // Heldulekutik erdira ~0,19 m kanoiaren norabidean (muturra +0,62, kulata −0,25).
            _fusila.transform.SetPositionAndRotation(erdia - kanoia * 0.19f, Quaternion.LookRotation(kanoia, Vector3.Cross(kanoia, -aurrera)));
        }

        /// <summary>A12.1: parada zehatza: HUD-eko distira zian laburra.</summary>
        public void ParadaHud() => _hud?.ParadaDistira();

        public void Apuntatu(bool apuntatu)
        {
            if (Apuntatzen == apuntatu || _kontrola == null || (apuntatu && Aktiboa == ArmaMota.Katana))
            {
                return;
            }

            Apuntatzen = apuntatu;
            if (_kontrola.Bisuala != null)
            {
                _kontrola.Bisuala.Modua = apuntatu ? OrientazioModua.Kamera : OrientazioModua.Mugimendua;
            }

            _kontrola.KameraDesplazamendua = apuntatu ? ApuntuDesplazamendua : EsploratzaileKontrola.SorbaldaLehenetsia;
        }

        public bool Birkargatu()
        {
            if (Aldatzen || Aktiboa == ArmaMota.Katana || !UnekoLogika.BirkargaHasi(Time.time))
            {
                return false;
            }

            if (_an != null)
            {
                _an.SetTrigger(BirkargaId);
            }

            Bisuala(Aktiboa)?.Birkarga();
            return true;
        }

        /// <summary>Tiro bat esku artekoarekin. <paramref name="sakatuta"/>: botoia fotograma honetan sakatu da (fusil automatikoan, eutsita: false).</summary>
        public TiroEmaitza TiroEgin(bool sakatuta = true)
        {
            if (Aldatzen || Aktiboa == ArmaMota.Katana)
            {
                return TiroEmaitza.Itxaron;
            }

            bool fusila = Aktiboa == ArmaMota.Fusila;
            ArmaLogika logika = UnekoLogika;
            EmpPistolaBisuala bisuala = Bisuala(Aktiboa);
            TiroEmaitza emaitza = logika.Tiro(Time.time);
            if (emaitza == TiroEmaitza.Hutsik)
            {
                if (sakatuta && bisuala != null)
                {
                    bisuala.Hutsik();
                }

                // A9: fusila hutsik eta erreserba badago, birkarga automatikoa.
                if (fusila && logika.Erreserba > 0)
                {
                    Birkargatu();
                }
            }

            if (emaitza == TiroEmaitza.Tiro)
            {
                AzkenTiroDenbora = Time.time;
                Jaurtiketa(fusila ? FusilKaltea : OinarriKaltea, fusila ? (Apuntatzen ? 0.4f : 1.5f) : 0f, fusila ? FusilZarata : ZarataErradioa, !fusila);
                // A7: atzerakada (kamera gora apur bat, berez berreskuratzen da): armaren pisua. Fusilean txikiagoa, baina maizago.
                _kontrola?.Atzerakada(fusila ? (Apuntatzen ? 0.3f : 0.5f) : (Apuntatzen ? 0.9f : 1.5f));
                if (fusila)
                {
                    _fusilIK?.Atzerakada();
                }
            }

            return emaitza;
        }

        /// <summary>Erretikulak jotzen duen puntua: trigger-ak eta jokalaria baztertuta (kalte-zonak izan ezik). A9: sakabanaketa (gradutan).</summary>
        private bool ErretikulaJo(out RaycastHit jo, float sakabanaketa = 0f)
        {
            Camera kamera = _kontrola.Kamera;
            Ray izpia = kamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (sakabanaketa > 0f)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle * sakabanaketa;
                izpia.direction = Quaternion.AngleAxis(r.x, kamera.transform.up) * Quaternion.AngleAxis(r.y, kamera.transform.right) * izpia.direction;
            }

            RaycastHit[] guztiak = Physics.RaycastAll(izpia, Irismena, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(guztiak, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in guztiak)
            {
                if (!h.collider.isTrigger)
                {
                    jo = h;
                    return true;
                }

                var zona = h.collider.GetComponent<KalteZonaKolisioa>();
                if (zona != null && zona.Jabea != null && zona.Jabea.Bizirik)
                {
                    jo = h;
                    return true;
                }
            }

            jo = default;
            return false;
        }

        /// <summary>Erretikularen puntua (apuntatzean armak hara begiratzen du; A9: fusilaren IK-ak ere erabiltzen du).</summary>
        public Vector3 ApuntuPuntua()
        {
            if (_kontrola == null || _kontrola.Kamera == null)
            {
                return transform.position + transform.forward * Irismena;
            }

            if (ErretikulaJo(out RaycastHit jo))
            {
                _azkenApuntua = jo.point;
            }
            else
            {
                Transform k = _kontrola.Kamera.transform;
                _azkenApuntua = k.position + k.forward * Irismena;
            }

            return _azkenApuntua;
        }

        private void Jaurtiketa(float kaltea, float sakabanaketa, float zarata, bool animazioa)
        {
            Transform k = _kontrola.Kamera.transform;
            EmpPistolaBisuala bisuala = Bisuala(Aktiboa);
            Vector3 mutura = bisuala != null ? bisuala.Mutura.position : k.position;
            bool baDu = ErretikulaJo(out RaycastHit jo, sakabanaketa);
            Vector3 helburua = baDu ? jo.point : k.position + k.forward * Irismena;
            Vector3 normala = baDu ? jo.normal : -k.forward;
            Collider kolisioa = baDu ? jo.collider : null;

            // Bularretik muturrera eta muturretik helburura bide librea? (Muturra horma baten barruan badago, izpi batek ez du
            // detektatzen hasten den kolisioa: horregatik bularretik ere egiaztatzen da.) Horma batek gelditzen badu, han jotzen du.
            bool oztopatuta = false;
            Vector3 bularra = transform.position + Vector3.up * 1.4f;
            foreach ((Vector3 a, Vector3 b) in new[] { (bularra, mutura), (mutura, helburua) })
            {
                Vector3 lerroa = b - a;
                if (Physics.Raycast(a, lerroa.normalized, out RaycastHit oztopoa, Mathf.Max(0f, lerroa.magnitude - 0.05f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    oztopatuta = true;
                    helburua = oztopoa.point;
                    normala = oztopoa.normal;
                    kolisioa = oztopoa.collider;
                    break;
                }
            }

            IKalteHartzailea hartzailea = null;
            KalteZona zona = KalteZona.Enborra;
            if (!oztopatuta && kolisioa != null)
            {
                var zonaKolisioa = kolisioa.GetComponent<KalteZonaKolisioa>();
                if (zonaKolisioa != null && zonaKolisioa.Jabea != null)
                {
                    hartzailea = zonaKolisioa.Jabea;
                    zona = zonaKolisioa.Zona;
                    hartzailea.KalteaJaso(new KalteInfo(zona, kaltea * (hartzailea is Etsaia familia ? familia.TiroBiderkatzailea : 1f), helburua, (helburua - mutura).normalized));
                    if (_hud != null)
                    {
                        _hud.Jo(!hartzailea.Bizirik);
                    }
                }
            }

            if (bisuala != null)
            {
                bisuala.Tiroa(helburua, normala, hartzailea != null);
            }

            if (_an != null && animazioa)
            {
                _an.SetTrigger(TiroId);
            }

            foreach (Etsaia etsaia in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
            {
                if (Vector3.Distance(etsaia.transform.position, transform.position) <= zarata)
                {
                    etsaia.Entzun(transform.position);
                }
            }

            AzkenTiroa = new TiroInfo(helburua, hartzailea, zona, oztopatuta, kolisioa);
            TiroEginda?.Invoke(AzkenTiroa);
        }
    }
}
