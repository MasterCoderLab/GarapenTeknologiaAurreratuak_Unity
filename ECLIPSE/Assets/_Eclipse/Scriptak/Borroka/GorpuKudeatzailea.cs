using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A12.5: gorpuen iraupena eta garbiketa (errendimendua): etsai bat hiltzean erregistratzen da; gehienez <see cref="Gehienez"/> gorpu.
    /// Gorpu bakoitza gutxienez <see cref="GutxienezkoIraupena"/> s geratzen da (Dead Space-ren giroa: borrokaren arrastoa ikusten da), eta
    /// kamerak ikusten ez duenean edo urrun dagoenean bakarrik hondoratzen eta ezabatzen da (inoiz ez jokalariaren aurrean, muga gainditu ezean).
    /// Heriotzaren aldakortasuna: erroaren yaw-a ±28° 0,35 s-an (gorpuak ez daude denak pose berean).
    /// Desmenbratzea duten etsaiek beren garbiketa dute (ez dira hemen kudeatzen).
    /// </summary>
    public sealed class GorpuKudeatzailea : MonoBehaviour
    {
        public const int Gehienez = 8;
        public const float GutxienezkoIraupena = 45f;
        public const float UrrunDistantzia = 28f;
        private const float HondoratzeDenbora = 2.5f;

        private static GorpuKudeatzailea _instantzia;
        private readonly List<(Etsaia Etsaia, float Unea, float Yaw0, float YawAldaketa)> _gorpuak = new List<(Etsaia, float, float, float)>();
        private readonly List<(Transform T, float Hasiera, Vector3 Pos0)> _hondoratzen = new List<(Transform, float, Vector3)>();

        public static int Kopurua => _instantzia != null ? _instantzia._gorpuak.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hasi()
        {
            Etsaia.EdozeinHil -= Erregistratu;
            Etsaia.EdozeinHil += Erregistratu;
        }

        private static void Erregistratu(Etsaia etsaia)
        {
            // Nagusia (Esperimentua 004) ez da garbitzen: borrokaren amaierako irudia da.
            if (etsaia == null || etsaia.GetComponent<Desmenbratzea>() != null || etsaia.GetComponent<Esperimentua004>() != null)
            {
                return;
            }

            if (_instantzia == null)
            {
                _instantzia = new GameObject("ECL_GorpuKudeatzailea").AddComponent<GorpuKudeatzailea>();
            }

            _instantzia._gorpuak.Add((etsaia, Time.time, etsaia.transform.eulerAngles.y, Random.Range(-28f, 28f)));
        }

        private void OnDestroy()
        {
            if (_instantzia == this)
            {
                _instantzia = null;
            }
        }

        private void Update()
        {
            Camera kamera = Camera.main;
            for (int i = _gorpuak.Count - 1; i >= 0; i--)
            {
                (Etsaia e, float unea, float yaw0, float aldaketa) = _gorpuak[i];
                if (e == null)
                {
                    _gorpuak.RemoveAt(i);
                    continue;
                }

                float t = Time.time - unea;
                if (t < 0.35f)
                {
                    e.transform.rotation = Quaternion.Euler(0f, yaw0 + aldaketa * Mathf.SmoothStep(0f, 1f, t / 0.35f), 0f);
                }
            }

            // Garbiketa: zaharrak eta ikusten ez direnak; muga gaindituz gero, zaharrena (ikusgai egon arren).
            int gehiegi = _gorpuak.Count - Gehienez;
            for (int i = 0; i < _gorpuak.Count; i++)
            {
                (Etsaia e, float unea, _, _) = _gorpuak[i];
                bool zaharra = Time.time - unea >= GutxienezkoIraupena;
                bool ezkutuan = !Ikusgai(e, kamera);
                if ((zaharra && ezkutuan) || gehiegi > 0)
                {
                    _hondoratzen.Add((e.transform, Time.time, e.transform.position));
                    _gorpuak.RemoveAt(i);
                    i--;
                    gehiegi--;
                }
            }

            for (int i = _hondoratzen.Count - 1; i >= 0; i--)
            {
                (Transform tr, float hasiera, Vector3 p0) = _hondoratzen[i];
                if (tr == null)
                {
                    _hondoratzen.RemoveAt(i);
                    continue;
                }

                float u = (Time.time - hasiera) / HondoratzeDenbora;
                tr.position = p0 + Vector3.down * (1.4f * Mathf.Clamp01(u));
                if (u >= 1f)
                {
                    Destroy(tr.gameObject);
                    _hondoratzen.RemoveAt(i);
                }
            }
        }

        private static bool Ikusgai(Etsaia e, Camera kamera)
        {
            if (kamera != null && Vector3.Distance(kamera.transform.position, e.transform.position) > UrrunDistantzia)
            {
                return false;
            }

            foreach (Renderer r in e.GetComponentsInChildren<Renderer>())
            {
                if (r.isVisible)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
