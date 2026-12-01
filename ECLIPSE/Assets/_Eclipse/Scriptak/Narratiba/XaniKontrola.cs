using System.Collections;
using Eclipse.Borroka;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14.2: XANI (irakasle fikziozkoa, parodia) M3-ko iparraldeko kontrol gelan. Portaera:
    /// 1. Zain, labana eskuan. HypJo ikusten duenean (≤ 11 m, hormarik gabe) mantso hurbiltzen da, marmarka; gertu (2,2 m) elkarrizketa hasten du.
    /// 2. Topaketaren ondoren ("xani_proba"): bere lekura itzuli, terminalaren ondoan, eta jokalariari begira geratzen da.
    /// 3. Proba gainditzean ("xani_etsai", IrakasleEtsaia): eraldaketan labana utzi eta aizkora hartzen du; etsaia agertzean, aizkora eskuan,
    ///    abisua (XaniAizkora) eta bizitza-barra. Garaitzean "xani_garaituta" (protokoloaren terminala askatzen da).
    /// Partida gordea: garaituta badago, ez da agertzen; eraldatuta baina garaitu gabe, berriro eraldatzen da (borroka berriz).
    /// Atrezzoa eskuan: ukabila hatzen hezurretatik kalkulatuta (edozein eskeleto humanoidetan).
    /// </summary>
    [RequireComponent(typeof(NpcElkarrizketa))]
    public sealed class XaniKontrola : MonoBehaviour
    {
        public const string EzagutuaBandera = "xani_ezagutua";
        public const string GaraituaBandera = "xani_garaituta";
        public const string LabanaBidea = "Narratiba/Xani/PF_Xani_Labana";
        public const string AizkoraBidea = "Narratiba/Xani/PF_Xani_Aizkora";
        public const string MarmarraBidea = "Audioa/A14/Xani/Xani_Marmarra";
        private const string Marka = "ECL_XANI";
        private static readonly int AbiaduraId = Animator.StringToHash("Abiadura");
        private static readonly int HartuId = Animator.StringToHash("Eraldatu_Hartu");
        private static readonly int ZainId = Animator.StringToHash("Eraldatu_Zain");

        [SerializeField] private float _ikusDistantzia = 11f;
        [SerializeField] private float _elkarrizketaDistantzia = 2.2f;
        [SerializeField] private float _abiadura = 1.15f;

        private NpcElkarrizketa _elk;
        private IrakasleEtsaia _eraldaketa;
        private Animator _an;
        private NavMeshAgent _agentea;
        private GameObject _labana;
        private GameObject _aizkoraNpc;
        private AudioSource _marmarra;
        private EsploratzaileKontrola _jokalaria;
        private Vector3 _postua;
        private bool _prest;
        private bool _hurbiltzen;
        private bool _aizkoraHartuta;
        private float _hurrengoBidea;

        public NpcElkarrizketa Elkarrizketa => _elk;

        public bool Hurbiltzen => _hurbiltzen;

        public bool LabanaEskuan => _labana != null && _labana.activeInHierarchy;

        public bool AizkoraEskuan => _aizkoraHartuta;

        public Etsaia Etsaia => _eraldaketa != null ? _eraldaketa.Etsaia : null;

        public XaniAizkora Aizkora { get; private set; }

        private void Awake()
        {
            _elk = GetComponent<NpcElkarrizketa>();
            _eraldaketa = GetComponent<IrakasleEtsaia>();
            if (_eraldaketa != null)
            {
                _eraldaketa.EtsaiaSortuta += EtsaiaSortuta;
            }
        }

        private void OnDestroy()
        {
            if (_eraldaketa != null)
            {
                _eraldaketa.EtsaiaSortuta -= EtsaiaSortuta;
            }
        }

        private IEnumerator Start()
        {
            // NarratibaMisioKargatzailea-k NpcItxura Instantiate ondoren aplikatzen du: fotograma bat itxaron, eskeleto berriarekin lan egiteko.
            yield return null;
            NarratibaEgoera egoera = NarratibaKudeatzailea.Egoera;
            if (egoera.Bandera(GaraituaBandera))
            {
                gameObject.SetActive(false);
                yield break;
            }

            _an = GetComponentInChildren<Animator>();
            _postua = transform.position;
            // Idle_Torch_Loop-ek ezkerreko besoa altxatzen du: labana hor (mehatxuka erakutsiz); aizkora eskuinean (Sword_Attack).
            _labana = Eskuan(_an, LabanaBidea, "Xani_Labana", true);
            _aizkoraNpc = Eskuan(_an, AizkoraBidea, "Xani_Aizkora");
            if (_aizkoraNpc != null)
            {
                _aizkoraNpc.SetActive(false);
            }

            AgenteaSortu();
            if (egoera.Bandera(XaniTerminala.EtsaiBandera) && _eraldaketa != null)
            {
                // Gordetako partida eraldaketaren ondoren baina garaitu gabe: berriro eraldatu (gertaera ez da berriz jaurtitzen).
                _eraldaketa.EraldaketaBerreskuratu();
            }

            _prest = true;
            Debug.Log($"{Marka}_PREST {transform.position} labana={_labana != null} aizkora={_aizkoraNpc != null} agentea={_agentea != null}");
        }

        private void AgenteaSortu()
        {
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit jo, 1.5f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"{Marka}_OHARRA ez dago NavMesh-ik {transform.position}-n: XANI ez da mugituko.");
                return;
            }

            transform.position = jo.position;
            _agentea = gameObject.AddComponent<NavMeshAgent>();
            _agentea.speed = _abiadura;
            _agentea.angularSpeed = 240f;
            _agentea.acceleration = 4f;
            _agentea.stoppingDistance = _elkarrizketaDistantzia - 0.3f;
            _agentea.radius = 0.3f;
            _agentea.height = 1.8f;
            _agentea.autoBraking = true;
        }

        private void Update()
        {
            if (!_prest || _an == null)
            {
                return;
            }

            if (_eraldaketa != null && _eraldaketa.Eraldatuta)
            {
                EraldaketaEguneratu();
                return;
            }

            EsploratzaileKontrola j = Jokalaria();
            if (j == null || NarratibaKudeatzailea.Irekita)
            {
                Gelditu();
                Animatu();
                return;
            }

            if (!NarratibaKudeatzailea.Egoera.Bandera(EzagutuaBandera))
            {
                if (!_hurbiltzen && Ikusten(j))
                {
                    _hurbiltzen = true;
                    Marmarra(true);
                    Debug.Log($"{Marka}_HURBILTZEN jokalaria {j.transform.position}");
                }

                if (_hurbiltzen)
                {
                    Hurbildu(j);
                }
            }
            else
            {
                Marmarra(false);
                PosturaItzuli(j);
            }

            Animatu();
        }

        private EsploratzaileKontrola Jokalaria()
        {
            if (_jokalaria == null)
            {
                _jokalaria = FindAnyObjectByType<EsploratzaileKontrola>();
            }

            return _jokalaria;
        }

        private bool Ikusten(EsploratzaileKontrola j)
        {
            JokalariBizitza b = j.GetComponent<JokalariBizitza>();
            if (b != null && !b.Bizirik)
            {
                return false;
            }

            Vector3 a = transform.position + Vector3.up * 1.6f;
            Vector3 c = j.transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(a, c) > _ikusDistantzia)
            {
                return false;
            }

            return !Physics.Linecast(a, c, out RaycastHit jo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   || jo.collider.transform.IsChildOf(j.transform) || jo.collider.transform.IsChildOf(transform);
        }

        private void Hurbildu(EsploratzaileKontrola j)
        {
            Vector3 d = j.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= _elkarrizketaDistantzia)
            {
                Gelditu();
                Begiratu(j.transform.position, 720f);
                NarratibaKudeatzailea k = NarratibaKudeatzailea.Instantzia;
                if (k != null && !Hud.JokoMenua.PausanDago && k.ElkarrizketaHasi(_elk.UnekoElkarrizketa, _elk))
                {
                    NarratibaKudeatzailea.Egoera.BanderaJarri(EzagutuaBandera);
                    _hurbiltzen = false;
                    Marmarra(false);
                    Debug.Log($"{Marka}_TOPAKETA elkarrizketa {_elk.UnekoElkarrizketa?.Id}");
                }

                return;
            }

            if (_agentea != null && _agentea.isOnNavMesh && Time.time >= _hurrengoBidea)
            {
                _agentea.isStopped = false;
                _agentea.SetDestination(j.transform.position);
                _hurrengoBidea = Time.time + 0.25f;
            }
        }

        private void PosturaItzuli(EsploratzaileKontrola j)
        {
            Vector3 d = _postua - transform.position;
            d.y = 0f;
            if (_agentea != null && _agentea.isOnNavMesh && d.magnitude > 0.45f)
            {
                if (Time.time >= _hurrengoBidea)
                {
                    _agentea.isStopped = false;
                    _agentea.SetDestination(_postua);
                    _hurrengoBidea = Time.time + 0.5f;
                }

                return;
            }

            Gelditu();
            Begiratu(j.transform.position, 120f);
        }

        private void Gelditu()
        {
            if (_agentea != null && _agentea.isOnNavMesh && !_agentea.isStopped)
            {
                _agentea.isStopped = true;
                _agentea.ResetPath();
            }
        }

        private void Begiratu(Vector3 nora, float abiadura)
        {
            Vector3 d = nora - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), abiadura * Time.deltaTime);
            }
        }

        private void Animatu() => _an.SetFloat(AbiaduraId, _agentea != null && _agentea.enabled ? _agentea.velocity.magnitude : 0f);

        private void EraldaketaEguneratu()
        {
            Marmarra(false);
            Gelditu();
            if (_aizkoraHartuta)
            {
                return;
            }

            // Eraldaketan aizkora hartzen du (PickUp_Table erdian): labana desagertu, aizkora eskuan.
            AnimatorStateInfo s = _an.GetCurrentAnimatorStateInfo(0);
            if ((s.shortNameHash == HartuId && s.normalizedTime > 0.45f) || s.shortNameHash == ZainId)
            {
                if (_labana != null)
                {
                    _labana.SetActive(false);
                }

                if (_aizkoraNpc != null)
                {
                    _aizkoraNpc.SetActive(true);
                }

                _aizkoraHartuta = true;
                Debug.Log($"{Marka}_AIZKORA hartuta");
            }
        }

        private void EtsaiaSortuta(Etsaia e)
        {
            _aizkoraHartuta = true;
            Animator an = e.GetComponentInChildren<Animator>();
            GameObject aizkora = Eskuan(an, AizkoraBidea, "Xani_Aizkora");
            Transform burua = aizkora != null ? aizkora.transform.Find("Burua") : null;
            Aizkora = e.gameObject.AddComponent<XaniAizkora>();
            Aizkora.Konfiguratu(e, burua != null ? burua.GetComponents<Renderer>() : new Renderer[0], EtsaiFamiliak.Profila(EtsaiFamilia.Xani).KolpeUnea);
            if (_agentea != null)
            {
                _agentea.enabled = false;
            }

            Debug.Log($"{Marka}_ETSAIA {e.name} bizitza {(e.Bizitza != null ? e.Bizitza.Unekoa : 0f):0} aizkora={aizkora != null}");
        }

        private void Marmarra(bool piztu)
        {
            if (piztu && _marmarra == null)
            {
                AudioClip k = Resources.Load<AudioClip>(MarmarraBidea);
                if (k == null)
                {
                    return;
                }

                _marmarra = gameObject.AddComponent<AudioSource>();
                _marmarra.clip = k;
                _marmarra.loop = true;
                _marmarra.spatialBlend = 1f;
                _marmarra.rolloffMode = AudioRolloffMode.Linear;
                _marmarra.minDistance = 1.5f;
                _marmarra.maxDistance = 14f;
                _marmarra.dopplerLevel = 0f;
                _marmarra.volume = 0.6f * Jokoa.JokoAukerak.Efektuak;
                _marmarra.Play();
            }
            else if (!piztu && _marmarra != null && _marmarra.isPlaying)
            {
                _marmarra.Stop();
            }
        }

        /// <summary>
        /// Atrezzoa eskuin-eskuan: ukabila hatzen hezurretatik (hatzen norabidea eta zeharkako ardatza, hatz txikitik erakuslera). Atrezzoaren +Y
        /// (heldulekua) = zeharkakoa (xafla/burua erakuslearen aldetik ateratzen da), +X (ahoa) = hatzen norabidea.
        /// </summary>
        public static GameObject Eskuan(Animator an, string bidea, string izena, bool ezkerra = false)
        {
            GameObject aurrefab = Resources.Load<GameObject>(bidea);
            Transform eskua = an != null && an.isHuman ? an.GetBoneTransform(ezkerra ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand) : null;
            if (aurrefab == null || eskua == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA ezin da {izena} eskuan jarri (aurrefab={aurrefab != null}, eskua={eskua != null})");
                return null;
            }

            GameObject o = Instantiate(aurrefab);
            o.name = izena;
            Transform erdikoa = an.GetBoneTransform(ezkerra ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            Transform erakuslea = an.GetBoneTransform(ezkerra ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            Transform txikia = an.GetBoneTransform(ezkerra ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
            Vector3 hatzak = erdikoa != null ? (erdikoa.position - eskua.position).normalized : eskua.right;
            Vector3 zeharka = erakuslea != null && txikia != null ? (erakuslea.position - txikia.position).normalized : eskua.forward;
            zeharka = Vector3.ProjectOnPlane(zeharka, hatzak).normalized;
            Vector3 aurrera = Vector3.Cross(hatzak, zeharka).normalized;
            Vector3 lekua = eskua.position + hatzak * 0.07f;
            o.transform.SetPositionAndRotation(lekua, Quaternion.LookRotation(aurrera, zeharka));
            o.transform.SetParent(eskua, true);
            foreach (Collider c in o.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }

            return o;
        }
    }
}
