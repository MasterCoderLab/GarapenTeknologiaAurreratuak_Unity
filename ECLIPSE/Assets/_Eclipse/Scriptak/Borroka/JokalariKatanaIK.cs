using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A11: katana ateratzeko IK-a (Animator-aren objektuan, OnAnimatorIK): eskuineko eskua bizkarreko heldulekura, ukondoa gora eta
    /// kanpora. Katana aktiboa denean, JokalariFusilIK-k ez ditu IK pisuak idazten (bien artean ez dago gatazkarik).
    /// </summary>
    public sealed class JokalariKatanaIK : MonoBehaviour
    {
        private JokalariKatana _katana;
        private JokalariArma _arma;
        private Animator _an;
        private Transform _erroa;

        public void Konfiguratu(JokalariKatana katana, JokalariArma arma, Animator an)
        {
            _katana = katana;
            _arma = arma;
            _an = an;
            _erroa = an.transform;
        }

        private void OnAnimatorIK(int geruza)
        {
            if (_an == null || _katana == null || _arma == null || _arma.Aktiboa != ArmaMota.Katana)
            {
                return;
            }

            bool aktibo = _katana.AteratzeIK(out Vector3 helburua, out float pisua);
            _an.SetIKPositionWeight(AvatarIKGoal.RightHand, aktibo ? pisua : 0f);
            _an.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            _an.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            _an.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            _an.SetIKHintPositionWeight(AvatarIKHint.RightElbow, aktibo ? pisua * 0.8f : 0f);
            _an.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            if (!aktibo)
            {
                return;
            }

            _an.SetIKPosition(AvatarIKGoal.RightHand, helburua);
            Transform sorbalda = _an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Vector3 s = sorbalda != null ? sorbalda.position : helburua;
            _an.SetIKHintPosition(AvatarIKHint.RightElbow, s + _erroa.right * 0.32f + Vector3.up * 0.18f + _erroa.forward * 0.05f);
        }
    }
}
