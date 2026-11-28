using System.Linq;
using Eclipse.Narratiba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A11.11: artxiboaren "ikusita" marka (saioan bakarrik) eta dokumentuen metadatuak (kodea, saila, gaia, maila).</summary>
    public class A11ArtxiboTests
    {
        [Test]
        public void Ikusita_DokumentuBerriakIkusiGabeak()
        {
            var e = new NarratibaEgoera();
            e.DokumentuaGehitu("dok_a");
            e.DokumentuaGehitu("dok_b");
            Assert.AreEqual(2, e.IkusiGabeak);
            Assert.IsFalse(e.Ikusita("dok_a"));
            Assert.IsTrue(e.IkusitaMarkatu("dok_a"));
            Assert.IsFalse(e.IkusitaMarkatu("dok_a"), "bigarren aldiz: aldaketarik ez");
            Assert.IsFalse(e.IkusitaMarkatu("dok_ez_dago"), "artxiboan ez dagoena ezin da ikusita markatu");
            Assert.AreEqual(1, e.IkusiGabeak);
        }

        [Test]
        public void Ikusita_GordeketaFormatuaEzDaAldatzen_KargatzeanGuztiakIkusita()
        {
            var e = new NarratibaEgoera();
            e.DokumentuaGehitu("dok_a");
            e.DokumentuaGehitu("dok_b");
            NarratibaGordeDatuak d = e.Esportatu();
            string json = JsonUtility.ToJson(d);
            StringAssert.DoesNotContain("kusit", json, "formatua (kontrol-batura) ez da aldatu behar");
            var berria = new NarratibaEgoera();
            berria.Inportatu(d);
            Assert.AreEqual(0, berria.IkusiGabeak);
            Assert.IsTrue(berria.Ikusita("dok_b"));
            berria.Garbitu();
            Assert.IsFalse(berria.Ikusita("dok_b"));
        }

        [Test]
        public void Dokumentuak_MetadatuOsoak()
        {
            DokumentuDatuak[] doks = Resources.LoadAll<DokumentuDatuak>("Narratiba");
            Assert.GreaterOrEqual(doks.Length, 13);
            foreach (DokumentuDatuak d in doks)
            {
                Assert.IsFalse(string.IsNullOrEmpty(d.Kodea), $"{d.Id}: kodea");
                Assert.IsFalse(string.IsNullOrEmpty(d.Saila), $"{d.Id}: saila");
                Assert.IsFalse(string.IsNullOrEmpty(d.Gaia), $"{d.Id}: gaia");
            }

            Assert.AreEqual(doks.Length, doks.Select(d => d.Kodea).Distinct().Count(), "kodeak bakarrak");
            Assert.AreEqual(DokumentuMaila.Sailkatua, doks.First(d => d.Id == "dok_protocol_zero").Maila);
        }
    }
}
