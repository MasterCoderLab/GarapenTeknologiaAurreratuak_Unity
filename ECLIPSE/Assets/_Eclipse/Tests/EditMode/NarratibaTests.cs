using System.Collections.Generic;
using System.IO;
using Eclipse.Narratiba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A11: narratiba (logika hutsa): elkarrizketen nabigazioa, baldintzak, ekintzak, erabakiak, egoeraren esportazioa eta gordeketa.</summary>
    public class NarratibaTests
    {
        private readonly List<Object> _sortuak = new List<Object>();
        private string _karpeta;

        [SetUp]
        public void Hasi()
        {
            _karpeta = Path.Combine(Path.GetTempPath(), "eclipse_narratiba_" + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Garbitu()
        {
            foreach (Object o in _sortuak)
            {
                Object.DestroyImmediate(o);
            }

            _sortuak.Clear();
            if (Directory.Exists(_karpeta))
            {
                Directory.Delete(_karpeta, true);
            }
        }

        /// <summary>Irakaslearen elkarrizketaren eskema: hiru erantzun (iruzkinak bai / batzuetan / inoiz ez).</summary>
        private ElkarrizketaDatuak Irakaslea()
        {
            var d = ScriptableObject.CreateInstance<ElkarrizketaDatuak>();
            _sortuak.Add(d);
            d.Id = "irakaslea";
            d.Hizlaria = "Dr. Proba";
            d.Hasiera = "a";
            d.Nodoak.Add(new ElkarrizketaNodoa { Id = "a", Testua = "Zuk ukitu duzu Java kodea?", Jarraitu = "b" });
            d.Nodoak.Add(new ElkarrizketaNodoa
            {
                Id = "b",
                Testua = "Zuk normalean iruzkinak idazten dituzu?",
                Erantzunak =
                {
                    new ElkarrizketaErantzuna { Testua = "Bai", Hurrengoa = "bai", Ekintza = new NarratibaEkintza { Banderak = new[] { "iruzkin_bai" } } },
                    new ElkarrizketaErantzuna { Testua = "Batzuetan", Hurrengoa = "batzuetan" },
                    new ElkarrizketaErantzuna { Testua = "Inoiz ez", Hurrengoa = "ez", Ekintza = new NarratibaEkintza { Gertaera = "irakaslea_etsai" } },
                    new ElkarrizketaErantzuna { Testua = "(Kodea eskatu)", Hurrengoa = "kodea", Baldintza = "dok_kodea" },
                },
            });
            d.Nodoak.Add(new ElkarrizketaNodoa
            {
                Id = "bai", Testua = "Ondo! Hartu kodea.",
                Ekintza = new NarratibaEkintza { Helburua = "kodea", Dokumentua = "dok_irakaslea" },
            });
            d.Nodoak.Add(new ElkarrizketaNodoa { Id = "batzuetan", Testua = "Batzuetan?", Jarraitu = "b" });
            d.Nodoak.Add(new ElkarrizketaNodoa { Id = "ez", Testua = "EZ?!", Alerta = true });
            d.Nodoak.Add(new ElkarrizketaNodoa { Id = "kodea", Testua = "Kodea: 4471." });
            return d;
        }

        [Test]
        public void Hasiera_EtaJarraitu()
        {
            var egoera = new NarratibaEgoera();
            var l = new ElkarrizketaLogika(Irakaslea(), egoera);
            Assert.That(l.Unekoa.Id, Is.EqualTo("a"));
            Assert.That(l.Hizlaria, Is.EqualTo("Dr. Proba"));
            Assert.That(l.Erantzunak.Count, Is.EqualTo(0));
            Assert.That(l.Aurrera(), Is.True);
            Assert.That(l.Unekoa.Id, Is.EqualTo("b"));
            Assert.That(l.Aurrera(), Is.False, "erantzunak daudenean ezin da jarraitu");
        }

        [Test]
        public void Baldintzak_ErantzunakIragazten()
        {
            var egoera = new NarratibaEgoera();
            var l = new ElkarrizketaLogika(Irakaslea(), egoera);
            l.Aurrera();
            Assert.That(l.Erantzunak.Count, Is.EqualTo(3), "kodea eskatzeko erantzuna ezkutuan (dokumentua irakurri gabe)");
            egoera.BanderaJarri("dok_kodea");
            Assert.That(l.Erantzunak.Count, Is.EqualTo(4));
        }

        [Test]
        public void ErantzunBakeroa_BanderaHelburuaEtaDokumentua()
        {
            var egoera = new NarratibaEgoera();
            var l = new ElkarrizketaLogika(Irakaslea(), egoera);
            l.Aurrera();
            Assert.That(l.Aukeratu(0), Is.True);
            Assert.That(egoera.Bandera("iruzkin_bai"), Is.True);
            Assert.That(l.Unekoa.Id, Is.EqualTo("bai"));
            Assert.That(egoera.Irakurrita("dok_irakaslea"), Is.True);
            List<NarratibaEkintza> e = l.Ekintzak();
            Assert.That(e.Count, Is.EqualTo(1));
            Assert.That(e[0].Helburua, Is.EqualTo("kodea"));
            Assert.That(l.Ekintzak().Count, Is.EqualTo(0), "behin bakarrik itzultzen dira");
            Assert.That(egoera.Erabakiak.Count, Is.EqualTo(1));
            Assert.That(egoera.Erabakiak[0], Does.Contain("irakaslea/b").And.Contain("Bai"));
            Assert.That(l.Aurrera(), Is.True);
            Assert.That(l.Amaituta, Is.True);
        }

        [Test]
        public void ErantzunEtsaia_Gertaera()
        {
            var egoera = new NarratibaEgoera();
            var l = new ElkarrizketaLogika(Irakaslea(), egoera);
            l.Aurrera();
            l.Aukeratu(2);
            List<NarratibaEkintza> e = l.Ekintzak();
            Assert.That(e.Count, Is.EqualTo(1));
            Assert.That(e[0].Gertaera, Is.EqualTo("irakaslea_etsai"));
            Assert.That(l.Unekoa.Alerta, Is.True);
        }

        [Test]
        public void Begizta_EkintzakBehinBakarrik()
        {
            var egoera = new NarratibaEgoera();
            ElkarrizketaDatuak d = Irakaslea();
            d.Nodoa("b").Ekintza = new NarratibaEkintza { Banderak = new[] { "galdetuta" } };
            var l = new ElkarrizketaLogika(d, egoera);
            l.Aurrera();
            int bertsioa = egoera.Bertsioa;
            l.Aukeratu(1);                       // "batzuetan" → b berriro
            l.Aurrera();
            Assert.That(l.Unekoa.Id, Is.EqualTo("b"));
            Assert.That(egoera.Banderak.Count, Is.EqualTo(1));
            Assert.That(egoera.Erabakiak.Count, Is.EqualTo(1));
            Assert.That(egoera.Bertsioa, Is.EqualTo(bertsioa + 1), "erabakia bakarrik; bandera ez da berriro jartzen");
        }

        [Test]
        public void AukeraOkerra_EzDaAldatzen()
        {
            var egoera = new NarratibaEgoera();
            var l = new ElkarrizketaLogika(Irakaslea(), egoera);
            l.Aurrera();
            Assert.That(l.Aukeratu(7), Is.False);
            Assert.That(l.Aukeratu(-1), Is.False);
            Assert.That(l.Unekoa.Id, Is.EqualTo("b"));
        }

        [Test]
        public void HasieraOkerra_Amaituta()
        {
            ElkarrizketaDatuak d = Irakaslea();
            d.Hasiera = "ez_dago";
            var l = new ElkarrizketaLogika(d, new NarratibaEgoera());
            Assert.That(l.Amaituta, Is.True);
            Assert.That(l.Aurrera(), Is.False);
        }

        [Test]
        public void Egoera_DokumentuakOrdenanEtaBehin()
        {
            var e = new NarratibaEgoera();
            Assert.That(e.DokumentuaGehitu("b"), Is.True);
            Assert.That(e.DokumentuaGehitu("a"), Is.True);
            Assert.That(e.DokumentuaGehitu("b"), Is.False);
            Assert.That(e.Dokumentuak, Is.EqualTo(new[] { "b", "a" }));
            Assert.That(e.BanderaJarri(" "), Is.False);
        }

        [Test]
        public void Egoera_EsportatuInportatu()
        {
            var e = new NarratibaEgoera();
            e.BanderaJarri("x");
            e.DokumentuaGehitu("dok1");
            e.ErabakiaGorde("el", "n", "bai");
            var bestea = new NarratibaEgoera();
            bestea.Inportatu(e.Esportatu());
            Assert.That(bestea.Bandera("x"), Is.True);
            Assert.That(bestea.Dokumentuak, Is.EqualTo(new[] { "dok1" }));
            Assert.That(bestea.Erabakiak, Is.EqualTo(new[] { "el/n: bai" }));
            bestea.Inportatu(null);
            Assert.That(bestea.Banderak.Count, Is.EqualTo(0));
        }

        [Test]
        public void Gordeketa_JoanEtorriaEtaBaturaOkerra()
        {
            var e = new NarratibaEgoera();
            e.BanderaJarri("irakaslea_lagun");
            e.DokumentuaGehitu("dok_2ag3");
            Assert.That(NarratibaGordeketa.Gorde(e, _karpeta), Is.True);
            NarratibaGordeDatuak d = NarratibaGordeketa.Kargatu(_karpeta);
            Assert.That(d, Is.Not.Null);
            Assert.That(d.Banderak, Is.EqualTo(new[] { "irakaslea_lagun" }));
            string bidea = NarratibaGordeketa.Bidea(_karpeta);
            File.WriteAllText(bidea, File.ReadAllText(bidea).Replace("dok_2ag3", "dok_faltsua"));
            Assert.That(NarratibaGordeketa.Kargatu(_karpeta), Is.Null, "batura okerra: ez da kargatzen");
            NarratibaGordeketa.Ezabatu(_karpeta);
            Assert.That(File.Exists(bidea), Is.False);
            Assert.That(NarratibaGordeketa.Kargatu(_karpeta), Is.Null);
        }
    }
}
