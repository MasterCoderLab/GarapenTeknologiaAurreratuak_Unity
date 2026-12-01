using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: irakasle fikziozkoaren eraldaketa (bide etsaia). Gertaera entzuten du (lehenetsia "irakaslea_etsai", elkarrizketako hirugarren
    /// erantzunak pizten du); elkarrizketa itxi arte itxaron, distira gorri bat eta etsai bat sortzen da NPC-aren lekuan (Etsaia sistema
    /// bera: NavMeshAgent, erasoak, kalte-zonak), bizitza handiagoarekin. NPC-aren gorputza ezkutatzen da (objektua ez: korrutina bizirik).
    /// Etsaia hiltzean: bandera "irakaslea_garaituta" eta saria (dokumentua) lurrean, jasotzeko.
    /// </summary>
    public sealed class IrakasleEtsaia : MonoBehaviour
    {
        private const string Marka = "ECL_IRAKASLEA";
        public const string EtsaiBidea = "Borroka/PF_Etsaia_Proba";

        /// <summary>A12.3: zientzialari infektatuaren familia (Zombie_* animazioak, ahotsak); irakaslearen itxura infektatua gainean.</summary>
        public const string InfektatuBidea = "Borroka/PF_Etsaia_Infektatua";

        [SerializeField] private string _gertaera = "irakaslea_etsai";
        [SerializeField] private float _bizitza = 240f;
        [SerializeField] private DokumentuDatuak _saria;
        [SerializeField] private GameObject _sariAurrefab;
        [SerializeField] private Color _kolorea = new Color(0.55f, 0.08f, 0.06f);
        // A14.2: aukerakoak (lehenetsiak = irakaslearen portaera, A11–A12): etsaiaren aurrefabrikatua, garaipen-bandera eta izena (XANI).
        [SerializeField] private string _etsaiBidea = InfektatuBidea;
        [SerializeField] private string _garaipenBandera = "irakaslea_garaituta";
        [SerializeField] private string _etsaiIzena = "Irakaslea_Eraldatua";
        // A14.5: partida kargatzean egoera berreskuratu (aukerakoa; LANA): garaituta → NPC-a kendu; eraldatuta baina garaitu gabe → berriz eraldatu.
        // Lehenetsia false: Iruzkieta (A11) eta XANI (XaniKontrola-k berak egiten du) ez dira aldatzen.
        [SerializeField] private bool _kargatzeanBerreskuratu;

        /// <summary>A14.2: etsaia sortu eta konfiguratu ondoren (beste osagai batek osatzeko: adib. XANI-ren aizkora eta abisua).</summary>
        public event System.Action<Etsaia> EtsaiaSortuta;

        public string GaraipenBandera => _garaipenBandera;

        /// <summary>Sortutako etsaia (null: oraindik ez).</summary>
        public Etsaia Etsaia { get; private set; }

        public bool Eraldatuta { get; private set; }

        public bool Garaituta { get; private set; }


        /// <summary>A11: garaitzean betetzen den misio-helburua (hutsik: bat ere ez). NarratibaMisioKargatzailea-k ezartzen du.</summary>

        public string GaraipenHelburua { get; set; }

        public GameObject SariObjektua { get; private set; }

        /// <summary>A14.2: etsaiaren aurrefabrikatua (Resources), garaipenean jartzen den bandera eta etsaiaren izena (hutsik: lehenetsia).</summary>
        public void EtsaiaKonfiguratu(string etsaiBidea, string garaipenBandera, string etsaiIzena)
        {
            _etsaiBidea = string.IsNullOrEmpty(etsaiBidea) ? InfektatuBidea : etsaiBidea;
            _garaipenBandera = string.IsNullOrEmpty(garaipenBandera) ? "irakaslea_garaituta" : garaipenBandera;
            _etsaiIzena = string.IsNullOrEmpty(etsaiIzena) ? "Irakaslea_Eraldatua" : etsaiIzena;
        }

        /// <summary>
        /// A14.2: eraldaketa zuzenean abiarazi (adib. partida gordetzean gertaera jada gertatua zegoen baina etsaia garaitu gabe): ez du
        /// elkarrizketa itxaroten ez eta gertaera berriro jaurtitzen.
        /// </summary>
        public void EraldaketaBerreskuratu()
        {
            if (!Eraldatuta)
            {
                Eraldatuta = true;
                StartCoroutine(Eraldatu());
            }
        }

        public void Konfiguratu(DokumentuDatuak saria, GameObject sariAurrefab, float bizitza = 240f, string gertaera = "irakaslea_etsai")
        {
            _saria = saria;
            _sariAurrefab = sariAurrefab;
            _bizitza = bizitza;
            _gertaera = gertaera;
        }

        /// <summary>A14.5: partida kargatzean egoera berreskuratu (LanaTresna-k gaitzen du LANA-rentzat).</summary>
        public void BerreskuratzeaGaitu(bool gaitu) => _kargatzeanBerreskuratu = gaitu;

        private IEnumerator Start()
        {
            if (!_kargatzeanBerreskuratu)
            {
                yield break;
            }

            // Fotograma bat itxaron: NarratibaMisioKargatzailea-k NPC-a konfiguratu (itxura, garaipen-helburua) eta saioa kargatuta egon dadin.
            yield return null;
            NarratibaEgoera egoera = NarratibaKudeatzailea.Egoera;
            if (egoera.Bandera(_garaipenBandera))
            {
                Debug.Log($"{Marka}_BERRESKURATUA {name}: garaituta (NPC-a kenduta)");
                gameObject.SetActive(false);
            }
            else if (egoera.Bandera(_gertaera))
            {
                Debug.Log($"{Marka}_BERRESKURATUA {name}: eraldatuta (berriz etsai)");
                EraldaketaBerreskuratu();
            }
        }

        private void OnEnable() => NarratibaKudeatzailea.Gertaera += Entzun;

        private void OnDisable() => NarratibaKudeatzailea.Gertaera -= Entzun;

        private void Entzun(string gertaera)
        {
            if (gertaera == _gertaera && !Eraldatuta)
            {
                Eraldatuta = true;
                StartCoroutine(Eraldatu());
            }
        }

        private IEnumerator Eraldatu()
        {
            // Elkarrizketa itxi arte (jokoa pausatuta dago): denbora errealean itxaron.
            while (NarratibaKudeatzailea.Irekita)
            {
                yield return null;
            }

            // A11.10: eraldaketa ikus-entzunezkoa (≈4 s): irakaslearen animazioa (AC_Irakaslea: kolpea → ezetz → atzaparkadak → zonbi),
            // argi gorri taupadakaria gero eta biziagoa, inguruko argien dardara, ahotsa gizakitik munstrora (v3, tonua jaisten) eta kamera-
            // dardara; amaieran distira eta orroa, eta orduan etsaia. Animaziorik gabe (kontrolagailu zaharra): lehengo distira laburra.
            Jokoa.SoinuLaguntzailea.Jo2D("Audioa/A11/Musika/Musika_Tentsioa", 0.9f, 1f, Jokoa.SoinuMota.Musika);
            Animator an = GetComponentInChildren<Animator>();
            bool animazioa = false;
            if (an != null)
            {
                foreach (AnimatorControllerParameter p in an.parameters)
                {
                    animazioa |= p.name == "Eraldatu" && p.type == AnimatorControllerParameterType.Trigger;
                }

                if (animazioa)
                {
                    an.SetTrigger("Eraldatu");
                }
            }

            EsploratzaileKontrola jokalariaE = FindAnyObjectByType<EsploratzaileKontrola>();
            var argiObj = new GameObject("Eraldaketa_Argia");
            argiObj.transform.position = transform.position + Vector3.up * 1.6f;
            var argia = argiObj.AddComponent<Light>();
            argia.type = LightType.Point;
            argia.color = new Color(1f, 0.15f, 0.1f);
            argia.range = 7f;
            argia.intensity = 0f;
            var argiak = new List<(Light Argia, float Indarra)>();
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l != argia && l.enabled && l.type != LightType.Directional && Vector3.Distance(l.transform.position, transform.position) < 12f)
                {
                    argiak.Add((l, l.intensity));
                }
            }

            float iraupena = animazioa ? 3.4f : 0.6f;
            // A12.3: infekzio-oldea: irakaslearen gorputz berean materialak normal/infektatu artean txandakatzen dira (argi-dirdirarekin batera),
            // gero eta maizago, eta amaieran infektatuta geratzen da: bertsio infektatua ez da "beste" pertsonaia bat, bera baizik.
            SkinnedMeshRenderer gorputza = null;
            Material[] matNormala = null, matInfektatua = null;
            string itxuraOrain = Npc.NpcItxura.Unekoa(gameObject);
            GameObject infAurrefab = itxuraOrain != null ? Resources.Load<GameObject>(Npc.NpcItxura.Karpeta + itxuraOrain + "_Infektatua") : null;
            if (infAurrefab != null)
            {
                foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (gorputza == null || r.sharedMesh.vertexCount > gorputza.sharedMesh.vertexCount)
                    {
                        gorputza = r;
                    }
                }

                SkinnedMeshRenderer inf = infAurrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.gameObject.activeSelf);
                if (gorputza != null && inf != null && inf.sharedMaterials.Length == gorputza.sharedMaterials.Length)
                {
                    matNormala = gorputza.sharedMaterials;
                    matInfektatua = inf.sharedMaterials;
                }
            }

            float hurrengoAldaketa = 0f;
            // A12.3: giza infektatuaren ahotsak (mina, marmarra, gorgorra), ez Creep-aren orroak: irakaslea bera da, kutsatuta.
            (float Noiz, string Ahotsa, float Tonua)[] ahotsak = { (0.05f, "Audioa/A12/Infektatua/Mina_2", 1.05f), (1.1f, "Audioa/A12/Infektatua/Orroa_1", 1.0f), (2.4f, "Audioa/A12/Infektatua/Orroa_3", 0.92f) };
            int hurrengoa = animazioa ? 0 : ahotsak.Length;
            for (float t = 0f; t < iraupena; t += Time.deltaTime)
            {
                float u = t / iraupena;
                argia.intensity = animazioa ? (0.25f + 0.75f * u) * (5f + 4f * Mathf.Sin(t * 21f)) : Mathf.Sin(u * Mathf.PI) * 14f;
                float itzalaldia = 0.08f + 0.3f * u;
                foreach ((Light l, float indarra) in argiak)
                {
                    if (l != null)
                    {
                        l.intensity = indarra * (Random.value < itzalaldia ? Random.Range(0.05f, 0.35f) : Random.Range(0.85f, 1.05f));
                    }
                }

                if (matInfektatua != null && t >= hurrengoAldaketa)
                {
                    bool inf = u > 0.86f || (u > 0.28f && Random.value < (u - 0.28f) * 1.7f);
                    gorputza.sharedMaterials = inf ? matInfektatua : matNormala;
                    hurrengoAldaketa = t + Random.Range(0.05f, 0.14f);
                }

                while (hurrengoa < ahotsak.Length && t >= ahotsak[hurrengoa].Noiz)
                {
                    Ahotsa(ahotsak[hurrengoa].Ahotsa, ahotsak[hurrengoa].Tonua);
                    if (hurrengoa == 1 && jokalariaE != null)
                    {
                        jokalariaE.Dardara(0.03f, 0.45f);
                    }

                    hurrengoa++;
                }

                yield return null;
            }

            foreach ((Light l, float indarra) in argiak)
            {
                if (l != null)
                {
                    l.intensity = indarra;
                }
            }

            if (animazioa)
            {
                Ahotsa("Audioa/A12/Infektatua/Erasoa_1", 0.88f);
                if (jokalariaE != null)
                {
                    jokalariaE.Dardara(0.07f, 0.5f);
                }

                for (float t = 0f; t < 0.3f; t += Time.deltaTime)
                {
                    argia.intensity = Mathf.Lerp(16f, 2f, t / 0.3f);
                    yield return null;
                }
            }

            Destroy(argiObj, 0.1f);
            // A12.3: irakaslea BERE bertsio infektatu bihurtzen da (ez manikia): familia infektatua + bere itxura (Rocketbox _Infektatua).
            string itxura = Npc.NpcItxura.Unekoa(gameObject);
            GameObject aurrefab = (itxura != null ? Resources.Load<GameObject>(string.IsNullOrEmpty(_etsaiBidea) ? InfektatuBidea : _etsaiBidea) : null)
                                  ?? Resources.Load<GameObject>(EtsaiBidea);
            if (aurrefab == null)
            {
                Debug.LogError($"{Marka}_ERROR Ez dago Resources/{EtsaiBidea}: eraldaketarik gabe.");
                yield break;
            }

            Vector3 lekua = transform.position;
            if (NavMesh.SamplePosition(lekua, out NavMeshHit jo, 1.5f, NavMesh.AllAreas))
            {
                lekua = jo.position;
            }

            EsploratzaileKontrola jokalaria = FindAnyObjectByType<EsploratzaileKontrola>();
            Vector3 begira = jokalaria != null ? jokalaria.transform.position - lekua : transform.forward;
            begira.y = 0f;
            GameObject etsaiObj = Instantiate(aurrefab, lekua, Quaternion.LookRotation(begira.sqrMagnitude > 0.01f ? begira.normalized : transform.forward));
            etsaiObj.name = string.IsNullOrEmpty(_etsaiIzena) ? "Irakaslea_Eraldatua" : _etsaiIzena;
            Etsaia = etsaiObj.GetComponent<Etsaia>();
            if (Etsaia != null)
            {
                Etsaia.BizitzaEzarri(_bizitza);
                Etsaia.Hildakoa += Hilda;
                if (jokalaria != null)
                {
                    Etsaia.Entzun(jokalaria.transform.position);
                }
            }

            bool infektatua = itxura != null && Npc.NpcItxura.Aplikatu(etsaiObj, itxura + "_Infektatua");

            // Kolore gorrixka (bata zikindua, begiak suzko): material-instantziak etsai honetan bakarrik. A12.3: itxura infektaturik ez badago bakarrik.
            foreach (Renderer r in infektatua ? new Renderer[0] : etsaiObj.GetComponentsInChildren<Renderer>())
            {
                foreach (Material m in r.materials)
                {
                    if (m.HasProperty("_BaseColor"))
                    {
                        m.SetColor("_BaseColor", Color.Lerp(m.GetColor("_BaseColor"), _kolorea, 0.55f));
                    }
                }
            }

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }

            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }

            var npc = GetComponent<NpcElkarrizketa>();
            if (npc != null)
            {
                npc.enabled = false;
            }

            Debug.Log($"{Marka}_ERALDATUTA etsaia {lekua} bizitza {_bizitza:0}");
            if (Etsaia != null)
            {
                EtsaiaSortuta?.Invoke(Etsaia);
            }
        }

        /// <summary>A11.10: eraldaketaren ahotsa (v3-ko munstro-ahotsak, Resources-en), 3D irakaslearen lekuan, erorketa linealarekin.</summary>
        private void Ahotsa(string izena, float tonua)
        {
            AudioClip klipa = izena.StartsWith("Audioa/", System.StringComparison.Ordinal)
                ? Resources.Load<AudioClip>(izena)
                : Jokoa.SoinuLaguntzailea.Klipa($"{Jokoa.SoinuLaguntzailea.V3Karpeta}Munstroa/{izena}");
            if (klipa == null)
            {
                return;
            }

            var o = new GameObject("Soinua_Eraldaketa");
            o.transform.position = transform.position + Vector3.up * 1.6f;
            var s = o.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 25f;
            s.dopplerLevel = 0f;
            s.pitch = tonua;
            s.PlayOneShot(klipa, 0.95f * Jokoa.JokoAukerak.Efektuak);
            Destroy(o, klipa.length / Mathf.Max(0.1f, tonua) + 0.2f);
        }

        private void Hilda(Etsaia etsaia)
        {
            Garaituta = true;
            Jokoa.SoinuLaguntzailea.Jo2D("Audioa/A11/Musika/Musika_Garaipena", 0.8f, 1f, Jokoa.SoinuMota.Musika);
            NarratibaKudeatzailea.Egoera.BanderaJarri(string.IsNullOrEmpty(_garaipenBandera) ? "irakaslea_garaituta" : _garaipenBandera);
            // A11: misioan, garaipenak helburu narratiboa betetzen du (NarratibaMisioa; adib. M1-en "irakaslea").
            if (!string.IsNullOrEmpty(GaraipenHelburua))
            {
                Misioak.LevelManager kudeatzailea = FindAnyObjectByType<Misioak.LevelManager>();
                if (kudeatzailea != null)
                {
                    kudeatzailea.HelburuaBete(GaraipenHelburua);
                }
            }
            if (_saria != null)
            {
                Vector3 lekua = etsaia.transform.position + Vector3.up * 0.05f;
                SariObjektua = _sariAurrefab != null ? Instantiate(_sariAurrefab, lekua, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)) : new GameObject("Saria");
                SariObjektua.name = $"Saria_{_saria.Id}";
                SariObjektua.transform.position = lekua;
                var bilgarria = SariObjektua.AddComponent<DokumentuBilgarria>();
                bilgarria.Konfiguratu(_saria, SariObjektua.GetComponentInChildren<Renderer>(), 2.2f);
            }

            Debug.Log($"{Marka}_GARAITUTA saria {(_saria != null ? _saria.Id : "-")}");
        }
    }
}
