using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>A13.2: ate baten egoera (esklusako bi ateetako bakoitza).</summary>
    public enum AteEgoera
    {
        Itxita,
        Irekitzen,
        Irekita,
        Ixten,
    }

    /// <summary>
    /// A13.2: esklusaren logika hutsa (EditMode testekin): ateen sekuentzia mekanikoa (mihiak, barra eta orriak), jokalaria barruan dagoen,
    /// eta pose erlatiboaren transferentzia irteerako esklusatik sarrerakora (eszena-aldaketan HypJo leku eta orientazio berean agertzeko).
    /// Moduluaren sistema lokala: jatorria ganberaren zoruaren erdian, +Z bidaiaren norabidea (atzeko atea −Z, aurrekoa +Z).
    /// </summary>
    public static class EsklusaLogika
    {
        public const float BarneZabalera = 3.6f;
        public const float BarneLuzera = 4.2f;
        public const float BarneAltuera = 3.2f;
        public const float MarkoSakonera = 0.45f;
        public const float Lepoa = 1.2f;

        /// <summary>Atearen irekidura (orri bakoitza 1,2 m; irekita 1,1 m mugitzen da).</summary>
        public const float OrriZabalera = 1.2f;

        public const float OrriIbilbidea = 1.1f;
        public const float BarraIgoera = 1.45f;
        public const float MihiIgoera = 0.16f;

        public const float IrekitzeDenbora = 2.4f;
        public const float IxteDenbora = 1.7f;

        /// <summary>Moduluaren erditik hormarainoko distantzia (ganbera erdia + markoa + lepoa).</summary>
        public static float HormaraDistantzia => BarneLuzera * 0.5f + MarkoSakonera + Lepoa;

        /// <summary>
        /// Irekitze-sekuentziaren faseak (a = 0..1): mihiak (0–0,18), barra (0,12–0,34), orriak (0,3–1). Ixtean alderantziz.
        /// Itzultzen du: mihien, barraren eta orrien aurrerapena (0..1).
        /// </summary>
        public static (float mihiak, float barra, float orriak) Faseak(float a)
        {
            a = Mathf.Clamp01(a);
            float mihiak = Mathf.Clamp01(a / 0.18f);
            float barra = Leuna(Mathf.Clamp01((a - 0.12f) / 0.22f));
            float orriak = Leuna(Mathf.Clamp01((a - 0.3f) / 0.7f));
            return (mihiak, barra, orriak);
        }

        /// <summary>Smootherstep (abiadura eta azelerazio jarraituak: makina astunaren itxura).</summary>
        public static float Leuna(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }

        /// <summary>Jokalaria ganberaren barruan dagoen (puntu lokala): atzeko ate-planotik <paramref name="tartea"/> barrura gutxienez.</summary>
        public static bool Barruan(Vector3 lokala, float tartea = 0.55f)
        {
            float l = BarneLuzera * 0.5f;
            return Mathf.Abs(lokala.x) < BarneZabalera * 0.5f - 0.2f && lokala.y > -0.5f && lokala.y < BarneAltuera
                   && lokala.z > -l + tartea && lokala.z < l - 0.2f;
        }

        /// <summary>Jokalaria ganbaratik atera den atzeko atetik (irteerako esklusan, ixtea bertan behera uzteko).</summary>
        public static bool AtzekoAtetikKanpo(Vector3 lokala) => lokala.z < -BarneLuzera * 0.5f - 0.05f;

        /// <summary>Jokalaria aurreko atetik atera den (sarrerako esklusan).</summary>
        public static bool AurrekoAtetikKanpo(Vector3 lokala) => lokala.z > BarneLuzera * 0.5f + MarkoSakonera + 0.3f;

        /// <summary>
        /// Pose erlatiboa (moduluaren sisteman) hurrengo eszenako esklusaren posera: posizioa eta yaw-a. Barruko eremura mugatzen da (ez da
        /// hormetan edo ateetan agertzen).
        /// </summary>
        public static (Vector3 posizioa, float yaw) PoseaTransferitu(Vector3 lokala, float yawLokala, Vector3 helburuJatorria, float helburuYaw)
        {
            float l = BarneLuzera * 0.5f - 0.5f;
            float w = BarneZabalera * 0.5f - 0.45f;
            var mugatua = new Vector3(Mathf.Clamp(lokala.x, -w, w), 0f, Mathf.Clamp(lokala.z, -l, l));
            Vector3 mundua = helburuJatorria + Quaternion.Euler(0f, helburuYaw, 0f) * mugatua;
            return (mundua, Mathf.Repeat(helburuYaw + yawLokala, 360f));
        }
    }
}
