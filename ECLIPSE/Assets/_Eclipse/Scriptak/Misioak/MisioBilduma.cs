using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// Bigarren mailako helburua: bildu beharreko datu-nukleoa (ikertzaileen azken erregistroak). Behin bakarrik biltzen da.
    /// A9: biltzean soinu-seinale bat (sintetizatua, aktibo propiorik gabe), puntuak eta misioko bilduma osatzean bonusa (LevelManager).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class MisioBilduma : MonoBehaviour
    {
        private static AudioClip _soinua;

        [SerializeField] private LevelManager _kudeatzailea;

        private void Update()
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);
        }

        private void OnTriggerEnter(Collider beste)
        {
            if (beste is CharacterController && _kudeatzailea != null)
            {
                _kudeatzailea.BildumaLortu(name);
                AudioSource.PlayClipAtPoint(Soinua(), transform.position, 0.85f);
                gameObject.SetActive(false);
            }
        }

        /// <summary>Bi tonu gorakorreko seinale laburra (0,32 s), behin sortua eta berrerabilia.</summary>
        private static AudioClip Soinua()
        {
            if (_soinua != null)
            {
                return _soinua;
            }

            const int Laginak = 44100;
            int n = (int)(Laginak * 0.32f);
            var datuak = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Laginak;
                float maiztasuna = t < 0.12f ? 880f : 1320f;
                float bilgarria = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-(t < 0.12f ? t : t - 0.12f) * 14f);
                datuak[i] = 0.35f * bilgarria * (Mathf.Sin(2f * Mathf.PI * maiztasuna * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * maiztasuna * t));
            }

            _soinua = AudioClip.Create("SFX_DatuNukleoa", n, 1, Laginak, false);
            _soinua.SetData(datuak, 0);
            return _soinua;
        }

#if UNITY_EDITOR
        public bool Konfiguratu(LevelManager kudeatzailea)
        {
            if (_kudeatzailea == kudeatzailea)
            {
                return false;
            }

            _kudeatzailea = kudeatzailea;
            return true;
        }
#endif
    }
}
