using System.Collections.Generic;
using Eclipse.Jokalaria;
using Eclipse.Jokoa;
using Eclipse.Narratiba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode
{
    /// <summary>A11 (28/11): audioa v2-ren arauak (gelen giroa eta oinatsen gainazala) eta misioen geruza narratiboaren izen ikusgaiak.</summary>
    public class A11AudioaNarratibaTests
    {
        [Test]
        public void GiroPreseta_GelarenArabera()
        {
            Assert.AreEqual("Laborategia", GelaGiroak.Preseta("Mision01_Laborategia", "Lab1").Mota);
            Assert.AreEqual("Zerbitzariak", GelaGiroak.Preseta("Mision01_Laborategia", "Zerbitzariak").Mota);
            Assert.AreEqual("Kontrola", GelaGiroak.Preseta("Mision03_Erreaktorea", "Kontrola1").Mota);
            Assert.AreEqual("Erreaktorea", GelaGiroak.Preseta("Mision03_Erreaktorea", "Erreaktorea").Mota);
            Assert.AreEqual("Sorgailuak", GelaGiroak.Preseta("Mision02_Energia", "Bobinak").Mota);
        }

        [Test]
        public void GiroPreseta_KorridoreakEtaMantentzea()
        {
            Assert.AreEqual("Korridorea", GelaGiroak.Preseta("Mision01_Laborategia", "J3").Mota);
            Assert.AreEqual("Korridorea", GelaGiroak.Preseta("Mision02_Energia", "C_12").Mota);
            Assert.AreEqual("Korridorea", GelaGiroak.Preseta("Mision01_Laborategia", "Mantentzea").Mota);
            Assert.AreEqual("Sorgailuak", GelaGiroak.Preseta("Mision02_Energia", "Mantentzea").Mota);
            Assert.Greater(GelaGiroak.Preseta("Mision03_Erreaktorea", "Erreaktorea").Bolumena, GelaGiroak.Preseta("Mision01_Laborategia", "J1").Bolumena);
        }

        [Test]
        public void OinatsGainazala_MisioArauak()
        {
            Assert.AreEqual("Lauza", OinatsSoinuak.GelarenGainazala("Mision01_Laborategia", "Lab1"));
            Assert.AreEqual("Metala", OinatsSoinuak.GelarenGainazala("Mision01_Laborategia", "LabNagusia"));
            Assert.AreEqual("Metala", OinatsSoinuak.GelarenGainazala("Mision01_Laborategia", "J2"));
            Assert.AreEqual("Hormigoia", OinatsSoinuak.GelarenGainazala("Mision02_Energia", "Kontrola"));
            Assert.AreEqual("Metala", OinatsSoinuak.GelarenGainazala("Mision02_Energia", "Sorgailuak"));
            Assert.AreEqual("Metala", OinatsSoinuak.GelarenGainazala("Mision03_Erreaktorea", "Kontrola2"));
            Assert.AreEqual("Metala", OinatsSoinuak.GelarenGainazala("04_BorrokaProba", "Edozein"));
        }

        [Test]
        public void NarratibaMisioa_IzenIkusgaiak()
        {
            var d = ScriptableObject.CreateInstance<NarratibaMisioa>();
            try
            {
                d.Ezarri("Proba", new List<NarratibaMisioa.GelaIzena>
                {
                    new NarratibaMisioa.GelaIzena { Id = "J1", Izena = "ATARI NAGUSIA" },
                    new NarratibaMisioa.GelaIzena { Id = "1AG3", Izena = null },
                }, null, null, null, null, null, null, null, null);
                Assert.AreEqual("ATARI NAGUSIA", d.GelarenIzena("J1"));
                Assert.IsNull(d.GelarenIzena("1AG3"));
                Assert.IsNull(d.GelarenIzena("Lab1"));
                Assert.AreEqual(0, d.Faseak.Count);
                Assert.AreEqual(0, d.Gertaerak.Count);
            }
            finally
            {
                Object.DestroyImmediate(d);
            }
        }

        [Test]
        public void AudioaV3_BideenOrdezkapena()
        {
            Assert.AreEqual("Audioa/A11v3/Oinatsak/HypJo_Metala_oinez_", SoinuLaguntzailea.V3Bidea("Audioa/A11v2/Oinatsak/HypJo_Metala_oinez_"));
            Assert.AreEqual("Audioa/A11v3/UI/UI_Aukera", SoinuLaguntzailea.V3Bidea("Audioa/A11/UI/UI_Aukera"));
            Assert.IsNull(SoinuLaguntzailea.V3Bidea("Audioa/A11/Ahotsak/Ahotsa_Sarrera_1"), "Ahotsak ez dira ordezkatzen");
            Assert.IsNull(SoinuLaguntzailea.V3Bidea("Audioa/A11v3/Munstroa/Munstroa_Orroa_"), "v3 bidea bere horretan");
            Assert.IsNull(SoinuLaguntzailea.V3Bidea(null));
        }

        /// <summary>v3-ko ordezko bakoitzak izen bereko jatorrizkoa du (v2 edo v1 UI): bestela ez litzateke inoiz entzungo.</summary>
        [Test]
        public void AudioaV3_OrdezkoGuztiekJatorrizkoaDute()
        {
            string[] ordezkoak = { "Oinatsak", "NpcOinatsak", "Katana", "Emp", "Fusila", "Armak", "Inpaktuak", "Giroa", "Musika", "UI" };
            int guztira = 0;
            var falta = new List<string>();
            foreach (string karpeta in ordezkoak)
            {
                foreach (AudioClip k in Resources.LoadAll<AudioClip>("Audioa/A11v3/" + karpeta))
                {
                    guztira++;
                    string jatorrizkoa = karpeta == "UI" ? "Audioa/A11/UI/" + k.name : $"Audioa/A11v2/{karpeta}/{k.name}";
                    if (Resources.Load<AudioClip>(jatorrizkoa) == null)
                    {
                        falta.Add(jatorrizkoa);
                    }
                }
            }

            Assert.Greater(guztira, 120, "v3 klipak Resources/Audioa/A11v3-n");
            CollectionAssert.IsEmpty(falta, "v3 ordezkoak jatorrizkorik gabe");
        }

        [Test]
        public void AudioaV3_GertaeraBerrienKlipak()
        {
            foreach (string b in new[] { "Interfazea/Helburua_Osatuta", "Interfazea/Terminala_Erabili", "Interfazea/Terminala_Ukatuta", "Ateak/Hesia_Itzaltzen" })
            {
                Assert.IsNotNull(Resources.Load<AudioClip>(SoinuLaguntzailea.V3Karpeta + b), b);
            }

            foreach (string m in new[] { "Orroa", "Erasoa", "Mina", "Heriotza" })
            {
                Assert.IsNotNull(Resources.Load<AudioClip>($"{SoinuLaguntzailea.V3Karpeta}Munstroa/Munstroa_{m}_1"), m);
            }
        }

        [Test]
        public void NarratibaMisioa_BatchEanDesgaituta()
        {
            // Editoreko probak ez dira batch-ean exekutatzen (Pipeline), baina balioak koherentea izan behar du.
            Assert.AreEqual(Application.isBatchMode || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-eclipseNarratibarikGabe") >= 0
                                                    || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-eclipseAutoProba") >= 0,
                NarratibaMisioa.Desgaituta);
        }
    }
}
