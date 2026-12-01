using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A14.3: misio-eszena baterako talka osagarriak (kaxak eta kapsulak, munduko koordenatuetan). Ikusten den geometria kolisioak baino
    /// gehiago ateratzen den lekuetarako: pasilloetako eraztun-panelak, horma-elkarguneak, zutabeak eta hodiak. TalkaTresna-k sortzen du
    /// (Editorean, jatorrizko mallekin) eta <see cref="TalkaOsagarriKargatzailea"/>-k jartzen ditu eszena kargatzean. Eszenak ez dira aldatzen.
    /// </summary>
    public sealed class TalkaOsagarriak : ScriptableObject
    {
        public const string Karpeta = "Talkak";

        public enum TalkaMota
        {
            Kaxa,
            Kapsula,
        }

        [Serializable]
        public struct Elementua
        {
            /// <summary>Jatorrizko piezaren bidea (txostenetarako eta objektuaren izenerako).</summary>
            public string Iturria;
            public TalkaMota Mota;
            public Vector3 Kokapena;
            public Quaternion Biraketa;

            /// <summary>Kaxa: tamaina (m). Kapsula: x = erradioa, y = altuera.</summary>
            public Vector3 Tamaina;

            /// <summary>Kapsularen ardatza (0 = X, 1 = Y, 2 = Z).</summary>
            public int Norabidea;

            /// <summary>Kamerak ez du jotzen ("Ignore Raycast" geruza): zutabe meheak (A10: kamera-jauzirik ez). Jokalariak bai.</summary>
            public bool KameraEz;
        }

        [SerializeField] private string _eszena = string.Empty;
        [SerializeField] private string _sinadura = string.Empty;
        [SerializeField] private List<Elementua> _elementuak = new List<Elementua>();

        public string Eszena => _eszena;

        /// <summary>Edukiaren laburpena (tresnaren idenpotentziarako): berdina bada, ez da ezer idazten.</summary>
        public string Sinadura => _sinadura;

        public IReadOnlyList<Elementua> Elementuak => _elementuak;

        /// <summary>Resources-eko bidea eszena baterako.</summary>
        public static string Bidea(string eszena) => $"{Karpeta}/TK_{eszena}";

        /// <summary>Editoreko tresnak bakarrik: edukia ordeztu.</summary>
        public void Ezarri(string eszena, string sinadura, List<Elementua> elementuak)
        {
            _eszena = eszena ?? string.Empty;
            _sinadura = sinadura ?? string.Empty;
            _elementuak = elementuak ?? new List<Elementua>();
        }
    }
}
