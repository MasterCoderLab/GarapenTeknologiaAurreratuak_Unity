using Eclipse.Jokoa;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>Energia-hesia: misioa fase jakin batera iristean irekitzen da. Ez dago beste sektoreekiko erreferentziarik.</summary>
    public sealed class BlokeoAtea : MonoBehaviour
    {
        [SerializeField] private int _fasea;
        [SerializeField] private LevelManager _kudeatzailea;

        public int Fasea => _fasea;

        /// <summary>A12.9: baldintza gehigarria (adib. Esperimentua 004 bizirik): true den bitartean ez da irekitzen, fasea iritsi arren.</summary>
        public bool Eutsi { get; set; }

        /// <summary>A12.9: baldintza gehigarria kendu ondoren (nagusia garaituta): fasea berriz egiaztatu.</summary>
        public void Berrebaluatu() => HelburuaAldatuta(null);

        private void OnEnable()
        {
            GameEvents.HelburuaBeteta += HelburuaAldatuta;
        }

        private void OnDisable()
        {
            GameEvents.HelburuaBeteta -= HelburuaAldatuta;
        }

        private void HelburuaAldatuta(string id)
        {
            if (!Eutsi && _kudeatzailea != null && _kudeatzailea.Logika != null && _kudeatzailea.Logika.UnekoFasea >= _fasea)
            {
                Debug.Log($"ECL_MISIOA_ATEA_IREKITA {name}");
                ItzaltzeSoinua();
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// A11.10 audioa v3: hesia itzaltzean soinu 3D bat bere lekuan (iturri laburra, erorketa linealarekin: urrutitik ez da entzuten).
        /// Eszena hasi berritan ez (partida berreskuratzean hesiak isilik desagertzen dira).
        /// </summary>
        private void ItzaltzeSoinua()
        {
            if (SoinuLaguntzailea.Bertsioa < 3 || Time.timeSinceLevelLoad < 2f)
            {
                return;
            }

            AudioClip klipa = SoinuLaguntzailea.Klipa(SoinuLaguntzailea.V3Karpeta + "Ateak/Hesia_Itzaltzen");
            if (klipa == null)
            {
                return;
            }

            var o = new GameObject("Soinua_HesiaItzaltzen");
            o.transform.position = transform.position + Vector3.up * 1.2f;
            var s = o.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 3f;
            s.maxDistance = 32f;
            s.dopplerLevel = 0f;
            s.PlayOneShot(klipa, 0.9f * JokoAukerak.Efektuak);
            Destroy(o, klipa.length + 0.2f);
        }

#if UNITY_EDITOR
        public bool Konfiguratu(int fasea, LevelManager kudeatzailea)
        {
            if (_fasea == fasea && _kudeatzailea == kudeatzailea)
            {
                return false;
            }

            _fasea = fasea;
            _kudeatzailea = kudeatzailea;
            return true;
        }
#endif
    }
}
