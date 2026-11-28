using System;
using System.Collections.Generic;
using Eclipse.Npc;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: misio baten geruza narratiboa (Resources/Narratiba/NA_&lt;eszena&gt;), MisioEdukia-ren eredu berean: runtime-n aplikatzen da
    /// (NarratibaMisioKargatzailea) eta misioen .unity fitxategiak ez dira aldatzen. Edukia: gelen izen ikusgaiak (ate-seinaleak eta mapa;
    /// barneko id-ak ez dira aldatzen), helburu narratiboak (faseak), piezak (altzariak), dokumentuak, munduko testuak, elkarrizketak
    /// (misioko NPC-ei esleituak edo berriak), terminal-baldintzak eta gertaerak (ahotsak eta mezuak). NarratibaMisioTresna-k sortzen du.
    /// </summary>
    public sealed class NarratibaMisioa : ScriptableObject
    {
        public const string Karpeta = "Narratiba";

        [Serializable]
        public sealed class GelaIzena
        {
            public string Id;
            /// <summary>Mapako izena (luzea).</summary>
            public string Izena;
            /// <summary>Ate-seinalearen jatorrizko materiala (M_Seinalea_&lt;ID&gt;) eta berria. Null: seinalea ez da aldatzen.</summary>
            public Material Jatorrizkoa;
            public Material Berria;

            /// <summary>A11.11: kartel fisikoaren izen laburra (adib. "2AG3"), barne-identifikatzaile zaharra ("LAB1") eta sailaren kolorea.</summary>
            public string Kodea;
            public string JatorrizkoId;
            public Color Kolorea = new Color(0.75f, 0.8f, 0.85f);
        }

        [Serializable]
        public sealed class Fasea
        {
            public string Deskribapena;
            public string[] Helburuak = Array.Empty<string>();
        }

        [Serializable]
        public sealed class Pieza
        {
            public string Izena;
            public GameObject Aurrefab;
            public Vector3 Lekua;
            public float Yaw;
            public Vector3 Eskala = Vector3.one;
            /// <summary>NavMesh-ean zuloa (NavMeshObstacle carve): NPC-ek inguratzen dute.</summary>
            public bool Oztopoa = true;
        }

        [Serializable]
        public sealed class Testua
        {
            public string Izena;
            /// <summary>Piezaren indizea (Piezak zerrendan); -1 = munduan. Lekua/Yaw gurasoarekiko (lokalak) piezarik badago.</summary>
            public int Gurasoa = -1;
            public Vector3 Lekua;
            public float Yaw;
            public Vector2 Tamaina = new Vector2(1f, 0.5f);
            public string Edukia;
            public int Letra = 24;
            public Color Kolorea = Color.white;
            public TextAnchor Lerrokatzea = TextAnchor.UpperLeft;
        }

        [Serializable]
        public sealed class Dokumentua
        {
            public string Id;
            public GameObject Aurrefab;
            public Vector3 Lekua;
            public float Yaw;
            public float Erradioa = 1.8f;
        }

        [Serializable]
        public sealed class Npc
        {
            public string Izena;
            public string Elkarrizketa;
            public string Ondorengoa;
            public string OndorengoBandera;
            public string EzkutatuBandera;
            public float Erradioa = 2.4f;
            /// <summary>Misioko NPC bat esleitu: rol hori duen eta Lekua-tik hurbilen dagoena (BilaketaErradioa barruan).</summary>
            public bool Esleitu = true;
            public NpcRola Rola;
            public float BilaketaErradioa = 6f;
            /// <summary>NPC berria (Esleitu = false): aurrefabrikatua Lekua/Yaw-en.</summary>
            public GameObject Aurrefab;
            public Vector3 Lekua;
            public float Yaw;
            /// <summary>Etsai bihurtzen bada (IrakasleEtsaia aurrefabrikatuan): garaitzean betetzen den helburua.</summary>
            public string GaraipenHelburua;
        }

        [Serializable]
        public sealed class Ezkutatu
        {
            /// <summary>Gela (Gela_&lt;id&gt; kaxa) barruko objektuak, izenez (kitaren atrezzoa: lekua egiteko).</summary>
            public string Gela;
            public string Izena;
        }

        [Serializable]
        public sealed class TerminalBaldintza
        {
            public string Helburua;
            public string Bandera;
            public string Mezua;
        }

        [Serializable]
        public sealed class Gertaera
        {
            /// <summary>"hasiera", "helburua:&lt;id&gt;", "bandera:&lt;izena&gt;" edo "dokumentua:&lt;id&gt;".</summary>
            public string Abiarazlea = "hasiera";
            public float Atzerapena;
            /// <summary>Resources bidea (adib. Audioa/A11/Ahotsak/Ahotsa_M1_Iristea).</summary>
            public string Ahotsa;
            public string Mezua;
            public string Helburua;
            public string Bandera;
        }

        [SerializeField] private string _eszena;
        [SerializeField] private List<GelaIzena> _gelak = new List<GelaIzena>();
        [SerializeField] private List<Fasea> _faseak = new List<Fasea>();
        [SerializeField] private List<Ezkutatu> _ezkutatu = new List<Ezkutatu>();
        [SerializeField] private List<Pieza> _piezak = new List<Pieza>();
        [SerializeField] private List<Testua> _testuak = new List<Testua>();
        [SerializeField] private List<Dokumentua> _dokumentuak = new List<Dokumentua>();
        [SerializeField] private List<Npc> _npcak = new List<Npc>();
        [SerializeField] private List<TerminalBaldintza> _baldintzak = new List<TerminalBaldintza>();
        [SerializeField] private List<Gertaera> _gertaerak = new List<Gertaera>();

        /// <summary>A11.11: ate-seinale zaharren ordez jartzen den kartel fisikoa (PF_A11_SeinaleKartela). Null: material-aldaketa zaharra.</summary>
        [SerializeField] private GameObject _seinaleKartela;

        public GameObject SeinaleKartela => _seinaleKartela;

        public void SeinaleKartelaEzarri(GameObject kartela) => _seinaleKartela = kartela;

        public string Eszena => _eszena;
        public IReadOnlyList<GelaIzena> Gelak => _gelak;
        public IReadOnlyList<Fasea> Faseak => _faseak;
        public IReadOnlyList<Ezkutatu> Ezkutatuak => _ezkutatu;
        public IReadOnlyList<Pieza> Piezak => _piezak;
        public IReadOnlyList<Testua> Testuak => _testuak;
        public IReadOnlyList<Dokumentua> Dokumentuak => _dokumentuak;
        public IReadOnlyList<Npc> Npcak => _npcak;
        public IReadOnlyList<TerminalBaldintza> Baldintzak => _baldintzak;
        public IReadOnlyList<Gertaera> Gertaerak => _gertaerak;

        public static string Bidea(string eszena) => $"{Karpeta}/NA_{eszena}";

        public static NarratibaMisioa Kargatu(string eszena) => Resources.Load<NarratibaMisioa>(Bidea(eszena));

        /// <summary>Geruza narratiboa ez da aplikatzen batch probetan (mekanikak egiaztatzen dituzte), AutoProbaQA-n eta -eclipseNarratibarikGabe-rekin.</summary>
        public static bool Desgaituta
        {
            get
            {
                if (Application.isBatchMode)
                {
                    return true;
                }

                string[] a = Environment.GetCommandLineArgs();
                return Array.IndexOf(a, "-eclipseNarratibarikGabe") >= 0 || Array.IndexOf(a, "-eclipseAutoProba") >= 0;
            }
        }

        public void Ezarri(string eszena, List<GelaIzena> gelak, List<Fasea> faseak, List<Ezkutatu> ezkutatu, List<Pieza> piezak, List<Testua> testuak,
            List<Dokumentua> dokumentuak, List<Npc> npcak, List<TerminalBaldintza> baldintzak, List<Gertaera> gertaerak)
        {
            _eszena = eszena;
            _gelak = gelak ?? new List<GelaIzena>();
            _faseak = faseak ?? new List<Fasea>();
            _ezkutatu = ezkutatu ?? new List<Ezkutatu>();
            _piezak = piezak ?? new List<Pieza>();
            _testuak = testuak ?? new List<Testua>();
            _dokumentuak = dokumentuak ?? new List<Dokumentua>();
            _npcak = npcak ?? new List<Npc>();
            _baldintzak = baldintzak ?? new List<TerminalBaldintza>();
            _gertaerak = gertaerak ?? new List<Gertaera>();
        }

        /// <summary>Gelaren izen ikusgaia (mapa); null: ez dago aldatuta.</summary>
        public string GelarenIzena(string id)
        {
            foreach (GelaIzena g in _gelak)
            {
                if (g.Id == id && !string.IsNullOrEmpty(g.Izena))
                {
                    return g.Izena;
                }
            }

            return null;
        }
    }
}
