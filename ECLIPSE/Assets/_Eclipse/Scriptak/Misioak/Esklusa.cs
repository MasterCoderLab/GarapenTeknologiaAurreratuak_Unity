using System.Collections.Generic;
using Eclipse.Jokoa;
using TMPro;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A13.2: segurtasun-esklusa industriala (PF_Esklusa, EsklusaTresna-k sortua, geometria eta materialak propioak). Bi ate astun ditu
    /// (atzekoa −Z eta aurrekoa +Z, bakoitza bi orri irristakor, blokeo-barra eta mihiak), adierazleak (gorria / berdea / anbarra),
    /// pantailak eta kartelak euskaraz, barneko argiak, faro birakaria, deskontaminazio-lainoa eta soinu hidrauliko eta metalikoak.
    /// - Irteerakoa (M1, M2): helburuak bete arte blokeatuta; E / △ atzeko atea irekitzen da; HypJo barruan dagoela atea ixten da eta
    ///   LevelManager.IrteeraLortu → MisioTrantsizioa: zikloan zehar hurrengo misioa kargatzen da (asinkronoa).
    /// - Sarrerakoa (M2, M3): HypJo barruan agertzen da (pose bera), zikloa amaitzen da eta aurreko atea irekitzen da.
    /// Hormaren kontrako atea ez da inoiz irekitzen (lepoak hormarekin lotzen du).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Esklusa : MonoBehaviour, Narratiba.INarratibaElementua
    {
        public const string Marka = "ECL_ESKLUSA";
        public const string AudioKarpeta = "Audioa/A13/Esklusa/";

        private static readonly Color Gorria = new Color(1f, 0.07f, 0.04f) * 2.6f;
        private static readonly Color Berdea = new Color(0.12f, 1f, 0.38f) * 2.4f;
        private static readonly Color Anbarra = new Color(1f, 0.5f, 0.06f) * 2.6f;
        private static readonly Color BarneNormala = new Color(0.82f, 0.92f, 1f);
        private static readonly Color BarneZikloa = new Color(1f, 0.55f, 0.22f);
        private static readonly int EmisioaId = Shader.PropertyToID("_EmissionColor");
        private static readonly int KoloreaId = Shader.PropertyToID("_BaseColor");

        /// <summary>EsklusaTresna-ren bertsioa (idenpotentzia).</summary>
        [SerializeField] private string _bertsioa = string.Empty;

        private sealed class Ate
        {
            public Transform Erroa;
            public Transform Eskuina;
            public Transform Ezkerra;
            public Transform Barra;
            public Transform MihiaE;
            public Transform MihiaZ;
            public Vector3 Eskuina0;
            public Vector3 Ezkerra0;
            public Vector3 Barra0;
            public Vector3 MihiaE0;
            public Vector3 MihiaZ0;
            public readonly List<Renderer> Adierazleak = new List<Renderer>();
            public Light Argia;
            public TextMeshPro PantailaKanpoa;
            public TextMeshPro PantailaBarrua;
            public TextMeshPro KartelaKanpoa;
            public TextMeshPro KartelaBarrua;
            public AudioSource Soinua;
            public Transform Faroa;
            public Light FaroArgia;
            public GameObject Lepoa;
            public AteEgoera Egoera = AteEgoera.Itxita;
            public float A;
            public bool Hormara;
        }

        private readonly Ate _atzekoa = new Ate();
        private readonly Ate _aurrekoa = new Ate();
        private readonly List<Light> _barneArgiak = new List<Light>();
        private readonly List<Renderer> _barnePanelak = new List<Renderer>();
        private TextMeshPro _kontsola;
        private ParticleSystem _lainoa;
        private AudioSource _barneSoinua;
        private MaterialPropertyBlock _mpb;
        private LevelManager _km;
        private Transform _jokalaria;
        private float _hurrengoEgiaztapena;
        private float _barruanDenbora;
        private bool _desblokeatuta;
        private bool _sekuentzia;
        private bool _zikloa;
        private float _zikloHasiera;
        private bool _iritsieraHasita;
        private Color _barneKolorea = BarneNormala;
        private float _barneIntentsitatea = 1f;
        private float _dirdira;

        public EsklusaKokapena Kokapena { get; private set; }

        public bool Irteera => Kokapena != null && Kokapena.Irteera;

        public bool Desblokeatuta => _desblokeatuta;

        public AteEgoera AtzekoEgoera => _atzekoa.Egoera;

        public AteEgoera AurrekoEgoera => _aurrekoa.Egoera;

        /// <summary>Irteerako sekuentzia martxan (atea ixten edo zikloan): trantsizioa konprometituta.</summary>
        public bool Sekuentzian => _sekuentzia;

        public string Bertsioa => _bertsioa;

        // ---------- Konfigurazioa ----------

        /// <summary>Tresnak: bertsio-marka (prefab-a berriro sortu behar den jakiteko).</summary>
        public void BertsioaEzarri(string bertsioa) => _bertsioa = bertsioa;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            AteaBilatu(_atzekoa, "Atzekoa");
            AteaBilatu(_aurrekoa, "Aurrekoa");
            Transform barrua = transform.Find("Barrua");
            if (barrua != null)
            {
                foreach (Light l in barrua.GetComponentsInChildren<Light>(true))
                {
                    _barneArgiak.Add(l);
                }

                foreach (Renderer r in barrua.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("Panela", System.StringComparison.Ordinal))
                    {
                        _barnePanelak.Add(r);
                    }
                }

                _kontsola = barrua.Find("Kontsola/Pantaila")?.GetComponent<TextMeshPro>();
                _lainoa = barrua.GetComponentInChildren<ParticleSystem>(true);
                _barneSoinua = barrua.GetComponent<AudioSource>();
            }
        }

        private void AteaBilatu(Ate a, string izena)
        {
            a.Erroa = transform.Find(izena);
            if (a.Erroa == null)
            {
                Debug.LogError($"{Marka}_ERROR {name}: ez dago '{izena}' atea.");
                return;
            }

            a.Eskuina = a.Erroa.Find("Orria_Eskuina");
            a.Ezkerra = a.Erroa.Find("Orria_Ezkerra");
            a.Barra = a.Erroa.Find("Barra");
            a.MihiaE = a.Erroa.Find("Mihia_Eskuina");
            a.MihiaZ = a.Erroa.Find("Mihia_Ezkerra");
            a.Eskuina0 = a.Eskuina != null ? a.Eskuina.localPosition : Vector3.zero;
            a.Ezkerra0 = a.Ezkerra != null ? a.Ezkerra.localPosition : Vector3.zero;
            a.Barra0 = a.Barra != null ? a.Barra.localPosition : Vector3.zero;
            a.MihiaE0 = a.MihiaE != null ? a.MihiaE.localPosition : Vector3.zero;
            a.MihiaZ0 = a.MihiaZ != null ? a.MihiaZ.localPosition : Vector3.zero;
            foreach (Renderer r in a.Erroa.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Adierazlea", System.StringComparison.Ordinal))
                {
                    a.Adierazleak.Add(r);
                }
            }

            a.Argia = a.Erroa.Find("Argia")?.GetComponent<Light>();
            a.PantailaKanpoa = a.Erroa.Find("Pantaila_Kanpoa")?.GetComponent<TextMeshPro>();
            a.PantailaBarrua = a.Erroa.Find("Pantaila_Barrua")?.GetComponent<TextMeshPro>();
            a.KartelaKanpoa = a.Erroa.Find("Kartela_Kanpoa")?.GetComponent<TextMeshPro>();
            a.KartelaBarrua = a.Erroa.Find("Kartela_Barrua")?.GetComponent<TextMeshPro>();
            a.Soinua = a.Erroa.GetComponent<AudioSource>();
            a.Faroa = a.Erroa.Find("Faroa");
            a.FaroArgia = a.Faroa != null ? a.Faroa.GetComponentInChildren<Light>(true) : null;
            a.Lepoa = a.Erroa.Find("Lepoa")?.gameObject;
        }

        /// <summary>
        /// Kokapena eta modua ezarri (MisioTrantsizioa-k, instantziatu ondoren). <paramref name="iristen"/>: aurreko misiotik esklusaz
        /// iritsi da (zikloaren amaiera erakutsi); bestela (jarraitu, berrabiarazi) atea berehala irekitzen da.
        /// </summary>
        public void Konfiguratu(EsklusaKokapena k, bool iristen)
        {
            Kokapena = k;
            transform.SetPositionAndRotation(k.Jatorria, Quaternion.Euler(0f, k.Yaw, 0f));
            _atzekoa.Hormara = !k.Irteera;
            _aurrekoa.Hormara = k.Irteera;
            foreach (Ate a in new[] { _atzekoa, _aurrekoa })
            {
                if (a.Lepoa != null)
                {
                    a.Lepoa.SetActive(a.Hormara);
                }

                if (a.Argia != null)
                {
                    a.Argia.enabled = !a.Hormara;
                }

                if (a.Faroa != null)
                {
                    a.Faroa.gameObject.SetActive(!a.Hormara);
                }

                // Hormaren kontrako atearen kanpoko aldea ez da ikusten.
                if (a.PantailaKanpoa != null)
                {
                    a.PantailaKanpoa.gameObject.SetActive(!a.Hormara);
                }

                if (a.KartelaKanpoa != null)
                {
                    a.KartelaKanpoa.gameObject.SetActive(!a.Hormara);
                }
            }

            Testua(_atzekoa.KartelaBarrua, $"← {k.AtzekoSektorea}");
            Testua(_aurrekoa.KartelaBarrua, $"{k.AurrekoSektorea} →");
            Ate kanpokoa = k.Irteera ? _atzekoa : _aurrekoa;
            Testua(kanpokoa.KartelaKanpoa, $"{k.KanpokoKartela}\n<size=55%>ESKLUSA {k.Kodea} · SARBIDE MUGATUA</size>");
            Testua(_kontsola, $"<b>ESKLUSA {k.Kodea}</b>\n{Laburra(k.AtzekoSektorea)} → {Laburra(k.AurrekoSektorea)}\n<size=80%>PRESIOA 101,3 kPa</size>");
            _iritsieraHasita = false;
            if (!k.Irteera)
            {
                _desblokeatuta = true;
                AdierazleakEguneratu();
                StartCoroutine(Iritsiera(iristen));
            }
            else
            {
                _desblokeatuta = false;
                AdierazleakEguneratu();
            }

            JokoAukerak.Aplikatu(false);
            Debug.Log($"{Marka}_OK {(k.Irteera ? "irteera" : "sarrera")} {k.Eszena} {k.Kodea} @ {k.Jatorria} yaw {k.Yaw} iristen={iristen}");
        }

        private void OnEnable()
        {
            Narratiba.NarratibaKudeatzailea.Erregistratu(this);
        }

        private void OnDisable()
        {
            Narratiba.NarratibaKudeatzailea.Kendu(this);
        }

        // ---------- INarratibaElementua (E / △) ----------

        public string Etiketa => _desblokeatuta ? $"Ireki esklusa · {Kokapena?.AurrekoSektorea}" : $"Esklusa blokeatuta · {Kokapena?.AurrekoSektorea}";

        public Vector3 Kokapena3D => transform.TransformPoint(new Vector3(0f, 1.2f, -(EsklusaLogika.BarneLuzera * 0.5f + EsklusaLogika.MarkoSakonera + 0.8f)));

        Vector3 Narratiba.INarratibaElementua.Kokapena => Kokapena3D;

        public float Erradioa => 2.6f;

        public bool Erabilgarria => Irteera && _atzekoa.Egoera == AteEgoera.Itxita && !_sekuentzia;

        public void Erabili(Narratiba.NarratibaKudeatzailea kudeatzailea) => AteaEskatu();

        /// <summary>E / △ atzeko atean (irteerako esklusa): blokeatuta badago, ukatu; bestela ireki.</summary>
        public bool AteaEskatu()
        {
            if (!Irteera || _atzekoa.Egoera != AteEgoera.Itxita || _sekuentzia)
            {
                return false;
            }

            if (!_desblokeatuta)
            {
                Jo(_atzekoa.Soinua, "Esklusa_Ukatua", 0.9f);
                string helburua = _km != null && _km.Logika != null && !_km.Logika.Amaituta ? _km.Logika.UnekoDeskribapena : "osatu misioaren helburuak";
                Borroka.BorrokaHud.MezuaErakutsi($"SARBIDEA BLOKEATUTA  ·  {helburua}", new Color(1f, 0.35f, 0.25f));
                Debug.Log($"{Marka}_UKATUA {Kokapena?.Kodea}");
                return false;
            }

            AteaMugitu(_atzekoa, true);
            Debug.Log($"{Marka}_IREKITZEN atzekoa {Kokapena?.Kodea}");
            return true;
        }

        // ---------- Eguneratzea ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            AteaEguneratu(_atzekoa, dt);
            AteaEguneratu(_aurrekoa, dt);
            FaroaEguneratu(_atzekoa, dt);
            FaroaEguneratu(_aurrekoa, dt);
            BarneArgiakEguneratu(dt);
            if (Kokapena == null)
            {
                return;
            }

            if (_jokalaria == null)
            {
                var j = FindAnyObjectByType<Proba.EsploratzaileKontrola>();
                _jokalaria = j != null ? j.transform : null;
            }

            if (Irteera)
            {
                IrteeraEguneratu(dt);
            }
        }

        private void IrteeraEguneratu(float dt)
        {
            if (Time.time >= _hurrengoEgiaztapena)
            {
                _hurrengoEgiaztapena = Time.time + 0.3f;
                _km ??= FindAnyObjectByType<LevelManager>();
                // Misio-logikarik gabe (proba-eszenak) egoera ez da aldatzen.
                bool desblokeatuta = _km != null ? _km.HelburuakBeteta : _desblokeatuta;
                if (desblokeatuta != _desblokeatuta)
                {
                    _desblokeatuta = desblokeatuta;
                    AdierazleakEguneratu();
                    if (desblokeatuta)
                    {
                        Jo(_atzekoa.Soinua, "Esklusa_Baimena", 0.9f);
                        Debug.Log($"{Marka}_DESBLOKEATUTA {Kokapena.Kodea}");
                    }
                }
            }

            if (_jokalaria == null || _zikloa)
            {
                return;
            }

            Vector3 lokala = transform.InverseTransformPoint(_jokalaria.position);
            bool barruan = EsklusaLogika.Barruan(lokala);
            if (_atzekoa.Egoera == AteEgoera.Irekita && !_sekuentzia)
            {
                _barruanDenbora = barruan ? _barruanDenbora + dt : 0f;
                if (_barruanDenbora > 0.6f)
                {
                    // Atea atzean ixten da: puntu honetatik aurrera trantsizioa konprometituta.
                    _sekuentzia = true;
                    AteaMugitu(_atzekoa, false);
                    Jo(_barneSoinua, "Esklusa_Alarma", 0.45f);
                    Debug.Log($"{Marka}_IXTEN atzekoa {Kokapena.Kodea}");
                }
            }
            else if (_atzekoa.Egoera == AteEgoera.Ixten && _sekuentzia && EsklusaLogika.AtzekoAtetikKanpo(lokala))
            {
                // Jokalaria atzera irten da itxi aurretik: atea berriro ireki eta sekuentzia bertan behera.
                _sekuentzia = false;
                _barruanDenbora = 0f;
                AteaMugitu(_atzekoa, true);
                Debug.Log($"{Marka}_BERTAN_BEHERA {Kokapena.Kodea}");
            }
            else if (_atzekoa.Egoera == AteEgoera.Itxita && _sekuentzia && !_zikloa)
            {
                if (barruan && _km != null)
                {
                    _zikloa = true;
                    // LevelManager-ek misioa amaitzen du (gordeketa eta gertaerak) eta MisioTrantsizioa-k karga asinkronoa hasten du.
                    _km.IrteeraLortu();
                    if (!_km.MisioaAmaituta)
                    {
                        _zikloa = false;
                        _sekuentzia = false;
                        AteaMugitu(_atzekoa, true);
                    }
                }
                else
                {
                    _sekuentzia = false;
                    AteaMugitu(_atzekoa, true);
                }
            }
        }

        private void AteaMugitu(Ate a, bool ireki)
        {
            if (a.Hormara)
            {
                return;
            }

            a.Egoera = ireki ? AteEgoera.Irekitzen : AteEgoera.Ixten;
            Jo(a.Soinua, ireki ? "Esklusa_Krisketak" : "Esklusa_Hidraulika", 0.95f);
            if (!ireki)
            {
                Jo(a.Soinua, "Esklusa_Alarma", 0.35f);
            }

            AdierazleakEguneratu();
            Sarrera.Kontrolak.Bibratu(0.25f, 0.1f, 0.25f);
        }

        private void AteaEguneratu(Ate a, float dt)
        {
            if (a.Erroa == null)
            {
                return;
            }

            float aurrekoA = a.A;
            if (a.Egoera == AteEgoera.Irekitzen)
            {
                a.A = Mathf.Min(1f, a.A + dt / EsklusaLogika.IrekitzeDenbora);
                // Hidraulika barra igotzen hastean (irekitzean); kolpea orriak gelditzean.
                if (aurrekoA < 0.14f && a.A >= 0.14f)
                {
                    Jo(a.Soinua, "Esklusa_Hidraulika", 0.95f);
                }

                if (a.A >= 1f)
                {
                    a.Egoera = AteEgoera.Irekita;
                    Jo(a.Soinua, "Esklusa_Kolpea", 0.9f);
                    AdierazleakEguneratu();
                    Debug.Log($"{Marka}_IREKITA {a.Erroa.name} {Kokapena?.Kodea}");
                }
            }
            else if (a.Egoera == AteEgoera.Ixten)
            {
                a.A = Mathf.Max(0f, a.A - dt / EsklusaLogika.IxteDenbora);
                if (aurrekoA > 0.3f && a.A <= 0.3f)
                {
                    Jo(a.Soinua, "Esklusa_Kolpea", 1f);
                    KameraDardara(0.035f, 0.3f);
                }

                if (a.A <= 0f)
                {
                    a.Egoera = AteEgoera.Itxita;
                    Jo(a.Soinua, "Esklusa_Krisketak", 0.85f);
                    AdierazleakEguneratu();
                    Debug.Log($"{Marka}_ITXITA {a.Erroa.name} {Kokapena?.Kodea}");
                }
            }

            (float mihiak, float barra, float orriak) = EsklusaLogika.Faseak(a.A);
            if (a.Eskuina != null)
            {
                a.Eskuina.localPosition = a.Eskuina0 + Vector3.right * (orriak * EsklusaLogika.OrriIbilbidea);
            }

            if (a.Ezkerra != null)
            {
                a.Ezkerra.localPosition = a.Ezkerra0 + Vector3.left * (orriak * EsklusaLogika.OrriIbilbidea);
            }

            if (a.Barra != null)
            {
                a.Barra.localPosition = a.Barra0 + Vector3.up * (barra * EsklusaLogika.BarraIgoera);
            }

            if (a.MihiaE != null)
            {
                a.MihiaE.localPosition = a.MihiaE0 + Vector3.up * (mihiak * EsklusaLogika.MihiIgoera);
            }

            if (a.MihiaZ != null)
            {
                a.MihiaZ.localPosition = a.MihiaZ0 + Vector3.up * (mihiak * EsklusaLogika.MihiIgoera);
            }
        }

        private void FaroaEguneratu(Ate a, float dt)
        {
            if (a.Faroa == null || a.FaroArgia == null)
            {
                return;
            }

            bool martxan = a.Egoera == AteEgoera.Irekitzen || a.Egoera == AteEgoera.Ixten;
            a.FaroArgia.enabled = martxan && !a.Hormara;
            if (martxan)
            {
                a.Faroa.Rotate(0f, 300f * dt, 0f, Space.Self);
            }
        }

        // ---------- Argiak eta pantailak ----------

        private void AdierazleakEguneratu()
        {
            foreach (Ate a in new[] { _atzekoa, _aurrekoa })
            {
                bool martxan = a.Egoera == AteEgoera.Irekitzen || a.Egoera == AteEgoera.Ixten;
                Color k = a.Hormara ? Gorria * 0.5f
                    : _zikloa ? Anbarra
                    : martxan ? Anbarra
                    : a == _atzekoa && Irteera && !_desblokeatuta ? Gorria
                    : Berdea;
                foreach (Renderer r in a.Adierazleak)
                {
                    Kolorea(r, k);
                }

                if (a.Argia != null)
                {
                    a.Argia.color = new Color(Mathf.Clamp01(k.r), Mathf.Clamp01(k.g), Mathf.Clamp01(k.b));
                }

                string egoera = a.Hormara ? "ITXITA"
                    : _zikloa ? "ZIKLOA MARTXAN"
                    : a.Egoera == AteEgoera.Irekitzen ? "IREKITZEN"
                    : a.Egoera == AteEgoera.Ixten ? "IXTEN"
                    : a.Egoera == AteEgoera.Irekita ? "IREKITA"
                    : a == _atzekoa && Irteera && !_desblokeatuta ? "SARBIDEA BLOKEATUTA"
                    : "SARBIDEA BAIMENDUTA";
                string kolorea = ColorUtility.ToHtmlStringRGB(new Color(Mathf.Clamp01(k.r / 2.6f + 0.1f), Mathf.Clamp01(k.g / 2.6f + 0.1f), Mathf.Clamp01(k.b / 2.6f + 0.1f)));
                Testua(a.PantailaKanpoa, $"<color=#{kolorea}>{egoera}</color>");
                Testua(a.PantailaBarrua, $"<color=#{kolorea}>{egoera}</color>");
            }
        }

        private void BarneArgiakEguneratu(float dt)
        {
            Color helburua = _zikloa ? BarneZikloa : BarneNormala;
            _barneKolorea = Color.Lerp(_barneKolorea, helburua, 1f - Mathf.Exp(-dt * 3f));
            float dirdira = _dirdira > 0f ? (Mathf.PerlinNoise(Time.time * 23f, 0.4f) > 0.45f ? 0.08f : 1f) : 1f;
            _dirdira = Mathf.Max(0f, _dirdira - dt);
            float intentsitatea = _barneIntentsitatea * dirdira;
            foreach (Light l in _barneArgiak)
            {
                l.color = _barneKolorea;
                l.intensity = (l.name.EndsWith("_1", System.StringComparison.Ordinal) ? 1.8f : 1.4f) * intentsitatea;
            }

            Color e = new Color(_barneKolorea.r * 2.4f, _barneKolorea.g * 2.4f, _barneKolorea.b * 2.4f) * intentsitatea;
            foreach (Renderer r in _barnePanelak)
            {
                Kolorea(r, e);
            }
        }

        private void Kolorea(Renderer r, Color emisioa)
        {
            if (r == null)
            {
                return;
            }

            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmisioaId, emisioa);
            _mpb.SetColor(KoloreaId, new Color(Mathf.Clamp01(emisioa.r * 0.3f + 0.05f), Mathf.Clamp01(emisioa.g * 0.3f + 0.05f), Mathf.Clamp01(emisioa.b * 0.3f + 0.05f)));
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>"2. SEKTOREA · ENERGIA" → "ENERGIA" (kontsolako lerro laburretarako).</summary>
        public static string Laburra(string sektorea)
        {
            if (string.IsNullOrEmpty(sektorea))
            {
                return string.Empty;
            }

            int i = sektorea.LastIndexOf("· ", System.StringComparison.Ordinal);
            return i >= 0 ? sektorea.Substring(i + 2) : sektorea;
        }

        private static void Testua(TextMeshPro t, string testua)
        {
            if (t != null && t.text != testua)
            {
                t.text = testua;
            }
        }

        // ---------- Zikloa (MisioTrantsizioa-k gidatua) ----------

        /// <summary>Presio-zikloa hasi: barneko argiak anbarrez, lainoa eta pantailak. MisioTrantsizioa-k soinuak jotzen ditu (eszenen artean iraunkorrak).</summary>
        public void ZikloaHasi()
        {
            _zikloa = true;
            _zikloHasiera = Time.time;
            if (_lainoa != null)
            {
                _lainoa.Play();
            }

            AdierazleakEguneratu();
            Testua(_kontsola, $"<b>ESKLUSA {Kokapena?.Kodea}</b>\n<color=#FFB040>PRESIOA BERDINTZEN</color>\n<size=80%>DESKONTAMINAZIOA</size>");
        }

        /// <summary>Zikloaren aurrerapena pantailan (0–1).</summary>
        public void ZikloAurrerapena(float p)
        {
            int ehunekoa = Mathf.RoundToInt(Mathf.Clamp01(p) * 100f);
            Testua(_kontsola, $"<b>ESKLUSA {Kokapena?.Kodea}</b>\n<color=#FFB040>PRESIOA · {ehunekoa} %</color>\n<size=80%>→ {Laburra(Kokapena?.AurrekoSektorea)}</size>");
        }

        /// <summary>Argien dirdira laburra (eszena aktibatu aurretik eta iristean): energia-gorabehera bat bezala.</summary>
        public void Dirdira(float segundoak) => _dirdira = Mathf.Max(_dirdira, segundoak);

        /// <summary>Iritsiera: zikloaren amaiera (anbarra → berdea), txirrina eta aurreko atea irekitzea.</summary>
        private System.Collections.IEnumerator Iritsiera(bool iristen)
        {
            _iritsieraHasita = true;
            if (iristen)
            {
                _zikloa = true;
                if (_lainoa != null)
                {
                    _lainoa.Play();
                }

                AdierazleakEguneratu();
                ZikloAurrerapena(0.96f);
                Dirdira(0.35f);
                yield return new WaitForSeconds(1.1f);
                if (_lainoa != null)
                {
                    _lainoa.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                _zikloa = false;
                Jo(_barneSoinua, "Esklusa_Ondo", 0.8f);
                Testua(_kontsola, $"<b>ESKLUSA {Kokapena?.Kodea}</b>\n<color=#40FF80>ZIKLOA OSATUTA</color>\n<size=80%>ONGI ETORRI · {Laburra(Kokapena?.AurrekoSektorea)}</size>");
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                yield return new WaitForSeconds(0.9f);
            }

            AdierazleakEguneratu();
            AteaMugitu(_aurrekoa, true);
            Debug.Log($"{Marka}_IRITSIERA {Kokapena?.Kodea} iristen={iristen}");
        }

        public bool IritsieraHasita => _iritsieraHasita;

        // ---------- Soinua ----------

        private static readonly Dictionary<string, AudioClip> Klipak = new Dictionary<string, AudioClip>();

        public static AudioClip Klipa(string izena)
        {
            if (!Klipak.TryGetValue(izena, out AudioClip k) || k == null)
            {
                k = Resources.Load<AudioClip>(AudioKarpeta + izena);
                Klipak[izena] = k;
            }

            return k;
        }

        private static void Jo(AudioSource s, string izena, float bolumena)
        {
            AudioClip k = Klipa(izena);
            if (s != null && k != null && s.isActiveAndEnabled)
            {
                s.PlayOneShot(k, bolumena);
            }
        }

        private void KameraDardara(float indarra, float iraupena)
        {
            if (_jokalaria != null && Vector3.Distance(_jokalaria.position, transform.position) < 7f
                && _jokalaria.TryGetComponent(out Proba.EsploratzaileKontrola k))
            {
                k.Dardara(indarra, iraupena);
            }
        }

        /// <summary>Jokalariaren pose lokala (moduluaren sisteman): posizioa eta yaw-a.</summary>
        public (Vector3 posizioa, float yaw) PoseLokala(Transform jokalaria)
        {
            Vector3 p = transform.InverseTransformPoint(jokalaria.position);
            float yaw = Mathf.DeltaAngle(transform.eulerAngles.y, jokalaria.eulerAngles.y);
            return (p, yaw);
        }
    }
}
