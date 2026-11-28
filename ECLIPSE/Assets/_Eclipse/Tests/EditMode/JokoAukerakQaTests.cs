using Eclipse.Jokoa;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>QA isolamendua (Editorean bakarrik): QA saioetan aukerak memorian; erabiltzailearen PlayerPrefs-ak ez dira ukitzen.</summary>
    public sealed class JokoAukerakQaTests
    {
        private string _aurrekoa;

        [SetUp]
        public void Prestatu() => _aurrekoa = SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);

        [TearDown]
        public void Garbitu()
        {
            if (string.IsNullOrEmpty(_aurrekoa))
            {
                SessionState.EraseString(JokoGordeketa.QaKarpetaGakoa);
            }
            else
            {
                SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, _aurrekoa);
            }
        }

        [Test]
        public void QaSaioan_AukerakMemorian_PlayerPrefsUkituGabe()
        {
            const string gakoa = "ECLIPSE_Orokorra";
            bool bazegoen = PlayerPrefs.HasKey(gakoa);
            float benetakoa = PlayerPrefs.GetFloat(gakoa, -1f);
            SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, "qa_proba_a_" + System.Guid.NewGuid().ToString("N"));
            // Babesa: memoria-biltegia aktibo ez badago, ez idatzi (bestela erabiltzailearen hobespenak arriskuan leudeke).
            Assume.That(JokoAukerak.QaBiltegiaAktibo, Is.True);
            Assert.That(JokoAukerak.Orokorra, Is.EqualTo(0.9f).Within(1e-4f), "saio berria: balio lehenetsiak");
            JokoAukerak.Orokorra = 0.3f;
            JokoAukerak.PantailaOsoa = false;
            JokoAukerak.Gorde();
            Assert.That(JokoAukerak.Orokorra, Is.EqualTo(0.3f).Within(1e-4f));
            Assert.That(JokoAukerak.PantailaOsoa, Is.False);
            Assert.That(PlayerPrefs.HasKey(gakoa), Is.EqualTo(bazegoen), "erabiltzailearen PlayerPrefs-ean gakoa sortu edo ezabatu da");
            Assert.That(PlayerPrefs.GetFloat(gakoa, -1f), Is.EqualTo(benetakoa), "erabiltzailearen bolumena aldatu da");
        }

        [Test]
        public void QaSaioBakoitza_DatuBurujabeak()
        {
            SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, "qa_proba_b_" + System.Guid.NewGuid().ToString("N"));
            Assume.That(JokoAukerak.QaBiltegiaAktibo, Is.True);
            JokoAukerak.Sentikortasuna = 1.7f;
            JokoAukerak.Distira = 0.5f;
            Assert.That(JokoAukerak.Sentikortasuna, Is.EqualTo(1.7f).Within(1e-4f));
            SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, "qa_proba_c_" + System.Guid.NewGuid().ToString("N"));
            Assert.That(JokoAukerak.Sentikortasuna, Is.EqualTo(1f).Within(1e-4f), "saio berriak ez du aurrekoaren daturik");
            Assert.That(JokoAukerak.Distira, Is.EqualTo(0f).Within(1e-4f));
        }
    }
}
