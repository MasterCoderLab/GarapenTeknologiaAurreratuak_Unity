using System.Collections.Generic;
using Eclipse.Misioak;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Etsaiak runtime-n sortzen ditu bere erroaren azpiko MailaMarka (Etsaia) markatzaileetan. Eszenetan ez da etsairik gordetzen.
    /// Misioetan (Ion-ek onartu ondoren) sektore bakoitzeko erroan jarriko da: sektoreak autonomoak izaten jarraitzen dute.
    /// </summary>
    public sealed class EtsaiSortzailea : MonoBehaviour
    {
        private const string Marka = "ECL_BORROKA";

        [SerializeField] private string _aurrefabrikatua = "Borroka/PF_Etsaia_Proba";
        [SerializeField] private bool _hasieranSortu = true;

        private readonly List<Etsaia> _sortuak = new List<Etsaia>();

        public IReadOnlyList<Etsaia> Sortuak => _sortuak;

        public void Konfiguratu(string aurrefabrikatua, bool hasieranSortu)
        {
            _aurrefabrikatua = aurrefabrikatua;
            _hasieranSortu = hasieranSortu;
        }

        private void Start()
        {
            if (_hasieranSortu)
            {
                SortuGuztiak();
            }
        }

        /// <summary>Erregresio-probetarako: -eclipseEtsairikGabe argumentuarekin ez da etsairik sortzen (robota, HUD-a…).</summary>
        public static bool Desgaituta => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-eclipseEtsairikGabe") >= 0;

        public int SortuGuztiak()
        {
            var markak = new List<MailaMarka>();
            foreach (MailaMarka marka in GetComponentsInChildren<MailaMarka>())
            {
                if (marka.Mota == MarkaMota.Etsaia)
                {
                    markak.Add(marka);
                }
            }

            return Sortu(markak);
        }

        /// <summary>Markatzaile jakin batzuetan sortu (misio-demoa: sektorearen markatzaileak, misioaren arabera).</summary>
        public int Sortu(IReadOnlyList<MailaMarka> markak)
        {
            if (Desgaituta)
            {
                Debug.Log($"{Marka}_ETSAIAK 0 (-eclipseEtsairikGabe)");
                return 0;
            }

            // A6: hainbat aurrefabrikatu ';'-z bereizita (munstro-motak): markatzaileetan txandaka banatzen dira.
            var aurrefabak = new List<GameObject>();
            foreach (string bidea in _aurrefabrikatua.Split(';'))
            {
                GameObject a = Resources.Load<GameObject>(bidea.Trim());
                if (a == null)
                {
                    Debug.LogError($"{Marka}_ERROR Ez dago Resources/{bidea.Trim()}");
                    continue;
                }

                aurrefabak.Add(a);
            }

            if (aurrefabak.Count == 0)
            {
                return 0;
            }

            for (int i = 0; i < markak.Count; i++)
            {
                MailaMarka marka = markak[i];
                SortuBat(aurrefabak[i % aurrefabak.Count], marka.transform.position, marka.transform.rotation, string.Empty, marka.name);
            }

            Debug.Log($"{Marka}_ETSAIAK {_sortuak.Count} sortuta ({_aurrefabrikatua})");
            return _sortuak.Count;
        }

        /// <summary>
        /// A14.6: kokapen esplizituetan sortu (MisioEtsaiGehigarriak), bakoitza bere aurrefabrikatuarekin. Izena: aurrefabrikatua + zenbakia +
        /// taldea (izenetik egiten diren detekzioek, adib. "Bortitza" harrapakinetan, berdin funtzionatzen dute). Itzultzen du: sortutakoak.
        /// </summary>
        public int SortuKokapenetan(IReadOnlyList<MisioEtsaiGehigarriak.Kokapena> kokapenak)
        {
            if (Desgaituta || kokapenak == null)
            {
                return 0;
            }

            var aurrefabak = new Dictionary<string, GameObject>();
            int sortuak = 0;
            foreach (MisioEtsaiGehigarriak.Kokapena k in kokapenak)
            {
                if (!aurrefabak.TryGetValue(k.Aurrefab, out GameObject aurrefab))
                {
                    aurrefab = Resources.Load<GameObject>(k.Aurrefab);
                    aurrefabak[k.Aurrefab] = aurrefab;
                }

                if (aurrefab == null)
                {
                    Debug.LogError($"{Marka}_ERROR Ez dago Resources/{k.Aurrefab} ({k.Taldea})");
                    continue;
                }

                SortuBat(aurrefab, k.Lekua, Quaternion.Euler(0f, k.Yaw, 0f), "_" + k.Taldea, k.Taldea);
                sortuak++;
            }

            Debug.Log($"{Marka}_ETSAI_GEHIGARRIAK {sortuak}/{kokapenak.Count} sortuta (guztira {_sortuak.Count})");
            return sortuak;
        }

        /// <summary>Etsai bat NavMesh-eko punturik hurbilenean (1,5 m); bestela, bere lekuan eta ohar batekin.</summary>
        private void SortuBat(GameObject aurrefab, Vector3 lekua, Quaternion biraketa, string atzizkia, string jatorria)
        {
            if (NavMesh.SamplePosition(lekua, out NavMeshHit jo, 1.5f, NavMesh.AllAreas))
            {
                lekua = jo.position;
            }
            else
            {
                Debug.LogWarning($"{Marka}_OHARRA {jatorria}: ez dago NavMesh-ik inguruan; etsaia ez da mugituko.");
            }

            GameObject etsaia = Instantiate(aurrefab, lekua, biraketa);
            etsaia.name = $"{aurrefab.name}_{_sortuak.Count + 1:00}{atzizkia}";
            // A12.12: pertsonaia-argien geruza (Creep-ak barne; itxura aldatzen dutenak NpcItxura-k ere markatzen ditu).
            Efektuak.PertsonaiArgiak.Markatu(etsaia);
            _sortuak.Add(etsaia.GetComponent<Etsaia>());
        }
    }
}
