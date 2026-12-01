using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Jokoa
{
    /// <summary>
    /// Jokoaren aukerak (A7), PlayerPrefs-en gordeta (Unity-ren ohiko bidea, plataformaren araberakoa): bolumen orokorra, musika, efektuak,
    /// kameraren sentikortasuna, pantaila osoa/leihoa, bereizmena eta kalitate grafikoa. Aplikatu(): balioak motorrari ezarri.
    /// A13.1: mandoaren sentikortasuna (horizontala eta bertikala), makila bakoitzaren zona hila eta bibrazioa.
    /// Musika = giro-iturriak (GiroSoinua); efektuak = gainerako AudioSource-ak (oinarrizko bolumena gordeta, behin bakarrik eskalatuta).
    /// QA (Editorean bakarrik, build-etik kanpo): QA saio batean edo batch moduan, aukerak memorian, saio bakoitza balio lehenetsiekin hasita;
    /// erabiltzailearen PlayerPrefs-ak ez dira ez irakurtzen ez idazten (QaBiltegiaAktibo).
    /// </summary>
    public static class JokoAukerak
    {
        private const string Aurrizkia = "ECLIPSE_";
        private static readonly Dictionary<AudioSource, float> Oinarriak = new Dictionary<AudioSource, float>();

        public static float Orokorra { get => Lortu("Orokorra", 0.9f); set => Ezarri("Orokorra", Mathf.Clamp01(value)); }

        public static float Musika { get => Lortu("Musika", 0.7f); set => Ezarri("Musika", Mathf.Clamp01(value)); }

        public static float Efektuak { get => Lortu("Efektuak", 1f); set => Ezarri("Efektuak", Mathf.Clamp01(value)); }

        /// <summary>Kameraren sentikortasun-biderkatzailea saguarekin (0,3–2). A13.1: mandoak bereak ditu (horizontala eta bertikala).</summary>
        public static float Sentikortasuna { get => Lortu("Sentikortasuna", 1f); set => Ezarri("Sentikortasuna", Mathf.Clamp(value, 0.3f, 2f)); }

        /// <summary>A13.1: mandoaren eskuineko makila, sentikortasun horizontala (0,3–2,5).</summary>
        public static float MandoSentikortasunaH { get => Lortu("MandoSentH", 1f); set => Ezarri("MandoSentH", Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 0.3f, 2.5f)); }

        /// <summary>A13.1: mandoaren eskuineko makila, sentikortasun bertikala (0,3–2,5).</summary>
        public static float MandoSentikortasunaV { get => Lortu("MandoSentV", 1f); set => Ezarri("MandoSentV", Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 0.3f, 2.5f)); }

        /// <summary>A13.1: ezkerreko makilaren zona hila (mugimendua).</summary>
        public static float EzkerZonaHila
        {
            get => Lortu("EzkerZonaHila", Sarrera.KontrolLogika.ZonaHilLehenetsia);
            set => Ezarri("EzkerZonaHila", Mathf.Clamp(Mathf.Round(value * 100f) / 100f, Sarrera.KontrolLogika.ZonaHilMin, Sarrera.KontrolLogika.ZonaHilMax));
        }

        /// <summary>A13.1: eskuineko makilaren zona hila (kamera).</summary>
        public static float EskuinZonaHila
        {
            get => Lortu("EskuinZonaHila", Sarrera.KontrolLogika.ZonaHilLehenetsia);
            set => Ezarri("EskuinZonaHila", Mathf.Clamp(Mathf.Round(value * 100f) / 100f, Sarrera.KontrolLogika.ZonaHilMin, Sarrera.KontrolLogika.ZonaHilMax));
        }

        /// <summary>A13.1: mandoaren bibrazioaren intentsitatea (0 = itzalita, 1 = osoa).</summary>
        public static float Bibrazioa { get => Lortu("Bibrazioa", 0.8f); set => Ezarri("Bibrazioa", Mathf.Clamp01(Mathf.Round(value * 10f) / 10f)); }

        public static bool PantailaOsoa { get => LortuOsoa("PantailaOsoa", 1) == 1; set => EzarriOsoa("PantailaOsoa", value ? 1 : 0); }

        /// <summary>Screen.resolutions-eko indizea (-1: unekoa).</summary>
        public static int Bereizmena { get => LortuOsoa("Bereizmena", -1); set => EzarriOsoa("Bereizmena", value); }

        public static int Kalitatea { get => LortuOsoa("Kalitatea", QualitySettings.GetQualityLevel()); set => EzarriOsoa("Kalitatea", value); }

        /// <summary>
        /// A11.10: soinu-bertsioa (1 = v1, 2 = v2, 3 = v3; SoinuLaguntzailea). Lehenetsia: 3, lehengo A/B gakoan v1 aukeratuta ez badago.
        /// </summary>
        public static int SoinuBertsioa
        {
            get => Mathf.Clamp(LortuOsoa("SoinuBertsioa", LortuOsoa("SoinuV2", 1) == 0 ? 1 : 3), 1, 3);
            set => EzarriOsoa("SoinuBertsioa", Mathf.Clamp(value, 1, 3));
        }

        /// <summary>A11.10: katanaren eraso arinak UAL2-koak (true, lehenetsia) edo A11-ko lehenak (UAL1, A/B konparaziorako).</summary>
        public static bool KatanaUal2 { get => LortuOsoa("KatanaUal2", 1) == 1; set => EzarriOsoa("KatanaUal2", value ? 1 : 0); }

        /// <summary>A11.11: ibilera B (urrats laburragoak abiadura berean: Resources/Jokalaria/AC_Jokalaria_IbileraB). Lehenetsia: A (lehengoa).</summary>
        public static bool IbileraB { get => LortuOsoa("IbileraB", 0) == 1; set => EzarriOsoa("IbileraB", value ? 1 : 0); }

        /// <summary>A11.12: ahotsak A/B. B (lehenetsia): Piper + HiTZ/Aholab (Maider, Antton), elkarrizketak barne; A: espeak-ng eta marmarra.</summary>
        public static bool AhotsakPiper { get => LortuOsoa("AhotsakPiper", 1) == 1; set => EzarriOsoa("AhotsakPiper", value ? 1 : 0); }

        /// <summary>
        /// A9: distira (esposizio-zuzenketa, EV): 0 = diseinatutako giroa. Gela ilunetan ikusgarritasuna jokalariak doitzeko, argiztapena
        /// eta URP ezarpenak ukitu gabe (PostProzesua-ren bolumen bereizi bat). Muga: −0,6 … +1,2.
        /// </summary>
        public static float Distira { get => Lortu("Distira", 0f); set => Ezarri("Distira", Mathf.Clamp(Mathf.Round(value * 20f) / 20f, DistiraMin, DistiraMax)); }

        public const float DistiraMin = -0.6f;
        public const float DistiraMax = 1.2f;

        /// <summary>A14.4: kasko-argiaren modua (automatikoa lehenetsita; eskuzkoa = A8–A13ko portaera; itzalita).</summary>
        public static Eclipse.Efektuak.KaskoArgiModua KaskoArgia
        {
            get => (Eclipse.Efektuak.KaskoArgiModua)Mathf.Clamp(LortuOsoa("KaskoArgia", (int)Eclipse.Efektuak.KaskoArgiModua.Automatikoa), 0, 2);
            set => EzarriOsoa("KaskoArgia", (int)value);
        }

        private static float Lortu(string gakoa, float lehenetsia)
        {
#if UNITY_EDITOR
            if (QaBiltegiaAktibo)
            {
                return QaBalioak.TryGetValue(gakoa, out float qa) ? qa : lehenetsia;
            }
#endif
            return PlayerPrefs.GetFloat(Aurrizkia + gakoa, lehenetsia);
        }

        private static void Ezarri(string gakoa, float balioa)
        {
#if UNITY_EDITOR
            if (QaBiltegiaAktibo)
            {
                QaBalioak[gakoa] = balioa;
                return;
            }
#endif
            PlayerPrefs.SetFloat(Aurrizkia + gakoa, balioa);
        }

        private static int LortuOsoa(string gakoa, int lehenetsia)
        {
#if UNITY_EDITOR
            if (QaBiltegiaAktibo)
            {
                return QaBalioak.TryGetValue(gakoa, out float qa) ? Mathf.RoundToInt(qa) : lehenetsia;
            }
#endif
            return PlayerPrefs.GetInt(Aurrizkia + gakoa, lehenetsia);
        }

        private static void EzarriOsoa(string gakoa, int balioa)
        {
#if UNITY_EDITOR
            if (QaBiltegiaAktibo)
            {
                QaBalioak[gakoa] = balioa;
                return;
            }
#endif
            PlayerPrefs.SetInt(Aurrizkia + gakoa, balioa);
        }

        public static void Gorde()
        {
#if UNITY_EDITOR
            if (QaBiltegiaAktibo)
            {
                return;
            }
#endif
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        private static readonly Dictionary<string, float> QaBalioak = new Dictionary<string, float>();
        private static string _qaSaioa = string.Empty;

        /// <summary>
        /// QA, Editorean bakarrik: QA saio bat aktibo (JokoGordeketa.QaKarpetaGakoa) edo batch modua → aukerak memorian. Saioa aldatzean
        /// biltegia hustu egiten da: saio bakoitzak bere datu burujabeak ditu, lehenetsiekin hasita.
        /// </summary>
        public static bool QaBiltegiaAktibo
        {
            get
            {
                string saioa = UnityEditor.SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);
                if (saioa != _qaSaioa)
                {
                    QaBalioak.Clear();
                    _qaSaioa = saioa;
                }

                return saioa.Length > 0 || Application.isBatchMode;
            }
        }
