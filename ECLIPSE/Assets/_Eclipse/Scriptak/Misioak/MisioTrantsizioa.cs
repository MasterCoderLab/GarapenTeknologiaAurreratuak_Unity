using System.Collections;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Eclipse.Misioak
{
    /// <summary>
    /// A13.2: misioen arteko trantsizio fisikoa esklusa batean (M1 → M2, M2 → M3), eszenak bateratu gabe.
    /// - Misio-eszena bakoitza kargatzean (sceneLoaded, Start-en aurretik) esklusak jartzen ditu MisioTrantsizioak-eko datuekin; irteerako
    ///   zaharra (MisioIrteera trigger-a) desaktibatu eta esklusaren atera eramaten da (HUD-eko markatzailea eta mapa).
    /// - Irteera (LevelManager.HurrengoaKargatu → <see cref="Kargatu"/>): atea itxita dagoela, presio-zikloan hurrengo eszena
    ///   asinkronoki kargatzen da (allowSceneActivation = false), gutxienez 3,2 s; gero argien dirdira labur bat eta aktibazioa.
    /// - Iritsiera: jokalaria sarrerako esklusaren ganberan agertzen da, irteerako pose erlatibo berarekin (posizioa, yaw-a, pitch-a), eta
    ///   zikloa bukatu ondoren aurreko atea irekitzen da. Esklusaren zurrumurrua eszena-aldaketan zehar iraunkorra da (DontDestroyOnLoad)
    ///   eta giro-soinua apaltzen da atea itxita dagoen bitartean.
    /// - Memoria: karga aurretik, bi eszenak batera daudenean (gailurra) eta aktibazioaren ondoren neurtzen da (ECL_TRANTSIZIOA_MEMORIA).
    /// </summary>
    public sealed class MisioTrantsizioa : MonoBehaviour
    {
        public const string Marka = "ECL_TRANTSIZIOA";
        public const string Aurrefab = "Misioak/PF_Esklusa";
        public const float ZikloMinimoa = 3.2f;

        private static MisioTrantsizioa _instantzia;
        private static bool _iristen;
        private static Vector3 _posLokala;
        private static float _yawLokala;
        private static float _pitch;
        private static float? _iluntzeHasiera;

        private AudioSource _begizta;
        private bool _aktiboa;
        private float _begiztaHelburua;

        /// <summary>Trantsizio bat martxan (atea itxita eta karga/aktibazioa): pausa-menua ez da irekitzen.</summary>
        public static bool Aktiboa => _instantzia != null && _instantzia._aktiboa;

        public static Esklusa IrteeraEsklusa { get; private set; }

        public static Esklusa SarreraEsklusa { get; private set; }

        /// <summary>Azken trantsizioaren neurketak (probetarako): memoria MB-tan eta denborak.</summary>
        public static string AzkenTxostena { get; private set; } = string.Empty;

        /// <summary>Probetarako eta batch-erako: esklusak ez sortu (lehengo trigger-a eta karga sinkronoa).</summary>
        public static bool Desgaituta { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Berrezarri()
        {
            _instantzia = null;
            _iristen = false;
            _iluntzeHasiera = null;
            IrteeraEsklusa = null;
            SarreraEsklusa = null;
            AzkenTxostena = string.Empty;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            if (_instantzia == null)
            {
                var o = new GameObject("ECLIPSE_MisioTrantsizioa");
                DontDestroyOnLoad(o);
                _instantzia = o.AddComponent<MisioTrantsizioa>();
                _instantzia._begizta = o.AddComponent<AudioSource>();
                _instantzia._begizta.playOnAwake = false;
                _instantzia._begizta.loop = true;
                _instantzia._begizta.spatialBlend = 0f;
                _instantzia._begizta.volume = 0f;
            }

            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (modua != LoadSceneMode.Single)
            {
                return;
            }

            IrteeraEsklusa = null;
            SarreraEsklusa = null;
            if (!eszena.name.StartsWith("Mision0", System.StringComparison.Ordinal) || Desgaituta || Application.isBatchMode)
            {
                _iristen = false;
                return;
            }

            EsklusaKokapena sarrera = MisioTrantsizioak.Sarrera(eszena.name);
            EsklusaKokapena irteera = MisioTrantsizioak.Irteera(eszena.name);
            if (sarrera == null && irteera == null)
            {
                _iristen = false;
                return;
            }

            GameObject aurrefab = Resources.Load<GameObject>(Aurrefab);
            if (aurrefab == null)
            {
                Debug.LogError($"{Marka}_ERROR Ez dago Resources/{Aurrefab}: lehengo irteera erabiltzen da.");
                _iristen = false;
                return;
            }

            if (sarrera != null)
            {
                SarreraEsklusa = Sortu(aurrefab, eszena, sarrera, _iristen);
            }
            else
            {
                _iristen = false;
            }

            if (irteera != null)
            {
                IrteeraEsklusa = Sortu(aurrefab, eszena, irteera, false);
                IrteeraZaharraEgokitu(eszena, IrteeraEsklusa);
            }
        }

        private static Esklusa Sortu(GameObject aurrefab, Scene eszena, EsklusaKokapena k, bool iristen)
        {
            GameObject o = Instantiate(aurrefab);
            o.name = $"Esklusa_{k.Kodea}_{(k.Irteera ? "Irteera" : "Sarrera")}";
            SceneManager.MoveGameObjectToScene(o, eszena);
            var e = o.GetComponent<Esklusa>();
            e.Konfiguratu(k, iristen);
            Physics.SyncTransforms();
            return e;
        }

        /// <summary>Lehengo irteera-trigger-a desaktibatu eta esklusaren atera eraman (HUD-eko markatzailea, mapa eta ibilbidea).</summary>
        private static void IrteeraZaharraEgokitu(Scene eszena, Esklusa e)
        {
            foreach (GameObject erroa in eszena.GetRootGameObjects())
            {
                foreach (MisioIrteera irteera in erroa.GetComponentsInChildren<MisioIrteera>(true))
                {
                    if (irteera.TryGetComponent(out Collider c))
                    {
                        c.enabled = false;
                    }

                    Vector3 p = e.Kokapena3D;
                    irteera.transform.position = new Vector3(p.x, irteera.transform.position.y, p.z);
                    Debug.Log($"{Marka}_IRTEERA_ZAHARRA {irteera.name} → esklusaren atea {irteera.transform.position}");
                }
            }
        }

        // ---------- Jokalaria (LevelManager-etik) ----------

        /// <summary>
        /// LevelManager.JokalariaSortu-k: sarrerako esklusa badago, jokalaria ganberan sortzen da (iristean, irteerako pose erlatiboarekin;
        /// bestela ganberaren erdian, aurrera begira).
        /// </summary>
        public static void SpawnGainidatzi(ref Vector3 oinak, ref Quaternion biraketa)
        {
            Esklusa e = SarreraEsklusa;
            if (e == null || e.Kokapena == null)
            {
                return;
            }

            Vector3 lokala = _iristen ? _posLokala : new Vector3(0f, 0f, -0.3f);
            float yaw = _iristen ? _yawLokala : 0f;
            (Vector3 p, float y) = EsklusaLogika.PoseaTransferitu(lokala, yaw, e.Kokapena.Jatorria, e.Kokapena.Yaw);
            oinak = p + Vector3.up * 0.05f;
            biraketa = Quaternion.Euler(0f, y, 0f);
        }

        /// <summary>Jokalaria sortu ondoren: begiradaren pitch-a berreskuratu eta iritsieraren egoera garbitu.</summary>
        public static void JokalariaSortuta(Proba.EsploratzaileKontrola kontrola)
        {
            if (kontrola != null && _iristen && SarreraEsklusa != null)
            {
                kontrola.PitchEzarri(_pitch);
                Debug.Log($"{Marka}_IRITSITA {SarreraEsklusa.Kokapena.Kodea} pose lokala {_posLokala} yaw {_yawLokala:0.0} pitch {_pitch:0.0} → {kontrola.transform.position} yaw {kontrola.BegiradaYaw:0.0}");
            }

            _iristen = false;
        }

        /// <summary>
        /// A13.2: HUD-aren nabigazio-sarea (uholdea) jokalariaren posiziotik eraikitzen da. Jokalaria sarrerako esklusaren ganberan
        /// badago (aurreko atea oraindik itxita), uholdea ganberan geratuko litzateke (46 nodo M2-n, 11 670 ordez): orduan aurreko atearen
        /// kanpoko puntu batetik hasten da.
        /// </summary>
        public static Vector3 NabigazioHasiera(Vector3 jokalaria)
        {
            Esklusa e = SarreraEsklusa;
            if (e == null || !EsklusaLogika.Barruan(e.transform.InverseTransformPoint(jokalaria), 0f))
            {
                return jokalaria;
            }

            float z = EsklusaLogika.BarneLuzera * 0.5f + EsklusaLogika.MarkoSakonera + 1.2f;
            Vector3 kanpoa = e.transform.TransformPoint(new Vector3(0f, 0f, z));
            if (Physics.Raycast(kanpoa + Vector3.up * 1.5f, Vector3.down, out RaycastHit jo, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                kanpoa = jo.point;
            }

            Debug.Log($"{Marka}_NABIGAZIOA esklusatik kanpo hasita: {kanpoa}");
            return kanpoa;
        }

        /// <summary>JokoMenua-k (eszena berriaren hasierako iluntzea): esklusaz iristean, iluntze laburra bakarrik (ez pantaila beltz luzerik).</summary>
        public static float? IluntzeHasieraHartu()
        {
            float? v = _iluntzeHasiera;
            _iluntzeHasiera = null;
            return v;
        }

        // ---------- Irteera ----------

        /// <summary>
        /// LevelManager.HurrengoaKargatu-k: irteerako esklusa badago, trantsizio fisikoa hasi eta true itzuli (LevelManager-ek ez du ezer
        /// kargatzen). Bestela false (lehengo karga sinkronoa).
        /// </summary>
        public static bool Kargatu(string eszena)
        {
            if (_instantzia == null || IrteeraEsklusa == null || _instantzia._aktiboa || string.IsNullOrEmpty(eszena))
            {
                return false;
            }

            _instantzia.StartCoroutine(_instantzia.Trantsizioa(eszena, IrteeraEsklusa));
            return true;
        }

        private IEnumerator Trantsizioa(string eszena, Esklusa e)
        {
            _aktiboa = true;
            float denbora0 = Time.realtimeSinceStartup;
            long m0 = Profiler.GetTotalAllocatedMemoryLong();
            long r0 = Profiler.GetTotalReservedMemoryLong();
            long g0 = Profiler.GetAllocatedMemoryForGraphicsDriver();
            e.ZikloaHasi();
            SoinuLaguntzailea.Jo2D(Esklusa.Klipa("Esklusa_Presioa"), 0.75f);
            BegiztaHasi(0.55f);
            StartCoroutine(GiroaAldatu(0.3f, 1.2f));
            Debug.Log($"{Marka}_HASI {SceneManager.GetActiveScene().name} → {eszena} (memoria {Mb(m0)} MB, erreserbatua {Mb(r0)} MB, grafikoak {Mb(g0)} MB)");

            AsyncOperation op;
#if UNITY_EDITOR
            op = EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Eclipse/Eszenak/{eszena}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            op = SceneManager.LoadSceneAsync(eszena, LoadSceneMode.Single);
#endif
            if (op == null)
            {
                Debug.LogError($"{Marka}_ERROR {eszena} ezin da kargatu.");
                _aktiboa = false;
                yield break;
            }

            op.allowSceneActivation = false;
            float t0 = Time.time;
            long gailurra = m0;
            long gailurraR = r0;
            while (op.progress < 0.9f || Time.time - t0 < ZikloMinimoa)
            {
                float p = Mathf.Min(op.progress / 0.9f, (Time.time - t0) / ZikloMinimoa);
                if (e != null)
                {
                    e.ZikloAurrerapena(p * 0.95f);
                }

                gailurra = System.Math.Max(gailurra, Profiler.GetTotalAllocatedMemoryLong());
                gailurraR = System.Math.Max(gailurraR, Profiler.GetTotalReservedMemoryLong());
                yield return null;
            }

            float kargaDenbora = Time.realtimeSinceStartup - denbora0;
            long m1 = Profiler.GetTotalAllocatedMemoryLong();
            long g1 = Profiler.GetAllocatedMemoryForGraphicsDriver();

            // Pose erlatiboa gorde (posizioa eta yaw-a moduluaren sisteman, pitch-a) hurrengo eszenako esklusarako.
            var jokalaria = FindAnyObjectByType<Proba.EsploratzaileKontrola>();
            if (jokalaria != null && e != null)
            {
                (_posLokala, _yawLokala) = e.PoseLokala(jokalaria.transform);
                _pitch = jokalaria.BegiradaPitch;
            }
            else
            {
                _posLokala = new Vector3(0f, 0f, 0f);
                _yawLokala = 0f;
                _pitch = 0f;
            }

            _iristen = true;
            // Energia-gorabehera laburra (argien dirdira) aktibazioa estaltzeko; iluntze laburra bakarrik eszena berrian.
            if (e != null)
            {
                e.Dirdira(0.5f);
            }

            yield return new WaitForSeconds(0.22f);
            _iluntzeHasiera = 0.6f;
            GiroSoinua.Biderkatzailea = 0.3f;
            float aktibazio0 = Time.realtimeSinceStartup;
            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }

            float aktibazioa = Time.realtimeSinceStartup - aktibazio0;
            yield return new WaitForSeconds(1f);
            long m2 = Profiler.GetTotalAllocatedMemoryLong();
            long r2 = Profiler.GetTotalReservedMemoryLong();
            long g2 = Profiler.GetAllocatedMemoryForGraphicsDriver();
            AzkenTxostena = $"{eszena}: karga {kargaDenbora:0.00} s, aktibazioa {aktibazioa:0.00} s; memoria aurretik {Mb(m0)} MB, gailurra {Mb(gailurra)} MB "
                            + $"(erreserbatua {Mb(gailurraR)} MB), bi eszenak {Mb(m1)} MB, ondoren {Mb(m2)} MB (erreserbatua {Mb(r2)} MB); grafikoak {Mb(g0)} → {Mb(g1)} → {Mb(g2)} MB";
            Debug.Log($"{Marka}_MEMORIA {AzkenTxostena}");
            // Aurreko atea irekitzen den bitartean, zurrumurrua eta giroa leunki aldatzen dira.
            yield return new WaitForSeconds(0.6f);
            BegiztaHasi(0f);
            yield return GiroaAldatu(1f, 3f);
            _aktiboa = false;
            Debug.Log($"{Marka}_OK {eszena}");
        }

        private static string Mb(long b) => (b / (1024f * 1024f)).ToString("0", System.Globalization.CultureInfo.InvariantCulture);

        private void BegiztaHasi(float bolumena)
        {
            _begiztaHelburua = bolumena;
            if (bolumena > 0f && !_begizta.isPlaying)
            {
                _begizta.clip = Esklusa.Klipa("Esklusa_Haizagailua");
                _begizta.volume = 0f;
                _begizta.Play();
            }
        }

        private void Update()
        {
            if (_begizta == null)
            {
                return;
            }

            float helburua = _begiztaHelburua * JokoAukerak.Efektuak;
            _begizta.volume = Mathf.MoveTowards(_begizta.volume, helburua, Time.unscaledDeltaTime * 0.6f);
            if (_begiztaHelburua <= 0f && _begizta.isPlaying && _begizta.volume <= 0.001f)
            {
                _begizta.Stop();
            }
        }

        private static IEnumerator GiroaAldatu(float helburua, float iraupena)
        {
            float hasiera = GiroSoinua.Biderkatzailea;
            float t = 0f;
            while (t < iraupena)
            {
                t += Time.unscaledDeltaTime;
                GiroSoinua.Biderkatzailea = Mathf.Lerp(hasiera, helburua, t / iraupena);
                yield return null;
            }

            GiroSoinua.Biderkatzailea = helburua;
        }
    }
}
