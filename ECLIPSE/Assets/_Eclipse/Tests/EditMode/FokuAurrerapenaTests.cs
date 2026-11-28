using System.Collections.Generic;
using Eclipse.Efektuak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>
    /// A10.4: kasko-argiaren kokapena hormen aurrean (JokalariArgia.FokuAurrerapena), fisika errealarekin.
    /// Geometria urrun (6000 m) eta HideAndDontSave: irekita dagoen eszena ez da ukitzen.
    /// </summary>
    public class FokuAurrerapenaTests
    {
        private static readonly Vector3 Bularra = new Vector3(6000f, 6000f, 6000f);
        private readonly List<GameObject> _objektuak = new List<GameObject>();

        [TearDown]
        public void Garbitu()
        {
            foreach (GameObject o in _objektuak)
            {
                Object.DestroyImmediate(o);
            }

            _objektuak.Clear();
            Physics.SyncTransforms();
        }

        private void Horma(float distantzia)
        {
            var o = new GameObject("FokuProba_Horma") { hideFlags = HideFlags.HideAndDontSave };
            o.transform.position = Bularra + Vector3.forward * (distantzia + 0.1f);
            o.AddComponent<BoxCollider>().size = new Vector3(4f, 4f, 0.2f);
            _objektuak.Add(o);
            Physics.SyncTransforms();
        }

        [Test]
        public void HormarikGabe_LehengoAurrerapena()
        {
            float d = JokalariArgia.FokuAurrerapena(Bularra, Vector3.forward, JokalariArgia.FokuAurrera, Physics.DefaultRaycastLayers);
            Assert.That(d, Is.EqualTo(JokalariArgia.FokuAurrera).Within(1e-4f));
        }

        [Test]
        public void HormaHurbil_FokuaHormarenAurrean()
        {
            // Jokalaria hormaren kontra: bularretik kolisiora 0,35 m (Play-n neurtua). Lehen fokua 0,45 m-ra zegoen: hormaz bestaldean.
            Horma(0.35f);
            float d = JokalariArgia.FokuAurrerapena(Bularra, Vector3.forward, JokalariArgia.FokuAurrera, Physics.DefaultRaycastLayers);
            Assert.That(d, Is.LessThanOrEqualTo(0.35f - JokalariArgia.HormaTartea + 1e-3f));
            Assert.That(d, Is.GreaterThanOrEqualTo(0.05f - 1e-4f));
        }

        [Test]
        public void HormaOsoHurbil_GutxienekoAurrerapena()
        {
            Horma(0.1f);
            float d = JokalariArgia.FokuAurrerapena(Bularra, Vector3.forward, JokalariArgia.FokuAurrera, Physics.DefaultRaycastLayers);
            Assert.That(d, Is.EqualTo(0.05f).Within(1e-3f));
        }
    }
}
