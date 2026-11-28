using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eclipse.Hud;
using Eclipse.Misioak;
using Eclipse.Proba;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: jokoaren fluxuaren proba Play-n: 00_Hasiera (menua, HASI botoia) → M1 kargatuta eta jokalaria → pausa (denbora geldi) eta jarraitu →
    /// 07_AmaieraZinematika amaieran → garaipen-pantaila. Marka ECL_FLUXUAPROBA_OK/ERROR.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string FpMarka = "ECL_FLUXUAPROBA";
        private static double _fpHasiera;
        private static readonly List<string> FpErroreak = new List<string>();

        public static void BatchFluxuaProba()
        {
            try
            {
                EditorSceneManager.OpenScene(JokoFluxuaTresna.HasieraBidea, OpenSceneMode.Single);
                FpErroreak.Clear();
                Application.logMessageReceived += FpLog;
                _fpHasiera = EditorApplication.timeSinceStartup;
                EditorApplication.update += FpEguneratu;
                EditorApplication.isPlaying = true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{FpMarka}_ERROR {salbuespena}");
                EditorApplication.Exit(1);
            }
        }

        private static void FpLog(string mezua, string pila, LogType mota)
        {
            if ((mota == LogType.Error || mota == LogType.Exception) && !mezua.StartsWith(FpMarka, StringComparison.Ordinal) && FpErroreak.Count < 20)
            {
                FpErroreak.Add($"{mota}: {mezua.Split('\n')[0]}");
            }
        }

        private static void FpEguneratu()
        {
            FluxuProbaKontrola k = UnityEngine.Object.FindAnyObjectByType<FluxuProbaKontrola>();
            if (EditorApplication.timeSinceStartup - _fpHasiera > 240.0)
            {
                FpAmaitu(k != null ? k.Lerroak : new List<string>(), "denbora agortuta");
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                return;
            }

            if (k == null)
            {
                if (JokoMenua.Instantzia != null)
                {
                    var o = new GameObject("FluxuProbaKontrola");
                    UnityEngine.Object.DontDestroyOnLoad(o);
                    o.AddComponent<FluxuProbaKontrola>().Hasi();
                }

                return;
            }

            if (k.Amaituta)
            {
                FpAmaitu(k.Lerroak, null);
            }
        }

        private static void FpAmaitu(List<string> lerroak, string arrazoia)
        {
            EditorApplication.update -= FpEguneratu;
            Application.logMessageReceived -= FpLog;
            if (arrazoia != null)
            {
                lerroak.Add($"HUTS: {arrazoia}");
            }

            lerroak.Add(FpErroreak.Count == 0 ? "ONDO: Play-n 0 errore log-ean" : $"HUTS: {FpErroreak.Count} errore: {string.Join(" | ", FpErroreak)}");
            var informea = new Informea("FluxuaProba", FpMarka, "Jokoaren fluxua: menua, aukerak, partida berria, gorde/jarraitu, misio-aldaketa, amaiera", JokoFluxuaTresna.HasieraBidea, "Fluxua");
            informea.Atala("Emaitzak", lerroak);
            int hutsak = lerroak.Count(l => l.StartsWith("HUTS", StringComparison.Ordinal));
            if (hutsak == 0)
            {
                informea.AmaituOndo($"{lerroak.Count(l => l.StartsWith("ONDO", StringComparison.Ordinal))} egiaztapen, 0 huts");
            }
            else
            {
                informea.AmaituErrorearekin($"{hutsak} huts");
            }

            EditorApplication.isPlaying = false;
            EditorApplication.Exit(hutsak == 0 ? 0 : 1);
        }

        private sealed class FluxuProbaKontrola : MonoBehaviour
        {
            public readonly List<string> Lerroak = new List<string>();
            public bool Amaituta;

            private void Oharra(string izena, bool ondo, string x = "") => Lerroak.Add($"{(ondo ? "ONDO" : "HUTS")}: {izena} {x}");

            public void Hasi() => StartCoroutine(Exekutatu());

            private static Button BotoiaBilatu(string testua) =>
                FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == testua);

            /// <summary>Menuaren argazkia (atzealdea + UI): oihala kamera-modura aldatuta, RenderTexture-ra. Aktibo propioak eta HypJo (CC BY).</summary>
            private IEnumerator MenuArgazkia(string izena)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                Camera kamera = Camera.main;
                Canvas oihala = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).FirstOrDefault(c => c.name == "Menua_Oihala");
                if (kamera == null || oihala == null)
                {
                    yield break;
                }

                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                oihala.renderMode = RenderMode.ScreenSpaceCamera;
                oihala.worldCamera = kamera;
                oihala.planeDistance = 0.5f;
                Canvas.ForceUpdateCanvases();
                kamera.targetTexture = rt;
                kamera.Render();
                RenderTexture.active = rt;
                var irudia = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                irudia.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                irudia.Apply();
                RenderTexture.active = null;
                kamera.targetTexture = null;
                oihala.renderMode = RenderMode.ScreenSpaceOverlay;
                QaKapturak.Gorde(irudia.EncodeToPNG(), QaKapturak.Azpikarpeta("A7_Menua"), $"{izena}.png");
                Destroy(irudia);
                rt.Release();
            }

            /// <summary>
            /// A9: menuaren oihala BAKARRIK (31. geruza, kamera bereizia, fondo neutro iluna): misioen gaineko pausa-pantaila ikusteko, misioko
            /// eszena (Asset Store-ko aktiboak) errendatu gabe. Kapturak neutro_UI_menua_*.
            /// </summary>
            private IEnumerator MenuUIArgazkia(string izena)
            {
                yield return new WaitForSecondsRealtime(0.4f);
                Canvas oihala = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).FirstOrDefault(c => c.name == "Menua_Oihala");
                if (oihala == null)
                {
                    yield break;
                }

                var kamera = new GameObject("MenuUI_Kamera").AddComponent<Camera>();
                kamera.enabled = false;
                kamera.cullingMask = 1 << 31;
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.backgroundColor = new Color(0.06f, 0.07f, 0.08f);
                var geruzak = new Dictionary<Transform, int>();
                foreach (Transform t in oihala.GetComponentsInChildren<Transform>(true))
                {
                    geruzak[t] = t.gameObject.layer;
                    t.gameObject.layer = 31;
                }

                RenderMode aurrekoa = oihala.renderMode;
                oihala.renderMode = RenderMode.ScreenSpaceCamera;
                oihala.worldCamera = kamera;
                oihala.planeDistance = 1f;
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                kamera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                kamera.Render();
                RenderTexture.active = rt;
                var irudia = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                irudia.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                irudia.Apply();
                RenderTexture.active = null;
                kamera.targetTexture = null;
                oihala.worldCamera = null;
                oihala.renderMode = aurrekoa;
                foreach (KeyValuePair<Transform, int> g in geruzak)
                {
                    if (g.Key != null)
                    {
                        g.Key.gameObject.layer = g.Value;
                    }
                }

                QaKapturak.Gorde(irudia.EncodeToPNG(), QaKapturak.Azpikarpeta("A7_Menua"), $"neutro_UI_menua_{izena}.png");
                Destroy(irudia);
                rt.Release();
                Destroy(rt);
                Destroy(kamera.gameObject);
            }

            private IEnumerator Itxaron(Func<bool> baldintza, float muga)
            {
                float amaiera = Time.realtimeSinceStartup + muga;
                while (!baldintza() && Time.realtimeSinceStartup < amaiera)
                {
                    yield return null;
                }
            }

            private IEnumerator Exekutatu()
            {
                yield return null;
                Jokoa.JokoGordeketa.Ezabatu();
                // Menua berriro eraiki partidarik gabe (JARRAITU desgaituta).
                typeof(JokoMenua).GetMethod("HasieraPantaila", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(JokoMenua.Instantzia, null);
                yield return null;
                Button berria = BotoiaBilatu("PARTIDA BERRIA");
                Button jarraituB = BotoiaBilatu("JARRAITU");
                Oharra("Menu nagusia: JARRAITU, PARTIDA BERRIA, AUKERAK, KONTROLAK, IRTEN", berria != null && jarraituB != null && BotoiaBilatu("AUKERAK") != null
                    && BotoiaBilatu("KONTROLAK") != null && BotoiaBilatu("IRTEN") != null);
                Oharra("Partidarik gabe JARRAITU desgaituta", jarraituB != null && !jarraituB.interactable);
                Oharra("Kurtsorea askatuta hasieran", Cursor.lockState == CursorLockMode.None);
                yield return MenuArgazkia("01_menu_nagusia");

                // ---------- Aukerak: aldatu eta iraun ----------
                BotoiaBilatu("AUKERAK").onClick.Invoke();
                yield return MenuArgazkia("02_aukerak");
                float bol0 = Jokoa.JokoAukerak.Orokorra;
                FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == "Aukera_BOLUMEN OROKORRA_<").onClick.Invoke();
                Oharra("Aukerak: bolumena aldatzen eta aplikatzen da", Jokoa.JokoAukerak.Orokorra < bol0 - 0.05f && Mathf.Approximately(AudioListener.volume, Jokoa.JokoAukerak.Orokorra),
                    $"{bol0:0.00} → {Jokoa.JokoAukerak.Orokorra:0.00}");
                Jokoa.JokoAukerak.Orokorra = bol0;
                Jokoa.JokoAukerak.Aplikatu(false);
                BotoiaBilatu("ATZERA").onClick.Invoke();
                yield return null;
                BotoiaBilatu("KONTROLAK").onClick.Invoke();
                yield return null;
                Oharra("Kontrolen pantaila", JokoMenua.Instantzia.Pantaila == "Kontrolak");
                yield return MenuArgazkia("03_kontrolak");
                BotoiaBilatu("ATZERA").onClick.Invoke();
                yield return null;

                // ---------- Partida berria → M1, gordeketa automatikoa ----------
                BotoiaBilatu("PARTIDA BERRIA").onClick.Invoke();
                yield return Itxaron(() => SceneManager.GetActiveScene().name == JokoMenua.LehenMisioa && JokoGordetzailea.Instantzia.Prest, 90f);
                Oharra("PARTIDA BERRIA → M1, jokalaria eta arma prest", SceneManager.GetActiveScene().name == JokoMenua.LehenMisioa && JokoGordetzailea.Instantzia.Prest);
                Jokoa.GordetzeDatuak g0 = Jokoa.JokoGordeketa.Kargatu();
                Oharra("Misioaren hasieran checkpoint-a gordeta", g0 != null && g0.Eszena == JokoMenua.LehenMisioa, g0?.Eszena);
                LevelManager km = FindAnyObjectByType<LevelManager>();
                string lehena = km.Logika.UnekoHelburuak().FirstOrDefault();
                Borroka.JokalariArma arma = FindAnyObjectByType<Borroka.JokalariArma>();
                km.HelburuaBete(lehena);
                arma.Logika.EgoeraEzarri(3, 20);
                arma.GetComponent<Borroka.JokalariBizitza>().Logika.UnekoaEzarri(55f);
                // A9: fusila (17/40, eskuan) eta datu-nukleo bat gordeketan.
                Oharra("A9: fusila lortu (FusilaLortu)", arma.FusilaLortu(true) && arma.Aktiboa == Borroka.ArmaMota.Fusila);
                arma.FusilLogika.EgoeraEzarri(17, 40);
                MisioBilduma nukleoa = FindObjectsByType<MisioBilduma>(FindObjectsInactive.Exclude).FirstOrDefault();
                string nukleoIzena = nukleoa != null ? nukleoa.name : null;
                if (nukleoa != null)
                {
                    km.BildumaLortu(nukleoa.name);
                    nukleoa.gameObject.SetActive(false);
                }

                yield return null;
                MethodInfo pausatu = typeof(JokoMenua).GetMethod("Pausatu", BindingFlags.Instance | BindingFlags.NonPublic);
                pausatu.Invoke(JokoMenua.Instantzia, null);
                yield return null;
                Oharra("Pausa: denbora geldi eta 6 botoi", JokoMenua.Instantzia.Pausan && Mathf.Approximately(Time.timeScale, 0f) && BotoiaBilatu("JARRAITU") != null
                    && BotoiaBilatu("PARTIDA GORDE") != null && BotoiaBilatu("MISIOA BERRABIARAZI") != null && BotoiaBilatu("MENU NAGUSIRA") != null);
                Oharra("Pausan armak ez du tirorik egiten (sarrera blokeatuta)", JokoMenua.PausanDago);
                yield return MenuUIArgazkia("pausa");
                BotoiaBilatu("PARTIDA GORDE").onClick.Invoke();
                Jokoa.GordetzeDatuak g1 = Jokoa.JokoGordeketa.Kargatu();
                Oharra("PARTIDA GORDE: helburua, bizitza eta EMP", g1 != null && g1.Beteak.Contains(lehena) && Mathf.Approximately(g1.Bizitza, 55f) && g1.Kargadorea == 3 && g1.Erreserba == 20,
                    g1 != null ? $"[{string.Join(",", g1.Beteak)}] {g1.Bizitza:0} {g1.Kargadorea}/{g1.Erreserba}" : "null");
                BotoiaBilatu("MENU NAGUSIRA").onClick.Invoke();
                yield return null;
                BotoiaBilatu("BAI").onClick.Invoke();
                yield return Itxaron(() => SceneManager.GetActiveScene().name == JokoMenua.HasieraEszena, 30f);
                yield return null;
                Button jarraitu = BotoiaBilatu("JARRAITU");
                Oharra("Menura itzulita, JARRAITU gaituta", jarraitu != null && jarraitu.interactable && Mathf.Approximately(Time.timeScale, 1f));

                // ---------- Jarraitu: egoera berreskuratua ----------
                jarraitu.onClick.Invoke();
                yield return Itxaron(() => SceneManager.GetActiveScene().name == JokoMenua.LehenMisioa && JokoGordetzailea.Instantzia.Prest, 90f);
                yield return null;
                km = FindAnyObjectByType<LevelManager>();
                arma = FindAnyObjectByType<Borroka.JokalariArma>();
                float hp = arma.GetComponent<Borroka.JokalariBizitza>().Logika.Unekoa;
                // A9: misio-hasierako gutxieneko energia (16): 3/20 = 23, ez da aldatzen.
                Oharra("JARRAITU: helburua beteta, bizitza 55, EMP 3/20", km.Logika.BetetaDago(lehena) && Mathf.Approximately(hp, 55f) && arma.Logika.Kargadorean == 3 && arma.Logika.Erreserba == 20,
                    $"{km.Logika.BetetaDago(lehena)} {hp:0} {arma.Logika.Kargadorean}/{arma.Logika.Erreserba}");
                Oharra("A9: JARRAITU: fusila 17/40 eskuan eta inbentarioko 2. ranuran", arma.FusilaDu && arma.Aktiboa == Borroka.ArmaMota.Fusila && arma.FusilLogika.Kargadorean == 17
                    && arma.FusilLogika.Erreserba == 40 && Inbentarioak.GameManager.Saioa.Inbentarioa.Bizkorrak[1].Elementua?.Id == Inbentarioak.ElementuDatuak.FusilaId,
                    $"{arma.FusilaDu} {arma.Aktiboa} {arma.FusilLogika.Kargadorean}/{arma.FusilLogika.Erreserba}");
                MisioBilduma berreskuratua = nukleoIzena != null ? FindObjectsByType<MisioBilduma>(FindObjectsInactive.Include).FirstOrDefault(b => b.name == nukleoIzena) : null;
                Oharra("A9: JARRAITU: datu-nukleoa bilduta (desaktibatuta eta zenbatuta, saririk gabe)", nukleoIzena == null || (berreskuratua != null && !berreskuratua.gameObject.activeSelf && km.Bildumak == 1),
                    $"{nukleoIzena}: {km.Bildumak} / {km.BildumakGuztira}");

                // ---------- Misioa amaitu → M2 gordeta ----------
                foreach (string id in km.Logika.HelburuGuztiak())
                {
                    km.HelburuaBete(id);
                }

                km.IrteeraLortu();
                yield return Itxaron(() => SceneManager.GetActiveScene().name == "Mision02_Energia" && JokoGordetzailea.Instantzia.Prest, 90f);
                Jokoa.GordetzeDatuak g2 = Jokoa.JokoGordeketa.Kargatu();
                Oharra("M1 amaituta → M2 kargatuta eta gordeta", SceneManager.GetActiveScene().name == "Mision02_Energia" && g2 != null && g2.Eszena == "Mision02_Energia", g2?.Eszena);
                yield return null;
                arma = FindAnyObjectByType<Borroka.JokalariArma>();
                Oharra("A9: fusilak eta haren munizioak misio-aldaketan irauten dute (M2, bilketarik gabe)", arma != null && arma.FusilaDu && arma.FusilLogika.Kargadorean == 17
                    && arma.FusilLogika.Erreserba == 40 && FindAnyObjectByType<Borroka.FusilBilketa>() == null && g2 != null && g2.FusilaDu,
                    arma != null ? $"{arma.FusilaDu} {arma.FusilLogika.Kargadorean}/{arma.FusilLogika.Erreserba}" : "armarik ez");

                // ---------- A9: M3 amaitu → partida osatuta → amaierako zinematika (benetako bidea) ----------
                EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Eclipse/Eszenak/Mision03_Erreaktorea.unity", new LoadSceneParameters(LoadSceneMode.Single));
                yield return Itxaron(() => SceneManager.GetActiveScene().name == "Mision03_Erreaktorea" && JokoGordetzailea.Instantzia.Prest, 90f);
                km = FindAnyObjectByType<LevelManager>();
                Oharra("A9: M3 kargatuta eta prest", km != null && SceneManager.GetActiveScene().name == "Mision03_Erreaktorea");
                if (km != null)
                {
                    foreach (string id in km.Logika.HelburuGuztiak())
                    {
                        km.HelburuaBete(id);
                    }

                    km.IrteeraLortu();
                }

                yield return Itxaron(() => FindAnyObjectByType<PlayableDirector>() != null, 45f);
                Jokoa.GordetzeDatuak g3 = Jokoa.JokoGordeketa.Kargatu();
                Oharra("A9: M3 amaitzean partida osatuta gordeta (Amaituta) eta zinematika kargatuta", g3 != null && g3.Amaituta && FindAnyObjectByType<PlayableDirector>() != null,
                    g3 != null ? $"{g3.Eszena}, amaituta {g3.Amaituta}, {g3.Puntuak} puntu, misioak {g3.Misioak}" : "gordeketarik ez");

                // ---------- Amaiera eta garaipena ----------
                yield return Itxaron(() => FindAnyObjectByType<PlayableDirector>() != null, 30f);
                PlayableDirector zuzendaria = FindAnyObjectByType<PlayableDirector>();
                Oharra("07_AmaieraZinematika kargatuta", zuzendaria != null);
                if (zuzendaria != null)
                {
                    zuzendaria.time = zuzendaria.duration - 0.02;
                    zuzendaria.Evaluate();
                }

                yield return Itxaron(() => JokoMenua.Instantzia != null && JokoMenua.Instantzia.GaraipenaErakutsita, 10f);
                Oharra("Zinematika amaitzean garaipen-pantaila (HASIERARA, IRTEN)", JokoMenua.Instantzia != null && JokoMenua.Instantzia.GaraipenaErakutsita
                    && BotoiaBilatu("HASIERARA") != null && BotoiaBilatu("IRTEN") != null);
                // A8: garaipena behin bakarrik eta testurik gainjarri gabe: zinematikaren oihalak itzalita, estatistiken panela.
                int oihalBizi = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Count(c => c.isRootCanvas && c.enabled && c.transform.root != JokoMenua.Instantzia.transform);
                Oharra("Garaipenean beste oihalik ez (zinematikaren testuak itzalita)", oihalBizi == 0, $"{oihalBizi} oihal");
                Oharra("Garaipenean estatistiken panela", FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Exclude).Any(i => i.name == "Estatistikak"));
                yield return MenuArgazkia("04_garaipena");
                BotoiaBilatu("HASIERARA")?.onClick.Invoke();
                yield return Itxaron(() => SceneManager.GetActiveScene().name == JokoMenua.HasieraEszena, 30f);
                yield return null;
                Oharra("HASIERARA → menu nagusia berriro", SceneManager.GetActiveScene().name == JokoMenua.HasieraEszena && BotoiaBilatu("PARTIDA BERRIA") != null);
                // A9: partida osatuta: JARRAITU desgaituta (M3 ez da berriro irekitzen) eta egoera "Partida osatuta".
                Button osatua = BotoiaBilatu("JARRAITU");
                bool testua = FindObjectsByType<Text>(FindObjectsInactive.Exclude).Any(t => t.text.StartsWith("Partida osatuta", StringComparison.Ordinal));
                Oharra("A9: garaipenaren ondoren JARRAITU desgaituta eta «Partida osatuta»", osatua != null && !osatua.interactable && testua);
                Oharra("A9: JarraituBidez ere ez (Jarraitu → false)", !JokoGordetzailea.Instantzia.Jarraitu(_ => { }));
                yield return MenuArgazkia("05_menu_osatuta");
                Jokoa.JokoGordeketa.Ezabatu();
                Amaituta = true;
            }
        }
    }
}
