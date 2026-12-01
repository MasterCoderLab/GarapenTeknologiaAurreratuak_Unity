using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14.2: XANI-ren terminala (M3, iparraldeko kontrol gela): XML proba. Topaketaren ondoren erabilgarria ("xani_proba" bandera) eta
    /// eraldaketara arte ("xani_etsai"). Erabiltzean proba-elkarrizketa irekitzen du XANI hizlari gisa (erretratua eta ahotsa); erantzunak
    /// teklatuarekin, saguarekin edo mandoarekin. Pantailak egoera erakusten du: itzalita, anbarra (prest) edo gorria (eraldaketa).
    /// </summary>
    public sealed class XaniTerminala : MonoBehaviour, INarratibaElementua
    {
        public const string ProbaBandera = "xani_proba";
        public const string EtsaiBandera = "xani_etsai";
        private static readonly int EmisioaId = Shader.PropertyToID("_EmissionColor");
        private static readonly int OinarriaId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ElkarrizketaDatuak _elkarrizketa;
        [SerializeField] private Renderer _pantaila;
        [SerializeField] private float _erradioa = 2.0f;
        private MaterialPropertyBlock _mpb;

        public ElkarrizketaDatuak Elkarrizketa => _elkarrizketa;

        public string Etiketa => Erabilgarria ? "Erabili  ·  XANI-ren terminala: XML proba" : "XANI-ren terminala";

        /// <summary>Jokalaria terminalaren aurrean (pantailaren aldean).</summary>
        public Vector3 Kokapena => transform.position + transform.forward * 0.7f;

        public float Erradioa => _erradioa;

        public bool Erabilgarria => _elkarrizketa != null && isActiveAndEnabled && NarratibaKudeatzailea.Egoera.Bandera(ProbaBandera)
                                    && !NarratibaKudeatzailea.Egoera.Bandera(EtsaiBandera);

        public void Konfiguratu(ElkarrizketaDatuak elkarrizketa, Renderer pantaila)
        {
            _elkarrizketa = elkarrizketa;
            _pantaila = pantaila;
        }

        private void OnEnable() => NarratibaKudeatzailea.Erregistratu(this);

        private void OnDisable() => NarratibaKudeatzailea.Kendu(this);

        public void Erabili(NarratibaKudeatzailea kudeatzailea)
        {
            XaniKontrola xani = FindAnyObjectByType<XaniKontrola>();
            kudeatzailea.ElkarrizketaHasi(_elkarrizketa, xani != null ? xani.Elkarrizketa : null);
        }

        private void Update()
        {
            if (_pantaila == null)
            {
                return;
            }

            _mpb ??= new MaterialPropertyBlock();
            bool etsai = NarratibaKudeatzailea.Egoera.Bandera(EtsaiBandera);
            bool prest = Erabilgarria;
            // Pantaila ilun samarra (testuak darama distira): prest = anbar ahula taupadaka; eraldaketaren ondoren gorri ahula; bestela zian itzalia.
            float pultsua = 0.7f + 0.3f * Mathf.Sin(Time.time * 3.2f);
            Color kolorea = etsai ? new Color(1f, 0.1f, 0.08f) * 0.22f : prest ? new Color(1f, 0.62f, 0.15f) * (0.3f * pultsua) : new Color(0.15f, 0.55f, 0.7f) * 0.1f;
            _pantaila.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmisioaId, kolorea);
            _mpb.SetColor(OinarriaId, new Color(0.02f, 0.03f, 0.04f));
            _pantaila.SetPropertyBlock(_mpb);
        }
    }
}
