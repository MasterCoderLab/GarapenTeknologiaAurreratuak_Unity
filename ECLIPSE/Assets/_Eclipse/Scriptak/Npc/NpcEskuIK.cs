using UnityEngine;

namespace Eclipse.Npc
{
    /// <summary>
    /// Soldaduaren ezkerreko eskua fusilaren eskupekoan (A6): Animator-aren IK pasa (OnAnimatorIK, Animator-aren objektuan bertan).
    /// Fusila eskuineko eskuan dago eta NpcKontrola-k orientatzen du; esku honek bi eskuz eusten diola ikusarazten du.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class NpcEskuIK : MonoBehaviour
    {
        [SerializeField] private Transform _helburua;
        [SerializeField, Range(0f, 1f)] private float _pisua = 1f;

        private Animator _animator;

        public Transform Helburua => _helburua;

        public void Konfiguratu(Transform helburua, float pisua)
        {
            _helburua = helburua;
            _pisua = pisua;
        }

        private void Awake() => _animator = GetComponent<Animator>();

        private void OnAnimatorIK(int geruza)
        {
            if (_animator == null || _helburua == null)
            {
                return;
            }

            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _pisua);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _pisua * 0.6f);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, _helburua.position);
            _animator.SetIKRotation(AvatarIKGoal.LeftHand, _helburua.rotation);
        }
    }
}
