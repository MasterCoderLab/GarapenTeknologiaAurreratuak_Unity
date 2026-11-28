using System.Collections.Generic;
using Eclipse.Borroka;
using Eclipse.Jokalaria;
using Eclipse.Npc;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Jokoa
{
    /// <summary>Musika-egoerak (A11 audioa v2).</summary>
    public enum MusikaEgoera
    {
        Isilik,
        Menua,
        Esplorazioa,
        Tentsioa,
        Borroka,
        Erreaktorea,
        Ihesa,
    }

    /// <summary>
    /// A11 audioa v2 (28/11): musika egoeraren arabera eta nahasketa (Audio Mixer-ik ez dago proiektuan: kategoriak kodean).
    /// <list type="bullet">
    /// <item>Egoerak: menua; misioan esplorazioa isiluneekin (≈100 s musika, ≈50 s isilik), tentsioa (etsai bizia 22 m-ra), borroka (etsaia
    /// jokalariaren atzetik edo erasoan 30 m-ra; 6 s irauten du), erreaktorea (M3) eta ihesa (M3 osatuta). Sarreran isilik (ahotsak).</item>
    /// <item>Bi iturri gurutzatuta (2,5 s; borrokara 1 s). Bolumena: egoeraren oinarria × JokoAukerak.Musika × apaltzea (ahotsa: 0,4;
    /// panel narratiboa: 0,6).</item>
    /// <item>NPC eta munstroei oinatsak gehitzen dizkie (0,5 s-ro begiratuta: gerora sortutakoak ere).</item>
    /// </list>
    /// v1-ean (A/B) musika isilik eta oinats-gehitzerik ez. v2 ↔ v3 aldatzean uneko egoeraren musika berriz kargatzen da.
    /// v3: helburu bat osatzean seinale bat (GameEvents.HelburuaBeteta; eszena hasi berritan ez, partida berreskuratzean ez entzuteko).
    /// Batch-ean ez da sortzen.
    /// </summary>
    public sealed class AudioaKudeatzailea : MonoBehaviour
    {
        private const float Gurutzatzea = 2.5f;

        private static AudioaKudeatzailea _instantzia;
        private readonly AudioSource[] _iturriak = new AudioSource[2];
        private int _aktiboa;
        private MusikaEgoera _unekoa = MusikaEgoera.Isilik;
        private float _azkenBorroka = -100f;
        private float _azkenTentsioa = -100f;
        private float _misioHasiera;
        private string _eszena;
        private float _azkenBilaketa;
        private readonly List<Etsaia> _etsaiak = new List<Etsaia>();
        private EsploratzaileKontrola _jokalaria;
        private float _apaltzea = 1f;
        private int _bertsioa;
        private float _azkenHelburuSoinua = -10f;
        private float _helburuSoinuaNoiz = -1f;

        /// <summary>Uneko musika-egoera (probetarako) eta behartzea (null: automatikoa).</summary>
        public static MusikaEgoera Unekoa => _instantzia != null ? _instantzia._unekoa : MusikaEgoera.Isilik;

        public static MusikaEgoera? Behartu { get; set; }

        /// <summary>Giroaren apaltzea (GelaGiroak): ahotsa entzuten denean 0,6.</summary>
        public static float GiroApaltzea { get; private set; } = 1f;

        /// <summary>Musikaren bolumen eraginkorra (probetarako).</summary>
        public static float MusikaBolumena => _instantzia != null && _instantzia._iturriak[_instantzia._aktiboa] != null ? _instantzia._iturriak[_instantzia._aktiboa].volume : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Garbitu()
        {
            _instantzia = null;
            Behartu = null;
            GiroApaltzea = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Sortu()
        {
            if (Application.isBatchMode || _instantzia != null)
            {
                return;
            }

            var o = new GameObject("AudioaKudeatzailea");
            DontDestroyOnLoad(o);
            _instantzia = o.AddComponent<AudioaKudeatzailea>();
        }

        private void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                _iturriak[i] = gameObject.AddComponent<AudioSource>();
                _iturriak[i].playOnAwake = false;
                _iturriak[i].loop = true;
                _iturriak[i].spatialBlend = 0f;
                _iturriak[i].priority = 0;
                _iturriak[i].ignoreListenerPause = true;
                _iturriak[i].volume = 0f;
            }
        }

        private void OnEnable()
        {
            GameEvents.HelburuaBeteta += HelburuaBeteta;
        }

        private void OnDisable()
        {
            GameEvents.HelburuaBeteta -= HelburuaBeteta;
        }

        private void HelburuaBeteta(string id)
        {
            if (SoinuLaguntzailea.Bertsioa < 3 || Time.timeSinceLevelLoad < 2f || Time.unscaledTime - _azkenHelburuSoinua < 0.6f)
            {
                return;
            }

            // 0,35 s geroago: terminalaren erantzunaren ondoren entzun dadin (ez gainjarrita).
            _azkenHelburuSoinua = Time.unscaledTime;
            _helburuSoinuaNoiz = Time.unscaledTime + 0.35f;
        }

        private static float Oinarria(MusikaEgoera e)
        {
            switch (e)
            {
                case MusikaEgoera.Menua: return 0.55f;
                case MusikaEgoera.Esplorazioa: return 0.32f;
                case MusikaEgoera.Tentsioa: return 0.42f;
                case MusikaEgoera.Borroka: return 0.55f;
                case MusikaEgoera.Erreaktorea: return 0.42f;
                case MusikaEgoera.Ihesa: return 0.6f;
                default: return 0f;
            }
        }

        private void Update()
        {
            string eszena = SceneManager.GetActiveScene().name;
            if (eszena != _eszena)
            {
                _eszena = eszena;
                _misioHasiera = Time.unscaledTime;
                _etsaiak.Clear();
                _jokalaria = null;
            }

            if (Time.unscaledTime - _azkenBilaketa > 0.5f)
            {
                _azkenBilaketa = Time.unscaledTime;
                Bilatu();
            }

            // Apaltzea (ducking): ahotsa (sistema, irratia, dokumentuak) eta panel narratiboak.
            float nahi = SoinuLaguntzailea.AhotsaEntzuten ? 0.4f : Narratiba.NarratibaKudeatzailea.Irekita ? 0.6f : 1f;
            _apaltzea = Mathf.MoveTowards(_apaltzea, nahi, Time.unscaledDeltaTime * (nahi < _apaltzea ? 3f : 0.8f));
            GiroApaltzea = Mathf.Lerp(0.6f, 1f, (_apaltzea - 0.4f) / 0.6f);

            MusikaEgoera egoera = SoinuLaguntzailea.V2 ? (Behartu ?? Kalkulatu(eszena)) : MusikaEgoera.Isilik;
            if (egoera != _unekoa)
            {
                Aldatu(egoera);
            }
            else if (_bertsioa != SoinuLaguntzailea.Bertsioa && _unekoa != MusikaEgoera.Isilik)
            {
                // v2 ↔ v3: egoera bera, beste bertsioko pista (gurutzatuta).
                Aldatu(_unekoa);
            }

            _bertsioa = SoinuLaguntzailea.Bertsioa;
            if (_helburuSoinuaNoiz > 0f && Time.unscaledTime >= _helburuSoinuaNoiz)
            {
                _helburuSoinuaNoiz = -1f;
                SoinuLaguntzailea.Jo2D(SoinuLaguntzailea.V3Karpeta + "Interfazea/Helburua_Osatuta", 0.7f);
            }

            float oinarria = Oinarria(_unekoa) * JokoAukerak.Musika * _apaltzea;
            float abiadura = Time.unscaledDeltaTime / (_unekoa == MusikaEgoera.Borroka ? 1f : Gurutzatzea);
            for (int i = 0; i < 2; i++)
            {
                AudioSource s = _iturriak[i];
                float helburua = i == _aktiboa && _unekoa != MusikaEgoera.Isilik ? oinarria : 0f;
                s.volume = Mathf.MoveTowards(s.volume, helburua, abiadura * Mathf.Max(0.05f, oinarria));
                if (s.volume <= 0.0001f && s.isPlaying && i != _aktiboa)
                {
                    s.Stop();
                }
            }
        }

        private void Aldatu(MusikaEgoera egoera)
        {
            _unekoa = egoera;
            if (egoera == MusikaEgoera.Isilik)
            {
                return;
            }

            AudioClip klipa = SoinuLaguntzailea.Klipa($"{SoinuLaguntzailea.V2Karpeta}Musika/Musika_{egoera}");
            if (klipa == null)
            {
                return;
            }

            AudioSource unekoa = _iturriak[_aktiboa];
            if (unekoa.clip == klipa && unekoa.isPlaying)
            {
                return;
            }

            _aktiboa = 1 - _aktiboa;
            AudioSource berria = _iturriak[_aktiboa];
            berria.clip = klipa;
            berria.volume = 0f;
            berria.time = egoera == MusikaEgoera.Borroka || egoera == MusikaEgoera.Ihesa ? 0f : Random.Range(0f, klipa.length * 0.5f);
            berria.Play();
        }

        private MusikaEgoera Kalkulatu(string eszena)
        {
            if (eszena.StartsWith("A11_Sarrera", System.StringComparison.Ordinal))
            {
                return MusikaEgoera.Isilik;
            }

            bool misioa = eszena.StartsWith("Mision0", System.StringComparison.Ordinal);
            if (!misioa && _jokalaria == null)
            {
                // Jokalaririk gabeko eszenak: menua (hasiera) edo zinematikak.
                return eszena.Contains("Hasiera") || eszena.Contains("Menua") || eszena.StartsWith("00", System.StringComparison.Ordinal)
                    ? MusikaEgoera.Menua : MusikaEgoera.Isilik;
            }

            // Etsaiak: borroka (atzetik/erasoan) edo tentsioa (gertu).
            if (_jokalaria != null)
            {
                Vector3 p = _jokalaria.transform.position;
                foreach (Etsaia e in _etsaiak)
                {
                    if (e == null || !e.Bizirik)
                    {
                        continue;
                    }

                    float d = Vector3.Distance(e.transform.position, p);
                    if ((e.Egoera == EtsaiEgoera.Jarraitu || e.Egoera == EtsaiEgoera.Eraso) && d < 30f)
                    {
                        _azkenBorroka = Time.time;
                    }
                    else if (d < 22f)
                    {
                        _azkenTentsioa = Time.time;
                    }
                }
            }

            if (Time.time - _azkenBorroka < 6f)
            {
                return MusikaEgoera.Borroka;
            }

            if (eszena.StartsWith("Mision03", System.StringComparison.Ordinal))
            {
                Misioak.LevelManager lm = FindAnyObjectByType<Misioak.LevelManager>();
                return lm != null && lm.HelburuakBeteta ? MusikaEgoera.Ihesa : MusikaEgoera.Erreaktorea;
            }

            if (Time.time - _azkenTentsioa < 4f)
            {
                return MusikaEgoera.Tentsioa;
            }

            if (!misioa)
            {
                return MusikaEgoera.Isilik;
            }

            // Esplorazioa isiluneekin: 8 s isilik hasieran, gero 100 s musika / 50 s isilik.
            float t = Time.unscaledTime - _misioHasiera - 8f;
            if (t < 0f)
            {
                return MusikaEgoera.Isilik;
            }

            return t % 150f < 100f ? MusikaEgoera.Esplorazioa : MusikaEgoera.Isilik;
        }

        private void Bilatu()
        {
            if (_jokalaria == null)
            {
                _jokalaria = FindAnyObjectByType<EsploratzaileKontrola>();
            }

            _etsaiak.Clear();
            _etsaiak.AddRange(FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude));
            if (!SoinuLaguntzailea.V2)
            {
                return;
            }

            // Oinatsak NPC eta munstroei (behin bakarrik; GehituNpc idenpotentea da).
            foreach (Etsaia e in _etsaiak)
            {
                if (e != null && e.GetComponent<OinatsSoinuak>() == null)
                {
                    OinatsSoinuak.GehituNpc(e.gameObject, OinatsMota.Munstroa);
                }
            }

            foreach (NpcKontrola n in FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude))
            {
                if (n.GetComponent<OinatsSoinuak>() == null)
                {
                    OinatsSoinuak.GehituNpc(n.gameObject, n.Rola == NpcRola.Soldadua ? OinatsMota.Soldadua : OinatsMota.Zientzialaria);
                }
            }
        }
    }
}
