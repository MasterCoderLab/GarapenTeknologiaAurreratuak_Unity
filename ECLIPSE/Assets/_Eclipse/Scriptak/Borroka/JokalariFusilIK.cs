using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A9: HypJo-k fusilari bi eskuz eusten dio (Animator-aren IK pasa, "Arma" geruza; HypJo-ren Animator-aren objektuan bertan).
    /// UAL-ek ez du fusil-animaziorik: fusilaren posea prozedurala da — kulata eskuineko sorbaldan, kanoia erretikulara (apuntatzean edo
    /// tiro egin berritan) edo behera eta aurrera (prest-jarrera) —, eta eskuak IK-z armaren gainean jartzen dira: eskuina heldulekuan,
    /// ezkerra eskupekoan (FBX-ko EskuEzkerra). Birkargan, fusila alboratzen da eta ezkerreko eskua askatzen da (Pistol_Reload klipa);
    /// tiro bakoitzean atzerakada txiki bat. Sorbaldak aurreko fotogramatik hartzen dira erroarekiko (gaurko erroaren posizioarekin):
    /// korrika egitean ez dago atzerapenik. JokalariArma-k fusilaren eredua LateUpdate-n jartzen du pose berean.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class JokalariFusilIK : MonoBehaviour
    {
        private Animator _an;
        private JokalariArma _arma;
        private Transform _erroa;
        private Transform _sorbaldaEskuina;
        private Transform _sorbaldaEzkerra;
        private Vector3 _eskuinLokala;
        private Vector3 _ezkerLokala;
        private bool _hezurrak;
        private float _pisua;
        private float _altxatuta;
        private float _atzerakada;

        /// <summary>Eskuineko eskumuturra (Mixamo-ren RightHand hezurra) fusilaren espazioan: heldulekuaren atzean eta apur bat gorago (ahurra heldulekuan).</summary>
        public static readonly Vector3 EskuinEskumuturra = new Vector3(0.02f, 0.03f, -0.065f);

        /// <summary>
        /// Ezkerreko eskumuturra, eskupeko euskarriarekiko (EskuEzkerra): azpian, ezkerrean eta atzerago. FBX-ko marka eskupekoaren aurreko
        /// muturrean dago (kulatatik 0,66 m): eskua 12 cm atzerago, eskupekoaren erdian (HypJo-ren besoak erosoago iristen du; kapturekin doitua).
        /// </summary>
        public static readonly Vector3 EzkerEskumuturra = new Vector3(-0.03f, -0.045f, -0.17f);

        /// <summary>Fusilaren posea (heldulekua jatorrian), fotograma honetarako.</summary>
        public Pose Posea { get; private set; }

        public bool PoseaPrest { get; private set; }

        /// <summary>IK-aren pisua (0 EMP-arekin; 1 fusila eskuan): probetarako.</summary>
        public float Pisua => _pisua;

        public void Konfiguratu(JokalariArma arma, Animator an)
        {
            _arma = arma;
            _an = an;
            _erroa = an.transform;
            _sorbaldaEskuina = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _sorbaldaEzkerra = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        }

        /// <summary>Tiro bakoitzean: atzerakada bisuala (kulata atzera eta kanoia gora, berehala berreskuratzen da).</summary>
        public void Atzerakada() => _atzerakada = 1f;

        /// <summary>LateUpdate-n (animazioa eta IK-a ondoren): sorbaldak erroarekiko gorde, hurrengo fotogramako IK-rako.</summary>
        public void HezurrakGorde()
        {
            if (_erroa == null || _sorbaldaEskuina == null || _sorbaldaEzkerra == null)
            {
                return;
            }

            _eskuinLokala = _erroa.InverseTransformPoint(_sorbaldaEskuina.position);
            _ezkerLokala = _erroa.InverseTransformPoint(_sorbaldaEzkerra.position);
            _hezurrak = true;
        }

        private void OnAnimatorIK(int geruza)
        {
            if (_an == null || _arma == null)
            {
                return;
            }

            // A11: katana aktiboa denean, haren IK-ak agintzen du (JokalariKatanaIK): hemen ez da pisurik idazten.
            if (_arma.Aktiboa == ArmaMota.Katana)
            {
                _pisua = 0f;
                PoseaPrest = false;
                return;
            }

            bool aktibo = _hezurrak && _arma.FusilaDu && _arma.Aktiboa == ArmaMota.Fusila && _arma.Fusila != null;
            _pisua = Mathf.MoveTowards(_pisua, aktibo ? 1f : 0f, Time.deltaTime / 0.18f);
            if (!aktibo && _pisua <= 0f)
            {
                PoseaPrest = false;
                Pisuak(0f, 0f);
                return;
            }

            Vector3 sorbalda = _erroa.TransformPoint(_eskuinLokala);
            Vector3 ezkerSorbalda = _erroa.TransformPoint(_ezkerLokala);
            Vector3 aurrera = _erroa.forward;
            Vector3 eskuina = _erroa.right;

            // Apuntatzean edo tiro egin berritan (0,6 s), kanoia erretikulara; bestela prest-jarrera (behera 30°, ezkerrera 12°).
            bool altxatu = _arma.Apuntatzen || Time.time - _arma.AzkenTiroDenbora < 0.6f;
            _altxatuta = Mathf.MoveTowards(_altxatuta, altxatu ? 1f : 0f, Time.deltaTime / 0.12f);
            // Prest-jarrera: kulata sorbaldaren poltsikoan, kanoia behera (28°) eta gorputzaren aurretik ezkerrera (25°): ezkerreko eskua iristen da.
            Vector3 behera = Quaternion.AngleAxis(-25f, Vector3.up) * Quaternion.AngleAxis(28f, eskuina) * aurrera;
            Vector3 kulataGora = sorbalda - eskuina * 0.07f + Vector3.up * 0.015f;
            Vector3 kulataBehera = sorbalda - eskuina * 0.06f - Vector3.up * 0.04f;
            Vector3 kulata = Vector3.Lerp(kulataBehera, kulataGora, _altxatuta);
            Vector3 helburua = _altxatuta > 0f ? _arma.ApuntuPuntua() : kulata + aurrera;
            Vector3 gora = helburua - kulata;
            Vector3 norabidea = Vector3.Slerp(behera, gora.sqrMagnitude > 0.04f ? gora.normalized : aurrera, _altxatuta).normalized;

            float birkarga = Mathf.Sin(_arma.FusilLogika.BirkargaAurrerapena(Time.time) * Mathf.PI);
            Quaternion bira = Quaternion.LookRotation(norabidea, Vector3.up) * Quaternion.Euler(-3f * _atzerakada + 10f * birkarga, 0f, 32f * birkarga);
            kulata -= norabidea * (0.03f * _atzerakada);
            Vector3 heldulekua = kulata + bira * new Vector3(0f, -0.1f, 0.21f);
            Posea = new Pose(heldulekua, bira);
            PoseaPrest = true;

            Vector3 eskuinHelburua = heldulekua + bira * EskuinEskumuturra;
            Vector3 eskuEzkerra = heldulekua + bira * (_arma.FusilEskuEzkerra + EzkerEskumuturra);
            float ezkerPisua = _pisua * Mathf.Lerp(1f, 0.1f, birkarga);
            Pisuak(_pisua, ezkerPisua);
            _an.SetIKPosition(AvatarIKGoal.RightHand, eskuinHelburua);
            _an.SetIKPosition(AvatarIKGoal.LeftHand, eskuEzkerra);
            _an.SetIKHintPosition(AvatarIKHint.RightElbow, sorbalda + eskuina * 0.16f - Vector3.up * 0.32f - norabidea * 0.06f);
            _an.SetIKHintPosition(AvatarIKHint.LeftElbow, ezkerSorbalda - eskuina * 0.08f - Vector3.up * 0.34f + norabidea * 0.18f);
            if (_altxatuta > 0f)
            {
                _an.SetLookAtWeight(0.55f * _pisua * _altxatuta, 0.2f, 0.65f, 0f, 0.5f);
                _an.SetLookAtPosition(helburua);
            }

            _atzerakada = Mathf.MoveTowards(_atzerakada, 0f, Time.deltaTime * 12f);
        }

        private void Pisuak(float eskuina, float ezkerra)
        {
            _an.SetIKPositionWeight(AvatarIKGoal.RightHand, eskuina);
            _an.SetIKPositionWeight(AvatarIKGoal.LeftHand, ezkerra);
            _an.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            _an.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            _an.SetIKHintPositionWeight(AvatarIKHint.RightElbow, eskuina * 0.7f);
            _an.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, ezkerra * 0.6f);
            if (eskuina <= 0f)
            {
                _an.SetLookAtWeight(0f);
            }
        }
    }
}
