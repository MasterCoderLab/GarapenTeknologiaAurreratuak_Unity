using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A14.3: talka osagarrien geometria hutsa (EditMode testekin). Sareta bateko gelaxka beteak laukizuzen gutxitan biltzea
    /// (kaxa konposatuak) eta muga-kaxa batetik kapsularen ardatza eta neurriak.
    /// </summary>
    public static class TalkaGeometria
    {
        /// <summary>Laukizuzena gelaxka-indizeetan, mugak barne: [U0, U1] × [V0, V1].</summary>
        public readonly struct Laukizuzena
        {
            public Laukizuzena(int u0, int v0, int u1, int v1)
            {
                U0 = u0;
                V0 = v0;
                U1 = u1;
                V1 = v1;
            }

            public int U0 { get; }
            public int V0 { get; }
            public int U1 { get; }
            public int V1 { get; }
            public int Gelaxkak => (U1 - U0 + 1) * (V1 - V0 + 1);
        }

        /// <summary>
        /// Gelaxka beteak laukizuzenetan bildu (algoritmo irentsia: lehen gelaxka librea, ahalik eta zabalen U-n, gero V-n ahalik eta luzeen).
        /// Gelaxka bete guztiak zehazki behin estaltzen dira; hutsik daudenak ez dira inoiz estaltzen.
        /// </summary>
        public static List<Laukizuzena> Laukizuzenak(bool[,] beteak)
        {
            int nu = beteak.GetLength(0), nv = beteak.GetLength(1);
            var erabilita = new bool[nu, nv];
            var emaitza = new List<Laukizuzena>();
            for (int v = 0; v < nv; v++)
            {
                for (int u = 0; u < nu; u++)
                {
                    if (!beteak[u, v] || erabilita[u, v])
                    {
                        continue;
                    }

                    int u1 = u;
                    while (u1 + 1 < nu && beteak[u1 + 1, v] && !erabilita[u1 + 1, v])
                    {
                        u1++;
                    }

                    int v1 = v;
                    while (v1 + 1 < nv && LerroaBeteta(beteak, erabilita, u, u1, v1 + 1))
                    {
                        v1++;
                    }

                    for (int a = u; a <= u1; a++)
                    {
                        for (int b = v; b <= v1; b++)
                        {
                            erabilita[a, b] = true;
                        }
                    }

                    emaitza.Add(new Laukizuzena(u, v, u1, v1));
                }
            }

            return emaitza;
        }

        private static bool LerroaBeteta(bool[,] beteak, bool[,] erabilita, int u0, int u1, int v)
        {
            for (int u = u0; u <= u1; u++)
            {
                if (!beteak[u, v] || erabilita[u, v])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Kapsula muga-kaxa batetik (neurriak metrotan, ardatz lokaletan): ardatza = luzeena; erradioa = beste bien erdiaren handiena
        /// (zeharkako sekzioa inguratzen du); altuera = luzeena, gutxienez 2 × erradioa.
        /// </summary>
        public static (int Ardatza, float Erradioa, float Altuera) Kapsula(Vector3 tamaina)
        {
            int ardatza = tamaina.x >= tamaina.y && tamaina.x >= tamaina.z ? 0 : tamaina.y >= tamaina.z ? 1 : 2;
            float a = ardatza == 0 ? tamaina.y : tamaina.x;
            float b = ardatza == 2 ? tamaina.y : tamaina.z;
            float erradioa = Mathf.Max(a, b) * 0.5f;
            float altuera = Mathf.Max(tamaina[ardatza], erradioa * 2f);
            return (ardatza, erradioa, altuera);
        }

        /// <summary>Ardatz meheena (proiekzio-ardatza horma eta panel moduko piezetan).</summary>
        public static int ArdatzMeheena(Vector3 tamaina) => tamaina.x <= tamaina.y && tamaina.x <= tamaina.z ? 0 : tamaina.y <= tamaina.z ? 1 : 2;
    }
}
