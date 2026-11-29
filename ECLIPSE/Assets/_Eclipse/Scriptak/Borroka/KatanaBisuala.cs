using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A11: katanaren bisuala eta soinuak (PF_Katana-ren erroan; erroa heldulekuan dago). KatanaTresna-k konfiguratzen du eta
    /// JokalariKatana-k gidatzen du: soinuak, ertzaren distira (karga) eta arrastoa. Ez du jokoaren logikarik.
    /// </summary>
    public sealed class KatanaBisuala : MonoBehaviour
    {
        [SerializeField] private Transform _palaOinarria;
        [SerializeField] private Transform _punta;
        [SerializeField] private Renderer _errendatzailea;
        [SerializeField] private int _ertzaIndizea = -1;
        [SerializeField] private Color _ertzaEmisioa = new Color(0.25f, 0.85f, 1f) * 2.4f;
        [SerializeField] private Material _arrastoMateriala;
        [SerializeField] private AudioClip _atera;
        [SerializeField] private AudioClip _gorde;
        [SerializeField] private AudioClip _metala;
        [SerializeField] private AudioClip _karga;
        [SerializeField] private AudioClip _txistuAstuna;
        [SerializeField] private AudioClip[] _txistuak = new AudioClip[0];
        [SerializeField] private AudioClip[] _kolpeak = new AudioClip[0];

        private AudioSource _iturria;
        private AudioSource _kargaIturria;
        private MaterialPropertyBlock _mpb;
        private EzpataArrastoa _arrastoa;
        private float _distira = -1f;

        public Transform PalaOinarria => _palaOinarria;

        public Transform Punta => _punta;

        public EzpataArrastoa Arrastoa => _arrastoa;

        /// <summary>Soinuen bolumen orokorra (JokoAukerak-ekin bat).</summary>
        public float Bolumena { get; set; } = 1f;

        /// <summary>Editoreko tresnak deitzen du (SerializedObject-en ordez, probetan ere erabilgarria).</summary>
        public void Konfiguratu(Transform palaOinarria, Transform punta, Renderer errendatzailea, int ertzaIndizea, Material arrastoMateriala,
            AudioClip atera, AudioClip gorde, AudioClip metala, AudioClip karga, AudioClip txistuAstuna, AudioClip[] txistuak, AudioClip[] kolpeak)
        {
            _palaOinarria = palaOinarria;
            _punta = punta;
            _errendatzailea = errendatzailea;
            _ertzaIndizea = ertzaIndizea;
            _arrastoMateriala = arrastoMateriala;
            _atera = atera;
            _gorde = gorde;
            _metala = metala;
            _karga = karga;
            _txistuAstuna = txistuAstuna;
            _txistuak = txistuak ?? new AudioClip[0];
            _kolpeak = kolpeak ?? new AudioClip[0];
        }

        private void Awake()
        {
            _iturria = gameObject.AddComponent<AudioSource>();
            _iturria.playOnAwake = false;
            _iturria.spatialBlend = 0.85f;
            _iturria.minDistance = 2f;
            _iturria.maxDistance = 25f;
            _kargaIturria = gameObject.AddComponent<AudioSource>();
            _kargaIturria.playOnAwake = false;
            _kargaIturria.loop = true;
            _kargaIturria.clip = _karga;
            _kargaIturria.spatialBlend = 0.85f;
            _kargaIturria.volume = 0f;
            _mpb = new MaterialPropertyBlock();
            if (_palaOinarria != null && _punta != null && _arrastoMateriala != null)
            {
                _arrastoa = EzpataArrastoa.Sortu(_palaOinarria, _punta, _arrastoMateriala);
            }

            DistiraEzarri(0f);
        }

        private void OnDestroy()
        {
            if (_arrastoa != null)
            {
                Destroy(_arrastoa.gameObject);
            }

            if (_txinpartak != null)
            {
                Destroy(_txinpartak.gameObject);
            }

            if (_txinpartaMateriala != null)
            {
                Destroy(_txinpartaMateriala);
            }
        }

        public void Atera() => Jo(_atera, 0.8f, 1f);

        public void Gorde() => Jo(_gorde, 0.7f, 1f);

        /// <summary>Erasoaren txistua: 0..2 arinak, 3 astuna.</summary>
        public void Txistua(int urratsa)
        {
            AudioClip klipa = urratsa == 3 || _txistuak.Length == 0 ? _txistuAstuna : _txistuak[Mathf.Abs(urratsa) % _txistuak.Length];
            Jo(klipa, urratsa == 3 ? 0.95f : 0.75f, Random.Range(0.94f, 1.08f));
        }

        /// <summary>Kolpea: haragia (etsaia) edo metala (horma, armadura).</summary>
        public void Kolpea(bool metala)
        {
            AudioClip klipa = metala || _kolpeak.Length == 0 ? _metala : _kolpeak[Random.Range(0, _kolpeak.Length)];
            Jo(klipa, 0.95f, Random.Range(0.92f, 1.06f));
        }

        /// <summary>A12.1: defentsako soinua (blokeoa, parada, goarda hautsia, kontraerasoa): Resources bidea, katanaren iturritik (3D).</summary>
        public void DefentsaSoinua(string bidea, float bolumena, float tonua)
        {
            AudioClip klipa = Jokoa.SoinuLaguntzailea.Klipa(bidea);
            if (_iturria == null || klipa == null)
            {
                return;
            }

            _iturria.pitch = tonua;
            _iturria.PlayOneShot(klipa, bolumena * Bolumena);
        }

        private ParticleSystem _txinpartak;
        private Material _txinpartaMateriala;

        /// <summary>
        /// A12.1: talka-txinpartak (blokeoa, parada). Partikula-sistema bakarra katana bakoitzeko (Emit, objekturik sortu gabe), arrastoaren
        /// material berarekin (partikula-shaderra); kolorea igorpenean.
        /// </summary>
        public void Txinpartak(Vector3 lekua, Vector3 norabidea, int kopurua, Color kolorea, float abiadura = 1f)
        {
            if (_arrastoMateriala == null)
            {
                return;
            }

            if (_txinpartak == null)
            {
                var o = new GameObject("Katana_Txinpartak") { layer = 2 };
                o.transform.SetParent(transform.parent, false);
                _txinpartak = o.AddComponent<ParticleSystem>();
                _txinpartak.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule m = _txinpartak.main;
                m.playOnAwake = false;
                m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
                m.gravityModifier = 1.3f;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.maxParticles = 96;
                ParticleSystem.EmissionModule e = _txinpartak.emission;
                e.rateOverTime = 0f;
                ParticleSystem.ShapeModule sh = _txinpartak.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 40f;
                sh.radius = 0.02f;
                var r = o.GetComponent<ParticleSystemRenderer>();
                // Arrastoaren materiala ziana da: kopia zuria, kolorea partikula bakoitzean (EmitParams) eman dadin.
                _txinpartaMateriala = new Material(_arrastoMateriala) { name = "M_Katana_Txinpartak (runtime)" };
                foreach (string izena in new[] { "_BaseColor", "_Color", "_TintColor" })
                {
                    if (_txinpartaMateriala.HasProperty(izena))
                    {
                        _txinpartaMateriala.SetColor(izena, Color.white);
                    }
                }

                r.sharedMaterial = _txinpartaMateriala;
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 2.5f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _txinpartak.transform.SetPositionAndRotation(lekua, Quaternion.LookRotation(norabidea.sqrMagnitude > 1e-4f ? norabidea : Vector3.up));
            var p = new ParticleSystem.EmitParams { startColor = kolorea, applyShapeToPosition = true };
            for (int i = 0; i < kopurua; i++)
            {
                p.velocity = Quaternion.Euler(Random.Range(-35f, 35f), Random.Range(-35f, 35f), 0f) * _txinpartak.transform.forward * Random.Range(1.5f, 5.5f) * abiadura;
                _txinpartak.Emit(p, 1);
            }
        }

        /// <summary>Arrastoa aktibatu edo desaktibatu (eraso aktiboan bakarrik).</summary>
        public void ArrastoaEzarri(bool aktibo, bool astuna = false)
        {
            if (_arrastoa == null)
            {
                return;
            }

            _arrastoa.Aktibo = aktibo;
            _arrastoa.Iraupena = astuna ? 0.18f : 0.13f;
        }

        /// <summary>Karga (0..1): ertzaren distira eta burrunba. 0: isilik eta distira normala.</summary>
        public void KargaEzarri(float karga)
        {
            DistiraEzarri(karga);
            if (_kargaIturria == null || _karga == null)
            {
                return;
            }

            if (karga <= 0f)
            {
                if (_kargaIturria.isPlaying)
                {
                    _kargaIturria.Stop();
                }

                return;
            }

            if (!_kargaIturria.isPlaying)
            {
                _kargaIturria.Play();
            }

            _kargaIturria.volume = Bolumena * Mathf.Lerp(0.15f, 0.55f, karga);
            _kargaIturria.pitch = Mathf.Lerp(0.85f, 1.35f, karga);
        }

        private void DistiraEzarri(float karga)
        {
            if (_errendatzailea == null || _ertzaIndizea < 0 || Mathf.Approximately(karga, _distira))
            {
                return;
            }

            _distira = karga;
            _errendatzailea.GetPropertyBlock(_mpb, _ertzaIndizea);
            _mpb.SetColor("_EmissionColor", _ertzaEmisioa * Mathf.Lerp(1f, 3.2f, karga));
            _errendatzailea.SetPropertyBlock(_mpb, _ertzaIndizea);
        }

        private void Jo(AudioClip klipa, float bolumena, float tonua)
        {
            // A11 audioa v2: ordezkoa (aldaerak) badago.
            klipa = Jokoa.SoinuLaguntzailea.Ordezkatu(klipa);
            if (_iturria == null || klipa == null)
            {
                return;
            }

            _iturria.pitch = tonua;
            _iturria.PlayOneShot(klipa, bolumena * Bolumena);
        }
    }
}
