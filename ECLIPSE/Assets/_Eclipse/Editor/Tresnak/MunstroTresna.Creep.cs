using System;
using System.Collections.Generic;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: "Creep Horror Creature" (Unity Asset Store) munstro nagusi gisa, INTEGRAZIO ITSUAN (Ion-en B erabakia, 2026-11-20): metadatu teknikoak
    /// bakarrik (hezur-izenak, klipak, testura-erreferentziak); itxura Ion-ek ikusten du Unity-n. Paketea Assets/ThirdParty/-n dago (Git-etik kanpo).
    /// - Rig-a Generic da (eskuak eta oinak erroaren umeak, IK estiloa): bere klipak erabiltzen ditu; MunstroJarrera eta desmenbratze humanoidea
    ///   ez dira aplikatzen (manikiko munstroek jarraitzen dute horiekin).
    /// - FBX-a: begizta-klipak eta erro-nodoa "Creep" (mugimendua lekuan). Normal-mapak DirectX → OpenGL (berde-kanala iraulita). URP materialak
    ///   gure karpetan, paketearen testurei erreferentzia eginez (paketearen materialak "Standard" dira).
    /// - Aurrefabrikatuak: Etsaia + NavMeshAgent + 10 kalte-zona Creep-en hezurretan, odola, EMP txundidura, ahotsa eta EMP zelula.
    /// </summary>
    public static partial class MunstroTresna
    {
        internal const string CreepKarpeta = "Assets/ThirdParty/Creep Horror Creature";
        private const string CreepFbx = CreepKarpeta + "/Meshes/Creep_mesh.fbx";
        private const string CreepKontrolagailua = DatuKarpeta + "/AC_Munstroa_Creep.controller";
        private const string CreepErroNodoa = "Creep";

        /// <summary>Altuera zutik (m), ereduaren eskala kalkulatzeko (FBX-a ~6,9 m da).</summary>
        internal const float CreepAltuera = 2.4f;

        private static readonly string[] CreepBegiztak =
        {
            "Creep|Idle1_Action", "Creep|Idle2_Action", "Creep|Walk1_Action", "Creep|Walk2_Action", "Creep|Eating_Action", "Creep|Sniff_Action",
        };

        internal sealed class CreepAldaera
        {
            public string Izena;
            public int Materiala;
            public float Bizitza;
            public float ErasoKaltea;
            public float Jarraitu;
            public float Bilatu;
            public float TxundiTartea;
            public float Eskala;
            public string Bertsioa = "CreepBertsioa_3";

            public string ResBidea => $"Borroka/PF_Munstroa_{Izena}";

            public string Aurrefab => $"{ResKarpeta}/PF_Munstroa_{Izena}.prefab";
        }

        internal static readonly CreepAldaera[] CreepAldaerak =
        {
            new CreepAldaera { Izena = "Creep", Materiala = 1, Bizitza = 170f, ErasoKaltea = 24f, Jarraitu = 4.6f, Bilatu = 2.6f, TxundiTartea = 1.3f, Eskala = 1f },
            new CreepAldaera { Izena = "Creep_Azkarra", Materiala = 2, Bizitza = 100f, ErasoKaltea = 16f, Jarraitu = 6.2f, Bilatu = 3.4f, TxundiTartea = 0.9f, Eskala = 0.85f },
            new CreepAldaera { Izena = "Creep_Bortitza", Materiala = 3, Bizitza = 340f, ErasoKaltea = 36f, Jarraitu = 3.8f, Bilatu = 2.2f, TxundiTartea = 3f, Eskala = 1.12f, Bertsioa = "CreepBertsioa_3" },
        };

        /// <summary>A7: odol-efektuak ("Free Blood VFX - URP", Asset Store, integrazio itsua). Ez badaude, Etsaia-ren partikula propioak bakarrik.</summary>
        private const string OdolKarpeta = "Assets/ThirdParty/Vefects/Free Blood VFX/VFX/Particles/Once";
        private const string OdolInpaktua = OdolKarpeta + "/VFX_Splat_Directional_01_Floor_Once.prefab";
        private const string OdolHeriotza = OdolKarpeta + "/VFX_Splat_01_Floor_Rot_Once.prefab";

        internal static bool CreepBadago => AssetDatabase.LoadAssetAtPath<GameObject>(CreepFbx) != null;

        private static AnimKontrolDef CreepDefinizioa() => new AnimKontrolDef
        {
            Parametroak = new[]
            {
                ("Abiadura", AnimatorControllerParameterType.Float),
                ("Eraso", AnimatorControllerParameterType.Trigger),
                ("Kaltea", AnimatorControllerParameterType.Trigger),
                ("Hilda", AnimatorControllerParameterType.Bool),
            },
            Geruzak = new[]
            {
                new AnimGeruzaDef
                {
                    Izena = "Oinarria", Lehenetsia = "Mugimendua",
                    Egoerak = new[]
                    {
                        new AnimEgoeraDef
                        {
                            Izena = "Mugimendua", Parametroa = "Abiadura", Kokapena = new Vector3(300f, 0f),
                            Umeak = new[]
                            {
                                new AnimUmeDef { Klipa = "Creep|Idle1_Action", Atalasea = 0f },
                                new AnimUmeDef { Klipa = "Creep|Walk1_Action", Atalasea = 1.4f },
                                new AnimUmeDef { Klipa = "Creep|Walk2_Action", Atalasea = 4.6f, Denbora = 1.8f },
                            },
                        },
                        // Kolpea 4,8 s-koa da: ×3 (≈1,6 s), egoera-makinaren erasoarekin bat etortzeko.
                        new AnimEgoeraDef { Izena = "Eraso", Klipa = "Creep|Punch_Action", Abiadura = 3f, Kokapena = new Vector3(560f, 0f) },
                        new AnimEgoeraDef { Izena = "Hil", Klipa = "Creep|Death_Action", Kokapena = new Vector3(300f, 240f) },
                    },
                    Trantsizioak = new[]
                    {
                        new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Eraso", Baldintzak = BorrokaTresna.B("Eraso", true), Iraupena = 0.15f },
                        new AnimTrantsizioDef { Nondik = "Eraso", Nora = "Mugimendua", Irteera = 0.92f, Iraupena = 0.2f },
                        new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hil", Baldintzak = BorrokaTresna.B("Hilda", true), Iraupena = 0.15f },
                    },
                },
            },
        };

        private static void CreepExekutatu(Dictionary<string, AudioClip> soinuak, Materialak mat, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            if (!CreepBadago)
            {
                egiaztapenak.Add($"Creep ez dago ({CreepFbx}): manikiko munstroak bakarrik");
                return;
            }

            CreepFbxKonfiguratu(aplikatu, aldaketak);
            var materialak = new Dictionary<int, Material>();
            for (int i = 1; i <= 3; i++)
            {
                materialak[i] = CreepMateriala(i, aplikatu, aldaketak);
            }

            Dictionary<string, AnimationClip> klipak = AssetDatabase.LoadAllAssetsAtPath(CreepFbx).OfType<AnimationClip>()
                .Where(k => !k.name.StartsWith("__preview", StringComparison.Ordinal)).GroupBy(k => k.name).ToDictionary(g => g.Key, g => g.First());
            if (AnimatorEraikitzailea.Egiaztatu(CreepKontrolagailua, CreepDefinizioa(), k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
            {
                aldaketak.Add($"Animator Controller: {CreepKontrolagailua} (Creep: geldi/oinez/arin, kolpea, hil)");
            }

            if (ac == null || materialak.Values.Any(m => m == null))
            {
                return;
            }

            foreach (CreepAldaera a in CreepAldaerak)
            {
                CreepAurrefabrikatua(a, ac, materialak[a.Materiala], soinuak, mat, aplikatu, aldaketak, egiaztapenak);
            }
        }

        /// <summary>FBX-aren inportazioa: erro-nodoa (mugimendua lekuan, erroaren mugimendua baztertuta) eta begizta-klipak.</summary>
        private static void CreepFbxKonfiguratu(bool aplikatu, List<string> aldaketak)
        {
            var inp = (ModelImporter)AssetImporter.GetAtPath(CreepFbx);
            ModelImporterClipAnimation[] klipak = inp.clipAnimations.Length > 0 ? inp.clipAnimations : inp.defaultClipAnimations;
            bool ondo = inp.motionNodeName == CreepErroNodoa && inp.clipAnimations.Length > 0
                        && klipak.All(k => k.loopTime == CreepBegiztak.Contains(k.name));
            if (ondo)
            {
                return;
            }

            aldaketak.Add($"Modelo-inportazioa: {CreepFbx} (erro-nodoa '{CreepErroNodoa}', {CreepBegiztak.Length} begizta-klip)");
            if (!aplikatu)
            {
                return;
            }

            foreach (ModelImporterClipAnimation k in klipak)
            {
                bool begizta = CreepBegiztak.Contains(k.name);
                k.loopTime = begizta;
                k.loopPose = begizta;
            }

            inp.clipAnimations = klipak;
            inp.motionNodeName = CreepErroNodoa;
            inp.SaveAndReimport();
        }

        /// <summary>URP materiala paketearen CreepN_mat-en testurekin; normal-mapa DirectX → OpenGL inportazioan.</summary>
        private static Material CreepMateriala(int n, bool aplikatu, List<string> aldaketak)
        {
            var iturria = AssetDatabase.LoadAssetAtPath<Material>($"{CreepKarpeta}/Materials/Creep{n}_mat.mat")
                          ?? throw new InvalidOperationException($"Creep{n}_mat falta da");
            Texture kolorea = iturria.GetTexture("_MainTex");
            Texture normala = iturria.GetTexture("_BumpMap");
            Texture metala = iturria.GetTexture("_MetallicGlossMap");
            Texture oklusioa = iturria.GetTexture("_OcclusionMap");
            if (normala != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normala)) is TextureImporter ni
                && (ni.textureType != TextureImporterType.NormalMap || !ni.flipGreenChannel))
            {
                aldaketak.Add($"Normal-mapa (DirectX → OpenGL): {AssetDatabase.GetAssetPath(normala)}");
                if (aplikatu)
                {
                    ni.textureType = TextureImporterType.NormalMap;
                    ni.flipGreenChannel = true;
                    ni.SaveAndReimport();
                }
            }

            string bidea = $"{DatuKarpeta}/M_Munstro_Creep{n}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(bidea);
            if (m != null && m.shader == lit && m.GetTexture("_BaseMap") == kolorea && m.GetTexture("_BumpMap") == normala
                && m.GetTexture("_MetallicGlossMap") == metala && m.GetTexture("_OcclusionMap") == oklusioa)
            {
                return m;
            }

            aldaketak.Add($"Materiala {(m == null ? "berria" : "eguneratua")}: {bidea} (Creep{n}_mat-en testurak, URP Lit)");
            if (!aplikatu)
            {
                return m;
            }

            bool berria = m == null;
            m ??= new Material(lit) { name = $"M_Munstro_Creep{n}" };
            m.shader = lit;
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", kolorea);
            m.SetTexture("_MainTex", kolorea);
            m.SetTexture("_BumpMap", normala);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", metala);
            m.SetFloat("_Smoothness", iturria.HasProperty("_GlossMapScale") ? iturria.GetFloat("_GlossMapScale") : 1f);
            if (metala != null)
            {
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            m.SetTexture("_OcclusionMap", oklusioa);
            m.SetFloat("_OcclusionStrength", 1f);
            if (oklusioa != null)
            {
                m.EnableKeyword("_OCCLUSIONMAP");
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

        private static void CreepAurrefabrikatua(CreepAldaera a, AnimatorController ac, Material larrua, Dictionary<string, AudioClip> soinuak, Materialak mat,
            bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(a.Aurrefab);
            var ezberdinak = new List<string>();
            if (dagoena == null)
            {
                ezberdinak.Add("ez dago");
            }
            else
            {
                if (dagoena.transform.Find(a.Bertsioa) == null) ezberdinak.Add(a.Bertsioa);
                Animator an0 = dagoena.GetComponentInChildren<Animator>();
                if (an0 == null || an0.runtimeAnimatorController != ac) ezberdinak.Add("Animator");
                Etsaia e = dagoena.GetComponent<Etsaia>();
                if (e == null || !Mathf.Approximately(new SerializedObject(e).FindProperty("_bizitza").floatValue, a.Bizitza)) ezberdinak.Add("bizitza");
                if (dagoena.GetComponentInChildren<SkinnedMeshRenderer>(true)?.sharedMaterial != larrua) ezberdinak.Add("materiala");
            }

            if (ezberdinak.Count == 0)
            {
                egiaztapenak.Add($"Creep zuzena: {a.Aurrefab}");
                return;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "berreraikia")}: {a.Aurrefab} ({string.Join(", ", ezberdinak)})");
            if (!aplikatu)
            {
                return;
            }

            Material odola = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Eclipse/Datuak/Borroka/M_Odola.mat") ?? throw new InvalidOperationException("M_Odola falta da (BorrokaTresna)");
            Material txinpartak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Eclipse/Datuak/Borroka/M_Emp_Txinpartak.mat") ?? throw new InvalidOperationException("M_Emp_Txinpartak falta da");
            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject($"PF_Munstroa_{a.Izena}") { layer = 2 };
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                float altuera = CreepAltuera * a.Eskala;
                NavMeshAgent agentea = erroa.AddComponent<NavMeshAgent>();
                agentea.radius = 0.35f;
                agentea.height = altuera;
                agentea.speed = a.Jarraitu;
                agentea.angularSpeed = 360f;
                agentea.acceleration = 12f;
                agentea.stoppingDistance = 1.4f;
                var kapsula = erroa.AddComponent<CapsuleCollider>();
                kapsula.center = new Vector3(0f, altuera * 0.5f, 0f);
                kapsula.height = altuera;
                kapsula.radius = 0.4f * a.Eskala;
                Etsaia etsaia = erroa.AddComponent<Etsaia>();

                var eredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CreepFbx), aurrebista);
                eredua.name = "Eredua";
                eredua.transform.SetParent(erroa.transform, false);
                foreach (Transform t in eredua.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 2;
                }

                // Eskala eta oinak lurrean: bind-posearen mugatik (metadatua).
                SkinnedMeshRenderer smr = eredua.GetComponentInChildren<SkinnedMeshRenderer>(true);
                smr.sharedMaterials = Enumerable.Repeat(larrua, smr.sharedMaterials.Length).ToArray();
                smr.updateWhenOffscreen = true;
                Bounds b0 = smr.bounds;
                float k = altuera / Mathf.Max(0.01f, b0.size.y);
                eredua.transform.localScale = Vector3.one * k;
                Bounds b1 = smr.bounds;
                eredua.transform.localPosition = new Vector3(0f, -b1.min.y, 0f);

                Animator an = eredua.TryGetComponent(out Animator dagoenAn) ? dagoenAn : eredua.AddComponent<Animator>();
                an.runtimeAnimatorController = ac;
                an.applyRootMotion = false;
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                Dictionary<string, Transform> h = eredua.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                Transform H(string izena) => h.TryGetValue(izena, out Transform t) ? t : throw new InvalidOperationException($"Creep-en hezurra falta da: {izena}");
                float s = a.Eskala;
                BorrokaTresna.Kapsula("Zona_Enborra", H("Torso"), H("Torso").position, H("Neck").position, 0.3f * s, KalteZona.Enborra, etsaia);
                foreach ((string alde, KalteZona beso, KalteZona hanka) in new[] { ("L", KalteZona.BesoEzkerra, KalteZona.HankaEzkerra), ("R", KalteZona.BesoEskuina, KalteZona.HankaEskuina) })
                {
                    BorrokaTresna.Kapsula($"Zona_Arm1.{alde}", H($"Arm1.{alde}"), H($"Arm1.{alde}").position, H($"Arm2.{alde}").position, 0.11f * s, beso, etsaia);
                    BorrokaTresna.Kapsula($"Zona_Arm2.{alde}", H($"Arm2.{alde}"), H($"Arm2.{alde}").position, H($"Hand.{alde}").position, 0.1f * s, beso, etsaia);
                    BorrokaTresna.Kapsula($"Zona_Leg1.{alde}", H($"Leg1.{alde}"), H($"Leg1.{alde}").position, H($"Leg2.{alde}").position, 0.14f * s, hanka, etsaia);
                    BorrokaTresna.Kapsula($"Zona_Leg2.{alde}", H($"Leg2.{alde}"), H($"Leg2.{alde}").position, H($"Leg3.{alde}").position, 0.11f * s, hanka, etsaia);
                }

                Transform burua = H("Head");
                var buruObj = new GameObject("Zona_Burua") { layer = 0 };
                buruObj.transform.SetParent(burua, true);
                buruObj.transform.position = burua.position + (burua.position - H("Neck").position).normalized * 0.12f * s;
                var esfera = buruObj.AddComponent<SphereCollider>();
                esfera.radius = 0.22f * s / buruObj.transform.lossyScale.y;
                esfera.isTrigger = true;
                buruObj.AddComponent<KalteZonaKolisioa>().Konfiguratu(KalteZona.Burua, etsaia);

                ParticleSystem odolPS = BorrokaTresna.Partikulak("Odola", erroa.transform, odola, new Color(0.32f, 0.01f, 0.01f), new Vector2(0.5f, 0.9f),
                    new Vector2(1f, 3.5f), new Vector2(0.03f, 0.09f), 1.6f, 25f, false);
                ParticleSystem txundidura = BorrokaTresna.Partikulak("Txundidura", erroa.transform, txinpartak, new Color(0.55f, 0.95f, 1f), new Vector2(0.08f, 0.2f),
                    new Vector2(0.5f, 2f), new Vector2(0.01f, 0.03f), 0f, 0f, true);
                txundidura.transform.localPosition = new Vector3(0f, altuera * 0.55f, 0f);
                ParticleSystem.MainModule tm = txundidura.main;
                tm.loop = true;
                tm.playOnAwake = true;
                tm.simulationSpace = ParticleSystemSimulationSpace.Local;
                ParticleSystem.EmissionModule te = txundidura.emission;
                te.rateOverTime = 60f;
                te.enabled = false;
                ParticleSystem.ShapeModule tf = txundidura.shape;
                tf.shapeType = ParticleSystemShapeType.Sphere;
                tf.radius = 0.6f * s;
                etsaia.Konfiguratu(an, odolPS, txundidura);

                var so = new SerializedObject(etsaia);
                so.FindProperty("_bizitza").floatValue = a.Bizitza;
                so.FindProperty("_erasoKaltea").floatValue = a.ErasoKaltea;
                so.FindProperty("_jarraituAbiadura").floatValue = a.Jarraitu;
                so.FindProperty("_bilatuAbiadura").floatValue = a.Bilatu;
                so.FindProperty("_txundiTartea").floatValue = a.TxundiTartea;
                so.FindProperty("_ikusDistantzia").floatValue = IkusDistantzia;
                so.ApplyModifiedPropertiesWithoutUndo();

                var iturria = erroa.AddComponent<AudioSource>();
                iturria.playOnAwake = false;
                iturria.spatialBlend = 1f;
                iturria.rolloffMode = AudioRolloffMode.Logarithmic;
                iturria.minDistance = 2.5f;
                iturria.maxDistance = 35f;
                erroa.AddComponent<MunstroSoinuak>().Konfiguratu(etsaia, iturria,
                    new[] { soinuak["Orroa1"], soinuak["Orroa2"] }, new[] { soinuak["Erasoa1"], soinuak["Erasoa2"] },
                    new[] { soinuak["Mina1"], soinuak["Mina2"] }, new[] { soinuak["Heriotza"] });
                erroa.AddComponent<MunstroHarrapakina>().Konfiguratu(etsaia, mat.Zelula, mat.ZelulaSoinua, 8);
                erroa.AddComponent<OdolEfektuak>().Konfiguratu(etsaia, AssetDatabase.LoadAssetAtPath<GameObject>(OdolInpaktua), AssetDatabase.LoadAssetAtPath<GameObject>(OdolHeriotza), a.Eskala);
                new GameObject(a.Bertsioa).transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, a.Aurrefab, out bool gordeta);
                if (!gordeta)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {a.Aurrefab}");
                }

                egiaztapenak.Add($"Creep gordeta: {a.Aurrefab} (eskala {k:0.###}, altuera {altuera:0.00} m, {smr.sharedMesh.triangles.Length / 3} triangelu)");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }
        }
    }
}
