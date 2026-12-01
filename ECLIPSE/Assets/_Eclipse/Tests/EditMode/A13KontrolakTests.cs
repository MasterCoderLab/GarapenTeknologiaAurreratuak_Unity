using System;
using System.Linq;
using Eclipse.Sarrera;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A13.1: kontrolen logika eta taula (DualSense eta teklatua): zona hila, sentikortasuna, gailua, glifoak, gatazkak eta estaldura.</summary>
    public sealed class A13KontrolakTests
    {
        [Test]
        public void ZonaHila_Barruan_Zero_Kanpoan_Bat_Norabidea_Gordeta()
        {
            Assert.AreEqual(Vector2.zero, KontrolLogika.ZonaHila(new Vector2(0.1f, 0f), 0.15f));
            Assert.AreEqual(1f, KontrolLogika.ZonaHila(new Vector2(0f, 0.99f), 0.15f).magnitude, 1e-4f);
            Vector2 erdia = KontrolLogika.ZonaHila(new Vector2(0.55f, 0f), 0.15f);
            Assert.AreEqual(0.5f, erdia.x, 1e-3f, "0,15..0,95 tartea 0..1-era birreskalatuta");
            Vector2 diag = KontrolLogika.ZonaHila(new Vector2(0.5f, 0.5f), 0.15f);
            Assert.AreEqual(diag.x, diag.y, 1e-5f, "norabidea gordeta");
        }

        [Test]
        public void MandoBegirada_SentikortasunBereiziak()
        {
            Vector2 g = KontrolLogika.MandoBegirada(new Vector2(1f, 1f), 170f, 2f, 0.5f, 0.1f);
            Assert.AreEqual(34f, g.x, 1e-3f);
            Assert.AreEqual(8.5f, g.y, 1e-3f);
        }

        [Test]
        public void GailuAldaketa_MandoaLehenetsi_JarduerarikEzBerdin()
        {
            Assert.AreEqual(GailuMota.Mandoa, KontrolLogika.Erabaki(GailuMota.Teklatua, true, true));
            Assert.AreEqual(GailuMota.Teklatua, KontrolLogika.Erabaki(GailuMota.Mandoa, false, true));
            Assert.AreEqual(GailuMota.Mandoa, KontrolLogika.Erabaki(GailuMota.Mandoa, false, false));
        }

        [Test]
        public void Taula_JokoEkintzetan_EzDagoGatazkarik()
        {
            CollectionAssert.IsEmpty(KontrolTaula.JokoGatazkak());
        }

        [Test]
        public void Taula_MandoLotura_GuztiekGlifoaDute_TeklatukoakEtiketa()
        {
            foreach (EkintzaDef def in KontrolTaula.Definizioak)
            {
                foreach (string b in def.Mandoa)
                {
                    Assert.IsNotNull(KontrolLogika.Glifoa(b), $"{def.Ekintza}: {b}");
                }

                foreach (string b in KontrolTaula.Bideak(def).Except(def.Mandoa))
                {
                    Assert.IsTrue(KontrolLogika.TeklaIzena(b) != null || KontrolLogika.Glifoa(b) != null, $"{def.Ekintza}: {b}");
                }
            }
        }

        [Test]
        public void DualSense_JokokoFuntzioGuztiakEstaltzenDitu()
        {
            // Teklatuan dagoen funtzio bakoitzak mandoan ere badu bidea (artxiboa: mapatik L1, datu-panelak).
            Ekintza[] behar =
            {
                Ekintza.MugituMandoa, Ekintza.BegiratuMandoa, Ekintza.Korrika, Ekintza.MakurtuTxandakatu, Ekintza.Jauzi, Ekintza.Erabili,
                Ekintza.Apuntatu, Ekintza.Tiro, Ekintza.Birkargatu, Ekintza.ArmaEmp, Ekintza.ArmaFusila, Ekintza.ArmaKatana, Ekintza.ArmaHurrengoa,
                Ekintza.KaskoArgia, Ekintza.KameraModua, Ekintza.Mapa, Ekintza.Pausa, Ekintza.PanelAtzera, Ekintza.PanelOnartu, Ekintza.PanelGora,
                Ekintza.PanelBehera, Ekintza.PanelEzkerra, Ekintza.PanelEskuina, Ekintza.PanelFitxaAurrekoa, Ekintza.PanelFitxaHurrengoa, Ekintza.Saltatu,
            };
            foreach (Ekintza e in behar)
            {
                Assert.IsTrue(KontrolTaula.Def(e).Mandoa.Length > 0, $"{e}: mando-loturarik ez");
            }

            // PlayStation-en ikonoak: ✕ ○ □ △, L1/R1/L2/R2, L3/R3, Options, Create eta panel taktila.
            string[] ikonoak = KontrolTaula.Definizioak.SelectMany(d => d.Mandoa).Select(KontrolLogika.Glifoa).Distinct().ToArray();
            foreach (string g in new[] { "ps_gurutzea", "ps_zirkulua", "ps_karratua", "ps_triangelua", "ps_l1", "ps_r1", "ps_l2", "ps_r2", "ps_l3", "ps_r3", "ps_options", "ps_create", "ps_touchpad" })
            {
                CollectionAssert.Contains(ikonoak, g);
            }
        }

        [Test]
        public void KontrolLerroak_EkintzaGuztiakExistitzenDira_BiAtalak()
        {
            Assert.GreaterOrEqual(KontrolTaula.Lerroak.Count, 18);
            foreach (KontrolLerroa l in KontrolTaula.Lerroak)
            {
                Assert.IsNotEmpty(l.Pc, l.Izena);
                Assert.IsNotEmpty(l.Ps5, l.Izena);
                foreach (string z in l.Pc.Concat(l.Ps5).Where(z => z.StartsWith("@", StringComparison.Ordinal)))
                {
                    Assert.IsTrue(Enum.TryParse(z.Substring(1), out Ekintza _), $"{l.Izena}: {z}");
                }
            }
        }

        [Test]
        public void TeklaIzenak_Euskaraz()
        {
            Assert.AreEqual("Zuriunea", KontrolLogika.TeklaIzena("<Keyboard>/space"));
            Assert.AreEqual("Esc", KontrolLogika.TeklaIzena("<Keyboard>/escape"));
            Assert.AreEqual("W A S D", KontrolLogika.KonposatuIzena(KontrolTaula.Wasd));
            Assert.IsNull(KontrolLogika.TeklaIzena("<Gamepad>/buttonSouth"));
            Assert.AreEqual("ps_gurutzea", KontrolLogika.Glifoa("<Gamepad>/buttonSouth"));
            Assert.AreEqual("ps_touchpad", KontrolLogika.Glifoa("<DualShockGamepad>/touchpadButton"));
        }

        [Test]
        public void Bibrazioa_Konbinatu_HandienaEtaBeranduena_ZeroIntentsitateaEzer()
        {
            (float b, float a, float am) = KontrolLogika.BibrazioaKonbinatu(0f, 0f, 0f, 10f, 0.5f, 0.2f, 0.3f, 1f);
            Assert.AreEqual(0.5f, b, 1e-5f);
            Assert.AreEqual(10.3f, am, 1e-4f);
            (b, a, am) = KontrolLogika.BibrazioaKonbinatu(b, a, am, 10.1f, 0.2f, 0.8f, 0.5f, 1f);
            Assert.AreEqual(0.5f, b, 1e-5f);
            Assert.AreEqual(0.8f, a, 1e-5f);
            Assert.AreEqual(10.6f, am, 1e-4f);
            (b, a, am) = KontrolLogika.BibrazioaKonbinatu(0f, 0f, 0f, 20f, 1f, 1f, 1f, 0f);
            Assert.AreEqual(0f, b);
            Assert.AreEqual(0f, am);
        }
    }
}
