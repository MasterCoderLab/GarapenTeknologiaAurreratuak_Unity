using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Misioak
{
    /// <summary>
    /// Partida gordetzea eta jarraitzea (A7), checkpoint-ka: misioaren hasieran, helburu bakoitza betetzean eta misioa amaitzean (hurrengo
    /// misioa) automatikoki; pausa-menutik eskuz. Jarraitzean misioaren hasieratik abiatzen da, betetako helburuak berriro aplikatuta (ateak
    /// irekita), eta jokalariaren bizitza eta EMP egoera berrezarrita. Eszena guztietan bizi da (DontDestroyOnLoad).
    /// </summary>
    public sealed class JokoGordetzailea : MonoBehaviour
    {
        private const string Marka = "ECL_GORDEKETA";
        private static JokoGordetzailea _instantzia;
        private GordetzeDatuak _berreskuratzekoa;
        private readonly List<string> _beteak = new List<string>();
        private LevelManager _km;
        private bool _prest;

        public static JokoGordetzailea Instantzia
        {
            get
            {
                if (_instantzia == null)
                {
                    var o = new GameObject("ECLIPSE_JokoGordetzailea");
                    DontDestroyOnLoad(o);
                    _instantzia = o.AddComponent<JokoGordetzailea>();
                }

                return _instantzia;
            }
        }

        /// <summary>Uneko misioa prest dago (jokalaria, arma eta berreskurapena aplikatuta).</summary>
        public bool Prest => _prest;

        public int Gordetzeak { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (modua == LoadSceneMode.Single && eszena.name.StartsWith("Mision0", System.StringComparison.Ordinal))
            {
                Instantzia.MisioBerria();
            }
        }

        /// <summary>
        /// Menuko "JARRAITU": partida kargatu eta haren misioa ireki. False: ez dago partida baliozkorik edo partida osatuta dago
        /// (A9: garaipenaren ondoren ez da M3 berriro irekitzen; berriro jokatzeko, PARTIDA BERRIA).
        /// </summary>
        public bool Jarraitu(System.Action<string> eszenaKargatu)
        {
            GordetzeDatuak d = JokoGordeketa.Kargatu();
            if (d == null || d.Amaituta)
            {
                return false;
            }

            _berreskuratzekoa = d;
            JokoEstatistikak.Instantzia.Berrezarri(d);
            // A9: saioa gordetakoarekin bat: inbentarioa hutsik (armak misioan berrezartzen dira), nukleoak eta fusilaren munizioa.
            Inbentarioak.GameSession saioa = Inbentarioak.GameManager.Saioa;
            saioa.Berrabiarazi();
            int n = Mathf.Min(d.NukleoEszenak.Length, d.NukleoGuztirak.Length);
            saioa.NukleoakBerrezarri(d.Nukleoak, Enumerable.Range(0, n).Select(i => new KeyValuePair<string, int>(d.NukleoEszenak[i], d.NukleoGuztirak[i])));
            // A11: narratiba (beste fitxategi batean; ez badago, hutsik).
            saioa.Narratiba.Inportatu(Narratiba.NarratibaGordeketa.Kargatu());
            eszenaKargatu(d.Eszena);
            return true;
        }

        /// <summary>Partida berria: aurrekoa ezabatu (menuak baieztapena eskatu ondoren).</summary>
        public void PartidaBerria()
        {
            JokoGordeketa.Ezabatu();
            Narratiba.NarratibaGordeketa.Ezabatu();
            _berreskuratzekoa = null;
            JokoEstatistikak.Instantzia.Berrabiarazi();
            Inbentarioak.GameManager.Saioa.Berrabiarazi();
        }

        /// <summary>A9: mezurik gabe gorde (adib. fusila lortzean, bere mezua baitu). False: ez dago misiorik martxan.</summary>
        public bool IsilikGorde() => _prest && Gorde(SceneManager.GetActiveScene().name, false);

        /// <summary>
        /// A9: partida osatuta (azken misioa amaituta edo garaipen-pantaila): gordetako partida "amaituta" markatu, estatistikekin.
        /// Behin bakarrik idazten da; JARRAITU desgaitzen du menuan.
        /// </summary>
        public void PartidaAmaitu()
        {
            GordetzeDatuak d = JokoGordeketa.Kargatu();
            if (d != null && d.Amaituta)
            {
                return;
            }

            d ??= new GordetzeDatuak { Eszena = SceneManager.GetActiveScene().name };
            d.Amaituta = true;
            JokoEstatistikak.Instantzia.Idatzi(d);
            NukleoakIdatzi(d);
            bool ondo = JokoGordeketa.Gorde(d);
            Debug.Log($"{Marka}_AMAITUTA {(ondo ? "gordeta" : "ERROREA")} {d.Puntuak} puntu");
        }

        private static void NukleoakIdatzi(GordetzeDatuak d)
        {
            Inbentarioak.GameSession saioa = Inbentarioak.GameManager.Saioa;
            d.Nukleoak = saioa.Bildutakoak.ToArray();
            d.NukleoEszenak = saioa.Guztirak.Keys.ToArray();
            d.NukleoGuztirak = d.NukleoEszenak.Select(e => saioa.Guztirak[e]).ToArray();
        }

        private void OnEnable()
        {
            Jokoa.GameEvents.HelburuaBeteta += HelburuaBeteta;
            Jokoa.GameEvents.SektoreaAmaitu += SektoreaAmaitu;
        }

        private void OnDisable()
        {
            Jokoa.GameEvents.HelburuaBeteta -= HelburuaBeteta;
            Jokoa.GameEvents.SektoreaAmaitu -= SektoreaAmaitu;
        }

        private void MisioBerria()
        {
            _prest = false;
            _km = null;
            _beteak.Clear();
            if (_berreskuratzekoa != null && _berreskuratzekoa.Eszena != SceneManager.GetActiveScene().name)
            {
                _berreskuratzekoa = null;
            }
        }

        private void Update()
        {
            if (_prest || !SceneManager.GetActiveScene().name.StartsWith("Mision0", System.StringComparison.Ordinal))
            {
                return;
            }

            _km ??= FindAnyObjectByType<LevelManager>();
            JokalariArma arma = FindAnyObjectByType<JokalariArma>();
            if (_km == null || arma == null)
            {
                return;
            }

            GordetzeDatuak d = _berreskuratzekoa;
            _berreskuratzekoa = null;
            if (d != null)
            {
                JokalariBizitza bizitza = arma.GetComponent<JokalariBizitza>();
                bizitza?.Logika.UnekoaEzarri(d.Bizitza);
                arma.Logika.EgoeraEzarri(d.Kargadorea, d.Erreserba);
                // A9: fusila (lortuta badago) eta esku artean zegoen arma.
                if (d.FusilaDu)
                {
                    arma.FusilaLortu(false);
                    arma.FusilLogika.EgoeraEzarri(d.FusilKargadorea, d.FusilErreserba);
                }

                arma.ArmaAldatu(d.Arma == (int)ArmaMota.Fusila && arma.FusilaDu ? ArmaMota.Fusila : ArmaMota.Emp);
                foreach (string id in d.Beteak)
                {
                    if (_km.HelburuaBete(id) == BeteEmaitza.Onartua && !_beteak.Contains(id))
                    {
                        _beteak.Add(id);
                    }
                }

                Debug.Log($"{Marka}_BERRESKURATUA {d.Eszena}: {_beteak.Count} helburu, bizitza {d.Bizitza:0}, EMP {d.Kargadorea}/{d.Erreserba}");
                BorrokaHud.MezuaErakutsi("PARTIDA BERRESKURATUTA");
            }

            // A9: misio bakoitza gutxieneko energiarekin hasten da (0 / 0 gordeta zegoen arren, jokalaria ez da blokeatuta geratzen).
            int gehitua = arma.Logika.GutxienekoaBermatu(ArmaLogika.MisioGutxienekoa);
            if (gehitua > 0)
            {
                Debug.Log($"{Marka}_ENERGIA_BERMATUA +{gehitua} → {arma.Logika.Kargadorean}/{arma.Logika.Erreserba}");
            }

            _prest = true;
            Gorde(SceneManager.GetActiveScene().name, false);
        }

        private void HelburuaBeteta(string id)
        {
            if (!_prest)
            {
                return;
            }

            if (!_beteak.Contains(id))
            {
                _beteak.Add(id);
            }

            JokoEstatistikak.Instantzia.HelburuaBeteta(id);
            Gorde(SceneManager.GetActiveScene().name, true);
        }

        private void SektoreaAmaitu(string sektorea)
        {
            // A8: misio-bonusa hurrengo eszenarik gabe ere (M3 → amaierako zinematika).
            if (_prest)
            {
                JokoEstatistikak.Instantzia.MisioaAmaituta();
            }

            if (_km == null)
            {
                return;
            }

            // A9: azken misioa (hurrengorik gabe): partida osatuta. JARRAITU-k ez du M3 berriro irekiko.
            if (string.IsNullOrEmpty(_km.HurrengoEszena))
            {
                if (_prest)
                {
                    Gorde(SceneManager.GetActiveScene().name, false);
                    PartidaAmaitu();
                }

                return;
            }

            _beteak.Clear();
            Gorde(_km.HurrengoEszena, false);
        }

        /// <summary>Uneko egoera gorde (pausa-menua). False: ez dago misiorik martxan edo idazketak huts egin du.</summary>
        public bool OraingoaGorde() => _prest && Gorde(SceneManager.GetActiveScene().name, true);

        private bool Gorde(string eszena, bool mezua)
        {
            JokalariArma arma = FindAnyObjectByType<JokalariArma>();
            JokalariBizitza bizitza = arma != null ? arma.GetComponent<JokalariBizitza>() : null;
            var d = new GordetzeDatuak
            {
                Eszena = eszena,
                Beteak = _beteak.ToArray(),
                Bizitza = bizitza != null && bizitza.Bizirik ? bizitza.Logika.Unekoa : 100f,
                Kargadorea = arma != null ? arma.Logika.Kargadorean : 8,
                Erreserba = arma != null ? arma.Logika.Erreserba : 24,
                FusilaDu = arma != null && arma.FusilaDu,
                FusilKargadorea = arma != null ? arma.FusilLogika.Kargadorean : Inbentarioak.GameSession.FusilKargadoreHasiera,
                FusilErreserba = arma != null ? arma.FusilLogika.Erreserba : Inbentarioak.GameSession.FusilErreserbaHasiera,
                Arma = arma != null ? (int)arma.Aktiboa : 0,
            };
            JokoEstatistikak.Instantzia.Idatzi(d);
            NukleoakIdatzi(d);
            bool ondo = JokoGordeketa.Gorde(d);
            if (ondo)
            {
                // A11: narratiba partidarekin batera (fitxategi bereizia, bere kontrol-baturarekin). Huts eginez gero, oharra bakarrik.
                Narratiba.NarratibaGordeketa.Gorde(Inbentarioak.GameManager.Saioa.Narratiba);
                Gordetzeak++;
                Debug.Log($"{Marka}_GORDETA {eszena} [{string.Join(",", d.Beteak)}] {d.Bizitza:0} {d.Kargadorea}/{d.Erreserba}");
                if (mezua)
                {
                    BorrokaHud.MezuaErakutsi("PARTIDA GORDETA");
                }
            }

            return ondo;
        }
    }
}
