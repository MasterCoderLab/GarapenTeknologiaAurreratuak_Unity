using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A12.5: armadura metalikoaren inpaktuak (soldadu ustela): txinpartak (partikula-sistema bakarra, Emit; etsaiaren txundidura-partikularen
    /// materialaren kopia zuria, kolorea igorpenean) eta metal-soinua (audio v3, grabaketa errealak), kolpe-puntuan. Buruan odola (Etsaia).
    /// </summary>
    public sealed class ArmaduraInpaktuak : MonoBehaviour
    {
        private const float Tartea = 0.06f;
        private static readonly string[] Soinuak = { "Audioa/A11v3/Inpaktuak/Inpaktua_Metala_1", "Audioa/A11v3/Inpaktuak/Inpaktua_Metala_2", "Audioa/A11v3/Inpaktuak/Inpaktua_Metala_3" };

        private Etsaia _etsaia;
        private ParticleSystem _txinpartak;
        private Material _materiala;
        private AudioSource _iturria;
        private float _azkena = float.NegativeInfinity;

        public int Inpaktuak { get; private set; }

        public void Konfiguratu(Etsaia etsaia, Material oinarria)
        {
            _etsaia = etsaia;
            _iturria = gameObject.AddComponent<AudioSource>();
            _iturria.playOnAwake = false;
            _iturria.spatialBlend = 1f;
            _iturria.minDistance = 2f;
            _iturria.maxDistance = 25f;
            if (oinarria != null)
            {
                _materiala = new Material(oinarria) { name = "M_Armadura_Txinpartak (runtime)" };
                foreach (string p in new[] { "_BaseColor", "_Color", "_TintColor" })
                {
                    if (_materiala.HasProperty(p))
                    {
                        _materiala.SetColor(p, Color.white);
                    }
                }
            }

            enabled = false;
            enabled = true;
        }

        private void OnEnable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa += Inpaktua;
            }
        }

        private void OnDisable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa -= Inpaktua;
            }
        }

        private void OnDestroy()
        {
            if (_materiala != null)
            {
                Destroy(_materiala);
            }
        }

        private void Inpaktua(Etsaia etsaia, KalteInfo kaltea, bool txundituta)
        {
            if (kaltea.Zona == KalteZona.Burua || Time.time - _azkena < Tartea)
            {
                return;
            }

            _azkena = Time.time;
            Inpaktuak++;
            Vector3 n = kaltea.Norabidea.sqrMagnitude > 1e-4f ? -kaltea.Norabidea.normalized : transform.forward;
            Txinpartak(kaltea.Puntua, n);
            AudioClip k = Resources.Load<AudioClip>(Soinuak[Random.Range(0, Soinuak.Length)]);
            if (k != null && _iturria != null)
            {
                _iturria.pitch = Random.Range(0.9f, 1.08f);
                _iturria.PlayOneShot(k, 0.85f * Jokoa.JokoAukerak.Efektuak);
            }
        }

        private void Txinpartak(Vector3 lekua, Vector3 norabidea)
        {
            if (_materiala == null)
            {
                return;
            }

            if (_txinpartak == null)
            {
                var o = new GameObject("Armadura_Txinpartak") { layer = 2 };
                o.transform.SetParent(transform, false);
                _txinpartak = o.AddComponent<ParticleSystem>();
                _txinpartak.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule m = _txinpartak.main;
                m.playOnAwake = false;
                m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
                m.startColor = new Color(1f, 0.72f, 0.35f, 1f);
                m.gravityModifier = 1.4f;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.maxParticles = 80;
                ParticleSystem.EmissionModule e = _txinpartak.emission;
                e.rateOverTime = 0f;
                ParticleSystem.ShapeModule sh = _txinpartak.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 38f;
                sh.radius = 0.02f;
                var r = o.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = _materiala;
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 2.4f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _txinpartak.transform.SetPositionAndRotation(lekua, Quaternion.LookRotation(norabidea));
            _txinpartak.Emit(Random.Range(10, 18));
        }
    }
}
