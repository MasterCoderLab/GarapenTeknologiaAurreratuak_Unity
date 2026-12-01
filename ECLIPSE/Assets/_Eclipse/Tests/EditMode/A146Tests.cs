using System.Collections.Generic;
using System.Linq;
using Eclipse.Misioak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>
    /// A14.6: fusilaren lekua sarrerako esklusatik irtetean (FusilKokapena) eta etsai gehigarriak (MisioEtsaiGehigarriak, EG_*): kopuruak,
    /// familia nahasiak, babestutako guneak, erreaktorerantz handitzen den intentsitatea eta baliabide-gordelekuak.
    /// </summary>
    public sealed class A146Tests
    {
        private static readonly string[] Misioak = { "Mision01_Laborategia", "Mision02_Energia", "Mision03_Erreaktorea" };

        // ---------- Fusila ----------

        [Test]
        public void FusilKokapena_HautagaiakAteazHarago_EtaGanberatikKanpo()
        {
            foreach (string eszena in new[] { "Mision02_Energia", "Mision03_Erreaktorea" })
            {
                EsklusaKokapena s = MisioTrantsizioak.Sarrera(eszena);
                Assert.IsNotNull(s, eszena);
                Assert.IsTrue(FusilKokapena.GanberanDago(s.Jatorria, s.Jatorria, s.Yaw), "ganberaren erdia barruan");
                List<Vector3> h = FusilKokapena.Hautagaiak(s.Jatorria, s.Yaw);
                Assert.AreEqual(20, h.Count);
                Vector3 aurrera = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
                foreach (Vector3 p in h)
                {
                    Assert.IsFalse(FusilKokapena.GanberanDago(p, s.Jatorria, s.Yaw), $"{eszena}: {p} ganberatik kanpo");
                    Assert.Greater(Vector3.Dot(p - s.Jatorria, aurrera), FusilKokapena.AtePlanoa + 2f, "aurreko atearen kanpoaldean, bidaiaren norabidean");
                }

                // Lehenengoa zuzen aurrean (atetik irtetean ikusten da) eta sakonera gorantz.
                Assert.That(Vector3.Distance(h[0], s.Jatorria + aurrera * (FusilKokapena.AtePlanoa + 2.4f)), Is.LessThan(0.01f));
                Assert.That(Vector3.Distance(FusilKokapena.AtearenKanpoaldea(s.Jatorria, s.Yaw), s.Jatorria + aurrera * (FusilKokapena.AtePlanoa + 0.6f) + Vector3.up * 1.2f),
                    Is.LessThan(0.01f));
            }
        }

        // ---------- Etsai gehigarriak ----------

        private static MisioEtsaiGehigarriak Eg(string eszena)
        {
            MisioEtsaiGehigarriak g = MisioEtsaiGehigarriak.Kargatu(eszena);
            Assert.IsNotNull(g, $"EG_{eszena} (MisioEtsaiakTresna aplikatu)");
            Assert.AreEqual(eszena, g.Eszena);
            return g;
        }

        [Test]
        public void EtsaiGehigarriak_KopuruakMisioka_EtaMarkatzaileakAldatuGabe()
        {
            // Aurretik (markatzaileak): M1 2, M2 5, M3 6. Orain: +2, +11, +10.
            Assert.AreEqual(2, Eg("Mision01_Laborategia").Etsaiak.Count);
            Assert.AreEqual(11, Eg("Mision02_Energia").Etsaiak.Count);
            Assert.AreEqual(10, Eg("Mision03_Erreaktorea").Etsaiak.Count);
            Assert.AreEqual(2, MisioEdukia.Kargatu("Mision01_Laborategia").EtsaiKopurua, "A12-ko banaketa ez da aldatzen");
            Assert.AreEqual(-1, MisioEdukia.Kargatu("Mision02_Energia").EtsaiKopurua);
            Assert.AreEqual(-1, MisioEdukia.Kargatu("Mision03_Erreaktorea").EtsaiKopurua);
            foreach (string e in Misioak)
            {
                foreach (MisioEtsaiGehigarriak.Kokapena k in Eg(e).Etsaiak)
                {
                    Assert.IsNotNull(Resources.Load<GameObject>(k.Aurrefab), $"{e}/{k.Taldea}: {k.Aurrefab}");
                    Assert.That(k.Intentsitatea, Is.InRange(1, 4), $"{e}/{k.Taldea}");
                    Assert.IsFalse(k.Taldea.Contains("Bortitza"), "taldearen izenak ez du harrapakinen izen-detekzioa nahasten");
                }
            }
        }

        [Test]
        public void EtsaiGehigarriak_M2M3_FamiliaNahasiak()
        {
            foreach (string e in new[] { "Mision02_Energia", "Mision03_Erreaktorea" })
            {
                string[] a = Eg(e).Etsaiak.Select(k => k.Aurrefab).ToArray();
                Assert.IsTrue(a.Any(x => x.Contains("PF_Etsaia_Infektatua") || x.Contains("PF_Etsaia_Azkarra")), $"{e}: infektatuak");
                Assert.IsTrue(a.Any(x => x.Contains("PF_Munstroa_Creep")), $"{e}: Creep-ak");
                Assert.IsTrue(a.Any(x => x.Contains("SoldaduUstela")), $"{e}: soldadu ustelak");
            }
        }

        [Test]
        public void EtsaiGehigarriak_BabestutakoGuneetatikUrrun()
        {
            var babestuak = new (string Eszena, string Izena, float X, float Z, float R)[]
            {
                ("Mision01_Laborategia", "Iruzkieta / ikasgela", 70.0f, 4.2f, 25f), ("Mision01_Laborategia", "Java azterketa", 66.6f, 10.6f, 20f),
                ("Mision01_Laborategia", "Zabala", 56.5f, 102.7f, 20f), ("Mision01_Laborategia", "Olano", 62.5f, 2.5f, 20f),
                ("Mision02_Energia", "LANA", 65.5f, 68.5f, 15f), ("Mision02_Energia", "DB azterketa", 64.9f, 70.6f, 15f),
                ("Mision02_Energia", "Arana", 52.5f, 63.5f, 20f), ("Mision02_Energia", "Etxeberria", 58.1f, 65.6f, 20f),
                ("Mision03_Erreaktorea", "XANI", 27.0f, 60.0f, 18f), ("Mision03_Erreaktorea", "Protokoloa", 30.0f, 65.4f, 18f),
                ("Mision03_Erreaktorea", "Azken borroka", 106.9f, 58.1f, 14f),
            };
            foreach ((string e, string izena, float x, float z, float r) in babestuak)
            {
                foreach (MisioEtsaiGehigarriak.Kokapena k in Eg(e).Etsaiak)
                {
                    float d = new Vector2(k.Lekua.x - x, k.Lekua.z - z).magnitude;
                    Assert.GreaterOrEqual(d, r, $"{e}/{k.Taldea}: {izena}-tik {d:0.0} m");
                }
            }
        }

        [Test]
        public void EtsaiGehigarriak_IntentsitateaErreaktorerantz()
        {
            // M3: erreaktorearen erdigunerantz; M2: irteerako esklusarantz (erreaktorearen sektorera).
            foreach ((string e, Vector2 helburua) in new[] { ("Mision03_Erreaktorea", new Vector2(78.7f, 37.5f)), ("Mision02_Energia", new Vector2(86.06f, 84.4f)) })
            {
                IReadOnlyList<MisioEtsaiGehigarriak.Kokapena> l = Eg(e).Etsaiak;
                float D(MisioEtsaiGehigarriak.Kokapena k) => Vector2.Distance(new Vector2(k.Lekua.x, k.Lekua.z), helburua);
                float i1 = l.Where(k => k.Intentsitatea == 1).Average(D);
                float i4 = l.Where(k => k.Intentsitatea == 4).Average(D);
                Assert.Less(i4, i1, $"{e}: I4 helburutik hurbilago ({i4:0.0} m) I1 baino ({i1:0.0} m)");
                Assert.IsTrue(l.Where(k => k.Intentsitatea == 1).All(k => k.Aurrefab.Contains("PF_Etsaia_")), $"{e}: hasiera lasaia (infektatuak bakarrik)");
            }
        }

        [Test]
        public void Baliabideak_GordelekuakBorrokaGogorrenAurretik()
        {
            Assert.AreEqual(0, Eg("Mision01_Laborategia").Baliabideak.Count);
            Assert.AreEqual(4, Eg("Mision02_Energia").Baliabideak.Count);
            Assert.AreEqual(5, Eg("Mision03_Erreaktorea").Baliabideak.Count);
            foreach (string e in Misioak)
            {
                foreach (MisioEtsaiGehigarriak.Baliabidea b in Eg(e).Baliabideak)
                {
                    if (b.Mota != MisioEtsaiGehigarriak.BaliabideMota.Kita)
                    {
                        Assert.Greater(b.Kopurua, 0, $"{e}: {b.Mota} {b.Lekua}");
                    }
                }

                Assert.IsTrue(Eg(e).Baliabideak.Count == 0 || Eg(e).Baliabideak.Any(b => b.Mota == MisioEtsaiGehigarriak.BaliabideMota.Kita), $"{e}: osasun-kita");
            }
        }

        [Test]
        public void Sinadura_KulturaAldaezina_EtaAldaketakDetektatzen()
        {
            var a = ScriptableObject.CreateInstance<MisioEtsaiGehigarriak>();
            var b = ScriptableObject.CreateInstance<MisioEtsaiGehigarriak>();
            var k = new List<MisioEtsaiGehigarriak.Kokapena> { new MisioEtsaiGehigarriak.Kokapena { Taldea = "T", Lekua = new Vector3(1.25f, 0f, 2.5f), Yaw = 90f, Aurrefab = "x", Intentsitatea = 2 } };
            a.Ezarri("E", k, null);
            b.Ezarri("E", k, null);
            Assert.AreEqual(a.Sinadura(), b.Sinadura());
            StringAssert.Contains("1.25;0;2.5", a.Sinadura());
            b.Ezarri("E", new List<MisioEtsaiGehigarriak.Kokapena> { new MisioEtsaiGehigarriak.Kokapena { Taldea = "T", Lekua = new Vector3(1.25f, 0f, 2.6f), Yaw = 90f, Aurrefab = "x", Intentsitatea = 2 } }, null);
            Assert.AreNotEqual(a.Sinadura(), b.Sinadura());
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }
    }
}
