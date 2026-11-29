using Eclipse.Borroka;
using NUnit.Framework;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A12.9: Esperimentua 004-ren arauak (NagusiLogika): faseak, gainkarga, paradaren blokeo-katerik eza eta biderkatzaileak.</summary>
    public class A12NagusiaTests
    {
        [Test]
        public void Faseak_Bizitzaren_Arabera()
        {
            Assert.That(NagusiLogika.FaseaKalkulatu(1f), Is.EqualTo(1));
            Assert.That(NagusiLogika.FaseaKalkulatu(0.67f), Is.EqualTo(1));
            Assert.That(NagusiLogika.FaseaKalkulatu(0.66f), Is.EqualTo(2));
            Assert.That(NagusiLogika.FaseaKalkulatu(0.34f), Is.EqualTo(2));
            Assert.That(NagusiLogika.FaseaKalkulatu(0.33f), Is.EqualTo(3));
            Assert.That(NagusiLogika.FaseaKalkulatu(0f), Is.EqualTo(3));
        }

        [Test]
        public void Emp_Gainkarga_Hiru_Tirotan()
        {
            // EMP-aren tiroa (25 × tiro-oinarria 0,6 = 15) gorputzean: 3 tiro = 225 ≥ 200.
            var l = new NagusiLogika();
            float tiroa = 25f * NagusiLogika.TiroOinarria;
            Assert.That(l.GainkargaGehitu(tiroa, true, false, 0f), Is.False);
            Assert.That(l.GainkargaGehitu(tiroa, true, false, 0.3f), Is.False);
            Assert.That(l.GainkargaGehitu(tiroa, true, false, 0.6f), Is.True);
            Assert.That(l.Gainkarga, Is.EqualTo(0f), "gainkarga hustu");
        }

        [Test]
        public void Gainkarga_Tartea_Errespetatzen_Da()
        {
            var l = new NagusiLogika();
            Assert.That(l.GainkargaGehitu(100f, true, false, 0f), Is.True, "lehena");
            Assert.That(l.GainkargaGehitu(100f, true, false, 5f), Is.False, "tartean ez");
            Assert.That(l.Gainkarga, Is.EqualTo(NagusiLogika.GainkargaMuga), "mugan mantentzen da");
            Assert.That(l.GainkargaGehitu(1f, true, false, NagusiLogika.GainkargaTartea + 0.1f), Is.True, "tartea igarota, hurrengo kolpean");
        }

        [Test]
        public void Gainkarga_Ez_Emp_Ahuleziatan_Bakarrik()
        {
            var l = new NagusiLogika();
            Assert.That(l.GainkargaGehitu(500f, false, false, 0f), Is.False, "fusila gorputzean: gainkargarik ez");
            Assert.That(l.Gainkarga, Is.EqualTo(0f));
            Assert.That(l.GainkargaGehitu(60f, false, true, 0f), Is.False);
            Assert.That(l.GainkargaGehitu(45f, false, true, 0f), Is.True, "ahulezietan (×2): 210");
        }

        [Test]
        public void Parada_Ez_Du_Blokeo_Katerik_Sortzen()
        {
            var l = new NagusiLogika();
            (float i1, bool a1) = l.Parada(10f);
            (float i2, bool a2) = l.Parada(12f);
            (float i3, bool a3) = l.Parada(10f + NagusiLogika.ParadaTartea + 0.1f);
            Assert.That(i1, Is.EqualTo(NagusiLogika.ParadaLuzea));
            Assert.That(a1, Is.True, "lehen parada: lurrera, nukleoa agerian");
            Assert.That(i2, Is.EqualTo(NagusiLogika.ParadaLaburra));
            Assert.That(a2, Is.False, "tartean: dardara laburra");
            Assert.That(i3, Is.EqualTo(NagusiLogika.ParadaLuzea), "tartea igarota, berriz lurrera");
            Assert.That(a3, Is.True);
        }

        [Test]
        public void Biderkatzaileak_Armen_Rolak()
        {
            (float k, float t) = NagusiLogika.Biderkatzaileak(false, false);
            Assert.That(k, Is.GreaterThan(1f), "katana: gorputz trinkoa mozten du");
            Assert.That(t, Is.LessThan(1f), "balek gutxiago (munizio mugatua ez da nahikoa bakarrik)");
            (float ka, float ta) = NagusiLogika.Biderkatzaileak(true, false);
            Assert.That(ka, Is.GreaterThan(k * 1.5f), "lurrean: katanaren aukera");
            Assert.That(ta, Is.GreaterThan(t), "lurrean: tiroak ere gehiago");
            (float kb, float tb) = NagusiLogika.Biderkatzaileak(true, true);
            Assert.That(kb, Is.LessThan(ka * 0.25f), "babestuta: eremutik kanpotik ez du balio");
            Assert.That(tb, Is.LessThan(ta * 0.25f));
        }
    }
}
