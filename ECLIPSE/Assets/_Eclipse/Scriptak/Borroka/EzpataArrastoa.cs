using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A11: ezpataren arrastoa: palaren oinarritik puntarako zinta, azken laginekin (≈0,12 s) eta alfa desagertzen. Munduko
    /// koordenatuetan eraikitzen da (objektua gurasorik gabe eta identitate-transformazioarekin), beraz pertsonaiaren mugimenduak
    /// ez du okertzen. <see cref="Aktibo"/> false denean ez da lagin berririk gehitzen, eta daudenak desagertzen dira.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EzpataArrastoa : MonoBehaviour
    {
        private const int LaginGehienez = 48;

        private struct Lagina
        {
            public Vector3 A;
            public Vector3 B;
            public float T;
        }

        private readonly List<Lagina> _laginak = new List<Lagina>(LaginGehienez);
        private readonly List<Vector3> _erpinak = new List<Vector3>(LaginGehienez * 2);
        private readonly List<Color> _koloreak = new List<Color>(LaginGehienez * 2);
        private readonly List<int> _triangeluak = new List<int>(LaginGehienez * 6);
        private Transform _oinarria;
        private Transform _punta;
        private Mesh _mesh;
        private MeshRenderer _errendatzailea;

        /// <summary>Lagin baten bizitza (s).</summary>
        public float Iraupena { get; set; } = 0.13f;

        public Color Kolorea { get; set; } = new Color(0.35f, 0.9f, 1f, 0.6f);

        public bool Aktibo { get; set; }

        /// <summary>Uneko lagin-kopurua (probetarako).</summary>
        public int LaginKopurua => _laginak.Count;

        /// <summary>Arrastoa sortu: objektu berria eszenaren erroan, materialarekin.</summary>
        public static EzpataArrastoa Sortu(Transform oinarria, Transform punta, Material materiala)
        {
            var o = new GameObject("KatanaArrastoa");
            var arrastoa = o.AddComponent<EzpataArrastoa>();
            arrastoa._oinarria = oinarria;
            arrastoa._punta = punta;
            arrastoa._errendatzailea = o.GetComponent<MeshRenderer>();
            arrastoa._errendatzailea.sharedMaterial = materiala;
            arrastoa._errendatzailea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arrastoa._errendatzailea.receiveShadows = false;
            arrastoa._mesh = new Mesh { name = "KatanaArrastoa" };
            arrastoa._mesh.MarkDynamic();
            o.GetComponent<MeshFilter>().sharedMesh = arrastoa._mesh;
            return arrastoa;
        }

        private void LateUpdate()
        {
            if (_oinarria == null || _punta == null)
            {
                return;
            }

            float t = Time.time;
            if (Aktibo)
            {
                if (_laginak.Count == LaginGehienez)
                {
                    _laginak.RemoveAt(0);
                }

                _laginak.Add(new Lagina { A = _oinarria.position, B = _punta.position, T = t });
            }

            while (_laginak.Count > 0 && t - _laginak[0].T > Iraupena)
            {
                _laginak.RemoveAt(0);
            }

            Eraiki(t);
        }

        private void Eraiki(float t)
        {
            _mesh.Clear();
            _errendatzailea.enabled = _laginak.Count >= 2;
            if (_laginak.Count < 2)
            {
                return;
            }

            _erpinak.Clear();
            _koloreak.Clear();
            _triangeluak.Clear();
            for (int i = 0; i < _laginak.Count; i++)
            {
                Lagina l = _laginak[i];
                float alfa = Kolorea.a * Mathf.Clamp01(1f - (t - l.T) / Iraupena);
                _erpinak.Add(l.A);
                _erpinak.Add(l.B);
                _koloreak.Add(new Color(Kolorea.r, Kolorea.g, Kolorea.b, alfa * 0.15f));
                _koloreak.Add(new Color(Kolorea.r, Kolorea.g, Kolorea.b, alfa));
                if (i == 0)
                {
                    continue;
                }

                int a = (i - 1) * 2;
                int b = i * 2;
                // Bi aldeetatik ikusgai: lau triangelu.
                _triangeluak.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a, a + 1, b, a + 1, b + 1, b });
            }

            _mesh.SetVertices(_erpinak);
            _mesh.SetColors(_koloreak);
            _mesh.SetTriangles(_triangeluak, 0);
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}
