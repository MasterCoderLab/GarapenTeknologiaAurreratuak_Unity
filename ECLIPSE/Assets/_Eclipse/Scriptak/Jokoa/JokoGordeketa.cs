using System;
using System.IO;
using UnityEngine;

namespace Eclipse.Jokoa
{
    /// <summary>Partida gordearen datuak (A7): misioa, betetako helburuak eta jokalariaren egoera. Bertsioa eta kontrol-batura barne.</summary>
    [Serializable]
    public sealed class GordetzeDatuak
    {
        public const int UnekoBertsioa = 1;

        public int Bertsioa = UnekoBertsioa;
        public string Eszena = string.Empty;
        public string[] Beteak = Array.Empty<string>();
        public float Bizitza = 100f;
        public int Kargadorea = 8;
        public int Erreserba = 24;
        public string Data = string.Empty;
        // A8: puntuazioa eta estatistikak.
        public int Puntuak;
        public int Hilketak;
        public int Helburuak;
        public int Misioak;
        public int KonboMax = 1;
        public int Heriotzak;
        public float Denbora;
        // A9: datu-nukleoak (gakoak eta misio bakoitzeko kopurua) eta partida osatuta (garaipena: JARRAITU-k ez du M3 berriro irekitzen).
        public string[] Nukleoak = Array.Empty<string>();
        public string[] NukleoEszenak = Array.Empty<string>();
        public int[] NukleoGuztirak = Array.Empty<int>();
        public bool Amaituta;
        // A9: fusila (lortuta, kargadorea, erreserba) eta esku artean zegoen arma (0 EMP, 1 fusila).
        public bool FusilaDu;
        public int FusilKargadorea = Inbentarioak.GameSession.FusilKargadoreHasiera;
        public int FusilErreserba = Inbentarioak.GameSession.FusilErreserbaHasiera;
        public int Arma;
        public string Kontrola = string.Empty;
    }

    /// <summary>
    /// Partida gordearen fitxategia (logika hutsa, EditMode testekin): JSON-a, kontrol-batura (FNV-1a), idazketa atomikoa (aldi baterako
    /// fitxategia + ordezkapena) eta fitxategi hondatuen detekzioa (".hondatua" izenarekin baztertzen da, ez da kargatzen).
    /// Bidea: Application.persistentDataPath (ez Assets, ez sistemaren bide finkorik); Editorean, QA saio batean eta batch moduan beti, QA karpeta
    /// (QaKarpetaGakoa).
    /// </summary>
    public static class JokoGordeketa
    {
        public const string FitxategiIzena = "eclipse_partida.json";

#if UNITY_EDITOR
        /// <summary>
        /// QA, Editorean bakarrik (build-etik kanpo): proba automatikoek beren karpetan gorde dezaten (Eclipse.EditorTresnak.QA.QaSaioa).
        /// SessionState-ko gako hau ezarrita badago, karpeta lehenetsia hura da; bestela Application.persistentDataPath. Erabiltzailearen
        /// partida ez da ukitzen, ezta "PARTIDA BERRIA"-k ere. Karpeta esplizitua (parametroa) beti lehenesten da.
        /// Batch moduan (robotak, testak, eraikitzaileak) QaSaioa-k beti ezartzen du gakoa; ezarri gabe badago, hasieratzeak huts egin du
        /// eta gordeketa blokeatuta dago (salbuespena): benetako partida ez da inoiz idazten, irakurtzen edo ezabatzen.
        /// </summary>
        public const string QaKarpetaGakoa = "ECLIPSE.QA.GordeKarpeta";

        private static string KarpetaLehenetsia =>
            KarpetaAukeratu(UnityEditor.SessionState.GetString(QaKarpetaGakoa, string.Empty), Application.isBatchMode, Application.persistentDataPath);

