using System.Linq;
using Eclipse.Jokoa;
using Eclipse.Npc;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A12.3: etsai bat familia batera bihurtu (PF_Etsaia_&lt;Familia&gt; aurrefabrikatu-aldaeretan, EtsaiFamiliaTresna-k jarria):
    /// profila (Etsaia.Awake baino lehen), itxura (Rocketbox infektatua, NpcItxura bidez: kalte-zonak hezur baliokideetara), Animator-a eta
    /// ahotsak (MunstroSoinuak). Instantzia bakoitzak itxura bat txandaka (aldakortasuna).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Etsaia))]
    public sealed class EtsaiFamiliaOsagaia : MonoBehaviour
    {
        private const string Marka = "ECL_ETSAI_FAMILIA";

        [SerializeField] private EtsaiFamilia _familia = EtsaiFamilia.Infektatua;

        [Tooltip("A12.12: infekzio aurreratua (langile berak, deformazio, urradura eta inplanteekin; jarrera asimetrikoa). Profila berdina.")]
        [SerializeField] private bool _aurreratua;

        private static int _kontagailua;

        public EtsaiFamilia Familia => _familia;

        /// <summary>A12.12: infekzio aurreratuaren aldaera (PF_Etsaia_&lt;Familia&gt;_Aurreratua).</summary>
        public bool Aurreratua => _aurreratua;

        /// <summary>Probetarako: familia (eta etapa) aldatu Awake aurretik (AddComponent ondoren berehala).</summary>
        public void FamiliaEzarri(EtsaiFamilia familia, bool aurreratua = false)
        {
            _familia = familia;
            _aurreratua = aurreratua;
        }

        private void Awake()
        {
            var etsaia = GetComponent<Etsaia>();
            etsaia.ProfilaEzarri(EtsaiFamiliak.Profila(_familia));
            Animator an = GetComponentInChildren<Animator>();
            string[] itxurak = EtsaiFamiliak.Itxurak(_familia, _aurreratua);
            string itxuraAurrefab = EtsaiFamiliak.ItxuraAurrefab(_familia);
            if (itxurak.Length > 0)
            {
                NpcItxura.Aplikatu(gameObject, itxurak[_kontagailua++ % itxurak.Length]);
            }
            else if (itxuraAurrefab != null && NpcItxura.AplikatuAurrefabetik(gameObject, Resources.Load<GameObject>(itxuraAurrefab), _familia.ToString()))
            {
                Usteldu();
            }

            string ac = EtsaiFamiliak.Animatzailea(_familia);
            RuntimeAnimatorController kontrolagailua = ac != null ? Resources.Load<RuntimeAnimatorController>(ac) : null;
            if (an != null && kontrolagailua != null)
            {
                an.runtimeAnimatorController = kontrolagailua;
                an.Rebind();
            }

            SoinuakGehitu(etsaia);
            HarrapakinaGehitu(etsaia);
            JarreraEtaInpaktuak(etsaia, an);
            Debug.Log($"{Marka}_OK {name}: {_familia}{(_aurreratua ? " (aurreratua)" : string.Empty)} itxura={NpcItxura.Unekoa(gameObject) ?? "-"} ac={(kontrolagailua != null ? kontrolagailua.name : "-")}");
        }

        /// <summary>
        /// A12.4: soldadu ustela (itsu-itsuan, material-propietateak bakarrik: EULA): armadura ilunagoa eta herdoil-gorrixka, argi propioak ia
        /// itzalita (emisioa ×0,12) eta bisera-inguruan argi gorri propio txiki bat. Aliatuek argi biziak dituzte: bereizgarria urrunetik.
        /// </summary>
        private void Usteldu()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer)
                {
                    // Soldaduaren tiro-izpia (NpcKontrola-k kudeatzen zuen): etsai honek ez du tirorik egiten.
                    r.enabled = false;
                    continue;
                }

                if (r is ParticleSystemRenderer)
                {
                    continue;
                }

                foreach (Material m in r.materials)
                {
                    if (m.HasProperty("_BaseColor"))
                    {
                        m.SetColor("_BaseColor", m.GetColor("_BaseColor") * new Color(0.52f, 0.42f, 0.38f, 1f));
                    }

                    if (m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION"))
                    {
                        m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 0.12f);
                    }

                    if (m.HasProperty("_Smoothness"))
                    {
                        m.SetFloat("_Smoothness", m.GetFloat("_Smoothness") * 0.6f);
                    }
                }
            }

            Animator an = GetComponentInChildren<Animator>();
            Transform burua = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (burua != null)
            {
                var o = new GameObject("Ustela_Argia");
                o.transform.SetParent(burua, false);
                o.transform.localPosition = Vector3.zero;
                o.transform.position = burua.position + transform.forward * 0.22f + Vector3.up * 0.04f;
                var argia = o.AddComponent<Light>();
                argia.type = LightType.Point;
                argia.color = new Color(1f, 0.16f, 0.06f);
                argia.intensity = 1.6f;
                argia.range = 1.1f;
                argia.shadows = LightShadows.None;
                argia.renderMode = LightRenderMode.ForceVertex;
            }
        }

        /// <summary>
        /// A12.4–A12.5: jarrera (MunstroJarrera: makurdura, lepoa, burua, arnasa, kolpe-astindua) eta inpaktuak familiaren arabera:
        /// - Infektatua: makurtuta, burua zintzilik, arnasa astuna; odola (Creep-aren odol-efektu berak).
        /// - Azkarra: aurrerantz okertuta, burua aurrera; odola.
        /// - Soldadu ustela: zutik baina burua makur, tirabira bat-batekoak (aliatuak ez bezala), kolpe-astindu txikia (astuna); armadura: txinpartak eta
        ///   metal-soinua (ArmaduraInpaktuak), odola buruan bakarrik.
        /// </summary>
        private void JarreraEtaInpaktuak(Etsaia etsaia, Animator an)
        {
            if (an != null && an.isHuman && GetComponent<MunstroJarrera>() == null)
            {
                var j = gameObject.AddComponent<MunstroJarrera>();
                j.Konfiguratu(an, etsaia);
                // A12.4 balioak (berriak) edo A12.12 itxuraren araberakoak (aurreratuak: asimetria eta mugimendu anormalak).
                j.Parametroak(EtsaiFamiliak.Jarrera(_familia, _aurreratua, NpcItxura.Unekoa(gameObject)));
                j.enabled = false;
                j.enabled = true;
            }

            if (_familia == EtsaiFamilia.SoldaduUstela)
            {
                ParticleSystemRenderer txundi = GetComponentsInChildren<ParticleSystemRenderer>(true).FirstOrDefault(r => r.name == "Txundidura");
                gameObject.AddComponent<ArmaduraInpaktuak>().Konfiguratu(etsaia, txundi != null ? txundi.sharedMaterial : null);
                return;
            }

            GameObject creep = Resources.Load<GameObject>("Borroka/PF_Munstroa_Creep");
            OdolEfektuak t = creep != null ? creep.GetComponent<OdolEfektuak>() : null;
            if (t != null && GetComponent<OdolEfektuak>() == null)
            {
                OdolEfektuak o = gameObject.AddComponent<OdolEfektuak>();
                o.TxantiloitikKonfiguratu(etsaia, t);
                o.enabled = false;
                o.enabled = true;
            }
        }

        /// <summary>A12.6: munizio-ekonomia bera: Creep-aren MunstroHarrapakina-ren konfigurazioa (EMP zelula, fusil-balak, osasun-kita).</summary>
        private void HarrapakinaGehitu(Etsaia etsaia)
        {
            if (GetComponent<MunstroHarrapakina>() != null)
            {
                return;
            }

            GameObject creep = Resources.Load<GameObject>("Borroka/PF_Munstroa_Creep");
            MunstroHarrapakina eredua = creep != null ? creep.GetComponent<MunstroHarrapakina>() : null;
            if (eredua == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA {name}: ez dago Creep-aren MunstroHarrapakina-rik; harrapakinik gabe.");
                return;
            }

            var h = gameObject.AddComponent<MunstroHarrapakina>();
            h.Konfiguratu(etsaia, eredua.Materiala, eredua.Soinua, eredua.Kopurua);
            h.enabled = false;
            h.enabled = true;
        }

        private void SoinuakGehitu(Etsaia etsaia)
        {
            string karpeta = EtsaiFamiliak.SoinuKarpeta(_familia);
            if (karpeta == null || GetComponent<MunstroSoinuak>() != null)
            {
                return;
            }

            AudioClip[] Kargatu(string mota) => Enumerable.Range(1, 3).Select(i => SoinuLaguntzailea.Klipa($"{karpeta}{mota}_{i}")).Where(k => k != null).ToArray();
            var iturria = gameObject.AddComponent<AudioSource>();
            iturria.playOnAwake = false;
            iturria.spatialBlend = 1f;
            iturria.minDistance = 2f;
            iturria.maxDistance = 22f;
            iturria.rolloffMode = AudioRolloffMode.Linear;
            var soinuak = gameObject.AddComponent<MunstroSoinuak>();
            soinuak.Konfiguratu(etsaia, iturria, Kargatu("Orroa"), Kargatu("Erasoa"), Kargatu("Mina"), Kargatu("Heriotza"));
            // OnEnable Konfiguratu aurretik exekutatu da (AddComponent): gertaeretara berriz harpidetu.
            soinuak.enabled = false;
            soinuak.enabled = true;
            (float min, float max) = EtsaiFamiliak.Tonua(_familia, _aurreratua);
            soinuak.TonuaEzarri(min, max);
        }
    }
}
