using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Narratiba;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using P = Eclipse.EditorTresnak.AtrezzoPiezak;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11 (28/11): bankuko ikasgelaren piezak misioetan erabiltzeko aurrefabrikatu gisa (NarratibaMisioTresna-k deitzen ditu):
    /// <list type="bullet">
    /// <item>PF_A11_Ikasgela2AG3: ikasgela trinkoa (arbela eta haren testuak, irakaslearen mahaia eta commit-terminala, 4 ikas-mahai
    /// monitoreekin eta aulkiekin, tableta, arauen kartela eta goiburua). Jatorria: arbelaren oinarria hormaren kontra; ikasgela +Z-rantz.</item>
    /// <item>PF_A11_Irakaslea: Iruzkieta irakaslea (bankuko IrakasleaSortu bera: elkarrizketak eta IrakasleEtsaia konfiguratuta).</item>
    /// </list>
    /// Bankuko eszenaren kode bera erabiltzen da (posizio erlatiboak bankuko arbelarekiko kalkulatuta), banku-eszena ukitu gabe.
    /// </summary>
    public static partial class IkasgelaTresna
    {
        internal const string MultzoAurrefab = PiezaKarpeta + "/PF_A11_Ikasgela2AG3.prefab";
        internal const string IrakasleAurrefab = PiezaKarpeta + "/PF_A11_Irakaslea.prefab";
        private const string MultzoBertsioa = "Multzoa_2AG3_v4";
        private const string IrakasleBertsioa = "Irakaslea_v2";

        /// <summary>Materialak, piezak eta kontrolagailua (aurrebistan: dauden aktiboak bakarrik).</summary>
        /// <summary>Bankuan bezala: atrezzoaren materialak (iluna, altzairua...) eta A11koak bateratuta.</summary>
        private static Dictionary<string, Material> MaterialGuztiak(bool aplikatu, List<string> aldaketak)
        {
            Dictionary<string, Material> m = P.Materialak(aplikatu, aldaketak);
            foreach (KeyValuePair<string, Material> kv in A11Materialak(aplikatu, aldaketak))
            {
                m[kv.Key] = kv.Value;
            }

            return m;
        }

        private static (Dictionary<string, Material> M, Dictionary<string, GameObject> Piezak, AnimatorController Ac) Aktiboak(bool aplikatu, List<string> aldaketak)
        {
            Dictionary<string, Material> m = MaterialGuztiak(aplikatu, aldaketak);
            var piezak = new Dictionary<string, GameObject>();
            foreach (P.PiezaDef def in Piezak())
            {
                piezak[def.Izena] = P.AurrefabrikatuaSortu(def, m, aplikatu, aldaketak, PiezaKarpeta);
            }

            return (m, piezak, KontrolagailuaPrestatu(aplikatu, aldaketak));
        }

        private static DokumentuDatuak Dokumentua(string id) =>
            AssetDatabase.LoadAssetAtPath<DokumentuDatuak>($"{NarratibaTresna.Karpeta}/DOK_{id}.asset")
            ?? throw new FileNotFoundException($"Ez dago DOK_{id}: exekutatu NarratibaTresna");

        private static bool BertsioaDu(string bidea, string bertsioa)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
            return p != null && p.transform.Find(bertsioa) != null;
        }

        /// <summary>Bi aurrefabrikatuak sortu edo eguneratu (bertsio-marka bidez idenpotenteak). Itzultzen du: bideak.</summary>
        internal static (string Multzoa, string Irakaslea) MisioAurrefabrikatuak(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            bool multzoaOndo = BertsioaDu(MultzoAurrefab, MultzoBertsioa);
            bool irakasleaOndo = BertsioaDu(IrakasleAurrefab, IrakasleBertsioa);
            if (multzoaOndo && irakasleaOndo)
            {
                egiaztapenak.Add($"{MultzoAurrefab} eta {IrakasleAurrefab}: eguneratuta");
                // A11.10: kontrolagailua aurrefabrikatuen bertsiotik aparte egiaztatzen da (idenpotentea; asset berean berreraikitzen da):
                // eraldaketaren egoerak (UAL2) gehitzean aurrefabrikatuak ez dira aldatzen.
                KontrolagailuaPrestatu(aplikatu, aldaketak);
                return (MultzoAurrefab, IrakasleAurrefab);
            }

            if (!multzoaOndo)
            {
                aldaketak.Add($"Aurrefabrikatua: {MultzoAurrefab} ({MultzoBertsioa})");
            }

            if (!irakasleaOndo)
            {
                aldaketak.Add($"Aurrefabrikatua: {IrakasleAurrefab} ({IrakasleBertsioa})");
            }

            if (!aplikatu)
            {
                return (MultzoAurrefab, IrakasleAurrefab);
            }

            (Dictionary<string, Material> m, Dictionary<string, GameObject> piezak, AnimatorController ac) = Aktiboak(true, aldaketak);
            AssetDatabase.SaveAssets();
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                if (!multzoaOndo)
                {
                    var erroa = new GameObject("PF_A11_Ikasgela2AG3");
                    SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                    MultzoaEraiki(erroa.transform, m, piezak);
                    new GameObject(MultzoBertsioa) { tag = "EditorOnly" }.transform.SetParent(erroa.transform, false);
                    Gorde(erroa, MultzoAurrefab);
                    egiaztapenak.Add($"Gordeta: {MultzoAurrefab} ({erroa.GetComponentsInChildren<Renderer>(true).Length} errendatzaile)");
                }

                if (!irakasleaOndo)
                {
                    var gurasoa = new GameObject("Gurasoa");
                    SceneManager.MoveGameObjectToScene(gurasoa, aurrebista);
                    GameObject irakaslea = IrakasleaSortu(gurasoa.transform, ac, m, piezak["PF_A11_Tableta"], Dokumentua("dok_irakaslea_kodea"));
                    irakaslea.transform.SetParent(null, true);
                    SceneManager.MoveGameObjectToScene(irakaslea, aurrebista);
                    irakaslea.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    irakaslea.name = "PF_A11_Irakaslea";
                    new GameObject(IrakasleBertsioa) { tag = "EditorOnly" }.transform.SetParent(irakaslea.transform, false);
                    Gorde(irakaslea, IrakasleAurrefab);
                    egiaztapenak.Add($"Gordeta: {IrakasleAurrefab}");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }

            return (MultzoAurrefab, IrakasleAurrefab);
        }

        private static void Gorde(GameObject o, string bidea)
        {
            PrefabUtility.SaveAsPrefabAsset(o, bidea, out bool ondo);
            if (!ondo)
            {
                throw new IOException($"Ezin izan da gorde {bidea}");
            }
        }

        /// <summary>
        /// Ikasgela trinkoa, erroaren espazioan (arbela jatorrian, aurrealdea +Z). Bankuko neurriak: posizio guztiak bankuko arbelarekiko
        /// (7, 0, 9,98; yaw 180) kalkulatuta, R180-rekin (x eta z alderantzikatuta), eta tarte txikiagoekin (11 × 11 m-ko gela baterako).
        /// </summary>
        private static void MultzoaEraiki(Transform erroa, Dictionary<string, Material> m, Dictionary<string, GameObject> piezak)
        {
            if (AtrezzoaPrest)
            {
                MultzoaEraikiV2(erroa, m, piezak);
                return;
            }

            // Arbela eta testuak (bankuan: z 9,955 = arbelaren aurrean 2,5 cm; testuak 180° arbelarekiko).
            GameObject arbela = Instantziatu(piezak["PF_A11_Arbela"], erroa, Vector3.zero, 0f);
            arbela.name = "Arbela";
            Color klera = new Color(0.9f, 0.93f, 0.9f);
            Quaternion t = Quaternion.Euler(0f, 180f, 0f);
            MunduTestua(erroa, "Arbela_Izenburua", new Vector3(0f, 2.58f, 0.025f), t, new Vector2(5.8f, 0.42f),
                "P R O T O C O L   Z E R O", 120, new Color(0.25f, 0.85f, 1f), TextAnchor.MiddleCenter, 0.0028f);
            MunduTestua(erroa, "Arbela_Kodea", new Vector3(1.7f, 1.62f, 0.025f), t, new Vector2(2.75f, 1.7f),
                "<color=#FFB833>public void</color> abiaraziErreaktorea() {\n   <color=#FFB833>if</color> (t > MUGA && <color=#FF6B5A>!esperimentuaMartxan</color>)   <color=#FF6B5A><b>← ???</b></color>\n"
                + "       protokoloZero.aktibatu();\n   nukleoa.potentzia(1.4);\n}\n\n<color=#FF6B5A><b>// NON DAGO IRUZKINA ???</b></color>\n<color=#7FBF7F>/** Javadoc: zer, zergatik, nork */</color>",
                64, klera, TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(erroa, "Arbela_Diagrama", new Vector3(-1.6f, 1.98f, 0.025f), t, new Vector2(2.7f, 0.95f),
                "[ NUKLEOA ] ──► [ SORGAILUAK ] ──► [ SAREA ]\n      │                                                  ▲\n"
                + "      └──── <color=#FF6B5A>esperimentua (2AG3)</color> ────┘", 52, klera, TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(erroa, "Arbela_Formulak", new Vector3(-1.6f, 1.12f, 0.025f), t, new Vector2(1.9f, 0.8f),
                "P(t) = P0 · e^(λt)\nΔT > MUGA  =>  PZ.aktibatu()\nλ = ln2 / T½      Q = m·c·ΔT", 58, new Color(1f, 0.92f, 0.6f), TextAnchor.UpperLeft, 0.0022f);
            MunduTestua(erroa, "Arbela_Abisua", new Vector3(-1.9f, 0.78f, 0.025f), t, new Vector2(2.3f, 0.3f),
                "<b>IRUZKINAK DERRIGORREZKOAK!!!</b>", 70, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter, 0.0022f);
            MunduTestua(erroa, "Goiburua", new Vector3(0f, 3.25f, 0.03f), t, new Vector2(6.0f, 0.36f),
                "<b>2AG3  ·  GARAPEN LABORATEGIA</b>   <color=#5E7380>Iruzkinik gabeko koderik ez</color>", 80, new Color(0.88f, 0.94f, 1f), TextAnchor.MiddleCenter, 0.0024f);

            // Irakaslearen mahaia eta commit-terminala (bankuan mahaiarekiko: testua (0,45; 1,06; −0,179) 180°; bilgarria (0,45; 0,9; 0,6)).
            Vector3 im = new Vector3(-2.3f, 0f, 1.5f);
            GameObject irakMahaia = Instantziatu(piezak["PF_A11_IrakasleMahaia"], erroa, im, 0f);
            irakMahaia.name = "IrakasleMahaia";
            MunduTestua(irakMahaia.transform, "Terminala_Commit", im + new Vector3(0.45f, 1.06f, -0.171f), t, new Vector2(0.54f, 0.32f),
                "<color=#FFB833>$ git log -1</color>\ncommit <b>7f3a9c1</b>\nEgilea: ikaslea07@2ag3\nData:   27/11 02:43\nMezua:  <color=#FF6B5A>konpondu</color>\n\n<color=#5E7380>[E] irakurri</color>",
                20, new Color(0.62f, 1f, 0.72f), TextAnchor.UpperLeft, 0.0007f);
            Bilgarria(erroa, "Dok_Commit", im + new Vector3(0.45f, 0.9f, 0.6f), Dokumentua("dok_commit_0243"), LedTxikia(erroa, im + new Vector3(-0.4f, 0.86f, 0.3f), m["a11_pantaila_ziana"]));

            // Ikas-mahaiak (2 × 2), monitoreak (Java kodea) eta aulkiak (ikasleak +Z aldean, arbelari begira).
            string[] kodeak = JavaKodeak();
            int pantaila = 0;
            foreach (float z in new[] { 3.0f, 4.9f })
            {
                foreach (float x in new[] { -1.2f, 1.2f })
                {
                    var p = new Vector3(x, 0f, z);
                    GameObject mahaia = Instantziatu(piezak["PF_A11_IkasMahaia"], erroa, p, 0f);
                    mahaia.name = $"IkasMahaia_{pantaila / 2}";
                    Instantziatu(piezak["PF_A11_Aulkia"], erroa, p + new Vector3(-0.38f, 0f, 0.72f), 180f + ((x * 7f + z * 13f) % 24f - 12f));
                    Instantziatu(piezak["PF_A11_Aulkia"], erroa, p + new Vector3(0.38f, 0f, 0.72f), 180f + ((x * 11f + z * 5f) % 24f - 12f));
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        MunduTestua(mahaia.transform, $"Kodea_{pantaila}", p + new Vector3(sx * 0.38f, 1.02f, -0.175f), t, new Vector2(0.5f, 0.28f),
                            kodeak[pantaila % kodeak.Length], 18, new Color(0.62f, 1f, 0.72f), TextAnchor.UpperLeft, 0.0007f);
                        pantaila++;
                    }
                }
            }

            // Tableta (004 esperimentuaren erregistroa) eskuineko atzeko mahaian.
            Vector3 tp = new Vector3(1.45f, 0.76f, 5.05f);
            GameObject tableta = Instantziatu(piezak["PF_A11_Tableta"], erroa, tp, -157f);
            tableta.name = "Tableta_004";
            Bilgarria(erroa, "Dok_Esperimentua", tp + new Vector3(0f, 0.04f, 0f), Dokumentua("dok_esperimentua_004"), tableta.GetComponent<Renderer>());

            // Arauen kartela arbelaren ondoan (horma berean).
            var kp = new Vector3(3.9f, 1.65f, 0.04f);
            // Bankuan bezala: panela yaw 0 (aurrealdea +Z, gelara) eta testua 180°.
            GameObject kartela = Instantziatu(piezak["PF_A11_SeinalePanela"], erroa, kp, 0f);
            kartela.name = "Kartela_Arauak";
            kartela.transform.localScale = new Vector3(0.42f, 1.9f, 1f);
            MunduTestua(erroa, "Kartela_Arauak_Testua", kp + new Vector3(0f, 0f, 0.04f), t, new Vector2(1.0f, 1.08f),
                "<b><color=#40D9FF>2AG3 · ARAUAK</color></b>\n\n1. Iruzkinik gabeko koderik ez.\n2. Javadoc-a derrigorrezkoa.\n3. Testak commit aurretik.\n"
                + "4. Erreaktorea: irakaslearen baimenarekin.\n5. «konpondu» ez da commit-mezu bat.", 34, new Color(0.88f, 0.94f, 1f), TextAnchor.UpperLeft, 0.0018f);
            Bilgarria(erroa, "Dok_Arauak", kp + new Vector3(0f, -0.45f, 0.21f), Dokumentua("dok_2ag3_arauak"), LedTxikia(erroa, kp + new Vector3(0.4f, -0.57f, 0.05f), m["a11_pantaila_ziana"]));
        }

        /// <summary>
        /// A11.11: ikasgela trinkoa atrezzo berriarekin (A11AtrezzoTresna): arbela propioa (praktika, arkitektura, UML, formulak), irakaslearen
        /// mahaia (Poly Haven) commit-terminalarekin, 2 × 2 lanpostu (monitoreak, teklatuak, dorreak, aulkiak, kableak), iragarki-taula
        /// (arauak, ordutegia, commit-mezuak) eta tableta. Neurri berak (11 × 11 m-ko Lab1, arbela ekialdeko hormaren kontra): kokapen zaharrak.
        /// Sabaia eta hormetako atrezzoa ez (M1-eko gelaren geometria kit-arena da; metadatuz bakarrik ezagutzen da).
        /// </summary>
        private static void MultzoaEraikiV2(Transform erroa, Dictionary<string, Material> m, Dictionary<string, GameObject> piezak)
        {
            GameObject arbela = Jarri("IM_Arbela", erroa, Vector3.zero, Vector3.zero);
            arbela.name = "Arbela";
            ArbelaTestuakLokal(arbela.transform);
            // A11.11: goiburua kartel fisikoa (M1-eko Lab1-en sabaia 5 m-ra dago: metadatuak).
            Kartela(erroa, "Kartela_Goiburua", new Vector3(0f, 3.3f, 0f), 0f, 1f, "2AG3", "GARAPEN LABORATEGIA · PROTOCOL ZERO", "LAB1", new Color(0.25f, 0.85f, 1f));

            // Irakaslearen mahaia: irakaslea arbelaren aldean (yaw 180); commit-terminala irakaslearen monitorean (mahaiaren eta arbelaren artetik irakurtzen da).
            (Transform irak, GameObject irakMon) = IrakasleGunea(erroa, new Vector3(-2.3f, 0f, 1.5f), 180f);
            PantailaTestua(irakMon, "Terminala_Commit",
                "<color=#FFB833>$ git log -1</color>\ncommit <b>7f3a9c1</b>\nEgilea: ikaslea07@2ag3\nData:   27/11 02:43\nMezua:  <color=#FF6B5A>konpondu</color>\n\n<color=#5E7380>[E] irakurri</color>", 20);
            Bilgarria(erroa, "Dok_Commit", irak.TransformPoint(new Vector3(0.45f, 0.95f, 0.78f)), Dokumentua("dok_commit_0243"),
                LedTxikia(erroa, irak.TransformPoint(new Vector3(0.75f, 0.8f, -0.05f)), m["a11_pantaila_ziana"]));

            // Lanpostuak (2 × 2): ikasleak +Z aldean, arbelari begira.
            string[] testuak = PantailaTestuak();
            int pantaila = 0;
            int n = 0;
            foreach (float z in new[] { 3.0f, 4.9f })
            {
                foreach (float x in new[] { -1.2f, 1.2f })
                {
                    bool tabletaMahaia = x > 0f && z > 4f;
                    IkasPostua(erroa, $"IkasMahaia_{n++}", new Vector3(x, 0f, z), 0f, testuak, ref pantaila, Mathf.RoundToInt(x * 10f + z * 100f), !tabletaMahaia);
                }
            }

            // Tableta (004 esperimentuaren erregistroa) eskuineko atzeko lanpostuaren aurrealdean.
            Vector3 tp = new Vector3(1.2f, 0.752f, 5.2f);
            GameObject tableta = Instantziatu(piezak["PF_A11_Tableta"], erroa, tp, 16f);
            tableta.name = "Tableta_004";
            Bilgarria(erroa, "Dok_Esperimentua", tp + new Vector3(0f, 0.05f, 0f), Dokumentua("dok_esperimentua_004"), tableta.GetComponent<Renderer>());

            // Iragarki-taula arbelaren ondoan (horma berean): arauak, ordutegia, commit-mezuak.
            IragarkiTaula(erroa, new Vector3(3.95f, 1.55f, 0f), 0f, m);
            Bilgarria(erroa, "Dok_Arauak", new Vector3(3.65f, 0.95f, 0.55f), Dokumentua("dok_2ag3_arauak"),
                LedTxikia(erroa, new Vector3(4.45f, 1.13f, 0.035f), m["a11_pantaila_ziana"]));
        }

        /// <summary>
        /// Hormako terminal txikia (dokumentuetarako, misioetan): kutxa iluna, pantaila argitsua eta testua. Jatorria hormaren gainazalean,
        /// aurrealdea +Z. NarratibaMisioTresna-k erabiltzen du (PF_A11_HormaTerminala).
        /// </summary>
        internal static string HormaTerminala(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            const string bidea = PiezaKarpeta + "/PF_A11_HormaTerminala.prefab";
            const string bertsioa = "HormaTerminala_v2";
            if (BertsioaDu(bidea, bertsioa))
            {
                egiaztapenak.Add($"{bidea}: eguneratuta");
                return bidea;
            }

            aldaketak.Add($"Aurrefabrikatua: {bidea} ({bertsioa})");
            if (!aplikatu)
            {
                return bidea;
            }

            Dictionary<string, Material> m = MaterialGuztiak(true, aldaketak);
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject("PF_A11_HormaTerminala");
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                Kutxa(erroa.transform, "Kutxa", new Vector3(0f, 1.45f, 0.04f), new Vector3(0.62f, 0.46f, 0.08f), m["iluna"]);
                // v2: pantaila iluna (monitoreen materiala) eta testu ziana: v1-eko pantaila ziana argiegia zen eta testua ez zen irakurtzen.
                Kutxa(erroa.transform, "Pantaila", new Vector3(0f, 1.47f, 0.081f), new Vector3(0.52f, 0.32f, 0.004f), m["a11_pantaila"], false);
                MunduTestua(erroa.transform, "Testua", new Vector3(0f, 1.47f, 0.085f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.5f, 0.3f),
                    "<b>TERMINALA</b>\n<color=#7F95A8>[E] irakurri</color>", 40, new Color(0.35f, 0.9f, 1f), TextAnchor.MiddleCenter, 0.001f);
                new GameObject(bertsioa) { tag = "EditorOnly" }.transform.SetParent(erroa.transform, false);
                Gorde(erroa, bidea);
                egiaztapenak.Add($"Gordeta: {bidea}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }

            return bidea;
        }
    }
}
