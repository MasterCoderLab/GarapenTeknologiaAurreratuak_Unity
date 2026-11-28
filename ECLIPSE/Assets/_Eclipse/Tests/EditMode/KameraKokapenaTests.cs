using System.Collections.Generic;
using Eclipse.Proba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>
    /// A10.4: hirugarren pertsonako kameraren kokapena (EsploratzaileKontrola.KameraKokapena), fisika errealarekin.
    /// Geometria urrun sortzen da (5000 m) eta HideAndDontSave: irekita dagoen eszena ez da ukitzen.
    /// </summary>
    public class KameraKokapenaTests
    {
        private static readonly Vector3 Burua = new Vector3(5000f, 5000f, 5000f);
        private static readonly Vector3 Sorbalda = new Vector3(0.45f, 0f, -2.2f);
        private const float Erradioa = 0.2f;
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

        private void Horma(Vector3 zentroa, Vector3 tamaina)
        {
            var o = new GameObject("KameraProba_Horma") { hideFlags = HideFlags.HideAndDontSave };
            o.transform.position = zentroa;
            o.AddComponent<BoxCollider>().size = tamaina;
            _objektuak.Add(o);
            Physics.SyncTransforms();
        }

        [Test]
        public void EspazioIrekian_LehengoKokapenaBera()
        {
            Vector3 k = EsploratzaileKontrola.KameraKokapena(Burua, Quaternion.identity, Sorbalda, Erradioa, Physics.DefaultRaycastLayers, out float d);
            Assert.That(Vector3.Distance(k, Burua + Sorbalda), Is.LessThan(2e-3f)); // 5000 m-ko koma mugikorraren doitasuna
            Assert.That(d, Is.EqualTo(Sorbalda.magnitude).Within(2e-3f));
        }

        [Test]
        public void EskuinekoHormaHurbil_KameraEzDaBururaHurbiltzen()
        {
            // Horma eskuinean, buruaren erditik 0,5 m-ra (barneko aurpegia 0,4 m-ra), luzea atzera.
            Horma(Burua + new Vector3(0.5f, 0f, -2f), new Vector3(0.2f, 4f, 8f));
            Vector3 k = EsploratzaileKontrola.KameraKokapena(Burua, Quaternion.identity, Sorbalda, Erradioa, Physics.DefaultRaycastLayers, out float d);
            Assert.That(d, Is.GreaterThan(2.0f), "kamera atzean geratu behar da (lehen ~0,7 m)");
            Assert.That(k.x, Is.LessThan(Burua.x + 0.4f - Erradioa + 1e-3f), "kamera ez da hormaren barruan sartzen");
            Assert.That(Physics.CheckSphere(k, Erradioa - 0.01f), Is.False);
        }

        [Test]
        public void AtzekoHorma_KameraHormarenAurrean()
        {
            Horma(Burua + new Vector3(0f, 0f, -1.1f), new Vector3(6f, 4f, 0.2f));
            Vector3 k = EsploratzaileKontrola.KameraKokapena(Burua, Quaternion.identity, Sorbalda, Erradioa, Physics.DefaultRaycastLayers, out float d);
            Assert.That(k.z, Is.GreaterThan(Burua.z - 1.0f + Erradioa - 1e-3f), "kamera ez da atzeko horma zeharkatzen");
            Assert.That(d, Is.LessThan(1.0f));
            Assert.That(Physics.CheckSphere(k, Erradioa - 0.01f), Is.False);
        }

        [Test]
        public void BiraketarekinEtaApuntatzean_HormaEzZeharkatu()
        {
            // Apuntatzeko desplazamendua (JokalariArma.ApuntuDesplazamendua) eta 30°-ko pitch-a, horma eskuinean.
            Horma(Burua + new Vector3(0.45f, 0f, -1f), new Vector3(0.2f, 6f, 6f));
            Quaternion q = Quaternion.Euler(30f, 0f, 0f);
            Vector3 k = EsploratzaileKontrola.KameraKokapena(Burua, q, new Vector3(0.6f, 0.05f, -1.3f), Erradioa, Physics.DefaultRaycastLayers, out float d);
            Assert.That(Physics.CheckSphere(k, Erradioa - 0.01f), Is.False);
            Assert.That(Physics.SphereCast(Burua, Erradioa - 0.01f, (k - Burua).normalized, out _, d), Is.False, "burutik kamerara libre");
            Assert.That(d, Is.GreaterThan(1.0f));
        }
    }
}
