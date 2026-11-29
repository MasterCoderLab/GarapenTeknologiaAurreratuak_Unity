using Eclipse.Borroka;
using NUnit.Framework;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A12.1: katanaren blokeoa, parada zehatza, goarda hautsia, kontraerasoa eta berpizteko babesa (logika hutsa).</summary>
    public class A12DefentsaTests
    {
        private KatanaDefentsaLogika _d;

        [SetUp]
        public void Hasi() => _d = new KatanaDefentsaLogika();

        private void Blokeatu(float t) => _d.Eguneratu(t, true, true);

        [Test]
        public void Parada_LeihoBarruan_KalterikEz_EtaKontraLeihoa()
        {
            _d.Eguneratu(0f, false, true);
            Blokeatu(1f);
            DefentsaEmaitza e = _d.Ebatzi(1f + KatanaDefentsaLogika.ParadaLeihoa - 0.01f, 20f, 0f, true, out float b);
            Assert.That(e, Is.EqualTo(DefentsaEmaitza.Parada));
            Assert.That(b, Is.EqualTo(0f));
            Assert.That(_d.Egonkortasuna, Is.EqualTo(KatanaDefentsaLogika.EgonkortasunGehienez));
            Assert.That(_d.KontraEskuragarri(1.5f), Is.True);
            Assert.That(_d.KontraEskuragarri(1.2f + KatanaDefentsaLogika.KontraLeihoa + 0.01f), Is.False);
        }

        [Test]
        public void GoizegiBlokeatuta_BlokeoArrunta_KalteTxikiaEtaKostua()
        {
            Blokeatu(1f);
            DefentsaEmaitza e = _d.Ebatzi(1f + KatanaDefentsaLogika.ParadaLeihoa + 0.05f, 20f, 10f, true, out float b);
            Assert.That(e, Is.EqualTo(DefentsaEmaitza.Blokeatua));
            Assert.That(b, Is.EqualTo(KatanaDefentsaLogika.BlokeoBiderkatzailea));
            Assert.That(_d.Egonkortasuna, Is.EqualTo(100f - 20f * KatanaDefentsaLogika.EgonkortasunKostua).Within(0.01f));
            Assert.That(_d.KontraEskuragarri(1.4f), Is.False);
        }

        [Test]
        public void Atzetik_EzDuBabesten()
        {
            Blokeatu(1f);
            Assert.That(_d.Ebatzi(1.1f, 20f, 180f, true, out float b), Is.EqualTo(DefentsaEmaitza.Ezer));
            Assert.That(b, Is.EqualTo(1f));
            Assert.That(_d.Ebatzi(1.1f, 20f, KatanaDefentsaLogika.BlokeoArkua * 0.5f + 1f, true, out _), Is.EqualTo(DefentsaEmaitza.Ezer));
        }

        [Test]
        public void Tiroek_EzDutePadarik_BainaBlokeatzenDira()
        {
            Blokeatu(1f);
            Assert.That(_d.Ebatzi(1.05f, 10f, 0f, false, out float b), Is.EqualTo(DefentsaEmaitza.Blokeatua));
            Assert.That(b, Is.EqualTo(KatanaDefentsaLogika.BlokeoBiderkatzailea));
        }

        [Test]
        public void EutsiEtengabe_GoardaHausten_DaEtaBerrizSakatuBehar()
        {
            Blokeatu(0f);
            float t = 1f;
            DefentsaEmaitza azkena = DefentsaEmaitza.Ezer;
            int kolpeak = 0;
            while (azkena != DefentsaEmaitza.Apurtua && kolpeak < 10)
            {
                _d.Eguneratu(t, true, true);
                azkena = _d.Ebatzi(t, 20f, 0f, true, out _);
                kolpeak++;
                t += 1.1f;
            }

            Assert.That(azkena, Is.EqualTo(DefentsaEmaitza.Apurtua));
            Assert.That(kolpeak, Is.EqualTo(3), "20 kalteko kolpeekin, hirugarrenak hausten du (44 kostua)");
            // Hautsita eta eutsita jarraituz: ez du blokeatzen, ezta denbora igarota ere (berriz sakatu behar).
            _d.Eguneratu(t + KatanaDefentsaLogika.ApurtutaDenbora + 0.1f, true, true);
            Assert.That(_d.Blokeatzen, Is.False);
            _d.Eguneratu(t + 2f, false, true);
            _d.Eguneratu(t + 2.1f, true, true);
            Assert.That(_d.Blokeatzen, Is.True);
        }

        [Test]
        public void Zapaltzea_EzDuParadarikEmaten()
        {
            Blokeatu(1f);
            _d.Eguneratu(1.1f, false, true);
            // Bigarren sakatzea lehenengotik ParadaBerrikarga baino lehen: kolpea leihoaren barruan iritsi arren, blokeo arrunta.
            float bigarrena = 1f + KatanaDefentsaLogika.ParadaBerrikarga - 0.1f;
            Blokeatu(bigarrena);
            Assert.That(_d.Ebatzi(bigarrena + 0.05f, 20f, 0f, true, out _), Is.EqualTo(DefentsaEmaitza.Blokeatua));
        }

        [Test]
        public void Egonkortasuna_KolperikGabe_Berreskuratzen_Da()
        {
            Blokeatu(0f);
            _d.Ebatzi(0.5f, 20f, 0f, true, out _);
            float ondoren = _d.Egonkortasuna;
            _d.Eguneratu(0.6f, false, true);
            _d.Eguneratu(0.5f + KatanaDefentsaLogika.BerreskuratzeAtzerapena - 0.1f, false, true);
            Assert.That(_d.Egonkortasuna, Is.EqualTo(ondoren).Within(0.01f));
            _d.Eguneratu(0.5f + KatanaDefentsaLogika.BerreskuratzeAtzerapena + 1f, false, true);
            Assert.That(_d.Egonkortasuna, Is.GreaterThan(ondoren + 20f));
        }

        [Test]
        public void EzinDuBlokeatu_ErasotzenDagoenean()
        {
            _d.Eguneratu(0f, true, false);
            Assert.That(_d.Blokeatzen, Is.False);
        }

        [Test]
        public void Kontraerasoa_PrestetikBakarrik_EtaKalteHandiagoa()
        {
            var k = new KatanaLogika();
            Assert.That(k.KontraerasoaAbiatu(0f), Is.False, "gordeta");
            k.Atera(0f);
            k.Eguneratu(KatanaLogika.AteraDenbora + 0.05f, false, false, false);
            Assert.That(k.KontraerasoaAbiatu(1f), Is.True);
            Assert.That(k.Urratsa, Is.EqualTo(KatanaLogika.KontraUrratsa));
            Assert.That(k.UnekoKaltea, Is.GreaterThan(KatanaLogika.Arinak[2].Kaltea));
            Assert.That(k.BlokeatuDaiteke, Is.False, "prestatzean ezin da blokeatu");
            float t = 1f;
            while (k.Egoera == KatanaEgoera.Erasotzen && t < 3f)
            {
                t += 1f / 60f;
                k.Eguneratu(t, false, false, false);
            }

            Assert.That(k.Egoera, Is.EqualTo(KatanaEgoera.Prest), "ez da egoera batean trabatuta geratzen");
        }

        [Test]
        public void Berpiztea_BabesLaburra()
        {
            var b = new BizitzaLogika(100f, 0.35f);
            b.KalteaHartu(150f, 0f);
            Assert.That(b.Bizirik, Is.False);
            b.Berrezarri(10f, 2f);
            Assert.That(b.KalteaHartu(20f, 11f), Is.EqualTo(KalteEmaitza.Ezikusia));
            Assert.That(b.KalteaHartu(20f, 12.1f), Is.EqualTo(KalteEmaitza.Hartua));
        }
    }
}
