using Eclipse.Efektuak;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>A12.12: pertsonaien argiztapen lokalizatuaren logika (geruza, ertz-argiaren norabidea, elkarrizketa-argiaren kokapena).</summary>
    public sealed class A12ArgiaTests
    {
        [Test]
        public void Geruza_Gehitzen_Da_Besteak_Mantenduz()
        {
            Assert.That(PertsonaiArgiak.Geruza, Is.EqualTo(2u), "Light Layer 1");
            Assert.That(PertsonaiArgiak.MaskaraGehitu(1u), Is.EqualTo(3u), "Default mantentzen da: inguruneko argiek ere argitzen dute");
            Assert.That(PertsonaiArgiak.MaskaraGehitu(3u), Is.EqualTo(3u), "idenpotentea");
            Assert.That(PertsonaiArgiak.MaskaraGehitu(0x81u), Is.EqualTo(0x83u));
        }

        [Test]
        public void Argia_Pertsonaiak_Bakarrik_URP_Datuetan()
        {
            var g = new GameObject("argia");
            try
            {
                var l = g.AddComponent<Light>();
                PertsonaiArgiak.PertsonaiakBakarrik(l);
                Assert.That(l.renderingLayerMask, Is.EqualTo((int)PertsonaiArgiak.Geruza));
                // URP-k hau irakurtzen du runtime-n (A12.12: Light.renderingLayerMask bakarrik ezarrita lurra ere argitzen zen).
                Assert.That(PertsonaiArgiak.UrpGeruzak(l), Is.EqualTo(PertsonaiArgiak.Geruza));
            }
            finally
            {
                Object.DestroyImmediate(g);
            }
        }

        [Test]
        public void Markatu_Errendatzaileak_Bakarrik()
        {
            var g = new GameObject("proba");
            try
            {
                var umea = GameObject.CreatePrimitive(PrimitiveType.Cube);
                umea.transform.SetParent(g.transform);
                Assert.That(PertsonaiArgiak.Markatu(g), Is.EqualTo(1));
                Assert.That(umea.GetComponent<Renderer>().renderingLayerMask & PertsonaiArgiak.Geruza, Is.Not.Zero);
                Assert.That(PertsonaiArgiak.Markatu(null), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(g);
            }
        }

        [Test]
        public void Ertz_Argia_Atzetik_Eta_Goitik()
        {
            Vector3 bularra = new Vector3(0f, 1.2f, 5f);
            foreach (Vector3 kamera in new[] { new Vector3(0f, 1.7f, -2f), new Vector3(4f, 3f, 1f), new Vector3(0f, 6f, 5f) })
            {
                Vector3 p = PertsonaiArgiak.ErtzKokapena(bularra, kamera);
                Vector3 h = bularra - kamera;
                h.y = 0f;
                Assert.That(p.y, Is.GreaterThan(bularra.y + 0.5f), "goitik");
                if (h.sqrMagnitude > 1e-6f)
                {
                    Assert.That(Vector3.Dot(p - bularra, h), Is.GreaterThan(0f), "kameraren aurkako aldean: atzetik");
                }

                Assert.That(Vector3.Distance(p, bularra), Is.LessThan(1.2f), "hurbil: irismen txikia (ingurunea ez)");
            }
        }

        [Test]
        public void Pertsonai_Betegarria_Distantziarekin_Ahultzen_Da()
        {
            Assert.That(PertsonaiArgiak.BetegarriPisua(0f), Is.EqualTo(1f));
            Assert.That(PertsonaiArgiak.BetegarriPisua(PertsonaiArgiak.BetegarriOsoa), Is.EqualTo(1f));
            Assert.That(PertsonaiArgiak.BetegarriPisua((PertsonaiArgiak.BetegarriOsoa + PertsonaiArgiak.BetegarriMuga) * 0.5f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(PertsonaiArgiak.BetegarriPisua(PertsonaiArgiak.BetegarriMuga), Is.EqualTo(0f));
            Assert.That(PertsonaiArgiak.BetegarriPisua(40f), Is.EqualTo(0f), "urrunekoak ilunpean");
            Vector3 bularra = new Vector3(0f, 1.2f, 5f), kamera = new Vector3(0f, 1.7f, -2f);
            Vector3 p = PertsonaiArgiak.BetegarriKokapena(bularra, kamera);
            Assert.That(p.z, Is.LessThan(bularra.z).And.GreaterThan(kamera.z), "pertsonaiaren eta kameraren artean");
            Assert.That(Vector3.Distance(p, bularra), Is.InRange(0.85f, 1.1f));
            Assert.That(p.y, Is.GreaterThan(bularra.y));
            Assert.That(PertsonaiArgiak.BetegarriKopurua, Is.InRange(2, 8));
        }

        [Test]
        public void Elkarrizketa_Argia_Aurrean_Alboan_Eta_Gora()
        {
            Vector3 burua = new Vector3(2f, 1.6f, 3f);
            Vector3 p = PertsonaiArgiak.GakoKokapena(burua, Vector3.forward, Vector3.right);
            Vector3 v = p - burua;
            Assert.That(v.z, Is.GreaterThan(0.5f), "aurrean");
            Assert.That(v.x, Is.InRange(0.15f, 0.45f), "alboan, angelu txikia (josturak ezkutuan)");
            Assert.That(v.y, Is.GreaterThan(0.2f), "gora");
            Assert.That(v.magnitude, Is.LessThan(1.5f), "hurbil: irismen txikia");
            Assert.That(PertsonaiArgiak.ElkarrizketaKaskoa, Is.InRange(0.2f, 0.8f));
            Assert.That(JokalariArgia.BetegarriIntentsitatea, Is.GreaterThan(0.7f), "A8-ko betegarria baino indartsuagoa (pertsonaiak bakarrik)");
            Assert.That(JokalariArgia.ErtzIntentsitatea, Is.LessThan(1f), "ertz-argia ahula: giroa ilun");
        }
    }
}
