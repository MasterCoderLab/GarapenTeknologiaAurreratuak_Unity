using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Munstroaren jarrera, animazioaren gainean (LateUpdate): bizkarra makurtuta, lepoa aurrera, burua gora begira, sorbaldak aurrera eta
    /// arnasa. Kolpe bakoitzean atzera-astindu bat, tiroaren norabidean, pixkanaka itzaltzen dena (txunditu gabe ere inpaktua ikusten da).
    /// Klip humanoide berak (UAL, CC0) erabiltzen ditu: gizakiaren mugimendua munstro-silueta bihurtzen du, animazio berririk gabe.
    /// </summary>
    public sealed class MunstroJarrera : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private Etsaia _etsaia;
        [Tooltip("Bizkarra aurrera (gradu, bizkarrezurra + bularra).")]
        [SerializeField] private float _makurdura = 26f;
        [SerializeField] private float _lepoa = 16f;
        [Tooltip("Burua gora (negatiboa), begirada aurrera mantentzeko.")]
        [SerializeField] private float _burua = -30f;
        [SerializeField] private float _sorbaldak = 14f;
        [SerializeField] private float _arnasa = 2.5f;
        [SerializeField] private float _kolpeAngelua = 18f;

        private Transform _bizkarra;
        private Transform _bularra;
        private Transform _lepoaH;
        private Transform _buruaH;
        private Transform _klabikulaE;
        private Transform _klabikulaS;
        private float _kolpea;
        private float _bihurdura;
        private float _fasea;

        /// <summary>Uneko kolpe-astinduaren angelua (gradu; probetarako).</summary>
        public float KolpeAngelua => _kolpea;

        public void Konfiguratu(Animator animatzailea, Etsaia etsaia)
        {
            _animator = animatzailea;
            _etsaia = etsaia;
        }

        private void Awake()
        {
            _fasea = Random.value * 10f;
            if (_animator == null || !_animator.isHuman)
            {
                Debug.LogWarning($"ECL_BORROKA_OHARRA {name}: MunstroJarrera-k Animator humanoidea behar du; jarrera desgaituta.");
                enabled = false;
                return;
            }

            _bizkarra = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _bularra = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _lepoaH = _animator.GetBoneTransform(HumanBodyBones.Neck);
            _buruaH = _animator.GetBoneTransform(HumanBodyBones.Head);
            _klabikulaE = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            _klabikulaS = _animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        }

        private void OnEnable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa += KolpeaJaso;
            }
        }

        private void OnDisable()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa -= KolpeaJaso;
            }
        }

        private void KolpeaJaso(Etsaia etsaia, KalteInfo kaltea, bool txundituta)
        {
            Vector3 n = kaltea.Norabidea;
            n.y = 0f;
            if (n.sqrMagnitude < 0.0001f)
            {
                return;
            }

            n.Normalize();
            // Aurretik jota (norabidea aurrerakoaren aurkakoa): atzera makurtu. Albotik: bihurdura.
            float indarra = txundituta ? 1.4f : 1f;
            _kolpea = Mathf.Clamp(_kolpea + Vector3.Dot(n, transform.forward) * _kolpeAngelua * indarra, -_kolpeAngelua * 1.6f, _kolpeAngelua * 1.6f);
            _bihurdura = Mathf.Clamp(_bihurdura + Vector3.Dot(n, transform.right) * _kolpeAngelua * 0.8f * indarra, -_kolpeAngelua, _kolpeAngelua);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float itzali = 1f - Mathf.Exp(-9f * dt);
            _kolpea = Mathf.Lerp(_kolpea, 0f, itzali);
            _bihurdura = Mathf.Lerp(_bihurdura, 0f, itzali);
            float arnasa = Mathf.Sin((Time.time + _fasea) * 2.2f) * _arnasa;
            Vector3 eskuina = transform.right;
            Vector3 gora = transform.up;
            float makurdura = _makurdura + arnasa;
            Biratu(_bizkarra, eskuina, makurdura * 0.45f + _kolpea * 0.5f);
            Biratu(_bularra, eskuina, makurdura * 0.55f + _kolpea * 0.5f);
            Biratu(_bularra, gora, _bihurdura);
            Biratu(_lepoaH, eskuina, _lepoa);
            Biratu(_buruaH, eskuina, _burua - arnasa * 0.5f);
            Biratu(_klabikulaE, gora, _sorbaldak);
            Biratu(_klabikulaS, gora, -_sorbaldak);
        }

        private static void Biratu(Transform hezurra, Vector3 ardatza, float graduak)
        {
            if (hezurra != null)
            {
                hezurra.rotation = Quaternion.AngleAxis(graduak, ardatza) * hezurra.rotation;
            }
        }
    }
}
