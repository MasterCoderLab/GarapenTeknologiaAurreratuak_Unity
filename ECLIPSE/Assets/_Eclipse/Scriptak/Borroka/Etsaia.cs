using System;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Etsai baten egokitzailea: EtsaiEgoeraMakina + BizitzaLogika + GorputzKalteLogika, NavMeshAgent-arekin eta Animator-arekin.
    /// Eredu bisualarekiko independentea: behin-behineko etsaia eta etorkizuneko munstroak aurrefabrikatu hutsak dira osagai honekin.
    /// Desmenbratzea: ZatiaHautsita gertaera; Desmenbratzea osagaiak (aukerakoa) zatiak bereizten ditu eta faktoreak aldatzen ditu.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Etsaia : MonoBehaviour, IKalteHartzailea
    {
        private const string Marka = "ECL_BORROKA";
        private static readonly int AbiaduraId = Animator.StringToHash("Abiadura");
        private static readonly int ErasoId = Animator.StringToHash("Eraso");
        private static readonly int KalteaId = Animator.StringToHash("Kaltea");
        private static readonly int HildaId = Animator.StringToHash("Hilda");

        [SerializeField] private Animator _animator;
        [SerializeField] private ParticleSystem _odola;
        [SerializeField] private ParticleSystem _txundidura;
        [SerializeField] private float _bizitza = 100f;
        [SerializeField] private float _erasoKaltea = 20f;
        [SerializeField] private float _ikusDistantzia = 18f;
        [SerializeField] private float _ikusAngelua = 75f;
        [SerializeField] private float _hurbilAntzematea = 4f;
        [SerializeField] private float _jarraituAbiadura = 4.2f;
        [SerializeField] private float _bilatuAbiadura = 2.2f;

        [Tooltip("A12.1: erasoa armaz egina (soldaduak): blokeoan metal-soinua. False: atzaparrak edo eskuak (soinu organikoa).")]
        [SerializeField] private bool _erasoMetalikoa;

        [Tooltip("Txundidura baten ondoren beste bat onartu arte (s). 0: kolpe bakoitzak txunditzen du.")]
        [SerializeField] private float _txundiTartea;

        private NavMeshAgent _agentea;
        private EtsaiEgoeraMakina _makina;
        private BizitzaLogika _bizitzaLogika;
        private GorputzKalteLogika _gorputza;
        private JokalariBizitza _jokalaria;
        private Npc.NpcKontrola _npcHelburua;
        private float _hurrengoNpcBilaketa;

        /// <summary>A7: jokalaria ikusten ez duenean, soldadu bat eraso dezake (ikusten duen hurbilena).</summary>
        public Npc.NpcKontrola NpcHelburua => _npcHelburua;

        public int NpcKolpeak { get; private set; }
        private Vector3 _azkenLekua;
        private float _hurrengoBidea;
        private float _geldirikDenbora;

        /// <summary>Kolpea emateko gehienezko altuera-diferentzia (m): beste solairu batetik ez da jotzen.</summary>
        private const float KolpeAltuera = 1.2f;

        /// <summary>Jarraitzean denbora hau mugitu gabe: bidea berriro kalkulatu; bikoitza: bilatzera (trabatuta).</summary>
        private const float TrabaDenbora = 1.5f;

        public EtsaiEgoera Egoera => _makina != null ? _makina.Egoera : EtsaiEgoera.Zain;

        public BizitzaLogika Bizitza => _bizitzaLogika;

        public GorputzKalteLogika Gorputza => _gorputza;

        public bool Bizirik => _bizitzaLogika != null && _bizitzaLogika.Bizirik;

        /// <summary>Probetarako: IA geldituta (jomuga gisa). Kaltea eta heriotza berdin dabiltza.</summary>
        public bool AdimenaGelditu { get; set; }

        public int Kolpeak { get; private set; }

        /// <summary>Distantziagatik, hormagatik edo altueragatik baztertutako kolpeak (probetarako).</summary>
        public int KolpeBaztertuak { get; private set; }

        public int Trabak { get; private set; }

        /// <summary>Mugimendu-abiaduraren biderkatzailea (desmenbratzea: hanka gabe motelago). 1 lehenetsita.</summary>
        public float AbiaduraFaktorea { get; set; } = 1f;

        /// <summary>Eraso-kaltearen biderkatzailea (desmenbratzea: besorik gabe ahulago). 1 lehenetsita.</summary>
        public float ErasoFaktorea { get; set; } = 1f;

        public Animator Animatzailea => _animator;

        /// <summary>A12.1: paradaren ondorengo txundidura (s): kontraerasorako leihoa (0,8 s) baino luzeagoa.</summary>
        public const float ParadaTxundidura = 1.1f;

        /// <summary>A12.1: jokalariak paratu dituen erasoak (probetarako).</summary>
        public int Paratuak { get; private set; }

        public int Blokeatuak { get; private set; }

        /// <summary>A12.1: erasoa armaz egina (soinua).</summary>
        public bool ErasoMetalikoa { get => _erasoMetalikoa; set => _erasoMetalikoa = value; }

        /// <summary>A12.3: katanaren kaltearen biderkatzailea (familiaren arabera: haragi biguna &gt; 1, armadura &lt; 1).</summary>
        public float KatanaBiderkatzailea { get; private set; } = 1f;

        private bool _profilaEzarrita;

        /// <summary>A12.5: armadura metalikoa (inpaktuetan txinpartak eta metal-soinua, odola buruan bakarrik).</summary>
        public bool Armadura { get; private set; }

        /// <summary>A12.3: tiroen (EMP, fusila) kaltearen biderkatzailea.</summary>
        public float TiroBiderkatzailea { get; private set; } = 1f;

        /// <summary>A12.9: biderkatzaileak egoeraren arabera aldatu (adib. nagusiaren nukleoa agerian txundituta dagoenean).</summary>
        public void BiderkatzaileakEzarri(float katana, float tiroa)
        {
            KatanaBiderkatzailea = Mathf.Max(0f, katana);
            TiroBiderkatzailea = Mathf.Max(0f, tiroa);
        }

        /// <summary>
        /// A12.3: familia baten profila ezarri (EtsaiFamiliaOsagaia-k, Awake-ren aurretik edo ondoren): balioak eta egoera-makina berria.
        /// Kalterik jaso aurretik bakarrik deitu behar da.
        /// </summary>
        public void ProfilaEzarri(in EtsaiProfila p)
        {
            _bizitza = p.Bizitza;
            _erasoKaltea = p.Kaltea;
            _jarraituAbiadura = p.Jarraitu;
            _bilatuAbiadura = p.Bilatu;
            _ikusDistantzia = p.IkusDistantzia;
            _txundiTartea = p.TxundiTartea;
            _erasoMetalikoa = p.Metalikoa;
            _profilaEzarrita = true;
            Armadura = p.Metalikoa;
            KatanaBiderkatzailea = p.KatanaBiderkatzailea;
            TiroBiderkatzailea = p.TiroBiderkatzailea;
            _makina = new EtsaiEgoeraMakina(p.ErasoTartea, p.ErasoIraupena, p.KolpeUnea, p.TxundiDenbora, 4f, p.TxundiTartea);
            _bizitzaLogika = new BizitzaLogika(_bizitza);
        }

        /// <summary>A12.1: txundidura behartua (parada, kontraerasoa) eta atzerakada; animazioa "Kaltea".</summary>
        public void Txunditu(float iraupena, Vector3 bultzada)
        {
            if (!Bizirik)
            {
                return;
            }

            _makina.Txunditu(iraupena);
            EgoeraJakinarazi();
            if (_animator != null)
            {
                _animator.SetTrigger(KalteaId);
            }

            if (_agentea.isOnNavMesh && bultzada.sqrMagnitude > 1e-6f)
            {
                bultzada.y = 0f;
                _agentea.Move(bultzada);
            }
        }

        /// <summary>Jasotako azken kaltea (desmenbratzea: zatia tiroaren norabidean botatzeko).</summary>
        public KalteInfo AzkenKaltea { get; private set; }

        public event Action<Etsaia, KalteZona> ZatiaHautsita;

        public event Action<Etsaia> Hildakoa;

        /// <summary>A8: edozein munstro hiltzean (puntuazioa). Munstroak jokalariaren kalteak bakarrik hiltzen ditu (NPC-en kalteak muga du).</summary>
        public static event Action<Etsaia> EdozeinHil;

        /// <summary>Egoera aldatu da (soinuak, jarrera): aurrekoa eta berria.</summary>
        public event Action<Etsaia, EtsaiEgoera, EtsaiEgoera> EgoeraAldatua;

        /// <summary>Kaltea jaso du eta bizirik dago; bool: txunditu den.</summary>
        public event Action<Etsaia, KalteInfo, bool> KalteaJasoa;

        private EtsaiEgoera _aurrekoEgoera = EtsaiEgoera.Zain;

        /// <summary>A11: bizitza gehienezkoa ezarri (adib. irakasle eraldatua: buruzagi txikia). Sortu ondoren, kalterik jaso aurretik.</summary>
        public void BizitzaEzarri(float gehienez)
        {
            _bizitza = Mathf.Max(1f, gehienez);
            _bizitzaLogika = new BizitzaLogika(_bizitza);
        }

        public void Konfiguratu(Animator animatzailea, ParticleSystem odola, ParticleSystem txundidura)
        {
            _animator = animatzailea;
            _odola = odola;
            _txundidura = txundidura;
        }

        private void Awake()
        {
            _agentea = GetComponent<NavMeshAgent>();
            if (!_profilaEzarrita)
            {
                _makina = new EtsaiEgoeraMakina(txundiTartea: _txundiTartea);
                _bizitzaLogika = new BizitzaLogika(_bizitza);
            }

            _gorputza = new GorputzKalteLogika();
            _azkenLekua = transform.position;
        }

        private void Update()
        {
            if (!Bizirik)
            {
                return;
            }

            if (_jokalaria == null)
            {
                _jokalaria = FindAnyObjectByType<JokalariBizitza>();
            }

            if (AdimenaGelditu || _jokalaria == null || !_agentea.isOnNavMesh)
            {
                if (_agentea.isOnNavMesh)
                {
                    _agentea.isStopped = true;
                }

                Animatu(0f);
                return;
            }

            Vector3 jokalaria = _jokalaria.transform.position;
            Vector3 bektorea = jokalaria - transform.position;
            bektorea.y = 0f;
            float distantzia = bektorea.magnitude;
            bool ikusten = _jokalaria.Bizirik && Ikusten(jokalaria, bektorea, distantzia);
            Npc.NpcKontrola npcErasotua = null;
            if (ikusten)
            {
                _npcHelburua = null;
            }
            else if (_makina.Egoera != EtsaiEgoera.Zain)
            {
                // Alertatuta eta jokalaria ikusten ez duela: soldadu bat (ikusten duen hurbilena) eraso dezake. Jokalariak lehentasuna du;
                // zain dauden munstroek ez dituzte soldaduak ehizatzen (borrokak jokalariaren inguruan gertatzen dira).
                if (Time.time >= _hurrengoNpcBilaketa)
                {
                    _hurrengoNpcBilaketa = Time.time + 0.5f;
                    Npc.NpcKontrola hurbilena = SoldaduHurbilena();
                    _npcHelburua = hurbilena != null ? hurbilena : _npcHelburua != null && _npcHelburua.Helburua ? _npcHelburua : null;
                }

                if (_npcHelburua != null && _npcHelburua.Helburua)
                {
                    Vector3 n = _npcHelburua.transform.position;
                    Vector3 nb = n - transform.position;
                    nb.y = 0f;
                    // Erasotzen ari den soldadua ikusmen-angelurik gabe ere hautematen du (tiroa nondik datorren badaki).
                    if (!Physics.Linecast(transform.position + Vector3.up * 1.6f, n + Vector3.up * 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && nb.magnitude <= _ikusDistantzia)
                    {
                        jokalaria = n;
                        bektorea = nb;
                        distantzia = nb.magnitude;
                        ikusten = true;
                        npcErasotua = _npcHelburua;
                    }
                }
            }
            if (ikusten)
            {
                _azkenLekua = jokalaria;
            }

            // Azken lekura iritsi da: distantzia erreala (remainingDistance 0 da agenteak oraindik biderik ez duenean).
            Vector3 azkenera = _azkenLekua - transform.position;
            azkenera.y = 0f;
            bool helburuan = azkenera.magnitude <= _agentea.stoppingDistance + 0.5f;
            EtsaiErabakia erabakia = _makina.Eguneratu(Time.deltaTime, ikusten, distantzia, helburuan);
            EgoeraJakinarazi();
            if (erabakia.ErasoBerria && !erabakia.EgoeraAldatu)
            {
                // A14: eraso kateatua (Eraso → Eraso): entzuleek (soinuak, XANI-ren abisua) eraso berri gisa jasotzen dute.
                EgoeraAldatua?.Invoke(this, EtsaiEgoera.Eraso, EtsaiEgoera.Eraso);
            }
            if (erabakia.Mugitu)
            {
                _agentea.isStopped = false;
                _agentea.speed = (erabakia.Egoera == EtsaiEgoera.Jarraitu ? _jarraituAbiadura : _bilatuAbiadura) * AbiaduraFaktorea;
                if (Time.time >= _hurrengoBidea)
                {
                    _hurrengoBidea = Time.time + 0.2f;
                    _agentea.SetDestination(_azkenLekua);
                }

                TrabaEgiaztatu();
            }
            else
            {
                _agentea.isStopped = true;
                _geldirikDenbora = 0f;
            }

            if (_txundidura != null)
            {
                ParticleSystem.EmissionModule emisioa = _txundidura.emission;
                emisioa.enabled = erabakia.Egoera == EtsaiEgoera.Txundituta;
            }

            if (erabakia.Egoera == EtsaiEgoera.Eraso && distantzia > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(bektorea), 360f * Time.deltaTime);
            }

            if (erabakia.ErasoBerria && _animator != null)
            {
                if (erabakia.EgoeraAldatu || !_animator.HasState(0, ErasoId))
                {
                    _animator.SetTrigger(ErasoId);
                }
                else
                {
                    // A14: eraso kateatua. Lehen ez zen animaziorik jotzen (kolpea ikusi gabe iristen zen). Edozein-egoeratik datorren trantsizioak
                    // ez du bere burura joaten uzten: Eraso egoera hasieratik berrabiarazten da, kolpe-unea eta besoaren beherakoa bat etor daitezen.
                    _animator.ResetTrigger(ErasoId);
                    _animator.CrossFadeInFixedTime(ErasoId, 0.1f, 0, 0f);
                }
            }

            if (erabakia.Kolpea)
            {
                // Kolpea benetan iristen da: altuera antzekoa eta bularretik bularrera hormarik ez.
                bool altuera = Mathf.Abs(jokalaria.y - transform.position.y) <= KolpeAltuera;
                bool librea = !Physics.Linecast(transform.position + Vector3.up * 1.3f, jokalaria + Vector3.up * 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (altuera && librea)
                {
                    var kolpea = new KalteInfo(KalteZona.Enborra, _erasoKaltea * ErasoFaktorea, jokalaria + Vector3.up, bektorea.normalized);
                    if (npcErasotua == null)
                    {
                        Kolpeak++;
                        DefentsaEmaitza defentsa = _jokalaria.ErasoaJaso(kolpea, true, _erasoMetalikoa);
                        if (defentsa == DefentsaEmaitza.Parada)
                        {
                            // Paratua: atzera egin eta txundituta geratzen da (kontraerasorako aukera).
                            Paratuak++;
                            Txunditu(ParadaTxundidura, -bektorea.normalized * 0.35f);
                        }
                        else if (defentsa == DefentsaEmaitza.Blokeatua || defentsa == DefentsaEmaitza.Apurtua)
                        {
                            Blokeatuak++;
                            if (_agentea.isOnNavMesh)
                            {
                                Vector3 atzera = -bektorea.normalized * 0.12f;
                                atzera.y = 0f;
                                _agentea.Move(atzera);
                            }
                        }
                    }
                    else
                    {
                        NpcKolpeak++;
                        npcErasotua.MunstroarenKolpea(kolpea);
                    }
                }
                else
                {
                    KolpeBaztertuak++;
                }
            }

            Animatu(_agentea.velocity.magnitude);
        }

        /// <summary>Jarraitzen ari da baina ez da mugitzen: bidea berriro kalkulatu; luzaroan, bilatzera (azken lekua ezin da iritsi).</summary>
        private void TrabaEgiaztatu()
        {
            bool urrun = !_agentea.pathPending && _agentea.remainingDistance > _agentea.stoppingDistance + 0.5f;
            _geldirikDenbora = urrun && _agentea.velocity.sqrMagnitude < 0.01f ? _geldirikDenbora + Time.deltaTime : 0f;
            if (_geldirikDenbora >= TrabaDenbora && _geldirikDenbora - Time.deltaTime < TrabaDenbora)
            {
                _agentea.ResetPath();
                _agentea.SetDestination(_azkenLekua);
            }
            else if (_geldirikDenbora >= TrabaDenbora * 2f)
            {
                Trabak++;
                _geldirikDenbora = 0f;
                _agentea.ResetPath();
                _makina.Galdu();
            }
        }

        private Npc.NpcKontrola SoldaduHurbilena()
        {
            Npc.NpcKontrola onena = null;
            float d = _ikusDistantzia;
            foreach (Npc.NpcKontrola n in FindObjectsByType<Npc.NpcKontrola>(FindObjectsInactive.Exclude))
            {
                if (!n.Helburua)
                {
                    continue;
                }

                float x = Vector3.Distance(n.transform.position, transform.position);
                if (x < d)
                {
                    d = x;
                    onena = n;
                }
            }

            return onena;
        }

        private void EgoeraJakinarazi()
        {
            EtsaiEgoera egoera = _makina.Egoera;
            if (egoera != _aurrekoEgoera)
            {
                EtsaiEgoera aurrekoa = _aurrekoEgoera;
                _aurrekoEgoera = egoera;
                EgoeraAldatua?.Invoke(this, aurrekoa, egoera);
            }
        }

        private bool Ikusten(Vector3 jokalaria, Vector3 bektorea, float distantzia)
        {
            if (distantzia > _ikusDistantzia)
            {
                return false;
            }

            if (distantzia > _hurbilAntzematea && Vector3.Angle(transform.forward, bektorea) > _ikusAngelua)
            {
                return false;
            }

            // Begietatik jokalariaren bularrera: hormak bakarrik (trigger-ak eta Ignore Raycast geruza baztertuta).
            return !Physics.Linecast(transform.position + Vector3.up * 1.6f, jokalaria + Vector3.up * 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void Animatu(float abiadura)
        {
            if (_animator != null)
            {
                _animator.SetFloat(AbiaduraId, abiadura, 0.1f, Time.deltaTime);
            }
        }

        /// <summary>Tiroa: hurbileko soinuak bezala jarraitzera bultzatzen du.</summary>
        public void Entzun(Vector3 lekua)
        {
            if (!Bizirik)
            {
                return;
            }

            _azkenLekua = lekua;
            _makina.Entzun();
            EgoeraJakinarazi();
        }

        public void KalteaJaso(in KalteInfo kaltea)
        {
            if (!Bizirik)
            {
                return;
            }

            AzkenKaltea = kaltea;
            ZonaKaltea zonaKaltea = _gorputza.Aplikatu(kaltea.Zona, kaltea.Kopurua);
            KalteEmaitza emaitza = _bizitzaLogika.KalteaHartu(zonaKaltea.Kaltea, Time.time);
            // A12.5: armadura (soldadu ustela): odola buruan bakarrik; gainerakoan txinpartak eta metal-soinua (ArmaduraInpaktuak).
            if (_odola != null && (!Armadura || zonaKaltea.Zona == KalteZona.Burua))
            {
                _odola.transform.SetPositionAndRotation(kaltea.Puntua, Quaternion.LookRotation(-kaltea.Norabidea));
                _odola.Emit(zonaKaltea.Zona == KalteZona.Burua ? 40 : 24);
            }

            if (zonaKaltea.ZatiaHautsiDa)
            {
                Debug.Log($"{Marka}_ZATIA {name} {zonaKaltea.Zona} hautsita");
                ZatiaHautsita?.Invoke(this, zonaKaltea.Zona);
            }

            if (_jokalaria != null)
            {
                _azkenLekua = _jokalaria.transform.position;
            }

            if (emaitza == KalteEmaitza.Hilda)
            {
                Hil();
                return;
            }

            bool txundituta = _makina.KalteaJaso();
            EgoeraJakinarazi();
            if (txundituta && _animator != null)
            {
                _animator.SetTrigger(KalteaId);
            }

            KalteaJasoa?.Invoke(this, kaltea, txundituta);

            // Atzera-bultzada txikia (NavMesh-ean, hormarik zeharkatu gabe).
            if (_agentea.isOnNavMesh)
            {
                Vector3 bultzada = kaltea.Norabidea;
                bultzada.y = 0f;
                _agentea.Move(bultzada.normalized * 0.12f);
            }
        }

        /// <summary>NPC-ek emandako kalte osoa (probetarako eta orekarako).</summary>
        public float NpcKaltea { get; private set; }

        /// <summary>
        /// Soldadu baten tiroa: kaltea <paramref name="gutxienekoEhunekoa"/>-raino bakarrik (jokalariak eman behar du azken kolpea), txundidurarik
        /// gabe eta jokalariaren atzetik jarraituz. Odola eta inpaktu-astindua bai.
        /// </summary>
        public void NpcKalteaJaso(in KalteInfo kaltea, float gutxienekoEhunekoa, Npc.NpcKontrola tiratzailea = null)
        {
            if (!Bizirik)
            {
                return;
            }

            // Tiratzaileaz jabetzen da: haren alderantz doa eta, jokalaria ikusten ez badu, hari erasoko dio.
            if (tiratzailea != null && tiratzailea.Helburua && !AdimenaGelditu)
            {
                _npcHelburua = tiratzailea;
                _hurrengoNpcBilaketa = Time.time + 2f;
                _azkenLekua = tiratzailea.transform.position;
                _makina.Entzun();
                EgoeraJakinarazi();
            }

            NpcKaltea += _bizitzaLogika.KalteaMugarekin(kaltea.Kopurua, _bizitzaLogika.Gehienez * gutxienekoEhunekoa, Time.time);
            if (_odola != null)
            {
                _odola.transform.SetPositionAndRotation(kaltea.Puntua, Quaternion.LookRotation(-kaltea.Norabidea));
                _odola.Emit(12);
            }

            KalteaJasoa?.Invoke(this, kaltea, false);
        }

        private void Hil()
        {
            _makina.Hil();
            if (_agentea.isOnNavMesh)
            {
                _agentea.isStopped = true;
            }

            _agentea.enabled = false;
            foreach (Collider k in GetComponentsInChildren<Collider>())
            {
                k.enabled = false;
            }

            if (_animator != null)
            {
                _animator.SetBool(HildaId, true);
            }

            EgoeraJakinarazi();
            Debug.Log($"{Marka}_ETSAIA_HIL {name} {transform.position}");
            Hildakoa?.Invoke(this);
            EdozeinHil?.Invoke(this);
        }
    }
}
