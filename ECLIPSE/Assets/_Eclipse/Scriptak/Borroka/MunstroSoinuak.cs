using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Munstroaren ahotsa, Etsaia-ren gertaeren arabera: orroa jokalaria antzematean (eta tarteka jarraitzean), marruma erasoan,
    /// mina kaltean (maiztasun mugatuarekin) eta heriotza. Soinu 3D posizionala, tonu aldakorrarekin, munstro bakoitza desberdin entzuteko.
    /// </summary>
    public sealed class MunstroSoinuak : MonoBehaviour
    {
        [SerializeField] private Etsaia _etsaia;
        [SerializeField] private AudioSource _iturria;
        [SerializeField] private AudioClip[] _orroak = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _erasoak = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _minak = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _heriotzak = System.Array.Empty<AudioClip>();
        [SerializeField] private Vector2 _orroTartea = new Vector2(3.5f, 7f);
        [SerializeField] private Vector2 _tonua = new Vector2(0.85f, 1.08f);

        private const float MinaTartea = 0.35f;
        private float _hurrengoOrroa;
        private float _azkenMina = float.NegativeInfinity;
        private float _libre;

        /// <summary>Jotako soinuak guztira eta azkenaren izena (probetarako).</summary>
        public int Jotakoak { get; private set; }

        public string AzkenSoinua { get; private set; } = string.Empty;

        /// <summary>A12.3: tonu-tartea (familiaren arabera).</summary>
        public void TonuaEzarri(float min, float max) => _tonua = new Vector2(min, max);

        public void Konfiguratu(Etsaia etsaia, AudioSource iturria, AudioClip[] orroak, AudioClip[] erasoak, AudioClip[] minak, AudioClip[] heriotzak)
        {
            _etsaia = etsaia;
            _iturria = iturria;
            _orroak = orroak;
            _erasoak = erasoak;
            _minak = minak;
            _heriotzak = heriotzak;
        }

        private void OnEnable()
        {
            if (_etsaia == null)
            {
                return;
            }

            _etsaia.EgoeraAldatua += EgoeraAldatua;
            _etsaia.KalteaJasoa += KalteaJasoa;
            _etsaia.Hildakoa += Hildakoa;
        }

        private void OnDisable()
        {
            if (_etsaia == null)
            {
                return;
            }

            _etsaia.EgoeraAldatua -= EgoeraAldatua;
            _etsaia.KalteaJasoa -= KalteaJasoa;
            _etsaia.Hildakoa -= Hildakoa;
        }

        private void EgoeraAldatua(Etsaia etsaia, EtsaiEgoera aurrekoa, EtsaiEgoera berria)
        {
            if (berria == EtsaiEgoera.Jarraitu && (aurrekoa == EtsaiEgoera.Zain || aurrekoa == EtsaiEgoera.Bilatu))
            {
                Jo(_orroak, "Orroa", 1f);
            }
            else if (berria == EtsaiEgoera.Eraso)
            {
                Jo(_erasoak, "Erasoa", 0.9f);
            }
        }

        private void KalteaJasoa(Etsaia etsaia, KalteInfo kaltea, bool txundituta)
        {
            if (Time.time - _azkenMina >= MinaTartea)
            {
                _azkenMina = Time.time;
                Jo(_minak, "Mina", txundituta ? 1f : 0.75f);
            }
        }

        private void Hildakoa(Etsaia etsaia) => Jo(_heriotzak, "Heriotza", 1f);

        private void Update()
        {
            // Jarraitzean, tarteka orroa (iturria libre dagoenean): mehatxua entzuten da ikusi aurretik.
            if (_etsaia != null && _etsaia.Egoera == EtsaiEgoera.Jarraitu && Time.time >= _hurrengoOrroa && Time.time >= _libre)
            {
                Jo(_orroak, "Orroa", 0.7f);
            }
        }

        /// <summary>A11.10 audioa v3: munstroaren ahots berriak (grabazio errealak, tonua jaitsita) mota bakoitzeko; bestela jatorrizkoak.</summary>
        private static AudioClip[] Ordezkoak(AudioClip[] jatorrizkoak, string mota)
        {
            if (Jokoa.SoinuLaguntzailea.Bertsioa < 3)
            {
                return jatorrizkoak;
            }

            AudioClip[] v3 = Jokoa.SoinuLaguntzailea.Multzoa($"{Jokoa.SoinuLaguntzailea.V3Karpeta}Munstroa/Munstroa_{mota}_", 4);
            return v3.Length > 0 ? v3 : jatorrizkoak;
        }

        private void Jo(AudioClip[] klipak, string mota, float bolumena)
        {
            klipak = Ordezkoak(klipak, mota);
            if (_iturria == null || klipak == null || klipak.Length == 0)
            {
                return;
            }

            AudioClip klipa = klipak[Random.Range(0, klipak.Length)];
            if (klipa == null)
            {
                return;
            }

            _iturria.pitch = Random.Range(_tonua.x, _tonua.y);
            _iturria.PlayOneShot(klipa, bolumena);
            _hurrengoOrroa = Time.time + Random.Range(_orroTartea.x, _orroTartea.y);
            _libre = Time.time + klipa.length / _iturria.pitch;
            Jotakoak++;
            AzkenSoinua = klipa.name;
        }
    }
}
