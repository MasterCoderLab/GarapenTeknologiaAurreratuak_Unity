using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A14.6: misio bateko etsai gehigarriak, eszenako markatzaileez gain (Resources/Misioak/EG_&lt;eszena&gt;): taldeak pasilloetan eta tuneletan,
    /// segadak gurutzeetan eta gela industrialetan, familia nahasiekin (infektatuak, Creep-ak, soldadu ustelak) eta intentsitatea erreaktorerantz
    /// handituz; eta baliabide-gordelekuak borroka gogorren aurretik. MisioEtsaiakTresna-k sortzen du; MisioEdukiKargatzailea-k runtime-n
    /// aplikatzen du, markatzaileen EtsaiSortzailea berberarekin. Eszenak ez dira ukitzen.
    /// </summary>
    public sealed class MisioEtsaiGehigarriak : ScriptableObject
    {
        public const string Karpeta = "Misioak";

        public enum BaliabideMota
        {
            Emp,
            Fusila,
            Kita,
        }

        [Serializable]
        public sealed class Kokapena
        {
            /// <summary>Taldearen izena (adib. "J3_Segada"): informeetan eta etsaiaren izenaren amaieran.</summary>
            public string Taldea;

            public Vector3 Lekua;

            public float Yaw;

            /// <summary>Resources bidea (adib. Borroka/PF_Etsaia_Infektatua).</summary>
            public string Aurrefab;

            /// <summary>Intentsitatea: 1 (sarrera, bakarka) … 4 (erreaktorearen ondoan eta irteeran, talde mistoak).</summary>
            public int Intentsitatea;
        }

        [Serializable]
        public sealed class Baliabidea
        {
            public BaliabideMota Mota;

            public Vector3 Lekua;

            /// <summary>EMP energia edo fusil-balak (kitarentzat ez da erabiltzen).</summary>
            public int Kopurua;
        }

        [SerializeField] private string _eszena;
        [SerializeField] private List<Kokapena> _etsaiak = new List<Kokapena>();
        [SerializeField] private List<Baliabidea> _baliabideak = new List<Baliabidea>();

        public string Eszena => _eszena;

        public IReadOnlyList<Kokapena> Etsaiak => _etsaiak;

        public IReadOnlyList<Baliabidea> Baliabideak => _baliabideak;

        public static string Bidea(string eszena) => $"{Karpeta}/EG_{eszena}";

        public static MisioEtsaiGehigarriak Kargatu(string eszena) => Resources.Load<MisioEtsaiGehigarriak>(Bidea(eszena));

        public void Ezarri(string eszena, List<Kokapena> etsaiak, List<Baliabidea> baliabideak)
        {
            _eszena = eszena;
            _etsaiak = etsaiak ?? new List<Kokapena>();
            _baliabideak = baliabideak ?? new List<Baliabidea>();
        }

        /// <summary>Konparaziorako sinadura (tresnaren idenpotentzia; kultura aldaezina).</summary>
        public string Sinadura()
        {
            var l = new List<string> { _eszena ?? string.Empty };
            foreach (Kokapena k in _etsaiak)
            {
                l.Add($"E|{k.Taldea}|{V(k.Lekua)}|{F(k.Yaw)}|{k.Aurrefab}|{k.Intentsitatea}");
            }

            foreach (Baliabidea b in _baliabideak)
            {
                l.Add($"B|{b.Mota}|{V(b.Lekua)}|{b.Kopurua}");
            }

            return string.Join("\n", l);
        }

        private static string F(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);

        private static string V(Vector3 v) => $"{F(v.x)};{F(v.y)};{F(v.z)}";
    }
}
