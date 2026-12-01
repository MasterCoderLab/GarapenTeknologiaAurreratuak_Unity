using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A14.6: fusilaren bilketarako hautagaiak sarrerako esklusaren kanpoaldean. A13-tik aurrera HypJo esklusaren ganberan agertzen da
    /// (M2 eta M3), eta A9-ko irizpideak ("jokalariaren aurrean 3 m") ate itxia eta hormak baino ez zituen aurkitzen: fusilik ez.
    /// Logika hutsa (EditMode testak): aurreko atearen planoaz harago (bidaiaren norabidean, +Z lokala), lehenik zuzen aurrean eta gero
    /// alboetara. Runtime-n MisioEdukiKargatzailea-k egiaztatzen du lurra (NavMesh), atetik iristeko bidea, ikusmen-lerroa eta bolumen librea.
    /// </summary>
    public static class FusilKokapena
    {
        private static readonly float[] Sakonerak = { 2.4f, 3.0f, 3.6f, 4.4f };
        private static readonly float[] Alboak = { 0f, 1.2f, -1.2f, 2.0f, -2.0f };

        /// <summary>Aurreko atearen planoa ganberaren erditik (barne-luzeraren erdia + markoa), +Z lokalean.</summary>
        public static float AtePlanoa => EsklusaLogika.BarneLuzera * 0.5f + EsklusaLogika.MarkoSakonera;

        /// <summary>Hautagaiak munduan, lehentasun-ordenan: sakonera bakoitzean erdia eta gero alboak (ganberatik kanpo guztiak).</summary>
        public static List<Vector3> Hautagaiak(Vector3 jatorria, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            var l = new List<Vector3>(Sakonerak.Length * Alboak.Length);
            foreach (float d in Sakonerak)
            {
                foreach (float x in Alboak)
                {
                    l.Add(jatorria + q * new Vector3(x, 0f, AtePlanoa + d));
                }
            }

            return l;
        }

        /// <summary>Atearen kanpoaldeko begi-puntua (ikusmen-lerroa eta iristeko bidea egiaztatzeko): atetik 0,6 m-ra, 1,2 m-ko altueran.</summary>
        public static Vector3 AtearenKanpoaldea(Vector3 jatorria, float yaw) =>
            jatorria + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 1.2f, AtePlanoa + 0.6f);

        /// <summary>Puntua esklusaren barruan dagoen (ateen planoen artean eta ganberaren zabaleran, markoa barne).</summary>
        public static bool GanberanDago(Vector3 puntua, Vector3 jatorria, float yaw)
        {
            Vector3 l = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * (puntua - jatorria);
            return Mathf.Abs(l.z) <= AtePlanoa && Mathf.Abs(l.x) <= EsklusaLogika.BarneZabalera * 0.5f + EsklusaLogika.MarkoSakonera;
        }
    }
}
