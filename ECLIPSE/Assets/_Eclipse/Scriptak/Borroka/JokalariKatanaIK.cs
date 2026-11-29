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

            // A12.1: blokeoa: eskuineko eskua bularraren aurrera (goarda); ateratzearen IK-ak lehentasuna du.
            if (!_katana.AteratzeIK(out _, out _) && _katana.BlokeoIK(out Vector3 goarda, out float gPisua))
            {
                _an.SetIKPositionWeight(AvatarIKGoal.RightHand, gPisua * 0.85f);
                _an.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                _an.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                _an.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                _an.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                _an.SetIKPosition(AvatarIKGoal.RightHand, goarda);
                _an.SetIKHintPositionWeight(AvatarIKHint.RightElbow, gPisua * 0.6f);
                _an.SetIKHintPosition(AvatarIKHint.RightElbow, goarda + _erroa.right * 0.3f - _erroa.forward * 0.15f - Vector3.up * 0.15f);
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
