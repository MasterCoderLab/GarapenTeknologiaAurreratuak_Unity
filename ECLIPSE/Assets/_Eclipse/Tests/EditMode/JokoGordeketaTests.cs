using System.IO;
using Eclipse.Jokoa;
using NUnit.Framework;

namespace Eclipse.Tests
{
    public sealed class JokoGordeketaTests
    {
        private string _karpeta;

        [SetUp]
        public void Prestatu()
        {
            _karpeta = Path.Combine(Path.GetTempPath(), "eclipse_gordeketa_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_karpeta);
        }

        [TearDown]
        public void Garbitu()
        {
            if (Directory.Exists(_karpeta))
            {
                Directory.Delete(_karpeta, true);
            }
        }

        [Test]
        public void Gorde_EtaKargatu_Berdin()
        {
            var d = new GordetzeDatuak { Eszena = "Mision02_Energia", Beteak = new[] { "fusibleak1" }, Bizitza = 64f, Kargadorea = 3, Erreserba = 40 };
            Assert.That(JokoGordeketa.Gorde(d, _karpeta), Is.True);
            GordetzeDatuak k = JokoGordeketa.Kargatu(_karpeta);
            Assert.That(k, Is.Not.Null);
            Assert.That(k.Eszena, Is.EqualTo("Mision02_Energia"));
            Assert.That(k.Beteak, Is.EqualTo(new[] { "fusibleak1" }));
            Assert.That(k.Bizitza, Is.EqualTo(64f));
            Assert.That(k.Kargadorea, Is.EqualTo(3));
            Assert.That(k.Erreserba, Is.EqualTo(40));
        }

        [Test]
        public void A9_Fusila_Nukleoak_EtaPartidaOsatua_Iraun()
        {
            var d = new GordetzeDatuak
            {
                Eszena = "Mision03_Erreaktorea", Amaituta = true, FusilaDu = true, FusilKargadorea = 17, FusilErreserba = 40, Arma = 1,
                Nukleoak = new[] { "Mision01_Laborategia/Din_Bilduma_00" }, NukleoEszenak = new[] { "Mision01_Laborategia" }, NukleoGuztirak = new[] { 5 },
            };
            Assert.That(JokoGordeketa.Gorde(d, _karpeta), Is.True);
            GordetzeDatuak k = JokoGordeketa.Kargatu(_karpeta);
            Assert.That(k, Is.Not.Null);
            Assert.That(k.Amaituta, Is.True);
            Assert.That(k.FusilaDu, Is.True);
            Assert.That(k.FusilKargadorea, Is.EqualTo(17));
            Assert.That(k.FusilErreserba, Is.EqualTo(40));
            Assert.That(k.Arma, Is.EqualTo(1));
            Assert.That(k.Nukleoak, Is.EqualTo(new[] { "Mision01_Laborategia/Din_Bilduma_00" }));
            Assert.That(k.NukleoEszenak, Is.EqualTo(new[] { "Mision01_Laborategia" }));
            Assert.That(k.NukleoGuztirak, Is.EqualTo(new[] { 5 }));
        }

        [Test]
        public void Hondatua_EzDa_Kargatzen_EtaBaztertzenDa()
        {
            JokoGordeketa.Gorde(new GordetzeDatuak { Eszena = "Mision01_Laborategia" }, _karpeta);
            string bidea = JokoGordeketa.Bidea(_karpeta);
            File.WriteAllText(bidea, File.ReadAllText(bidea).Replace("Mision01", "Mision03"));
            Assert.That(JokoGordeketa.Kargatu(_karpeta), Is.Null, "kontrol-batura ez dator bat");
            Assert.That(File.Exists(bidea), Is.False);
            Assert.That(File.Exists(bidea + ".hondatua"), Is.True);
            File.WriteAllText(bidea, "{ez da json");
            Assert.That(JokoGordeketa.Kargatu(_karpeta), Is.Null, "JSON hautsia");
        }

        [Test]
        public void Gainidatzi_EtaEzabatu()
        {
            JokoGordeketa.Gorde(new GordetzeDatuak { Eszena = "Mision01_Laborategia" }, _karpeta);
            JokoGordeketa.Gorde(new GordetzeDatuak { Eszena = "Mision03_Erreaktorea" }, _karpeta);
            Assert.That(JokoGordeketa.Kargatu(_karpeta).Eszena, Is.EqualTo("Mision03_Erreaktorea"));
            Assert.That(File.Exists(JokoGordeketa.Bidea(_karpeta) + ".tmp"), Is.False, "aldi baterakoa ez da geratzen");
            JokoGordeketa.Ezabatu(_karpeta);
            Assert.That(JokoGordeketa.Badago(_karpeta), Is.False);
        }

        [Test]
        public void Eszenarik_Gabe_EzDa_Gordetzen()
        {
            Assert.That(JokoGordeketa.Gorde(new GordetzeDatuak(), _karpeta), Is.False);
            Assert.That(JokoGordeketa.Badago(_karpeta), Is.False);
        }

        // QA isolamendua (Editorean bakarrik): proba automatikoek ez dute erabiltzailearen partida ukitzen.

        /// <summary>Aurreko gakoa itzuli (batch saioarena barne): testek ez dute inoiz saio baten isolamendua kentzen.</summary>
        private static void GakoaBerrezarri(string aurrekoa)
        {
            if (string.IsNullOrEmpty(aurrekoa))
            {
                UnityEditor.SessionState.EraseString(JokoGordeketa.QaKarpetaGakoa);
            }
            else
            {
                UnityEditor.SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, aurrekoa);
            }
        }

