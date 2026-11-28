using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Npc;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: soldadu erreala, "Sci Fi Space Soldier" (PolygonR, Unity Asset Store), INTEGRAZIO ITSUAN (Ion-en B erabakia): metadatu teknikoak bakarrik.
    /// Eredu humanoidea (SoldierAvatar), bere fusil-animazioekin (geldi, oinez, korrika, apuntatzen) eta bere fusila Weapon_R hezurrean
    /// (WeaponGrip lerrokatuta, muturra ShootFX). Paketearen shader-a ez da URP: URP Lit materialak gure karpetan, paketearen testurekin.
    /// NpcKontrola bera (IA, tiroak, kalte-muga, mugimendua); fusila animazioak orientatzen du (ez da _fusila ezartzen).
    /// Paketea ez badago, A6-ko manikiko soldadua eraikitzen da.
    /// </summary>
    public static partial class NpcTresna
    {
        private const string SoldaduKarpeta = "Assets/ThirdParty/SciFi_Space_Soldier/Resources";
        private const string SoldaduFbx = SoldaduKarpeta + "/Space_Soldier/Meshes/Soldier.FBX";
        private const string SoldaduFusila = SoldaduKarpeta + "/Weapons/Rifle/Meshes/Weapon_Rifle_1.FBX";
        private const string SoldaduKontrolagailua = DatuKarpeta + "/AC_Npc_Soldadua.controller";
        private const string SoldaduBertsioa = "SoldaduErreala_3";

        /// <summary>
        /// A11 (28/11): soldaduaren eredua 2,08 m-koa da (buruko hezurra 1,79 m); ×0,865 → ~1,80 m, gainerako gizakien proportzioan
        /// (zientzialaria 1,83 m; HypJo 1,90 m bisualki). Agentea eta kapsula ez dira aldatzen.
        /// </summary>
        private const float SoldaduEskala = 0.865f;

        private static AnimatorController _soldaduAc;
        private static Dictionary<string, Material> _soldaduMat = new Dictionary<string, Material>();

        internal static bool SoldaduErreala => AssetDatabase.LoadAssetAtPath<GameObject>(SoldaduFbx) != null;

        private static AnimKontrolDef SoldaduDefinizioa()
        {
            // A8: "Hilda" parametroa, "Hil" egoera eta Any → Hil trantsizioa oinarrizko definizioan daude (zientzialariak ere hiltzen dira):
            // hemen soldaduaren klipak bakarrik ordezkatzen dira (kontrolagailua lehen bezala geratzen da).
            AnimKontrolDef d = NpcDefinizioa();
            AnimGeruzaDef g = d.Geruzak[0];
            g.IkPasa = false;
            foreach (AnimEgoeraDef e in g.Egoerak)
            {
                switch (e.Izena)
                {
                    case "Hil":
                        e.Klipa = "Death_A";
                        break;
                    case "Mugimendua":
                        e.Umeak = new[]
                        {
                            new AnimUmeDef { Klipa = "Rifle_Idle", Atalasea = 0f },
                            new AnimUmeDef { Klipa = "Rifle_Walk_F", Atalasea = 1.4f },
                            new AnimUmeDef { Klipa = "Rifle_Run_F", Atalasea = 4.5f },
                        };
                        break;
                    case "Lanean":
                        e.Klipa = "Rifle_Idle";
                        break;
                    case "Zaindu":
                        e.Klipa = "Rifle_Aiming_Idle";
                        break;
                    default:
                        // A11.10: lan-begiratua, elkarrizketa eta egoera geldiaren aldaerak: fusila eskuan dagoenez, UAL-eko keinuek eskuak
                        // mugituko lituzkete (arma airean): soldaduak fusil-jarrera berean jarraitzen du (NpcKontrola-k ez die aldaerarik ematen).
                        if (e.Klipa != null && e.Umeak == null)
                        {
                            e.Klipa = "Rifle_Idle";
                        }

                        break;
                }
            }

            return d;
        }

        private static void SoldaduErrealaPrestatu(bool aplikatu, List<string> aldaketak)
        {
            _soldaduAc = null;
            _soldaduMat = new Dictionary<string, Material>();
            if (!SoldaduErreala)
            {
                return;
            }

            var klipak = new Dictionary<string, AnimationClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { SoldaduKarpeta + "/Space_Soldier/Meshes" }))
            {
                foreach (AnimationClip k in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>())
                {
                    if (!k.name.StartsWith("__preview", StringComparison.Ordinal) && !klipak.ContainsKey(k.name))
                    {
                        klipak[k.name] = k;
                    }
                }
            }

            if (AnimatorEraikitzailea.Egiaztatu(SoldaduKontrolagailua, SoldaduDefinizioa(), k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
            {
                aldaketak.Add($"Animator Controller: {SoldaduKontrolagailua} (fusil-animazioak: geldi/oinez/korrika, apuntatu)");
            }

            _soldaduAc = ac;
            foreach ((string izena, string iturria) in new[]
                     {
                         ("Burua", "/Space_Soldier/Materials/M_Soldier_A_Head.mat"), ("Hankak", "/Space_Soldier/Materials/M_Soldier_A_Legs.mat"),
                         ("Enborra", "/Space_Soldier/Materials/M_Soldier_A_Torso.mat"), ("Fusila", "/Weapons/Rifle/Materials/M_Weapon_Rifle_A.mat"),
                     })
            {
                _soldaduMat[izena] = UrpMateriala($"M_Soldadua_{izena}", SoldaduKarpeta + iturria, aplikatu, aldaketak);
            }
        }

        /// <summary>Paketearen materialetik (shader ez-URP) URP Lit bat, testura berekin (_MainTex, _BumpMap, _MetallicGlossMap, _EmissionMap).</summary>
        private static Material UrpMateriala(string izena, string iturriBidea, bool aplikatu, List<string> aldaketak)
        {
            var iturria = AssetDatabase.LoadAssetAtPath<Material>(iturriBidea) ?? throw new InvalidOperationException($"Materiala falta da: {iturriBidea}");
            Texture T(string p) => iturria.HasProperty(p) ? iturria.GetTexture(p) : null;
            Texture kolorea = T("_MainTex"), normala = T("_BumpMap"), metala = T("_MetallicGlossMap"), emisioa = T("_EmissionMap");
            string bidea = $"{DatuKarpeta}/{izena}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            if (m != null && m.shader == lit && m.GetTexture("_BaseMap") == kolorea && m.GetTexture("_BumpMap") == normala && m.GetTexture("_MetallicGlossMap") == metala
                && m.GetTexture("_EmissionMap") == emisioa)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea} ({iturria.name}-ren testurak, URP Lit)");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = izena };
            m.shader = lit;
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", kolorea);
            m.SetTexture("_MainTex", kolorea);
            m.SetTexture("_BumpMap", normala);
            if (normala != null)
            {
                m.EnableKeyword("_NORMALMAP");
            }

            m.SetTexture("_MetallicGlossMap", metala);
            m.SetFloat("_Smoothness", 1f);
            if (metala != null)
            {
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            m.SetTexture("_EmissionMap", emisioa);
            if (emisioa != null)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white * 1.5f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (berria)
            {
                AssetDatabase.CreateAsset(m, bidea);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }

            return m;
        }

        private static void SoldaduErrealaAurrefabrikatua(Dictionary<string, Material> mat, AudioClip soinua, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            string bidea = Aurrefab(NpcRola.Soldadua);
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
            List<string> ezberdinak = NpcEzberdintasunak(dagoena, NpcRola.Soldadua, _soldaduAc);
            if (dagoena != null && dagoena.transform.Find(SoldaduBertsioa) == null)
            {
                ezberdinak.Add(SoldaduBertsioa);
            }

            if (ezberdinak.Count == 0)
            {
                egiaztapenak.Add($"Soldadu erreala zuzena: {bidea}");
                return;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "berreraikia")}: {bidea} (soldadu erreala; {string.Join(", ", ezberdinak)})");
            if (!aplikatu || _soldaduMat.Values.Any(m => m == null))
            {
                return;
            }

            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject("PF_Npc_Soldadua") { layer = 2 };
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                NavMeshAgent agentea = erroa.AddComponent<NavMeshAgent>();
                agentea.radius = 0.3f;
                agentea.height = 1.85f;
                agentea.speed = 1f;
                agentea.angularSpeed = 360f;
                agentea.acceleration = 8f;
                agentea.stoppingDistance = 0.1f;
                agentea.avoidancePriority = 40;
                var kapsula = erroa.AddComponent<CapsuleCollider>();
                kapsula.center = new Vector3(0f, 0.92f, 0f);
                kapsula.height = 1.85f;
                kapsula.radius = 0.3f;
                kapsula.isTrigger = true;
                NpcKontrola kontrola = erroa.AddComponent<NpcKontrola>();

                var eredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SoldaduFbx), aurrebista);
                eredua.name = "Eredua";
                eredua.transform.SetParent(erroa.transform, false);
                eredua.transform.localScale = Vector3.one * SoldaduEskala;
                foreach (Transform t in eredua.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 2;
                }

                Animator an = eredua.TryGetComponent(out Animator a0) ? a0 : eredua.AddComponent<Animator>();
                if (an.avatar == null)
                {
                    an.avatar = AssetDatabase.LoadAllAssetsAtPath(SoldaduFbx).OfType<Avatar>().First();
                }

                an.runtimeAnimatorController = _soldaduAc;
                an.applyRootMotion = false;
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (SkinnedMeshRenderer r in eredua.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Material m = r.name.Contains("Head") ? _soldaduMat["Burua"] : r.name.Contains("Legs") ? _soldaduMat["Hankak"] : _soldaduMat["Enborra"];
                    r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
                }

                // Fusila: WeaponGrip Weapon_R hezurraren gainean (paketearen konbentzioa: fusil-malla WeaponGrip-ari lotuta dago).
                Transform armaHezurra = eredua.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Weapon_R")
                                        ?? throw new InvalidOperationException("Weapon_R hezurra falta da");
                var fusila = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SoldaduFusila), aurrebista);
                fusila.name = "Fusila";
                fusila.transform.SetParent(armaHezurra, false);
                foreach (Transform t in fusila.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 2;
                }

                Transform heldulekua = fusila.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "WeaponGrip");
                if (heldulekua != null)
                {
                    Matrix4x4 helduFusilean = fusila.transform.worldToLocalMatrix * heldulekua.localToWorldMatrix;
                    Matrix4x4 nahia = armaHezurra.localToWorldMatrix * helduFusilean.inverse;
                    fusila.transform.SetPositionAndRotation(nahia.GetColumn(3), nahia.rotation);
                }

                foreach (Renderer r in fusila.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = Enumerable.Repeat(_soldaduMat["Fusila"], r.sharedMaterials.Length).ToArray();
                }

                Transform kanoia = fusila.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "ShootFX");
                if (kanoia == null)
                {
                    kanoia = new GameObject("Kanoia").transform;
                    kanoia.SetParent(fusila.transform, false);
                }

                var izpiObj = new GameObject("TiroIzpia") { layer = 2 };
                izpiObj.transform.SetParent(erroa.transform, false);
                var izpia = izpiObj.AddComponent<LineRenderer>();
                izpia.useWorldSpace = true;
                izpia.positionCount = 2;
                izpia.widthMultiplier = 0.03f;
                izpia.sharedMaterial = mat["tiroa"];
                izpia.shadowCastingMode = ShadowCastingMode.Off;
                izpia.enabled = false;
                var audioa = erroa.AddComponent<AudioSource>();
                audioa.clip = soinua;
                audioa.playOnAwake = false;
                audioa.spatialBlend = 1f;
                audioa.minDistance = 2f;
                audioa.maxDistance = 30f;

                kontrola.Konfiguratu(NpcRola.Soldadua, an, null, null, kanoia, izpia, audioa);
                var so = new SerializedObject(kontrola);
                so.FindProperty("_fusila").objectReferenceValue = null;
                so.FindProperty("_oinezAbiadura").floatValue = 1.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                new GameObject(NpcBertsioa).transform.SetParent(erroa.transform, false);
                new GameObject(SoldaduBertsioa).transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, bidea, out bool gordeta);
                if (!gordeta)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {bidea}");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }

            egiaztapenak.Add($"Soldadu erreala gordeta: {bidea}");
        }
    }
}
