using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Npc
{
    /// <summary>
    /// A12.11: Rocketbox pertsonaien material- eta malla-arauak (logika hutsa, MonoBehaviour gabe; RocketboxTresna-k erabiltzen du; EditMode probak).
    /// - Slot bakoitzaren mota: azala/arropa (opakua), ilea (betileak barne), betaurrekoak edo bisera. Ez zaie guztiei material bera aplikatzen.
    /// - Submesh-en ordena: opakuak, gero gardenak eta ilea azkena (Unity-k azken submesh-a material gehigarriekin berriz marrazten du:
    ///   ilearen bigarren pasaldia, ertz leunak).
    /// - Normal-maparen konbentzioa (OpenGL/DirectX): Rocketbox-eko m154_head_normal DirectX da (berdea alderantziz), gainerakoak OpenGL.
    /// - Bi aldeko geometria (betaurrekoak, bisera): URP Lit-ek ez ditu atzeko aurpegien normalak biratzen; triangeluak bikoiztu
    ///   alderantzizko biraketarekin eta normala alderantziz (barruko aldea argiztapen zuzenarekin).
    /// - Ilea: normalak kanporantz (ilearen erdigunetik) eta bi aldeak marraztuta; ez da bikoizten (<see cref="BiAldekoa"/>).
    /// </summary>
    public static class RocketboxLogika
    {
        public enum SlotMota
        {
            Opakua,
            Ilea,
            Betaurrekoak,
            Bisera,
        }

        /// <summary>Normal-mapa DirectX dela erabakitzeko korrelazio-muga (OpenGL-ak −0,08…−0,82 ematen du Rocketbox-en; DirectX-ak +0,30).</summary>
        public const float DirectXMuga = 0.15f;

        /// <summary>Izenak mota adierazten ez duen slotak: Construction_Male_01-en "opacity" slota aurpegiko bisera da (ez ilea).</summary>
        private static readonly Dictionary<string, SlotMota> Bereziak = new Dictionary<string, SlotMota>(StringComparer.Ordinal)
        {
            ["m111_opacity"] = SlotMota.Bisera,
        };

        /// <summary>Malla sortuan ezkutatzen diren slotak (lanpostuaren arabera, A12.11): irakasleak (Medical_Male_03, Iruzkieta) ez du esteteskopiorik.</summary>
        private static readonly HashSet<string> Ezkutatuak = new HashSet<string>(StringComparer.Ordinal) { "m153_stetoskop" };

        public static bool Ezkutatua(string slota) => slota != null && Ezkutatuak.Contains(slota);

        public static SlotMota Mota(string slota)
        {
            if (string.IsNullOrEmpty(slota))
            {
                return SlotMota.Opakua;
            }

            if (Bereziak.TryGetValue(slota, out SlotMota berezia))
            {
                return berezia;
            }

            if (slota.IndexOf("glasses", StringComparison.Ordinal) >= 0)
            {
                return SlotMota.Betaurrekoak;
            }

            return slota.EndsWith("_opacity", StringComparison.Ordinal) ? SlotMota.Ilea : SlotMota.Opakua;
        }

        public static bool AlfaDu(SlotMota m) => m != SlotMota.Opakua;

        /// <summary>
        /// Bi aldeko geometria (triangelu bikoiztuak normal alderantzizkoekin): betaurrekoak eta bisera (oskol meheak, normalak biraketarekin bat).
        /// Ilea ez: Rocketbox-en txartel askoren biraketa barrurantz dago baina normalak kanporantz (A12.11, Blender eta Unity alderatuta);
        /// bikoiztuz gero, ikusten den aldeak normala barrurantz zuen (marra beltzak). Ileari: normalak kanporantz eta bi aldeak (Cull Off).
        /// </summary>
        public static bool BiAldekoa(SlotMota m) => m == SlotMota.Betaurrekoak || m == SlotMota.Bisera;

        /// <summary>Ile-erpin baten normala kanporantz (ilearen erdigunetik): barrurantz badago, alderantziz.</summary>
        public static Vector3 KanporantzNormala(Vector3 normala, Vector3 posizioa, Vector3 erdigunea) =>
            Vector3.Dot(normala, posizioa - erdigunea) < 0f ? -normala : normala;

        /// <summary>Submesh-en ordena berria (jatorrizko indizeak): opakuak, gardenak (betaurrekoak, bisera) eta ilea azkena; mota berean jatorrizko ordena.</summary>
        public static int[] Ordena(IReadOnlyList<SlotMota> motak)
        {
            var emaitza = new List<int>(motak.Count);
            foreach (int maila in new[] { 0, 1, 2 })
            {
                for (int i = 0; i < motak.Count; i++)
                {
                    int m = motak[i] == SlotMota.Opakua ? 0 : motak[i] == SlotMota.Ilea ? 2 : 1;
                    if (m == maila)
                    {
                        emaitza.Add(i);
                    }
                }
            }

            return emaitza.ToArray();
        }

        /// <summary>
        /// Normal-mapa baten konbentzioa: R-ren deribatu bertikalaren eta G-ren deribatu horizontalaren korrelazioa (altuera-eremu baten
        /// gradientearen kurbadura nulua). Pixelak errenkadaka, goiko errenkada lehenik (irudi-espazioa), balioak [-1, 1] tartean.
        /// Negatiboa: OpenGL (Y+, Unity-ren konbentzioa). Positiboa: DirectX (Y-, berdea alderantziz).
        /// </summary>
        public static float NormalKorrelazioa(float[] r, float[] g, int w, int h)
        {
            double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
            int n = 0;
            for (int y = 0; y < h - 1; y++)
            {
                for (int x = 0; x < w - 1; x++)
                {
                    double dr = r[(y + 1) * w + x] - r[y * w + x];
                    double dg = g[y * w + x + 1] - g[y * w + x];
                    if (Math.Abs(dr) <= 0.01 && Math.Abs(dg) <= 0.01)
                    {
                        continue;
                    }

                    sx += dr;
                    sy += dg;
                    sxx += dr * dr;
                    syy += dg * dg;
                    sxy += dr * dg;
                    n++;
                }
            }

            if (n < 100)
            {
                return 0f;
            }

            double kob = sxy / n - sx / n * (sy / n);
            double bx = sxx / n - sx / n * (sx / n);
            double by = syy / n - sy / n * (sy / n);
            return bx <= 0 || by <= 0 ? 0f : (float)(kob / Math.Sqrt(bx * by));
        }

        public static bool DirectXDa(float korrelazioa) => korrelazioa > DirectXMuga;

        /// <summary>A12.12: desplazamenduaren muga (m): hazkinak gainjartzean ere aldaketa moderatua.</summary>
        public const float DesplazamenduMuga = 0.06f;

        /// <summary>
        /// A12.12: hazkin baten pisua (0..1), erdiraino dagoen distantziaren arabera: (1 − (d/r)²)²; 1 erdian, 0 erradioan, deribatua jarraitua
        /// ertzean (mallaren azalean ez da koskarik geratzen).
        /// </summary>
        public static float HazkinPisua(float distantzia, float erradioa)
        {
            if (erradioa <= 0f || distantzia >= erradioa)
            {
                return 0f;
            }

            float t = distantzia / erradioa;
            float u = 1f - t * t;
            return u * u;
        }

        /// <summary>
        /// A12.12 (infektatu aurreratuak): erpin baten desplazamendua normalaren norabidean (m): hazkinen batura (altuera positiboa: puztu; negatiboa:
        /// argaldu), ±<see cref="DesplazamenduMuga"/>-ra mugatuta. Lotura-posean ebaluatzen da: deformazioak hezurrari jarraitzen dio.
        /// </summary>
        public static float Desplazamendua(Vector3 p, IReadOnlyList<(Vector3 Erdia, float Erradioa, float Altuera)> hazkinak)
        {
            float s = 0f;
            for (int i = 0; i < hazkinak.Count; i++)
            {
                s += HazkinPisua(Vector3.Distance(p, hazkinak[i].Erdia), hazkinak[i].Erradioa) * hazkinak[i].Altuera;
            }

            return Mathf.Clamp(s, -DesplazamenduMuga, DesplazamenduMuga);
        }

        /// <summary>
        /// Bi aldeko geometria: submesh baten triangeluak eta, ondoren, kopia alderantzizko biraketarekin (a, c, b). Kopiek erpin berriak
        /// erabiltzen dituzte (normala alderantziz jartzeko), <paramref name="hurrengoIndizea"/>-tik aurrera; erpin bakoitza behin bikoizten da.
        /// Itzultzen du: erpin berrien jatorrizko indizeak (ordenan) eta triangelu-zerrenda osoa.
        /// </summary>
        public static (int[] Jatorriak, int[] Triangeluak) AldeBikoa(int[] triangeluak, int hurrengoIndizea)
        {
            var berriak = new Dictionary<int, int>();
            var jatorriak = new List<int>();
            var emaitza = new int[triangeluak.Length * 2];
            Array.Copy(triangeluak, emaitza, triangeluak.Length);
            int Berria(int jatorrizkoa)
            {
                if (!berriak.TryGetValue(jatorrizkoa, out int b))
                {
                    b = hurrengoIndizea + jatorriak.Count;
                    berriak[jatorrizkoa] = b;
                    jatorriak.Add(jatorrizkoa);
                }

                return b;
            }

            for (int i = 0; i < triangeluak.Length; i += 3)
            {
                int o = triangeluak.Length + i;
                emaitza[o] = Berria(triangeluak[i]);
                emaitza[o + 1] = Berria(triangeluak[i + 2]);
                emaitza[o + 2] = Berria(triangeluak[i + 1]);
            }

            return (jatorriak.ToArray(), emaitza);
        }
    }
}
