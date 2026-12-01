using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Hud;
using Eclipse.Inbentarioak;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Eclipse.Misioak
{
    /// <summary>
    /// Sektore bakoitzeko bat: misioaren hasiera, helburuak, blokeoak eta irteera. Jokalaria Spawn_Jokalaria puntuan sortzen du.
    /// Oraingoz esploratzailea erabiltzen du. HUD-a HudKudeatzailea da; OnGUI zaharra hark huts egiten badu bakarrik marrazten da.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        [Serializable]
        public sealed class FaseDatuak
        {
            public string Deskribapena;
            public string[] Helburuak;
        }

        [SerializeField] private string _misioIzena;
        [SerializeField] private string _sektorea;
        [SerializeField] private string _hurrengoEszena;
        [SerializeField] private Transform _spawn;
        [SerializeField] private List<FaseDatuak> _faseak = new List<FaseDatuak>();

        private MisioLogika _logika;
        private int _bildumak;
        private int _bildumakGuztira;
        private string _oharra;
        private float _oharraAmaiera;
        private bool _amaierakoa;

        public string MisioIzena => _misioIzena;

        public MisioLogika Logika => _logika;

        public bool MisioaAmaituta => _amaierakoa;

        /// <summary>Hurrengo misioaren eszena (hutsik azken misioan).</summary>
        public string HurrengoEszena => _hurrengoEszena;

        public Vector3 SpawnPuntua => _spawn != null ? _spawn.position : transform.position;

        public int Bildumak => _bildumak;

        public int BildumakGuztira => _bildumakGuztira;

        /// <summary>Oraingo oharra, edo null iraungi bada.</summary>
        public string UnekoOharra => Time.time < _oharraAmaiera ? _oharra : null;

        /// <summary>HUD berria martxan dago: OnGUI zaharrak ez du marrazten.</summary>
        public bool HudAktibo { get; set; }

        /// <summary>Mapa edo inbentarioa irekita: terminalek ez dute E tekla irakurtzen.</summary>
        public bool InterfazeaIrekita { get; set; }

        private void Awake()
        {
            // A11: geruza narratiboak (NarratibaMisioa) faseak ordezka ditzake (helburu narratiboak); batch probetan ez.
            Narratiba.NarratibaMisioa narratiba = Narratiba.NarratibaMisioa.Desgaituta ? null : Narratiba.NarratibaMisioa.Kargatu(gameObject.scene.name);
            if (narratiba != null && narratiba.Faseak.Count > 0)
            {
                _faseak = narratiba.Faseak.Select(f => new FaseDatuak { Deskribapena = f.Deskribapena, Helburuak = f.Helburuak.ToArray() }).ToList();
                Debug.Log($"ECL_MISIOA_NARRATIBA {gameObject.scene.name}: {_faseak.Count} fase narratibo");
            }

            _logika = new MisioLogika(_faseak.Select(fasea => new MisioFasea(fasea.Deskribapena, fasea.Helburuak)));
            _bildumakGuztira = FindObjectsByType<MisioBilduma>(FindObjectsInactive.Exclude).Length;
        }

        private void Start()
        {
            NukleoakBerreskuratu();
            JokalariaSortu();
            HudaSortu();
            GameEvents.JakinaraziSektoreaHasi(_sektorea);
            Debug.Log($"ECL_MISIOA_HASI {_misioIzena}");
        }

        /// <summary>A11 audioa: misioaren helburu guztiak beteta (adib. M3-ko ihesaren musika).</summary>
        public bool HelburuakBeteta => _logika != null && _logika.Amaituta;

        /// <summary>A11: helburua uneko fasean dago eta oraindik ez dago beteta.</summary>
        public bool Aktiboa(string id) => _logika != null && _logika.Aktibo(id);

        /// <summary>Terminal batek bere helburua betetzea eskatzen du.</summary>
        public BeteEmaitza HelburuaBete(string id)
        {
            BeteEmaitza emaitza = _logika.Bete(id);
            if (emaitza == BeteEmaitza.Onartua)
            {
                Debug.Log($"ECL_MISIOA_HELBURUA {id}");
                GameEvents.JakinaraziHelburuaBeteta(id);
                OharraErakutsi(_logika.Amaituta ? "Misioa beteta: joan irteerara" : _logika.UnekoDeskribapena);
            }
            else if (emaitza == BeteEmaitza.EzDagokio)
            {
                OharraErakutsi($"Oraindik ez. {_logika.UnekoDeskribapena}");
            }

            return emaitza;
        }

        public void BildumaLortu(string id)
        {
            _bildumak++;
            bool berria = GameManager.Saioa.BildumaErregistratu($"{SceneManager.GetActiveScene().name}/{id}");
            // A9: HUD-arekin, saria mezu bakarrean (JokoEstatistikak: "DATU-NUKLEOA n/N +150"); oharra OnGUI zaharrean bakarrik (bikoizturik ez).
            if (!HudAktibo)
            {
                OharraErakutsi($"Datu-nukleoa: {_bildumak} / {_bildumakGuztira}");
            }
            // A9: puntuak (eta misioko azkena bada, bilduma-bonusa); berreskuratutako nukleoek ez dute berriro saritzen.
            if (berria)
            {
                JokoEstatistikak.Instantzia.NukleoaBildu(id, _bildumak, _bildumakGuztira);
            }
        }

        /// <summary>
        /// A9: misio honetan lehendik bildutako nukleoak (misioa berrabiarazita edo partida gordetik) desaktibatu eta zenbatu, berriro saritu gabe.
        /// Misioaren nukleo kopurua saioan erregistratzen da (inbentarioa eta garaipeneko estatistikak).
        /// </summary>
        private void NukleoakBerreskuratu()
        {
            string eszena = SceneManager.GetActiveScene().name;
            GameManager.Saioa.GuztiraEzarri(eszena, _bildumakGuztira);
            foreach (MisioBilduma bilduma in FindObjectsByType<MisioBilduma>(FindObjectsInactive.Exclude))
            {
                if (GameManager.Saioa.Bilduta($"{eszena}/{bilduma.name}"))
                {
                    bilduma.gameObject.SetActive(false);
                    _bildumak++;
                }
            }

            if (_bildumak > 0)
            {
                Debug.Log($"ECL_MISIOA_NUKLEOAK_BERRESKURATUTA {_bildumak} / {_bildumakGuztira}");
            }
        }

        /// <summary>Jokalaria irteerara iritsi da. Misioa amaitu gabe badago, ez da ezer gertatzen.</summary>
        public void IrteeraLortu()
        {
            if (_amaierakoa)
            {
                return;
            }

            if (!_logika.Amaituta)
            {
                OharraErakutsi(_logika.UnekoDeskribapena);
                return;
            }

            _amaierakoa = true;
            Debug.Log($"ECL_MISIOA_OK {_misioIzena}");
            GameEvents.JakinaraziSektoreaAmaitu(_sektorea);
            HurrengoaKargatu();
        }

        /// <summary>HUD-ak huts egiten badu ere misioak jarraitu behar du: orduan OnGUI zaharra geratzen da.</summary>
        private void HudaSortu()
        {
            try
            {
                HudKudeatzailea.Sortu(this);
                HudAktibo = true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"ECL_HUD_ERROR {salbuespena}");
                HudAktibo = false;
            }
        }

        private void JokalariaSortu()
        {
            if (FindAnyObjectByType<CharacterController>() != null || _spawn == null)
            {
                return;
            }

            Physics.SyncTransforms();
            // A13.2: sarrerako esklusa badago (M2, M3), jokalaria haren ganberan sortzen da (iristean, irteerako pose berean).
            Vector3 oinak = _spawn.position;
            Quaternion biraketa = _spawn.rotation;
            MisioTrantsizioa.SpawnGainidatzi(ref oinak, ref biraketa);
            if (!Proba.EsploratzaileKontrola.PosizioaLibre(oinak, out Vector3 posizioa))
            {
                Debug.LogError($"ECL_MISIOA_ERROR {oinak} ez dago libre.");
                return;
            }

            Proba.EsploratzaileKontrola kontrola = Proba.EsploratzaileKontrola.Sortu(posizioa, biraketa);
            MisioTrantsizioa.JokalariaSortuta(kontrola);
            Debug.Log($"ECL_JOKALARIA_SORTUTA {posizioa} cc={FindAnyObjectByType<CharacterController>() != null} debug={Debug.isDebugBuild}");
        }

        private void HurrengoaKargatu()
        {
            if (string.IsNullOrEmpty(_hurrengoEszena))
            {
                OharraErakutsi("ECLIPSE: instalaziotik ihes egin duzu");
                return;
            }

            // A13.2: irteerako esklusa badago, trantsizio fisikoa (karga asinkronoa presio-zikloan). Bestela, lehengo karga.
            if (MisioTrantsizioa.Kargatu(_hurrengoEszena))
            {
                return;
            }

#if UNITY_EDITOR
            // Editorean Build Settings-en egon gabe karga daiteke.
            EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Eclipse/Eszenak/{_hurrengoEszena}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            if (Application.CanStreamedLevelBeLoaded(_hurrengoEszena))
            {
                SceneManager.LoadScene(_hurrengoEszena);
            }
            else
            {
                Debug.LogError($"ECL_MISIOA_ERROR {_hurrengoEszena} ez dago Build Profile-an.");
            }
#endif
        }

        private void OharraErakutsi(string testua)
        {
            _oharra = testua;
            _oharraAmaiera = Time.time + 4f;
        }

        private void OnGUI()
        {
            if (_logika == null || HudAktibo)
            {
                return;
            }

            string helburua = _logika.Amaituta
                ? "Joan irteerara"
                : _logika.FasekoGuztiak > 1
                    ? $"{_logika.UnekoDeskribapena} ({_logika.FasekoBeteak}/{_logika.FasekoGuztiak})"
                    : _logika.UnekoDeskribapena;
            GUI.Label(new Rect(10f, 34f, 900f, 24f), $"{_misioIzena}  |  {helburua}");
            if (_bildumakGuztira > 0)
            {
                GUI.Label(new Rect(10f, 56f, 400f, 24f), $"Datu-nukleoak: {_bildumak} / {_bildumakGuztira}");
            }

            if (Time.time < _oharraAmaiera)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.75f, 600f, 24f), _oharra);
            }
        }

#if UNITY_EDITOR
        /// <summary>Editoreko tresnarako: datuak bateratu eta zerbait aldatu den esan.</summary>
        public bool Konfiguratu(string misioIzena, string sektorea, string hurrengoa, Transform spawn, IReadOnlyList<FaseDatuak> faseak)
        {
            // Unity-k null kate hutsa bezala serializatzen du: bestela aldaketa bat agertuko litzateke beti.
            hurrengoa ??= string.Empty;
            bool berdina = _misioIzena == misioIzena && _sektorea == sektorea && _hurrengoEszena == hurrengoa && _spawn == spawn
                           && _faseak.Count == faseak.Count
                           && _faseak.Zip(faseak, (a, b) => a.Deskribapena == b.Deskribapena && a.Helburuak.SequenceEqual(b.Helburuak)).All(x => x);
            if (berdina)
            {
                return false;
            }

            _misioIzena = misioIzena;
            _sektorea = sektorea;
            _hurrengoEszena = hurrengoa;
            _spawn = spawn;
            _faseak = faseak.ToList();
            return true;
        }
#endif
    }
}