        [Test]
        public void QaKarpeta_GakoarekinBideaQaKarpetan_GabeBenetakoan()
        {
            string aurrekoa = UnityEditor.SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);
            string qa = Path.Combine(_karpeta, "qa");
            UnityEditor.SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, qa);
            try
            {
                Assert.That(JokoGordeketa.Bidea(), Is.EqualTo(Path.Combine(qa, JokoGordeketa.FitxategiIzena)));
                Assert.That(JokoGordeketa.Bidea(_karpeta), Is.EqualTo(Path.Combine(_karpeta, JokoGordeketa.FitxategiIzena)), "karpeta esplizitua lehenesten da");
            }
            finally
            {
                GakoaBerrezarri(aurrekoa);
            }

            // Gakorik gabe, Editorean: benetakoa (logika hutsa, saio aktibo baten gakoa ukitu gabe).
            string benetakoa = UnityEngine.Application.persistentDataPath;
            Assert.That(JokoGordeketa.KarpetaAukeratu(string.Empty, false, benetakoa), Is.EqualTo(benetakoa));
        }

        [Test]
        public void QaKarpeta_GordeEtaEzabatu_EzDuBenetakoaUkitzen()
        {
            string benetakoa = JokoGordeketa.Bidea(UnityEngine.Application.persistentDataPath);
            string aurretik = File.Exists(benetakoa) ? System.Convert.ToBase64String(File.ReadAllBytes(benetakoa)) : null;
            string aurrekoa = UnityEditor.SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);
            string qa = Path.Combine(_karpeta, "qa");
            Directory.CreateDirectory(qa);
            UnityEditor.SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, qa);
            try
            {
                // Babesa: bidea QA karpetan ez badago, ez gorde ez ezabatu (bestela erabiltzailearen partida arriskuan legoke).
                Assume.That(JokoGordeketa.Bidea(), Does.StartWith(qa));
                Assert.That(JokoGordeketa.Gorde(new GordetzeDatuak { Eszena = "Mision01_Laborategia", Bizitza = 100f, Kargadorea = 8, Erreserba = 24 }), Is.True);
                Assert.That(File.Exists(Path.Combine(qa, JokoGordeketa.FitxategiIzena)), Is.True);
                JokoGordeketa.Ezabatu();
                Assert.That(File.Exists(Path.Combine(qa, JokoGordeketa.FitxategiIzena)), Is.False);
            }
            finally
            {
                GakoaBerrezarri(aurrekoa);
            }

            string ondoren = File.Exists(benetakoa) ? System.Convert.ToBase64String(File.ReadAllBytes(benetakoa)) : null;
            Assert.That(ondoren, Is.EqualTo(aurretik), "erabiltzailearen partida aldatu da");
        }

        [Test]
        public void KarpetaAukeratu_QaLehenesten_BatchQaGabeBlokeatuta()
        {
            Assert.That(JokoGordeketa.KarpetaAukeratu("/qa", true, "/benetakoa"), Is.EqualTo("/qa"));
            Assert.That(JokoGordeketa.KarpetaAukeratu("/qa", false, "/benetakoa"), Is.EqualTo("/qa"));
            Assert.That(JokoGordeketa.KarpetaAukeratu(string.Empty, false, "/benetakoa"), Is.EqualTo("/benetakoa"));
            Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.KarpetaAukeratu(string.Empty, true, "/benetakoa"));
            Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.KarpetaAukeratu(null, true, "/benetakoa"));
        }

        // Batch moduan bakarrik (unity_batch.sh / -runTests); Editore irekian "Inconclusive".

        [Test]
        public void Batch_SaioaAutomatikoa_GordeketaQaKarpetan()
        {
            Assume.That(UnityEngine.Application.isBatchMode, "batch moduan bakarrik");
            string qa = UnityEditor.SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);
            Assert.That(qa, Is.Not.Empty, "QaSaioa-k batch saioa hasieratu behar zuen ([InitializeOnLoad])");
            Assert.That(JokoGordeketa.Bidea(), Does.StartWith(qa));
            Assert.That(Path.GetFullPath(qa), Does.Not.StartWith(Path.GetFullPath(UnityEngine.Application.persistentDataPath)));
        }

        [Test]
        public void Batch_IsolamendurikGabe_GordeketaBlokeatuta()
        {
            Assume.That(UnityEngine.Application.isBatchMode, "batch moduan bakarrik");
            string benetakoa = JokoGordeketa.Bidea(UnityEngine.Application.persistentDataPath);
            string aurretik = File.Exists(benetakoa) ? System.Convert.ToBase64String(File.ReadAllBytes(benetakoa)) : null;
            string aurrekoa = UnityEditor.SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);
            UnityEditor.SessionState.EraseString(JokoGordeketa.QaKarpetaGakoa);
            try
            {
                // Lehenik bidea bera: blokeatuta ez badago, Assert-ak testa gelditzen du eta ez da ezer idazten.
                Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.Bidea());
                Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.Gorde(new GordetzeDatuak { Eszena = "Mision01_Laborategia" }));
                Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.Ezabatu());
                Assert.Throws<System.InvalidOperationException>(() => JokoGordeketa.Kargatu());
            }
            finally
            {
                GakoaBerrezarri(aurrekoa);
            }

            string ondoren = File.Exists(benetakoa) ? System.Convert.ToBase64String(File.ReadAllBytes(benetakoa)) : null;
            Assert.That(ondoren, Is.EqualTo(aurretik), "erabiltzailearen partida aldatu da");
        }
    }
}
