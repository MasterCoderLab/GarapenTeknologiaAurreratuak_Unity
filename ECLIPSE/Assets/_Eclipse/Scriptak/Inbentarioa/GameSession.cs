using System;
using System.Collections.Generic;
using System.Linq;

namespace Eclipse.Inbentarioak
{
    /// <summary>Partidaren egoera, Unity-tik kanpo: misioen artean gordetzen dena. Eszenako egoerarik ez.</summary>
    public sealed class GameSession
    {
        private readonly HashSet<string> _bildutakoak = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _guztirak = new Dictionary<string, int>(StringComparer.Ordinal);

        public Inbentarioa Inbentarioa { get; } = new Inbentarioa();

        /// <summary>A11: narratibaren egoera (banderak, artxiboko dokumentuak, erabakiak); misio batetik bestera mantentzen da.</summary>
        public global::Eclipse.Narratiba.NarratibaEgoera Narratiba { get; } = new global::Eclipse.Narratiba.NarratibaEgoera();

        public int DatuNukleoak => _bildutakoak.Count;

        /// <summary>A9: bildutako nukleoen gakoak ("Eszena/izena@x,z"), gordetzeko.</summary>
        public IReadOnlyCollection<string> Bildutakoak => _bildutakoak;

        /// <summary>A9: misio bakoitzeko nukleo kopurua (bisitatutako misioak), gordetzeko eta estatistiketarako.</summary>
        public IReadOnlyDictionary<string, int> Guztirak => _guztirak;

        /// <summary>A9: ezagutzen diren misio guztietako nukleoak guztira.</summary>
        public int NukleoakGuztira => _guztirak.Values.Sum();

        /// <summary>A9: fusilaren munizioa misio batetik bestera (JokalariArma-k eguneratzen du fusila duenean).</summary>
        public int FusilKargadorea { get; set; } = FusilKargadoreHasiera;

        public int FusilErreserba { get; set; } = FusilErreserbaHasiera;

        public const int FusilKargadoreHasiera = 30;
        public const int FusilErreserbaHasiera = 60;

        /// <summary>A9: partida berria edo berreskuratzea: inbentarioa, nukleoak eta fusilaren munizioa hasierako egoerara.</summary>
        public void Berrabiarazi()
        {
            Inbentarioa.Garbitu();
            NukleoakBerrezarri(null, null);
            FusilKargadorea = FusilKargadoreHasiera;
            FusilErreserba = FusilErreserbaHasiera;
            Narratiba.Garbitu();
        }

        /// <summary>Datu-nukleo bat erregistratu. Id bera birritan ez da birritan zenbatzen.</summary>
        public bool BildumaErregistratu(string id)
        {
            return !string.IsNullOrEmpty(id) && _bildutakoak.Add(id);
        }

        /// <summary>A9: nukleo hau bilduta dago jada (misioa berrabiarazita edo partida berreskuratuta).</summary>
        public bool Bilduta(string id) => !string.IsNullOrEmpty(id) && _bildutakoak.Contains(id);

        /// <summary>A9: misio bateko bildutako nukleoak ("Eszena/" aurrizkia).</summary>
        public int EszenakoBildutakoak(string eszena) => _bildutakoak.Count(g => g.StartsWith(eszena + "/", StringComparison.Ordinal));

        /// <summary>A9: misio bateko nukleo kopurua erregistratu (misioa kargatzean).</summary>
        public void GuztiraEzarri(string eszena, int guztira)
        {
            if (!string.IsNullOrEmpty(eszena) && guztira >= 0)
            {
                _guztirak[eszena] = guztira;
            }
        }

        /// <summary>A9: partida berria edo partida gordetik berreskuratzea: nukleoak eta kopuruak ordezkatu.</summary>
        public void NukleoakBerrezarri(IEnumerable<string> bildutakoak, IEnumerable<KeyValuePair<string, int>> guztirak)
        {
            _bildutakoak.Clear();
            _guztirak.Clear();
            foreach (string g in bildutakoak ?? Enumerable.Empty<string>())
            {
                BildumaErregistratu(g);
            }

            foreach (KeyValuePair<string, int> kv in guztirak ?? Enumerable.Empty<KeyValuePair<string, int>>())
            {
                GuztiraEzarri(kv.Key, kv.Value);
            }
        }
    }
}
