using System.Linq;
using Eclipse.Borroka;
using Eclipse.Narratiba;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A12.9: azken borroka (M3, erreaktorearen azken eremua, ihes-ontzirako atearen aurrean). Eszena ez da ukitzen (runtime):
    /// - Irteerako atea (<see cref="AteIzena"/>) itxita mantentzen da Esperimentua 004 bizirik dagoen bitartean (misioaren fasea iritsi arren).
    /// - Jokalaria eremuan sartzean, zaindariak hil ondoren edo <see cref="ZaindariDenbora"/> s igarotakoan, nagusia agertzen da (atearen aurrean).
    /// - Jokalaria hiltzen bada, eremuaren sarreran berpizten da; nagusia bere lekura itzultzen da eta bizitzaren zati bat berreskuratzen du.
    /// - Garaitzean: narratiba-bandera (<see cref="Bandera"/>, partidarekin gordetzen da), atea askatu eta misioaren fasea berriz egiaztatu.
    /// Bandera jarrita badago (partida jarraituta), ez da nagusirik sortzen.
    /// </summary>
    public sealed class NagusiBorroka : MonoBehaviour
    {
        private const string Marka = "ECL_NAGUSI_BORROKA";
        public const string Eszena = "Mision03_Erreaktorea";
        public const string Bandera = "esperimentua004_garaituta";
        public const string AteIzena = "Din_Blokeoa_Pasilloa_AzkenBorroka_Irteera";
        public const float ZaindariDenbora = 45f;

        /// <summary>Azken borrokaren eremua (informes: A12Arena; x 94–120, z 50–66, sabaia 7,5 m).</summary>
        public static readonly Bounds Arena = new Bounds(new Vector3(107f, 2.5f, 58f), new Vector3(26f, 10f, 16f));

        /// <summary>Nagusiaren lekua: irteerako atearen (121,1; 58,1) aurrean, mendebalderantz begira.</summary>
        public static readonly Vector3 NagusiLekua = new Vector3(115.5f, 0f, 58f);

        private BlokeoAtea _atea;
        private Transform _jokalaria;
        private Vector3 _kanpokoAzkena;
        private bool _barruan;
        private float _sarreraUnea = -1f;

        public Esperimentua004 Nagusia { get; private set; }

        public bool Garaituta { get; private set; }

        public static NagusiBorroka Unekoa { get; private set; }

        public static NagusiBorroka Sortu(string eszena, Transform gurasoa)
        {
            if (eszena != Eszena)
            {
                return null;
            }

            if (NarratibaKudeatzailea.Egoera != null && NarratibaKudeatzailea.Egoera.Bandera(Bandera))
            {
                Debug.Log($"{Marka} {Bandera}: nagusia lehendik garaituta; ez da sortzen.");
                return null;
            }

            var o = new GameObject("ECL_NagusiBorroka");
            o.transform.SetParent(gurasoa, false);
            return o.AddComponent<NagusiBorroka>();
        }

        private void Awake()
        {
            Unekoa = this;
            _atea = FindObjectsByType<BlokeoAtea>(FindObjectsInactive.Include).FirstOrDefault(a => a.name == AteIzena);
            if (_atea == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA ez dago {AteIzena}: nagusia sortuko da, baina ateak ez dio itxarongo.");
            }
            else
            {
                _atea.Eutsi = true;
                if (!_atea.gameObject.activeSelf)
                {
                    // Partida jarraituta eta fasea lehendik iritsita: atea berriz itxi nagusia garaitu arte.
                    _atea.gameObject.SetActive(true);
                }
            }

            Debug.Log($"{Marka}_PRESTATUA atea {(_atea != null ? "eutsita" : "ez")}");
        }

        private void OnDestroy()
        {
            if (Unekoa == this)
            {
                Unekoa = null;
            }
        }

        private void Update()
        {
            if (Garaituta)
            {
                return;
            }

            if (_jokalaria == null)
            {
                JokalariBizitza j = FindAnyObjectByType<JokalariBizitza>();
                _jokalaria = j != null ? j.transform : null;
                if (_jokalaria == null)
                {
                    return;
                }
            }

            Vector3 p = _jokalaria.position;
            bool barruan = Arena.Contains(new Vector3(p.x, Arena.center.y, p.z));
            if (!barruan)
            {
                _kanpokoAzkena = p;
            }

            if (barruan && !_barruan)
            {
                Sartu();
            }

            _barruan = barruan;
            if (Nagusia == null && _sarreraUnea >= 0f && (ZaindariakHilda() || Time.time - _sarreraUnea >= ZaindariDenbora))
            {
                Agertu();
            }
        }

        private void Sartu()
        {
            if (_sarreraUnea < 0f)
            {
                _sarreraUnea = Time.time;
                Debug.Log($"{Marka}_SARRERA {_kanpokoAzkena}");
            }

            // Berpizte-lekua: eremuaren sarrera (azken kanpoko puntua, NavMesh-ean), eremura begira.
            JokalariBizitza j = _jokalaria.GetComponent<JokalariBizitza>();
            if (j != null && NavMesh.SamplePosition(_kanpokoAzkena, out NavMeshHit h, 2f, NavMesh.AllAreas))
            {
                Vector3 begira = Arena.center - h.position;
                begira.y = 0f;
                j.BerpizteLekuaEzarri(h.position, begira.sqrMagnitude > 0.01f ? Quaternion.LookRotation(begira) : _jokalaria.rotation);
            }
        }

        private static bool ZaindariakHilda()
        {
            foreach (Etsaia e in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
            {
                Vector3 p = e.transform.position;
                if (e.Bizirik && e.GetComponent<Esperimentua004>() == null && Arena.Contains(new Vector3(p.x, Arena.center.y, p.z)))
                {
                    return false;
                }
            }

            return true;
        }

        private void Agertu()
        {
            Vector3 lekua = NavMesh.SamplePosition(NagusiLekua, out NavMeshHit h, 3f, NavMesh.AllAreas) ? h.position : NagusiLekua;
            Vector3 begira = _jokalaria.position - lekua;
            begira.y = 0f;
            Nagusia = Esperimentua004.Sortu(lekua, begira.sqrMagnitude > 0.01f ? Quaternion.LookRotation(begira) : Quaternion.Euler(0f, 270f, 0f), Arena);
            if (Nagusia == null)
            {
                Garaituta = true;
                Askatu();
                return;
            }

            Nagusia.Etsaia.Hildakoa += NagusiaHil;
            BorrokaHud.MezuaErakutsi("ADI: 004 ESPERIMENTUA EUSTEKO EREMUTIK KANPO · BIOMETRIA: 2AG3 GELA", new Color(1f, 0.35f, 0.3f, 0.95f));
            Debug.Log($"{Marka}_AGERTU {lekua}");
        }

        private void NagusiaHil(Etsaia e)
        {
            e.Hildakoa -= NagusiaHil;
            Garaituta = true;
            NarratibaKudeatzailea.Egoera?.BanderaJarri(Bandera);
            BorrokaHud.MezuaErakutsi("004 ESPERIMENTUA: BIHOTZ-TAUPADARIK EZ · IRTEERA ASKATUTA", new Color(0.55f, 0.95f, 1f, 0.95f));
            Askatu();
            Debug.Log($"{Marka}_GARAITUTA");
        }

        private void Askatu()
        {
            if (_atea != null)
            {
                _atea.Eutsi = false;
                _atea.Berrebaluatu();
            }
        }
    }
}
