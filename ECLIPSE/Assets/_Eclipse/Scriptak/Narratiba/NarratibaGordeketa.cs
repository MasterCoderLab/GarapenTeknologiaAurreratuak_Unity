using System;
using System.IO;
using Eclipse.Jokoa;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: narratibaren egoera diskoan, partidaren ondoan baina BESTE fitxategi batean (eclipse_narratiba.json). Partidaren kontrol-batura
    /// JSON osoaren gainean kalkulatzen da: eremu berriak gehitzeak lehengo partida guztiak hondatutzat hartuko lituzke. Hemen: JSON,
    /// FNV-1a batura, idazketa atomikoa. Karpeta partidarena bera (QA saioetan isolatua). Fitxategirik ez: egoera hutsa.
    /// </summary>
    public static class NarratibaGordeketa
    {
        public const string FitxategiIzena = "eclipse_narratiba.json";
        private const string Marka = "ECL_NARRATIBA";

        public static string Bidea(string karpeta = null) =>
            Path.Combine(karpeta ?? Path.GetDirectoryName(JokoGordeketa.Bidea()) ?? Application.persistentDataPath, FitxategiIzena);

        public static string Batura(NarratibaGordeDatuak d)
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

        /// <summary>Idazketa atomikoa (aldi baterako fitxategia + ordezkapena). False: ezin izan da idatzi.</summary>
        public static bool Gorde(NarratibaEgoera egoera, string karpeta = null)
        {
            if (egoera == null)
            {
                return false;
            }

            NarratibaGordeDatuak d = egoera.Esportatu();
            d.Kontrola = Batura(d);
            string bidea = Bidea(karpeta);
            string behinBehinekoa = bidea + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(bidea) ?? ".");
                File.WriteAllText(behinBehinekoa, JsonUtility.ToJson(d, true));
                if (File.Exists(bidea))
                {
                    File.Replace(behinBehinekoa, bidea, null);
                }
                else
                {
                    File.Move(behinBehinekoa, bidea);
                }

                return true;
            }
            catch (IOException salbuespena)
            {
                Debug.LogWarning($"{Marka}_OHARRA ezin da gorde {bidea}: {salbuespena.Message}");
                return false;
            }
            catch (UnauthorizedAccessException salbuespena)
            {
                Debug.LogWarning($"{Marka}_OHARRA baimenik ez {bidea}: {salbuespena.Message}");
                return false;
            }
        }

        /// <summary>Kargatu. Null: ez dago fitxategirik, edo hondatuta dago (batura okerra; ez da kargatzen).</summary>
        public static NarratibaGordeDatuak Kargatu(string karpeta = null)
        {
            string bidea = Bidea(karpeta);
            if (!File.Exists(bidea))
            {
                return null;
            }

            try
            {
                var d = JsonUtility.FromJson<NarratibaGordeDatuak>(File.ReadAllText(bidea));
                if (d == null || d.Kontrola != Batura(d))
                {
                    Debug.LogWarning($"{Marka}_OHARRA {bidea}: kontrol-batura okerra, ez da kargatzen.");
                    return null;
                }

                return d;
            }
            catch (IOException salbuespena)
            {
                Debug.LogWarning($"{Marka}_OHARRA ezin da irakurri {bidea}: {salbuespena.Message}");
                return null;
            }
            catch (ArgumentException salbuespena)
            {
                Debug.LogWarning($"{Marka}_OHARRA JSON okerra {bidea}: {salbuespena.Message}");
                return null;
            }
        }

        public static void Ezabatu(string karpeta = null)
        {
            string bidea = Bidea(karpeta);
            if (File.Exists(bidea))
            {
                File.Delete(bidea);
            }
        }
    }
}