        /// <summary>Logika hutsa (EditMode testak): QA karpeta badago, hura; batch moduan QA karpetarik gabe, salbuespena; bestela benetakoa.</summary>
        public static string KarpetaAukeratu(string qaKarpeta, bool batch, string benetakoa)
        {
            if (!string.IsNullOrEmpty(qaKarpeta))
            {
                return qaKarpeta;
            }

            if (batch)
            {
                throw new InvalidOperationException("ECL_QA_ERROR batch moduan gordeketa isolatu gabe (QaSaioa ez da hasieratu): benetako partida babesteko, gordeketa blokeatuta.");
            }

            return benetakoa;
        }
#else
        private static string KarpetaLehenetsia => Application.persistentDataPath;
#endif

        public static string Bidea(string karpeta = null) => Path.Combine(karpeta ?? KarpetaLehenetsia, FitxategiIzena);

        public static bool Badago(string karpeta = null) => Kargatu(karpeta) != null;

        public static string Batura(GordetzeDatuak d)
        {
            string kontrola = d.Kontrola;
            d.Kontrola = string.Empty;
            string json = JsonUtility.ToJson(d);
            d.Kontrola = kontrola;
            uint h = 2166136261;
            foreach (char c in json)
            {
                h = (h ^ c) * 16777619;
            }

            return h.ToString("x8");
        }

        /// <summary>Idazketa atomikoa. False: ezin izan da idatzi (diskoa, baimenak).</summary>
        public static bool Gorde(GordetzeDatuak d, string karpeta = null)
        {
            if (d == null || string.IsNullOrEmpty(d.Eszena))
            {
                return false;
            }

            string bidea = Bidea(karpeta);
            string aldiBat = bidea + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(bidea));
                d.Bertsioa = GordetzeDatuak.UnekoBertsioa;
                d.Data = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                d.Kontrola = Batura(d);
                File.WriteAllText(aldiBat, JsonUtility.ToJson(d, true));
                if (File.Exists(bidea))
                {
                    File.Replace(aldiBat, bidea, null);
                }
                else
                {
                    File.Move(aldiBat, bidea);
                }

                return true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogWarning($"ECL_GORDEKETA_ERROR {salbuespena.Message}");
                return false;
            }
        }

        /// <summary>Partida kargatu; ez badago edo hondatuta badago, null (hondatua baztertu egiten da).</summary>
        public static GordetzeDatuak Kargatu(string karpeta = null)
        {
            string bidea = Bidea(karpeta);
            if (!File.Exists(bidea))
            {
                return null;
            }

            try
            {
                var d = JsonUtility.FromJson<GordetzeDatuak>(File.ReadAllText(bidea));
                if (d != null && d.Bertsioa == GordetzeDatuak.UnekoBertsioa && !string.IsNullOrEmpty(d.Eszena) && d.Kontrola == Batura(d))
                {
                    d.Beteak ??= Array.Empty<string>();
                    d.Nukleoak ??= Array.Empty<string>();
                    d.NukleoEszenak ??= Array.Empty<string>();
                    d.NukleoGuztirak ??= Array.Empty<int>();
                    return d;
                }
            }
            catch (Exception salbuespena)
            {
                Debug.LogWarning($"ECL_GORDEKETA_HONDATUA {salbuespena.Message}");
            }

            Baztertu(bidea);
            return null;
        }

        public static void Ezabatu(string karpeta = null)
        {
            string bidea = Bidea(karpeta);
            if (File.Exists(bidea))
            {
                File.Delete(bidea);
            }
        }

        private static void Baztertu(string bidea)
        {
            try
            {
                string hondatua = bidea + ".hondatua";
                if (File.Exists(hondatua))
                {
                    File.Delete(hondatua);
                }

                File.Move(bidea, hondatua);
                Debug.LogWarning($"ECL_GORDEKETA_HONDATUA baztertuta: {hondatua}");
            }
            catch (Exception salbuespena)
            {
                Debug.LogWarning($"ECL_GORDEKETA_ERROR ezin baztertu: {salbuespena.Message}");
            }
        }
    }
}
