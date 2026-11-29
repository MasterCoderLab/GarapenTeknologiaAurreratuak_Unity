using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Munstroaren jarrera, animazioaren gainean (LateUpdate): bizkarra makurtuta, lepoa aurrera, burua gora begira, sorbaldak aurrera eta
    /// arnasa. Kolpe bakoitzean atzera-astindu bat, tiroaren norabidean, pixkanaka itzaltzen dena (txunditu gabe ere inpaktua ikusten da).
    /// Klip humanoide berak (UAL, CC0) erabiltzen ditu: gizakiaren mugimendua munstro-silueta bihurtzen du, animazio berririk gabe.
    /// A12.12 (infektatu aurreratuak, <see cref="JarreraDatuak"/>): asimetria iraunkorra (burua okertuta, eskoliosia, sorbalda bat gora, beso bat
    /// zintzilik) eta mugimendu anormalak (dardara txandakakoa, buru-kolpe bat-batekoak, beso-tirabirak, herrena ibiltzean). Parametro horiek 0
    /// direnean (familia berriak, nagusia) jokabidea A12.4-koa da.
    /// </summary>
    public sealed class MunstroJarrera : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private Etsaia _etsaia;
        [Tooltip("Bizkarra aurrera (gradu, bizkarrezurra + bularra).")]
        [SerializeField] private float _makurdura = 26f;
        [SerializeField] private float _lepoa = 16f;
        [Tooltip("Burua gora (negatiboa), begirada aurrera mantentzeko.")]
        [SerializeField] private float _burua = -30f;
        [SerializeField] private float _sorbaldak = 14f;
        [SerializeField] private float _arnasa = 2.5f;
        [SerializeField] private float _kolpeAngelua = 18f;

        private Transform _bizkarra;
        private Transform _bularra;
        private Transform _lepoaH;
        private Transform _buruaH;
        private Transform _klabikulaE;
        private Transform _klabikulaS;
        private float _kolpea;
        private float _bihurdura;
        private float _fasea;

        /// <summary>Uneko kolpe-astinduaren angelua (gradu; probetarako).</summary>
        public float KolpeAngelua => _kolpea;

        [Tooltip("A12.4: tirabira-kolpeen anplitudea (gradu; soldadu ustelak: burua eta sorbalda bat-batean). 0: ez.")]
        [SerializeField] private float _tirabira;

        private float _tirabiraUnea;
        private Vector2 _tirabiraHelburua;
        private Vector2 _tirabiraUnekoa;
        private float _hilPisua = 1f;

        [Header("A12.12: asimetria eta mugimendu anormalak (0: ez)")]
        [SerializeField] private float _buruOkerra;
        [SerializeField] private float _bizkarAlboa;
        [SerializeField] private float _sorbaldaAsimetria;
        [Range(0f, 1f)] [SerializeField] private float _besoZintzilik;
        [SerializeField] private bool _besoEzkerra = true;
        [SerializeField] private float _dardara;
        [SerializeField] private float _buruKolpea;
        [SerializeField] private float _herrena;
        [SerializeField] private float _besoTirabira;

        private Transform _aldaka;
        private Transform _besoGoiaE;
        private Transform _besoGoiaS;
        private Transform _besoBeheaE;
        private Transform _besoBeheaS;
        private Transform _eskuaE;
        private Transform _eskuaS;
        private NavMeshAgent _agentea;
        private float _kolpeHurrengoa;
        private float _kolpeHelburua;
        private float _kolpeUnekoa;
        private float _herrenFasea;
        private Vector2 _besoTirabiraHelburua;
        private Vector2 _besoTirabiraUnekoa;
        private float _erasoPisua;

        /// <summary>A12.12: asimetria edo mugimendu anormalak aktibo (probetarako).</summary>
        public bool Anormala => _buruOkerra != 0f || _bizkarAlboa != 0f || _sorbaldaAsimetria != 0f || _besoZintzilik > 0f || _dardara > 0f
                                || _buruKolpea > 0f || _herrena > 0f || _besoTirabira > 0f;

        /// <summary>A12.12: parametro guztiak (familia eta itxuraren arabera, <see cref="EtsaiFamiliak.Jarrera"/>).</summary>
        public void Parametroak(JarreraDatuak d)
        {
            Parametroak(d.Makurdura, d.Lepoa, d.Burua, d.Sorbaldak, d.Arnasa, d.KolpeAngelua, d.Tirabira);
            _buruOkerra = d.BuruOkerra;
            _bizkarAlboa = d.BizkarAlboa;
            _sorbaldaAsimetria = d.SorbaldaAsimetria;
            _besoZintzilik = d.BesoZintzilik;
            _besoEzkerra = d.BesoEzkerra;
            _dardara = d.Dardara;
            _buruKolpea = d.BuruKolpea;
            _herrena = d.Herrena;
            _besoTirabira = d.BesoTirabira;
        }

        /// <summary>A12.4: jarreraren parametroak (familiaren arabera), Awake ondoren ere.</summary>
        public void Parametroak(float makurdura, float lepoa, float burua, float sorbaldak, float arnasa, float kolpeAngelua, float tirabira)
        {
            _makurdura = makurdura;
            _lepoa = lepoa;
            _burua = burua;
            _sorbaldak = sorbaldak;
            _arnasa = arnasa;
            _kolpeAngelua = kolpeAngelua;
            _tirabira = tirabira;
        }

        public void Konfiguratu(Animator animatzailea, Etsaia etsaia)
        {
            _animator = animatzailea;
            _etsaia = etsaia;
            HezurrakBilatu();
        }

        private void Awake()
        {
            _fasea = Random.value * 10f;
            // A12.10: runtime-n gehitzean (AddComponent: familiak, nagusia) Awake Konfiguratu baino lehen exekutatzen da; orduan hezurrak
            // Konfiguratu-n bilatzen dira (lehen, hezurrik gabe, jarrerak ez zuen ezer egiten). Egiaztapena Start-en.
            HezurrakBilatu();
        }

        private void Start()
        {
            if (_animator == null || !_animator.isHuman || _bizkarra == null)
            {
                Debug.LogWarning($"ECL_BORROKA_OHARRA {name}: MunstroJarrera-k Animator humanoidea behar du; jarrera desgaituta.");
                enabled = false;
            }
        }

        private void HezurrakBilatu()
        {
            if (_animator == null || !_animator.isHuman)
            {
                return;
            }

            _bizkarra = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _bularra = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _lepoaH = _animator.GetBoneTransform(HumanBodyBones.Neck);
            _buruaH = _animator.GetBoneTransform(HumanBodyBones.Head);
            _klabikulaE = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            _klabikulaS = _animator.GetBoneTransform(HumanBodyBones.RightShoulder);
            _aldaka = _animator.GetBoneTransform(HumanBodyBones.Hips);
            _besoGoiaE = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _besoGoiaS = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _besoBeheaE = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _besoBeheaS = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _eskuaE = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _eskuaS = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _agentea = GetComponent<NavMeshAgent>();
        }

        private void OnEnable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa += KolpeaJaso;
            }
        }

        private void OnDisable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa -= KolpeaJaso;
            }
        }

        private void KolpeaJaso(Etsaia etsaia, KalteInfo kaltea, bool txundituta)
        {
            Vector3 n = kaltea.Norabidea;
            n.y = 0f;
            if (n.sqrMagnitude < 0.0001f)
            {
                return;
            }

            n.Normalize();
            // Aurretik jota (norabidea aurrerakoaren aurkakoa): atzera makurtu. Albotik: bihurdura.
            float indarra = txundituta ? 1.4f : 1f;
            _kolpea = Mathf.Clamp(_kolpea + Vector3.Dot(n, transform.forward) * _kolpeAngelua * indarra, -_kolpeAngelua * 1.6f, _kolpeAngelua * 1.6f);
            _bihurdura = Mathf.Clamp(_bihurdura + Vector3.Dot(n, transform.right) * _kolpeAngelua * 0.8f * indarra, -_kolpeAngelua, _kolpeAngelua);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float itzali = 1f - Mathf.Exp(-9f * dt);
            // A12.5: hilda: jarrera eta arnasa itzali (gorpuak ez du arnasarik hartzen; heriotza-animazioa garbi ikusten da).
            _hilPisua = Mathf.MoveTowards(_hilPisua, _etsaia != null && !_etsaia.Bizirik ? 0f : 1f, dt / 0.4f);
            if (_hilPisua <= 0f)
            {
                return;
            }

            if (_tirabira > 0f)
            {
                if (Time.time >= _tirabiraUnea)
                {
                    _tirabiraUnea = Time.time + Random.Range(0.9f, 3.2f);
                    _tirabiraHelburua = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * _tirabira;
                    if (_besoTirabira > 0f && Random.value < 0.6f)
                    {
                        _besoTirabiraHelburua = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * _besoTirabira;
                    }
                }

                _besoTirabiraHelburua = Vector2.Lerp(_besoTirabiraHelburua, Vector2.zero, 1f - Mathf.Exp(-5f * dt));
                _besoTirabiraUnekoa = Vector2.Lerp(_besoTirabiraUnekoa, _besoTirabiraHelburua, 1f - Mathf.Exp(-45f * dt));

                _tirabiraHelburua = Vector2.Lerp(_tirabiraHelburua, Vector2.zero, 1f - Mathf.Exp(-6f * dt));
                _tirabiraUnekoa = Vector2.Lerp(_tirabiraUnekoa, _tirabiraHelburua, 1f - Mathf.Exp(-40f * dt));
            }
            _kolpea = Mathf.Lerp(_kolpea, 0f, itzali);
            _bihurdura = Mathf.Lerp(_bihurdura, 0f, itzali);
            float arnasa = Mathf.Sin((Time.time + _fasea) * 2.2f) * _arnasa;
            Vector3 eskuina = transform.right;
            Vector3 gora = transform.up;
            float makurdura = _makurdura + arnasa;
            float w = _hilPisua;
            Biratu(_bizkarra, eskuina, (makurdura * 0.45f + _kolpea * 0.5f) * w);
            Biratu(_bularra, eskuina, (makurdura * 0.55f + _kolpea * 0.5f) * w);
            Biratu(_bularra, gora, _bihurdura * w);
            Biratu(_lepoaH, eskuina, _lepoa * w);
            Biratu(_buruaH, eskuina, (_burua - arnasa * 0.5f + _tirabiraUnekoa.y) * w);
            Biratu(_buruaH, transform.forward, _tirabiraUnekoa.x * w);
            Biratu(_klabikulaE, gora, (_sorbaldak + _tirabiraUnekoa.x * 0.5f) * w);
            Biratu(_klabikulaS, gora, -_sorbaldak * w);
            if (Anormala)
            {
                Anormalak(dt, w, eskuina, gora, transform.forward);
            }
        }

        /// <summary>
        /// A12.12: asimetria eta mugimendu anormalak, animazioaren eta A12.4-ko jarreraren gainean. Zeinuak (Unity, ezkerreko eskua): aurreranzko
        /// ardatzaren inguruko angelu positiboak eskuina gora eramaten du; beraz, eskuinerantz okertzeko angelu negatiboa.
        /// </summary>
        private void Anormalak(float dt, float w, Vector3 eskuina, Vector3 gora, Vector3 aurrea)
        {
            float t = Time.time + _fasea;
            // 1. Asimetria iraunkorra.
            Biratu(_bizkarra, aurrea, -_bizkarAlboa * 0.5f * w);
            Biratu(_bularra, aurrea, -_bizkarAlboa * 0.5f * w);
            Biratu(_buruaH, aurrea, -_buruOkerra * w);
            Biratu(_klabikulaS, aurrea, _sorbaldaAsimetria * w);
            Biratu(_klabikulaE, aurrea, _sorbaldaAsimetria * 0.6f * w);

            // 2. Beso zintzilik: goiko besoa behera (pixka bat aurrera eta kanpora) eta ukondoa ia luzatuta. Erasoan askatu egiten da
            //    (atzaparkadaren animazioa ikusten da; besoa ez da gorputzari itsatsita geratzen).
            _erasoPisua = Mathf.MoveTowards(_erasoPisua, _etsaia != null && _etsaia.Egoera == EtsaiEgoera.Eraso ? 1f : 0f, dt / 0.15f);
            float zintzilik = _besoZintzilik * (1f - 0.65f * _erasoPisua);
            Transform goia = _besoEzkerra ? _besoGoiaE : _besoGoiaS;
            Transform behea = _besoEzkerra ? _besoBeheaE : _besoBeheaS;
            Transform eskua = _besoEzkerra ? _eskuaE : _eskuaS;
            if (_besoZintzilik > 0f && goia != null && behea != null)
            {
                Vector3 alde = _besoEzkerra ? -eskuina : eskuina;
                Vector3 norabidea = (behea.position - goia.position).normalized;
                Vector3 helburua = (-gora * 0.93f + aurrea * 0.14f + alde * 0.12f).normalized;
                goia.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(norabidea, helburua), zintzilik * w) * goia.rotation;
                if (eskua != null)
                {
                    Vector3 nb = (eskua.position - behea.position).normalized;
                    Vector3 hb = (behea.position - goia.position).normalized;
                    Quaternion zuzendu = Quaternion.FromToRotation(nb, Vector3.Slerp(nb, hb, 0.75f));
                    behea.rotation = Quaternion.Slerp(Quaternion.identity, zuzendu, zintzilik * w) * behea.rotation;
                }
            }

            // 3. Dardara txandakakoa (Perlin-ez piztu/itzali): burua, bularra eta besoak.
            if (_dardara > 0f)
            {
                float inguratzailea = Mathf.Clamp01((Mathf.PerlinNoise(t * 0.35f, _fasea) - 0.45f) * 4f);
                float a = _dardara * inguratzailea * w;
                float s1 = Mathf.Sin(t * 58.4f), s2 = Mathf.Sin(t * 73.5f + 1.3f);
                Biratu(_buruaH, eskuina, a * s1);
                Biratu(_buruaH, gora, a * 0.8f * s2);
                Biratu(_bularra, aurrea, a * 0.4f * s2);
                Biratu(_besoGoiaE, aurrea, a * 1.2f * s2);
                Biratu(_besoGoiaS, aurrea, -a * 1.2f * s1);
            }

            // 4. Buru-kolpeak: bat-batean alborantz begiratu, eutsi (0,3–0,9 s) eta itzuli; tartea 1,8–5,5 s.
            if (_buruKolpea > 0f)
            {
                if (Time.time >= _kolpeHurrengoa)
                {
                    bool itzuli = _kolpeHelburua != 0f;
                    _kolpeHelburua = itzuli ? 0f : Random.Range(0.55f, 1f) * _buruKolpea * (Random.value < 0.5f ? -1f : 1f);
                    _kolpeHurrengoa = Time.time + (itzuli ? Random.Range(1.8f, 5.5f) : Random.Range(0.3f, 0.9f));
                }

                _kolpeUnekoa = Mathf.Lerp(_kolpeUnekoa, _kolpeHelburua, 1f - Mathf.Exp(-30f * dt));
                Biratu(_lepoaH, gora, _kolpeUnekoa * 0.4f * w);
                Biratu(_buruaH, gora, _kolpeUnekoa * 0.6f * w);
            }

            // 5. Beso-tirabirak (tirabira-kolpeen une berean).
            if (_besoTirabira > 0f)
            {
                Biratu(_besoGoiaE, eskuina, _besoTirabiraUnekoa.x * w);
                Biratu(_besoGoiaS, eskuina, _besoTirabiraUnekoa.y * w);
            }

            // 6. Herrena: ibiltzean, pauso-zikloaren erdian gorputz-enborra alde batera erori eta burua konpentsatu (oinak ukitu gabe: Foot IK).
            if (_herrena > 0f && _agentea != null && _agentea.enabled)
            {
                float v = _agentea.velocity.magnitude;
                _herrenFasea += dt * v / 1.15f * Mathf.PI * 2f;
                float erortzea = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_herrenFasea)), 2f) * _herrena * Mathf.Clamp01(v / 1.2f) * w;
                Biratu(_bizkarra, aurrea, -erortzea);
                Biratu(_bularra, eskuina, erortzea * 0.5f);
                Biratu(_buruaH, aurrea, erortzea * 0.5f);
            }
        }

        private static void Biratu(Transform hezurra, Vector3 ardatza, float graduak)
        {
            if (hezurra != null)
            {
                hezurra.rotation = Quaternion.AngleAxis(graduak, ardatza) * hezurra.rotation;
            }
        }
    }
}
