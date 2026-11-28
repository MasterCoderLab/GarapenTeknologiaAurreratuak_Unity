using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: munduan irakur daitekeen dokumentu bat (terminala, karpeta, tableta, oharra). Gertu "[E] Irakurri · Izenburua"; irakurtzean
    /// artxibora gehitzen da (lehen aldian haren ekintza: pista, bandera edo misio-helburua). Irakurri gabe dagoen bitartean,
    /// adierazlea (emisioa) distiratsuago dago.
    /// </summary>
    public sealed class DokumentuBilgarria : MonoBehaviour, INarratibaElementua
    {
        private static readonly int EmisioId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private DokumentuDatuak _dokumentua;
        [SerializeField] private float _erradioa = 1.8f;
        [SerializeField] private Renderer _adierazlea;
        [SerializeField] private Color _kolorea = new Color(0.25f, 0.85f, 1f);

        private MaterialPropertyBlock _mpb;
        private bool _irakurrita;

        public DokumentuDatuak Dokumentua => _dokumentua;

        public string Etiketa => _dokumentua == null ? string.Empty
            : $"{(NarratibaKudeatzailea.Egoera.Irakurrita(_dokumentua.Id) ? "Berriro irakurri" : "Irakurri")}  ·  {_dokumentua.Izenburua}";

        public Vector3 Kokapena => transform.position;

        public float Erradioa => _erradioa;

        public bool Erabilgarria => _dokumentua != null && isActiveAndEnabled;

        public void Konfiguratu(DokumentuDatuak dokumentua, Renderer adierazlea, float erradioa = 1.8f)
        {
            _dokumentua = dokumentua;
            _adierazlea = adierazlea;
            _erradioa = erradioa;
        }

        private void OnEnable() => NarratibaKudeatzailea.Erregistratu(this);

        private void OnDisable() => NarratibaKudeatzailea.Kendu(this);

        public void Erabili(NarratibaKudeatzailea kudeatzailea) => kudeatzailea.DokumentuaIrakurri(_dokumentua);

        private void Update()
        {
            if (_adierazlea == null || _dokumentua == null)
            {
                return;
            }

            bool irakurrita = NarratibaKudeatzailea.Egoera.Irakurrita(_dokumentua.Id);
            float pultsua = irakurrita ? 0.35f : 1.2f + 0.8f * Mathf.Sin(Time.unscaledTime * 3.1f);
            if (irakurrita == _irakurrita && irakurrita)
            {
                return;
            }

            _irakurrita = irakurrita;
            _mpb ??= new MaterialPropertyBlock();
            _adierazlea.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmisioId, _kolorea * pultsua);
            _adierazlea.SetPropertyBlock(_mpb);
        }
    }
}
