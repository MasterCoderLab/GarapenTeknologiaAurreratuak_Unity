using UnityEngine;

namespace Eclipse.Jokoa
{
    /// <summary>
    /// A11: giro-soinu espazial bat (begizta 3D): zerbitzariak, fluoreszenteak, alarma, euria... Klipa Resources-etik (bidea) edo
    /// zuzenean. Hasiera-une ausazkoa (iturri berdinak ez daitezen fasean egon) eta tonu-aldaera txikia. Bolumena JokoAukerak.Efektuak-ekin.
    /// </summary>
    public sealed class GiroIturria : MonoBehaviour
    {
        [SerializeField] private string _bidea = string.Empty;
        [SerializeField] private AudioClip _klipa;
        [SerializeField] private float _bolumena = 0.5f;
        [SerializeField] private float _gutxienekoa = 1.5f;
        [SerializeField] private float _gehienekoa = 14f;
        [SerializeField] private float _tonuAldaera = 0.03f;

        private AudioSource _iturria;

        public AudioSource Iturria => _iturria;

        public void Konfiguratu(string bidea, float bolumena, float gutxienekoa, float gehienekoa, float tonuAldaera = 0.03f)
        {
            _bidea = bidea;
            _bolumena = bolumena;
            _gutxienekoa = gutxienekoa;
            _gehienekoa = gehienekoa;
            _tonuAldaera = tonuAldaera;
        }

        private void Start()
        {
            AudioClip klipa = _klipa != null ? _klipa : SoinuLaguntzailea.Klipa(_bidea);
            if (klipa == null)
            {
                Debug.LogWarning($"ECL_GIROITURRIA_OHARRA {name}: klipik ez ({_bidea})");
                return;
            }

            _iturria = gameObject.AddComponent<AudioSource>();
            _iturria.clip = klipa;
            _iturria.loop = true;
            _iturria.playOnAwake = false;
            _iturria.spatialBlend = 1f;
            _iturria.rolloffMode = AudioRolloffMode.Logarithmic;
            _iturria.minDistance = _gutxienekoa;
            _iturria.maxDistance = _gehienekoa;
            _iturria.dopplerLevel = 0f;
            _iturria.pitch = 1f + Random.Range(-_tonuAldaera, _tonuAldaera);
            _iturria.volume = _bolumena * JokoAukerak.Efektuak;
            _iturria.time = Random.Range(0f, klipa.length * 0.95f);
            _iturria.Play();
        }
    }
}
