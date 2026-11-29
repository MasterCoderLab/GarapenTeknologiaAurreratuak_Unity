using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Npc;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>A12.12: infektatu aurreratuak (itxurak, jarrera asimetrikoa, deformazioaren logika) eta berrien erregresioa.</summary>
    public sealed class A12AurreratuaTests
    {
        private static readonly EtsaiFamilia[] Infekziozkoak = { EtsaiFamilia.Infektatua, EtsaiFamilia.Azkarra };

        [Test]
        public void Aurreratuak_Itxura_Bereiziak_Eta_Nortasun_Berarekin()
        {
            foreach (EtsaiFamilia f in Infekziozkoak)
            {
                string[] berriak = EtsaiFamiliak.Itxurak(f, false);
                string[] aurreratuak = EtsaiFamiliak.Itxurak(f, true);
                Assert.That(berriak, Is.EqualTo(EtsaiFamiliak.Itxurak(f)), $"{f}: berriak ez dira aldatu");
                Assert.That(aurreratuak, Is.Not.Empty, f.ToString());
                Assert.That(aurreratuak.Intersect(berriak), Is.Empty, $"{f}: aurreratuak berrietatik bereizita");
                foreach (string a in aurreratuak)
                {
                    StringAssert.EndsWith("_Aurreratua", a);
                    // Nortasuna: instalazioko langile bera (bere bertsio berria edo osasuntsua badago).
                    string oinarria = a.Substring(0, a.Length - "_Aurreratua".Length);
                    Assert.That(NpcItxura.Zientzialariak.Contains(oinarria) || EtsaiFamiliak.Itxurak(f).Contains(oinarria + "_Infektatua"), Is.True, a);
                }
            }
        }

        [Test]
        public void Aurreratuen_Aurrefabrikatuak_Resources_En_Daude()
        {
            foreach (EtsaiFamilia f in Infekziozkoak)
            {
                foreach (string a in EtsaiFamiliak.Itxurak(f, true))
                {
                    Assert.That(Resources.Load<GameObject>("Pertsonaiak/PF_RB_" + a), Is.Not.Null, a);
                }

                Assert.That(Resources.Load<GameObject>($"Borroka/PF_Etsaia_{f}_Aurreratua"), Is.Not.Null, f.ToString());
            }
        }

        [Test]
        public void Berrien_Jarrera_Ez_Da_Aldatu()
        {
            JarreraDatuak i = EtsaiFamiliak.Jarrera(EtsaiFamilia.Infektatua, false, "Medical_Male_04_Infektatua");
            Assert.That(new[] { i.Makurdura, i.Lepoa, i.Burua, i.Sorbaldak, i.Arnasa, i.KolpeAngelua, i.Tirabira },
                Is.EqualTo(new[] { 14f, 12f, -18f, 6f, 3.5f, 20f, 0f }));
            JarreraDatuak a = EtsaiFamiliak.Jarrera(EtsaiFamilia.Azkarra, false, "Medical_Female_03_Infektatua");
            Assert.That(new[] { a.Makurdura, a.Lepoa, a.Burua, a.Sorbaldak, a.Arnasa, a.KolpeAngelua, a.Tirabira },
                Is.EqualTo(new[] { 20f, 12f, -30f, 10f, 4f, 16f, 0f }));
            JarreraDatuak u = EtsaiFamiliak.Jarrera(EtsaiFamilia.SoldaduUstela, false, null);
            Assert.That(u.Tirabira, Is.EqualTo(10f));
            Assert.That(i.Anormala || a.Anormala || u.Anormala, Is.False, "berriek ez dute asimetriarik");
            Assert.That(EtsaiFamiliak.Tonua(EtsaiFamilia.Infektatua, false), Is.EqualTo((0.86f, 1.0f)));
            Assert.That(EtsaiFamiliak.Tonua(EtsaiFamilia.Azkarra, false), Is.EqualTo((1.0f, 1.15f)));
        }

        [Test]
        public void Aurreratuen_Jarrera_Asimetrikoa_Eta_Anormala()
        {
            var aldeak = new HashSet<bool>();
            foreach (EtsaiFamilia f in Infekziozkoak)
            {
                foreach (string a in EtsaiFamiliak.Itxurak(f, true))
                {
                    JarreraDatuak j = EtsaiFamiliak.Jarrera(f, true, a);
                    Assert.That(j.Anormala, Is.True, a);
                    Assert.That(Mathf.Abs(j.BuruOkerra), Is.GreaterThan(5f), a + ": burua okertuta");
                    Assert.That(j.BesoZintzilik, Is.InRange(0.2f, 0.9f), a + ": beso bat zintzilik, ez osoa");
                    Assert.That(j.Dardara, Is.GreaterThan(0f), a);
                    Assert.That(j.BuruKolpea, Is.InRange(10f, 45f), a);
                    Assert.That(Mathf.Abs(j.BuruOkerra), Is.LessThan(25f), a + ": aldaketa moderatua");
                    aldeak.Add(j.BesoEzkerra);
                }

                Assert.That(EtsaiFamiliak.Tonua(f, true).Min, Is.LessThan(EtsaiFamiliak.Tonua(f, false).Min), f + ": ahots baxuagoa");
            }

            Assert.That(aldeak.Count, Is.EqualTo(2), "asimetriak ez dira denak alde berekoak");
        }

        [Test]
        public void Hazkin_Pisua_Leuna_Eta_Mugatua()
        {
            Assert.That(RocketboxLogika.HazkinPisua(0f, 0.1f), Is.EqualTo(1f));
            Assert.That(RocketboxLogika.HazkinPisua(0.1f, 0.1f), Is.EqualTo(0f));
            Assert.That(RocketboxLogika.HazkinPisua(0.2f, 0.1f), Is.EqualTo(0f));
            Assert.That(RocketboxLogika.HazkinPisua(0.05f, 0f), Is.EqualTo(0f));
            float aurrekoa = 1f;
            for (int i = 1; i <= 10; i++)
            {
                float w = RocketboxLogika.HazkinPisua(i * 0.01f, 0.1f);
                Assert.That(w, Is.LessThanOrEqualTo(aurrekoa));
                aurrekoa = w;
            }

            // Ertzean malda ~0 (koskarik ez): azken tartearen aldaketa txikia.
            Assert.That(RocketboxLogika.HazkinPisua(0.099f, 0.1f), Is.LessThan(0.001f));
            var hazkinak = new List<(Vector3, float, float)> { (Vector3.zero, 0.1f, 0.05f), (Vector3.zero, 0.1f, 0.05f) };
            Assert.That(RocketboxLogika.Desplazamendua(Vector3.zero, hazkinak), Is.EqualTo(RocketboxLogika.DesplazamenduMuga));
            Assert.That(RocketboxLogika.Desplazamendua(Vector3.one, hazkinak), Is.EqualTo(0f));
            var argala = new List<(Vector3, float, float)> { (Vector3.zero, 0.1f, -0.006f) };
            Assert.That(RocketboxLogika.Desplazamendua(Vector3.zero, argala), Is.EqualTo(-0.006f).Within(1e-6f));
        }
    }
}
