using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A8: osasun-kita (bizitza berreskuratzea): munstro batzuek uzten dute (bortitzek beti). Jokalaria gainetik pasatzean +30 bizitza;
    /// bizitza beteta badago, lurrean geratzen da. Gurutze berdea, biraka, argi txikiarekin; mezua eta soinua jasotzean.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class OsasunKita : MonoBehaviour
    {
        private const string Marka = "ECL_BORROKA";
        public const float Sendatzea = 30f;
        private static readonly int OinarriKolorea = Shader.PropertyToID("_BaseColor");
        private static readonly int EmisioKolorea = Shader.PropertyToID("_EmissionColor");

        private AudioClip _soinua;
        private Vector3 _oinarria;

        public static OsasunKita Sortu(Vector3 lekua, Material materiala, AudioClip soinua)
        {
            var o = new GameObject("Osasun_Kita") { layer = 2 };
            o.transform.position = lekua;
            var blokea = new MaterialPropertyBlock();
            blokea.SetColor(OinarriKolorea, new Color(0.25f, 0.95f, 0.45f));
            blokea.SetColor(EmisioKolorea, new Color(0.35f, 2.2f, 0.7f));
            foreach (Vector3 eskala in new[] { new Vector3(0.26f, 0.08f, 0.08f), new Vector3(0.08f, 0.26f, 0.08f) })
            {
                GameObject zatia = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(zatia.GetComponent<Collider>());
                zatia.name = "Gurutzea";
                zatia.layer = 2;
                zatia.transform.SetParent(o.transform, false);
                zatia.transform.localScale = eskala;
                var r = zatia.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (materiala != null)
                {
                    r.sharedMaterial = materiala;
                }

                r.SetPropertyBlock(blokea);
            }

            var argia = new GameObject("Distira").AddComponent<Light>();
            argia.transform.SetParent(o.transform, false);
            argia.type = LightType.Point;
            argia.color = new Color(0.35f, 1f, 0.5f);
            argia.intensity = 1.6f;
            argia.range = 2.2f;
            argia.shadows = LightShadows.None;
            var trigger = o.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.1f;
            OsasunKita kita = o.AddComponent<OsasunKita>();
            kita._soinua = soinua;
            return kita;
        }

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            _oinarria = transform.position;
        }

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            transform.position = _oinarria + Vector3.up * (0.4f + Mathf.Sin(Time.time * 2.2f) * 0.06f);
        }

        private void OnTriggerEnter(Collider k) => Hartu(k);

        private void OnTriggerStay(Collider k) => Hartu(k);

        private void Hartu(Collider k)
        {
            JokalariBizitza b = k.GetComponentInParent<JokalariBizitza>();
            if (b == null || b.Logika == null || !b.Bizirik || b.Logika.Unekoa >= b.Logika.Gehienez - 0.5f)
            {
                return;
            }

            float aurrekoa = b.Logika.Unekoa;
            b.Logika.UnekoaEzarri(Mathf.Min(b.Logika.Gehienez, aurrekoa + Sendatzea));
            if (_soinua != null)
            {
                AudioSource.PlayClipAtPoint(_soinua, transform.position, 0.8f);
            }

            Debug.Log($"{Marka}_OSASUNA +{b.Logika.Unekoa - aurrekoa:0} ({b.Logika.Unekoa:0}/{b.Logika.Gehienez:0})");
            BorrokaHud.MezuaErakutsi($"+{b.Logika.Unekoa - aurrekoa:0} BIZITZA", new Color(0.4f, 1f, 0.55f));
            Destroy(gameObject);
        }
    }
}
