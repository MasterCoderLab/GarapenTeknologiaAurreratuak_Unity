using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.Efektuak
{
    /// <summary>
    /// A14.4: puntu bateko inguruaren argitasuna (luminantzia erlatiboa) kasko-argi automatikoarentzat, kasko-argia bera kanpo:
    /// argi-zundak (bake-atutako argiztapena: zeharkakoa eta argi labeatuak, A10-eko ArgiaNeurtu bezala) gehi denbora errealeko/mistoen
    /// ekarpen zuzena (URP-ren erorketa leuna eta fokuaren konoa). Itzala duten argiak hormaren atzetik ez dira kontatzen (Linecast).
    /// Pertsonaientzako argiak (rendering-layer 1 bakarrik: betegarriak, ertzak) eta jokalariarenak ez dira kontuan hartzen.
    /// </summary>
    public static class InguruArgitasuna
    {
        private static readonly Vector3[] Norabideak = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up };

        /// <summary>Argiztapen-zunda: pisu horizontala (hormak, inguruko gainazalak) eta goranzkoa (sabaia).</summary>
        public const float ZundaHorizontala = 0.7f;
        public const float ZundaGora = 0.3f;

        public static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>Argi hau neurketan sartzen den: piztuta, ez norabidezkoa, ez guztiz labeatua, ez jokalariarena, eta ingurunea argitzen duena.</summary>
        public static bool Kontuan(Light a, Transform jokalaria)
        {
            if (a == null || !a.isActiveAndEnabled || a.type == LightType.Directional || a.intensity <= 0f)
            {
                return false;
            }

            LightBakingOutput b = a.bakingOutput;
            if (b.isBaked && b.lightmapBakeType == LightmapBakeType.Baked)
            {
                return false;
            }

            if (jokalaria != null && a.transform.IsChildOf(jokalaria))
            {
                return false;
            }

            // Pertsonaientzako argiak (ingurunearen bit 0 gabe) ez dira inguruko argitasuna.
            return (a.renderingLayerMask & 1) != 0 && (PertsonaiArgiak.UrpGeruzak(a) & 1u) != 0;
        }

        /// <summary>Argitasuna <paramref name="p"/> puntuan. <paramref name="buffer"/>: 5 koloreko lan-taula (deitzaileak gordea).</summary>
        public static float Neurtu(Vector3 p, IReadOnlyList<Light> argiak, Color[] buffer, out float zunda, out float zuzena)
        {
            LightProbes.GetInterpolatedProbe(p, null, out SphericalHarmonicsL2 sh);
            sh.Evaluate(Norabideak, buffer);
            float horiz = (Lum(buffer[0]) + Lum(buffer[1]) + Lum(buffer[2]) + Lum(buffer[3])) * 0.25f;
            zunda = horiz * ZundaHorizontala + Lum(buffer[4]) * ZundaGora;
            zuzena = 0f;
            for (int i = 0; i < argiak.Count; i++)
            {
                Light a = argiak[i];
                if (a == null || !a.isActiveAndEnabled)
                {
                    continue;
                }

                zuzena += Ekarpena(a, p);
            }

            return zunda + zuzena;
        }

        /// <summary>Argi baten ekarpen zuzena (URP: erorketa leuna × 1/d², fokuaren konoa), itzaldun argiak hormaren atzetik 0.</summary>
        public static float Ekarpena(Light a, Vector3 p)
        {
            Vector3 lp = a.transform.position;
            float d2 = (lp - p).sqrMagnitude;
            float r2 = a.range * a.range;
            if (d2 >= r2)
            {
                return 0f;
            }

            float leuna = Mathf.Clamp01(1f - (d2 / r2) * (d2 / r2));
            float erorketa = leuna * leuna / Mathf.Max(d2, 0.09f);
            if (a.type == LightType.Spot)
            {
                float cos = Vector3.Dot(a.transform.forward, (p - lp).normalized);
                float kanpo = Mathf.Cos(a.spotAngle * 0.5f * Mathf.Deg2Rad);
                float barne = Mathf.Cos(a.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                float konoa = Mathf.Clamp01((cos - kanpo) / Mathf.Max(1e-4f, barne - kanpo));
                erorketa *= konoa * konoa;
            }

            float l = erorketa * a.intensity * Lum(a.color.linear);
            if (l <= 1e-4f)
            {
                return 0f;
            }

            // Itzaldun argiak: hormaren atzetik ez (lanpararen beraren kolisioa saihesteko, argitik 0,2 m-tik hasita).
            float d = Mathf.Sqrt(d2);
            if (a.shadows != LightShadows.None && d > 0.4f
                && Physics.Linecast(lp + (p - lp) * (0.2f / d), p, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return 0f;
            }

            return l;
        }
    }
}
