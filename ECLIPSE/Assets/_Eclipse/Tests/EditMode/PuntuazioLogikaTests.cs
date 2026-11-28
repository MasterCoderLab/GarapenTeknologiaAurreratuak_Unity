using Eclipse.Jokoa;
using NUnit.Framework;

namespace Eclipse.Tests
{
    public sealed class PuntuazioLogikaTests
    {
        [Test]
        public void Konboa_TartearenBarruan_Igotzen_EtaGero_Berrabiarazten()
        {
            var p = new PuntuazioLogika();
            Assert.That(p.MunstroaHilda(10f), Is.EqualTo(100));
            Assert.That(p.MunstroaHilda(12f), Is.EqualTo(200), "x2");
            Assert.That(p.MunstroaHilda(15f), Is.EqualTo(300), "x3");
            Assert.That(p.KonboaAktibo(18f), Is.True);
            Assert.That(p.KonboaAktibo(19.5f), Is.False);
            Assert.That(p.MunstroaHilda(30f), Is.EqualTo(100), "tartea igarota: x1");
            Assert.That(p.KonboMax, Is.EqualTo(3));
            Assert.That(p.Hilketak, Is.EqualTo(4));
            Assert.That(p.Puntuak, Is.EqualTo(700));
        }

        [Test]
        public void Konboa_MugaGaindituGabe()
        {
            var p = new PuntuazioLogika();
            for (int i = 0; i < 8; i++)
            {
                p.MunstroaHilda(i);
            }

            Assert.That(p.Konboa, Is.EqualTo(PuntuazioLogika.KonboGehienez));
            Assert.That(p.MunstroaHilda(8f, 150), Is.EqualTo(150 * PuntuazioLogika.KonboGehienez));
        }

        [Test]
        public void HelburuaEtaMisioa_BonusaDenborarekin()
        {
            var p = new PuntuazioLogika();
            Assert.That(p.HelburuaBeteta(), Is.EqualTo(250));
            Assert.That(p.MisioaAmaituta(500f), Is.EqualTo(1100), "1000 + (600 - 500)");
            Assert.That(p.MisioaAmaituta(900f), Is.EqualTo(1000), "denbora-saririk ez");
            Assert.That(p.Misioak, Is.EqualTo(2));
            Assert.That(p.Puntuak, Is.EqualTo(2350));
        }

        [Test]
        public void Berrezarri_BalioNegatiborikEz()
        {
            var p = new PuntuazioLogika();
            p.Berrezarri(1234, 7, 3, 1, 4);
            Assert.That(p.Puntuak, Is.EqualTo(1234));
            Assert.That(p.KonboMax, Is.EqualTo(4));
            Assert.That(p.Konboa, Is.EqualTo(1));
            p.Berrezarri(-5, -1, -1, -1, 0);
            Assert.That(p.Puntuak, Is.EqualTo(0));
            Assert.That(p.KonboMax, Is.EqualTo(1));
        }
    }
}
