using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// A10.4: ikuskapen-puntuak (Ion-en berrikuspenerako). Botoi batekin: QA saioa (benetako partida eta hobespenak isolatuta), misioaren eszena
    /// ireki, Play, eta HypJo puntuan kokatu (Qa.Kokatu: DIAGNOSTIKOA, teleportazioa) hirugarren pertsonan. Play-n badago eta eszena bera bada,
    /// zuzenean kokatzen du. Play-tik irtetean QA saioa berez amaitzen da eta egiaztatzen da (QaSaioa). Editorekoa da: ez da build-ean sartzen.
    /// </summary>
    [InitializeOnLoad]
    public static class QaIkuskapena
    {
        private const string ZainGakoa = "ECLIPSE.QA.Ikuskapena.Zain";
        private const string Ofiziala = "Assets/_Eclipse/Eszenak/";
        private const string Kopia = "Assets/_Eclipse/Eszenak/Proba/A10_4/";

        public sealed class Puntua
        {
            public string Taldea;
            public string Izena;
            public string Eszena;
            public Vector3 Kokapena;
            public float Yaw;
            public float Pitch;
            public string Zer;

            /// <summary>A11.11: ez kokatu (eszena hasieratik: menua, sarrera, zinematika).</summary>
            public bool KokatuGabe;

            /// <summary>A11.11: kokatu ondoren (adib. artxiboa dokumentu guztiekin ireki, saio isolatuan).</summary>
            public Action Ekintza;
        }

        /// <summary>Puntuak (A10.4 ikuskapen-ibilbidea: docs/qa/A10_4_ikuskapen_ibilbidea.md).</summary>
        public static readonly Puntua[] Puntuak =
        {
            // A11.11: Ion-en berrikuspena (ikus docs/qa/A11_11_berrikuspena.md). Partida isolatuta: benetako partida ez da ukitzen.
            A("A11.11", "A. Partida osoa menutik (isolatua)", "00_Hasiera", Vector3.zero, 0f, "PARTIDA BERRIA → sarrera → M1. Zure kontrol arruntak", kokatuGabe: true),
            A("A11.11", "B. Sarrera (intro)", "Proba/A11/A11_Sarrera", Vector3.zero, 0f, "≈50 s; Esc-ek saltatzen du; M1-era pasatzen da", kokatuGabe: true),
            A("A11.11", "C. 2AG3 ikasgela (bankua)", "Proba/A11/A11_Ikasgela", new Vector3(2.3f, 0.05f, 0.8f), 0f, "Atrezzo berria, pantailak, arbela, kartelak; E dokumentuetan"),
            A("A11.11", "D. Irakaslea: hurbildu eta hitz egin (bankua)", "Proba/A11/A11_Ikasgela", new Vector3(7f, 0.05f, 6.4f), 0f, "Hurbiltzean begiratzen dizu; E; 3. erantzuna: eraldaketa"),
            A("A11.11", "E. Artxiboa: 13 dokumentuak (bankua)", "Proba/A11/A11_Ikasgela", new Vector3(5.1f, 0.05f, 5.6f), 0f, "Artxiboa irekita: W/S, A/D, PgUp/PgDn, sagua, mandoa (← ireki, B itxi)",
                ekintza: ArtxiboOsoa),
            A("A11.11", "F. 2AG3 ikasgela M1-en", "Mision01_Laborategia", new Vector3(64.55f, 0.05f, 3.6f), 90f, "Arbelari begira; irakaslea, tableta, commit-terminala"),
            A("A11.11", "G. Elkarrizketa: Dr. Olano (M1)", "Mision01_Laborategia", new Vector3(62.5f, 0.05f, 4.3f), 180f, "E hitz egiteko (erantzunak 1-4 edo ↑↓)"),
            A("A11.11", "H. Zerbitzarien gela: armairuak eta giroa (M1)", "Mision01_Laborategia", new Vector3(75.0f, 0.05f, 42.5f), 110f, "Zerbitzari-lerro berria (ekialdea); loga-terminala iparrean"),
            A("A11.11", "I. Kontrol gela: postua eta kartelak (M1)", "Mision01_Laborategia", new Vector3(56.6f, 0.05f, 97.0f), 270f, "Segurtasun-postua; larrialdi-terminala"),
            A("A11.11", "J. Katana (borroka-bankua)", "Proba/04_BorrokaProba", Vector3.zero, 0f, "3: katana; klik/RT: konboa; eutsi: astuna", kokatuGabe: true),
            A("A11.11", "K. Amaierako zinematika", "Proba/07_AmaieraZinematika", Vector3.zero, 0f, "Zinematika osoa", kokatuGabe: true),
            A("A11.11", "L. Kartel egokitua: TURBINAK (M2, J4)", "Mision02_Energia", new Vector3(58.7f, 0.05f, 35.0f), 180f, "Kartela zutabetik aldendua (+0,60 m, eskala 0,80): ez du ezer zeharkatzen"),
            A("A11.11", "M. Ibilera A/B (jokalari-bankua)", "Proba/03_JokalariProba", Vector3.zero, 0f, "Aukerak → IBILERA (A/B); eszena berriz kargatu eta ibili (W)", kokatuGabe: true),
            P("M1", "1. Begiratokiko baranda berria", "Mision01_Laborategia", 45.25f, 3.6f, 47.5f, 180f, 10f, "W hegoaldera: ez da erori behar (lehen 3,6 m)"),
            P("M1", "2. LabNagusia eskailera: eskubandak", "Mision01_Laborategia", 46.875f, 0f, 40.0f, 0f, 10f, "Igo eta A/D eskaileran: ez da albotik erori behar"),
            P("M1", "3. Pasillo argitua (hodi-argiak, ofiziala)", "Mision01_Laborategia", 13.5f, 0f, 5.63f, 90f, 5f, "Ibili argien azpitik: distira HypJo-n (D2, gaur arte)"),
            P("M1", "3b. Pasillo bera, proba-kopia (argiak 2,10 m)", Kopia + "Mision01_Laborategia", 13.5f, 0f, 5.63f, 90f, 5f, "Alderatu 3-rekin: distirarik ez; zorua ilunago, sabaia argiago"),
            P("M2", "4. Sorgailuak: NE izkinako baranda", "Mision02_Energia", 66.3f, 4.6f, 45.0f, 0f, 10f, "W iparrera: lehen leihotik Kontrolara erortzen zen"),
            P("M2", "5. Sorgailuak eskailera: eskubanda", "Mision02_Energia", 54.0f, 2.4f, 31.2f, 90f, 10f, "A sakatuta: ez da albotik erori behar"),
            P("M2", "6. Ekialdeko pasabidea: kamera", "Mision02_Energia", 67.0f, 4.6f, 33.0f, 0f, 5f, "W iparrera: kamera ~2,2 m-ra (lehen 0,7 m, HypJo ezkutatuta)"),
            P("M2", "7. Hodi baxua (makurtu): etsaiak", "Mision02_Energia", 57.6f, 4.6f, 31.2f, 90f, 10f, "Ctrl: makurtuta pasatzen da; etsaiek ez (D4)"),
            P("M2", "8. J1–J2 pasilloa (hodi-argia, ofiziala)", "Mision02_Energia", 35.63f, 0f, 46.0f, 0f, 5f, "Ibili argiaren azpitik (D2)"),
            P("M2", "8b. J1–J2, proba-kopia (argiak 2,10 m)", Kopia + "Mision02_Energia", 35.63f, 0f, 46.0f, 0f, 5f, "Alderatu 8-rekin"),
            P("M3", "9. Erreaktorea: mendebaldeko eskailera", "Mision03_Erreaktorea", 71.25f, 1.8f, 33.75f, 90f, 10f, "A/D: ez da albotik erori behar"),
            P("M3", "10. Erreaktorea: ekialdeko eskailera", "Mision03_Erreaktorea", 86.0f, 1.8f, 41.25f, 270f, 10f, "A/D: ez da albotik erori behar"),
            P("M3", "11. J1–Erreaktorea pasilloa (ofiziala)", "Mision03_Erreaktorea", 56.8f, 0f, 39.38f, 90f, 5f, "D2-ren kapturen lekua (galeria)"),
            P("M3", "11b. Pasillo bera, proba-kopia", Kopia + "Mision03_Erreaktorea", 56.8f, 0f, 39.38f, 90f, 5f, "Alderatu 11-rekin"),
            P("M3", "12. Nukleoaren oineko argia (ofiziala)", "Mision03_Erreaktorea", 83.5f, 0f, 37.5f, 270f, 10f, "W mendebaldera oinarriraino: argia kaskoaren gainean (I 10, 2 m)"),
            P("M3", "12b. Nukleoaren argia, proba-kopia (barrurago, I 15)", Kopia + "Mision03_Erreaktorea", 83.5f, 0f, 37.5f, 270f, 10f, "Alderatu 12-rekin: distirarik ez; zoruko argi ziana antzekoa"),
        };

        private static Puntua A(string t, string iz, string eszena, Vector3 lekua, float yaw, string zer, bool kokatuGabe = false, Action ekintza = null)
        {
            Puntua p = P(t, iz, eszena, lekua.x, lekua.y, lekua.z, yaw, 5f, zer);
            p.KokatuGabe = kokatuGabe;
            p.Ekintza = ekintza;
            return p;
        }

        /// <summary>Artxiboa 13 dokumenturekin (QA saioko egoera narratiboan bakarrik) eta ireki.</summary>
        private static void ArtxiboOsoa()
        {
            Eclipse.Narratiba.NarratibaEgoera e = Eclipse.Narratiba.NarratibaKudeatzailea.Egoera;
            foreach (Eclipse.Narratiba.DokumentuDatuak d in Resources.LoadAll<Eclipse.Narratiba.DokumentuDatuak>("Narratiba"))
            {
                e.DokumentuaGehitu(d.Id);
            }

            Eclipse.Narratiba.NarratibaKudeatzailea.Instantzia.ArtxiboaIreki();
        }

        private static Puntua P(string t, string iz, string eszena, float x, float y, float z, float yaw, float pitch, string zer) => new Puntua
        {
            Taldea = t, Izena = iz, Eszena = eszena.StartsWith("Assets/", StringComparison.Ordinal) ? eszena + ".unity" : Ofiziala + eszena + ".unity",
            Kokapena = new Vector3(x, y, z), Yaw = yaw, Pitch = pitch, Zer = zer,
        };

        private static int _itxaronFotogramak;

        static QaIkuskapena()
        {
            EditorApplication.playModeStateChanged -= Aldaketa;
            EditorApplication.playModeStateChanged += Aldaketa;
        }

        /// <summary>Puntu batera joan: Edit moduan, QA saioa + eszena + Play; Play-n eta eszena berean, zuzenean.</summary>
        public static void Joan(int indizea)
        {
            if (indizea < 0 || indizea >= Puntuak.Length)
            {
                return;
            }

            Puntua p = Puntuak[indizea];
            if (EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().path == p.Eszena)
                {
                    Kokatu(p);
                    return;
                }

                Debug.LogWarning($"{QaSaioa.Marka}_IKUSKAPENA Beste eszena bat da ({p.Eszena}): irten Play-tik eta sakatu berriro.");
                return;
            }

            if (!System.IO.File.Exists(p.Eszena))
            {
                Debug.LogError($"{QaSaioa.Marka}_IKUSKAPENA_ERROR ez dago: {p.Eszena}");
                return;
            }

            if (SceneManager.GetActiveScene().path != p.Eszena)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                EditorSceneManager.OpenScene(p.Eszena, OpenSceneMode.Single);
            }

            QaSaioa.Hasi("ikuskapena");
            if (!QaSaioa.GordeketaIsolatuta)
            {
                Debug.LogError($"{QaSaioa.Marka}_IKUSKAPENA_ERROR isolamendurik gabe ez da Play hasten");
                return;
            }

            SessionState.SetInt(ZainGakoa, indizea + 1);
            EditorApplication.isPlaying = true;
        }

        private static void Aldaketa(PlayModeStateChange egoera)
        {
            if (egoera == PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(ZainGakoa, 0) > 0)
            {
                _itxaronFotogramak = 0;
                EditorApplication.update -= Itxaron;
                EditorApplication.update += Itxaron;
            }
            else if (egoera == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= Itxaron;
                SessionState.EraseInt(ZainGakoa);
            }
        }

        /// <summary>Jokalaria sortu eta misioa hasi arte itxaron (~1,5 s), gero kokatu.</summary>
        private static void Itxaron()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Itxaron;
                return;
            }

            int zain = SessionState.GetInt(ZainGakoa, 0) - 1;
            bool kokatuGabe = zain >= 0 && zain < Puntuak.Length && Puntuak[zain].KokatuGabe;
            if ((!kokatuGabe && QaEgoera.Jokalaria() == null) || ++_itxaronFotogramak < 90)
            {
                return;
            }

            EditorApplication.update -= Itxaron;
            int indizea = SessionState.GetInt(ZainGakoa, 0) - 1;
            SessionState.EraseInt(ZainGakoa);
            if (indizea >= 0 && indizea < Puntuak.Length)
            {
                Kokatu(Puntuak[indizea]);
            }
        }

        private static void Kokatu(Puntua p)
        {
            if (p.KokatuGabe)
            {
                Debug.Log($"{QaSaioa.Marka}_IKUSKAPENA {p.Izena} — {p.Zer}");
                p.Ekintza?.Invoke();
                return;
            }

            Qa.Kokatu(p.Kokapena.x, p.Kokapena.y, p.Kokapena.z, p.Yaw, p.Pitch);
            Eclipse.Proba.EsploratzaileKontrola j = QaEgoera.Jokalaria();
            if (j != null && !j.HirugarrenPertsona && QaSaioa.Prest)
            {
                _ = Qa.Sakatu("KameraModua");
            }

            p.Ekintza?.Invoke();
            Debug.Log($"{QaSaioa.Marka}_IKUSKAPENA {p.Izena}: {p.Kokapena} yaw {p.Yaw} — {p.Zer}");
        }
    }

    /// <summary>Ikuskapen-puntuen leihoa: ECLIPSE/QA/Ikuskapen-puntuak (A10.4).</summary>
    public sealed class QaIkuskapenLeihoa : EditorWindow
    {
        private Vector2 _korritzea;

        [MenuItem("ECLIPSE/QA/Ikuskapen-puntuak (A11.11 + A10.4)")]
        private static void Ireki() => GetWindow<QaIkuskapenLeihoa>("Ikuskapena");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Botoi bakoitzak: QA saioa (zure partida eta hobespenak ez dira ukitzen), eszena ireki, Play eta HypJo puntuan (teleportazioa). "
                                    + "Play-tik irtetean saioa egiaztatzen da. 'b' puntuak proba-kopiak dira (Eszenak/Proba/A10_4): alderatzeko. "
                                    + "HypJo mugitzeko, klikatu Game ikuspegian (kurtsorea blokeatu).", MessageType.Info);
            _korritzea = EditorGUILayout.BeginScrollView(_korritzea);
            string taldea = null;
            for (int i = 0; i < QaIkuskapena.Puntuak.Length; i++)
            {
                QaIkuskapena.Puntua p = QaIkuskapena.Puntuak[i];
                if (p.Taldea != taldea)
                {
                    taldea = p.Taldea;
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField(taldea, EditorStyles.boldLabel);
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Joan", GUILayout.Width(50)))
                    {
                        QaIkuskapena.Joan(i);
                    }

                    EditorGUILayout.LabelField(new GUIContent(p.Izena, $"{p.Eszena}\n{p.Kokapena} yaw {p.Yaw}\n{p.Zer}"));
                }

                EditorGUILayout.LabelField("    " + p.Zer, EditorStyles.miniLabel);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField($"QA saioa: {(QaSaioa.Aktibo ? QaSaioa.SaioKarpeta : "ez")}", EditorStyles.miniLabel);
        }
    }
}
