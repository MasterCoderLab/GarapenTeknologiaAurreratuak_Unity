using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: ECLIPSE-ren post-prozesu profila (Resources/Argiztapena/VP_Eclipse.asset): tonemapping ACES, bloom neurritsua (pantailak,
    /// begi distiratsuak, larrialdi-argiak), binieta, kolore-doikuntza hotza eta ale fina. Proiektuaren DefaultVolumeProfile-a eta
    /// URP asset-ak EZ dira ukitzen: runtime-n jokalariaren kamerak bakarrik erabiltzen du (Efektuak.PostProzesua).
    /// Aurrebista / Aplikatu; idenpotentea; marka ECL_POSTPROZESUA_OK/ERROR.
    /// </summary>
    public static class PostProzesuTresna
    {
        private const string Marka = "ECL_POSTPROZESUA";
        private const string Karpeta = "Assets/Resources/Argiztapena";
        internal const string Profila = Karpeta + "/VP_Eclipse.asset";
        private const string Bertsioa = "v2";

        [MenuItem("ECLIPSE/Argiztapena/Post-prozesua: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Argiztapena/Post-prozesua: aplikatu")]
        private static void MenuAplikatu() => Exekutatu(true);

        public static void BatchPostProzesua() => EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var informea = new Informea("PostProzesuTresna", Marka, aplikatu ? "Aplikatu" : "Aurrebista", Profila, "Post-prozesua (A7)");
            try
            {
                var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Profila);
                bool zuzena = p != null && p.name == "VP_Eclipse" && AssetDatabase.GetLabels(p).Contains("ECLIPSE_" + Bertsioa)
                              && p.TryGet(out Tonemapping tm) && tm.mode.value == TonemappingMode.ACES && p.Has<Bloom>() && p.Has<Vignette>() && p.Has<ColorAdjustments>() && p.Has<FilmGrain>();
                if (!zuzena)
                {
                    aldaketak.Add($"Profila {(p == null ? "berria" : "berreraikia")}: {Profila}");
                    if (aplikatu)
                    {
                        AtrezzoPiezak.KarpetaZiurtatu(Karpeta);
                        if (p != null)
                        {
                            AssetDatabase.DeleteAsset(Profila);
                        }

                        p = ScriptableObject.CreateInstance<VolumeProfile>();
                        p.name = "VP_Eclipse";
                        Tonemapping t = p.Add<Tonemapping>(true);
                        t.mode.Override(TonemappingMode.ACES);
                        Bloom b = p.Add<Bloom>(true);
                        b.threshold.Override(1.05f);
                        b.intensity.Override(0.55f);
                        b.scatter.Override(0.62f);
                        b.tint.Override(new Color(1f, 0.93f, 0.85f));
                        Vignette v = p.Add<Vignette>(true);
                        v.intensity.Override(0.25f);
                        v.smoothness.Override(0.45f);
                        v.color.Override(new Color(0.02f, 0.02f, 0.03f));
                        ColorAdjustments c = p.Add<ColorAdjustments>(true);
                        c.postExposure.Override(0.5f);
                        c.contrast.Override(10f);
                        c.saturation.Override(-12f);
                        c.colorFilter.Override(new Color(0.95f, 0.98f, 1f));
                        FilmGrain g = p.Add<FilmGrain>(true);
                        g.type.Override(FilmGrainLookup.Thin1);
                        g.intensity.Override(0.18f);
                        g.response.Override(0.8f);
                        ChromaticAberration ca = p.Add<ChromaticAberration>(true);
                        ca.intensity.Override(0.06f);
                        AssetDatabase.CreateAsset(p, Profila);
                        foreach (VolumeComponent k in p.components)
                        {
                            k.name = k.GetType().Name;
                            AssetDatabase.AddObjectToAsset(k, p);
                        }

                        AssetDatabase.SetLabels(p, new[] { "ECLIPSE_" + Bertsioa });
                        AssetDatabase.SaveAssets();
                    }
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return true;
            }
            catch (Exception salbuespena)
            {
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }
    }
}
