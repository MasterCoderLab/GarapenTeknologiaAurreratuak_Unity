using System.Linq;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14.5: azterketa-terminala (M1: Java azterketa finala; M2: datu-basearen gorabehera). Elkarrizketa bat irekitzen du sistemaren
    /// hizlariarekin (NPC-rik gabe), A14-ko kode-panela eta erantzunak (teklatua, sagua, mandoa) erabiliz. Erabilgarria banderetako edozein
    /// dagoenean (adib. Iruzkieta lagun edo garaituta) eta "eginda" bandera jarri arte; bestela, etiketak zer falta den esaten du.
    /// Pantailak egoera erakusten du: itzalita (zian ahula), prest (anbarra taupadaka) edo gaindituta (berdea).
    /// </summary>
    public sealed class AzterketaTerminala : MonoBehaviour, INarratibaElementua
    {
        private static readonly int EmisioaId = Shader.PropertyToID("_EmissionColor");
        private static readonly int OinarriaId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ElkarrizketaDatuak _elkarrizketa;
        [SerializeField] private Renderer _pantaila;
        [SerializeField] private string _izena = "Azterketa-terminala";
        [SerializeField] private string[] _baldintzak = new string[0];
        [SerializeField] private string _eginda = string.Empty;
        [SerializeField] private string _blokeatuta = string.Empty;
        [SerializeField] private float _erradioa = 2.0f;
        private MaterialPropertyBlock _mpb;

        public ElkarrizketaDatuak Elkarrizketa => _elkarrizketa;

        public string Etiketa => Eginda ? $"{_izena}  ·  GAINDITUTA" : Erabilgarria ? $"Erabili  ·  {_izena}" : $"{_izena}  ·  {_blokeatuta}";

        /// <summary>Jokalaria terminalaren aurrean (pantailaren aldean).</summary>
        public Vector3 Kokapena => transform.position + transform.forward * 0.7f;

        public float Erradioa => _erradioa;

        public string EginBandera => _eginda;

        /// <summary>Erabiltzeko baldintzak, irakurtzeko (edozein bandera nahikoa; hutsik: beti prest).</summary>
        public System.Collections.Generic.IReadOnlyList<string> Baldintzak => _baldintzak ?? new string[0];

        /// <summary>Baldintzetako bat beteta (hutsik: beti).</summary>
        public bool Prest => _baldintzak == null || _baldintzak.Length == 0 || _baldintzak.Any(b => NarratibaKudeatzailea.Egoera.Bandera(b));

        public bool Eginda => !string.IsNullOrEmpty(_eginda) && NarratibaKudeatzailea.Egoera.Bandera(_eginda);

        public bool Erabilgarria => _elkarrizketa != null && isActiveAndEnabled && Prest && !Eginda;

        /// <summary>Editoreko tresnak (LanaTresna) konfiguratzen du.</summary>
        public void Konfiguratu(ElkarrizketaDatuak elkarrizketa, Renderer pantaila, string izena, string[] baldintzak, string eginda, string blokeatuta)
        {
            _elkarrizketa = elkarrizketa;
            _pantaila = pantaila;
            _izena = izena;
            _baldintzak = baldintzak ?? new string[0];
            _eginda = eginda ?? string.Empty;
            _blokeatuta = blokeatuta ?? string.Empty;
        }

        private void OnEnable() => NarratibaKudeatzailea.Erregistratu(this);

        private void OnDisable() => NarratibaKudeatzailea.Kendu(this);

        public void Erabili(NarratibaKudeatzailea kudeatzailea) => kudeatzailea.ElkarrizketaHasi(_elkarrizketa, null);

        private void Update()
        {
            if (_pantaila == null)
            {
                return;
            }

            _mpb ??= new MaterialPropertyBlock();
            // Pantaila ilun samarra (testuak darama distira): gaindituta berde ahula; prest anbar taupadaka; bestela zian itzalia.
            float pultsua = 0.7f + 0.3f * Mathf.Sin(Time.time * 3.2f);
            Color kolorea = Eginda ? new Color(0.2f, 0.9f, 0.45f) * 0.18f : Erabilgarria ? new Color(1f, 0.62f, 0.15f) * (0.3f * pultsua) : new Color(0.15f, 0.55f, 0.7f) * 0.1f;
            _pantaila.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmisioaId, kolorea);
            _mpb.SetColor(OinarriaId, new Color(0.02f, 0.03f, 0.04f));
            _pantaila.SetPropertyBlock(_mpb);
        }
    }
}
