using System.Collections;
using Eclipse.Hud;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.Zinematika
{
    /// <summary>
    /// A11: sarrerako zinematika (≈40 s, salta daiteke): instalazioak ez du erantzuten → Agintaritzaren irratia → ontzia basamortuan
    /// zehar → larrialdi-seinalea → lurreratzea → HypJo arrapalatik jaitsi eta atearantz → izenburua → 1. misioa. Amaierako zinematikaren
    /// ingurune bera (07_AmaieraZinematika-ren kopia, SarreraTresna). Kodez gidatua (planoak eta bideak), azpitituluak euskaraz eta
    /// irratiaren ahotsak (A11 audioa). Ez du ezer gordetzen. Esc / Zuriunea / E / mandoko B: saltatu.
    /// </summary>
    public sealed class SarreraZinematika : MonoBehaviour
    {
        private const string Marka = "ECL_SARRERA";
        private const string AhotsKarpeta = "Audioa/A11/Ahotsak/";
        private static readonly int AbiaduraId = Animator.StringToHash("Abiadura");

        [SerializeField] private Camera _kamera;
        [SerializeField] private Transform _ontzia;
        [SerializeField] private Transform _hypjo;
        [SerializeField] private Transform _ateEzkerra;
        [SerializeField] private Transform _ateEskuina;
        [SerializeField] private Light _barnekoArgia;
        [SerializeField] private ParticleSystem _hautsa;
        [SerializeField] private AudioSource _motorra;
        [SerializeField] private string _hurrengoEszena = "Mision01_Laborategia";
        [SerializeField] private Vector3 _lurreratzea = new Vector3(2f, 0f, 20f);

        private HudFabrika _f;
        private Image _beltza;
        private Image _goikoBarra;
        private Image _behekoBarra;
        private Text _azpititulua;
        private Text _izenburua;
        private Text _alerta;
        private Text _saltatu;
        private Sarrera.KontrolLaguntza _saltatuIkonoak;
        private Text _fitxa;
        private Animator _hypjoAn;
        private bool _saltatuta;
        private float _hasiera;

        /// <summary>Uneko planoa (probetarako).</summary>
        public int Planoa { get; private set; } = -1;

        public bool Amaituta { get; private set; }

        public bool Saltatuta => _saltatuta;

        public float Iraupena => Time.time - _hasiera;

        public string Azpititulua => _azpititulua != null ? _azpititulua.text : string.Empty;

        public void Konfiguratu(Camera kamera, Transform ontzia, Transform hypjo, Transform ateEzkerra, Transform ateEskuina, Light barnekoArgia,
            ParticleSystem hautsa, AudioSource motorra, string hurrengoEszena, Vector3 lurreratzea)
        {
            _kamera = kamera;
            _ontzia = ontzia;
            _hypjo = hypjo;
            _ateEzkerra = ateEzkerra;
            _ateEskuina = ateEskuina;
            _barnekoArgia = barnekoArgia;
            _hautsa = hautsa;
            _motorra = motorra;
            _hurrengoEszena = hurrengoEszena;
            _lurreratzea = lurreratzea;
        }

        private void Start()
        {
            _hasiera = Time.time;
            _hypjoAn = _hypjo != null ? _hypjo.GetComponentInChildren<Animator>() : null;
            if (_hypjo != null)
            {
                _hypjo.gameObject.SetActive(false);
            }

            InterfazeaSortu();
            // A11.10: menutik saguaz iristean kurtsorea askatuta zegoen zinematikaren gainean; ezkutatu (M1-ek bere modua jartzen du).
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            StartCoroutine(Sekuentzia());
            Debug.Log($"{Marka}_HASITA hurrengoa {_hurrengoEszena}");
        }

        private void OnDestroy() => _f?.Dispose();

        private void Update()
        {
            // A13.1: Esc / Zuriunea / E edo ○ / Options (Sarrera.Kontrolak).
            if (!_saltatuta && !Amaituta && Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.Saltatu))
            {
                Saltatu();
            }
        }

        /// <summary>Zinematika saltatu: iluntzea eta hurrengo eszena (ahotsak gelditzen dira).</summary>
        public void Saltatu()
        {
            if (_saltatuta || Amaituta)
            {
                return;
            }

            _saltatuta = true;
            StopAllCoroutines();
            SoinuLaguntzailea.AhotsaGelditu();
            Debug.Log($"{Marka}_SALTATUTA {Iraupena:0.0} s-tan");
            StartCoroutine(Amaiera(0.6f));
        }

        // ---------- Sekuentzia ----------

        private IEnumerator Sekuentzia()
        {
            Vector3 L(float x, float y, float z) => _lurreratzea + new Vector3(x, y, z);
            Vector3 urrun = new Vector3(-120f, 70f, 140f);
            Vector3 erdibidea = new Vector3(-20f, 14f, 26f);

            // 1) Ezarpen-planoa: instalazioa gauez, eklipsea. Izenburu-txartela.
            Planoa = 1;
            OntziaKokatu(urrun, new Vector3(5f, 90f, -10f));
            StartCoroutine(Iluntzea(1f, 0f, 2.5f));
            // Oharra: testu iraungikorretan <color> etiketarik ez (etiketaren alfak testuaren alfa gainidazten du eta ez litzateke desagertuko).
            StartCoroutine(TestuaErakutsi(_izenburua, "03:05  ·  ECLIPSE IKERKETA-ZENTROA\n<size=28>Energia esperimentala  ·  2AG3 garapen-programa</size>", 0.8f, 3.6f));
            yield return Plano(6f, new Vector3(-38f, 22f, 58f), new Vector3(-30f, 16f, 46f), new Vector3(0f, 5f, 0f), new Vector3(0f, 3f, 0f), 50f,
                "Larrialdi-seinale automatiko bat. Ordutik, isiltasuna.", null, 0.5f);

            // 2) Ontzia basamortuaren gainean (atzetik): Agintaritzaren lehen mezua.
            Planoa = 2;
            Motorra(true);
            StartCoroutine(OntziBidea(urrun, erdibidea, new Vector3(5f, 90f, -10f), new Vector3(-5f, 90f, 5f), 11f));
            StartCoroutine(TestuaErakutsi(_fitxa, "AGENTEA    HYPJO\nUNITATEA   H-7 ziborga  ·  Agintaritza\nZEREGINA   ikertu  ·  berreskuratu  ·  egonkortu\n"
                + "HELMUGA    ECLIPSE  ·  1. sektorea", 0.6f, 8.5f));
            yield return JarraipenPlanoa(11f, new Vector3(-6f, 4.5f, 14f),
                "HypJo, hemen Agintaritza. ECLIPSE zentroak 004 esperimentua abiarazi zuen gauerdian. Hiru ordu geroago, isiltasuna.",
                "Ahotsa_Sarrera_1", 52f);

            // 3) Larrialdi-seinalea (alerta gorria) ontziaren alboko planoan.
            Planoa = 3;
            StartCoroutine(TestuaErakutsi(_alerta, "PROTOCOL ZERO  ·  INSTALAZIOA ZIGILATUTA", 0.3f, 6f));
            StartCoroutine(OntziBidea(erdibidea, L(0f, 3f, 0f), new Vector3(-5f, 90f, 5f), new Vector3(-8f, 90f, 0f), 9.5f));
            yield return JarraipenPlanoa(9.5f, new Vector3(13f, 3.5f, -11f), "Azken transmisioa: Protocol Zero. Instalazioa zigilatuta dago, eta erreaktorea kontroletik kanpo.",
                "Ahotsa_Sarrera_2", 46f);

            // 4) Lurreratzea (lurretik, k2): hautsa.
            Planoa = 4;
            if (_hautsa != null)
            {
                _hautsa.Play(true);
            }

            StartCoroutine(OntziBidea(L(0f, 3f, 0f), _lurreratzea, new Vector3(-8f, 90f, 0f), new Vector3(0f, 90f, 0f), 3.5f));
            yield return Plano(8f, new Vector3(6f, 1.3f, 7f), new Vector3(5.2f, 1.4f, 8.5f), L(0f, 2.5f, 0f), L(0f, 1.5f, 0f), 45f,
                "Aurkitu bizirik daudenak, berreskuratu esperimentuaren datuak eta egonkortu erreaktorea.", "Ahotsa_Sarrera_3", 0.2f);
            Motorra(false);

            // 5) HypJo arrapalatik jaitsi eta atearantz (sorbaldaren atzetik): atea irekitzen da.
            Planoa = 5;
            _azpititulua.text = "Biosentsoreek mugimendu ezezagunak detektatzen dituzte. Ez fidatu inorez, HypJo.";
            SoinuLaguntzailea.Ahotsa(SoinuLaguntzailea.Klipa(AhotsKarpeta + "Ahotsa_Sarrera_4"), 0.95f);
            float t5 = Time.time;
            StartCoroutine(Erantzuna(7.8f, "<color=#40D9FF>HypJo:</color>  Ulertuta. Sartzen naiz."));
            yield return HypJoIbilbidea(new[] { L(-0.5f, 0.75f, -2.1f), L(-0.5f, 0f, -2.9f), new Vector3(0.3f, 0f, 6f), new Vector3(0f, 0f, 1.6f) }, 2.2f);
            // HypJo atean: irratia eta haren erantzuna amaitu arte (≈ 9,8 s planoan).
            while (Time.time - t5 < 9.8f)
            {
                yield return null;
            }


            // 6) Izenburua eta amaiera.
            Planoa = 6;
            yield return Amaiera(1.2f);
        }

        private IEnumerator Plano(float iraupena, Vector3 k0, Vector3 k1, Vector3 h0, Vector3 h1, float fov, string azpititulua, string ahotsa, float ahotsAtzerapena)
        {
            _kamera.fieldOfView = fov;
            _azpititulua.text = string.Empty;
            float t0 = Time.time;
            bool hasita = false;
            while (Time.time - t0 < iraupena)
            {
                float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / iraupena);
                _kamera.transform.position = Vector3.Lerp(k0, k1, u);
                _kamera.transform.LookAt(Vector3.Lerp(h0, h1, u));
                if (!hasita && Time.time - t0 >= ahotsAtzerapena)
                {
                    hasita = true;
                    _azpititulua.text = azpititulua ?? string.Empty;
                    SoinuLaguntzailea.Ahotsa(SoinuLaguntzailea.Klipa(string.IsNullOrEmpty(ahotsa) ? null : AhotsKarpeta + ahotsa), 0.95f);
                }

                yield return null;
            }
        }

        /// <summary>Kamera ontziari jarraitzen (desplazamendua ontziaren ardatzetan) eta begira.</summary>
        private IEnumerator JarraipenPlanoa(float iraupena, Vector3 desplazamendua, string azpititulua, string ahotsa, float fov)
        {
            _kamera.fieldOfView = fov;
            _azpititulua.text = azpititulua;
            SoinuLaguntzailea.Ahotsa(SoinuLaguntzailea.Klipa(AhotsKarpeta + ahotsa), 0.95f);
            float t0 = Time.time;
            while (Time.time - t0 < iraupena)
            {
                Vector3 nahi = _ontzia.TransformPoint(desplazamendua);
                _kamera.transform.position = Vector3.Lerp(_kamera.transform.position, nahi, Time.time - t0 < 0.05f ? 1f : 1f - Mathf.Exp(-4f * Time.deltaTime));
                _kamera.transform.LookAt(_ontzia.position + Vector3.up * 1.5f);
                yield return null;
            }
        }

        private void OntziaKokatu(Vector3 p, Vector3 e)
        {
            if (_ontzia != null)
            {
                _ontzia.SetPositionAndRotation(p, Quaternion.Euler(e));
            }
        }

        private IEnumerator OntziBidea(Vector3 p0, Vector3 p1, Vector3 e0, Vector3 e1, float iraupena)
        {
            float t0 = Time.time;
            while (Time.time - t0 < iraupena)
            {
                float u = (Time.time - t0) / iraupena;
                float leuna = u * u * (3f - 2f * u);
                OntziaKokatu(Vector3.Lerp(p0, p1, leuna), Quaternion.Slerp(Quaternion.Euler(e0), Quaternion.Euler(e1), leuna).eulerAngles);
                yield return null;
            }

            OntziaKokatu(p1, e1);
        }

        /// <summary>HypJo bidean zehar (abiadura konstantea, Animator-aren "Abiadura"), kamera sorbaldaren atzetik; atea hurbiltzean irekitzen da.</summary>
        private IEnumerator HypJoIbilbidea(Vector3[] puntuak, float abiadura)
        {
            if (_hypjo == null)
            {
                yield break;
            }

            _hypjo.gameObject.SetActive(true);
            _hypjo.position = puntuak[0];
            _kamera.fieldOfView = 55f;
            bool ateaIrekita = false;
            for (int i = 1; i < puntuak.Length; i++)
            {
                Vector3 a = _hypjo.position;
                Vector3 b = puntuak[i];
                float luzera = Vector3.Distance(a, b);
                float t0 = Time.time;
                Vector3 norabidea = b - a;
                norabidea.y = 0f;
                if (norabidea.sqrMagnitude > 0.001f)
                {
                    _hypjo.rotation = Quaternion.LookRotation(norabidea.normalized);
                }

                while (Time.time - t0 < luzera / abiadura)
                {
                    float u = (Time.time - t0) * abiadura / luzera;
                    _hypjo.position = Vector3.Lerp(a, b, u);
                    if (_hypjoAn != null)
                    {
                        _hypjoAn.SetFloat(AbiaduraId, abiadura);
                    }

                    if (i == 1)
                    {
                        // Arrapala: kamera finkoa alboan (atzetik jarraitzean, kamera ontziaren barruan geratzen zen: A11 kapturak).
                        _kamera.transform.position = _lurreratzea + new Vector3(-6.5f, 1.7f, -7.5f);
                        _kamera.transform.LookAt(_hypjo.position + Vector3.up * 1.2f);
                    }
                    else
                    {
                        Vector3 kamera = _hypjo.position - _hypjo.forward * 3.0f + _hypjo.right * 0.7f + Vector3.up * 1.75f;
                        _kamera.transform.position = Vector3.Lerp(_kamera.transform.position, kamera, 1f - Mathf.Exp(-5f * Time.deltaTime));
                        _kamera.transform.LookAt(_hypjo.position + Vector3.up * 1.4f + _hypjo.forward * 2f);
                    }
                    if (!ateaIrekita && _hypjo.position.z < 9f)
                    {
                        ateaIrekita = true;
                        StartCoroutine(AteaIreki());
                    }

                    yield return null;
                }

                _hypjo.position = b;
            }

            if (_hypjoAn != null)
            {
                _hypjoAn.SetFloat(AbiaduraId, 0f);
            }
        }

        private IEnumerator AteaIreki()
        {
            float t0 = Time.time;
            Vector3 ez0 = _ateEzkerra != null ? _ateEzkerra.localPosition : Vector3.zero;
            Vector3 es0 = _ateEskuina != null ? _ateEskuina.localPosition : Vector3.zero;
            while (Time.time - t0 < 1.6f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / 1.6f);
                if (_ateEzkerra != null)
                {
                    _ateEzkerra.localPosition = ez0 + Vector3.left * (1.5f * u);
                }

                if (_ateEskuina != null)
                {
                    _ateEskuina.localPosition = es0 + Vector3.right * (1.5f * u);
                }

                if (_barnekoArgia != null)
                {
                    _barnekoArgia.intensity = 5f * u;
                }

                yield return null;
            }
        }

        private void Motorra(bool piztuta)
        {
            if (_motorra == null)
            {
                return;
            }

            _motorra.volume = 0.6f * JokoAukerak.Efektuak;
            if (piztuta && !_motorra.isPlaying)
            {
                _motorra.loop = true;
                _motorra.Play();
            }
            else if (!piztuta)
            {
                _motorra.Stop();
            }
        }

        private IEnumerator Amaiera(float iluntzea)
        {
            _azpititulua.text = string.Empty;
            _saltatu.enabled = false;
            if (_saltatuIkonoak != null)
            {
                _saltatuIkonoak.gameObject.SetActive(false);
            }
            yield return Iluntzea(_beltza.color.a, 1f, iluntzea);
            _izenburua.text = "E C L I P S E\n<size=34>P R O T O C O L   Z E R O</size>\n\n<size=26><color=#40D9FF>1. MISIOA  ·  LABORATEGIA</color></size>";
            _izenburua.color = new Color(1f, 1f, 1f, 0f);
            yield return TestuAlfa(_izenburua, 0f, 1f, 0.8f);
            float itxaron = _saltatuta ? 0.8f : 2.2f;
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < itxaron)
            {
                yield return null;
            }

            Amaituta = true;
            Motorra(false);
            Debug.Log($"{Marka}_AMAITUTA {Iraupena:0.0} s (saltatuta {_saltatuta}) → {_hurrengoEszena}");
            HurrengoaKargatu();
        }

        private void HurrengoaKargatu()
        {
            if (string.IsNullOrEmpty(_hurrengoEszena))
            {
                return;
            }

            if (Application.CanStreamedLevelBeLoaded(_hurrengoEszena))
            {
                SceneManager.LoadScene(_hurrengoEszena);
                return;
            }
#if UNITY_EDITOR
            // Editorean, build-eko zerrendan ez badago (proba-bankua): eszena bidez kargatu (Play moduan).
            string[] aurkituak = UnityEditor.AssetDatabase.FindAssets($"{_hurrengoEszena} t:Scene");
            foreach (string guid in aurkituak)
            {
                string bidea = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(bidea) == _hurrengoEszena && !bidea.Contains("/Proba/"))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(bidea, new LoadSceneParameters(LoadSceneMode.Single));
                    return;
                }
            }
