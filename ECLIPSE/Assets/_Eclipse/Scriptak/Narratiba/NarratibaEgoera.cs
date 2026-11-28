using System;
using System.Collections.Generic;
using System.Linq;

namespace Eclipse.Narratiba
{
    /// <summary>A11: narratibaren egoera gordetzeko datuak (JSON, kontrol-baturarekin: NarratibaGordeketa).</summary>
    [Serializable]
    public sealed class NarratibaGordeDatuak
    {
        public const int UnekoBertsioa = 1;

        public int Bertsioa = UnekoBertsioa;
        public string[] Banderak = Array.Empty<string>();
        public string[] Dokumentuak = Array.Empty<string>();
        public string[] Erabakiak = Array.Empty<string>();
        public string Kontrola = string.Empty;
    }

    /// <summary>
    /// A11: narratibaren egoera (logika hutsa): banderak (erabakiak eta gertaerak), artxiboko dokumentuak (irakurritako ordenan) eta
    /// erabakien erregistroa. GameSession-ek misio batetik bestera mantentzen du; NarratibaGordeketa-k diskora.
    /// </summary>
    public sealed class NarratibaEgoera
    {
        private readonly HashSet<string> _banderak = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _dokumentuak = new List<string>();
        private readonly List<string> _erabakiak = new List<string>();

        /// <summary>A11.11: artxiboan ikusitako dokumentuak (saioan bakarrik: gordeketaren formatua ez da aldatzen; kargatzean, guztiak ikusita).</summary>
        private readonly HashSet<string> _ikusitakoak = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Aldaketa bakoitzean handitzen da (interfazeak eguneratzeko).</summary>
        public int Bertsioa { get; private set; }

        public IReadOnlyCollection<string> Banderak => _banderak;

        public IReadOnlyList<string> Dokumentuak => _dokumentuak;

        public IReadOnlyList<string> Erabakiak => _erabakiak;

        public bool Bandera(string izena) => !string.IsNullOrEmpty(izena) && _banderak.Contains(izena);

        /// <summary>Bandera jarri. False: lehendik zegoen edo izena hutsik.</summary>
        public bool BanderaJarri(string izena)
        {
            if (string.IsNullOrWhiteSpace(izena) || !_banderak.Add(izena.Trim()))
            {
                return false;
            }

            Bertsioa++;
            return true;
        }

        public bool Irakurrita(string dokumentua) => !string.IsNullOrEmpty(dokumentua) && _dokumentuak.Contains(dokumentua);

        /// <summary>A11.11: dokumentua artxiboan ikusi da (ez da "berria").</summary>
        public bool Ikusita(string dokumentua) => !string.IsNullOrEmpty(dokumentua) && _ikusitakoak.Contains(dokumentua);

        /// <summary>A11.11: artxiboan ikusi gabeko dokumentuen kopurua.</summary>
        public int IkusiGabeak => _dokumentuak.Count(d => !_ikusitakoak.Contains(d));

        /// <summary>A11.11: ikusita markatu (artxiboan dokumentua pantailan denbora batez). False: lehendik ikusita edo artxiboan ez.</summary>
        public bool IkusitaMarkatu(string dokumentua)
        {
            if (!Irakurrita(dokumentua) || !_ikusitakoak.Add(dokumentua))
            {
                return false;
            }

            Bertsioa++;
            return true;
        }

        /// <summary>Dokumentua artxibora. False: lehendik zegoen edo id hutsik.</summary>
        public bool DokumentuaGehitu(string dokumentua)
        {
            if (string.IsNullOrWhiteSpace(dokumentua) || _dokumentuak.Contains(dokumentua))
            {
                return false;
            }

            _dokumentuak.Add(dokumentua);
            Bertsioa++;
            return true;
        }

        /// <summary>Erabaki bat erregistratu: "elkarrizketa/nodoa: erantzuna".</summary>
        public void ErabakiaGorde(string elkarrizketa, string nodoa, string erantzuna)
        {
            _erabakiak.Add($"{elkarrizketa}/{nodoa}: {erantzuna}");
            Bertsioa++;
        }

        /// <summary>Ekintzaren egoera-zatia aplikatu (banderak eta dokumentua). Helburua eta gertaera munduak exekutatzen ditu.</summary>
        public void Aplikatu(NarratibaEkintza ekintza)
        {
            if (ekintza == null)
            {
                return;
            }

            foreach (string b in ekintza.Banderak ?? Array.Empty<string>())
            {
                BanderaJarri(b);
            }

            DokumentuaGehitu(ekintza.Dokumentua);
        }

        /// <summary>Baldintza bat bete: bandera behar bada, badago; debekatua badago, ez dago.</summary>
        public bool Betetzen(string baldintza, string baldintzaEz) =>
            (string.IsNullOrEmpty(baldintza) || Bandera(baldintza)) && (string.IsNullOrEmpty(baldintzaEz) || !Bandera(baldintzaEz));

        public void Garbitu()
        {
            _banderak.Clear();
            _dokumentuak.Clear();
            _erabakiak.Clear();
            _ikusitakoak.Clear();
            Bertsioa++;
        }

        public NarratibaGordeDatuak Esportatu() => new NarratibaGordeDatuak
        {
            Banderak = _banderak.OrderBy(b => b, StringComparer.Ordinal).ToArray(),
            Dokumentuak = _dokumentuak.ToArray(),
            Erabakiak = _erabakiak.ToArray(),
        };

        public void Inportatu(NarratibaGordeDatuak d)
        {
            Garbitu();
            if (d == null)
            {
                return;
            }

            foreach (string b in d.Banderak ?? Array.Empty<string>())
            {
                BanderaJarri(b);
            }

            foreach (string dok in d.Dokumentuak ?? Array.Empty<string>())
            {
                DokumentuaGehitu(dok);
                _ikusitakoak.Add(dok);
            }

            _erabakiak.AddRange(d.Erabakiak ?? Array.Empty<string>());
            Bertsioa++;
        }
    }
}
