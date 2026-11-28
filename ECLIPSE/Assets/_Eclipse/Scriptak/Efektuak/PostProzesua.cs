using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Eclipse.Efektuak
{
    /// <summary>
    /// A7: ECLIPSE-ren post-prozesua jokalariaren kameran bakarrik (proiektuaren URP ezarpen globalak ukitu gabe): bolumen global bat
    /// Resources/Argiztapena/VP_Eclipse profilarekin (tonemapping ACES, bloom, binieta, kolore-doikuntza, ale fina) eta kameraren
    /// renderPostProcessing. -eclipsePostProzesuGabe argumentuarekin ez da aplikatzen (konparazioetarako).
    /// </summary>
    public static class PostProzesua
    {
        public const string ProfilBidea = "Argiztapena/VP_Eclipse";
        private const string BolumenIzena = "ECLIPSE_PostProzesua";

        public static bool Desgaituta => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-eclipsePostProzesuGabe") >= 0;

        /// <summary>Kamerari post-prozesua; bolumena behin bakarrik sortzen da eszenako. True: aplikatuta.</summary>
        public static bool Aplikatu(Camera kamera)
        {
            if (kamera == null || Desgaituta)
            {
                return false;
            }

            var profila = Resources.Load<VolumeProfile>(ProfilBidea);
            if (profila == null)
            {
                return false;
            }

            UniversalAdditionalCameraData datuak = kamera.GetUniversalAdditionalCameraData();
            datuak.renderPostProcessing = true;
            datuak.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (GameObject.Find(BolumenIzena) == null)
            {
                var o = new GameObject(BolumenIzena);
                var bolumena = o.AddComponent<Volume>();
                bolumena.isGlobal = true;
                bolumena.priority = 10f;
                bolumena.sharedProfile = profila;
            }

            DistiraEguneratu();
            return true;
        }

        private const string DistiraIzena = "ECLIPSE_Distira";

        /// <summary>
        /// A9: jokalariaren distira (JokoAukerak.Distira, EV) bolumen bereizi batean (lehentasuna 11, exekuzio-profila): VP_Eclipse-ren
        /// postExposure-ri gehitzen zaio; aktiboa ez da aldatzen (0 denean, bolumena itzalita). Itzultzen du: aplikatutako esposizioa.
        /// </summary>
        public static float DistiraEguneratu()
        {
            var profila = Resources.Load<VolumeProfile>(ProfilBidea);
            float oinarria = profila != null && profila.TryGet(out ColorAdjustments k) && k.postExposure.overrideState ? k.postExposure.value : 0f;
            float distira = Jokoa.JokoAukerak.Distira;
            GameObject o = GameObject.Find(DistiraIzena);
            if (o == null)
            {
                if (Mathf.Approximately(distira, 0f) || Desgaituta)
                {
                    return oinarria;
                }

                o = new GameObject(DistiraIzena);
                var bolumena = o.AddComponent<Volume>();
                bolumena.isGlobal = true;
                bolumena.priority = 11f;
                var exekuzioProfila = ScriptableObject.CreateInstance<VolumeProfile>();
                exekuzioProfila.name = "VP_Distira_Exekuzioa";
                ColorAdjustments doikuntza = exekuzioProfila.Add<ColorAdjustments>(true);
                doikuntza.SetAllOverridesTo(false);
                doikuntza.postExposure.overrideState = true;
                bolumena.profile = exekuzioProfila;
            }

            var v = o.GetComponent<Volume>();
            v.profile.TryGet(out ColorAdjustments kd);
            kd.postExposure.value = oinarria + distira;
            v.weight = Mathf.Approximately(distira, 0f) ? 0f : 1f;
            return oinarria + distira;
        }
    }
}
