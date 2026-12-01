using System;
using Eclipse.Borroka;
using NUnit.Framework;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A14: eraso kateatuak (animazioa, soinua eta abisua eraso bakoitzean) eta XANI-ren profila.</summary>
    public sealed class A14BorrokaTests
    {
        [Test]
        public void ErasoKateatua_ErasoBerriaMarkatzenDu_EtaKolpeBakarra()
        {
            var m = new EtsaiEgoeraMakina(erasoTartea: 2f, erasoIraupena: 1.35f, kolpeUnea: 0.64f);
            m.Eguneratu(0.05f, true, 1f, false);
            Assert.That(m.Egoera, Is.EqualTo(EtsaiEgoera.Jarraitu));
            EtsaiErabakia lehena = m.Eguneratu(0.05f, true, 1f, false);
            Assert.That(lehena.Egoera, Is.EqualTo(EtsaiEgoera.Eraso));
            Assert.That(lehena.EgoeraAldatu && lehena.ErasoBerria, Is.True, "lehen erasoa: egoera aldatu eta eraso berria");
            int kolpeak = 0;
            int berriak = 0;
            for (int i = 0; i < 135 * 3; i++)
            {
                EtsaiErabakia e = m.Eguneratu(0.01f, true, 1f, false);
                kolpeak += e.Kolpea ? 1 : 0;
                if (e.ErasoBerria)
                {
                    berriak++;
                    Assert.That(e.EgoeraAldatu, Is.False, "kateatua: egoera ez da aldatzen (Eraso → Eraso)");
                    Assert.That(e.Egoera, Is.EqualTo(EtsaiEgoera.Eraso));
                }
            }

            Assert.That(berriak, Is.EqualTo(2), "4,05 s-tan bi eraso kateatu (1,35 s bakoitza)");
            Assert.That(kolpeak, Is.EqualTo(3), "eraso bakoitzeko kolpe bakarra");
            // Jokalaria urrundu: erasoa amaitzean jarraitzera, eraso berririk gabe.
            EtsaiErabakia azkena = default;
            for (int i = 0; i < 140; i++)
            {
                azkena = m.Eguneratu(0.01f, true, 5f, false);
                Assert.That(azkena.ErasoBerria, Is.False);
                if (azkena.Egoera == EtsaiEgoera.Jarraitu)
                {
                    break;
                }
            }

            Assert.That(azkena.Egoera, Is.EqualTo(EtsaiEgoera.Jarraitu));
        }

        [Test]
        public void ErabakiZaharra_EgoeraAldaketatikEratorria()
        {
            Assert.That(new EtsaiErabakia(EtsaiEgoera.Eraso, false, false, true).ErasoBerria, Is.True);
            Assert.That(new EtsaiErabakia(EtsaiEgoera.Jarraitu, true, false, true).ErasoBerria, Is.False);
        }

        [Test]
        public void Xani_Profila_BuruzagiTxikia_EtaFamiliaAmaieran()
        {
            EtsaiProfila x = EtsaiFamiliak.Profila(EtsaiFamilia.Xani);
            EtsaiProfila inf = EtsaiFamiliak.Profila(EtsaiFamilia.Infektatua);
            Assert.That(x.Bizitza, Is.GreaterThan(inf.Bizitza * 4f), "buruzagi txikia: bizitza handia");
            Assert.That(x.KolpeUnea, Is.GreaterThanOrEqualTo(0.6f), "abisu irakurgarria (parada posible)");
            Assert.That(x.TxundiTartea, Is.GreaterThan(x.TxundiDenbora), "ez dago betiko txundidurarik");
            Assert.That(x.Metalikoa, Is.False);
            Assert.That(x.KatanaBiderkatzailea, Is.LessThan(1f), "buruzagi txikia: parada eta kontraerasoaren katea ez da berehalakoa");
            Assert.That(EtsaiFamiliak.Animatzailea(EtsaiFamilia.Xani), Is.EqualTo("Borroka/AC_Etsaia_Xani"));
            CollectionAssert.Contains(EtsaiFamiliak.Itxurak(EtsaiFamilia.Xani), "Xani_Infektatua");
            Array balioak = Enum.GetValues(typeof(EtsaiFamilia));
            Assert.That((int)EtsaiFamilia.Xani, Is.EqualTo(balioak.Length - 1), "amaieran: serializatutako familiak ez dira mugitzen");
        }
    }
}
