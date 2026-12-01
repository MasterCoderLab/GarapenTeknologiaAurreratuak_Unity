using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Narratiba;
using Eclipse.Npc;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>
    /// A14.5: Java azterketa (M1), LANA eta datu-basearen gorabehera (M2): elkarrizketak jokoaren logika berarekin (ElkarrizketaLogika) jokatuta,
    /// SQL koloreztatzea eta misioen datuak (helburuak, NPC-a, terminalak, gertaerak).
    /// </summary>
    public sealed class A145Tests
    {
        private static ElkarrizketaDatuak Elk(string id)
        {
            ElkarrizketaDatuak d = Resources.Load<ElkarrizketaDatuak>("Narratiba/EL_" + id);
            Assert.IsNotNull(d, id);
            return d;
        }

        /// <summary>Elkarrizketa jokatu: erantzunak dituen nodo bakoitzean <paramref name="hautatu"/>-k ikusgai dauden erantzunen indizea ematen du.</summary>
        private static List<string> Jokatu(ElkarrizketaDatuak d, NarratibaEgoera egoera, Func<ElkarrizketaNodoa, IReadOnlyList<ElkarrizketaErantzuna>, int> hautatu,
            out List<NarratibaEkintza> munduko)
        {
            var l = new ElkarrizketaLogika(d, egoera);
            var bidea = new List<string>();
            munduko = new List<NarratibaEkintza>();
            for (int i = 0; i < 400 && !l.Amaituta; i++)
            {
                string id = l.Unekoa.Id;
                bidea.Add(id);
                IReadOnlyList<ElkarrizketaErantzuna> e = l.Erantzunak;
                if (e.Count == 0)
                {
                    // Mezua aurretik (Aurrera-k amaierara eraman dezake: Unekoa null).
                    Assert.IsTrue(l.Aurrera(), id);
                }
                else
                {
                    int k = hautatu(l.Unekoa, e);
                    Assert.That(k, Is.InRange(0, e.Count - 1), $"{d.Id}/{id}: erantzun ikusgai bat behar da");
                    Assert.IsTrue(l.Aukeratu(k), id);
                }

                munduko.AddRange(l.Ekintzak());
            }

            Assert.IsTrue(l.Amaituta, $"{d.Id}: amaitu behar da");
            return bidea;
        }

        private static int Zuzena(IReadOnlyList<ElkarrizketaErantzuna> e) => e.Select((x, i) => (x, i)).Single(p => p.x.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)).i;

        private static int Okerra(IReadOnlyList<ElkarrizketaErantzuna> e) => e.Select((x, i) => (x, i)).First(p => p.x.Hurrengoa.Contains("oker")).i;

        // ---------- Java azterketa ----------

        [Test]
        public void JavaAzterketa_GalderaBakoitzak_ZuzenBakarra_OkerrakBerrizSaiatu()
        {
            ElkarrizketaDatuak d = Elk("java_azterketa");
            foreach (string id in new[] { "a1", "a2", "a3_galdera", "a4" })
            {
                ElkarrizketaNodoa n = d.Nodoa(id);
                Assert.IsFalse(string.IsNullOrEmpty(n.Kodea), id);
                Assert.AreEqual(3, n.Erantzunak.Count, id);
                Assert.AreEqual(1, n.Erantzunak.Count(e => e.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)), $"{id}: zuzen bakarra");
                foreach (ElkarrizketaErantzuna e in n.Erantzunak.Where(e => !e.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)))
                {
                    Assert.AreEqual(id, d.Nodoa(e.Hurrengoa).Jarraitu, $"{id}: okerra ({e.Hurrengoa}) galdera berera itzultzen da");
                }
            }

            StringAssert.Contains("PreparedStatement", d.Nodoa("a4_zuzen").Kodea);
            StringAssert.Contains("Statement st", d.Nodoa("a4_zuzen").Kodea);
            StringAssert.Contains("' OR '1'='1'", d.Nodoa("a3").Kodea);
        }

        [Test]
        public void JavaAzterketa_OkerrakEtaGero_Gainditu_BanderaEtaDokumentua()
        {
            var egoera = new NarratibaEgoera();
            var okerrak = new HashSet<string>();
            // Galdera bakoitzean lehenik oker bat (behin), gero zuzena: bide osoa begiztekin.
            List<string> bidea = Jokatu(Elk("java_azterketa"), egoera, (n, e) => okerrak.Add(n.Id) ? Okerra(e) : Zuzena(e), out _);
            Assert.That(bidea.Count(b => b == "a1"), Is.EqualTo(2));
            Assert.IsTrue(egoera.Bandera("java_azterketa_eginda"));
            Assert.IsTrue(bidea.Contains("aurkikuntza_1") && bidea.Contains("aurkikuntza_3"));
            StringAssert.Contains("' OR '1'='1'", Elk("java_azterketa").Nodoa("aurkikuntza_1").Kodea);
        }

        // ---------- LANA ----------

        private static (NarratibaEgoera Egoera, List<string> Bidea, List<NarratibaEkintza> Munduko) LanaJokatu(int okerrak)
        {
            var egoera = new NarratibaEgoera();
            int egindakoak = 0;
            List<string> bidea = Jokatu(Elk("lana_m2"), egoera, (n, e) =>
            {
                if (n.Id.Length == 2 && n.Id[0] == 'g')
                {
                    // Galdera bat (g1–g4): lehen <okerrak> galderak oker, gainerakoak zuzen.
                    return egindakoak++ < okerrak ? Okerra(e) : Zuzena(e);
                }

                Assert.AreEqual(1, e.Count, $"{n.Id}: jarraipen bakarra ikusgai");
                return 0;
            }, out List<NarratibaEkintza> munduko);
            return (egoera, bidea, munduko);
        }

        /// <summary>Misioak erabiltzen duen terminalaren aurrefabrikatua (M1: Java; M2: DB).</summary>
        private static AzterketaTerminala Terminala(string misioa, string izena)
        {
            NarratibaMisioa m = NarratibaMisioa.Kargatu(misioa);
            Assert.IsNotNull(m, misioa);
            GameObject a = m.Piezak.FirstOrDefault(p => p.Izena == izena)?.Aurrefab;
            Assert.IsNotNull(a, izena);
            AzterketaTerminala t = a.GetComponent<AzterketaTerminala>();
            Assert.IsNotNull(t, izena);
            return t;
        }

        private static bool DbPrest(NarratibaEgoera e) => Terminala("Mision02_Energia", "DB_Gorabehera_Terminala").Baldintzak.Any(b => e.Bandera(b));

        [Test]
        public void Lana_DenakZuzen_Aliatua()
        {
            (NarratibaEgoera e, List<string> b, List<NarratibaEkintza> m) = LanaJokatu(0);
            Assert.IsTrue(e.Bandera("lana_lagun"));
            Assert.IsTrue(DbPrest(e), "lagun: gorabeheraren terminala erabilgarri");
            Assert.IsFalse(e.Bandera("lana_etsai"));
            Assert.IsTrue(b.Contains("lagun_1"));
            Assert.IsFalse(m.Any(x => x.Gertaera == "lana_etsai"));
            CollectionAssert.IsSubsetOf(new[] { "g1_zuzen", "g2_zuzen", "g3_zuzen", "g4_zuzen" }, b);
        }

        [Test]
        public void Lana_BiAkatsArte_AliatuaHaserrearekin()
        {
            (NarratibaEgoera e1, List<string> b1, _) = LanaJokatu(1);
            Assert.IsTrue(e1.Bandera("lana_lagun") && b1.Contains("lagun_2") && !b1.Any(x => x.StartsWith("haserre", StringComparison.Ordinal)));
            (NarratibaEgoera e2, List<string> b2, _) = LanaJokatu(2);
            Assert.IsTrue(e2.Bandera("lana_lagun") && b2.Contains("lagun_2"));
            Assert.IsTrue(b2.Contains("haserre_g3"), "2. akatsa: haserre-oihua");
            Assert.IsFalse(e2.Bandera("lana_etsai"));
        }

        [Test]
        public void Lana_HiruAkats_Eraldaketa_TerminalaGaraituArteBlokeatuta()
        {
            (NarratibaEgoera e, List<string> b, List<NarratibaEkintza> m) = LanaJokatu(3);
            Assert.IsTrue(e.Bandera("lana_etsai"), "eraldaketa");
            Assert.IsFalse(e.Bandera("lana_lagun"));
            Assert.IsTrue(m.Any(x => x.Gertaera == "lana_etsai"));
            Assert.IsFalse(b.Contains("g4"), "3. akatsean eraldatzen da, laugarren galdera baino lehen");
            Assert.IsFalse(DbPrest(e), "eraldatuta dagoen bitartean, gorabeheraren terminala blokeatuta (borrokaren erdian ez)");
            e.BanderaJarri("lana_garaituta");
            Assert.IsTrue(DbPrest(e), "garaitu ondoren erabilgarri: bide etsaiak ere misioa osatzen du");
        }

        [Test]
        public void Lana_ErreakzioOkerBakoitzak_JarraipenBakarra_AkatsEgoeraBakoitzean()
        {
            ElkarrizketaDatuak d = Elk("lana_m2");
            List<ElkarrizketaNodoa> okerrak = d.Nodoak.Where(n => n.Id.Contains("_oker_")).ToList();
            Assert.AreEqual(8, okerrak.Count);
            foreach (string[] banderak in new[] { new string[0], new[] { "lana_oker_1" }, new[] { "lana_oker_1", "lana_oker_2" } })
            {
                var egoera = new NarratibaEgoera();
                foreach (string b in banderak)
                {
                    egoera.BanderaJarri(b);
                }

                foreach (ElkarrizketaNodoa n in okerrak)
                {
                    Assert.AreEqual(1, n.Erantzunak.Count(e => egoera.Betetzen(e.Baldintza, e.BaldintzaEz)), $"{n.Id} ({string.Join(",", banderak)})");
                }
            }

            foreach (string id in new[] { "g1", "g2", "g3", "g4" })
            {
                Assert.AreEqual(1, d.Nodoa(id).Erantzunak.Count(e => e.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)), $"{id}: zuzen bakarra");
                Assert.AreEqual(3, d.Nodoa(id).Erantzunak.Count, id);
            }
        }

        // ---------- Datu-basearen gorabehera ----------

        [Test]
        public void DbAzterketa_UrratsBakoitzak_ZuzenBakarra_EtaAmaieranXml()
        {
            ElkarrizketaDatuak d = Elk("db_azterketa");
            foreach (string id in new[] { "p1", "p2", "p3" })
            {
                ElkarrizketaNodoa n = d.Nodoa(id);
                Assert.AreEqual(3, n.Erantzunak.Count, id);
                Assert.AreEqual(1, n.Erantzunak.Count(e => e.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)), id);
                foreach (ElkarrizketaErantzuna e in n.Erantzunak.Where(e => !e.Hurrengoa.EndsWith("zuzen", StringComparison.Ordinal)))
                {
                    Assert.AreEqual(id, d.Nodoa(e.Hurrengoa).Jarraitu, $"{id}: okerra berriz");
                }
            }

            var egoera = new NarratibaEgoera();
            var okerrak = new HashSet<string>();
            List<string> bidea = Jokatu(d, egoera, (n, e) => okerrak.Add(n.Id) ? Okerra(e) : Zuzena(e), out _);
            Assert.IsTrue(egoera.Bandera("db_azterketa_eginda"));
            Assert.IsTrue(bidea.Contains("aurkikuntza"));
            StringAssert.Contains("protokoloa_zero.xml", d.Nodoa("aurkikuntza").Kodea);
            StringAssert.Contains("START TRANSACTION", d.Nodoa("p3").Kodea);
            StringAssert.Contains("INNER JOIN", d.Nodoa("p2").Kodea);
        }

        // ---------- Koloreztatzea ----------

        [Test]
        public void Sql_GakoHitzak_Testuak_Iruzkinak_EtaTaulak()
        {
            const string sql = "SELECT * FROM esperimentuak WHERE aldatzailea = 'eclipse_app'; -- iruzkina";
            Assert.IsTrue(KodeNabarmentzailea.SqlDa(sql));
            string a = KodeNabarmentzailea.Sql(sql);
            StringAssert.Contains($"<color={KodeNabarmentzailea.GakoHitza}>SELECT</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Katea}>'eclipse_app'</color>", a);
            StringAssert.Contains($"<color={KodeNabarmentzailea.Iruzkina}>-- iruzkina</color>", a);
            Assert.AreEqual(sql, KodeNabarmentzailea.Garbitu(a));
            const string taula = "id | izena\n---+------\n4  | 004";
            Assert.IsTrue(KodeNabarmentzailea.TaulaDa(taula));
            Assert.AreEqual("EMAITZA", KodeNabarmentzailea.Hizkuntza(taula));
            Assert.AreEqual("SQL", KodeNabarmentzailea.Hizkuntza(sql));
            Assert.AreEqual("JAVA", KodeNabarmentzailea.Hizkuntza("public int x;"));
            Assert.AreEqual("XML", KodeNabarmentzailea.Hizkuntza("<a/>"));
            Assert.AreEqual(taula, KodeNabarmentzailea.Garbitu(KodeNabarmentzailea.Taula(taula)));
            StringAssert.Contains($"<color={KodeNabarmentzailea.GakoHitza}>START</color>", KodeNabarmentzailea.Lerroa("START TRANSACTION; UPDATE x SET y = 1; COMMIT;"));
        }

        // ---------- Misioen datuak ----------

        [Test]
        public void Misioak_HelburuBerriak_LanaEtaTerminalak()
        {
            NarratibaMisioa m1 = NarratibaMisioa.Kargatu("Mision01_Laborategia");
            NarratibaMisioa m2 = NarratibaMisioa.Kargatu("Mision02_Energia");
            Assert.IsNotNull(m1);
            Assert.IsNotNull(m2);
            CollectionAssert.Contains(m1.Faseak[0].Helburuak, "azterketa");
            CollectionAssert.Contains(m2.Faseak[0].Helburuak, "lana");
            CollectionAssert.Contains(m2.Faseak[0].Helburuak, "datubasea");
            Assert.IsTrue(m1.Gertaerak.Any(g => g.Abiarazlea == "bandera:java_azterketa_eginda" && g.Helburua == "azterketa"));
            Assert.IsTrue(m2.Gertaerak.Any(g => g.Abiarazlea == "bandera:lana_lagun" && g.Helburua == "lana"));
            Assert.IsTrue(m2.Gertaerak.Any(g => g.Abiarazlea == "bandera:lana_garaituta" && g.Helburua == "lana"), "bide etsaiak ere misioa osatzen du");
            Assert.IsTrue(m2.Gertaerak.Any(g => g.Abiarazlea == "bandera:db_azterketa_eginda" && g.Helburua == "datubasea"));
            Assert.IsTrue(m2.Npcak.Any(n => n.Izena == "LANA" && n.Aurrefab != null && n.GaraipenHelburua == "lana" && n.EzkutatuBandera == "lana_etsai"));
            // Bi azterketak irakaslearen topaketaren ondoren: lagun edo garaituta (eraldatuta dagoen bitartean, ez).
            CollectionAssert.AreEquivalent(new[] { "kodea_ezagutzen", "irakaslea_garaituta" }, Terminala("Mision01_Laborategia", "Java_Azterketa_Terminala").Baldintzak);
            CollectionAssert.AreEquivalent(new[] { "lana_lagun", "lana_garaituta" }, Terminala("Mision02_Energia", "DB_Gorabehera_Terminala").Baldintzak);
            Assert.AreEqual("Lana", NpcItxura.IzenarenArabera("LANA"));
            Assert.IsNotNull(Resources.Load<GameObject>(NpcItxura.Karpeta + "Lana"));
            Assert.IsNotNull(Resources.Load<GameObject>(NpcItxura.Karpeta + "Lana_Infektatua"));
        }
    }
}
