using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Inbentarioak;
using Eclipse.Jokoa;
using NUnit.Framework;

namespace Eclipse.Tests
{
    /// <summary>A9: larrialdiko karga, gutxieneko energia, birkargaren aurrerapena, datu-nukleoen saria eta saioaren berrezartzea.</summary>
    public sealed class A9LogikaTests
    {
        [Test]
        public void Emp_Larrialdia_TiroBat_TarteBakoitzean_MugaraArte()
        {
            // Erreserba hutsik eta kargadorean LarrialdiGehienez baino gutxiago: kronometroa hasten da (egoera ezagun batetik, t = 1).
            var arma = new ArmaLogika(kargadorea: 8, erreserba: 0, kadentzia: 0f);
            arma.EgoeraEzarri(0, 0);
            Assert.That(arma.Tiro(0.5f), Is.EqualTo(TiroEmaitza.Hutsik));
            arma = new ArmaLogika(kargadorea: 8, erreserba: 0, kadentzia: 0f);
            arma.EgoeraEzarri(0, 0);
            arma.Eguneratu(1f);
            Assert.That(arma.LarrialdiKarga, Is.True, "energiarik gabe, larrialdiko karga martxan");
            arma.Eguneratu(1f + ArmaLogika.LarrialdiTartea - 0.1f);
            Assert.That(arma.Kargadorean, Is.EqualTo(0));
            arma.Eguneratu(1f + ArmaLogika.LarrialdiTartea);
            Assert.That(arma.Kargadorean, Is.EqualTo(1));
            arma.Eguneratu(7.1f);
            arma.Eguneratu(7.1f + ArmaLogika.LarrialdiTartea + 0.01f);
            Assert.That(arma.Kargadorean, Is.EqualTo(ArmaLogika.LarrialdiGehienez));
            arma.Eguneratu(60f);
            arma.Eguneratu(120f);
            Assert.That(arma.Kargadorean, Is.EqualTo(ArmaLogika.LarrialdiGehienez), "muga gainditu gabe");
            Assert.That(arma.LarrialdiKarga, Is.False);
            Assert.That(arma.Tiro(121f), Is.EqualTo(TiroEmaitza.Tiro));
        }

        [Test]
        public void Fusila_EzDu_Larrialdirik_EtaErreserbarekin_EzDa_Hasten()
        {
            var fusila = new ArmaLogika(kargadorea: 30, erreserba: 0, kadentzia: 0f, larrialdiKarga: false);
            fusila.EgoeraEzarri(0, 0);
            fusila.Eguneratu(1f);
            fusila.Eguneratu(100f);
            Assert.That(fusila.Kargadorean, Is.EqualTo(0));
            Assert.That(fusila.LarrialdiKarga, Is.False);

            var emp = new ArmaLogika(kargadorea: 8, erreserba: 10, kadentzia: 0f);
            emp.EgoeraEzarri(0, 10);
            emp.Eguneratu(1f);
            Assert.That(emp.LarrialdiKarga, Is.False, "erreserba dagoenean birkargatu egin behar da");
        }

        [Test]
        public void GutxienekoaBermatu_ErreserbariGehitzen_Dio()
        {
            var arma = new ArmaLogika();
            arma.EgoeraEzarri(0, 0);
            Assert.That(arma.GutxienekoaBermatu(ArmaLogika.MisioGutxienekoa), Is.EqualTo(16));
            Assert.That(arma.Erreserba, Is.EqualTo(16));
            Assert.That(arma.GutxienekoaBermatu(ArmaLogika.MisioGutxienekoa), Is.EqualTo(0), "idenpotentea");
            arma.EgoeraEzarri(3, 20);
            Assert.That(arma.GutxienekoaBermatu(ArmaLogika.MisioGutxienekoa), Is.EqualTo(0));
            Assert.That(arma.Kargadorean + arma.Erreserba, Is.EqualTo(23));
        }

