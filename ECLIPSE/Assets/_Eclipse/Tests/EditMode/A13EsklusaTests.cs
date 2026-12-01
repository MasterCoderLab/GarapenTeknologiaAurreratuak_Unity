using Eclipse.Misioak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A13.2: esklusaren logika (ateen sekuentzia, barruan, pose-transferentzia) eta trantsizioen datuen koherentzia.</summary>
    public sealed class A13EsklusaTests
    {
        [Test]
        public void Faseak_Ordena_MihiakBarraOrriak()
        {
            (float m0, float b0, float o0) = EsklusaLogika.Faseak(0f);
            Assert.AreEqual(0f, m0);
            Assert.AreEqual(0f, b0);
            Assert.AreEqual(0f, o0);
            (float m1, float b1, float o1) = EsklusaLogika.Faseak(0.2f);
            Assert.AreEqual(1f, m1, 1e-5f, "mihiak lehenik");
            Assert.Less(o1, 0.01f, "orriak oraindik geldi");
            (float m2, float b2, float o2) = EsklusaLogika.Faseak(1f);
            Assert.AreEqual(1f, b2, 1e-5f);
            Assert.AreEqual(1f, o2, 1e-5f);
            float aurrekoa = 0f;
            for (float a = 0f; a <= 1f; a += 0.05f)
            {
                float o = EsklusaLogika.Faseak(a).orriak;
                Assert.GreaterOrEqual(o, aurrekoa - 1e-6f, "monotonoa");
                aurrekoa = o;
            }
        }

        [Test]
        public void Barruan_Ganbera_EtaAteetatikKanpo()
        {
            Assert.IsTrue(EsklusaLogika.Barruan(new Vector3(0f, 0f, 0f)));
            Assert.IsFalse(EsklusaLogika.Barruan(new Vector3(0f, 0f, -2.0f)), "atzeko atearen ondoan oraindik ez");
            Assert.IsFalse(EsklusaLogika.Barruan(new Vector3(2.5f, 0f, 0f)));
            Assert.IsTrue(EsklusaLogika.AtzekoAtetikKanpo(new Vector3(0f, 0f, -2.6f)));
            Assert.IsTrue(EsklusaLogika.AurrekoAtetikKanpo(new Vector3(0f, 0f, 3.0f)));
        }

        [Test]
        public void PoseaTransferitu_PosizioEtaYawBerdinak_GanberaraMugatua()
        {
            (Vector3 p, float yaw) = EsklusaLogika.PoseaTransferitu(new Vector3(0.4f, 0f, 1.0f), 25f, new Vector3(10f, 0f, 20f), 90f);
            Assert.AreEqual(11f, p.x, 1e-4f, "+Z lokala → +X mundua (yaw 90)");
            Assert.AreEqual(19.6f, p.z, 1e-4f);
            Assert.AreEqual(115f, yaw, 1e-4f);
            (Vector3 m, _) = EsklusaLogika.PoseaTransferitu(new Vector3(3f, 0f, 9f), 0f, Vector3.zero, 0f);
            Assert.LessOrEqual(Mathf.Abs(m.x), EsklusaLogika.BarneZabalera * 0.5f, "hormetatik kanpo ez");
            Assert.LessOrEqual(Mathf.Abs(m.z), EsklusaLogika.BarneLuzera * 0.5f, "ateetatik kanpo ez");
        }

        [Test]
        public void Trantsizioak_IrteeraEtaSarreraBikoteak_Koherenteak()
        {
            foreach ((string irteeraEszena, string sarreraEszena) in new[] { (MisioTrantsizioak.M1, MisioTrantsizioak.M2), (MisioTrantsizioak.M2, MisioTrantsizioak.M3) })
            {
                EsklusaKokapena irt = MisioTrantsizioak.Irteera(irteeraEszena);
                EsklusaKokapena sar = MisioTrantsizioak.Sarrera(sarreraEszena);
                Assert.IsNotNull(irt, irteeraEszena);
                Assert.IsNotNull(sar, sarreraEszena);
                Assert.AreEqual(irt.Kodea, sar.Kodea, "esklusa bera bi aldeetan");
                Assert.AreEqual(irt.AtzekoSektorea, sar.AtzekoSektorea);
                Assert.AreEqual(irt.AurrekoSektorea, sar.AurrekoSektorea);
                Assert.AreEqual(irt.Yaw, sar.Yaw, 1e-4f, "bidaiaren norabide bera: HypJo-ren orientazio koherentea");
            }

            Assert.IsNull(MisioTrantsizioak.Irteera(MisioTrantsizioak.M3), "M3-ko amaierako irteera (ontzia) ez da aldatzen");
            Assert.IsNull(MisioTrantsizioak.Sarrera(MisioTrantsizioak.M1));
        }

        [Test]
        public void Trantsizioak_HormarenKontra_Neurketekin()
        {
            // Hormen barne-aurpegiak (A13Neurketa, 29/11): M1 ekialdea 93,58; M2 mendebaldea 0,17 eta ekialdea 89,83; M3 mendebaldea 0,17.
            Assert.AreEqual(93.58f, MisioTrantsizioak.Irteera(MisioTrantsizioak.M1).Jatorria.x + EsklusaLogika.HormaraDistantzia, 0.05f);
            Assert.AreEqual(89.83f, MisioTrantsizioak.Irteera(MisioTrantsizioak.M2).Jatorria.x + EsklusaLogika.HormaraDistantzia, 0.05f);
            Assert.AreEqual(0.17f, MisioTrantsizioak.Sarrera(MisioTrantsizioak.M2).Jatorria.x - EsklusaLogika.HormaraDistantzia, 0.05f);
            Assert.AreEqual(0.17f, MisioTrantsizioak.Sarrera(MisioTrantsizioak.M3).Jatorria.x - EsklusaLogika.HormaraDistantzia, 0.05f);
        }

        [Test]
        public void SektoreIzenLaburrak()
        {
            Assert.AreEqual("ENERGIA", Esklusa.Laburra("2. SEKTOREA · ENERGIA"));
            Assert.AreEqual("LABORATEGIA", Esklusa.Laburra("LABORATEGIA"));
            Assert.AreEqual(string.Empty, Esklusa.Laburra(null));
        }
    }
}