#endif

        /// <summary>Bolumenak, pantaila eta kalitatea aplikatu. pantailaere=false: bolumenak bakarrik (eszena kargatzean).</summary>
        public static void Aplikatu(bool pantailaere = true)
        {
            AudioListener.volume = Orokorra;
            var hilak = new List<AudioSource>();
            foreach (AudioSource s in Oinarriak.Keys)
            {
                if (s == null)
                {
                    hilak.Add(s);
                }
            }

            foreach (AudioSource s in hilak)
            {
                Oinarriak.Remove(s);
            }

            foreach (AudioSource s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
            {
                if (!Oinarriak.TryGetValue(s, out float oinarria))
                {
                    oinarria = s.volume;
                    Oinarriak[s] = oinarria;
                }

                s.volume = oinarria * (s.CompareTag("EditorOnly") ? 1f : s.GetComponent<GiroSoinua>() != null ? Musika : Efektuak);
            }

            if (!pantailaere || Application.isBatchMode || Application.isEditor)
            {
                return;
            }

            // A8: pantaila osoa = ertzik gabeko leihoa (FullScreenWindow) pantailaren jatorrizko bereizmenean; leihoa = pantailaren %80 (16:9).
            Resolution[] bereizmenak = Screen.resolutions;
            FullScreenMode modua = PantailaOsoa ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            int sw = Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
            int sh = Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
            int w, h;
            if (Bereizmena >= 0 && Bereizmena < bereizmenak.Length)
            {
                w = bereizmenak[Bereizmena].width;
                h = bereizmenak[Bereizmena].height;
            }
            else if (PantailaOsoa)
            {
                w = sw;
                h = sh;
            }
            else
            {
                w = Mathf.Max(1280, sw * 4 / 5);
                h = Mathf.Min(sh * 4 / 5, w * 9 / 16);
                w = Mathf.Min(w, h * 16 / 9);
            }

            if (w > 0 && h > 0 && (Screen.width != w || Screen.height != h || Screen.fullScreenMode != modua))
            {
                Screen.SetResolution(w, h, modua);
            }

            int k = Mathf.Clamp(Kalitatea, 0, QualitySettings.names.Length - 1);
            if (k != QualitySettings.GetQualityLevel())
            {
                QualitySettings.SetQualityLevel(k, true);
            }
        }
    }
}
