using Eclipse.Borroka;
using Eclipse.Npc;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A12.3–A12.4: etsai-familien profilak (desberdintasun hautemangarria eta arauak) eta pertsonaien esleipena.</summary>
    public class A12FamiliakTests
    {
        [Test]
        public void Familiak_Desberdinak_Dira()
        {
            EtsaiProfila inf = EtsaiFamiliak.Profila(EtsaiFamilia.Infektatua);
            EtsaiProfila azk = EtsaiFamiliak.Profila(EtsaiFamilia.Azkarra);
            EtsaiProfila ust = EtsaiFamiliak.Profila(EtsaiFamilia.SoldaduUstela);
            Assert.That(azk.Jarraitu, Is.GreaterThan(inf.Jarraitu * 2f), "azkarra askoz azkarragoa");
            Assert.That(azk.Bizitza, Is.LessThan(inf.Bizitza), "azkarrak bizitza gutxiago");
            Assert.That(ust.Bizitza, Is.GreaterThan(inf.Bizitza * 2f), "soldadu ustela astuna");
            Assert.That(ust.Kaltea, Is.GreaterThan(inf.Kaltea), "kolpe gogorragoak");
            Assert.That(azk.KolpeUnea, Is.LessThan(inf.KolpeUnea), "azkarraren abisua laburragoa (parada zailagoa)");
            Assert.That(ust.KatanaBiderkatzailea, Is.LessThan(1f), "armadura: katana ahulagoa");
            Assert.That(ust.Metalikoa, Is.True);
        }

        [Test]
        public void EzDagoBetikoTxundidurarik()
        {
            foreach (EtsaiFamilia f in new[] { EtsaiFamilia.Infektatua, EtsaiFamilia.Azkarra, EtsaiFamilia.SoldaduUstela })
            {
                EtsaiProfila p = EtsaiFamiliak.Profila(f);
                Assert.That(p.TxundiTartea, Is.GreaterThan(p.TxundiDenbora), $"{f}: txundidura baten ondoren tarte bat");
                var m = new EtsaiEgoeraMakina(p.ErasoTartea, p.ErasoIraupena, p.KolpeUnea, p.TxundiDenbora, 4f, p.TxundiTartea);
                Assert.That(m.KalteaJaso(), Is.True);
                m.Eguneratu(p.TxundiDenbora + 0.01f, true, 1f, false);
                Assert.That(m.KalteaJaso(), Is.False, $"{f}: tartearen barruan ez da berriz txunditzen");
            }
        }

        [Test]
        public void Txunditu_Behartua_IraupenarekinAmaitzen_Da()
        {
            var m = new EtsaiEgoeraMakina(txundiTartea: 3f);
            m.Txunditu(1.1f);
            Assert.That(m.Egoera, Is.EqualTo(EtsaiEgoera.Txundituta));
            m.Eguneratu(1.0f, true, 1f, false);
            Assert.That(m.Egoera, Is.EqualTo(EtsaiEgoera.Txundituta));
            m.Eguneratu(0.2f, true, 1f, false);
            Assert.That(m.Egoera, Is.Not.EqualTo(EtsaiEgoera.Txundituta));
        }

        [Test]
        public void Pertsonaiak_Izenaren_Arabera()
        {
            Assert.That(NpcItxura.IzenarenArabera("Dra. Olano"), Is.EqualTo("Medical_Female_02"));
            Assert.That(NpcItxura.IzenarenArabera("Dr. Ander Iruzkieta"), Is.EqualTo("Medical_Male_03"));
            Assert.That(NpcItxura.IzenarenArabera("Arana"), Is.EqualTo("Construction_Female_01"));
            Assert.That(NpcItxura.IzenarenArabera("Kapitaina"), Is.Null);
            Assert.That(NpcItxura.Generikoa(NpcRola.Soldadua, 0), Is.Null, "soldaduek beren eredua mantentzen dute");
        }

        [Test]
        public void Itxurak_Resources_En_Daude()
        {
            foreach (EtsaiFamilia f in new[] { EtsaiFamilia.Infektatua, EtsaiFamilia.Azkarra })
            {
                foreach (string a in EtsaiFamiliak.Itxurak(f))
                {
                    Assert.That(Resources.Load<GameObject>(NpcItxura.Karpeta + a), Is.Not.Null, a);
                }
            }

            foreach ((_, string a) in NpcItxura.Pertsonaiak)
            {
                Assert.That(Resources.Load<GameObject>(NpcItxura.Karpeta + a), Is.Not.Null, a);
            }
        }
    }
}
