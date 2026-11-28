using TMPro;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11.11: seinale-kartel fisikoa (PF_A11_SeinaleKartela): plaka metalikoa, argi-panel iluna, sailaren kolore-zerrenda (emisiboa,
    /// MaterialPropertyBlock-ekin) eta hiru testu TextMeshPro 3D-n: izen laburra (handia), izen luzea eta barne-identifikatzailea (txikia,
    /// mapako eta misioetako id-ekin bat). Misioetan NarratibaMisioKargatzailea-k ate-seinale zaharren lekuan jartzen du.
    /// </summary>
    public sealed class SeinaleKartela : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _kodea;
        [SerializeField] private TextMeshPro _izena;
        [SerializeField] private TextMeshPro _id;
        [SerializeField] private Renderer _plaka;

        /// <summary>Sailaren kolorea (gordeta: MaterialPropertyBlock ez da eszenan gordetzen; OnEnable-n aplikatzen da).</summary>
        [SerializeField] private Color _kolorea = new Color(0f, 0f, 0f, 0f);

        private void OnEnable()
        {
            if (_kolorea.a > 0f)
            {
                KoloreaAplikatu();
            }
        }

        public string Kodea => _kodea != null ? _kodea.text : string.Empty;

        public string Izena => _izena != null ? _izena.text : string.Empty;

        /// <summary>Tresnak (aurrefabrikatua sortzean).</summary>
        public void Konfiguratu(TextMeshPro kodea, TextMeshPro izena, TextMeshPro id, Renderer plaka)
        {
            _kodea = kodea;
            _izena = izena;
            _id = id;
            _plaka = plaka;
        }

        public void Ezarri(string kodea, string izena, string id, Color kolorea)
        {
            if (_kodea != null)
            {
                _kodea.text = kodea ?? string.Empty;
            }

            if (_izena != null)
            {
                _izena.text = izena ?? string.Empty;
            }

            if (_id != null)
            {
                _id.text = id ?? string.Empty;
            }

            _kolorea = kolorea;
            KoloreaAplikatu();
        }

        private void KoloreaAplikatu()
        {
            if (_plaka == null)
            {
                return;
            }

            Color kolorea = _kolorea;

            Material[] mats = _plaka.sharedMaterials;
            var mpb = new MaterialPropertyBlock();
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].name.Contains("SeinaleKolorea"))
                {
                    _plaka.GetPropertyBlock(mpb, i);
                    mpb.SetColor("_BaseColor", kolorea);
                    mpb.SetColor("_EmissionColor", kolorea * 1.6f);
                    _plaka.SetPropertyBlock(mpb, i);
                }
            }
        }
    }
}
