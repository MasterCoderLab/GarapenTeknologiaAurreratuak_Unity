using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>Munstroa hiltzean EMP zelula bat uzten du (MunizioZelula): borroka luzeetan jokalariak ez du munizio gabe geratu behar.</summary>
    public sealed class MunstroHarrapakina : MonoBehaviour
    {
        [SerializeField] private Etsaia _etsaia;
        [SerializeField] private Material _materiala;
        [SerializeField] private AudioClip _soinua;
        [SerializeField] private int _kopurua = 8;

        public MunizioZelula Utzitakoa { get; private set; }

        /// <summary>A8: utzitako osasun-kita (badago).</summary>
        public OsasunKita Kita { get; private set; }

        public Material Materiala => _materiala;

        public AudioClip Soinua => _soinua;

        public int Kopurua => _kopurua;

        public void Konfiguratu(Etsaia etsaia, Material materiala, AudioClip soinua, int kopurua)
        {
            _etsaia = etsaia;
            _materiala = materiala;
            _soinua = soinua;
            _kopurua = kopurua;
        }

        private void OnEnable()
        {
            if (_etsaia != null)
            {
                _etsaia.Hildakoa += Hildakoa;
            }
        }

        private void OnDisable()
        {
            if (_etsaia != null)
            {
                _etsaia.Hildakoa -= Hildakoa;
            }
        }

        /// <summary>A9: utzitako fusil-balen kaxa (jokalariak fusila badu: bortitzek beti, besteek %45ean).</summary>
        public MunizioZelula FusilMunizioa { get; private set; }

        /// <summary>A9: fusil-kaxa bakoitzeko balak.</summary>
        public const int FusilBalak = 15;

        private void Hildakoa(Etsaia etsaia)
        {
            Vector3 lekua = etsaia.transform.position + etsaia.transform.forward * 0.6f;
            Utzitakoa = MunizioZelula.Sortu(lekua, _materiala, _soinua, _kopurua);
            JokalariArma jokalaria = FindAnyObjectByType<JokalariArma>();
            if (jokalaria != null && jokalaria.FusilaDu && (etsaia.name.Contains("Bortitza") || Random.value < 0.45f))
            {
                FusilMunizioa = MunizioZelula.Sortu(etsaia.transform.position - etsaia.transform.right * 0.8f + etsaia.transform.forward * 0.2f, _materiala, _soinua,
                    FusilBalak, ArmaMota.Fusila);
            }

            // A8: bizitza berreskuratzeko kita: munstro bortitzek beti, besteek %35ean.
            if (etsaia.name.Contains("Bortitza") || Random.value < 0.35f)
            {
                Kita = OsasunKita.Sortu(etsaia.transform.position + etsaia.transform.right * 0.8f + etsaia.transform.forward * 0.2f, _materiala, _soinua);
            }
        }
    }
}
