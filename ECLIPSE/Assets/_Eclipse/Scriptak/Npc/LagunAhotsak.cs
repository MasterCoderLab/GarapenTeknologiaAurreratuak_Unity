using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Npc
{
    /// <summary>
    /// A12.8: soldadu aliatuen komunikazio laburrak (euskaraz, Piper + HiTZ/Aholab Antton; Resources/Audioa/A12/Soldaduak) azpitituluarekin.
    /// Bakarra aldi berean (tarte orokorra), lerro bakoitzak bere itxarote-tartea; elkarrizketa narratibo bat irekita edo ahots narratibo bat
    /// entzuten ari denean, isilik (narratibak lehentasuna).
    /// </summary>
    public static class LagunAhotsak
    {
        private const string Karpeta = "Audioa/A12/Soldaduak/Soldadua_";
        private const float TarteOrokorra = 2.5f;

        public static readonly Dictionary<string, (float Tartea, string Testua)> Lerroak = new Dictionary<string, (float, string)>
        {
            ["batu_m2"] = (999f, "HypJo! Sorgailuen aretoan zerbait mugitzen da. Zurekin goaz: atzea guk zainduko dugu."),
            ["batu_m3"] = (999f, "Bizirik zaude! Azken soldaduak gara. Erreaktoreraino lagunduko dizugu."),
            ["kontaktua"] = (10f, "Kontaktua! Aurrean!"),
            ["infektatuak"] = (10f, "Infektatuak! Su egin!"),
            ["ustela"] = (14f, "Kontuz! Gure lagunak ziren... orain ez."),
            ["creep"] = (14f, "Zer demontre da hori?!"),
            ["zauritua_A"] = (9f, "Jo naute! Jarraitzen dut!"),
            ["zauritua_B"] = (9f, "Jo naute!"),
            ["erori_A"] = (4f, "Gizon bat behera!"),
            ["erori_B"] = (4f, "Gizon bat behera!"),
            ["garbi"] = (20f, "Garbi dago. Aurrera, HypJo."),
            ["tiro_ez"] = (6f, "Ez tiro egin! Gu gara!"),
            ["geratu_m3"] = (999f, "Hemen geratuko gara. Inor ez da atzetik pasako. Zoaz!"),
        };

        private static readonly Dictionary<string, float> _azkenak = new Dictionary<string, float>();
        private static float _azkenOrokorra = float.NegativeInfinity;

        /// <summary>Azken lerroa (probetarako).</summary>
        public static string AzkenLerroa { get; private set; } = string.Empty;

        public static int Esandakoak { get; private set; }

        public static bool Esan(NpcLaguna laguna, string id)
        {
            if (laguna == null || string.IsNullOrEmpty(id) || !Lerroak.TryGetValue(id, out (float Tartea, string Testua) l))
            {
                return false;
            }

            float t = Time.time;
            if (t - _azkenOrokorra < TarteOrokorra || (_azkenak.TryGetValue(id, out float azkena) && t - azkena < l.Tartea && azkena <= t)
                || Narratiba.NarratibaKudeatzailea.Irekita || Jokoa.SoinuLaguntzailea.AhotsaEntzuten)
            {
                return false;
            }

            AudioClip klipa = Resources.Load<AudioClip>(Karpeta + id);
            if (klipa == null)
            {
                return false;
            }

            _azkenOrokorra = t;
            _azkenak[id] = t;
            AudioSource s = laguna.GetComponent<AudioSource>();
            if (s == null)
            {
                s = laguna.gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0.7f;
                s.minDistance = 4f;
                s.maxDistance = 35f;
            }

            s.PlayOneShot(klipa, Jokoa.JokoAukerak.Efektuak);
            Borroka.BorrokaHud.MezuaErakutsi($"SOLDADUA {laguna.Soldadua}: {l.Testua}", new Color(0.55f, 0.95f, 1f, 0.95f));
            AzkenLerroa = id;
            Esandakoak++;
            Debug.Log($"ECL_NPC_LAGUNA_AHOTSA {laguna.name}: {id}");
            return true;
        }

        /// <summary>Partida/eszena berrian: itxarote-tarteak garbitu.</summary>
        public static void Berrezarri()
        {
            _azkenak.Clear();
            _azkenOrokorra = float.NegativeInfinity;
        }
    }
}
