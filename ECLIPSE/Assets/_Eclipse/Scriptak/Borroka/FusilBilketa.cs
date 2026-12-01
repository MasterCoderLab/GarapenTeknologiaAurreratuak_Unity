using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A9: fusilaren bilketa (Energia-sektorearen hasieran, segurtasun-armategian; M3-n ere, oraindik ez badu). Fusilaren eredu berbera
    /// biraka, argi beroarekin; jokalaria gainetik pasatzean JokalariArma.FusilaLortu: inbentarioko 2. ranura, eskura eta mezua. Behin bakarrik.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class FusilBilketa : MonoBehaviour
    {
        private const string Marka = "ECL_BORROKA";
        private Transform _eredua;
        private Vector3 _oinarria;
        private JokalariArma _arma;

        /// <summary>Probetarako: bilketa egin da.</summary>
        public bool Hartuta { get; private set; }

        /// <summary>Bilketa sortu lurreko puntu batean (MisioEdukiKargatzailea-k NavMesh-ean egiaztatzen du).</summary>
        public static FusilBilketa Sortu(Vector3 lekua)
        {
            var o = new GameObject("Fusila_Bilketa") { layer = 2 };
            o.transform.position = lekua;
            GameObject aurrefab = Resources.Load<GameObject>(JokalariArma.FusilBidea);
            Transform eredua = null;
            if (aurrefab != null)
            {
                GameObject e = Instantiate(aurrefab, o.transform, false);
                e.name = "Eredua";
                foreach (Transform t in e.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 2;
                }

                foreach (Behaviour b in e.GetComponentsInChildren<Behaviour>(true))
                {
                    if (b is Light || b is AudioSource || b is EmpPistolaBisuala)
                    {
                        b.enabled = false;
                    }
                }

                eredua = e.transform;
            }

            var argia = new GameObject("Distira").AddComponent<Light>();
            argia.transform.SetParent(o.transform, false);
            argia.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            argia.type = LightType.Point;
            argia.color = new Color(1f, 0.78f, 0.45f);
            argia.intensity = 2.2f;
            argia.range = 3.2f;
            argia.shadows = LightShadows.None;
            var trigger = o.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.radius = 1.2f;
            FusilBilketa bilketa = o.AddComponent<FusilBilketa>();
            bilketa._eredua = eredua;
            Debug.Log($"{Marka}_FUSILA_BILKETA {lekua} eredua={eredua != null}");
            return bilketa;
        }

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            _oinarria = transform.position;
        }

        private void Update()
        {
            // Partida gordetik fusila berreskuratu bada (bilketa sortu ondoren), bilketa isilik kendu.
            if (Time.frameCount % 30 == 0)
            {
                _arma ??= FindAnyObjectByType<JokalariArma>();
                if (_arma != null && _arma.FusilaDu && !Hartuta)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            if (_eredua == null)
            {
                return;
            }

            // Heldulekua jatorrian: erdigunea ~0,19 m kanoiaren norabidean; biraka erdigunearen inguruan.
            Quaternion bira = Quaternion.Euler(0f, Time.time * 55f, 0f);
            Vector3 erdia = _oinarria + Vector3.up * (0.95f + Mathf.Sin(Time.time * 2f) * 0.05f);
            _eredua.SetPositionAndRotation(erdia - bira * (Vector3.forward * 0.19f), bira);
        }

        private void OnTriggerEnter(Collider k) => Hartu(k);

        private void OnTriggerStay(Collider k) => Hartu(k);

        private void Hartu(Collider k)
        {
            JokalariArma arma = k.GetComponentInParent<JokalariArma>();
            if (Hartuta || arma == null)
            {
                return;
            }

            if (arma.FusilaDu)
            {
                Destroy(gameObject);
                return;
            }

            if (arma.FusilaLortu())
            {
                Hartuta = true;
                // A13.1: azken gailuaren arabera (teklatua: 2 / Q; DualSense: gurutzea ↑ / R1).
                BorrokaHud.MezuaErakutsi(Sarrera.Kontrolak.MandoModuan ? "FUSILA LORTUTA   ·   [GURUTZEA ↑] / R1 HAUTATZEKO" : "FUSILA LORTUTA   ·   [2] / Q HAUTATZEKO",
                    new Color(1f, 0.78f, 0.45f));
                // Soinua: fusilaren mekanismoa (kargadorea eta mekanismoa, birkargaren soinua).
                arma.Fusila?.Birkarga();
                Misioak.JokoGordetzailea.Instantzia.IsilikGorde();
                Destroy(gameObject);
            }
        }
    }
}
