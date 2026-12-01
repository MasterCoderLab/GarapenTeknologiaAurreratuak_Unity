using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12.3: etsai-familien aktiboak: Animator Controller-ak (Resources/Borroka/AC_Etsaia_&lt;Familia&gt;, AC_Etsaia_Proba-ren parametro berak) eta
    /// PF_Etsaia_Proba-ren aurrefabrikatu-aldaerak (Resources/Borroka/PF_Etsaia_&lt;Familia&gt;) EtsaiFamiliaOsagaia-rekin.
    /// - Infektatua: Zombie_Idle / Zombie_Walk (1,1 m/s naturala; 1,9 m/s-an 1,7×), Zombie_Scratch abiadura 1 (kolpea 0,6 s), Hit_Knockback, Death01.
    /// - Azkarra: Zombie_Idle / Walk / Jog (4,59) / Sprint (9,53), Zombie_Scratch abiadura 2 (kolpea 0,3 s), Hit_Chest, Death01.
    /// Aurrebista lehenetsia; idenpotentea (AnimatorEraikitzailea-ren sinadura); informea docs/qa/tresnak-en; marka ECL_ETSAIFAMILIA_OK.
    /// </summary>
    public static class EtsaiFamiliaTresna
    {
        private const string Tresna = "EtsaiFamiliaTresna";
        private const string Marka = "ECL_ETSAIFAMILIA";
        private const string Karpeta = "Assets/Resources/Borroka";
        private const string Oinarria = Karpeta + "/PF_Etsaia_Proba.prefab";

        private static readonly (string Izena, AnimatorControllerParameterType Mota)[] Parametroak =
        {
            ("Abiadura", AnimatorControllerParameterType.Float),
            ("Eraso", AnimatorControllerParameterType.Trigger),
            ("Kaltea", AnimatorControllerParameterType.Trigger),
            ("Hilda", AnimatorControllerParameterType.Bool),
        };

        private static (string, AnimatorConditionMode, float)[] B(string p, bool b) =>
            new[] { (p, b ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f) };

        private static (string, AnimatorConditionMode, float)[] T(string p) => new[] { (p, AnimatorConditionMode.If, 0f) };

        internal static AnimKontrolDef Definizioa(EtsaiFamilia f)
        {
            bool azkarra = f == EtsaiFamilia.Azkarra;
            bool ustela = f == EtsaiFamilia.SoldaduUstela;
            // A14.2: XANI: aizkora (Sword_Attack 0,72: beherakoa n 0,30 → 0,64 s, aizkora goian abisu gisa); kolpe-erreakzio laburra.
            bool xani = f == EtsaiFamilia.Xani;
            AnimUmeDef[] mugimendua = ustela
                ? new[]
                {
                    // Soldadu ustela: urrats astuna (Walk 0,975 m/s naturala; 2,6 m/s-an 1,6×, pauso luzeagoak gabe).
                    new AnimUmeDef { Klipa = "Idle_Loop", Atalasea = 0f },
                    new AnimUmeDef { Klipa = "Walk_Loop", Atalasea = 0.975f },
                    new AnimUmeDef { Klipa = "Walk_Loop", Atalasea = 2.6f, Denbora = 1.6f },
                }
                : azkarra
                ? new[]
                {
                    new AnimUmeDef { Klipa = "Zombie_Idle_Loop", Atalasea = 0f },
                    new AnimUmeDef { Klipa = "Walk_Loop", Atalasea = 0.975f },
                    new AnimUmeDef { Klipa = "Jog_Fwd_Loop", Atalasea = 4.59f },
                    new AnimUmeDef { Klipa = "Sprint_Loop", Atalasea = 9.53f },
                }
                : new[]
                {
                    new AnimUmeDef { Klipa = "Zombie_Idle_Loop", Atalasea = 0f },
                    new AnimUmeDef { Klipa = "Zombie_Walk_Fwd_Loop", Atalasea = 1.1f },
                    new AnimUmeDef { Klipa = "Zombie_Walk_Fwd_Loop", Atalasea = 1.9f, Denbora = 1.7f },
                };
            return new AnimKontrolDef
            {
                Parametroak = Parametroak,
                Geruzak = new[]
                {
                    new AnimGeruzaDef
                    {
                        Izena = "Oinarria", Lehenetsia = "Mugimendua",
                        Egoerak = new[]
                        {
                            new AnimEgoeraDef { Izena = "Mugimendua", Parametroa = "Abiadura", OinIK = true, Kokapena = new Vector3(300f, 0f), Umeak = mugimendua },
                            // Soldadu ustela: Sword_Attack (goitik beherako kolpea, fusilarekin kulata-kolpe gisa): beherakoa n 0,30 → 0,84 abiaduran 0,55 s.
                            new AnimEgoeraDef { Izena = "Eraso", Klipa = ustela || xani ? "Sword_Attack" : "Zombie_Scratch", Abiadura = xani ? 0.72f : ustela ? 0.84f : azkarra ? 2f : 1f, Kokapena = new Vector3(560f, 0f) },
                            new AnimEgoeraDef { Izena = "Kaltea", Klipa = azkarra || ustela || xani ? "Hit_Chest" : "Hit_Knockback", Kokapena = new Vector3(560f, 120f) },
                            new AnimEgoeraDef { Izena = "Hil", Klipa = "Death01", Kokapena = new Vector3(300f, 240f) },
                        },
                        Trantsizioak = new[]
                        {
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Eraso", Baldintzak = T("Eraso"), Iraupena = 0.1f },
                            // Zombie_Scratch-en bigarren atzaparkada (n 0,67) ez da logikan kontatzen: lehenago irten (n 0,75).
                            new AnimTrantsizioDef { Nondik = "Eraso", Nora = "Mugimendua", Irteera = ustela || xani ? 0.62f : 0.75f, Iraupena = 0.2f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Kaltea", Baldintzak = T("Kaltea"), Iraupena = 0.05f },
                            new AnimTrantsizioDef { Nondik = "Kaltea", Nora = "Mugimendua", Irteera = 0.85f, Iraupena = 0.15f },
                            new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hil", Baldintzak = B("Hilda", true), Iraupena = 0.1f },
                        },
                    },
                },
            };
        }

        /// <summary>
        /// A12.9: "Esperimentua 004" nagusiaren Animator-a: kodeak gidatzen du (CrossFade, Esperimentua004), trantsiziorik gabe Hil izan ezik.
        /// Klipak (UAL1/UAL2, CC0): Zombie_* (mugimendua), Zombie_Scratch (atzaparkada arina), Sword_Attack (kolpe astuna, aurreikuspen luzea),
        /// Idle_Shield_Loop (oldarraren prestaketa: makurtuta), Sprint_Loop (oldarra), NinjaJump_* (jauzia), Idle_Shield_Break (orroa, mantso),
        /// Hit_Knockback + LayToIdle (lurrera erori eta altxatu: txundidura luzea), Hit_Chest (dardara laburra), Death01 (heriotza).
        /// </summary>
        internal static AnimKontrolDef NagusiDefinizioa() => new AnimKontrolDef
        {
            Parametroak = Parametroak,
            Geruzak = new[]
            {
                new AnimGeruzaDef
                {
                    Izena = "Oinarria", Lehenetsia = "Mugimendua",
                    Egoerak = new[]
                    {
                        new AnimEgoeraDef
                        {
                            Izena = "Mugimendua", Parametroa = "Abiadura", OinIK = true, Kokapena = new Vector3(300f, 0f),
                            Umeak = new[]
                            {
                                new AnimUmeDef { Klipa = "Zombie_Idle_Loop", Atalasea = 0f },
                                new AnimUmeDef { Klipa = "Zombie_Walk_Fwd_Loop", Atalasea = 1.1f },
                                new AnimUmeDef { Klipa = "Zombie_Walk_Fwd_Loop", Atalasea = 2.6f, Denbora = 2.2f },
                            },
                        },
                        new AnimEgoeraDef { Izena = "Atzaparka", Klipa = "Zombie_Scratch", Abiadura = 1.1f, Kokapena = new Vector3(560f, -120f) },
                        new AnimEgoeraDef { Izena = "KolpeAstuna", Klipa = "Sword_Attack", Abiadura = 0.42f, Kokapena = new Vector3(560f, 0f) },
                        new AnimEgoeraDef { Izena = "OldarPrest", Klipa = "Idle_Shield_Loop", Kokapena = new Vector3(560f, 120f) },
                        new AnimEgoeraDef { Izena = "Oldarra", Klipa = "Sprint_Loop", Abiadura = 1.2f, Kokapena = new Vector3(560f, 240f) },
                        new AnimEgoeraDef { Izena = "JauziHasi", Klipa = "NinjaJump_Start", Kokapena = new Vector3(820f, -120f) },
                        new AnimEgoeraDef { Izena = "JauziAirean", Klipa = "NinjaJump_Idle_Loop", Kokapena = new Vector3(820f, 0f) },
                        new AnimEgoeraDef { Izena = "JauziLurra", Klipa = "NinjaJump_Land", Kokapena = new Vector3(820f, 120f) },
                        new AnimEgoeraDef { Izena = "Orroa", Klipa = "Idle_Shield_Break", Abiadura = 0.55f, Kokapena = new Vector3(820f, 240f) },
                        new AnimEgoeraDef { Izena = "Erori", Klipa = "Hit_Knockback", Kokapena = new Vector3(1080f, -120f) },
                        new AnimEgoeraDef { Izena = "Altxatu", Klipa = "LayToIdle", Abiadura = 1.5f, Kokapena = new Vector3(1080f, 0f) },
                        new AnimEgoeraDef { Izena = "Kolpatua", Klipa = "Hit_Chest", Kokapena = new Vector3(1080f, 120f) },
                        new AnimEgoeraDef { Izena = "Hil", Klipa = "Death01", Abiadura = 0.7f, Kokapena = new Vector3(300f, 240f) },
                    },
                    Trantsizioak = new[]
                    {
                        new AnimTrantsizioDef { Nondik = AnimatorEraikitzailea.Any, Nora = "Hil", Baldintzak = B("Hilda", true), Iraupena = 0.2f },
                    },
                },
            },
        };

        [MenuItem("ECLIPSE/Borroka/Etsai-familiak: aurrebista")]
        private static void MenuAurrebista() => Editorean(false);

        [MenuItem("ECLIPSE/Borroka/Etsai-familiak: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Etsai-familien Animator-ak eta aurrefabrikatu-aldaerak sortu edo eguneratu?", "Aplikatu", "Utzi"))
            {
                Editorean(true);
            }
        }

        /// <summary>PF_Etsaia_&lt;Familia&gt;[_Aurreratua]: PF_Etsaia_Proba-ren aldaera, EtsaiFamiliaOsagaia-rekin (familia eta etapa).</summary>
        private static void FamiliaAurrefab(EtsaiFamilia f, bool aurreratua, GameObject oinarria, bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            string izena = $"PF_Etsaia_{f}{(aurreratua ? "_Aurreratua" : string.Empty)}";
            string pf = $"{Karpeta}/{izena}.prefab";
            GameObject dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(pf);
            EtsaiFamiliaOsagaia o = dagoena != null ? dagoena.GetComponent<EtsaiFamiliaOsagaia>() : null;
            bool zuzena = o != null && o.Familia == f && o.Aurreratua == aurreratua && PrefabUtility.GetCorrespondingObjectFromSource(dagoena) == oinarria;
            if (zuzena)
            {
                egiaztapenak.Add($"{pf} zuzena (PF_Etsaia_Proba-ren aldaera, {f}{(aurreratua ? ", aurreratua" : string.Empty)})");
                return;
            }

            aldaketak.Add($"Aurrefabrikatu-aldaera {(dagoena == null ? "berria" : "eguneratua")}: {pf} ({f}{(aurreratua ? ", aurreratua" : string.Empty)})");
            if (!aplikatu)
            {
                return;
            }

            var instantzia = (GameObject)PrefabUtility.InstantiatePrefab(oinarria);
            try
            {
                instantzia.name = izena;
                var osagaia = instantzia.GetComponent<EtsaiFamiliaOsagaia>() ?? instantzia.AddComponent<EtsaiFamiliaOsagaia>();
                var so = new SerializedObject(osagaia);
                so.FindProperty("_familia").enumValueIndex = (int)f;
                so.FindProperty("_aurreratua").boolValue = aurreratua;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(instantzia, pf);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instantzia);
            }
        }

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Karpeta, "Etsai-familiak (A12.3)");
            try
            {
                Dictionary<string, AnimationClip> klipak = JokalariBisualTresna.UalKlipak();
                GameObject oinarria = AssetDatabase.LoadAssetAtPath<GameObject>(Oinarria) ?? throw new InvalidOperationException($"Ez dago {Oinarria}");
                foreach (EtsaiFamilia f in new[] { EtsaiFamilia.Infektatua, EtsaiFamilia.Azkarra, EtsaiFamilia.SoldaduUstela, EtsaiFamilia.Xani })
                {
                    string ac = $"{Karpeta}/AC_Etsaia_{f}.controller";
                    if (AnimatorEraikitzailea.Egiaztatu(ac, Definizioa(f), k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController _))
                    {
                        aldaketak.Add($"Animator Controller: {ac}");
                    }
                    else
                    {
                        egiaztapenak.Add($"{ac} zuzena");
                    }

                    FamiliaAurrefab(f, false, oinarria, aplikatu, aldaketak, egiaztapenak);
                }

                // A12.12: infekzio aurreratuko aldaerak (familia eta profil berak; itxura eta jarrera aurreratuak). M2-n eta M3-n.
                foreach (EtsaiFamilia f in new[] { EtsaiFamilia.Infektatua, EtsaiFamilia.Azkarra })
                {
                    FamiliaAurrefab(f, true, oinarria, aplikatu, aldaketak, egiaztapenak);
                }

                string nac = $"{Karpeta}/AC_Nagusia_004.controller";
                if (AnimatorEraikitzailea.Egiaztatu(nac, NagusiDefinizioa(), k => klipak.TryGetValue(k, out AnimationClip c) ? c : null, aplikatu, out AnimatorController _))
                {
                    aldaketak.Add($"Animator Controller: {nac} (Esperimentua 004)");
                }
                else
                {
                    egiaztapenak.Add($"{nac} zuzena");
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak.Concat(egiaztapenak));
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }
    }
}
