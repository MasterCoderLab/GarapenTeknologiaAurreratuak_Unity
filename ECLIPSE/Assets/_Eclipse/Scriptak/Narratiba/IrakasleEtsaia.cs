using System.Collections;
using System.Collections.Generic;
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

        [SerializeField] private string _gertaera = "irakaslea_etsai";
        [SerializeField] private float _bizitza = 240f;
        [SerializeField] private DokumentuDatuak _saria;
        [SerializeField] private GameObject _sariAurrefab;
        [SerializeField] private Color _kolorea = new Color(0.55f, 0.08f, 0.06f);

        /// <summary>Sortutako etsaia (null: oraindik ez).</summary>
        public Etsaia Etsaia { get; private set; }

        public bool Eraldatuta { get; private set; }

        public bool Garaituta { get; private set; }


        /// <summary>A11: garaitzean betetzen den misio-helburua (hutsik: bat ere ez). NarratibaMisioKargatzailea-k ezartzen du.</summary>

        public string GaraipenHelburua { get; set; }

        public GameObject SariObjektua { get; private set; }

        public void Konfiguratu(DokumentuDatuak saria, GameObject sariAurrefab, float bizitza = 240f, string gertaera = "irakaslea_etsai")
        {
            _saria = saria;
            _sariAurrefab = sariAurrefab;
            _bizitza = bizitza;
            _gertaera = gertaera;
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
            (float Noiz, string Ahotsa, float Tonua)[] ahotsak = { (0.05f, "Munstroa_Mina_1", 1.18f), (1.1f, "Munstroa_Orroa_2", 1.05f), (2.4f, "Munstroa_Erasoa_1", 0.95f) };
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
                Ahotsa("Munstroa_Orroa_1", 0.92f);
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
            GameObject aurrefab = Resources.Load<GameObject>(EtsaiBidea);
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
            etsaiObj.name = "Irakaslea_Eraldatua";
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

            // Kolore gorrixka (bata zikindua, begiak suzko): material-instantziak etsai honetan bakarrik.
            foreach (Renderer r in etsaiObj.GetComponentsInChildren<Renderer>())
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
        }

        /// <summary>A11.10: eraldaketaren ahotsa (v3-ko munstro-ahotsak, Resources-en), 3D irakaslearen lekuan, erorketa linealarekin.</summary>
        private void Ahotsa(string izena, float tonua)
        {
            AudioClip klipa = Jokoa.SoinuLaguntzailea.Klipa($"{Jokoa.SoinuLaguntzailea.V3Karpeta}Munstroa/{izena}");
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
            NarratibaKudeatzailea.Egoera.BanderaJarri("irakaslea_garaituta");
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
