using System.Linq;
using Eclipse.Borroka;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>
    /// A11.10: katanaren eraso-egoeren taula (JokalariKatana.ErasoEgoerak, iturri bakarra) koherentea dela eta JokalariBisualTresna-k
    /// eraikitako Animator-a taularekin bat datorrela (egoera, klipa eta abiadura).
    /// </summary>
    public class A11KatanaUal2Tests
    {
        private const string Kontrolagailua = "Assets/_Eclipse/Datuak/Jokalaria/AC_Jokalaria.controller";

        [Test]
        public void Taula_BalioakTartean()
        {
            Assert.AreEqual(JokalariKatana.ErasoEgoerak.Length, JokalariKatana.ErasoEgoerak.Select(e => e.Egoera).Distinct().Count(), "egoera bikoiztuak");
            foreach ((string egoera, string klipa, float abiadura, float hasiera, float konpentsazioa, float biraketa) in JokalariKatana.ErasoEgoerak)
            {
                Assert.That(abiadura, Is.InRange(0.01f, 3f), egoera);
                Assert.That(hasiera, Is.InRange(0f, 0.99f), egoera);
                Assert.That(konpentsazioa, Is.InRange(0f, 1f), egoera);
                Assert.That(Mathf.Abs(biraketa), Is.LessThanOrEqualTo(60f), egoera);
                Assert.IsFalse(string.IsNullOrEmpty(klipa), egoera);
            }
        }

        [Test]
        public void Urratsak_EgoeraEzagunak()
        {
            for (int urratsa = 0; urratsa <= 3; urratsa++)
            {
                string egoera = JokalariKatana.ErasoEgoera(urratsa);
                Assert.IsNotNull(JokalariKatana.Klipa(egoera), egoera);
            }

            Assert.AreEqual("Astuna", JokalariKatana.ErasoEgoera(3));
            Assert.IsNotNull(JokalariKatana.Klipa("Karga"));
            Assert.AreEqual(1f, JokalariKatana.Abiadura("EzDago"));
        }

        [Test]
        public void Animatzailea_TaularekinBat()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Kontrolagailua);
            Assert.IsNotNull(ac, Kontrolagailua);
            AnimatorControllerLayer geruza = ac.layers.FirstOrDefault(l => l.name == "KatanaErasoa");
            Assert.IsNotNull(geruza, "KatanaErasoa geruza");
            foreach ((string egoera, string klipa, float abiadura, float _, float _, float _) in JokalariKatana.ErasoEgoerak)
            {
                AnimatorState s = geruza.stateMachine.states.Select(x => x.state).FirstOrDefault(x => x.name == egoera);
                Assert.IsNotNull(s, egoera);
                Assert.AreEqual(klipa, s.motion != null ? s.motion.name : null, egoera);
                Assert.AreEqual(abiadura, s.speed, 1e-4f, egoera);
            }
        }
    }
}
