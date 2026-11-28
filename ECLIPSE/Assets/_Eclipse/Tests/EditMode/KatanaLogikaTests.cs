using System.Collections.Generic;
using Eclipse.Borroka;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A11: katanaren logika (konboa, karga, kolpe bakarra, arkua). Sarrera fotogramaka simulatzen da (60 fps).</summary>
    public class KatanaLogikaTests
    {
        private const float Dt = 1f / 60f;
        private KatanaLogika _k;
        private float _t;
        private bool _sakatuta;
        private readonly List<int> _erasoak = new List<int>();
        private int _aktiboak;

        [SetUp]
        public void Hasi()
        {
            _k = new KatanaLogika();
            _t = 0f;
            _sakatuta = false;
            _erasoak.Clear();
            _aktiboak = 0;
            _k.ErasoaHasi += u => _erasoak.Add(u);
            _k.AktiboaHasi += () => _aktiboak++;
            Assert.That(_k.Atera(_t), Is.True);
            Itxaron(KatanaLogika.AteraDenbora + 0.05f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Prest));
        }

        /// <summary>Denbora igaro botoiaren egoera berean.</summary>
        private void Itxaron(float segundoak)
        {
            for (float s = 0f; s < segundoak; s += Dt)
            {
                _t += Dt;
                _k.Eguneratu(_t, false, _sakatuta, false);
            }
        }

        private void Sakatu()
        {
            _t += Dt;
            _sakatuta = true;
            _k.Eguneratu(_t, true, true, false);
        }

        private void Askatu()
        {
            _t += Dt;
            _sakatuta = false;
            _k.Eguneratu(_t, false, false, true);
        }

        private void Ukitu()
        {
            Sakatu();
            Itxaron(0.06f);
            Askatu();
        }

        [Test]
        public void Ukitua_ErasoArinaAbiatzenDu()
        {
            Ukitu();
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Erasotzen));
            Assert.That(_k.Urratsa, Is.EqualTo(0));
            Assert.That(_k.Fasea, Is.EqualTo(ErasoFasea.Prestatzea));
            Assert.That(_k.UnekoKaltea, Is.EqualTo(KatanaLogika.Arinak[0].Kaltea));
        }

        [Test]
        public void FaseakDenborarekin_EtaPrestEraBueltatu()
        {
            Ukitu();
            ErasoDef d = KatanaLogika.Arinak[0];
            Itxaron(d.Prestatzea + 0.02f);
            Assert.That(_k.Fasea, Is.EqualTo(ErasoFasea.Aktiboa));
            Assert.That(_aktiboak, Is.EqualTo(1));
            Assert.That(_k.AurrerapenAbiadura, Is.GreaterThan(0f));
            Itxaron(d.Aktiboa);
            Assert.That(_k.Fasea, Is.EqualTo(ErasoFasea.Berreskuratzea));
            Assert.That(_k.AurrerapenAbiadura, Is.EqualTo(0f));
            Itxaron(d.Berreskuratzea + 0.05f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Prest));
            Assert.That(_k.Urratsa, Is.EqualTo(-1));
        }

        [Test]
        public void HiruUkitu_KonboOsoa()
        {
            Ukitu();
            Itxaron(0.1f);
            Ukitu();                         // bufferra: lehenaren berreskuratzea hastean bigarrena
            Itxaron(0.3f);
            Assert.That(_k.Urratsa, Is.EqualTo(1));
            Ukitu();
            Itxaron(0.35f);
            Assert.That(_k.Urratsa, Is.EqualTo(2));
            Assert.That(_erasoak, Is.EqualTo(new[] { 0, 1, 2 }));
            Itxaron(1.2f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Prest));
            Assert.That(_erasoak.Count, Is.EqualTo(3), "laugarren erasorik ez sarrerarik gabe");
        }

        [Test]
        public void KonboTartean_UkiturikEz_KonboaAmaitzen()
        {
            Ukitu();
            Itxaron(1.0f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Prest));
            Ukitu();
            Assert.That(_k.Urratsa, Is.EqualTo(0), "denbora pasa ondoren konboa hasieratik");
        }

        [Test]
        public void Eutsi_KargaEtaErasoAstuna()
        {
            Sakatu();
            Itxaron(KatanaLogika.KargaAtalasea + 0.02f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Kargatzen));
            Itxaron(0.5f);
            Assert.That(_k.Karga, Is.EqualTo(0.5f).Within(0.06f));
            Askatu();
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Erasotzen));
            Assert.That(_k.Urratsa, Is.EqualTo(3));
            Assert.That(_k.UnekoKaltea, Is.EqualTo(KatanaLogika.Astuna.Kaltea + 0.5f * KatanaLogika.KargaKalteGehigarria).Within(3f));
        }

        [Test]
        public void KargaLuzeegia_BerezAskatzen()
        {
            Sakatu();
            Itxaron(KatanaLogika.KargaAtalasea + KatanaLogika.KargaGehienez + KatanaLogika.KargaEutsiGehienez + 0.1f);
            Assert.That(_k.Urratsa, Is.EqualTo(3));
            Assert.That(_k.Karga, Is.EqualTo(1f));
        }

        [Test]
        public void KonboarenErdianEutsi_AmaieraAstuna()
        {
            Ukitu();
            Itxaron(0.05f);
            Sakatu();
            Itxaron(KatanaLogika.KargaAtalasea + 0.4f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Kargatzen));
            Askatu();
            Assert.That(_k.Urratsa, Is.EqualTo(3));
            Assert.That(_erasoak, Is.EqualTo(new[] { 0, 3 }));
        }

        [Test]
        public void KolpeaBehinBakarrikErasoBakoitzean()
        {
            Assert.That(_k.KolpeaOnartu(7), Is.False, "erasorik gabe");
            Ukitu();
            Assert.That(_k.KolpeaOnartu(7), Is.False, "prestatzean ez");
            Itxaron(KatanaLogika.Arinak[0].Prestatzea + 0.02f);
            Assert.That(_k.KolpeaOnartu(7), Is.True);
            Assert.That(_k.KolpeaOnartu(7), Is.False, "bigarren aldiz ez");
            Assert.That(_k.KolpeaOnartu(8), Is.True, "beste helburu bat bai");
            Ukitu();
            Itxaron(0.5f);
            Assert.That(_k.Urratsa, Is.EqualTo(1));
            Assert.That(_k.Fasea, Is.EqualTo(ErasoFasea.Aktiboa).Or.EqualTo(ErasoFasea.Berreskuratzea));
        }

        [Test]
        public void KolpeaBerriroBigarrenErasoan()
        {
            Ukitu();
            Itxaron(KatanaLogika.Arinak[0].Prestatzea + 0.02f);
            Assert.That(_k.KolpeaOnartu(3), Is.True);
            Ukitu();
            Itxaron(KatanaLogika.Arinak[1].Prestatzea + 0.06f); // fotograma bateko tartea (koma mugikorra)
            Assert.That(_k.Urratsa, Is.EqualTo(1));
            Assert.That(_k.Fasea, Is.EqualTo(ErasoFasea.Aktiboa));
            Assert.That(_k.KolpeaOnartu(3), Is.True, "eraso berrian helburu bera berriro jo daiteke");
        }

        [Test]
        public void Gorde_ErasoaEzeztatuEtaGordetzen()
        {
            Ukitu();
            Assert.That(_k.Gorde(_t), Is.True);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Gordetzen));
            Assert.That(_k.Urratsa, Is.EqualTo(-1));
            Itxaron(KatanaLogika.GordeDenbora + 0.05f);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Gordeta));
            Ukitu();
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Gordeta), "gordeta ez du erasotzen");
        }

        [Test]
        public void AteratzeanSakatu_AteraOndorenErasotzen()
        {
            _k.Gorde(_t);
            Itxaron(KatanaLogika.GordeDenbora + 0.05f);
            _k.Atera(_t);
            Ukitu();
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Ateratzen));
            Itxaron(KatanaLogika.AteraDenbora);
            Assert.That(_k.Egoera, Is.EqualTo(KatanaEgoera.Erasotzen));
        }

        [Test]
        public void Mugimendua_ErasoanMotelago()
        {
            Assert.That(_k.MugimenduBiderkatzailea, Is.EqualTo(1f));
            Ukitu();
            Assert.That(_k.MugimenduBiderkatzailea, Is.LessThan(0.5f));
        }

        [Test]
        public void Arkua_AurreanBai_AtzeanEz_UrrunEz_AltueraEz()
        {
            Vector3 j = new Vector3(10f, 0f, 10f);
            Vector3 aurrera = Vector3.forward;
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(0.3f, 1f, 1.5f), 2.1f, 120f), Is.True);
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(0f, 1f, -1.5f), 2.1f, 120f), Is.False);
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(0f, 1f, 2.5f), 2.1f, 120f), Is.False);
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(1.5f, 0f, 0.6f), 2.1f, 120f), Is.False, "70° alboan");
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(0f, 2.5f, 1f), 2.1f, 120f), Is.False, "goiegi");
            Assert.That(KatanaLogika.ArkuanDago(j, aurrera, j + new Vector3(0.1f, 1f, -0.2f), 2.1f, 120f), Is.True, "gorputzaren barruan");
        }
    }
}
