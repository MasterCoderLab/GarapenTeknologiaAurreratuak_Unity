using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Jokoa
{
    /// <summary>Soinu-mota: zein bolumen-aukerarekin biderkatzen den (JokoAukerak).</summary>
    public enum SoinuMota
    {
        Efektua,
        Musika,
        Ahotsa,
    }

    /// <summary>
    /// A11: soinu laguntzailea: Resources/Audioa-ko klipak izenez (cachearekin) eta 2D soinuak (interfazea, musika laburrak, ahotsak)
    /// iturri-multzo txiki batekin. Bolumena JokoAukerak-ekin (Efektuak / Musika); orokorra AudioListener-ak aplikatzen du.
    /// Ahotsak iturri bereizi batean: bakarra aldi berean (berri batek aurrekoa gelditzen du), eta geldi daiteke (dokumentua ixtean).
    /// </summary>
    public static class SoinuLaguntzailea
    {
        private const int IturriKopurua = 6;
        private static readonly Dictionary<string, AudioClip> Cachea = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, AudioClip[]> MultzoCachea = new Dictionary<string, AudioClip[]>();
        private static AudioSource[] _iturriak;
        private static AudioSource _ahotsa;
        private static int _hurrengoa;

        /// <summary>A11 audioa v2 (28/11): Resources/Audioa/A11v2 (sintesi propioa).</summary>
        public const string V2Karpeta = "Audioa/A11v2/";

        /// <summary>
        /// A11.10 audioa v3 (28/11): Resources/Audioa/A11v3, grabazio errealak (CC0) prozesaketa arinarekin. Izen berak v2-k (eta v1-eko
        /// interfazeak) bezala: v3-k ordezkoa duenean hura, bestela v2 (edo v1 UI). Gertaera berriak (terminala, helburua, hesia, munstroaren
        /// ahotsa) v3-n bakarrik daude.
        /// </summary>
        public const string V3Karpeta = "Audioa/A11v3/";
        private const string V1UiKarpeta = "Audioa/A11/UI/";
        private static readonly HashSet<string> Ezdaudenak = new HashSet<string>();

        /// <summary>
        /// Soinu-bertsioa (A/B/C): 1 = v1 (lehengoak), 2 = v2 (sintesia), 3 = v3 (grabazio errealak). JokoAukerak-en gordeta (QA saioan
        /// memorian: erabiltzailearen hobespenak ez dira ukitzen).
        /// </summary>
        public static int Bertsioa { get; private set; } = 3;

        /// <summary>v2 sistema aktibo (v2 edo v3): kontaktu-oinatsak, gelen giroak, musika-egoerak, NPC-en oinatsak.</summary>
        public static bool V2 => Bertsioa >= 2;

        /// <summary>v1 klipen izena → v2 taldea (aurrizkia, aldaera-kopurua): katana, EMP, fusila eta inpaktuak.</summary>
        private static readonly Dictionary<string, (string Aurrizkia, int Kopurua)> V2Mapa = new Dictionary<string, (string, int)>
        {
            ["SFX_Katana_Atera"] = ("Katana/Katana_Atera", 0),
            ["SFX_Katana_Gorde"] = ("Katana/Katana_Gorde", 0),
            ["SFX_Katana_Txistu_1"] = ("Katana/Katana_Txistu_", 4),
            ["SFX_Katana_Txistu_2"] = ("Katana/Katana_Txistu_", 4),
            ["SFX_Katana_Txistu_3"] = ("Katana/Katana_Txistu_", 4),
            ["SFX_Katana_TxistuAstuna"] = ("Katana/Katana_TxistuAstuna", 0),
            ["SFX_Katana_Kolpea_1"] = ("Katana/Katana_Kolpea_Haragia_", 3),
            ["SFX_Katana_Kolpea_2"] = ("Katana/Katana_Kolpea_Haragia_", 3),
            ["SFX_Katana_Metala"] = ("Katana/Katana_Kolpea_Metala_", 2),
            ["SFX_Katana_Karga"] = ("Katana/Katana_Karga", 0),
            ["SFX_Emp_Tiroa"] = ("Emp/Emp_Tiroa_", 3),
            ["SFX_Emp_Tiroa_v2"] = ("Emp/Emp_Tiroa_", 3),
            ["SFX_Emp_Hutsik"] = ("Emp/Emp_Hutsik", 0),
            ["SFX_Emp_Birkarga"] = ("Emp/Emp_Birkarga", 0),
            ["SFX_Fusila_Tiroa"] = ("Fusila/Fusila_Tiroa_", 3),
            ["SFX_Fusila_Hutsik"] = ("Fusila/Fusila_Hutsik", 0),
            ["SFX_Fusila_Birkarga"] = ("Fusila/Fusila_Birkarga", 0),
            ["SFX_Inpaktua"] = ("Inpaktuak/Inpaktua_Metala_", 3),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Garbitu()
        {
            _iturriak = null;
            _ahotsa = null;
            _hurrengoa = 0;
            Ezdaudenak.Clear();
            Bertsioa = JokoAukerak.SoinuBertsioa;
            AzkenKlipa = string.Empty;
        }

        /// <summary>A/B/C: soinu-bertsioa aldatu (1..3) eta JokoAukerak-en gorde.</summary>
        public static void BertsioaEzarri(int bertsioa)
        {
            Bertsioa = Mathf.Clamp(bertsioa, 1, 3);
            JokoAukerak.SoinuBertsioa = Bertsioa;
        }

        /// <summary>Hurrengo bertsioa (norabidea: +1 / -1), 1..3 zirkularra (aukeren menuan).</summary>
        public static void BertsioaAldatu(int norabidea) => BertsioaEzarri((Bertsioa - 1 + (norabidea < 0 ? 2 : 1)) % 3 + 1);

        /// <summary>Lehengo A/B APIa (probak): true → v2, false → v1.</summary>
        public static void V2Ezarri(bool v2) => BertsioaEzarri(v2 ? 2 : 1);

        /// <summary>Menuko testua.</summary>
        public static string BertsioIzena => Bertsioa == 3 ? "V3 · GRABAZIOAK" : Bertsioa == 2 ? "V2 · SINTESIA" : "V1 · LEHENGOA";

        /// <summary>v2 edo v1-eko interfaze-bide baten v3 ordezkoaren bidea (null: ez dagokio v3-rik).</summary>
        public static string V3Bidea(string bidea)
        {
            if (string.IsNullOrEmpty(bidea))
            {
                return null;
            }

            if (bidea.StartsWith(V2Karpeta, System.StringComparison.Ordinal))
            {
                return V3Karpeta + bidea.Substring(V2Karpeta.Length);
            }

            return bidea.StartsWith(V1UiKarpeta, System.StringComparison.Ordinal) ? V3Karpeta + "UI/" + bidea.Substring(V1UiKarpeta.Length) : null;
        }

        /// <summary>v2 aktibo badago eta klipak ordezkoa badu, v2-ko aldaera bat (ausaz); bestela jatorrizkoa.</summary>
        public static AudioClip Ordezkatu(AudioClip v1)
        {
            if (!V2 || v1 == null || !V2Mapa.TryGetValue(v1.name, out (string Aurrizkia, int Kopurua) d))
            {
                return v1;
            }

            if (d.Kopurua <= 0)
            {
                return Klipa(V2Karpeta + d.Aurrizkia) ?? v1;
            }

            AudioClip[] m = Multzoa(V2Karpeta + d.Aurrizkia, d.Kopurua);
            return m.Length > 0 ? m[Random.Range(0, m.Length)] : v1;
        }

        /// <summary>
        /// Klip bat Resources-etik (adib. "Audioa/A11/UI/UI_Aukera"). v3 aktibo eta ordezkoa badago (V3Bidea), hura. Null: ez dago.
        /// </summary>
        private const string V1AhotsKarpeta = "Audioa/A11/Ahotsak/";

        /// <summary>A11.12: Piper ahotsen karpeta (Resources): Ahotsak/ (narratiba) eta Elkarrizketak/ (elkarrizketa__nodoa).</summary>
        public const string PiperKarpeta = "Audioa/A11Piper/";

        /// <summary>A11.12: elkarrizketa-nodo baten ahotsa (Piper aukeratuta eta klipa badago); bestela null.</summary>
        public static AudioClip ElkarrizketaKlipa(string elkarrizketa, string nodoa) =>
            JokoAukerak.AhotsakPiper && !string.IsNullOrEmpty(elkarrizketa) && !string.IsNullOrEmpty(nodoa)
                ? Kargatu(PiperKarpeta + "Elkarrizketak/" + elkarrizketa + "__" + nodoa)
                : null;

        public static AudioClip Klipa(string bidea)
        {
            if (string.IsNullOrEmpty(bidea))
            {
                return null;
            }

            // A11.12: narratibako ahotsak (Audioa/A11/Ahotsak/Ahotsa_*, irakaslearen silabak izan ezik) Piper bertsioarekin, aukeratuta badago.
            if (JokoAukerak.AhotsakPiper && bidea.StartsWith(V1AhotsKarpeta, System.StringComparison.Ordinal)
                && !bidea.StartsWith(V1AhotsKarpeta + "Ahotsa_Irakaslea_", System.StringComparison.Ordinal))
            {
                AudioClip kp = Kargatu(PiperKarpeta + "Ahotsak/" + bidea.Substring(V1AhotsKarpeta.Length));
                if (kp != null)
                {
                    return kp;
                }
            }

            if (Bertsioa >= 3)
            {
                AudioClip k3 = Kargatu(V3Bidea(bidea));
                if (k3 != null)
                {
                    return k3;
                }
            }

            return Kargatu(bidea);
        }

        /// <summary>Bertsiorik gabe kargatu (cachearekin; ez daudenak ere gogoratzen dira).</summary>
        private static AudioClip Kargatu(string bidea)
        {
            if (string.IsNullOrEmpty(bidea) || Ezdaudenak.Contains(bidea))
            {
                return null;
            }

            if (!Cachea.TryGetValue(bidea, out AudioClip k) || k == null)
            {
                k = Resources.Load<AudioClip>(bidea);
                Cachea[bidea] = k;
                if (k == null)
                {
                    Ezdaudenak.Add(bidea);
                }
            }

            return k;
        }

        /// <summary>
        /// Aurrizki bereko klipak (adib. "Audioa/A11/Oinatsak/SFX_Oinatsa_Metala_" + 1..6), behin kargatuak. v3 aktibo dagoenean, v3-ko
        /// multzoa osorik (aldaerak ez dira bertsioen artean nahasten); v3-k ez badu, jatorrizkoa.
        /// </summary>
        public static AudioClip[] Multzoa(string aurrizkia, int kopurua)
        {
            if (Bertsioa >= 3)
            {
                string v3 = V3Bidea(aurrizkia);
                AudioClip[] m3 = v3 != null ? MultzoaKargatu(v3, kopurua) : System.Array.Empty<AudioClip>();
                if (m3.Length > 0)
                {
                    return m3;
                }
            }

            return MultzoaKargatu(aurrizkia, kopurua);
        }

        private static AudioClip[] MultzoaKargatu(string aurrizkia, int kopurua)
        {
            string gakoa = $"{aurrizkia}#{kopurua}";
            if (!MultzoCachea.TryGetValue(gakoa, out AudioClip[] m) || m == null || (m.Length > 0 && m[0] == null))
            {
                var l = new List<AudioClip>();
                for (int i = 1; i <= kopurua; i++)
                {
                    AudioClip k = Kargatu(aurrizkia + i);
                    if (k != null)
                    {
                        l.Add(k);
                    }
                }

                m = l.ToArray();
                MultzoCachea[gakoa] = m;
            }

            return m;
        }

        public static float BolumenFaktorea(SoinuMota mota) => mota == SoinuMota.Musika ? JokoAukerak.Musika : JokoAukerak.Efektuak;

        /// <summary>2D soinu bat (denbora eskalatu gabe ere entzuten da: jokoa pausatuta dagoenean, interfazea).</summary>
        public static void Jo2D(AudioClip klipa, float bolumena = 1f, float tonua = 1f, SoinuMota mota = SoinuMota.Efektua)
        {
            if (klipa == null)
            {
                return;
            }

            Iturriak();
            AudioSource s = _iturriak[_hurrengoa];
            _hurrengoa = (_hurrengoa + 1) % _iturriak.Length;
            s.pitch = tonua;
            s.PlayOneShot(klipa, Mathf.Clamp01(bolumena) * BolumenFaktorea(mota));
            AzkenKlipa = klipa.name;
        }

        /// <summary>Jotako azken 2D klipa (probetarako).</summary>
        public static string AzkenKlipa { get; private set; } = string.Empty;

        public static void Jo2D(string bidea, float bolumena = 1f, float tonua = 1f, SoinuMota mota = SoinuMota.Efektua) => Jo2D(Klipa(bidea), bolumena, tonua, mota);

        /// <summary>Ahots bat (bakarra aldi berean).</summary>
        public static void Ahotsa(AudioClip klipa, float bolumena = 1f)
        {
            if (klipa == null)
            {
                return;
            }

            Iturriak();
            _ahotsa.Stop();
            _ahotsa.clip = klipa;
            _ahotsa.volume = Mathf.Clamp01(bolumena) * BolumenFaktorea(SoinuMota.Ahotsa);
            _ahotsa.Play();
        }

        private static void EszenaKargatuta(UnityEngine.SceneManagement.Scene eszena, UnityEngine.SceneManagement.LoadSceneMode modua)
        {
            if (modua == UnityEngine.SceneManagement.LoadSceneMode.Single)
            {
                AhotsaGelditu();
            }
        }

        public static void AhotsaGelditu()
        {
            if (_ahotsa != null)
            {
                _ahotsa.Stop();
            }
        }

        public static bool AhotsaEntzuten => _ahotsa != null && _ahotsa.isPlaying;

        /// <summary>Entzuten ari den ahotsaren klipa (probetarako); hutsik, ez badago.</summary>
        public static string AhotsKlipa => AhotsaEntzuten && _ahotsa.clip != null ? _ahotsa.clip.name : string.Empty;

        private static void Iturriak()
        {
            if (_iturriak != null && _iturriak.Length > 0 && _iturriak[0] != null)
            {
                return;
            }

            var o = new GameObject("SoinuLaguntzailea");
            Object.DontDestroyOnLoad(o);
            _iturriak = new AudioSource[IturriKopurua];
            for (int i = 0; i < IturriKopurua; i++)
            {
                _iturriak[i] = o.AddComponent<AudioSource>();
                _iturriak[i].playOnAwake = false;
                _iturriak[i].spatialBlend = 0f;
                _iturriak[i].ignoreListenerPause = true;
            }

            _ahotsa = o.AddComponent<AudioSource>();
            _ahotsa.playOnAwake = false;
            _ahotsa.spatialBlend = 0f;
            _ahotsa.ignoreListenerPause = true;
            // A11.12: eszena osoa aldatzean ahotsa eten (misio bateko irratia edo elkarrizketa ez da hurrengo eszenara pasatzen).
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= EszenaKargatuta;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += EszenaKargatuta;
        }
    }
}
