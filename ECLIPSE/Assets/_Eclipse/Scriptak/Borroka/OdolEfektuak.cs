using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A7: odol-efektu errealistak (URP partikula-aurrefabrikatuak, adib. "Free Blood VFX - URP", Asset Store, integrazio itsua):
    /// inpaktuan zipriztin norabideduna tiroaren norabidean, eta heriotzan putzua lurrean. Aurrefabrikaturik ez badago (klon garbia),
    /// ez du ezer egiten: Etsaia-ren partikula propioek jarraitzen dute. Efektu bakoitza bere kabuz ezabatzen da.
    /// </summary>
    public sealed class OdolEfektuak : MonoBehaviour
    {
        [SerializeField] private Etsaia _etsaia;
        [SerializeField] private GameObject _inpaktua;
        [SerializeField] private GameObject _heriotza;
        [SerializeField] private float _iraupena = 4f;
        [SerializeField] private float _eskala = 1f;

        private const float Tartea = 0.12f;
        private float _azkena = float.NegativeInfinity;

        public int Sortuak { get; private set; }

        /// <summary>A12.5: beste OdolEfektuak baten konfigurazioa (Creep-arena) etsai berri batentzat (familiak).</summary>
        public void TxantiloitikKonfiguratu(Etsaia etsaia, OdolEfektuak txantiloia)
        {
            Konfiguratu(etsaia, txantiloia._inpaktua, txantiloia._heriotza, txantiloia._eskala);
            _iraupena = txantiloia._iraupena;
        }

        public void Konfiguratu(Etsaia etsaia, GameObject inpaktua, GameObject heriotza, float eskala)
        {
            _etsaia = etsaia;
            _inpaktua = inpaktua;
            _heriotza = heriotza;
            _eskala = eskala;
        }

        private void OnEnable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa += Inpaktua;
                _etsaia.Hildakoa += Hildakoa;
            }
        }

        private void OnDisable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa -= Inpaktua;
                _etsaia.Hildakoa -= Hildakoa;
            }
        }

        private void Inpaktua(Etsaia etsaia, KalteInfo kaltea, bool txundituta)
        {
            if (Time.time - _azkena < Tartea)
            {
                return;
            }

            _azkena = Time.time;
            Vector3 n = kaltea.Norabidea.sqrMagnitude > 0.0001f ? kaltea.Norabidea.normalized : transform.forward;
            Sortu(_inpaktua, kaltea.Puntua, Quaternion.LookRotation(n));
        }

        private void Hildakoa(Etsaia etsaia)
        {
            Vector3 lekua = transform.position + Vector3.up * 0.05f;
            if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out RaycastHit jo, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                lekua = jo.point + jo.normal * 0.02f;
            }

            Sortu(_heriotza, lekua, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }

        private void Sortu(GameObject aurrefab, Vector3 lekua, Quaternion biraketa)
        {
            if (SortuEfektua(aurrefab, lekua, biraketa, _eskala, _iraupena))
            {
                Sortuak++;
            }
        }

        private static bool SortuEfektua(GameObject aurrefab, Vector3 lekua, Quaternion biraketa, float eskala, float iraupena)
        {
            if (aurrefab == null)
            {
                return false;
            }

            GameObject o = Instantiate(aurrefab, lekua, biraketa);
            o.transform.localScale *= eskala;
            foreach (ParticleSystem ps in o.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule m = ps.main;
                m.loop = false;
                ps.Play(true);
            }

            Destroy(o, iraupena);
            return true;
        }

        /// <summary>A8: munstroaren aurrefabrikatuko odol-efektuak (Resources), NPC-entzat. Klon garbian ez dago: false.</summary>
        private static OdolEfektuak Txantiloia()
        {
            GameObject a = Resources.Load<GameObject>("Borroka/PF_Munstroa_Creep");
            return a != null ? a.GetComponent<OdolEfektuak>() : null;
        }

        /// <summary>A8: odol-zipriztina edozein lekutan (adib. NPC-ak zauritzean).</summary>
        public static bool Zipriztina(Vector3 lekua, Vector3 norabidea)
        {
            OdolEfektuak t = Txantiloia();
            Vector3 n = norabidea.sqrMagnitude > 0.0001f ? norabidea.normalized : Vector3.forward;
            return t != null && SortuEfektua(t._inpaktua, lekua, Quaternion.LookRotation(n), t._eskala * 0.8f, t._iraupena);
        }

        /// <summary>A8: odol-putzua lurrean (adib. NPC bat hiltzean).</summary>
        public static bool Putzua(Vector3 lekua)
        {
            OdolEfektuak t = Txantiloia();
            if (t == null)
            {
                return false;
            }

            Vector3 p = lekua + Vector3.up * 0.05f;
            if (Physics.Raycast(lekua + Vector3.up, Vector3.down, out RaycastHit jo, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                p = jo.point + jo.normal * 0.02f;
            }

            return SortuEfektua(t._heriotza, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), t._eskala * 0.8f, t._iraupena);
        }
    }
}