        [Test]
        public void BirkargaAurrerapena_ZeroTikBatera()
        {
            var arma = new ArmaLogika(kargadorea: 30, erreserba: 60, birkargaDenbora: 2f, kadentzia: 0f, larrialdiKarga: false);
            Assert.That(arma.BirkargaAurrerapena(0f), Is.EqualTo(0f));
            arma.Tiro(0f);
            Assert.That(arma.BirkargaHasi(1f), Is.True);
            Assert.That(arma.BirkargaAurrerapena(2f), Is.EqualTo(0.5f).Within(0.001f));
            arma.Eguneratu(3.1f);
            Assert.That(arma.Kargadorean, Is.EqualTo(30));
            Assert.That(arma.Erreserba, Is.EqualTo(59));
            Assert.That(arma.BirkargaAurrerapena(3.1f), Is.EqualTo(0f));
        }

        [Test]
        public void Nukleoak_Puntuak_EtaBildumaOsatuarenBonusa()
        {
            var p = new PuntuazioLogika();
            Assert.That(p.NukleoaBildu(1, 3), Is.EqualTo(PuntuazioLogika.NukleoPuntuak));
            Assert.That(p.NukleoaBildu(2, 3), Is.EqualTo(PuntuazioLogika.NukleoPuntuak));
            Assert.That(p.NukleoaBildu(3, 3), Is.EqualTo(PuntuazioLogika.NukleoPuntuak + PuntuazioLogika.BildumaBonusa));
            Assert.That(p.Puntuak, Is.EqualTo(950));
            Assert.That(new PuntuazioLogika().NukleoaBildu(1, 0), Is.EqualTo(PuntuazioLogika.NukleoPuntuak), "nukleorik gabeko misioa: bonusik ez");
        }

        [Test]
        public void Saioa_Nukleoak_Armak_EtaBerrabiaraztea()
        {
            var s = new GameSession();
            s.GuztiraEzarri("Mision01_Laborategia", 3);
            s.BildumaErregistratu("Mision01_Laborategia/Din_Bilduma_00");
            s.BildumaErregistratu("Mision01_Laborategia/Din_Bilduma_01");
            s.BildumaErregistratu("Mision02_Energia/Din_Bilduma_00");
            Assert.That(s.EszenakoBildutakoak("Mision01_Laborategia"), Is.EqualTo(2));
            Assert.That(s.Bilduta("Mision01_Laborategia/Din_Bilduma_00"), Is.True);
            Assert.That(s.NukleoakGuztira, Is.EqualTo(3));

            Assert.That(s.Inbentarioa.Gehitu(ElementuDatuak.EmpPistola), Is.EqualTo(GehituEmaitza.Onartua));
            Assert.That(s.Inbentarioa.Gehitu(ElementuDatuak.Fusila), Is.EqualTo(GehituEmaitza.Onartua));
            Assert.That(s.Inbentarioa.Bizkorrak[0].Elementua.Id, Is.EqualTo(ElementuDatuak.EmpPistolaId));
            Assert.That(s.Inbentarioa.Bizkorrak[1].Elementua.Id, Is.EqualTo(ElementuDatuak.FusilaId));
            Assert.That(s.Inbentarioa.BizkorraHautatu(1), Is.True);
            s.FusilKargadorea = 5;

            s.Berrabiarazi();
            Assert.That(s.DatuNukleoak, Is.EqualTo(0));
            Assert.That(s.Guztirak.Count, Is.EqualTo(0));
            Assert.That(s.Inbentarioa.Bizkorrak.All(r => r.Hutsik), Is.True);
            Assert.That(s.Inbentarioa.Hautatua, Is.EqualTo(-1));
            Assert.That(s.FusilKargadorea, Is.EqualTo(GameSession.FusilKargadoreHasiera));

            s.NukleoakBerrezarri(new[] { "Mision01_Laborategia/Din_Bilduma_00", "Mision01_Laborategia/Din_Bilduma_00" },
                new[] { new KeyValuePair<string, int>("Mision01_Laborategia", 3) });
            Assert.That(s.DatuNukleoak, Is.EqualTo(1), "gako bikoiztuak behin");
            Assert.That(s.Guztirak["Mision01_Laborategia"], Is.EqualTo(3));
        }
    }
}
