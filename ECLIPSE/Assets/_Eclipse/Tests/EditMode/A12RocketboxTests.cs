using System;
using Eclipse.Npc;
using NUnit.Framework;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A12.11: Rocketbox pertsonaien arauak (RocketboxLogika): slot-motak, submesh-ordena, normal-mapen konbentzioa eta bi aldeko geometria.</summary>
    public class A12RocketboxTests
    {
        [Test]
        public void Slot_Motak_Ez_Dira_Berdinak()
        {
            Assert.That(RocketboxLogika.Mota("m154_body"), Is.EqualTo(RocketboxLogika.SlotMota.Opakua));
            Assert.That(RocketboxLogika.Mota("f101_helmet"), Is.EqualTo(RocketboxLogika.SlotMota.Opakua));
            Assert.That(RocketboxLogika.Mota("m154_opacity"), Is.EqualTo(RocketboxLogika.SlotMota.Ilea));
            Assert.That(RocketboxLogika.Mota("f015_glasses_opacity"), Is.EqualTo(RocketboxLogika.SlotMota.Betaurrekoak));
            Assert.That(RocketboxLogika.Mota("m111_opacity"), Is.EqualTo(RocketboxLogika.SlotMota.Bisera), "Construction_Male_01: bisera, ez ilea");
            Assert.That(RocketboxLogika.Mota(null), Is.EqualTo(RocketboxLogika.SlotMota.Opakua));
            Assert.That(RocketboxLogika.Ezkutatua("m153_stetoskop"), Is.True, "irakasleak ez du esteteskopiorik");
            Assert.That(RocketboxLogika.Ezkutatua("f153_stetoskop"), Is.False, "Olano zientzialariak bai");
        }

        [Test]
        public void Ilea_Azken_Submesha_Da()
        {
            // Medical_Female_02 (Unity-ren ordena): head, opacity, body, stetoskop.
            var motak = new[] { RocketboxLogika.SlotMota.Opakua, RocketboxLogika.SlotMota.Ilea, RocketboxLogika.SlotMota.Opakua, RocketboxLogika.SlotMota.Opakua };
            Assert.That(RocketboxLogika.Ordena(motak), Is.EqualTo(new[] { 0, 2, 3, 1 }));
            // Business_Female_02: ilea, betaurrekoak, gorputza → gorputza, betaurrekoak, ilea.
            var bf = new[] { RocketboxLogika.SlotMota.Ilea, RocketboxLogika.SlotMota.Betaurrekoak, RocketboxLogika.SlotMota.Opakua };
            Assert.That(RocketboxLogika.Ordena(bf), Is.EqualTo(new[] { 2, 1, 0 }));
        }

        [Test]
        public void Normal_Konbentzioa_Detektatzen_Da()
        {
            const int n = 96;
            var h = new double[n * n];
            var rnd = new Random(3);
            for (int k = 0; k < 40; k++)
            {
                double cx = rnd.NextDouble() * n, cy = rnd.NextDouble() * n, r = 3 + rnd.NextDouble() * 9, a = rnd.NextDouble() * 4 - 2;
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        h[y * n + x] += a * Math.Exp(-((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (r * r));
                    }
                }
            }

            float[] Kanala(bool berdea, bool directx)
            {
                var c = new float[n * n];
                for (int y = 1; y < n - 1; y++)
                {
                    for (int x = 1; x < n - 1; x++)
                    {
                        double dhdx = (h[y * n + x + 1] - h[y * n + x - 1]) / 2;
                        double dhdErrenkada = (h[(y + 1) * n + x] - h[(y - 1) * n + x]) / 2;
                        // OpenGL: G = -dh/dv, v gora (errenkadak behera) → G = +dh/dErrenkada. DirectX: alderantziz.
                        double v = berdea ? (directx ? -dhdErrenkada : dhdErrenkada) : -dhdx;
                        c[y * n + x] = (float)(v / Math.Sqrt(1 + dhdx * dhdx + dhdErrenkada * dhdErrenkada));
                    }
                }

                return c;
            }

            float gl = RocketboxLogika.NormalKorrelazioa(Kanala(false, false), Kanala(true, false), n, n);
            float dx = RocketboxLogika.NormalKorrelazioa(Kanala(false, true), Kanala(true, true), n, n);
            Assert.That(gl, Is.LessThan(-0.5f), "OpenGL");
            Assert.That(dx, Is.GreaterThan(0.5f), "DirectX");
            Assert.That(RocketboxLogika.DirectXDa(dx), Is.True);
            Assert.That(RocketboxLogika.DirectXDa(gl), Is.False);
        }

        [Test]
        public void Ilea_Ez_Da_Bikoizten_Normalak_Kanporantz()
        {
            Assert.That(RocketboxLogika.BiAldekoa(RocketboxLogika.SlotMota.Ilea), Is.False);
            Assert.That(RocketboxLogika.BiAldekoa(RocketboxLogika.SlotMota.Betaurrekoak), Is.True);
            Assert.That(RocketboxLogika.BiAldekoa(RocketboxLogika.SlotMota.Bisera), Is.True);
            Assert.That(RocketboxLogika.BiAldekoa(RocketboxLogika.SlotMota.Opakua), Is.False);
            var erdia = new UnityEngine.Vector3(0f, 1.7f, 0f);
            var p = new UnityEngine.Vector3(0f, 1.8f, 0.05f);
            Assert.That(RocketboxLogika.KanporantzNormala(UnityEngine.Vector3.down, p, erdia), Is.EqualTo(UnityEngine.Vector3.up), "barrurantz → kanporantz");
            Assert.That(RocketboxLogika.KanporantzNormala(UnityEngine.Vector3.up, p, erdia), Is.EqualTo(UnityEngine.Vector3.up), "kanporantz → berdin");
        }

        [Test]
        public void Bi_Aldeko_Geometria()
        {
            // Bi triangelu erpin partekatuekin (0-1-2, 2-1-3); 10 erpin lehendik.
            (int[] jatorriak, int[] tri) = RocketboxLogika.AldeBikoa(new[] { 0, 1, 2, 2, 1, 3 }, 10);
            Assert.That(jatorriak, Is.EqualTo(new[] { 0, 2, 1, 3 }), "erpin bakoitza behin bikoiztuta");
            Assert.That(tri, Is.EqualTo(new[] { 0, 1, 2, 2, 1, 3, 10, 11, 12, 11, 13, 12 }), "jatorrizkoak + alderantzizko biraketa");
        }
    }
}
