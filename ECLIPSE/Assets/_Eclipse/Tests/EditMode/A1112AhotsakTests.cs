using System.Linq;
using Eclipse.Narratiba;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    /// <summary>A11.12: Piper ahotsak (Resources/Audioa/A11Piper): elkarrizketa-nodo guztiek eta narratibako klip guztiek bertsio bat dute.</summary>
    public sealed class A1112AhotsakTests
    {
        [Test]
        public void ElkarrizketaNodoGuztiek_PiperAhotsaDute()
        {
            var falta = Resources.LoadAll<ElkarrizketaDatuak>("Narratiba")
                .SelectMany(d => d.Nodoak.Select(n => d.Id + "__" + n.Id))
                .Where(izena => Resources.Load<AudioClip>("Audioa/A11Piper/Elkarrizketak/" + izena) == null)
                .ToList();
            Assert.IsEmpty(falta, "Ahotsik gabeko nodoak: " + string.Join(", ", falta));
        }

        [Test]
        public void NarratibakoAhotsek_PiperBertsioaDute_IrakaslearenSilabakIzanEzik()
        {
            var falta = Resources.LoadAll<AudioClip>("Audioa/A11/Ahotsak")
                .Where(k => !k.name.StartsWith("Ahotsa_Irakaslea_") && !k.name.StartsWith("Ahotsa_Irratia_") && k.name != "Ahotsa_Sistema_OngiEtorri")
                .Where(k => Resources.Load<AudioClip>("Audioa/A11Piper/Ahotsak/" + k.name) == null)
                .Select(k => k.name).ToList();
            Assert.IsEmpty(falta, "Piper bertsiorik gabe: " + string.Join(", ", falta));
            Assert.IsNotNull(Resources.Load<AudioClip>("Audioa/A11Piper/Ahotsak/Ahotsa_Amaiera"), "Amaierako mezua falta da");
        }
    }
}
