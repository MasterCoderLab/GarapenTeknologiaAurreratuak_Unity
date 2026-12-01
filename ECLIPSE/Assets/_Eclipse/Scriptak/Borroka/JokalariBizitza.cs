using System;
using Eclipse.Proba;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>A12.1: jokalariaren defentsa (katana): eraso bat ebatzi eta kalte-biderkatzailea itzuli.</summary>
    public interface IJokalariDefentsa
    {
        DefentsaEmaitza Ebatzi(in KalteInfo kaltea, bool gorputzKolpea, bool metalikoa, out float biderkatzailea);
    }

    /// <summary>
    /// Jokalariaren bizitza (BizitzaLogika-ren egokitzailea): kaltea, distira gorria, kolpe-animazioa eta heriotza.
    /// Probetan (BerpiztuAutomatikoki) hasierara itzultzen da; misioetan geroago LevelManager-ek berrabiaraziko du.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class JokalariBizitza : MonoBehaviour, IKalteHartzailea
    {
        private const string Marka = "ECL_BORROKA";
        private static readonly int KalteaId = Animator.StringToHash("Kaltea");
        private static readonly int HildaId = Animator.StringToHash("Hilda");

        /// <summary>A12: berpiztu ondoren ukiezin (s): berpizte-lekuan zain dauden etsaiek ez dute berehala hiltzen.</summary>
        public const float BerpizteBabesa = 2f;

        private EsploratzaileKontrola _kontrola;
        private BorrokaHud _hud;
        private Vector3 _hasiera;
        private Quaternion _hasierakoBiraketa;
        private float _berpizteUnea = -1f;

        public BizitzaLogika Logika { get; } = new BizitzaLogika(100f, ukiezinDenbora: 0.35f);

        public bool Bizirik => Logika.Bizirik;

        /// <summary>Hil ondoren 2 s-ra hasierara itzuli (proba-eszena). Misioetan false izango da.</summary>
        public bool BerpiztuAutomatikoki { get; set; }

        public int Heriotzak { get; private set; }

        public event Action<KalteInfo> KalteaJasoDu;

        public event Action Hildakoa;

        /// <summary>A12.1: defentsa aktiboa (katana); null: ez dago defentsarik.</summary>
        public IJokalariDefentsa Defentsa { get; set; }

        /// <summary>A12.1: defentsak eraso bat ebatzi du (emaitza, kaltea).</summary>
        public event Action<DefentsaEmaitza, KalteInfo> DefentsaGertatu;

        public void Konfiguratu(EsploratzaileKontrola kontrola, BorrokaHud hud)
        {
            _kontrola = kontrola;
            _hud = hud;
            _hasiera = transform.position;
            _hasierakoBiraketa = transform.rotation;
        }

        public void KalteaJaso(in KalteInfo kaltea) => ErasoaJaso(kaltea, false, false);

        /// <summary>
        /// A12.1: eraso bat jaso: lehenik defentsak (katanaren blokeoa edo parada) ebazten du, gero kaltea aplikatzen da.
        /// <paramref name="gorputzKolpea"/>: hurbileko kolpea (parada onartzen du); <paramref name="metalikoa"/>: armaz egina (soinua).
        /// </summary>
        public DefentsaEmaitza ErasoaJaso(in KalteInfo kaltea, bool gorputzKolpea, bool metalikoa) => ErasoaJaso(kaltea, gorputzKolpea, metalikoa, false);

        /// <summary>
        /// A12.9: <paramref name="blokeaezina"/>: eraso izugarria (nagusiaren kolpe astuna, oldarra, jauzia): katanak ezin du blokeatu; saihestu behar da.
        /// </summary>
        public DefentsaEmaitza ErasoaJaso(in KalteInfo kaltea, bool gorputzKolpea, bool metalikoa, bool blokeaezina)
        {
            if (!Bizirik)
            {
                return DefentsaEmaitza.Ezer;
            }

            float biderkatzailea = 1f;
            DefentsaEmaitza defentsa = Defentsa != null && !blokeaezina ? Defentsa.Ebatzi(kaltea, gorputzKolpea, metalikoa, out biderkatzailea) : DefentsaEmaitza.Ezer;
            if (defentsa != DefentsaEmaitza.Ezer)
            {
                DefentsaGertatu?.Invoke(defentsa, kaltea);
                // A13.1: bibrazioa: parada zorrotza eta laburra; blokeoa astunagoa.
                if (defentsa == DefentsaEmaitza.Blokeatua)
                {
                    Sarrera.Kontrolak.Bibratu(0.45f, 0.35f, 0.14f);
                }
                else
                {
                    Sarrera.Kontrolak.Bibratu(0.3f, 0.85f, 0.12f);
                }
            }

            if (biderkatzailea <= 0f)
            {
                return defentsa;
            }

            KalteEmaitza emaitza = Logika.KalteaHartu(kaltea.Kopurua * biderkatzailea * GorputzKalteLogika.Biderkatzailea(kaltea.Zona), Time.time);
            if (emaitza == KalteEmaitza.Ezikusia)
            {
                return defentsa;
            }

            KalteaJasoDu?.Invoke(kaltea);
            // A13.1: kaltea jasotzean bibrazioa, kaltearen araberakoa (heriotzan osoa).
            float k = emaitza == KalteEmaitza.Hilda ? 1f : Mathf.Clamp01(0.35f + kaltea.Kopurua * biderkatzailea / 60f);
            Sarrera.Kontrolak.Bibratu(k, k * 0.6f, emaitza == KalteEmaitza.Hilda ? 0.5f : 0.18f + 0.12f * k);
            if (_hud != null)
            {
                _hud.Distira(emaitza == KalteEmaitza.Hilda ? 1f : defentsa == DefentsaEmaitza.Blokeatua ? 0.2f : 0.6f);
            }

            Animator an = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.Animatzailea : null;
            if (an != null && defentsa == DefentsaEmaitza.Ezer)
            {
                an.SetTrigger(KalteaId);
            }

            if (emaitza == KalteEmaitza.Hilda)
            {
                Heriotzak++;
                Debug.Log($"{Marka}_JOKALARIA_HIL {transform.position}");
                if (_kontrola != null)
                {
                    _kontrola.Hilda = true;
                }

                if (an != null)
                {
                    an.SetBool(HildaId, true);
                }

                Hildakoa?.Invoke();
                Misioak.JokoEstatistikak.Unekoa?.HeriotzaGehitu();
                if (_hud != null)
                {
                    _hud.HeriotzaErakutsi(true);
                }

                if (BerpiztuAutomatikoki)
                {
                    _berpizteUnea = Time.time + 2f;
                }
            }

            return defentsa;
        }

        private void Update()
        {
            // A12: hilda: goiko geruzak (arma, katana) itzali, Death01 gorputz osoan ikus dadin (beste osagaiek Update-n ezartzen dituzte pisuak;
            // honek ondoren exekutatzen da).
            if (!Bizirik && _kontrola != null && _kontrola.Bisuala != null && _kontrola.Bisuala.Animatzailea != null)
            {
                Animator an = _kontrola.Bisuala.Animatzailea;
                for (int i = 1; i < an.layerCount; i++)
                {
                    an.SetLayerWeight(i, 0f);
                }
            }

            if (_berpizteUnea > 0f && Time.time >= _berpizteUnea)
            {
                _berpizteUnea = -1f;
                Berpiztu();
            }
        }

        /// <summary>A12.9: berpizte-lekua aldatu (adib. nagusiaren arenaren sarrera; berpiztean bertan).</summary>
        public void BerpizteLekuaEzarri(Vector3 lekua, Quaternion biraketa)
        {
            _hasiera = lekua;
            _hasierakoBiraketa = biraketa;
        }

        public void Berpiztu()
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }

            transform.SetPositionAndRotation(_hasiera, _hasierakoBiraketa);
            if (cc != null)
            {
                cc.enabled = true;
            }

            Logika.Berrezarri(Time.time, BerpizteBabesa);
            if (_kontrola != null)
            {
                _kontrola.Hilda = false;
                _kontrola.HirugarrenPertsonaEzarri();
                Animator an = _kontrola.Bisuala != null ? _kontrola.Bisuala.Animatzailea : null;
                if (an != null)
                {
                    an.SetBool(HildaId, false);
                }
            }

            if (_hud != null)
            {
                _hud.HeriotzaErakutsi(false);
            }

            Debug.Log($"{Marka}_JOKALARIA_BERPIZTUA {_hasiera}");
        }
    }
}
