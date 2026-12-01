using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Misioak
{
    /// <summary>A13.2: esklusa baten kokapena misio-eszena batean (irteerakoa edo sarrerakoa) eta bi aldeetako sektoreen izenak.</summary>
    public sealed class EsklusaKokapena
    {
        public EsklusaKokapena(string eszena, bool irteera, Vector3 jatorria, float yaw, string atzekoa, string aurrekoa, string kodea)
        {
            Eszena = eszena;
            Irteera = irteera;
            Jatorria = jatorria;
            Yaw = yaw;
            AtzekoSektorea = atzekoa;
            AurrekoSektorea = aurrekoa;
            Kodea = kodea;
        }

        public string Eszena { get; }

        /// <summary>True: irteerako esklusa (atzeko atetik sartu, aurrekoa hormaren kontra); false: sarrerakoa (aurreko atetik irten).</summary>
        public bool Irteera { get; }

        /// <summary>Ganberaren zoruaren erdia (munduan).</summary>
        public Vector3 Jatorria { get; }

        /// <summary>Bidaiaren norabidea (+Z lokala) munduan, graduak.</summary>
        public float Yaw { get; }

        /// <summary>Atzean geratzen den sektorea (atzeko atea).</summary>
        public string AtzekoSektorea { get; }

        /// <summary>Aurrean dagoen sektorea (aurreko atea).</summary>
        public string AurrekoSektorea { get; }

        public string Kodea { get; }

        /// <summary>Kanpoko kartela (gelatik ikusten dena): esklusak zein sektoretara eramaten duen.</summary>
        public string KanpokoKartela => Irteera ? AurrekoSektorea : AtzekoSektorea;
    }

    /// <summary>
    /// A13.2: misioen arteko trantsizio fisikoak (M1 → M2 eta M2 → M3). Datuak hemen (kodean, bertsio-kontrolean), neurketekin:
    /// hormaren barne-aurpegia, sabaia (5 m) eta oinplanoko oztopoak (A13Neurketa, 29/11, metadatuak). Esklusak hormaren kontra
    /// 1,2 m-ko lepoarekin: horma ondoko hodiak (kit-eko Vent_long, Vent_connector) lepoaren atzean geratzen dira, ukitu gabe.
    /// M1: hego-ekialderantz 2,3 m (iparraldean Vent_long hodia dago hormaren kontra).
    /// Amaierako irteera (M3 → ontzia) ez da aldatzen.
    /// </summary>
    public static class MisioTrantsizioak
    {
        public const string M1 = "Mision01_Laborategia";
        public const string M2 = "Mision02_Energia";
        public const string M3 = "Mision03_Erreaktorea";

        private const string S1 = "1. SEKTOREA · LABORATEGIA";
        private const string S2 = "2. SEKTOREA · ENERGIA";
        private const string S3 = "3. SEKTOREA · ERREAKTOREA";

        public static readonly IReadOnlyList<EsklusaKokapena> Kokapenak = new[]
        {
            // M1 irteera: ekialdeko horma x = 93,58 → jatorria x = 93,58 − 3,75 − 0,02.
            new EsklusaKokapena(M1, true, new Vector3(89.81f, 0f, 78.3f), 90f, S1, S2, "E-12"),
            // M2 sarrera: mendebaldeko horma x = 0,17 (Sarbidea gela; lehengo spawn-a (5,6; 43,1) ganberaren barruan geratzen da).
            new EsklusaKokapena(M2, false, new Vector3(3.94f, 0f, 43.125f), 90f, S1, S2, "E-12"),
            // M2 irteera: ekialdeko horma x = 89,83.
            new EsklusaKokapena(M2, true, new Vector3(86.06f, 0f, 84.4f), 90f, S2, S3, "E-23"),
            // M3 sarrera: mendebaldeko horma x = 0,17 (Segurtasuna gela).
            new EsklusaKokapena(M3, false, new Vector3(3.94f, 0f, 39.375f), 90f, S2, S3, "E-23"),
        };

        public static EsklusaKokapena Irteera(string eszena)
        {
            foreach (EsklusaKokapena k in Kokapenak)
            {
                if (k.Eszena == eszena && k.Irteera)
                {
                    return k;
                }
            }

            return null;
        }

        public static EsklusaKokapena Sarrera(string eszena)
        {
            foreach (EsklusaKokapena k in Kokapenak)
            {
                if (k.Eszena == eszena && !k.Irteera)
                {
                    return k;
                }
            }

            return null;
        }
    }
}
