using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Jokoa
{
    /// <summary>
    /// A11 audioa v2 (28/11): gela bakoitzaren nortasun akustikoa misioetan, runtime-n (eszenak ukitu gabe): Gela_* kaxa bakoitzean giro-iturri
    /// 3D bat (laborategia, zerbitzariak, kontrola, sorgailuak, erreaktorea edo korridorea, gelaren izenaren arabera) erorketa linealarekin
    /// (gelatik kanpo isiltzen da: ez dira soinu guztiak aldi berean entzuten) eta oihartzun-eremu bat tamainaren arabera.
    /// Bolumena JokoAukerak.Musika-rekin (giroa) eta ahotsa entzuten denean apalduta. v1-ean (A/B) isilik. Batch-ean ez.
    /// </summary>
    public sealed class GelaGiroak : MonoBehaviour
    {
        private const string Marka = "ECL_GELAGIROAK";

        private readonly List<(AudioSource Iturria, float Oinarria, string Bidea)> _iturriak = new List<(AudioSource, float, string)>();
        private int _bertsioa;

        public int Iturriak => _iturriak.Count;

        public int OihartzunEremuak { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (Application.isBatchMode || !eszena.name.StartsWith("Mision0", System.StringComparison.Ordinal))
            {
                return;
            }

            foreach (GameObject erroa in eszena.GetRootGameObjects())
            {
                if (erroa.name == "GelaGiroak")
                {
                    return;
                }
            }

            var o = new GameObject("GelaGiroak");
            SceneManager.MoveGameObjectToScene(o, eszena);
            o.AddComponent<GelaGiroak>();
        }

        /// <summary>Gelaren giro-mota eta oinarrizko bolumena (gelaren id-tik eta misiotik).</summary>
        public static (string Mota, float Bolumena) Preseta(string eszena, string id)
        {
            bool korridorea = id.StartsWith("C_", System.StringComparison.Ordinal) || (id.Length >= 2 && id[0] == 'J' && char.IsDigit(id[1]));
            if (korridorea)
            {
                return ("Korridorea", 0.4f);
            }

            switch (id)
            {
                case "Lab1":
                case "Biologia":
                case "LabNagusia":
                case "Segurtasuna":
                case "Deskontaminazioa":
                    return ("Laborategia", 0.5f);
                case "Zerbitzariak":
                    return ("Zerbitzariak", 0.6f);
                case "Kontrola":
                case "Kontrola1":
                case "Kontrola2":
                case "Harrera":
                    return ("Kontrola", 0.45f);
                case "Erreaktorea":
                    return ("Erreaktorea", 0.8f);
                case "Sorgailuak":
                case "Bobinak":
                case "Hodiak":
                case "Fusibleak1":
                case "Fusibleak2":
                case "Osagaiak":
                case "AzkenBorroka":
                    return ("Sorgailuak", 0.7f);
                case "Mantentzea":
                    return eszena.StartsWith("Mision01", System.StringComparison.Ordinal) ? ("Korridorea", 0.45f) : ("Sorgailuak", 0.55f);
                default:
                    return ("Korridorea", 0.4f);
            }
        }

        private void Start()
        {
            // Beti sortzen dira (v1-ean isilik): A/B/C aldaketak eszena berriz kargatu gabe funtzionatzen du (v2 ↔ v3: klipa trukatzen da).
            string eszena = gameObject.scene.name;
            _bertsioa = SoinuLaguntzailea.Bertsioa;
            foreach (BoxCollider b in FindObjectsByType<BoxCollider>(FindObjectsInactive.Include))
            {
                if (!b.name.StartsWith("Gela_", System.StringComparison.Ordinal) || b.name.StartsWith("Gela_C_", System.StringComparison.Ordinal))
                {
                    continue;
                }

                string id = b.name.Substring(5);
                Bounds m = b.bounds;
                (string mota, float bolumena) = Preseta(eszena, id);
                string bidea = $"{SoinuLaguntzailea.V2Karpeta}Giroa/Giroa_{mota}";
                AudioClip klipa = SoinuLaguntzailea.Klipa(bidea);
                if (klipa == null)
                {
                    continue;
                }

                var o = new GameObject($"Giroa_{id}_{mota}");
                o.transform.SetParent(transform, false);
                o.transform.position = new Vector3(m.center.x, m.min.y + Mathf.Min(2.2f, m.size.y * 0.5f), m.center.z);
                var s = o.AddComponent<AudioSource>();
                s.clip = klipa;
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                float txikia = Mathf.Min(m.size.x, m.size.z);
                float diagonala = new Vector2(m.size.x, m.size.z).magnitude;
                s.minDistance = Mathf.Clamp(txikia * 0.35f, 2f, 9f);
                s.maxDistance = diagonala * 0.5f + 4f;
                s.dopplerLevel = 0f;
                s.priority = 200;
                s.pitch = Random.Range(0.98f, 1.02f);
                s.time = Random.Range(0f, Mathf.Max(0f, klipa.length - 0.1f));
                _iturriak.Add((s, bolumena, bidea));
                s.volume = SoinuLaguntzailea.V2 ? bolumena * JokoAukerak.Musika : 0f;
                s.Play();

                // Oihartzuna tamainaren arabera.
                var z = o.AddComponent<AudioReverbZone>();
                float azalera = m.size.x * m.size.z;
                z.reverbPreset = id.StartsWith("J", System.StringComparison.Ordinal) && txikia < 5f ? AudioReverbPreset.Hallway
                    : azalera > 320f || m.size.y > 6.5f ? AudioReverbPreset.Hangar : azalera > 110f ? AudioReverbPreset.Room : AudioReverbPreset.Bathroom;
                if (z.reverbPreset == AudioReverbPreset.Bathroom)
                {
                    z.reverbPreset = AudioReverbPreset.Livingroom;
                }

                z.minDistance = txikia * 0.4f;
                z.maxDistance = Mathf.Max(m.size.x, m.size.z) * 0.5f + 0.5f;
                OihartzunEremuak++;
            }

            Debug.Log($"{Marka}_OK {eszena}: {_iturriak.Count} giro-iturri, {OihartzunEremuak} oihartzun-eremu");
        }

        private void Update()
        {
            if (_bertsioa != SoinuLaguntzailea.Bertsioa)
            {
                _bertsioa = SoinuLaguntzailea.Bertsioa;
                KlipakEguneratu();
            }

            float apaltzea = SoinuLaguntzailea.V2 ? AudioaKudeatzailea.GiroApaltzea : 0f;
            foreach ((AudioSource s, float oinarria, string _) in _iturriak)
            {
                if (s != null)
                {
                    s.volume = oinarria * JokoAukerak.Musika * apaltzea;
                }
            }
        }

        /// <summary>Bertsioa aldatzean (v2 ↔ v3) iturri bakoitzaren klipa trukatu, posizio berean jarraituz.</summary>
        private void KlipakEguneratu()
        {
            foreach ((AudioSource s, float _, string bidea) in _iturriak)
            {
                AudioClip k = SoinuLaguntzailea.Klipa(bidea);
                if (s == null || k == null || k == s.clip)
                {
                    continue;
                }

                float t = s.time;
                s.clip = k;
                s.time = Mathf.Repeat(t, Mathf.Max(0.01f, k.length - 0.01f));
                s.Play();
            }
        }
    }
}
