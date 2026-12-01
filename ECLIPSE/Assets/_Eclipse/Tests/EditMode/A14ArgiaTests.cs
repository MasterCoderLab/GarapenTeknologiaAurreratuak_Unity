using Eclipse.Efektuak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A14.4: kasko-argiaren moduak eta modu automatikoaren histeresia eta atzerapena; inguruko argien ekarpena.</summary>
    public sealed class A14ArgiaTests
    {
        private const float Iluna = KaskoArgiLogika.PiztuAtalasea * 0.5f;
        private const float Argia = KaskoArgiLogika.ItzaliAtalasea * 2f;
        private const float Erdikoa = (KaskoArgiLogika.PiztuAtalasea + KaskoArgiLogika.ItzaliAtalasea) * 0.5f;

        private static void Denbora(KaskoArgiLogika l, float segundoak, float argitasuna)
        {
            for (float t = 0f; t < segundoak; t += 0.1f)
            {
                l.Eguneratu(0.1f, argitasuna);
            }
        }

        [Test]
        public void Automatikoa_HasieranIlunean_Piztuta_ArgianItzalita()
        {
            Assert.That(new KaskoArgiLogika(KaskoArgiModua.Automatikoa, Iluna).Piztuta, Is.True);
            Assert.That(new KaskoArgiLogika(KaskoArgiModua.Automatikoa, Argia).Piztuta, Is.False);
            Assert.That(KaskoArgiLogika.ItzaliAtalasea, Is.GreaterThan(KaskoArgiLogika.PiztuAtalasea), "atalase bereiziak (histeresia)");
        }

        [Test]
        public void Automatikoa_Atzerapenarekin_EtaHisteresiarekin()
        {
            var l = new KaskoArgiLogika(KaskoArgiModua.Automatikoa, Argia);
            Denbora(l, KaskoArgiLogika.PiztuAtzerapena * 0.6f, Iluna);
            Assert.That(l.Piztuta, Is.False, "atzerapena: ez berehala");
            Denbora(l, KaskoArgiLogika.PiztuAtzerapena, Iluna);
            Assert.That(l.Piztuta, Is.True, "ilunean pizten da");
            Denbora(l, 5f, Erdikoa);
            Assert.That(l.Piztuta, Is.True, "atalaseen artean ez da aldatzen");
            Denbora(l, KaskoArgiLogika.ItzaliAtzerapena * 0.6f, Argia);
            Assert.That(l.Piztuta, Is.True, "itzaltzeko atzerapena luzeagoa");
            Denbora(l, KaskoArgiLogika.ItzaliAtzerapena, Argia);
            Assert.That(l.Piztuta, Is.False);
        }

        [Test]
        public void Automatikoa_EzDuKeinurik_AtalasearenInguruan()
        {
            var l = new KaskoArgiLogika(KaskoArgiModua.Automatikoa, Argia);
            int aldaketak = 0;
            for (int i = 0; i < 200; i++)
            {
                // Atalase baten inguruan dardaraka (adib. argi bat keinuka): bataz bestekoa ilun, baina ez denbora nahikoan jarraian.
                float a = i % 4 < 2 ? KaskoArgiLogika.PiztuAtalasea * 0.9f : KaskoArgiLogika.PiztuAtalasea * 1.1f;
                aldaketak += l.Eguneratu(0.2f, a) ? 1 : 0;
            }

            Assert.That(aldaketak, Is.EqualTo(0));
        }

        [Test]
        public void Automatikoa_EskuzGainidatzi_ErabakiaAldatuArte()
        {
            var l = new KaskoArgiLogika(KaskoArgiModua.Automatikoa, Iluna);
            Assert.That(l.Sakatu(), Is.True);
            Assert.That(l.Piztuta, Is.False, "ilunean eskuz itzali");
            Denbora(l, 5f, Iluna);
            Assert.That(l.Piztuta, Is.False, "gainidazketa mantentzen da ilunean");
            Denbora(l, 3f, Argia);
            Assert.That(l.Gainidatzita, Is.False, "erabakia aldatu da (argia): gainidazketa kenduta");
            Denbora(l, 2f, Iluna);
            Assert.That(l.Piztuta, Is.True, "berriz ilunean: automatikoki pizten da");
        }

        [Test]
        public void Eskuzkoa_EtaItzalita()
        {
            var e = new KaskoArgiLogika(KaskoArgiModua.Eskuzkoa, Argia);
            Assert.That(e.Piztuta, Is.True, "A8–A13 bezala piztuta hasten da");
            Denbora(e, 5f, Argia);
            Assert.That(e.Piztuta, Is.True, "argitasunak ez du eraginik");
            Assert.That(e.Sakatu(), Is.True);
            Assert.That(e.Piztuta, Is.False);
            var i = new KaskoArgiLogika(KaskoArgiModua.Itzalita, Iluna);
            Assert.That(i.Piztuta, Is.False);
            Assert.That(i.Sakatu(), Is.False, "itzalitan teklak ez du pizten");
            Denbora(i, 5f, Iluna);
            Assert.That(i.Piztuta, Is.False);
        }

        [Test]
        public void ModuaAldatu_JokoanBertan()
        {
            var l = new KaskoArgiLogika(KaskoArgiModua.Eskuzkoa, Iluna);
            l.Sakatu();
            Assert.That(l.Piztuta, Is.False);
            l.ModuaEzarri(KaskoArgiModua.Automatikoa);
            Assert.That(l.Piztuta, Is.True, "automatikoan: uneko erabakia (iluna)");
            l.ModuaEzarri(KaskoArgiModua.Itzalita);
            Assert.That(l.Piztuta, Is.False);
            Assert.That(KaskoArgiLogika.Hurrengoa(KaskoArgiModua.Automatikoa, 1), Is.EqualTo(KaskoArgiModua.Eskuzkoa));
            Assert.That(KaskoArgiLogika.Hurrengoa(KaskoArgiModua.Itzalita, 1), Is.EqualTo(KaskoArgiModua.Automatikoa));
            Assert.That(KaskoArgiLogika.Hurrengoa(KaskoArgiModua.Automatikoa, -1), Is.EqualTo(KaskoArgiModua.Itzalita));
            Assert.That(KaskoArgiLogika.Izena(KaskoArgiModua.Automatikoa), Is.EqualTo("AUTOMATIKOA"));
        }

        [Test]
        public void Ekarpena_KonoaEtaIrismena()
        {
            var o = new GameObject("A14_ArgiProba");
            try
            {
                Light a = o.AddComponent<Light>();
                a.type = LightType.Spot;
                a.range = 10f;
                a.spotAngle = 60f;
                a.innerSpotAngle = 30f;
                a.intensity = 2f;
                a.shadows = LightShadows.None;
                o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                float aurrean = InguruArgitasuna.Ekarpena(a, new Vector3(0f, 0f, 3f));
                float urrunago = InguruArgitasuna.Ekarpena(a, new Vector3(0f, 0f, 6f));
                float alboan = InguruArgitasuna.Ekarpena(a, new Vector3(3f, 0f, 0.5f));
                float kanpoan = InguruArgitasuna.Ekarpena(a, new Vector3(0f, 0f, 11f));
                Assert.That(aurrean, Is.GreaterThan(urrunago));
                Assert.That(urrunago, Is.GreaterThan(0f));
                Assert.That(alboan, Is.EqualTo(0f), "konotik kanpo");
                Assert.That(kanpoan, Is.EqualTo(0f), "irismenetik kanpo");
            }
            finally
            {
                Object.DestroyImmediate(o);
            }
        }

        [Test]
        public void Cookie_Profila_ErdianDistiratsu_ErtzeanZero()
        {
            Assert.That(EditorTresnakProfila(0f), Is.GreaterThan(0.95f));
            Assert.That(EditorTresnakProfila(0.5f), Is.InRange(0.25f, 0.75f));
            Assert.That(EditorTresnakProfila(0.99f), Is.LessThan(0.02f));
            Assert.That(EditorTresnakProfila(1.2f), Is.EqualTo(0f));
        }

        /// <summary>Cookie-aren profila Editor muntaian dago (testek Runtime bakarrik dute): Resources-eko testura irakurri.</summary>
        private static float EditorTresnakProfila(float r)
        {
            Texture2D t = Resources.Load<Texture2D>(JokalariArgia.CookieBidea);
            Assert.IsNotNull(t, "cookie-a Resources-en");
            if (r >= 1f)
            {
                return 0f;
            }

            int x = Mathf.Clamp(Mathf.RoundToInt((0.5f + r * 0.5f) * (t.width - 1)), 0, t.width - 1);
            int y = t.height / 2;
            RenderTexture rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            try
            {
                Graphics.Blit(t, rt);
                RenderTexture aurrekoa = RenderTexture.active;
                RenderTexture.active = rt;
                var irakurri = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
                irakurri.ReadPixels(new Rect(x, y, 1, 1), 0, 0);
                irakurri.Apply();
                RenderTexture.active = aurrekoa;
                Color c = irakurri.GetPixel(0, 0);
                Object.DestroyImmediate(irakurri);
                return Mathf.Max(c.r, c.a);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
