using UnityEngine;

namespace Eclipse.Efektuak
{
    /// <summary>Menu nagusiko kamera (A7): helburuaren inguruan oso poliki kulunkatzen da (dolly arina eta altuera-arnasa), zinema-giroa emateko.</summary>
    public sealed class MenuKamera : MonoBehaviour
    {
        [SerializeField] private Vector3 _helburua = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float _erradioa = 6.2f;
        [SerializeField] private float _altuera = 1.9f;
        [SerializeField] private float _angelua = 18f;
        [SerializeField] private float _abiadura = 0.06f;

        private void LateUpdate()
        {
            float t = Time.unscaledTime * _abiadura;
            float a = (Mathf.Sin(t) * _angelua - 180f) * Mathf.Deg2Rad;
            Vector3 p = _helburua + new Vector3(Mathf.Sin(a) * _erradioa, _altuera - _helburua.y + Mathf.Sin(t * 1.7f) * 0.15f, Mathf.Cos(a) * _erradioa);
            transform.position = p;
            transform.LookAt(_helburua + new Vector3(Mathf.Sin(t * 0.8f) * 0.3f, 0f, 0f));
        }
    }
}
