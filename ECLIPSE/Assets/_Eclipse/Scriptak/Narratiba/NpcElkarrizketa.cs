using Eclipse.Proba;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: hitz egin daitekeen NPC bat. Gertu (Erradioa) "[E] Hitz egin · Izena" abisua; E-k elkarrizketa hasten du. Elkarrizketan:
    /// NPC-a jokalariarengana biratzen da, animatzailea denbora eskalatu gabean (jokoa pausatuta dago) eta erretratu bizia (kamera
    /// txiki bat buruaren aurrean, RenderTexture-ra; elkarrizketan bakarrik aktibo). Banderaz ezkutatu daiteke (adib. etsai bihurtu ondoren).
    /// </summary>
    public sealed class NpcElkarrizketa : MonoBehaviour, INarratibaElementua
    {
        [SerializeField] private ElkarrizketaDatuak _elkarrizketa;
        [SerializeField] private string _izena = string.Empty;
        [SerializeField] private float _erradioa = 2.4f;
        [SerializeField] private Transform _burua;
        [SerializeField] private string _ezkutatuBanderarekin = string.Empty;

        /// <summary>Bandera hau badago, beste elkarrizketa hau (adib. bigarren bisita: galdera gehiago).</summary>
        [SerializeField] private ElkarrizketaDatuak _ondorengoa;
        [SerializeField] private string _ondorengoBandera = string.Empty;
        private static readonly int HitzEgitenId = Animator.StringToHash("HitzEgiten");
        private static readonly int HaserreId = Animator.StringToHash("Haserre");

        private Camera _kamera;
        private Animator _an;
        private AnimatorUpdateMode _aurrekoModua;

        public string Izena => _izena;

        public ElkarrizketaDatuak Elkarrizketa => _elkarrizketa;

        public string Etiketa => $"Hitz egin  ·  {_izena}";

        public Vector3 Kokapena => transform.position;

        public float Erradioa => _erradioa;

        public bool Erabilgarria => _elkarrizketa != null && isActiveAndEnabled
                                    && (string.IsNullOrEmpty(_ezkutatuBanderarekin) || !NarratibaKudeatzailea.Egoera.Bandera(_ezkutatuBanderarekin));

        public RenderTexture Erretratua { get; private set; }

        public bool HitzEgiten { get; private set; }

        /// <summary>Kodez konfiguratzeko (tresnak eta probak).</summary>
        public void Konfiguratu(ElkarrizketaDatuak elkarrizketa, string izena, Transform burua, float erradioa = 2.4f, string ezkutatuBanderarekin = "",
            ElkarrizketaDatuak ondorengoa = null, string ondorengoBandera = "")
        {
            _ondorengoa = ondorengoa;
            _ondorengoBandera = ondorengoBandera ?? string.Empty;
            _elkarrizketa = elkarrizketa;
            _izena = izena;
            _burua = burua;
            _erradioa = erradioa;
            _ezkutatuBanderarekin = ezkutatuBanderarekin ?? string.Empty;
        }

        private void OnEnable() => NarratibaKudeatzailea.Erregistratu(this);

        private void OnDisable() => NarratibaKudeatzailea.Kendu(this);

        private void OnDestroy()
        {
            if (Erretratua != null)
            {
                Erretratua.Release();
                Destroy(Erretratua);
            }
        }

        /// <summary>Uneko elkarrizketa: ondorengoa bere bandera badago, bestela lehena.</summary>
        public ElkarrizketaDatuak UnekoElkarrizketa =>
            _ondorengoa != null && !string.IsNullOrEmpty(_ondorengoBandera) && NarratibaKudeatzailea.Egoera.Bandera(_ondorengoBandera) ? _ondorengoa : _elkarrizketa;

        public void Erabili(NarratibaKudeatzailea kudeatzailea) => kudeatzailea.ElkarrizketaHasi(UnekoElkarrizketa, this);

        /// <summary>Elkarrizketaren hasiera (kudeatzaileak deitzen du).</summary>
        public void ElkarrizketaHasi(NarratibaKudeatzailea kudeatzailea)
        {
            HitzEgiten = true;
            EsploratzaileKontrola j = FindAnyObjectByType<EsploratzaileKontrola>();
            if (j != null)
            {
                Vector3 norabidea = j.transform.position - transform.position;
                norabidea.y = 0f;
                if (norabidea.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(norabidea.normalized);
                }
            }

            _an = GetComponentInChildren<Animator>();
            if (_an != null)
            {
                _aurrekoModua = _an.updateMode;
                _an.updateMode = AnimatorUpdateMode.UnscaledTime;
                HitzEgitenEzarri(true);
            }

            ErretratuKamera(true);
        }

        /// <summary>A11.11: nodo berria (kudeatzaileak): alerta-nodoetan keinu urduria ("Haserre" parametroa, badago).</summary>
        public void NodoaAldatu(bool alerta)
        {
            if (_an != null)
            {
                BoolEzarri(HaserreId, alerta);
            }
        }

        public void ElkarrizketaAmaitu()
        {
            HitzEgiten = false;
            if (_an != null)
            {
                _an.updateMode = _aurrekoModua;
                HitzEgitenEzarri(false);
                BoolEzarri(HaserreId, false);
            }

            ErretratuKamera(false);
        }

        private void BoolEzarri(int id, bool balioa)
        {
            foreach (AnimatorControllerParameter p in _an.parameters)
            {
                if (p.nameHash == id && p.type == AnimatorControllerParameterType.Bool)
                {
                    _an.SetBool(id, balioa);
                    return;
                }
            }
        }

        private void HitzEgitenEzarri(bool balioa)
        {
            foreach (AnimatorControllerParameter p in _an.parameters)
            {
                if (p.nameHash == HitzEgitenId && p.type == AnimatorControllerParameterType.Bool)
                {
                    _an.SetBool(HitzEgitenId, balioa);
                    return;
                }
            }
        }

        /// <summary>
        /// A12.12: elkarrizketa-argia (pertsonaiak bakarrik, <see cref="Efektuak.PertsonaiArgiak"/>): aurpegiaren 3/4-tik, elkarrizketak irauten duen
        /// bitartean, kasko-argiarekin zein gabe aurpegia irakurgarri (neurtua: hura gabe 0,02–0,2) eta gainesposatu gabe (kasko-argia leunduta).
        /// </summary>
        private Light _gakoArgia;

        private void GakoArgia(bool aktibo)
        {
            FindAnyObjectByType<Efektuak.JokalariArgia>()?.Elkarrizketa(aktibo);
            if (!aktibo)
            {
                if (_gakoArgia != null)
                {
                    _gakoArgia.enabled = false;
                }

                return;
            }

            if (_gakoArgia == null)
            {
                var o = new GameObject("ElkarrizketaArgia") { layer = 2 };
                o.transform.SetParent(transform, false);
                _gakoArgia = o.AddComponent<Light>();
                _gakoArgia.type = LightType.Spot;
                _gakoArgia.color = new Color(1f, 0.91f, 0.8f);
                _gakoArgia.intensity = 0.9f;
                _gakoArgia.range = 3.5f;
                _gakoArgia.spotAngle = 80f;
                _gakoArgia.innerSpotAngle = 50f;
                _gakoArgia.shadows = LightShadows.None;
                Efektuak.PertsonaiArgiak.PertsonaiakBakarrik(_gakoArgia);
            }

            Vector3 burua = _burua != null ? _burua.position : transform.position + Vector3.up * 1.62f;
            _gakoArgia.transform.position = Efektuak.PertsonaiArgiak.GakoKokapena(burua, transform.forward, transform.right);
            _gakoArgia.transform.LookAt(burua);
            _gakoArgia.enabled = true;
        }

        private void ErretratuKamera(bool aktibo)
        {
            GakoArgia(aktibo);
            if (!aktibo)
            {
                if (_kamera != null)
                {
                    _kamera.enabled = false;
                }

                return;
            }

            if (Erretratua == null)
            {
                Erretratua = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32) { name = $"Erretratua_{_izena}" };
            }

            if (_kamera == null)
            {
                var o = new GameObject("ErretratuKamera");
                o.transform.SetParent(transform, false);
                _kamera = o.AddComponent<Camera>();
                _kamera.clearFlags = CameraClearFlags.SolidColor;
                _kamera.backgroundColor = new Color(0.02f, 0.05f, 0.07f, 1f);
                _kamera.fieldOfView = 24f;
                _kamera.nearClipPlane = 0.05f;
                _kamera.farClipPlane = 12f;
                _kamera.targetTexture = Erretratua;
                // A12.12: jokoaren post-prozesu bera (ACES, esposizioa): lehen tonu-mapaketarik gabe aurpegia erre egiten zen (zuria).
                Efektuak.PostProzesua.Aplikatu(_kamera);
            }

            Vector3 burua = _burua != null ? _burua.position : transform.position + Vector3.up * 1.62f;
            _kamera.transform.position = burua + transform.forward * 0.95f + Vector3.up * 0.04f;
            _kamera.transform.LookAt(burua + Vector3.up * 0.02f);
            _kamera.enabled = true;
        }
    }
}
