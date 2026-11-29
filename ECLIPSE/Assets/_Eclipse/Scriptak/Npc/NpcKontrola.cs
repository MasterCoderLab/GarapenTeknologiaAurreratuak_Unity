using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Npc
{
    /// <summary>
    /// Zientzialari edo soldadu baten egokitzailea (A3, E blokea, prototipoa): NpcEgoeraMakina + NavMeshAgent + Animator + burua.
    /// Pertzepzioa: jokalaria (EsploratzaileKontrola; misioetan ere badago), munstroak (Etsaia bizirik) eta jokalariaren tiro-hotsak.
    /// Soldaduak aliatuak dira: munstroei egiten diete tiro, mugarekin (azken kolpea jokalariarena da). Borrokan mugitzen dira (aurreratu
    /// ikusmen-lerroa lortzeko, atzera hurbilegi badago).
    /// A8: kalte-zona du (jokalariaren tiroek jotzen dute). Jokalariak soldadu bat zauritzen badu, hura eta bere taldea (hasierako lekuak
    /// elkarrengandik hurbil) etsai bihurtzen dira eta jokalariari tiro egiten diote, jokalaria hil arte (berpiztean berriro aliatuak).
    /// Zientzialariek bizitza dute: zauritzean ihes egiten dute eta hil daitezke (soldaduak ez dira horregatik etsaitzen).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NpcKontrola : MonoBehaviour, IKalteHartzailea
    {
        private const string Marka = "ECL_NPC";
        private static readonly int AbiaduraId = Animator.StringToHash("Abiadura");
        private static readonly int LaneanId = Animator.StringToHash("Lanean");
        private static readonly int ZainduId = Animator.StringToHash("Zaindu");
        private static readonly int HildaId = Animator.StringToHash("Hilda");
        private static readonly int AldaeraId = Animator.StringToHash("Aldaera");

        /// <summary>A11.10: egoera geldiaren aldaera-kopurua (AC_Npc: 1 besoak gurutzatuta, 2 irratia, 3 ezetz buruarekin).</summary>
        public const int AldaeraKopurua = 3;

        private int _aldaera;
        private float _aldaeraNoiz;
        private int _aldaeraParametroa = -1;

        /// <summary>Uneko aldaera (0 = geldi arrunta; probetarako).</summary>
        public int Aldaera => _aldaera;

        [SerializeField] private NpcRola _rola = NpcRola.Zientzialaria;
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _lanLekua;
        [SerializeField] private Transform[] _patruila = new Transform[0];
        [SerializeField] private Transform _kanoia;

        /// <summary>Soldaduaren fusila (eskuineko eskuaren umea): orientazioa mundu-koordenatuetan, hezurraren ardatzekiko independentea.</summary>
        [SerializeField] private Transform _fusila;
        [SerializeField] private LineRenderer _tiroIzpia;
        [SerializeField] private AudioSource _audioa;
        [SerializeField] private float _oinezAbiadura = 1.4f;
        [SerializeField] private float _korrikaAbiadura = 4.5f;
        [SerializeField] private float _tiroKaltea = 12f;
        [SerializeField] private float _ikusDistantzia = 14f;

        [Tooltip("Soldaduen tiroek munstroa ez dute bizitzaren zati honen azpitik jaisten: azken kolpea jokalariarena da (M2-ko oreka).")]
        [SerializeField, Range(0f, 1f)] private float _kalteMuga = 0.35f;

        [Tooltip("Soldaduaren bizitza: munstroek eraso diezaiokete (A7). Zientzialariak ez dira helburu.")]
        [SerializeField] private float _bizitzaMax = 160f;

        [Tooltip("A8: zientzialariaren bizitza (jokalariaren tiroek hil dezakete).")]
        [SerializeField] private float _zientzialariBizitza = 60f;

        [Tooltip("A8: soldadu etsaituaren tiro bakoitzaren kaltea jokalariari.")]
        [SerializeField] private float _jokalariKaltea = 7f;

        private BizitzaLogika _bizitza;

        /// <summary>A8: taldea: hasierako lekuak tarte honen barruan (katean) dituzten soldaduak.</summary>
        private const float TaldeTartea = 20f;
        private const float EtsaiTiroTartea = 0.85f;
        private bool _etsaitua;
        private Vector3 _hasieraLekua;
        private Vector3 _jokalariAzkenLekua;
        private float _hurrengoEtsaiTiroa;
        private JokalariBizitza _jokalariBizitza;

        /// <summary>Munstroa hurbilegi: atzera egin (m).</summary>
        private const float AtzeraDistantzia = 5f;

        private const float EntzunDistantzia = 25f;
        private const float PatruilaItxaron = 2f;
        private const float BuruAngelua = 70f;

        private NavMeshAgent _agentea;
        private NpcEgoeraMakina _makina;
        private Transform _jokalaria;
        private JokalariArma _arma;
        private Etsaia _mehatxua;
        private Transform _burua;
        private bool _alarma;
        private float _hurrengoBilaketa;
        private int _patruilaIndizea;
        private float _itxaronArte;
        private float _ihesBerritu;
        private float _izpiaItzali;
        private float _buruPisua;
        private Vector3 _arriskuLekua;
        private ParticleSystem _txinpartak;

        /// <summary>Azken ikusitako munstroa: borrokan haren alderantz bakarrik aurreratzen da (ikusi gabekoak ez ditu ehizatzen).</summary>
        private Etsaia _ikusitakoa;

        public NpcRola Rola => _rola;

        public NpcEgoera Egoera => _makina != null ? _makina.Egoera : NpcEgoera.Lanean;

        public Transform LanLekua => _lanLekua;

        public Transform Burua => _burua;

        /// <summary>Lan-lekuan iritsita eta lanean (Animator-eko "Lanean").</summary>
        public bool LanLekuan { get; private set; }

        public int Tiroak { get; private set; }

        public int Jotakoak { get; private set; }

        /// <summary>Soldadua bizirik (zientzialariak beti; munstroek soldaduak bakarrik erasotzen dituzte).</summary>
        public bool Bizirik => _bizitza == null || _bizitza.Bizirik;

        public BizitzaLogika Bizitza => _bizitza;

        /// <summary>A8: jokalariaren aurka (jokalariak bera edo bere taldekide bat zauritu du).</summary>
        public bool Etsaitua => _etsaitua;

        /// <summary>A8: hasierako lekua (taldea zehazteko).</summary>
        public Vector3 HasieraLekua => _hasieraLekua;

        public int JokalariariTiroak { get; private set; }

        public int JokalariaJo { get; private set; }

        /// <summary>A12.8: eskolta-modua (soldadu aliatua); null: NPC arrunta.</summary>
        public NpcLaguna Laguna { get; set; }

        /// <summary>A12.8: uneko mehatxu hurbilena (eskoltaren oharretarako).</summary>
        public Etsaia Mehatxua => _mehatxua;

        /// <summary>A12.8: eskoltaren bizitza (iraunkorragoa, baina hil daiteke). Kalterik jaso aurretik.</summary>
        public void BizitzaEzarri(float gehienez) => _bizitza = new BizitzaLogika(Mathf.Max(1f, gehienez));

        /// <summary>A12.8: eskoltak mugitzeko (NpcLaguna): helburura oinez edo korrika.</summary>
        public void LagunJoan(Vector3 helburua, bool korrika) => Joan(helburua, korrika ? _korrikaAbiadura : _oinezAbiadura);

        /// <summary>A12.8: eskolta geldirik, puntu bati begira.</summary>
        public void LagunGelditu(Vector3 begira)
        {
            Gelditu();
            Begiratu(begira, 240f);
        }

        /// <summary>Munstroek eraso dezaketen NPC-a (soldadu bizia).</summary>
        public bool Helburua => _rola == NpcRola.Soldadua && Bizirik;

        /// <summary>Munstro baten kolpea (A7). Ez da IKalteHartzailea: jokalariaren tiroek ez diete NPC-ei eragiten (fuego amigo-a Ion-en erabakia da).</summary>
        public void MunstroarenKolpea(in KalteInfo kaltea)
        {
            if (_rola != NpcRola.Soldadua || !Bizirik)
            {
                return;
            }

            KalteEmaitza e = _bizitza.KalteaHartu(kaltea.Kopurua, Time.time);
            if (e == KalteEmaitza.Hilda)
            {
                Erori();
            }
            else if (e == KalteEmaitza.Hartua)
            {
                Laguna?.Zauritua();
            }
        }

        /// <summary>
        /// A8: jokalariaren tiroa (KalteZonaKolisioa bidez). Soldadua: bera eta bere taldea etsai bihurtzen dira. Zientzialaria: ihes egiten du.
        /// Biak hil daitezke. Munstroen kolpeak MunstroarenKolpea-tik doaz (ez dute etsaitzen).
        /// </summary>
        public void KalteaJaso(in KalteInfo kaltea)
        {
            if (!Bizirik)
            {
                return;
            }

            float kopurua = kaltea.Kopurua * (kaltea.Zona == KalteZona.Burua ? 2f : 1f);
            // A12.8: eskolta aliatua: istripuzko tiroa ez da traizioa (ez da etsaitzen), kalte txikia eta oharra.
            if (Laguna != null)
            {
                kopurua *= 0.25f;
                Laguna.JokalariakJo();
            }

            KalteEmaitza emaitza = _bizitza.KalteaHartu(kopurua, Time.time);
            OdolEfektuak.Zipriztina(kaltea.Puntua, kaltea.Norabidea);
            Debug.Log($"{Marka}_JOKALARIAK_JO {name} ({_rola}): -{kopurua:0}, bizitza {_bizitza.Unekoa:0}");
            if (Laguna != null)
            {
                if (emaitza == KalteEmaitza.Hilda)
                {
                    Erori();
                    OdolEfektuak.Putzua(transform.position);
                }

                return;
            }

            if (_rola == NpcRola.Soldadua)
            {
                TaldeaEtsaitu();
            }
            else
            {
                _alarma = true;
                _arriskuLekua = _jokalaria != null ? _jokalaria.position : transform.position;
            }

            if (emaitza == KalteEmaitza.Hilda)
            {
                Erori();
                OdolEfektuak.Putzua(transform.position);
                return;
            }

            // Kolpearen erreakzioa: atzera bultzada laburra tiroaren norabidean.
            Vector3 bultza = Horizontala(kaltea.Norabidea);
            if (_agentea.enabled && _agentea.isOnNavMesh && bultza.sqrMagnitude > 0.0001f)
            {
                _agentea.Move(bultza.normalized * 0.25f);
            }
        }

        /// <summary>A8: soldadu hau eta bere taldea etsai bihurtu (hasierako lekuak TaldeTartea baino hurbilago, katean). Besteak aliatu.</summary>
        private void TaldeaEtsaitu()
        {
            List<NpcKontrola> soldaduak = FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude).Where(n => n._rola == NpcRola.Soldadua).ToList();
            var taldea = new List<NpcKontrola> { this };
            for (int i = 0; i < taldea.Count; i++)
            {
                foreach (NpcKontrola n in soldaduak)
                {
                    if (!taldea.Contains(n) && Horizontala(n._hasieraLekua - taldea[i]._hasieraLekua).magnitude <= TaldeTartea)
                    {
                        taldea.Add(n);
                    }
                }
            }

            int berriak = 0;
            foreach (NpcKontrola n in taldea)
            {
                if (n.Bizirik && !n._etsaitua)
                {
                    n._etsaitua = true;
                    n._jokalariAzkenLekua = _jokalaria != null ? _jokalaria.position : n.transform.position;
                    n._hurrengoEtsaiTiroa = Time.time + 0.6f;
                    berriak++;
                }
            }

            if (berriak > 0)
            {
                BorrokaHud.MezuaErakutsi(taldea.Count > 1 ? "SOLDADUEN TALDEA ZURE AURKA DAGO" : "SOLDADUA ZURE AURKA DAGO", new Color(1f, 0.35f, 0.3f));
                Debug.Log($"{Marka}_TALDEA_ETSAI {name}: {berriak} soldadu berri ({string.Join(", ", taldea.Select(n => n.name))}); beste {soldaduak.Count - taldea.Count} aliatu");
            }
        }

        /// <summary>A8: soldadu etsaitua: jokalaria bilatu (azken lekura joan), ikusten duenean gelditu, apuntatu eta tiro egin. True: apuntatzen.</summary>
        private bool EtsaiJokaera(float distantzia)
        {
            if (_jokalariBizitza == null && _jokalaria != null)
            {
                _jokalariBizitza = _jokalaria.GetComponent<JokalariBizitza>();
            }

            if (_jokalaria == null || (_jokalariBizitza != null && !_jokalariBizitza.Bizirik))
            {
                // Jokalaria hil da: topaketa amaitu da (berpiztean taldea aliatua da berriro).
                _etsaitua = false;
                Debug.Log($"{Marka}_ETSAITASUNA_AMAITUTA {name}");
                return false;
            }

            if (!_agentea.isOnNavMesh)
            {
                return false;
            }

            bool ikusten = distantzia <= _ikusDistantzia + 8f && Libre(_jokalaria.position);
            if (!ikusten)
            {
                Joan(_jokalariAzkenLekua, _korrikaAbiadura);
                return false;
            }

            _jokalariAzkenLekua = _jokalaria.position;
            if (distantzia > 16f)
            {
                Joan(_jokalaria.position, _korrikaAbiadura * 0.8f);
            }
            else
            {
                Gelditu();
            }

            Begiratu(_jokalaria.position, 360f);
            if (Time.time >= _hurrengoEtsaiTiroa)
            {
                _hurrengoEtsaiTiroa = Time.time + EtsaiTiroTartea * Random.Range(0.85f, 1.25f);
                JokalariariTiro(distantzia);
            }

            return true;
        }

        /// <summary>A8: jokalariari tiro: zehaztasuna distantziaren arabera (hurbil %75, urrun %35); hormek gelditzen dute.</summary>
        private void JokalariariTiro(float distantzia)
        {
            Vector3 jatorria = _kanoia != null ? _kanoia.position : transform.position + Vector3.up * 1.4f;
            Vector3 helburua = _jokalaria.position + Vector3.up * 1.2f;
            bool asmatu = Random.value < Mathf.Lerp(0.75f, 0.35f, Mathf.InverseLerp(4f, 24f, distantzia));
            if (!asmatu)
            {
                Vector3 alboa = Vector3.Cross(Vector3.up, (helburua - jatorria).normalized);
                helburua += alboa * Random.Range(0.6f, 1.1f) * (Random.value < 0.5f ? -1f : 1f) + Vector3.up * Random.Range(-0.3f, 0.5f);
            }

            Vector3 norabidea = (helburua - jatorria).normalized;
            JokalariariTiroak++;
            Vector3 inpaktua = helburua;
            bool oztopoa = Physics.Linecast(jatorria, helburua, out RaycastHit jo, ~(1 << 2), QueryTriggerInteraction.Ignore);
            bool jokalariaDa = oztopoa && jo.collider.GetComponentInParent<JokalariBizitza>() != null;
            if (oztopoa && !jokalariaDa)
            {
                inpaktua = jo.point;
                Txinpartak(jo.point, jo.normal, 14);
            }
            else if (asmatu && _jokalariBizitza != null)
            {
                JokalariaJo++;
                _jokalariBizitza.KalteaJaso(new KalteInfo(KalteZona.Enborra, _jokalariKaltea, helburua, norabidea));
            }

            TiroEfektuak(jatorria, norabidea, inpaktua);
        }

        /// <summary>A8: jokalariaren tiroek NPC-a jo dezaten: kalte-zona (trigger, Default geruza; erroa Ignore Raycast-en dago).</summary>
        private void KalteZonaSortu()
        {
            if (GetComponentInChildren<KalteZonaKolisioa>() != null)
            {
                return;
            }

            var o = new GameObject("KalteZona") { layer = 0 };
            o.transform.SetParent(transform, false);
            var kapsula = o.AddComponent<CapsuleCollider>();
            kapsula.isTrigger = true;
            kapsula.center = new Vector3(0f, 0.92f, 0f);
            kapsula.height = 1.8f;
            kapsula.radius = 0.3f;
            o.AddComponent<KalteZonaKolisioa>().Konfiguratu(KalteZona.Enborra, this);
        }

        /// <summary>NPC-a erori da: IA gelditu, heriotza-animazioa (badago; bestela erorketa prozedurala), kolisiorik eta agenterik gabe.</summary>
        private void Erori()
        {
            _etsaitua = false;
            if (_agentea.isOnNavMesh)
            {
                _agentea.isStopped = true;
            }

            _agentea.enabled = false;
            foreach (Collider k in GetComponentsInChildren<Collider>())
            {
                k.enabled = false;
            }

            if (_tiroIzpia != null)
            {
                _tiroIzpia.enabled = false;
            }

            bool animazioa = false;
            if (_animator != null)
            {
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    if (p.nameHash == HildaId)
                    {
                        _animator.SetBool(HildaId, true);
                        animazioa = true;
                    }
                }

                _animator.SetFloat(AbiaduraId, 0f);
                _animator.SetBool(LaneanId, false);
                _animator.SetBool(ZainduId, false);
            }

            if (!animazioa)
            {
                StartCoroutine(EroriProzedurala());
            }

            Debug.Log($"{Marka}_ERORIA {name} ({_rola}) {transform.position}");
            Laguna?.Hilda();
        }

        /// <summary>Heriotza-klipik gabeko kontrolagailuetarako: atzerantz erortzea (0,6 s).</summary>
        private IEnumerator EroriProzedurala()
        {
            if (_animator != null)
            {
                _animator.enabled = false;
            }

            Quaternion hasiera = transform.rotation;
            Quaternion amaiera = hasiera * Quaternion.Euler(-82f, 0f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                transform.rotation = Quaternion.Slerp(hasiera, amaiera, t * t);
                yield return null;
            }

            transform.rotation = amaiera;
        }

        public void Konfiguratu(NpcRola rola, Animator animatzailea, Transform lanLekua, Transform[] patruila, Transform kanoia, LineRenderer izpia, AudioSource audioa)
        {
            _rola = rola;
            _animator = animatzailea;
            _lanLekua = lanLekua;
            _patruila = patruila ?? new Transform[0];
            _kanoia = kanoia;
            _tiroIzpia = izpia;
            _audioa = audioa;
        }

        /// <summary>A12.2: itxura aldatu ondoren (NpcItxura): buruaren hezurra berriz bilatu (begirada).</summary>
        public void HezurrakEguneratu()
        {
            _burua = _animator != null && _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null;
        }

        /// <summary>Lan-lekua eta patruila runtime-n ezarri (MisioEdukiKargatzailea): egoera-makina berriz hasten da.</summary>
        public void KokapenaEzarri(Transform lanLekua, Transform[] patruila)
        {
            _lanLekua = lanLekua;
            _patruila = patruila ?? new Transform[0];
            _makina = new NpcEgoeraMakina(_rola, _lanLekua != null);
            _patruilaIndizea = 0;
        }

        private void Awake()
        {
            _agentea = GetComponent<NavMeshAgent>();
            _makina = new NpcEgoeraMakina(_rola, _lanLekua != null);
            _bizitza = new BizitzaLogika(_rola == NpcRola.Soldadua ? _bizitzaMax : _zientzialariBizitza);
            _hasieraLekua = transform.position;
            KalteZonaSortu();
            // A12.12: pertsonaia-argien geruza (soldaduak eta itxurarik aldatzen ez duten NPC-ak; NpcItxura-k itxura berria markatzen du).
            Efektuak.PertsonaiArgiak.Markatu(gameObject);
            _burua = _animator != null && _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (_tiroIzpia != null)
            {
                _tiroIzpia.enabled = false;
                _txinpartak = TxinpartakSortu(_tiroIzpia.sharedMaterial);
            }
        }

        /// <summary>Inpaktu-txinpartak (hormetan) eta mutur-distira: tiro-izpiaren material berarekin, aurrefabrikatua aldatu gabe.</summary>
        private ParticleSystem TxinpartakSortu(Material materiala)
        {
            var o = new GameObject("Txinpartak") { layer = 2 };
            o.transform.SetParent(transform, false);
            var ps = o.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false;
            m.loop = false;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            m.startColor = new Color(1f, 0.78f, 0.4f, 1f);
            m.gravityModifier = 1.2f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 64;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 35f;
            s.radius = 0.02f;
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = materiala;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.5f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private void Txinpartak(Vector3 lekua, Vector3 norabidea, int kopurua)
        {
            if (_txinpartak == null)
            {
                return;
            }

            _txinpartak.transform.SetPositionAndRotation(lekua, Quaternion.LookRotation(norabidea.sqrMagnitude > 0.0001f ? norabidea : Vector3.up));
            _txinpartak.Emit(kopurua);
        }

        private void OnDisable()
        {
            if (_arma != null)
            {
                _arma.TiroEginda -= TiroaEntzun;
                _arma = null;
            }
        }

        private void TiroaEntzun(TiroInfo tiroa)
        {
            if (_jokalaria != null && Vector3.Distance(_jokalaria.position, transform.position) <= EntzunDistantzia)
            {
                _alarma = true;
                _arriskuLekua = _jokalaria.position;
            }
        }

        private void Update()
        {
            if (!Bizirik)
            {
                return;
            }

            if (_jokalaria == null)
            {
                EsploratzaileKontrola k = FindAnyObjectByType<EsploratzaileKontrola>();
                _jokalaria = k != null ? k.transform : null;
            }

            if (_arma == null && _jokalaria != null && _jokalaria.TryGetComponent(out JokalariArma arma))
            {
                _arma = arma;
                _arma.TiroEginda += TiroaEntzun;
            }

            if (Time.time >= _hurrengoBilaketa)
            {
                _hurrengoBilaketa = Time.time + 0.25f;
                _mehatxua = MehatxuHurbilena();
            }

            if (_tiroIzpia != null && _tiroIzpia.enabled && Time.time >= _izpiaItzali)
            {
                _tiroIzpia.enabled = false;
            }

            float jokalariDistantzia = float.PositiveInfinity;
            bool jokalariaIkusten = false;
            if (_jokalaria != null)
            {
                jokalariDistantzia = Horizontala(_jokalaria.position - transform.position).magnitude;
                jokalariaIkusten = jokalariDistantzia <= _ikusDistantzia && Libre(_jokalaria.position);
            }

            if (_etsaitua)
            {
                bool apuntatzen = EtsaiJokaera(jokalariDistantzia);
                if (_animator != null)
                {
                    _animator.SetFloat(AbiaduraId, _agentea.velocity.magnitude, 0.1f, Time.deltaTime);
                    _animator.SetBool(LaneanId, false);
                    _animator.SetBool(ZainduId, apuntatzen && _agentea.velocity.sqrMagnitude < 0.09f);
                    AldaeraEzarri(false);
                }

                return;
            }

            Laguna?.GeldiEgiaztatu(_jokalaria);
            float mehatxuDistantzia = float.PositiveInfinity;
            bool mehatxuaIkusten = false;
            if (_mehatxua != null)
            {
                mehatxuDistantzia = Horizontala(_mehatxua.transform.position - transform.position).magnitude;
                mehatxuaIkusten = mehatxuDistantzia <= _ikusDistantzia + 4f && Libre(_mehatxua.transform.position);
                // A12.8: eskolta eusten (azken borrokaren atarian): urrutiko mehatxuei ez (borroka jokalariarena da).
                if (Laguna != null && Laguna.Geldirik && mehatxuDistantzia > 8f)
                {
                    mehatxuaIkusten = false;
                }

                if (mehatxuaIkusten)
                {
                    Laguna?.MehatxuaIkusi(_mehatxua);
                    Laguna?.Borrokan();
                    _arriskuLekua = _mehatxua.transform.position;
                    _ikusitakoa = _mehatxua;
                }
            }

            var pertzepzioa = new NpcPertzepzioa(jokalariDistantzia, jokalariaIkusten, mehatxuDistantzia, mehatxuaIkusten, _alarma);
            _alarma = false;
            NpcErabakia erabakia = _makina.Eguneratu(Time.deltaTime, pertzepzioa);
            if (erabakia.EgoeraAldatu)
            {
                Debug.Log($"{Marka}_EGOERA {name} ({_rola}): {erabakia.Egoera}");
            }

            LanLekuan = false;
            if (_agentea.isOnNavMesh)
            {
                // A12.8: eskolta: mehatxurik gabe NpcLaguna-k mugitzen du (jarraitu, alde egin, eutsi); borrokan, logika arrunta.
                bool eskoltak = Laguna != null && erabakia.Egoera != NpcEgoera.Zaindu && Laguna.Mugitu(_jokalaria);
                if (!eskoltak)
                {
                    Jokatu(erabakia);
                }
            }

            if (_animator != null)
            {
                _animator.SetFloat(AbiaduraId, _agentea.velocity.magnitude, 0.1f, Time.deltaTime);
                _animator.SetBool(LaneanId, LanLekuan);
                // Apuntatze-jarrera geldirik dagoenean bakarrik: mugitzean oinez/korrika animazioa.
                _animator.SetBool(ZainduId, erabakia.Egoera == NpcEgoera.Zaindu && _agentea.velocity.sqrMagnitude < 0.09f);
                AldaeraEzarri(_rola == NpcRola.Zientzialaria && !LanLekuan && erabakia.Egoera != NpcEgoera.Zaindu && _agentea.velocity.sqrMagnitude < 0.01f);
            }
        }

        /// <summary>
        /// A11.10: geldirik dagoen zientzialariak keinu bat aukeratzen du 7–14 s-ro (%40 geldi arrunta): besoak gurutzatuta, irratiz hizketan
        /// edo buruarekin ezetz (urduri). Mugitzean, lanean, zaintzan edo etsai denean: 0. Soldaduek ez (fusila eskuan).
        /// </summary>
        private void AldaeraEzarri(bool geldirik)
        {
            if (_aldaeraParametroa < 0)
            {
                _aldaeraParametroa = 0;
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    if (p.nameHash == AldaeraId && p.type == AnimatorControllerParameterType.Int)
                    {
                        _aldaeraParametroa = 1;
                        _aldaeraNoiz = Time.time + Random.Range(2f, 8f);
                    }
                }
            }

            if (_aldaeraParametroa == 0)
            {
                return;
            }

            if (!geldirik)
            {
                _aldaera = 0;
                _aldaeraNoiz = Mathf.Max(_aldaeraNoiz, Time.time + 3f);
            }
            else if (Time.time >= _aldaeraNoiz)
            {
                _aldaera = Random.value < 0.4f ? 0 : Random.Range(1, AldaeraKopurua + 1);
                _aldaeraNoiz = Time.time + Random.Range(7f, 14f);
            }

            _animator.SetInteger(AldaeraId, _aldaera);
        }

        private void Jokatu(in NpcErabakia erabakia)
        {
            switch (erabakia.Egoera)
            {
                case NpcEgoera.Lanean:
                    if (Horizontala(_lanLekua.position - transform.position).magnitude > 0.5f)
                    {
                        Joan(_lanLekua.position, _oinezAbiadura);
                    }
                    else
                    {
                        Gelditu();
                        Begiratu(_lanLekua.position + _lanLekua.forward, 240f);
                        LanLekuan = true;
                    }

                    break;
                case NpcEgoera.Patruila:
                    Patruilatu();
                    break;
                case NpcEgoera.Begiratu:
                    Gelditu();
                    Begiratu(_jokalaria.position, 180f);
                    break;
                case NpcEgoera.Ihes:
                    if (erabakia.EgoeraAldatu || Time.time >= _ihesBerritu || (!_agentea.pathPending && _agentea.remainingDistance < 0.6f))
                    {
                        _ihesBerritu = Time.time + 1.5f;
                        Joan(IhesPuntua(_arriskuLekua), _korrikaAbiadura);
                    }

                    _agentea.speed = _korrikaAbiadura;
                    break;
                case NpcEgoera.Zaindu:
                    if (!Kokatu())
                    {
                        Gelditu();
                        Begiratu(_mehatxua != null ? _mehatxua.transform.position : _arriskuLekua, 300f);
                    }

                    if (erabakia.Tiro)
                    {
                        Tiro();
                    }

                    break;
            }
        }

        /// <summary>
        /// Borrokako mugimendua: munstroa hurbilegi badago, atzera (tarte seguruan tiro egiteko); ikusten ez bada, haren alderantz aurreratu
        /// (ikusmen-lerroa lortu arte). True: mugitzen ari da.
        /// </summary>
        private bool Kokatu()
        {
            Etsaia mehatxua = _ikusitakoa;
            if (mehatxua == null || !mehatxua.Bizirik || (Laguna != null && Laguna.Geldirik))
            {
                return false;
            }

            Vector3 lekua = mehatxua.transform.position;
            float distantzia = Horizontala(lekua - transform.position).magnitude;
            if (distantzia < AtzeraDistantzia)
            {
                if (Time.time >= _ihesBerritu || (!_agentea.pathPending && _agentea.remainingDistance < 0.6f))
                {
                    _ihesBerritu = Time.time + 1f;
                    Joan(IhesPuntua(lekua), _korrikaAbiadura * 0.8f);
                }

                return true;
            }

            if (!Libre(lekua))
            {
                Joan(lekua, _oinezAbiadura * 1.8f);
                return true;
            }

            return false;
        }

        private void Patruilatu()
        {
            if (_patruila.Length == 0)
            {
                Gelditu();
                return;
            }

            Transform helburua = _patruila[_patruilaIndizea % _patruila.Length];
            if (Horizontala(helburua.position - transform.position).magnitude > 0.5f)
            {
                _itxaronArte = Time.time + PatruilaItxaron;
                Joan(helburua.position, _oinezAbiadura);
                return;
            }

            Gelditu();
            if (Time.time >= _itxaronArte)
            {
                _patruilaIndizea++;
            }
        }

        private void Joan(Vector3 helburua, float abiadura)
        {
            _agentea.isStopped = false;
            _agentea.speed = abiadura;
            if ((_agentea.destination - helburua).sqrMagnitude > 0.04f || !_agentea.hasPath)
            {
                _agentea.SetDestination(helburua);
            }
        }

        private void Gelditu()
        {
            _agentea.isStopped = true;
            _agentea.velocity = Vector3.zero;
        }

        private void Begiratu(Vector3 lekua, float abiadura)
        {
            Vector3 norabidea = Horizontala(lekua - transform.position);
            if (norabidea.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(norabidea), abiadura * Time.deltaTime);
            }
        }

        /// <summary>Arriskutik urrun dagoen NavMesh-eko puntu iristerraza (8 m, zortzi norabidetan saiatuta).</summary>
        private Vector3 IhesPuntua(Vector3 arriskua)
        {
            Vector3 kanpora = Horizontala(transform.position - arriskua);
            kanpora = kanpora.sqrMagnitude > 0.01f ? kanpora.normalized : -transform.forward;
            var bidea = new NavMeshPath();
            foreach (float angelua in new[] { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 180f })
            {
                Vector3 hautagaia = transform.position + Quaternion.Euler(0f, angelua, 0f) * kanpora * 8f;
                if (NavMesh.SamplePosition(hautagaia, out NavMeshHit jo, 2f, NavMesh.AllAreas)
                    && _agentea.CalculatePath(jo.position, bidea) && bidea.status == NavMeshPathStatus.PathComplete
                    && Vector3.Distance(jo.position, arriskua) > Vector3.Distance(transform.position, arriskua))
                {
                    return jo.position;
                }
            }

            return transform.position;
        }

        /// <summary>Soldadua: munstroari tiro (hormek gelditzen dute). Inoiz ez jokalariari: helburua beti Etsaia bat da.</summary>
        private void Tiro()
        {
            if (_mehatxua == null || !_mehatxua.Bizirik)
            {
                return;
            }

            Vector3 jatorria = _kanoia != null ? _kanoia.position : transform.position + Vector3.up * 1.4f;
            Vector3 helburua = _mehatxua.transform.position + Vector3.up * 1.2f;
            Vector3 norabidea = (helburua - jatorria).normalized;
            Tiroak++;
            Vector3 inpaktua = helburua;
            if (Physics.Linecast(jatorria, helburua, out RaycastHit horma, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                inpaktua = horma.point;
                Txinpartak(horma.point, horma.normal, 14);
            }
            else
            {
                Jotakoak++;
                _mehatxua.NpcKalteaJaso(new KalteInfo(KalteZona.Enborra, _tiroKaltea, helburua, norabidea), _kalteMuga, this);
            }

            TiroEfektuak(jatorria, norabidea, inpaktua);
        }

        /// <summary>Mutur-distira (txinpartak kanoian), tiro-izpia eta soinua.</summary>
        private void TiroEfektuak(Vector3 jatorria, Vector3 norabidea, Vector3 inpaktua)
        {
            Txinpartak(jatorria, norabidea, 5);
            if (_tiroIzpia != null)
            {
                _tiroIzpia.SetPosition(0, jatorria);
                _tiroIzpia.SetPosition(1, inpaktua);
                _tiroIzpia.enabled = true;
                _izpiaItzali = Time.time + 0.06f;
            }

            if (_audioa != null && _audioa.clip != null)
            {
                _audioa.pitch = Random.Range(0.75f, 0.85f);
                _audioa.PlayOneShot(_audioa.clip, 0.7f);
            }
        }

        private void LateUpdate()
        {
            if (!Bizirik)
            {
                return;
            }

            ArmaOrientatu();
            BuruaBiratu();
        }

        /// <summary>Fusila: Zaindu-n munstroari zuzen; bestela, behera eta aurrera (prest-jarrera).</summary>
        private void ArmaOrientatu()
        {
            if (_fusila == null)
            {
                return;
            }

            Vector3 norabidea = _etsaitua && _jokalaria != null ? _jokalaria.position + Vector3.up * 1.2f - _fusila.position
                : Egoera == NpcEgoera.Zaindu && _mehatxua != null
                ? _mehatxua.transform.position + Vector3.up * 1.2f - _fusila.position
                : Quaternion.AngleAxis(35f, transform.right) * transform.forward;
            if (norabidea.sqrMagnitude > 0.0001f)
            {
                _fusila.rotation = Quaternion.LookRotation(norabidea, Vector3.up);
            }
        }

        /// <summary>Burua jokalariari (Begiratu) edo munstroari (Zaindu) begira, animazioaren gainean eta mugatuta.</summary>
        private void BuruaBiratu()
        {
            if (_burua == null)
            {
                return;
            }

            Vector3? helburua = _etsaitua && _jokalaria != null ? _jokalaria.position + Vector3.up * 1.6f : Egoera switch
            {
                NpcEgoera.Begiratu when _jokalaria != null => _jokalaria.position + Vector3.up * 1.6f,
                NpcEgoera.Zaindu when _mehatxua != null => _mehatxua.transform.position + Vector3.up * 1.3f,
                _ => null,
            };
            _buruPisua = Mathf.MoveTowards(_buruPisua, helburua.HasValue ? 1f : 0f, 3f * Time.deltaTime);
            if (_buruPisua <= 0f || !helburua.HasValue)
            {
                return;
            }

            Vector3 nahia = helburua.Value - _burua.position;
            Vector3 mugatua = Vector3.RotateTowards(transform.forward, nahia.normalized, BuruAngelua * Mathf.Deg2Rad, 0f);
            Quaternion aldea = Quaternion.FromToRotation(transform.forward, mugatua);
            _burua.rotation = Quaternion.Slerp(Quaternion.identity, aldea, _buruPisua) * _burua.rotation;
        }

        /// <summary>Munstro bizirik eta alertatu hurbilena, ikusten direnak lehenengo (hormaren atzekoak ez dute ikusgai dagoena ezkutatzen).</summary>
        private Etsaia MehatxuHurbilena() =>
            FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude)
                // A7: soldaduentzat lo dauden munstroak (Zain) ez dira mehatxu (borrokak jokalariak pizten ditu); zientzialariek edozeini ihes.
                .Where(e => e.Bizirik && Vector3.Distance(e.transform.position, transform.position) <= 30f
                            && (_rola != NpcRola.Soldadua || e.Egoera != EtsaiEgoera.Zain)
                            // A12.8: eskolta: beste solairu batean dagoen eta ikusten ez den mehatxua ez (ezin dio heldu; jokalariari jarraitzen dio).
                            && (Laguna == null || Mathf.Abs(e.transform.position.y - transform.position.y) < 2.5f || Libre(e.transform.position)))
                .OrderBy(e => Libre(e.transform.position) ? 0 : 1)
                .ThenBy(e => (e.transform.position - transform.position).sqrMagnitude)
                .FirstOrDefault();

        /// <summary>Begietatik bularrera hormarik ez (trigger-ak eta Ignore Raycast geruza baztertuta).</summary>
        private bool Libre(Vector3 lekua) =>
            !Physics.Linecast(transform.position + Vector3.up * 1.6f, lekua + Vector3.up * 1.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);

        private static Vector3 Horizontala(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
