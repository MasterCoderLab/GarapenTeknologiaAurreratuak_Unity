using System.Collections.Generic;
using Eclipse.Borroka;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A8: partidaren puntuazioa eta estatistikak (eszena guztietan bizi da, DontDestroyOnLoad). Munstroen heriotzak Etsaia.EdozeinHil
    /// gertaeratik; helburuak eta misioak JokoGordetzailea-tik (berreskuratzean ez dira berriro saritzen); denbora misioetan bakarrik
    /// (pausan geldi). Partida gordean idazten eta handik berrezartzen da.
    /// </summary>
    public sealed class JokoEstatistikak : MonoBehaviour
    {
        private const string Marka = "ECL_PUNTUAZIOA";
        private static JokoEstatistikak _instantzia;
        private readonly HashSet<string> _sarituak = new HashSet<string>();
        private float _misioDenbora;

        public static JokoEstatistikak Instantzia
        {
            get
            {
                if (_instantzia == null)
                {
                    var o = new GameObject("ECLIPSE_JokoEstatistikak");
                    DontDestroyOnLoad(o);
                    _instantzia = o.AddComponent<JokoEstatistikak>();
                }

                return _instantzia;
            }
        }

        /// <summary>Instantzia sortu gabe (HUD-ak irakurtzeko).</summary>
        public static JokoEstatistikak Unekoa => _instantzia;

        public PuntuazioLogika Logika { get; } = new PuntuazioLogika();

        public float Denbora { get; private set; }

        public int Heriotzak { get; private set; }

        public string DenboraTestua => $"{(int)(Denbora / 60f):00}:{(int)(Denbora % 60f):00}";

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
                Instantzia._misioDenbora = 0f;
            }
        }

        private void OnEnable() => Etsaia.EdozeinHil += MunstroaHilda;

        private void OnDisable() => Etsaia.EdozeinHil -= MunstroaHilda;

        private void Update()
        {
            if (SceneManager.GetActiveScene().name.StartsWith("Mision0", System.StringComparison.Ordinal))
            {
                Denbora += Time.deltaTime;
                _misioDenbora += Time.deltaTime;
            }
        }

        private void MunstroaHilda(Etsaia etsaia)
        {
            string izena = etsaia != null ? etsaia.name : string.Empty;
            int oinarria = izena.Contains("Bortitza") ? 250 : izena.Contains("Azkarra") ? 150 : PuntuazioLogika.MunstroPuntuak;
            int p = Logika.MunstroaHilda(Time.time, oinarria);
            Debug.Log($"{Marka}_HILKETA {izena} +{p} (x{Logika.Konboa}) = {Logika.Puntuak}");
        }

        /// <summary>Helburua beteta (behin bakarrik misio eta helburu bakoitzeko, misioa berrabiarazita ere).</summary>
        public void HelburuaBeteta(string id)
        {
            if (_sarituak.Add($"{SceneManager.GetActiveScene().name}:{id}"))
            {
                int p = Logika.HelburuaBeteta();
                BorrokaHud.MezuaErakutsi($"HELBURUA BETETA   +{p}");
                Debug.Log($"{Marka}_HELBURUA {id} +{p} = {Logika.Puntuak}");
            }
        }

        /// <summary>Misioa amaituta: bonusa (denbora-saria barne), behin bakarrik.</summary>
        public void MisioaAmaituta()
        {
            string eszena = SceneManager.GetActiveScene().name;
            if (_sarituak.Add($"{eszena}:#misioa"))
            {
                int p = Logika.MisioaAmaituta(_misioDenbora);
                BorrokaHud.MezuaErakutsi($"MISIOA BETETA   +{p}", new Color(1f, 0.72f, 0.2f));
                Debug.Log($"{Marka}_MISIOA {eszena} +{p} ({_misioDenbora:0} s) = {Logika.Puntuak}");
            }
        }

        /// <summary>A9: datu-nukleoa bilduta (LevelManager-ek behin bakarrik deitzen du nukleo bakoitzeko): puntuak eta, misioko azkena bada, bilduma-bonusa.</summary>
        public void NukleoaBildu(string id, int bilduta, int guztira)
        {
            int p = Logika.NukleoaBildu(bilduta, guztira);
            bool osatua = p > PuntuazioLogika.NukleoPuntuak;
            BorrokaHud.MezuaErakutsi(osatua ? $"BILDUMA OSATUA {bilduta}/{guztira}   +{p}" : $"DATU-NUKLEOA {bilduta}/{guztira}   +{p}",
                osatua ? new Color(1f, 0.72f, 0.2f) : new Color(0.45f, 0.9f, 1f));
            Debug.Log($"{Marka}_NUKLEOA {id} {bilduta}/{guztira} +{p} = {Logika.Puntuak}");
        }

        public void HeriotzaGehitu() => Heriotzak++;

        /// <summary>Partida berria: dena zerotik.</summary>
        public void Berrabiarazi()
        {
            Logika.Berrezarri(0, 0, 0, 0, 1);
            Denbora = 0f;
            Heriotzak = 0;
            _sarituak.Clear();
        }

        /// <summary>Gordetzeko datuak bete.</summary>
        public void Idatzi(GordetzeDatuak d)
        {
            d.Puntuak = Logika.Puntuak;
            d.Hilketak = Logika.Hilketak;
            d.Helburuak = Logika.Helburuak;
            d.Misioak = Logika.Misioak;
            d.KonboMax = Logika.KonboMax;
            d.Heriotzak = Heriotzak;
            d.Denbora = Denbora;
        }

        /// <summary>Partida gordetik berrezarri (JARRAITU): betetako helburuak eta misioak ez dira berriro saritzen.</summary>
        public void Berrezarri(GordetzeDatuak d)
        {
            Logika.Berrezarri(d.Puntuak, d.Hilketak, d.Helburuak, d.Misioak, d.KonboMax);
            Heriotzak = Mathf.Max(0, d.Heriotzak);
            Denbora = Mathf.Max(0f, d.Denbora);
            _sarituak.Clear();
            foreach (string id in d.Beteak ?? System.Array.Empty<string>())
            {
                _sarituak.Add($"{d.Eszena}:{id}");
            }
        }
    }
}
