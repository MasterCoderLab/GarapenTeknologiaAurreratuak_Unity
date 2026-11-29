using System.Collections.Generic;
using System.Linq;
using Eclipse.Jokoa;
using Eclipse.Misioak;
using Eclipse.Npc;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: misio-eszena baten geruza narratiboa runtime-n aplikatzen du (NarratibaMisioa, Resources/Narratiba/NA_&lt;eszena&gt;), jokalaria
    /// eta misioaren edukia (NPC-ak) sortu ondoren, behin: ate-seinaleen materialak, kitaren objektu batzuk ezkutatu (lekua egiteko), piezak,
    /// munduko testuak, dokumentuak, elkarrizketak (misioko NPC-ei edo NPC berriei) eta gertaerak (ahotsak, mezuak, helburuak).
    /// Terminal-baldintzak (MisioTerminala.Baldintza) eta mapako izenak (GelaIzena) eszena honetan bizi diren bitartean. Batch probetan
    /// desgaituta (NarratibaMisioa.Desgaituta). Faseak LevelManager-ek irakurtzen ditu Awake-n (NarratibaMisioa.Faseak).
    /// </summary>
    public sealed class NarratibaMisioKargatzailea : MonoBehaviour
    {
        private const string ErroIzena = "NarratibaMisioa";
        private const string Marka = "ECL_NARRATIBA_MISIOA";

        private NarratibaMisioa _datuak;
        private bool _aplikatuta;
        private float _hasiera;
        private readonly List<GameObject> _piezak = new List<GameObject>();
        private readonly List<NarratibaMisioa.Gertaera> _zain = new List<NarratibaMisioa.Gertaera>();
        private readonly HashSet<NarratibaMisioa.Gertaera> _eginak = new HashSet<NarratibaMisioa.Gertaera>();
        private readonly Dictionary<NarratibaMisioa.Gertaera, float> _abiarazita = new Dictionary<NarratibaMisioa.Gertaera, float>();

        /// <summary>Eszena aktiboko geruza (mapako izenetarako).</summary>
        public static NarratibaMisioKargatzailea Unekoa { get; private set; }

        public NarratibaMisioa Datuak => _datuak;

        public bool Aplikatuta => _aplikatuta;

        /// <summary>Probetarako: sortutako objektuak (piezak, dokumentuak, NPC berriak) eta esleitutako elkarrizketak.</summary>
        public int Sortuak { get; private set; }

        public int Esleituak { get; private set; }

        public int SeinaleAldaketak { get; private set; }

        public int Ezkutatuak { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Garbitu()
        {
            Unekoa = null;
            MisioTerminala.Baldintza = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (NarratibaMisioa.Desgaituta || !eszena.name.StartsWith("Mision0", System.StringComparison.Ordinal))
            {
                return;
            }

            foreach (GameObject erroa in eszena.GetRootGameObjects())
            {
                if (erroa.name == ErroIzena)
                {
                    return;
                }
            }

            NarratibaMisioa datuak = NarratibaMisioa.Kargatu(eszena.name);
            if (datuak == null)
            {
                return;
            }

            var o = new GameObject(ErroIzena);
            SceneManager.MoveGameObjectToScene(o, eszena);
            o.AddComponent<NarratibaMisioKargatzailea>()._datuak = datuak;
        }

        /// <summary>Gelaren izen ikusgaia (mapa); bestela id-a bera.</summary>
        public static string GelaIzena(string id)
        {
            string izena = Unekoa != null && Unekoa._datuak != null ? Unekoa._datuak.GelarenIzena(id) : null;
            return izena ?? id;
        }

        private void OnEnable()
        {
            Unekoa = this;
            MisioTerminala.Baldintza = TerminalBaldintza;
            GameEvents.HelburuaBeteta += HelburuaBeteta;
            NarratibaKudeatzailea.Gertaera += NarratibaGertaera;
        }

        private void OnDisable()
        {
            if (Unekoa == this)
            {
                Unekoa = null;
                MisioTerminala.Baldintza = null;
            }

            GameEvents.HelburuaBeteta -= HelburuaBeteta;
            NarratibaKudeatzailea.Gertaera -= NarratibaGertaera;
        }

        /// <summary>Terminalaren baldintza narratiboa: betetzen ez bada, mezua (eta terminalak ez du helbururik betetzen).</summary>
        private string TerminalBaldintza(string helburua)
        {
            if (_datuak == null)
            {
                return null;
            }

            foreach (NarratibaMisioa.TerminalBaldintza b in _datuak.Baldintzak)
            {
                if (b.Helburua == helburua && !string.IsNullOrEmpty(b.Bandera) && !NarratibaKudeatzailea.Egoera.Bandera(b.Bandera))
                {
                    return b.Mezua;
                }
            }

            return null;
        }

        private void Update()
        {
            if (!_aplikatuta)
            {
                // Jokalaria (LevelManager.Start) eta misioaren edukia (NPC-ak) sortu arte itxaron.
                if (FindAnyObjectByType<EsploratzaileKontrola>() == null)
                {
                    return;
                }

                MisioEdukiKargatzailea edukia = FindAnyObjectByType<MisioEdukiKargatzailea>();
                if (edukia != null && !edukia.Aplikatuta)
                {
                    return;
                }

                Aplikatu();
                return;
            }

            GertaerakEgiaztatu();
        }

        private void Aplikatu()
        {
            _aplikatuta = true;
            _hasiera = Time.time;
            Scene eszena = gameObject.scene;
            SeinaleakAldatu(eszena);
            ObjektuakEzkutatu(eszena);
            PiezakJarri();
            TestuakJarri();
            DokumentuakJarri();
            NpcakJarri();
            _zain.AddRange(_datuak.Gertaerak);
            Debug.Log($"{Marka}_OK {eszena.name}: {SeinaleAldaketak} seinale, {Ezkutatuak} ezkutatuta, {Sortuak} sortuta, {Esleituak} elkarrizketa esleituta, "
                      + $"{_datuak.Gertaerak.Count} gertaera");
        }

        private void SeinaleakAldatu(Scene eszena)
        {
            if (_datuak.SeinaleKartela != null)
            {
                KartelFisikoak(eszena);
                return;
            }

            var aldaketak = new Dictionary<Material, Material>();
            foreach (NarratibaMisioa.GelaIzena g in _datuak.Gelak)
            {
                if (g.Jatorrizkoa != null && g.Berria != null)
                {
                    aldaketak[g.Jatorrizkoa] = g.Berria;
                }
            }

            if (aldaketak.Count == 0)
            {
                return;
            }

            foreach (GameObject erroa in eszena.GetRootGameObjects())
            {
                foreach (Renderer r in erroa.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    bool aldatua = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && aldaketak.TryGetValue(mats[i], out Material berria))
                        {
                            mats[i] = berria;
                            aldatua = true;
                        }
                    }

                    if (aldatua)
                    {
                        r.sharedMaterials = mats;
                        SeinaleAldaketak++;
                    }
                }
            }
        }

        /// <summary>Kartelen kopurua (probetarako eta erregistrorako).</summary>
        public int KartelFisikoakKop { get; private set; }

        /// <summary>Oztopo batekin talka egiten zutelako mugitu edo txikitu diren kartelak (A11.11).</summary>
        public int KartelEgokituakKop { get; private set; }

        /// <summary>
        /// A11.11: ate-seinale zaharrak (testura pixelatua, lodierarik gabeko planoa) kartel fisikoekin ordezkatu: leku eta biraketa berean
        /// (aurrealdea alderantziz: kartelak +Z erakusten du, seinale zaharrak −Z), zabaleraren % 85ean, eta zaharraren errendatzailea itzalita.
        /// Izen laburra, mapako izen luzea, barne-identifikatzaile zaharra eta sailaren kolorea.
        /// </summary>
        private void KartelFisikoak(Scene eszena)
        {
            var gelak = new Dictionary<Material, NarratibaMisioa.GelaIzena>();
            foreach (NarratibaMisioa.GelaIzena g in _datuak.Gelak)
            {
                if (g.Jatorrizkoa != null && !gelak.ContainsKey(g.Jatorrizkoa))
                {
                    gelak[g.Jatorrizkoa] = g;
                }
            }

            if (gelak.Count == 0)
            {
                return;
            }

            Physics.SyncTransforms();
            var egokituak = new List<string>();
            var berriak = new List<(Renderer Zaharra, NarratibaMisioa.GelaIzena Gela)>();
            foreach (GameObject erroa in eszena.GetRootGameObjects())
            {
                foreach (Renderer r in erroa.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial != null && gelak.TryGetValue(r.sharedMaterial, out NarratibaMisioa.GelaIzena g))
                    {
                        berriak.Add((r, g));
                    }
                }
            }

            foreach ((Renderer r, NarratibaMisioa.GelaIzena g) in berriak)
            {
                Transform t = r.transform;
                float zabalera = r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null
                    ? mf.sharedMesh.bounds.size.x * Mathf.Abs(t.lossyScale.x)
                    : r.bounds.size.magnitude * 0.9f;
                float eskala = Mathf.Clamp(zabalera * 0.85f / 2.4f, 0.45f, 1.2f);
                GameObject k = Instantiate(_datuak.SeinaleKartela, t.position, t.rotation * Quaternion.Euler(0f, 180f, 0f), t.parent);
                k.name = $"Kartela_{g.Id}";
                k.transform.localScale = Vector3.one * eskala;
                if (k.TryGetComponent(out SeinaleKartela sk))
                {
                    sk.Ezarri(g.Kodea, g.Izena ?? g.Kodea, g.JatorrizkoId, g.Kolorea);
                }

                r.enabled = false;
                if (KartelaEgokitu(k.transform, out string zer))
                {
                    egokituak.Add($"{k.name} {zer}");
                }

                KartelFisikoakKop++;
                SeinaleAldaketak++;
            }

            KartelEgokituakKop = egokituak.Count;
            if (egokituak.Count > 0)
            {
                Debug.Log($"{Marka}_KARTELAK {KartelFisikoakKop} kartel, {egokituak.Count} egokituta oztopoengatik: {string.Join("; ", egokituak)}");
            }
        }

        /// <summary>
        /// A11.11: kartel fisikoa hormako oztopoetatik libre utzi (zutabeak, markoak, horma perpendikularrak). Seinale zaharra lau-lau zegoen
        /// eta zeharkatu egiten zituen; kartelak lodiera du. Lehenik eskala berean alboetara (0,05 m-ko urratsak, ±0,6 m arte), gero 0,05 txikiago
        /// (0,45 arte). Leku berriak hormaren gainean egon behar du (bi ertzetan horma atzean). Ezer libre ez badago, bere horretan eta ohartarazi.
        /// </summary>
        private static bool KartelaEgokitu(Transform k, out string zer)
        {
            float e0 = k.lossyScale.x;
            Vector3 p0 = k.position;
            if (KartelaLibre(p0, k.rotation, e0))
            {
                zer = string.Empty;
                return false;
            }

            Vector3 eskuina = k.right;
            for (float e = e0; e >= 0.45f - 0.001f; e -= 0.05f)
            {
                for (int i = 0; i <= 24; i++)
                {
                    float d = (i % 2 == 1 ? 1f : -1f) * ((i + 1) / 2) * 0.05f;
                    Vector3 p = p0 + eskuina * d;
                    if (KartelaLibre(p, k.rotation, e) && HormaAtzean(p, k.rotation, e))
                    {
                        k.position = p;
                        k.localScale *= e / e0;
                        zer = $"(mugitu {d:+0.00;-0.00} m, eskala {e0:0.00}→{e:0.00})";
                        return true;
                    }
                }
            }

            zer = "(EZIN: oztopoa ezin saihestu)";
            Debug.LogWarning($"{Marka}_OHARRA {k.name}: kartelak oztopo bat zeharkatzen du eta ez dago leku librerik ±0,6 m-tan.");
            return true;
        }

        /// <summary>Kartelaren plaka (2,4 × 0,56 eskala 1ean, hormatik 0,02–0,08) inongo talka-gorputzik ukitu gabe.</summary>
        private static bool KartelaLibre(Vector3 p, Quaternion biraketa, float e)
        {
            Vector3 aurrea = biraketa * Vector3.forward;
            return !Physics.CheckBox(p + aurrea * 0.05f * e, new Vector3(1.2f * e, 0.28f * e, 0.03f * e), biraketa, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Plakaren bi ertzen atzean horma dago (kartela airean geratu ez dadin alboetara mugitzean).</summary>
        private static bool HormaAtzean(Vector3 p, Quaternion biraketa, float e)
        {
            Vector3 aurrea = biraketa * Vector3.forward;
            Vector3 eskuina = biraketa * Vector3.right;
            foreach (float alde in new[] { -1f, 1f })
            {
                Vector3 jatorria = p + eskuina * (alde * 1.1f * e) + aurrea * 0.3f;
                if (!Physics.Raycast(jatorria, -aurrea, out RaycastHit h, 0.45f, ~0, QueryTriggerInteraction.Ignore) || h.distance < 0.2f)
                {
                    return false;
                }
            }

            return true;
        }

        private void ObjektuakEzkutatu(Scene eszena)
        {
            foreach (NarratibaMisioa.Ezkutatu ez in _datuak.Ezkutatuak)
            {
                Bounds? gela = GelarenMugak(ez.Gela);
                if (gela == null)
                {
                    Debug.LogWarning($"{Marka}_OHARRA ez dago Gela_{ez.Gela}");
                    continue;
                }

                foreach (GameObject erroa in eszena.GetRootGameObjects())
                {
                    foreach (Transform t in erroa.GetComponentsInChildren<Transform>(false))
                    {
                        if (t.name != ez.Izena)
                        {
                            continue;
                        }

                        Renderer r = t.GetComponentInChildren<Renderer>();
                        Vector3 erdia = r != null ? r.bounds.center : t.position;
                        if (gela.Value.Contains(new Vector3(erdia.x, gela.Value.center.y, erdia.z)))
                        {
                            t.gameObject.SetActive(false);
                            Ezkutatuak++;
                        }
                    }
                }
            }
        }

        private static Bounds? GelarenMugak(string id)
        {
            foreach (BoxCollider b in FindObjectsByType<BoxCollider>(FindObjectsInactive.Include))
            {
                if (b.name == "Gela_" + id)
                {
                    return b.bounds;
                }
            }

            return null;
        }

        private void PiezakJarri()
        {
            foreach (NarratibaMisioa.Pieza p in _datuak.Piezak)
            {
                if (p.Aurrefab == null)
                {
                    _piezak.Add(null);
                    continue;
                }

                GameObject o = Instantiate(p.Aurrefab, p.Lekua, Quaternion.Euler(0f, p.Yaw, 0f), transform);
                o.name = string.IsNullOrEmpty(p.Izena) ? p.Aurrefab.name : p.Izena;
                o.transform.localScale = Vector3.Scale(o.transform.localScale, p.Eskala);
                if (p.Oztopoa)
                {
                    OztopoaGehitu(o);
                }

                _piezak.Add(o);
                Sortuak++;
            }
        }

        /// <summary>
        /// NavMesh-ean zuloak (carve), altzari bakoitzeko: piezak umeak baditu (adib. ikasgela osoa), ume zuzen bakoitzak bere oztopoa
        /// (bolumena duten errendatzaileekin: mahaiak, aulkiak, arbela); bestela erroak. Lehen bertsioak multzo osoaren kutxa bakarra
        /// zulatzen zuen (6 × 7,5 m) eta soldadu baten patruila-puntua barruan geratzen zen (A11, 28/11).
        /// </summary>
        private static void OztopoaGehitu(GameObject o)
        {
            int umeak = 0;
            foreach (Transform ume in o.transform)
            {
                if (OztopoBakarra(ume.gameObject))
                {
                    umeak++;
                }
            }

            if (umeak == 0)
            {
                OztopoBakarra(o);
            }
        }

        private static bool OztopoBakarra(GameObject o)
        {
            Renderer[] rs = o.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            if (rs.Length == 0 || o.GetComponent<Canvas>() != null)
            {
                return false;
            }

            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs)
            {
                b.Encapsulate(r.bounds);
            }

            // Txikiegiak (LEDak, tabletak) eta lauak ez dira oztopo.
            if (b.size.y < 0.3f || b.size.x * b.size.z < 0.15f)
            {
                return false;
            }

            var oz = o.AddComponent<NavMeshObstacle>();
            oz.shape = NavMeshObstacleShape.Box;
            oz.carving = true;
            Vector3 s = o.transform.lossyScale;
            Vector3 tamaina = Quaternion.Inverse(o.transform.rotation) * b.size;
            oz.center = o.transform.InverseTransformPoint(b.center);
            oz.size = new Vector3(Mathf.Abs(tamaina.x) / Mathf.Max(0.01f, Mathf.Abs(s.x)), Mathf.Abs(tamaina.y) / Mathf.Max(0.01f, Mathf.Abs(s.y)),
                Mathf.Abs(tamaina.z) / Mathf.Max(0.01f, Mathf.Abs(s.z)));
            return true;
        }

        private void TestuakJarri()
        {
            foreach (NarratibaMisioa.Testua t in _datuak.Testuak)
            {
                Transform gurasoa = t.Gurasoa >= 0 && t.Gurasoa < _piezak.Count && _piezak[t.Gurasoa] != null ? _piezak[t.Gurasoa].transform : null;
                Vector3 lekua = gurasoa != null ? gurasoa.TransformPoint(t.Lekua) : t.Lekua;
                Quaternion bira = (gurasoa != null ? gurasoa.rotation : Quaternion.identity) * Quaternion.Euler(0f, t.Yaw, 0f);
                MunduTestua(gurasoa != null ? gurasoa : transform, t.Izena, lekua, bira, t.Tamaina, t.Edukia, t.Letra, t.Kolorea, t.Lerrokatzea);
            }
        }

        /// <summary>Munduko testua (World Space Canvas, LegacyRuntime letra-tipoa, tamaina automatikoa). 0,0025 m pixel bakoitzeko.</summary>
        public static Text MunduTestua(Transform gurasoa, string izena, Vector3 lekua, Quaternion bira, Vector2 tamainaM, string testua, int letra, Color kolorea,
            TextAnchor lerrokatzea)
        {
            const float pixelM = 0.0025f;
            var o = new GameObject(string.IsNullOrEmpty(izena) ? "Testua" : izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, true);
            var oihala = o.AddComponent<Canvas>();
            oihala.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)o.transform;
            rt.sizeDelta = tamainaM / pixelM;
            rt.SetPositionAndRotation(lekua, bira);
            Vector3 s = o.transform.parent != null ? o.transform.parent.lossyScale : Vector3.one;
            rt.localScale = new Vector3(pixelM / s.x, pixelM / s.y, pixelM / s.z);
            var to = new GameObject("Testua", typeof(RectTransform));
            to.transform.SetParent(o.transform, false);
            var trt = (RectTransform)to.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var t = to.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = letra;
            t.color = kolorea;
            t.alignment = lerrokatzea;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = letra;
            t.raycastTarget = false;
            t.text = testua;
            return t;
        }

        private void DokumentuakJarri()
        {
            foreach (NarratibaMisioa.Dokumentua d in _datuak.Dokumentuak)
            {
                DokumentuDatuak dok = Resources.Load<DokumentuDatuak>($"{NarratibaMisioa.Karpeta}/DOK_{d.Id}");
                if (dok == null || d.Aurrefab == null)
                {
                    Debug.LogWarning($"{Marka}_OHARRA dokumentua falta da: {d.Id} (aurrefab {d.Aurrefab != null})");
                    continue;
                }

                GameObject o = Instantiate(d.Aurrefab, d.Lekua, Quaternion.Euler(0f, d.Yaw, 0f), transform);
                o.name = $"Dokumentua_{d.Id}";
                // Oharra: Unity objektuekin ez da ?? erabiltzen (Editorean osagai faltak "null faltsua" itzul dezake).
                DokumentuBilgarria b = o.GetComponent<DokumentuBilgarria>();
                if (b == null)
                {
                    b = o.AddComponent<DokumentuBilgarria>();
                }

                // Adierazlea: terminalaren pantaila (badago), bestela lehen errendatzailea.
                Transform pantaila = o.transform.Find("Pantaila");
                Renderer adierazlea = pantaila != null ? pantaila.GetComponent<Renderer>() : o.GetComponentInChildren<Renderer>();
                b.Konfiguratu(dok, adierazlea, d.Erradioa);
                Sortuak++;
            }
        }

        private void NpcakJarri()
        {
            foreach (NarratibaMisioa.Npc n in _datuak.Npcak)
            {
                ElkarrizketaDatuak elk = Resources.Load<ElkarrizketaDatuak>($"{NarratibaMisioa.Karpeta}/EL_{n.Elkarrizketa}");
                ElkarrizketaDatuak ondorengoa = string.IsNullOrEmpty(n.Ondorengoa) ? null : Resources.Load<ElkarrizketaDatuak>($"{NarratibaMisioa.Karpeta}/EL_{n.Ondorengoa}");
                GameObject npc;
                if (n.Esleitu)
                {
                    npc = FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude).Where(k => k.Rola == n.Rola && k.GetComponent<NpcElkarrizketa>() == null)
                        .Select(k => k.gameObject).OrderBy(o => Vector3.Distance(o.transform.position, n.Lekua))
                        .FirstOrDefault(o => Vector3.Distance(o.transform.position, n.Lekua) <= n.BilaketaErradioa);
                    if (npc == null)
                    {
                        Debug.LogWarning($"{Marka}_OHARRA ez dago {n.Rola} NPC-rik {n.Lekua}-tik {n.BilaketaErradioa} m-ra ({n.Izena})");
                        continue;
                    }
                }
                else
                {
                    if (n.Aurrefab == null)
                    {
                        continue;
                    }

                    npc = Instantiate(n.Aurrefab, n.Lekua, Quaternion.Euler(0f, n.Yaw, 0f), transform);
                    npc.name = n.Izena;
                    Sortuak++;
                }

                // A12.2: pertsonaia izendunaren itxura (Rocketbox), elkarrizketaren burua konfiguratu aurretik.
                NpcItxura.Aplikatu(npc, NpcItxura.IzenarenArabera(n.Izena));
                NpcElkarrizketa e = npc.GetComponent<NpcElkarrizketa>();
                if (elk != null)
                {
                    if (e == null)
                    {
                        e = npc.AddComponent<NpcElkarrizketa>();
                    }

                    Animator an = npc.GetComponentInChildren<Animator>();
                    Transform burua = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : npc.transform;
                    e.Konfiguratu(elk, n.Izena, burua, n.Erradioa, n.EzkutatuBandera, ondorengoa, n.OndorengoBandera);
                    Esleituak++;
                }

                IrakasleEtsaia etsaia = npc.GetComponent<IrakasleEtsaia>();
                if (etsaia != null && !string.IsNullOrEmpty(n.GaraipenHelburua))
                {
                    etsaia.GaraipenHelburua = n.GaraipenHelburua;
                }
            }
        }

        // ---------- Gertaerak ----------

        private void HelburuaBeteta(string id) => Abiarazi("helburua:" + id);

        private void NarratibaGertaera(string izena) => Abiarazi("gertaera:" + izena);

        private void Abiarazi(string abiarazlea)
        {
            foreach (NarratibaMisioa.Gertaera g in _zain)
            {
                if (g.Abiarazlea == abiarazlea && !_eginak.Contains(g) && !_abiarazita.ContainsKey(g))
                {
                    _abiarazita[g] = Time.time;
                }
            }
        }

        private void GertaerakEgiaztatu()
        {
            NarratibaEgoera egoera = NarratibaKudeatzailea.Egoera;
            foreach (NarratibaMisioa.Gertaera g in _zain)
            {
                if (_eginak.Contains(g) || _abiarazita.ContainsKey(g))
                {
                    continue;
                }

                string a = g.Abiarazlea ?? string.Empty;
                bool bai = a == "hasiera"
                           || (a.StartsWith("bandera:", System.StringComparison.Ordinal) && egoera.Bandera(a.Substring(8)))
                           || (a.StartsWith("dokumentua:", System.StringComparison.Ordinal) && egoera.Irakurrita(a.Substring(11)));
                if (bai)
                {
                    _abiarazita[g] = a == "hasiera" ? _hasiera : Time.time;
                }
            }

            LevelManager kudeatzailea = null;
            foreach (KeyValuePair<NarratibaMisioa.Gertaera, float> kv in _abiarazita.ToList())
            {
                // Panel narratiboa irekita dagoen bitartean, itxaron (ahotsa eta mezua ez dira gainjartzen).
                // A11.12: beste ahots bat entzuten ari bada ere itxaron (irratia ez da elkarrizketa edo dokumentu baten gainean hasten).
                if (Time.time - kv.Value < kv.Key.Atzerapena || NarratibaKudeatzailea.Irekita || (!string.IsNullOrEmpty(kv.Key.Ahotsa) && SoinuLaguntzailea.AhotsaEntzuten))
                {
                    continue;
                }

                // Helburua duen gertaera: helburua aktibo egon arte itxaron (beste fase batekoa bada, gerora betetzen da; ez da galtzen).
                if (!string.IsNullOrEmpty(kv.Key.Helburua))
                {
                    if (kudeatzailea == null)
                    {
                        kudeatzailea = FindAnyObjectByType<LevelManager>();
                    }

                    if (kudeatzailea != null && !kudeatzailea.Aktiboa(kv.Key.Helburua))
                    {
                        continue;
                    }
                }

                _abiarazita.Remove(kv.Key);
                _eginak.Add(kv.Key);
                Egin(kv.Key);
            }
        }

        private static void Egin(NarratibaMisioa.Gertaera g)
        {
            if (!string.IsNullOrEmpty(g.Ahotsa))
            {
                SoinuLaguntzailea.Ahotsa(SoinuLaguntzailea.Klipa(g.Ahotsa), 0.95f);
            }

            if (!string.IsNullOrEmpty(g.Mezua))
            {
                Borroka.BorrokaHud.MezuaErakutsi(g.Mezua);
            }

            if (!string.IsNullOrEmpty(g.Bandera))
            {
                NarratibaKudeatzailea.Egoera.BanderaJarri(g.Bandera);
            }

            if (!string.IsNullOrEmpty(g.Helburua))
            {
                LevelManager kudeatzailea = FindAnyObjectByType<LevelManager>();
                if (kudeatzailea != null)
                {
                    kudeatzailea.HelburuaBete(g.Helburua);
                }
            }

            Debug.Log($"{Marka}_GERTAERA {g.Abiarazlea}: {g.Mezua ?? g.Ahotsa}");
        }
    }
}
