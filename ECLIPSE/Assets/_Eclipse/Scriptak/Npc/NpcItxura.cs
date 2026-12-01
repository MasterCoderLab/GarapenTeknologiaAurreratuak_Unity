using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Eclipse.Npc
{
    /// <summary>
    /// A12.2: NPC baten itxura (eredu bisuala) aldatu Rocketbox avatar batera (MIT, Resources/Pertsonaiak/PF_RB_&lt;avatarra&gt;), NPC-aren
    /// logika ukitu gabe: "Eredua" objektua eta bere Animator-a (AC_Npc) mantentzen dira; eskeletoa, malla eta Avatar-a bakarrik aldatzen
    /// dira (Humanoid retargeting-a: UAL klipak berdin dabiltza). Hezurretan zintzilikatutako atrezzoa (tableta, txartela...) hezur humanoide
    /// baliokidera pasatzen da, pose berean neurtuta (mundu-posea mantenduz).
    /// Aurrefabrikaturik ez badago, ez da ezer aldatzen (manikiak jarraitzen du): itxura ez da inoiz logikaren baldintza.
    /// </summary>
    public static class NpcItxura
    {
        private const string Marka = "ECL_NPC_ITXURA";
        public const string Karpeta = "Pertsonaiak/PF_RB_";
        private const string MarkaObjektua = "RB_Itxura_";

        /// <summary>Pertsonaia narratiboak (izenaren zati bat → avatarra). Generoa ahotsarekin bat (A11.12 Piper).</summary>
        public static readonly (string Gakoa, string Avatarra)[] Pertsonaiak =
        {
            ("Olano", "Medical_Female_02"),
            ("Zabala", "Medical_Female_01"),
            ("Arana", "Construction_Female_01"),
            ("Lasa", "Medical_Male_01"),
            ("Iruzkieta", "Medical_Male_03"),
            // A14.2: XANI (fikziozkoa): Medical_Male_02 bata zuri zikinarekin (PF_RB_Xani; infektatua: PF_RB_Xani_Infektatua).
            ("Xani", "Xani"),
            // A14.5: LANA (fikziozkoa): Medical_Female_03 jaka urdin-petrolioarekin eta "LANA · DATU-BASEAK" etiketarekin (PF_RB_Lana; infektatua: PF_RB_Lana_Infektatua).
            ("LANA", "Lana"),
        };

        /// <summary>Zientzialari eta teknikari generikoak (izendunekin errepikatu gabe).</summary>
        /// <remarks>A12 hautaketa (koherentzia): biolaborategiko teknikariak (Medical_Male_04/05, maskarekin) eta mantentze-langileak
        /// (Medical_Female_03, Medical_Male_02). A12.11 (lanpostuak): mantentzea uniforme industrialarekin (herdoil apala, "ECLIPSE · MANTENTZEA";
        /// Construction_Male_01 kasko eta bisera gardenarekin) eta ingeniaritza arropa tekniko grafitoarekin (Business_Female_02).</remarks>
        public static readonly string[] Zientzialariak =
        {
            "Medical_Male_04", "Medical_Female_03", "Medical_Male_05", "Medical_Male_02", "Construction_Male_01", "Business_Female_02",
        };

        /// <summary>Izen narratibo baten avatarra; null: ez dago esleipenik.</summary>
        public static string IzenarenArabera(string izena)
        {
            if (string.IsNullOrEmpty(izena))
            {
                return null;
            }

            foreach ((string gakoa, string avatarra) in Pertsonaiak)
            {
                if (izena.IndexOf(gakoa, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return avatarra;
                }
            }

            return null;
        }

        /// <summary>Rol generiko baten avatarra (indizearen arabera, deterministikoa: partida bakoitzean berdina). Null: rol horrentzat ez dago.</summary>
        public static string Generikoa(NpcRola rola, int indizea)
        {
            if (rola != NpcRola.Zientzialaria)
            {
                return null;
            }

            string[] zerrenda = Zientzialariak.Where(a => Resources.Load<GameObject>(Karpeta + a) != null).ToArray();
            return zerrenda.Length == 0 ? null : zerrenda[Mathf.Abs(indizea) % zerrenda.Length];
        }

        /// <summary>Uneko avatarra (aplikatu bada), bestela null.</summary>
        public static string Unekoa(GameObject npc)
        {
            Animator an = npc != null ? npc.GetComponentInChildren<Animator>() : null;
            Transform m = an != null ? an.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith(MarkaObjektua, StringComparison.Ordinal)) : null;
            return m != null ? m.name.Substring(MarkaObjektua.Length) : null;
        }

        /// <summary>Itxura aplikatu. True: aldatu da (edo lehendik bazen).</summary>
        public static bool Aplikatu(GameObject npc, string avatarra)
        {
            if (npc == null || string.IsNullOrEmpty(avatarra))
            {
                return false;
            }

            if (Unekoa(npc) == avatarra)
            {
                return true;
            }

            return AplikatuAurrefabetik(npc, Resources.Load<GameObject>(Karpeta + avatarra), avatarra);
        }

        /// <summary>
        /// A12.4: itxura edozein aurrefabrikatutatik (adib. soldaduaren eredua, Animator-a ume batean): Animator-aren transform-aren umeak eta
        /// Avatar-a hartzen dira; iturriaren eskala (adib. soldadua ×0,865) mantentzen da. Instantziazioa objektu inaktibo baten azpian
        /// (iturriaren osagaien Awake-rik ez).
        /// </summary>
        public static bool AplikatuAurrefabetik(GameObject npc, GameObject aurrefab, string avatarra)
        {
            if (npc == null || aurrefab == null || Unekoa(npc) == avatarra)
            {
                return npc != null && Unekoa(npc) == avatarra;
            }

            Animator an = npc.GetComponentInChildren<Animator>();
            Animator rbAn = aurrefab.GetComponentInChildren<Animator>();
            if (an == null || rbAn == null || rbAn.avatar == null || !rbAn.avatar.isHuman)
            {
                Debug.LogWarning($"{Marka}_OHARRA {npc.name}: {avatarra} ez dago edo ez da humanoidea; itxura zaharra mantentzen da.");
                return false;
            }

            Transform eredua = an.transform;
            // 1. Pose berean (egoeraren hasiera) neurtu: atrezzoa eta bere hezur humanoidea.
            an.Rebind();
            an.Update(0f);
            var hezurrak = new Dictionary<Transform, HumanBodyBones>();
            foreach (HumanBodyBones h in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (h == HumanBodyBones.LastBone)
                {
                    continue;
                }

                Transform t = an.GetBoneTransform(h);
                if (t != null && !hezurrak.ContainsKey(t))
                {
                    hezurrak[t] = h;
                }
            }

            var zaharrak = eredua.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToList();
            var eskeletoa = new HashSet<Transform>(zaharrak.SelectMany(r => r.bones).Where(b => b != null));
            var atrezzoa = new List<(Transform Objektua, HumanBodyBones Hezurra, Vector3 Pos, Quaternion Bira, Vector3 HezurPos)>();
            foreach (Transform t in eredua.GetComponentsInChildren<Transform>(true))
            {
                if (t == eredua || eskeletoa.Contains(t) || t.parent == null || !eskeletoa.Contains(t.parent) || t.GetComponent<SkinnedMeshRenderer>() != null)
                {
                    continue;
                }

                // Hezur humanoide hurbilena (gurasoetan gora).
                Transform g = t.parent;
                while (g != null && g != eredua && !hezurrak.ContainsKey(g))
                {
                    g = g.parent;
                }

                if (g != null && hezurrak.TryGetValue(g, out HumanBodyBones h))
                {
                    atrezzoa.Add((t, h, t.position, t.rotation, g.position));
                }
            }

            // 2. Eskeleto eta malla zaharrak kendu (eskeletoaren erroak: Ereduaren ume zuzenak).
            var kentzekoak = new HashSet<Transform>();
            foreach (Transform b in eskeletoa)
            {
                Transform r = b;
                while (r.parent != null && r.parent != eredua)
                {
                    r = r.parent;
                }

                if (r.parent == eredua)
                {
                    kentzekoak.Add(r);
                }
            }

            foreach (SkinnedMeshRenderer r in zaharrak)
            {
                kentzekoak.Add(r.transform);
            }

            foreach ((Transform o, _, _, _, _) in atrezzoa)
            {
                o.SetParent(eredua, true);
            }

            foreach (Transform t in eredua.Cast<Transform>().Where(t => t.name.StartsWith(MarkaObjektua, StringComparison.Ordinal)).ToList())
            {
                kentzekoak.Add(t);
            }

            foreach (Transform k in kentzekoak)
            {
                k.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(k.gameObject);
                k.SetParent(null, false);
            }

            // 3. Eredu berria: aurrefabrikatuaren umeak Ereduaren azpian (avatar-aren bideak erroarekiko berdinak), eskala 1 munduan.
            var euskarria = new GameObject("RB_Euskarria");
            euskarria.SetActive(false);
            GameObject berria = UnityEngine.Object.Instantiate(aurrefab, euskarria.transform);
            Transform iturriEredua = berria.GetComponentInChildren<Animator>(true).transform;
            Vector3 iturriEskala = iturriEredua.localScale;
            Vector3 eskala = eredua.lossyScale;
            int geruza = eredua.gameObject.layer;
            foreach (Transform u in iturriEredua.Cast<Transform>().ToList())
            {
                u.SetParent(eredua, false);
                Vector3 f = new Vector3(iturriEskala.x / eskala.x, iturriEskala.y / eskala.y, iturriEskala.z / eskala.z);
                if ((f - Vector3.one).sqrMagnitude > 1e-6f)
                {
                    u.localPosition = Vector3.Scale(u.localPosition, f);
                    u.localScale = Vector3.Scale(u.localScale, f);
                }

                foreach (Transform v in u.GetComponentsInChildren<Transform>(true))
                {
                    v.gameObject.layer = geruza;
                }
            }

            UnityEngine.Object.Destroy(euskarria);
            new GameObject(MarkaObjektua + avatarra).transform.SetParent(eredua, false);
            an.avatar = rbAn.avatar;
            an.Rebind();
            an.Update(0f);

            // 4. Atrezzoa hezur berrietara, pose berean neurtuta: biraketa mundukoa (pose humanoide bera) eta posizioa hezurrarekiko desplazamendu
            //    berarekin (esku edo buru tamaina desberdinak). Betaurrekoak (manikiaren aurpegirako eginak) ezkutatu.
            foreach ((Transform o, HumanBodyBones h, Vector3 pos, Quaternion bira, Vector3 hezurPos) in atrezzoa)
            {
                Transform hezurra = an.GetBoneTransform(h);
                if (hezurra == null || o.name.StartsWith("Betaurreko", StringComparison.Ordinal))
                {
                    o.gameObject.SetActive(false);
                    continue;
                }

                o.SetPositionAndRotation(hezurra.position + (pos - hezurPos), bira);
                o.SetParent(hezurra, true);
            }

            npc.GetComponent<NpcKontrola>()?.HezurrakEguneratu();
            // A12.12: pertsonaien rendering-layer-a (pertsonaia-argiek bakarrik argitzen dituzte; ingurunea ez).
            Efektuak.PertsonaiArgiak.Markatu(npc);
            Debug.Log($"{Marka}_OK {npc.name} → {avatarra} ({atrezzoa.Count} atrezzo, {kentzekoak.Count} kendu)");
            return true;
        }
    }
}
