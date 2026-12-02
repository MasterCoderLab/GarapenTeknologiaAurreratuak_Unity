using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// EMP energia-zelula (A6): munstro hilek uzten dute. Jokalaria gainetik pasatzean EMP erreserbari kargak gehitzen dizkio
    /// (ArmaLogika.MunizioaGehitu) eta desagertzen da; erreserba beteta badago, lurrean geratzen da. Biraka eta distira zianarekin.
    /// A9: fusilaren bala-kaxa ere bai (mota Fusila: kaxa anbarra, fusilaren erreserbara; fusila ez badu, ez da hartzen).
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class MunizioZelula : MonoBehaviour
    {
        private const string Marka = "ECL_BORROKA";
        private static readonly int OinarriKoloreaId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmisioaId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private int _kopurua = 8;
        [SerializeField] private AudioClip _soinua;
        [SerializeField] private ArmaMota _mota = ArmaMota.Emp;

        private Vector3 _oinarria;
        private bool _fusilKaxaFinkoa;

        public int Kopurua => _kopurua;

        /// <summary>A9: zein armarentzat den (EMP energia edo fusil-balak).</summary>
        public ArmaMota Mota => _mota;

        /// <summary>Zelula bat sortu (malla eraikia, kolisio-trigger-a, argi txikia). Aurrefabrikaturik ez: munstroaren aldaera guztietan berdin.</summary>
        public static MunizioZelula Sortu(Vector3 lekua, Material materiala, AudioClip soinua, int kopurua, ArmaMota mota = ArmaMota.Emp, bool fusilKaxaFinkoa = false)
        {
            bool fusila = mota == ArmaMota.Fusila;
            var o = new GameObject(fusila ? "Fusil_Munizioa" : "EMP_Zelula") { layer = 2 };
            o.transform.position = lekua;
            var gorputza = GameObject.CreatePrimitive(fusila ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            gorputza.name = "Gorputza";
            Destroy(gorputza.GetComponent<Collider>());
            gorputza.layer = 2;
            gorputza.transform.SetParent(o.transform, false);
            gorputza.transform.localScale = fusila ? new Vector3(0.22f, 0.11f, 0.13f) : new Vector3(0.12f, 0.08f, 0.12f);
            gorputza.transform.localRotation = fusila ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f);
            var errendatzailea = gorputza.GetComponent<MeshRenderer>();
            if (materiala != null)
            {
                errendatzailea.sharedMaterial = materiala;
            }

            if (fusila)
            {
                // Bala-kaxa militarra: oliba iluna, ertz anbarrak (emisio apala).
                var bloke = new MaterialPropertyBlock();
                bloke.SetColor(OinarriKoloreaId, new Color(0.22f, 0.2f, 0.12f));
                bloke.SetColor(EmisioaId, new Color(1.1f, 0.62f, 0.15f));
                errendatzailea.SetPropertyBlock(bloke);
            }

            var argia = new GameObject("Distira").AddComponent<Light>();
            argia.transform.SetParent(o.transform, false);
            argia.type = LightType.Point;
            argia.color = fusila ? new Color(1f, 0.7f, 0.3f) : new Color(0.3f, 0.85f, 1f);
            argia.intensity = 1.6f;
            argia.range = 2.2f;
            argia.shadows = LightShadows.None;
            var trigger = o.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.1f;
            MunizioZelula zelula = o.AddComponent<MunizioZelula>();
            zelula._kopurua = kopurua;
            zelula._soinua = soinua;
            zelula._mota = mota;
            zelula._fusilKaxaFinkoa = fusilKaxaFinkoa;
            return zelula;
        }

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            _oinarria = transform.position;
        }

        private void Update()
        {
            transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            transform.position = _oinarria + Vector3.up * (0.35f + Mathf.Sin(Time.time * 2.5f) * 0.06f);
        }

        private void OnTriggerEnter(Collider k) => Hartu(k);

        private void OnTriggerStay(Collider k) => Hartu(k);

        private void Hartu(Collider k)
        {
            JokalariArma arma = k.GetComponentInParent<JokalariArma>();
            if (arma == null || arma.Logika == null)
            {
                return;
            }

            bool fusila = _mota == ArmaMota.Fusila;
            if (fusila && !arma.FusilaDu)
            {
                return;
            }

            ArmaLogika logika = fusila ? arma.FusilLogika : arma.Logika;
            int gehitua = logika.MunizioaGehitu(_kopurua);
            if (gehitua <= 0)
            {
                return;
            }

            // Kaxa finkoa behin bakarrik hustu, Destroy gauzatu aurreko beste kontaktuek balak berriz eman ez ditzaten.
            if (_fusilKaxaFinkoa)
            {
                _kopurua = 0;
            }

            if (_soinua != null)
            {
                AudioSource.PlayClipAtPoint(_soinua, transform.position, 0.8f);
            }

            Debug.Log($"{Marka}_{(fusila ? "FUSIL_MUNIZIOA" : "ZELULA")} +{gehitua} ({logika.Kargadorean}/{logika.Erreserba})");
            BorrokaHud.MezuaErakutsi(fusila ? $"+{gehitua} FUSIL-BALA" : $"+{gehitua} EMP ENERGIA", fusila ? new Color(1f, 0.78f, 0.45f) : (Color?)null);
            Destroy(gameObject);
        }
    }
}
