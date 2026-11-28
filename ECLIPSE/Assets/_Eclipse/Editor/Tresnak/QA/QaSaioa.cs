using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Eclipse.Jokoa;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// QA saioa (Editorean bakarrik): proba automatikoen isolamendua eta berreskurapena.
    /// - Hasieran: erabiltzailearen partida (eclipse_partida.json) eta hobespenak (prefs) kopiatu eta SHA-256 (~/ECLIPSE_babeskopia/qa_saioak/).
    /// - Jokoaren gordeketak QA karpetara (Temp/ECLIPSE_QA/...) JokoGordeketa-ren Editor-gakoaren bidez: benetakoa ez da ukitzen,
    ///   ezta "PARTIDA BERRIA"-k ere (QA karpetakoa ezabatzen du).
    /// - Play moduan: Input System-eko ezarpenak memorian, gailu birtualak eta QaGidaria.
    /// - Play-tik irtetean BETI (proba ondo, gaizki edo etenda): dena askatu, gailuak kendu, ezarpenak berrezarri, SHA-256 egiaztatu, txostena.
    /// - Batch prozesu GUZTIETAN (robotak, -runTests, eraikitzaileak) saioa automatikoki hasten da, inor gordeketara sartu aurretik (BatchHasi).
    /// - QA saioan jokoaren aukerak (JokoAukerak) memorian daude: erabiltzailearen PlayerPrefs-ak ez dira ukitzen.
    /// Ez du inoiz erabiltzailearen partida edo hobespenik berreskuratzen, ordezkatzen edo ezabatzen.
    /// </summary>
    [InitializeOnLoad]
    public static class QaSaioa
    {
        public const string Marka = "ECL_QA";
        private const string SaioaGakoa = "ECLIPSE.QA.Saioa";
        private const string AmaitzekoGakoa = "ECLIPSE.QA.Amaitzeko";
        private const string BetiIsolatuGakoa = "ECLIPSE.QA.BetiIsolatu";

        /// <summary>
        /// A10.4 (27/11): Editore-saio honetako Play GUZTIAK isolatuta. QA saiorik ez badago, Play hasi aurretik (ExitingEditMode) automatikoki
        /// irekitzen da. Arrazoia: QA saiorik gabeko Play batek benetako partida gainidazten du misioa hastean (26/11-ko 02:25–02:27 gertatu zen).
        /// SessionState-n: Editorea berrabiaraztean desagertzen da, beraz Ion-en ohiko Play-ak ez dira aldatzen.
        /// </summary>
        public static bool BetiIsolatu
        {
            get => SessionState.GetBool(BetiIsolatuGakoa, false);
            set => SessionState.SetBool(BetiIsolatuGakoa, value);
        }

        static QaSaioa()
        {
            EditorApplication.playModeStateChanged -= Aldaketa;
            EditorApplication.playModeStateChanged += Aldaketa;
            if (Application.isBatchMode)
            {
                // Unity-ren inportazio-langileak (AssetImportWorker: Editorearen prozesu laguntzaileak, batch moduan) ez dira probak: saiorik ez.
                // Hala ere babestuta daude: gakorik gabe JokoGordeketa-k gordeketa blokeatzen du eta JokoAukerak memorian dabil.
                if (!AssetDatabase.IsAssetImportWorkerProcess())
                {
                    BatchHasi();
                }

                return;
            }

            // Domeinu-birkarga edo Editorearen berrabiaraztea saio baten erdian: gailu birtualen hondarrak kendu
            // (Input System-ek gailuak gorde ditzake birkargatzean; ezarpenak berez itzultzen dira lehenetsira).
            EditorApplication.delayCall += () =>
            {
                int hondarrak = InputSystem.devices.Count(d => d.name.StartsWith(QaSarrera.Aurrizkia, StringComparison.Ordinal));
                if (hondarrak > 0)
                {
                    QaSarrera.GuztiaKendu();
                    Debug.LogWarning($"{Marka}_BERRESKURATUA {hondarrak} gailu birtual hondar kendu dira");
                }

                if (Aktibo && Application.isPlaying && !SessionState.GetBool(AmaitzekoGakoa, false))
                {
                    PlayHasi();
                }
            };
        }

        /// <summary>
        /// B aukera (Ion, 27/11): batch prozesu GUZTIAK automatikoki isolatuta (Unity-ren inportazio-langileak izan ezik). [InitializeOnLoad] eraikitzailean exekutatzen da,
        /// -executeMethod edo testak baino lehen, beraz gordeketa edo hobespenetara inor sartu aurretik. Saio bakarra prozesu osorako:
        /// domeinu-birkargek SessionState mantentzen dute (idenpotentea). Huts eginez gero ez da isolamendurik ezartzen, eta JokoGordeketa-k
        /// gordeketa oro blokeatzen du: benetakoa ez da inoiz ukitzen. Egiaztapena Unity irtetean (quitting) eta kanpotik ere
        /// (unity_batch.sh + qa_egiaztatu.py, "H3D_QA_SAIOA" marka), EditorApplication.Exit-ek prozesua moztu badezake ere.
        /// </summary>
        private static void BatchHasi()
        {
            if (!Aktibo)
            {
                try
                {
                    Hasi($"batch_{BatchIzena()}_{System.Diagnostics.Process.GetCurrentProcess().Id}");
                }
                catch (Exception salbuespena)
                {
                    Debug.LogError($"{Marka}_ERROR batch isolamenduak huts egin du ({salbuespena.Message}): gordeketak blokeatuta, benetako partida ez da ukitzen.");
                    return;
                }
            }

            EditorApplication.quitting -= BatchAmaitu;
            EditorApplication.quitting += BatchAmaitu;
        }

        /// <summary>Saioaren izena: -executeMethod-eko metodoa (adib. BatchFluxuaProba), "testak" (-runTests) edo "batch".</summary>
        private static string BatchIzena()
        {
            string[] argumentuak = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(argumentuak, "-executeMethod");
            if (i >= 0 && i + 1 < argumentuak.Length)
            {
                string metodoa = argumentuak[i + 1];
                return metodoa.Substring(metodoa.LastIndexOf('.') + 1);
            }

            return argumentuak.Contains("-runTests") ? "testak" : "batch";
        }

        /// <summary>Batch prozesuaren amaiera: egiaztapena eta txostena. Isolamendua ez da kentzen (prozesua amaitzen ari da).</summary>
        private static void BatchAmaitu()
        {
            if (!Aktibo)
            {
                return;
            }

            Egiaztatu(out bool ondo, out List<string> xehetasunak);
            Txostena(SaioKarpeta, "batch amaiera", ondo, xehetasunak);
            Debug.Log($"{Marka}_{(ondo ? "OK" : "ERROR")} batch QA saioa amaituta: {SaioKarpeta}");
        }

        public static string SaioKarpeta => SessionState.GetString(SaioaGakoa, string.Empty);

        public static string GordeKarpeta => SessionState.GetString(JokoGordeketa.QaKarpetaGakoa, string.Empty);

        public static bool Aktibo => !string.IsNullOrEmpty(SaioKarpeta);

        /// <summary>Sarrera bidal daiteke: saioa aktibo eta ez amaitzeko zain.</summary>
        public static bool Prest => Aktibo && !SessionState.GetBool(AmaitzekoGakoa, false);

        /// <summary>Bi egiaztapen: gakoa ezarrita ETA JokoGordeketa.Bidea() QA karpetaren barruan.</summary>
        public static bool GordeketaIsolatuta =>
            !string.IsNullOrEmpty(GordeKarpeta)
            && Path.GetFullPath(JokoGordeketa.Bidea()).StartsWith(Path.GetFullPath(GordeKarpeta), StringComparison.Ordinal);

        /// <summary>Erabiltzailearen fitxategiak (Linux/macOS Editorea: prefs fitxategia; Windows-en erregistroan dago eta ez da fitxategirik).</summary>
        private static string[] Babestekoak => new[]
        {
            JokoGordeketa.Bidea(Application.persistentDataPath),
            Path.Combine(Application.persistentDataPath, "prefs"),
        };

        /// <summary>QA saioa hasi (Edit moduan, Play aurretik, onena: menuak ere QA karpeta irakurtzen du). Idenpotentea.</summary>
        public static object Hasi(string izena = "proba")
        {
            if (Aktibo)
            {
                return Egoera();
            }

            string data = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string izenGarbia = Regex.Replace(string.IsNullOrWhiteSpace(izena) ? "proba" : izena, "[^A-Za-z0-9_-]", "_");
            string saioa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ECLIPSE_babeskopia", "qa_saioak", $"{data}_{izenGarbia}");
            Directory.CreateDirectory(saioa);
            var lerroak = new List<string>();
            foreach (string f in Babestekoak)
            {
                if (File.Exists(f))
                {
                    File.Copy(f, Path.Combine(saioa, Path.GetFileName(f)), false);
                    lerroak.Add($"{Sha256(f)}  {Path.GetFileName(f)}  {f}");
                }
                else
                {
                    lerroak.Add($"-  {Path.GetFileName(f)}  {f}");
                }
            }

            File.WriteAllLines(Path.Combine(saioa, "SHA256_aurretik.txt"), lerroak);
            string qa = Path.GetFullPath(Path.Combine("Temp", "ECLIPSE_QA", $"{data}_{izenGarbia}"));
            File.WriteAllLines(Path.Combine(saioa, "saioa.txt"), new[]
            {
                $"hasiera: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"prozesua: {System.Diagnostics.Process.GetCurrentProcess().Id} (batch: {Application.isBatchMode})",
                $"gordeketak: {qa}",
                $"komandoa: {string.Join(" ", Environment.GetCommandLineArgs())}",
            });
            Directory.CreateDirectory(qa);
            SessionState.SetString(JokoGordeketa.QaKarpetaGakoa, qa);
            SessionState.SetString(SaioaGakoa, saioa);
            SessionState.EraseBool(AmaitzekoGakoa);
            if (!GordeketaIsolatuta)
            {
                SessionState.EraseString(JokoGordeketa.QaKarpetaGakoa);
                SessionState.EraseString(SaioaGakoa);
                throw new InvalidOperationException("Isolamenduak huts egin du: JokoGordeketa-k ez du QA karpeta erabiltzen. Ez da probarik egingo.");
            }

            QaEgoera.GertaerakGarbitu();
            if (Application.isPlaying)
            {
                PlayHasi();
            }

            Debug.Log($"{Marka}_HASI {saioa} · gordeketak: {qa}");
            if (Application.isBatchMode)
            {
                Debug.Log($"H3D_QA_SAIOA {saioa}");
            }

            return Egoera();
        }

        private static void PlayHasi()
        {
            QaSarrera.EzarpenakAldatu();
            QaGidaria.Hasi();
            QaEgoera.Harpidetu();
        }

        private static int PlayAmaitu()
        {
            QaGidaria.Suntsitu();
            int kenduak = QaSarrera.GuztiaKendu();
            QaEgoera.HarpidetzaKendu();
            return kenduak;
        }

        private static void Aldaketa(PlayModeStateChange egoera)
        {
            if (egoera == PlayModeStateChange.ExitingEditMode && !Aktibo && BetiIsolatu && !Application.isBatchMode)
            {
                try
                {
                    Hasi("auto_play");
                }
                catch (Exception salbuespena)
                {
                    // Huts eginez gero Play ez da hasten: benetako partida ez da inoiz ukitzen.
                    Debug.LogError($"{Marka}_ERROR Play automatikoki isolatzeak huts egin du ({salbuespena.Message}): Play bertan behera.");
                    EditorApplication.isPlaying = false;
                }

                return;
            }

            if (!Aktibo)
            {
                return;
            }

            switch (egoera)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    if (Application.isBatchMode)
                    {
                        // Batch: isolamendua bakarrik (robotek beren kontrola dute: gailu birtualik eta ezarpen-aldaketarik ez).
                        Debug.Log($"{Marka}_AKTIBO batch: gordeketak {GordeKarpeta} karpetan, aukerak memorian");
                        break;
                    }

                    if (!SessionState.GetBool(AmaitzekoGakoa, false))
                    {
                        PlayHasi();
                        Debug.LogWarning($"{Marka}_AKTIBO QA saioa: gordeketak {GordeKarpeta} karpetan (benetako partida ez da ukitzen)");
                    }

                    break;
                case PlayModeStateChange.ExitingPlayMode:
                    if (Application.isBatchMode)
                    {
                        break;
                    }

                    int kenduak = PlayAmaitu();
                    Debug.Log($"{Marka}_PLAY_AMAITUTA {kenduak} gailu kenduta; ezarpenak berrezarrita");
                    break;
                case PlayModeStateChange.EnteredEditMode:
                    if (Application.isBatchMode)
                    {
                        break; // batch: saio bakarra prozesu osorako; egiaztapena irtetean (BatchAmaitu)
                    }

                    Amaitu("Play modua amaituta");
                    break;
            }
        }

        /// <summary>
        /// Saioa amaitu. Edit moduan: egiaztatu, txostena eta isolamendua kendu. Play moduan: sarrera garbitu orain, eta isolamendua
        /// Play-tik irten arte mantendu (bestela jokoak benetako partidan gorde lezake).
        /// </summary>
        public static object Amaitu(string zergatia = "eskuz")
        {
            if (!Aktibo)
            {
                return new { aktibo = false };
            }

            if (Application.isBatchMode)
            {
                // Batch: isolamendua prozesuaren amaierara arte (gakoa kenduz gero gordeketak blokeatuko lirateke); orain egiaztapena bakarrik.
                BatchAmaitu();
                return Egoera();
            }

            if (Application.isPlaying)
            {
                int kenduak = PlayAmaitu();
                SessionState.SetBool(AmaitzekoGakoa, true);
                return new { aktibo = true, kenduak, oharra = "Sarrera garbituta. Egiaztapena eta isolamenduaren amaiera Play modutik irtetean." };
            }

            object egiaztapena = Egiaztatu(out bool ondo, out List<string> xehetasunak);
            string saioa = SaioKarpeta;
            Txostena(saioa, zergatia, ondo, xehetasunak);
            SessionState.EraseString(JokoGordeketa.QaKarpetaGakoa);
            SessionState.EraseString(SaioaGakoa);
            SessionState.EraseBool(AmaitzekoGakoa);
            Debug.Log($"{Marka}_{(ondo ? "OK" : "ERROR")} QA saioa amaituta ({zergatia}): {saioa}");
            return egiaztapena;
        }

        public static object Egiaztatu() => Egiaztatu(out _, out _);

        /// <summary>
        /// Erabiltzailearen fitxategiak hasierako SHA-256-arekin alderatu. prefs gakoak hiru taldetan: Unity-ren saio-gakoak (unity.*,
        /// unity_connect.*: Play bakoitzean Unity-k idazten ditu), tresnen metadatuak (PT_*: com.unity.test-framework.performance, testak
        /// exekutatzean) eta jokoarenak (gainerakoak: ECLIPSE_*, kalitatea...). Jokoarenak edo partida aldatuz gero: ARRETA. Ez du ezer aldatzen.
        /// </summary>
        public static object Egiaztatu(out bool ondo, out List<string> xehetasunak)
        {
            ondo = true;
            xehetasunak = new List<string>();
            string saioa = SaioKarpeta;
            string aurrekoak = Path.Combine(saioa, "SHA256_aurretik.txt");
            Dictionary<string, string> h0 = File.Exists(aurrekoak)
                ? File.ReadAllLines(aurrekoak).Select(l => l.Split(new[] { "  " }, StringSplitOptions.None)).Where(z => z.Length >= 2).ToDictionary(z => z[1], z => z[0])
                : new Dictionary<string, string>();
            var emaitzak = new List<object>();
            foreach (string f in Babestekoak)
            {
                string izena = Path.GetFileName(f);
                string aurretik = h0.TryGetValue(izena, out string h) ? h : "?";
                string orain = File.Exists(f) ? Sha256(f) : "-";
                if (aurretik == orain)
                {
                    emaitzak.Add(new { fitxategia = izena, berdina = true, sha256 = orain.Length > 16 ? orain.Substring(0, 16) : orain });
                    xehetasunak.Add($"{izena}: BERDINA ({orain})");
                    continue;
                }

                if (izena == "prefs" && File.Exists(f) && File.Exists(Path.Combine(saioa, izena)))
                {
                    string[] aldatuak = PrefsAldeak(Path.Combine(saioa, izena), f);
                    string[] unityrenak = aldatuak.Where(k => k.StartsWith("unity.", StringComparison.Ordinal) || k.StartsWith("unity_connect.", StringComparison.Ordinal)).ToArray();
                    string[] tresnenak = aldatuak.Where(k => k.StartsWith("PT_", StringComparison.Ordinal)).ToArray();
                    string[] jokoarenak = aldatuak.Except(unityrenak).Except(tresnenak).ToArray();
                    emaitzak.Add(new { fitxategia = izena, berdina = false, jokoarenGakoakAldatuta = jokoarenak, unityrenSaioGakoak = unityrenak, tresnenGakoak = tresnenak });
                    xehetasunak.Add($"{izena}: aldatuta. Jokoaren gakoak: [{string.Join(", ", jokoarenak)}]; Unity-ren saio-gakoak: [{string.Join(", ", unityrenak)}]; " +
                                    $"tresnen metadatuak (PT_*): [{string.Join(", ", tresnenak)}]");
                    ondo &= jokoarenak.Length == 0;
                    continue;
                }

                emaitzak.Add(new { fitxategia = izena, berdina = false, aurretik, orain });
                xehetasunak.Add($"{izena}: ALDATUTA ({aurretik} → {orain}). Ez da ezer berreskuratu: Ionek erabaki.");
                ondo = false;
            }

            return new { saioa, gordeKarpeta = GordeKarpeta, ondo, fitxategiak = emaitzak.ToArray() };
        }

        private static string[] PrefsAldeak(string a, string b)
        {
            Dictionary<string, string> Irakurri(string f) => Regex.Matches(File.ReadAllText(f), "<pref name=\"([^\"]+)\" type=\"[^\"]*\">([^<]*)</pref>")
                .Cast<Match>().GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.Last().Groups[2].Value);
            Dictionary<string, string> da = Irakurri(a);
            Dictionary<string, string> db = Irakurri(b);
            return da.Keys.Union(db.Keys).Where(k => !da.TryGetValue(k, out string va) || !db.TryGetValue(k, out string vb) || va != vb).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        }

        private static string Sha256(string fitxategia)
        {
            using SHA256 sha = SHA256.Create();
            using FileStream s = File.OpenRead(fitxategia);
            return string.Concat(sha.ComputeHash(s).Select(x => x.ToString("x2")));
        }

        private static void Txostena(string saioa, string zergatia, bool ondo, List<string> xehetasunak)
        {
            var md = new StringBuilder();
            md.AppendLine($"# QA saioa: {Path.GetFileName(saioa)}");
            md.AppendLine();
            md.AppendLine($"- **Amaiera:** {DateTime.Now:yyyy-MM-dd HH:mm:ss} ({zergatia}); emaitza: {(ondo ? "ONDO" : "ARRETA")}");
            md.AppendLine($"- **Gordeketak (QA):** {GordeKarpeta}");
            foreach (string l in File.Exists(Path.Combine(saioa, "SHA256_aurretik.txt")) ? File.ReadAllLines(Path.Combine(saioa, "SHA256_aurretik.txt")) : Array.Empty<string>())
            {
                md.AppendLine($"- Hasierako SHA-256: `{l}`");
            }

            md.AppendLine();
            md.AppendLine("## Egiaztapena (SHA-256)");
            foreach (string x in xehetasunak)
            {
                md.AppendLine($"- {x}");
            }

            md.AppendLine();
            md.AppendLine("## Gertaerak (jokoaren ebentuak)");
            foreach (QaEgoera.Gertaera g in QaEgoera.Gertaerak)
            {
                md.AppendLine($"- {g.T:0.00} s · {g.Mota} · {(g.Ondo ? "ondo" : "-")} · {g.Xehetasuna}");
            }

            File.WriteAllText(Path.Combine(saioa, "txostena.md"), md.ToString());
            string eguna = Path.Combine("docs", "qa", "tresnak", $"QaSaioa_{DateTime.Now:yyyy-MM-dd}.md");
            if (Directory.Exists(Path.GetDirectoryName(eguna)))
            {
                File.AppendAllText(eguna, $"- {DateTime.Now:HH:mm:ss} {(ondo ? Marka + "_OK" : Marka + "_ERROR")} {Path.GetFileName(saioa)} ({zergatia}): " +
                                          $"{QaEgoera.Gertaerak.Count} gertaera; xehetasunak: {Path.Combine(saioa, "txostena.md")}{Environment.NewLine}");
            }
        }

        public static object Egoera() => new
        {
            aktibo = Aktibo,
            prest = Prest,
            saioa = SaioKarpeta,
            gordeKarpeta = GordeKarpeta,
            isolatuta = GordeketaIsolatuta,
            play = Application.isPlaying,
            gidaria = QaGidaria.Badago,
            lanak = QaGidaria.Lanak,
            ezarpenakAldatuta = QaSarrera.EzarpenakAldatuta,
            gailuBirtualak = InputSystem.devices.Where(d => d.name.StartsWith(QaSarrera.Aurrizkia, StringComparison.Ordinal)).Select(d => d.name).ToArray(),
        };

        [MenuItem("ECLIPSE/QA/Egoera")]
        private static void EgoeraMenua() =>
            Debug.Log($"{Marka}_EGOERA aktibo={Aktibo} isolatuta={GordeketaIsolatuta} saioa='{SaioKarpeta}' gordeketak='{GordeKarpeta}' gidaria={QaGidaria.Badago} " +
                      $"ezarpenak={QaSarrera.EzarpenakAldatuta} gailuak=[{string.Join(", ", InputSystem.devices.Select(d => d.name))}]");

        /// <summary>
        /// Berreskurapena (eskuz, edozein unetan): gidaria suntsitu, teklak askatu, gailu birtualak kendu, ezarpenak berrezarri.
        /// Edit moduan saioa amaitzen du (egiaztapena eta txostena); Play moduan isolamendua Play-tik irten arte mantentzen da.
        /// </summary>
        [MenuItem("ECLIPSE/QA/Berreskuratu (gailuak, teklak, ezarpenak)")]
        public static void Berreskuratu()
        {
            QaGidaria.Suntsitu();
            int kenduak = QaSarrera.GuztiaKendu();
            QaEgoera.HarpidetzaKendu();
            if (Application.isPlaying)
            {
                if (Aktibo)
                {
                    SessionState.SetBool(AmaitzekoGakoa, true);
                }

                Debug.LogWarning($"{Marka}_BERRESKURATUA {kenduak} gailu kenduta; gordeketen isolamendua Play-tik irten arte");
                return;
            }

            if (Aktibo)
            {
                Amaitu("berreskuratu");
            }

            Debug.Log($"{Marka}_BERRESKURATUA {kenduak} gailu kenduta; ezarpenak berrezarrita");
        }
    }
}
