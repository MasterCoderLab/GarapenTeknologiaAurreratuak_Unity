using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11.11: ibilera B aldaera (A/B, Aukerak → IBILERA): AC_Jokalaria-ren kopia (Resources/Jokalaria/AC_Jokalaria_IbileraB) urrats laburragoekin
    /// abiadura berean. "Zutik" (ibili): Idle 0, Walk_Loop ×2 @1,8, Jog @6,4 → 3 m/s-n 154 urrats/min eta 1,17 m-ko urratsak (lehen 113 eta 1,65 m),
    /// irristatzerik gabe (Play-n neurtuta). "Korrika" egoera berria: Jog @4,59, Sprint @9,53 (jatorrizkoak), Abiadura > 4,2 / < 3,8. Zutik-en
    /// irteera-trantsizioak Korrika-n ere. Jatorrizkoa (A) ez da ukitzen. Idenpotentea: iturriaren SHA-256 kopiaren ondoko .txt-an.
    /// Aurrebista / Aplikatu. Marka: ECL_IBILERA_OK / _ERROR.
    /// </summary>
    public static class A11IbileraTresna
    {
        private const string Tresna = "A11IbileraTresna";
        private const string Marka = "ECL_IBILERA";
        private const string Iturria = "Assets/_Eclipse/Datuak/Jokalaria/AC_Jokalaria.controller";
        internal const string Helmuga = "Assets/Resources/Jokalaria/AC_Jokalaria_IbileraB.controller";
        private const string Sinadura = "Assets/Resources/Jokalaria/AC_Jokalaria_IbileraB_iturria.txt";
        private const string Bertsioa = "IbileraB_v1";

        [MenuItem("ECLIPSE/Jokalaria/Ibilera B (A/B): aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Jokalaria/Ibilera B (A/B): aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static string Editorean(bool aplikatu) => Exekutatu(aplikatu) ? $"{Marka}_OK" : $"{Marka}_ERROR";

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Helmuga, "Ibilera B aldaera (A11.11)");
            try
            {
                string hash = Bertsioa + ":" + BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(Iturria))).Replace("-", string.Empty).Substring(0, 16);
                if (File.Exists(Sinadura) && File.ReadAllText(Sinadura).Trim() == hash && AssetDatabase.LoadAssetAtPath<AnimatorController>(Helmuga) != null)
                {
                    informea.AmaituOndo("0 aldaketa (eguneratuta)");
                    return true;
                }

                aldaketak.Add($"Kontrolagailua {(AssetDatabase.LoadAssetAtPath<AnimatorController>(Helmuga) == null ? "berria" : "eguneratua")}: {Helmuga} ({hash})");
                if (aplikatu)
                {
                    AtrezzoPiezak.KarpetaZiurtatu(Path.GetDirectoryName(Helmuga).Replace('\\', '/'));
                    if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Helmuga) != null)
                    {
                        AssetDatabase.DeleteAsset(Helmuga);
                    }

                    if (!AssetDatabase.CopyAsset(Iturria, Helmuga))
                    {
                        throw new IOException($"Ezin kopiatu {Iturria}");
                    }

                    var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Helmuga);
                    AnimatorStateMachine sm = ac.layers[0].stateMachine;
                    AnimatorState zutik = sm.states.First(x => x.state.name == "Zutik").state;
                    var bt = (BlendTree)zutik.motion;
                    ChildMotion[] c = bt.children;
                    Motion jog = null, sprint = null;
                    for (int i = 0; i < c.Length; i++)
                    {
                        string n = c[i].motion != null ? c[i].motion.name : string.Empty;
                        if (n == "Walk_Loop")
                        {
                            c[i].timeScale = 2f;
                            c[i].threshold = 1.8f;
                        }
                        else if (n == "Jog_Fwd_Loop")
                        {
                            c[i].threshold = 6.4f;
                            jog = c[i].motion;
                        }
                        else if (n == "Sprint_Loop")
                        {
                            c[i].threshold = 9.4f;
                            sprint = c[i].motion;
                        }
                    }

                    bt.children = c;
                    AnimatorState korrika = ac.CreateBlendTreeInController("Korrika", out BlendTree bk, 0);
                    bk.blendParameter = bt.blendParameter;
                    bk.blendType = BlendTreeType.Simple1D;
                    bk.useAutomaticThresholds = false;
                    bk.AddChild(jog, 4.59f);
                    bk.AddChild(sprint, 9.53f);
                    korrika.writeDefaultValues = zutik.writeDefaultValues;
                    AnimatorStateTransition igo = zutik.AddTransition(korrika);
                    igo.hasExitTime = false;
                    igo.duration = 0.2f;
                    igo.AddCondition(AnimatorConditionMode.Greater, 4.2f, bt.blendParameter);
                    AnimatorStateTransition jaitsi = korrika.AddTransition(zutik);
                    jaitsi.hasExitTime = false;
                    jaitsi.duration = 0.25f;
                    jaitsi.AddCondition(AnimatorConditionMode.Less, 3.8f, bt.blendParameter);
                    foreach (AnimatorStateTransition t in zutik.transitions.Where(t => t.destinationState != korrika).ToArray())
                    {
                        AnimatorStateTransition k = t.destinationStateMachine != null ? korrika.AddTransition(t.destinationStateMachine) : korrika.AddTransition(t.destinationState);
                        k.hasExitTime = t.hasExitTime;
                        k.exitTime = t.exitTime;
                        k.duration = t.duration;
                        k.offset = t.offset;
                        k.interruptionSource = t.interruptionSource;
                        foreach (AnimatorCondition cond in t.conditions)
                        {
                            k.AddCondition(cond.mode, cond.threshold, cond.parameter);
                        }

                        aldaketak.Add($"Trantsizioa kopiatuta: Korrika → {(t.destinationState != null ? t.destinationState.name : "?")}");
                    }

                    EditorUtility.SetDirty(bt);
                    EditorUtility.SetDirty(ac);
                    File.WriteAllText(Sinadura, hash + "\n");
                    AssetDatabase.ImportAsset(Sinadura);
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return true;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }
    }
}
