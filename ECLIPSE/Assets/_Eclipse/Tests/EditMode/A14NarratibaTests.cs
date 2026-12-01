using System.Collections.Generic;
using System.Linq;
using Eclipse.Narratiba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A14.1 eta A14.2: kodearen koloreztatzea eta ariketen egitura (erantzun zuzen bakarra, erreakzio bereiziak, eraldaketa hutsegitean).</summary>
    public sealed class A14NarratibaTests
    {
        [Test]
        public void Java_GakoHitzak_Motak_Iruzkinak_Koloreztatuta()
        {
            string a = KodeNabarmentzailea.Java("public int x = 5; // ondo");
            StringAssert.Contains($"<color={KodeNabarmentzailea.GakoHitza}>public</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.GakoHitza}>int</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Zenbakia}>5</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Iruzkina}>// ondo</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Mota}>String</color>", KodeNabarmentzailea.Java("String s = \"kaixo\";"));
            StringAssert.Contains($"<color={KodeNabarmentzailea.Katea}>\"kaixo\"</color>", KodeNabarmentzailea.Java("String s = \"kaixo\";"));
        }

        [Test]
        public void AngeluKakoak_Babestuta_EtaJatorrizkoaBerreskuratzenDa()
        {
            const string kodea = "ArrayList<String> l = new ArrayList<>();\nif (a > b) { }";
            string a = KodeNabarmentzailea.Java(kodea);
            StringAssert.Contains("<noparse><</noparse>", a);
            StringAssert.DoesNotContain("<String>", a, "TMP-k ez du etiketa gisa irakurri behar");
            Assert.AreEqual(kodea, KodeNabarmentzailea.Garbitu(a));
            const string xml = "<ikasleak>\n    <ikaslea>\n        <izena>HypJo</izena>\n    </ikaslea>\n</ikasleak>";
            string x = KodeNabarmentzailea.Xml(xml);
            StringAssert.Contains(KodeNabarmentzailea.Etiketa, x);
            Assert.AreEqual(xml, KodeNabarmentzailea.Garbitu(x));
            Assert.IsTrue(KodeNabarmentzailea.XmlDa("  <a/>"));
            Assert.IsFalse(KodeNabarmentzailea.XmlDa("int a;"));
        }

        [Test]
        public void Blokeak_HizkuntzaBakoitzarekin()
        {
            string k = "<a>1</a>" + KodeNabarmentzailea.Bereizlea + "int b = 2;";
            string a = KodeNabarmentzailea.Koloreztatu(k);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Etiketa}>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.GakoHitza}>int</color>", a);
            Assert.AreEqual(3, KodeNabarmentzailea.Lerroak(k), "bereizlea lerro huts bat da");
        }

        [Test]
        public void Irakaslea_BiAriketa_ZuzenBakarra_HutsegiteakEraldaketara()
        {
            ElkarrizketaDatuak d = Resources.Load<ElkarrizketaDatuak>("Narratiba/EL_irakaslea_1");
            Assert.IsNotNull(d);
            AriketaEgiaztatu(d, "ariketa_1", "irakaslea", "irakaslea_etsai");
            AriketaEgiaztatu(d, "ariketa_2", "irakaslea", "irakaslea_etsai");
            // «Bai» erantzuna ariketetara doa (ez zuzenean saria).
            ElkarrizketaErantzuna bai = d.Nodoa("galdera").Erantzunak.First(e => e.Testua.StartsWith("Bai"));
            Assert.AreEqual("bai_1", bai.Hurrengoa);
            Assert.AreEqual("ariketa_1", d.Nodoa("bai_1").Jarraitu);
        }

        [Test]
        public void Xani_Topaketa_AmaieraGuztiekProbaIrekitzenDute()
        {
            ElkarrizketaDatuak d = Resources.Load<ElkarrizketaDatuak>("Narratiba/EL_xani_m3");
            Assert.IsNotNull(d);
            foreach (ElkarrizketaNodoa n in d.Nodoak.Where(n => string.IsNullOrEmpty(n.Jarraitu) && n.Erantzunak.Count == 0))
            {
                CollectionAssert.Contains(n.Ekintza?.Banderak ?? new string[0], "xani_proba", $"{n.Id}: amaierak terminala ireki behar du");
            }
        }

        [Test]
        public void Xani_Proba_ZuzenBakarra_HutsegiteakHasierara_ZuzenakEraldaketara()
        {
            ElkarrizketaDatuak d = Resources.Load<ElkarrizketaDatuak>("Narratiba/EL_xani_terminala");
            Assert.IsNotNull(d);
            foreach (string id in new[] { "hasiera", "galdera_2" })
            {
                ElkarrizketaNodoa n = d.Nodoa(id);
                Assert.IsFalse(string.IsNullOrEmpty(n.Kodea), $"{id}: kodea");
                StringAssert.Contains("<ikasleak>", n.Kodea, $"{id}: XML-a ikusgai");
                Assert.AreEqual(3, n.Erantzunak.Count);
                Assert.AreEqual(3, n.Erantzunak.Select(e => e.Hurrengoa).Distinct().Count(), $"{id}: erreakzio bereiziak");
                int okerrak = n.Erantzunak.Count(e => d.Nodoa(e.Hurrengoa).Jarraitu == "hasiera");
                Assert.AreEqual(2, okerrak, $"{id}: bi oker, hasierara");
            }

            // Zuzena: hasiera → zuzen_1 → galdera_2 → zuzen_2 → … → "xani_etsai" (bandera eta gertaera); okerrek ez dute inoiz eraldatzen.
            ElkarrizketaErantzuna z1 = d.Nodoa("hasiera").Erantzunak.Single(e => d.Nodoa(e.Hurrengoa).Jarraitu != "hasiera");
            Assert.AreEqual("galdera_2", d.Nodoa(z1.Hurrengoa).Jarraitu);
            ElkarrizketaErantzuna z2 = d.Nodoa("galdera_2").Erantzunak.Single(e => d.Nodoa(e.Hurrengoa).Jarraitu != "hasiera");
            Assert.AreEqual(Emaitza.Gertaera, Iristen(d, z2.Hurrengoa, "-", "xani_etsai", "galdera_2"));
            StringAssert.Contains("getElementsByTagName", z1.Testua);
            StringAssert.Contains("HypJo", z2.Testua);
            ElkarrizketaNodoa amaiera = d.Nodoak.Single(n => n.Ekintza?.Gertaera == "xani_etsai");
            CollectionAssert.Contains(amaiera.Ekintza.Banderak, "xani_etsai");
        }

        /// <summary>
        /// Ariketa batek kodea eta 3 erantzun ditu; zehazki batek darama <paramref name="helburua"/>-ra <paramref name="gertaera"/> gabe, beste biek
        /// gertaerara; erantzun bakoitzak bere erreakzio-nodoa du (hiru helmuga desberdin).
        /// </summary>
        public static void AriketaEgiaztatu(ElkarrizketaDatuak d, string id, string helburua, string gertaera)
        {
            ElkarrizketaNodoa n = d.Nodoa(id);
            Assert.IsNotNull(n, id);
            Assert.IsFalse(string.IsNullOrEmpty(n.Kodea), $"{id}: kodea falta");
            Assert.AreEqual(3, n.Erantzunak.Count, $"{id}: 3 erantzun");
            Assert.AreEqual(3, n.Erantzunak.Select(e => e.Hurrengoa).Distinct().Count(), $"{id}: erreakzio bereiziak");
            int zuzenak = n.Erantzunak.Count(e => Iristen(d, e.Hurrengoa, helburua, gertaera, n.Id) == Emaitza.Saria);
            int okerrak = n.Erantzunak.Count(e => Iristen(d, e.Hurrengoa, helburua, gertaera, n.Id) == Emaitza.Gertaera);
            Assert.AreEqual(1, zuzenak, $"{id}: erantzun zuzen bakarra");
            Assert.AreEqual(2, okerrak, $"{id}: beste biak eraldaketara");
        }

        public enum Emaitza
        {
            Ezer,
            Saria,
            Gertaera,
        }

        /// <summary>Nodo batetik aurrera (Jarraitu eta erantzunak), lehenengo zer iristen den: helburua (saria) ala gertaera. Ariketa bera ez da berriro zeharkatzen.</summary>
        public static Emaitza Iristen(ElkarrizketaDatuak d, string hasiera, string helburua, string gertaera, string ariketa)
        {
            var ikusiak = new HashSet<string> { ariketa };
            var ilara = new Queue<string>();
            ilara.Enqueue(hasiera);
            bool saria = false;
            bool gert = false;
            while (ilara.Count > 0)
            {
                ElkarrizketaNodoa n = d.Nodoa(ilara.Dequeue());
                if (n == null || !ikusiak.Add(n.Id))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(n.Kodea) && n.Erantzunak.Count > 0)
                {
                    // Hurrengo ariketara iristea: froga jarraitzen da (oraingoz zuzen).
                    saria = true;
                    continue;
                }

                saria |= n.Ekintza?.Helburua == helburua || n.Erantzunak.Any(e => e.Ekintza?.Helburua == helburua);
                gert |= n.Ekintza?.Gertaera == gertaera || n.Erantzunak.Any(e => e.Ekintza?.Gertaera == gertaera);
                ilara.Enqueue(n.Jarraitu);
                foreach (ElkarrizketaErantzuna e in n.Erantzunak)
                {
                    ilara.Enqueue(e.Hurrengoa);
                }
            }

            return saria && !gert ? Emaitza.Saria : gert && !saria ? Emaitza.Gertaera : Emaitza.Ezer;
        }
    }
}
