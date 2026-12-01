using System.Linq;
using Eclipse.Misioak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A14.3: talka osagarrien geometria (laukizuzenak, kapsulak) eta misioetako datuak.</summary>
    public sealed class A14TalkaTests
    {
        [Test]
        public void Laukizuzenak_BeteakBehinEstaltzen_HutsakEz()
        {
            // Horma-elkargune baten antzera: bi zutoin eta ateburua, erdian irekidura.
            var beteak = new bool[10, 8];
            for (int u = 0; u < 10; u++)
            {
                for (int v = 0; v < 8; v++)
                {
                    beteak[u, v] = u < 3 || u > 6 || v > 5;
                }
            }

            var laukizuzenak = TalkaGeometria.Laukizuzenak(beteak);
            var estalduras = new int[10, 8];
            foreach (TalkaGeometria.Laukizuzena l in laukizuzenak)
            {
                for (int u = l.U0; u <= l.U1; u++)
                {
                    for (int v = l.V0; v <= l.V1; v++)
                    {
                        estalduras[u, v]++;
                    }
                }
            }

            for (int u = 0; u < 10; u++)
            {
                for (int v = 0; v < 8; v++)
                {
                    Assert.That(estalduras[u, v], Is.EqualTo(beteak[u, v] ? 1 : 0), $"({u},{v})");
                }
            }

            Assert.That(laukizuzenak.Count, Is.LessThanOrEqualTo(4), "zutoinak eta ateburua: laukizuzen gutxi");
        }

        [Test]
        public void Laukizuzenak_GuztiaBeteta_BatBakarra()
        {
            var beteak = new bool[7, 5];
            for (int u = 0; u < 7; u++)
            {
                for (int v = 0; v < 5; v++)
                {
                    beteak[u, v] = true;
                }
            }

            var l = TalkaGeometria.Laukizuzenak(beteak);
            Assert.That(l.Count, Is.EqualTo(1));
            Assert.That(l[0].Gelaxkak, Is.EqualTo(35));
            Assert.That(TalkaGeometria.Laukizuzenak(new bool[3, 3]).Count, Is.EqualTo(0));
        }

        [Test]
        public void Kapsula_ArdatzLuzeena_EtaSekzioaInguratzen()
        {
            (int ardatza, float erradioa, float altuera) = TalkaGeometria.Kapsula(new Vector3(0.28f, 4.45f, 0.30f));
            Assert.That(ardatza, Is.EqualTo(1));
            Assert.That(erradioa, Is.EqualTo(0.15f).Within(1e-4f));
            Assert.That(altuera, Is.EqualTo(4.45f).Within(1e-4f));
            (int a2, float r2, float h2) = TalkaGeometria.Kapsula(new Vector3(0.4f, 0.5f, 3f));
            Assert.That(a2, Is.EqualTo(2));
            Assert.That(r2, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(h2, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(TalkaGeometria.Kapsula(new Vector3(1f, 0.5f, 1f)).Altuera, Is.GreaterThanOrEqualTo(1f), "altuera ≥ 2 × erradioa");
            Assert.That(TalkaGeometria.ArdatzMeheena(new Vector3(0.34f, 0.84f, 3.94f)), Is.EqualTo(0));
        }

        [Test]
        public void MisioBakoitzak_TalkaOsagarriak_TamainaZuzenekin()
        {
            foreach (string eszena in new[] { "Mision01_Laborategia", "Mision02_Energia", "Mision03_Erreaktorea" })
            {
                var d = Resources.Load<TalkaOsagarriak>(TalkaOsagarriak.Bidea(eszena));
                Assert.IsNotNull(d, eszena);
                Assert.That(d.Elementuak.Count, Is.GreaterThan(50), $"{eszena}: pasilloetako panelak eta horma-elkarguneak");
                Assert.That(d.Elementuak.All(e => e.Tamaina.x > 0f && e.Tamaina.y > 0f && (e.Mota == TalkaOsagarriak.TalkaMota.Kapsula || e.Tamaina.z > 0f)), eszena);
                Assert.That(d.Elementuak.Where(e => e.Mota == TalkaOsagarriak.TalkaMota.Kaxa).All(e => e.Tamaina.x < 6f && e.Tamaina.y < 6f && e.Tamaina.z < 6f),
                    $"{eszena}: kaxa handiegirik ez (irekidurak libre)");
                foreach (TalkaOsagarriak.Elementua e in d.Elementuak.Where(e => e.KameraEz))
                {
                    Assert.That(e.Mota, Is.EqualTo(TalkaOsagarriak.TalkaMota.Kapsula), "kamerarik gabekoak zutabe meheak dira");
                    Vector3 ardatza = e.Biraketa * (e.Norabidea == 0 ? Vector3.right : e.Norabidea == 1 ? Vector3.up : Vector3.forward);
                    Assert.That(Mathf.Abs(ardatza.y), Is.GreaterThan(0.9f), $"{eszena}: {e.Iturria}: zutabeak bertikalak (habe etzanak ez)");
                    Assert.That(e.Tamaina.x, Is.LessThan(0.6f), "zutabe meheak");
                }
            }
        }
    }
}