#endif
            Debug.LogWarning($"{Marka}_OHARRA {_hurrengoEszena} ezin da kargatu (ez dago build-eko zerrendan).");
        }

        // ---------- Interfazea ----------

        private void InterfazeaSortu()
        {
            _f = new HudFabrika();
            var o = new GameObject("Sarrera_Interfazea");
            o.transform.SetParent(transform, false);
            var oihala = o.AddComponent<Canvas>();
            oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            oihala.sortingOrder = 80;
            var es = o.AddComponent<CanvasScaler>();
            es.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            es.referenceResolution = new Vector2(1920f, 1080f);
            es.matchWidthOrHeight = 0.5f;
            // Zinema-barrak (2.39:1 inguru) eta iluntzea.
            _goikoBarra = HudFabrika.Kokatu(_f.Irudia("GoikoBarra", o.transform, _f.Karratua, Color.black).rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(3000f, 130f)).GetComponent<Image>();
            _behekoBarra = HudFabrika.Kokatu(_f.Irudia("BehekoBarra", o.transform, _f.Karratua, Color.black).rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(3000f, 130f)).GetComponent<Image>();
            _azpititulua = _f.Testua("Azpititulua", o.transform, 30, HudKoloreak.Zuria, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            HudFabrika.Kokatu(_azpititulua.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 90f));
            _alerta = _f.Testua("Alerta", o.transform, 34, HudKoloreak.Gorria, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            HudFabrika.Kokatu(_alerta.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1500f, 60f));
            _alerta.color = new Color(1f, 0.28f, 0.22f, 0f);
            _beltza = _f.Irudia("Beltza", o.transform, _f.Karratua, Color.black);
            HudFabrika.Bete(_beltza.rectTransform);
            _izenburua = _f.Testua("Izenburua", o.transform, 64, HudKoloreak.Zuria, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            _izenburua.supportRichText = true;
            HudFabrika.Bete(_izenburua.rectTransform);
            _izenburua.color = new Color(1f, 1f, 1f, 0f);
            _fitxa = _f.Testua("Fitxa", o.transform, 24, HudKoloreak.Ziana, TextAnchor.UpperLeft, FontStyle.Bold, true);
            _fitxa.supportRichText = true;
            HudFabrika.Kokatu(_fitxa.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(380f, -230f), new Vector2(680f, 170f));
            _fitxa.color = new Color(0.25f, 0.85f, 1f, 0f);
            _saltatu = _f.Testua("Saltatu", o.transform, 20, HudKoloreak.Grisa, TextAnchor.LowerRight);
            _saltatu.text = "[Esc]  Saltatu";
            HudFabrika.Kokatu(_saltatu.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(400f, 40f));
            // A13.1: laguntza ikonoekin (Esc edo ○); testu zaharra ezkutuan (_saltatu-ren egoera bera jarraitzen du).
            _saltatu.color = new Color(0f, 0f, 0f, 0f);
            _saltatuIkonoak = Sarrera.KontrolLaguntza.Sortu(_saltatu.transform, "Ikonoak", 20, HudKoloreak.Grisa, TextAnchor.MiddleRight);
            _saltatuIkonoak.Ezarri("<Keyboard>/escape", "<Gamepad>/buttonEast", "Saltatu");
            var srt = (RectTransform)_saltatuIkonoak.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 0.5f);
            srt.anchoredPosition = Vector2.zero;
        }

        /// <summary>HypJo-ren erantzuna (testua bakarrik), irratiaren ondoren.</summary>
        private IEnumerator Erantzuna(float atzerapena, string testua)
        {
            float t0 = Time.time;
            while (Time.time - t0 < atzerapena)
            {
                yield return null;
            }

            _azpititulua.supportRichText = true;
            _azpititulua.text = testua;
        }

        private IEnumerator Iluntzea(float a0, float a1, float iraupena)
        {
            float t0 = Time.time;
            while (Time.time - t0 < iraupena)
            {
                _beltza.color = new Color(0f, 0f, 0f, Mathf.Lerp(a0, a1, (Time.time - t0) / iraupena));
                yield return null;
            }

            _beltza.color = new Color(0f, 0f, 0f, a1);
        }

        private IEnumerator TestuaErakutsi(Text testua, string edukia, float sarrera, float iraupena)
        {
            testua.text = edukia;
            Color k = testua.color;
            yield return TestuAlfa(testua, 0f, 1f, sarrera);
            float t0 = Time.time;
            while (Time.time - t0 < iraupena)
            {
                yield return null;
            }

            yield return TestuAlfa(testua, 1f, 0f, 0.6f);
            testua.color = new Color(k.r, k.g, k.b, 0f);
        }

        private static IEnumerator TestuAlfa(Text testua, float a0, float a1, float iraupena)
        {
            float t0 = Time.unscaledTime;
            Color k = testua.color;
            while (Time.unscaledTime - t0 < iraupena)
            {
                testua.color = new Color(k.r, k.g, k.b, Mathf.Lerp(a0, a1, (Time.unscaledTime - t0) / iraupena));
                yield return null;
            }

            testua.color = new Color(k.r, k.g, k.b, a1);
        }
    }
}
