using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Narratiba;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A14.5: LANA (irakasle fikziozkoa, Datu-baseak; parodia, ez dagokio inongo pertsona errealari) eta bi azterketa-terminalak.
    /// - Itxurak (NpcItxura "Lana" eta "Lana_Infektatua"): Rocketbox Medical_Female_03 (MIT) aldaerak, gorputzaren materiala ordezkatuta
    ///   (jaka urdin-petrolioa, "LANA · DATU-BASEAK"; a145_lana_testurak.py) eta bertsio infektatua (A12-ko kalte-eredua).
    /// - AC_Lana: besoak gurutzatuta (Idle_FoldArms_Loop), hitz egin, haserre (ezetz) eta eraldaketa (buruko mina → ezetz → zonbia).
    /// - PF_Npc_Lana: UAL manikia (itxura runtime-n), NpcElkarrizketa eta IrakasleEtsaia (infektatu etsaia, 300 bizitza, kargatzean berreskuratu).
    /// - PF_Azterketa_Java (M1) eta PF_Azterketa_DB (M2): XANI-ren terminalaren malla eta materialak, AzterketaTerminala osagaiarekin.
    /// NarratibaTresna-ren ondoren exekutatu (elkarrizketak) eta NarratibaMisioTresna-ren aurretik (aurrefabrikatuak). Aurrebista lehenetsita;
    /// aplikatu idenpotentea (sinadurak). Txostena docs/qa/tresnak. Marka: ECL_LANATRESNA_OK / _ERROR.
    /// </summary>
    public static class LanaTresna
    {
        private const string Tresna = "LanaTresna";
        private const string Marka = "ECL_LANATRESNA";
        public const string Bertsioa = "A14.5-v1";
        public const string DatuKarpeta = "Assets/_Eclipse/Datuak/Lana";
        private const string MaterialKarpeta = DatuKarpeta + "/Materialak";
        private const string TesturaKarpeta = "Assets/_Eclipse/Datuak/Pertsonaiak/Lana/Testurak";
        public const string AzterketaKarpeta = "Assets/_Eclipse/Datuak/Azterketak";
        public const string NpcAurrefab = DatuKarpeta + "/PF_Npc_Lana.prefab";
        public const string JavaTerminala = AzterketaKarpeta + "/PF_Azterketa_Java.prefab";
        public const string DbTerminala = AzterketaKarpeta + "/PF_Azterketa_DB.prefab";
        private const string Kontrolagailua = DatuKarpeta + "/AC_Lana.controller";

        public const string EtsaiBandera = "lana_etsai";
        public const string GaraipenBandera = "lana_garaituta";
        public const string LagunBandera = "lana_lagun";
        public const string DbEginda = "db_azterketa_eginda";
        public const string JavaEginda = "java_azterketa_eginda";

        /// <summary>Java azterketa: Iruzkieta pozik (kodea_ezagutzen) edo garaituta.</summary>
        public static readonly string[] JavaBaldintzak = { "kodea_ezagutzen", "irakaslea_garaituta" };
        public const string JavaBlokeatuta = "Lehenik, Iruzkieta irakaslea";

        /// <summary>DB gorabehera: LANA lagun edo garaituta (eraldatuta dagoen bitartean, blokeatuta).</summary>
        public static readonly string[] DbBaldintzak = { LagunBandera, GaraipenBandera };
        public const string DbBlokeatuta = "Lehenik, LANA irakaslea";

        private static string TerminalSinadura(string gakoa, string[] baldintzak, string eginda, string blokeatuta) =>
            $"{Bertsioa}|{gakoa}|{string.Join(",", baldintzak)}|{eginda}|{blokeatuta}";

        [MenuItem("ECLIPSE/Narratiba/LANA eta azterketak: aurrebista")]
        private static void MenuAurrebista() => Debug.Log(Editorean(false));

        [MenuItem("ECLIPSE/Narratiba/LANA eta azterketak: aplikatu")]
        private static void MenuAplikatu() => Debug.Log(Editorean(true));

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", DatuKarpeta, "LANA eta azterketa-terminalak (A14.5)");
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Play modutik kanpo exekutatu");
                }

                if (aplikatu)
                {
                    foreach (string k in new[] { DatuKarpeta, MaterialKarpeta, AzterketaKarpeta })
                    {
                        AtrezzoPiezak.KarpetaZiurtatu(k);
                    }
                }

                Texture2D jaka = XaniTresna.Testura($"{TesturaKarpeta}/lana_body_color.jpg", aplikatu, aldaketak, egiaztapenak);
                Texture2D jakaInf = XaniTresna.Testura($"{TesturaKarpeta}/lana_body_infektatua_color.jpg", aplikatu, aldaketak, egiaztapenak);
                Material m = XaniTresna.Kopia("M_RB_Lana_body", XaniTresna.JatorrizkoMateriala("PF_RB_Medical_Female_03"), jaka, aplikatu, aldaketak, egiaztapenak, MaterialKarpeta);
                Material mInf = XaniTresna.Kopia("M_RB_Lana_body_Infektatua", XaniTresna.JatorrizkoMateriala("PF_RB_Medical_Female_03_Infektatua"), jakaInf, aplikatu,
                    aldaketak, egiaztapenak, MaterialKarpeta);
                Itxurak(m, mInf, aplikatu, aldaketak, egiaztapenak);
                AnimatorController ac = Kontrolagailua_(aplikatu, aldaketak, egiaztapenak);
                ElkarrizketaDatuak Elk(string id) => AssetDatabase.LoadAssetAtPath<ElkarrizketaDatuak>($"{NarratibaTresna.Karpeta}/EL_{id}.asset")
                                                     ?? throw new FileNotFoundException($"EL_{id} (NarratibaTresna lehenengo)");
                XaniTresna.Aurrefab(NpcAurrefab, $"{Bertsioa}|npc|{AssetDatabase.GetAssetPath(ac)}|{EtsaiBandera}|{GaraipenBandera}", aplikatu, aldaketak, egiaztapenak,
                    eszena => Npc(ac, Elk("lana_m2"), Elk("lana_2"), eszena));
                // Bi azterketak irakaslearen topaketaren ONDOREN: lagun edo garaituta (eraldatuta dagoen bitartean, ez). Sinadurak konfigurazioa barne hartzen du.
                XaniTresna.Aurrefab(JavaTerminala, TerminalSinadura("java", JavaBaldintzak, JavaEginda, JavaBlokeatuta), aplikatu, aldaketak, egiaztapenak,
                    eszena => Terminala("PF_Azterketa_Java", "<color=#FFD27A>azterketa_finala.java</color>\n<size=58%><color=#9FB4C0>2AG3 · JAVA AZTERKETA</color></size>",
                        Elk("java_azterketa"), "Java azterketa finala", JavaBaldintzak, JavaEginda, JavaBlokeatuta, eszena));
                XaniTresna.Aurrefab(DbTerminala, TerminalSinadura("db", DbBaldintzak, DbEginda, DbBlokeatuta), aplikatu, aldaketak, egiaztapenak,
                    eszena => Terminala("PF_Azterketa_DB", "<color=#FFD27A>eclipse_db · #2711</color>\n<size=58%><color=#9FB4C0>DATU-BASEAK · LANA</color></size>",
                        Elk("db_azterketa"), "Datu-basearen gorabehera #2711", DbBaldintzak, DbEginda, DbBlokeatuta, eszena));
                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak);
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }

        /// <summary>LANA-ren itxurak: Medical_Female_03 aldaerak (normala eta infektatua), gorputzaren materiala (0. slota: f154_body) ordezkatuta.</summary>
        private static void Itxurak(Material m, Material mInf, bool aplikatu, List<string> a, List<string> e)
        {
            foreach ((string iturria, string helburua, Material mat) in new[]
                     {
                         ("PF_RB_Medical_Female_03", "PF_RB_Lana", m), ("PF_RB_Medical_Female_03_Infektatua", "PF_RB_Lana_Infektatua", mInf),
                     })
            {
                string bidea = $"{XaniTresna.ItxuraKarpeta}/{helburua}.prefab";
                XaniTresna.Aurrefab(bidea, $"{Bertsioa}|{iturria}|{AssetDatabase.GetAssetPath(mat)}", aplikatu, a, e, eszena =>
                {
                    GameObject jatorria = AssetDatabase.LoadAssetAtPath<GameObject>($"{XaniTresna.ItxuraKarpeta}/{iturria}.prefab") ?? throw new FileNotFoundException(iturria);
                    var o = (GameObject)PrefabUtility.InstantiatePrefab(jatorria, eszena);
                    o.name = helburua;
                    SkinnedMeshRenderer r = o.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .First(s => s.sharedMaterials.Length > 0 && s.sharedMaterials[0] != null && s.sharedMaterials[0].name.Contains("f154_body"));
                    Material[] materialak = r.sharedMaterials;
                    materialak[0] = mat;
                    r.sharedMaterials = materialak;
                    return o;
                });
            }
        }

        private static AnimatorController Kontrolagailua_(bool aplikatu, List<string> a, List<string> e)
        {
            var def = new AnimKontrolDef
            {
                Parametroak = new[]
                {
                    ("Abiadura", AnimatorControllerParameterType.Float), ("HitzEgiten", AnimatorControllerParameterType.Bool),
                    ("Haserre", AnimatorControllerParameterType.Bool), ("Eraldatu", AnimatorControllerParameterType.Trigger),
                },
                Geruzak = new[]
                {
                    new AnimGeruzaDef
                    {
                        Izena = "Oinarria", Lehenetsia = "Mugimendua",
                        Egoerak = new[]
                        {
                            // Zain: besoak gurutzatuta (irakasle haserretua, bere kontsolaren ondoan).
                            new AnimEgoeraDef
                            {
                                Izena = "Mugimendua", Parametroa = "Abiadura", Kokapena = new Vector3(300f, 0f),
                                Umeak = new[] { new AnimUmeDef { Klipa = "Idle_FoldArms_Loop", Atalasea = 0f }, new AnimUmeDef { Klipa = "Walk_Formal_Loop", Atalasea = 1.15f } },
                            },
                            new AnimEgoeraDef { Izena = "Hitz", Klipa = "Idle_Talking_Loop", Abiadura = 1.2f, Kokapena = new Vector3(560f, 60f) },
                            new AnimEgoeraDef { Izena = "Hitz_Haserre", Klipa = "Idle_No_Loop", Abiadura = 1.35f, Kokapena = new Vector3(560f, 180f) },
                            // Eraldaketa (IrakasleEtsaia, "Eraldatu"): buruko mina → ezetz → zonbi-jarrera (≈ 2,2 s).
                            new AnimEgoeraDef { Izena = "Eraldatu_Mina", Klipa = "Hit_Head", Abiadura = 0.8f, Kokapena = new Vector3(820f, -60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Ezetz", Klipa = "Idle_No_Loop", Abiadura = 1.7f, Kokapena = new Vector3(820f, 60f) },
                            new AnimEgoeraDef { Izena = "Eraldatu_Zain", Klipa = "Zombie_Idle_Loop", Kokapena = new Vector3(820f, 180f) },
                        },
                        Trantsizioak = new[]
                        {
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.25f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hitz_Haserre", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.If, 0f), ("Haserre", AnimatorConditionMode.If, 0f) }, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Hitz", Nora = "Mugimendua", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = "Hitz_Haserre", Nora = "Mugimendua", Baldintzak = new[] { ("HitzEgiten", AnimatorConditionMode.IfNot, 0f) }, Iraupena = 0.35f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Eraldatu_Mina", Baldintzak = new[] { ("Eraldatu", AnimatorConditionMode.If, 0f) }, Iraupena = 0.12f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Mina", Nora = "Eraldatu_Ezetz", Irteera = 0.9f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = "Eraldatu_Ezetz", Nora = "Eraldatu_Zain", Irteera = 0.75f, Iraupena = 0.25f },
                        },
                    },
                },
            };
            Dictionary<string, AnimationClip> klipak = JokalariBisualTresna.UalKlipak();
            if (AnimatorEraikitzailea.Egiaztatu(Kontrolagailua, def, k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController ac))
            {
                a.Add($"Animator Controller: {Kontrolagailua}");
            }
            else
            {
                e.Add($"{Kontrolagailua}: zuzena");
            }

            return ac;
        }

        private static GameObject Npc(AnimatorController ac, ElkarrizketaDatuak elk, ElkarrizketaDatuak ondorengoa, Scene eszena)
        {
            GameObject erroa = XaniTresna.Hutsa("LANA", eszena);
            var kapsula = erroa.AddComponent<CapsuleCollider>();
            kapsula.center = new Vector3(0f, 0.9f, 0f);
            kapsula.height = 1.8f;
            kapsula.radius = 0.3f;
            var eredua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JokalariBisualTresna.Ual), eszena);
            eredua.name = "Eredua";
            eredua.transform.SetParent(erroa.transform, false);
            eredua.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animator an = eredua.GetComponent<Animator>() ?? eredua.AddComponent<Animator>();
            an.avatar = AssetDatabase.LoadAllAssetsAtPath(JokalariBisualTresna.Ual).OfType<Avatar>().First();
            an.runtimeAnimatorController = ac;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            // Manikiaren materiala ez da ikusten: NpcItxura-k "Lana" itxura jartzen du misioa kargatzean.
            Material kontsola = AssetDatabase.LoadAssetAtPath<Material>($"{XaniTresna.MaterialKarpeta}/M_Xani_Kontsola.mat") ?? throw new FileNotFoundException("M_Xani_Kontsola (XaniTresna)");
            foreach (Renderer r in eredua.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(kontsola, r.sharedMaterials.Length).ToArray();
            }

            Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
            var npc = erroa.AddComponent<NpcElkarrizketa>();
            npc.Konfiguratu(elk, "LANA", burua, 2.4f, EtsaiBandera, ondorengoa, LagunBandera);
            // Infektatu etsaia (familia infektatua, LANA-ren itxura infektatua), 300 bizitza (Iruzkieta 360); saririk ez.
            var eraldaketa = erroa.AddComponent<IrakasleEtsaia>();
            eraldaketa.Konfiguratu(null, null, 300f, EtsaiBandera);
            eraldaketa.EtsaiaKonfiguratu(IrakasleEtsaia.InfektatuBidea, GaraipenBandera, "Lana_Eraldatua");
            eraldaketa.BerreskuratzeaGaitu(true);
            return erroa;
        }

        private static GameObject Terminala(string izena, string pantailaTestua, ElkarrizketaDatuak elk, string etiketa, string[] baldintzak, string eginda, string blokeatuta, Scene eszena)
        {
            Mesh kontsola = AssetDatabase.LoadAssetAtPath<Mesh>($"{XaniTresna.MallaKarpeta}/SM_Xani_Terminala.asset") ?? throw new FileNotFoundException("SM_Xani_Terminala (XaniTresna)");
            Mesh pantaila = AssetDatabase.LoadAssetAtPath<Mesh>($"{XaniTresna.MallaKarpeta}/SM_Xani_Terminala_Pantaila.asset") ?? throw new FileNotFoundException("SM_Xani_Terminala_Pantaila");
            Material mk = AssetDatabase.LoadAssetAtPath<Material>($"{XaniTresna.MaterialKarpeta}/M_Xani_Kontsola.mat") ?? throw new FileNotFoundException("M_Xani_Kontsola");
            Material mp = AssetDatabase.LoadAssetAtPath<Material>($"{XaniTresna.MaterialKarpeta}/M_Xani_Pantaila.mat") ?? throw new FileNotFoundException("M_Xani_Pantaila");
            GameObject erroa = XaniTresna.Hutsa(izena, eszena);
            XaniTresna.Pieza("Gorputza", erroa.transform, kontsola, new[] { mk }, eszena);
            GameObject p = XaniTresna.Pieza("Pantaila", erroa.transform, pantaila, new[] { mp }, eszena);
            var kolisioa = erroa.AddComponent<BoxCollider>();
            kolisioa.center = new Vector3(0f, 0.72f, -0.02f);
            kolisioa.size = new Vector3(0.68f, 1.46f, 0.5f);
            var oztopoa = erroa.AddComponent<NavMeshObstacle>();
            oztopoa.shape = NavMeshObstacleShape.Box;
            oztopoa.center = kolisioa.center;
            oztopoa.size = kolisioa.size;
            oztopoa.carving = true;
            oztopoa.carveOnlyStationary = true;
            TMP_FontAsset letra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(XaniTresna.LetraBidea);
            var t = new GameObject("Testua");
            t.transform.SetParent(erroa.transform, false);
            t.transform.localPosition = new Vector3(0f, 1.25f, -0.055f);
            t.transform.localRotation = Quaternion.Euler(12f, 180f, 0f);
            var tmp = t.AddComponent<TextMeshPro>();
            if (letra != null)
            {
                tmp.font = letra;
            }

            tmp.text = pantailaTestua;
            tmp.fontSize = 0.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.44f, 0.28f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            erroa.AddComponent<AzterketaTerminala>().Konfiguratu(elk, p.GetComponent<MeshRenderer>(), etiketa, baldintzak, eginda, blokeatuta);
            return erroa;
        }
    }
}
