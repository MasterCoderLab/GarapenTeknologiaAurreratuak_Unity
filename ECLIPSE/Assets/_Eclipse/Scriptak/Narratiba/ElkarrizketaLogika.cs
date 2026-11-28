using System.Collections.Generic;
using System.Linq;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: elkarrizketa baten nabigazioa (logika hutsa, EditMode testekin). Nodo batera sartzean haren ekintza aplikatzen da; erantzun
    /// bat aukeratzean, erantzunaren ekintza eta erabakiaren erregistroa. Banderak eta dokumentuak NarratibaEgoera-n; munduko ekintzak
    /// (helburua, gertaera) <see cref="Ekintzak"/>-en itzultzen dira, deitzaileak exekuta ditzan.
    /// </summary>
    public sealed class ElkarrizketaLogika
    {
        private readonly ElkarrizketaDatuak _datuak;
        private readonly NarratibaEgoera _egoera;
        private readonly List<NarratibaEkintza> _ekintzak = new List<NarratibaEkintza>();
        private readonly HashSet<string> _bisitatuak = new HashSet<string>();

        public ElkarrizketaLogika(ElkarrizketaDatuak datuak, NarratibaEgoera egoera)
        {
            _datuak = datuak;
            _egoera = egoera;
            Joan(datuak != null ? datuak.Hasiera : null);
        }

        public ElkarrizketaDatuak Datuak => _datuak;

        public ElkarrizketaNodoa Unekoa { get; private set; }

        public bool Amaituta => Unekoa == null;

        /// <summary>Uneko nodoaren hizlaria ("HypJo" edo NPC-aren izena).</summary>
        public string Hizlaria => Unekoa == null ? string.Empty : string.IsNullOrEmpty(Unekoa.Hizlaria) ? _datuak.Hizlaria : Unekoa.Hizlaria;

        /// <summary>Uneko nodoan ikusgai dauden erantzunak (baldintzak betetzen dituztenak).</summary>
        public IReadOnlyList<ElkarrizketaErantzuna> Erantzunak =>
            Unekoa == null ? (IReadOnlyList<ElkarrizketaErantzuna>)new ElkarrizketaErantzuna[0]
            : Unekoa.Erantzunak.Where(e => _egoera.Betetzen(e.Baldintza, e.BaldintzaEz)).ToList();

        /// <summary>Exekutatu gabeko munduko ekintzak (helburua edo gertaera dutenak), sartu ziren ordenan. Irakurtzean hustu egiten da.</summary>
        public List<NarratibaEkintza> Ekintzak()
        {
            var e = new List<NarratibaEkintza>(_ekintzak);
            _ekintzak.Clear();
            return e;
        }

        /// <summary>Erantzunik gabeko nodoan: jarraitu. False: erantzunak daude (aukeratu behar da) edo amaituta.</summary>
        public bool Aurrera()
        {
            if (Unekoa == null || Erantzunak.Count > 0)
            {
                return false;
            }

            Joan(Unekoa.Jarraitu);
            return true;
        }

        /// <summary>Ikusgai dagoen <paramref name="indizea"/>-garren erantzuna aukeratu. False: ez dago.</summary>
        public bool Aukeratu(int indizea)
        {
            IReadOnlyList<ElkarrizketaErantzuna> erantzunak = Erantzunak;
            if (indizea < 0 || indizea >= erantzunak.Count)
            {
                return false;
            }

            ElkarrizketaErantzuna e = erantzunak[indizea];
            _egoera.ErabakiaGorde(_datuak.Id, Unekoa.Id, e.Testua);
            Exekutatu(e.Ekintza);
            Joan(e.Hurrengoa);
            return true;
        }

        private void Joan(string id)
        {
            Unekoa = _datuak != null ? _datuak.Nodoa(id) : null;
            if (Unekoa == null)
            {
                return;
            }

            // Begiztak: nodo bera berriro (adib. "beste galdera bat") ekintzak ez ditu bi aldiz exekutatzen.
            if (_bisitatuak.Add(Unekoa.Id))
            {
                Exekutatu(Unekoa.Ekintza);
            }
        }

        private void Exekutatu(NarratibaEkintza ekintza)
        {
            if (ekintza == null || ekintza.Hutsa)
            {
                return;
            }

            _egoera.Aplikatu(ekintza);
            if (!string.IsNullOrEmpty(ekintza.Helburua) || !string.IsNullOrEmpty(ekintza.Gertaera))
            {
                _ekintzak.Add(ekintza);
            }
        }
    }
}
