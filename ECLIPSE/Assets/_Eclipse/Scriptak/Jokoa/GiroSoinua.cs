using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Jokoa
{
    /// <summary>
    /// Eszena bakoitzeko giro-soinua (A7): Resources/Audioa/Giroa_&lt;eszena&gt; badago, begizta 2D bat (musika-bolumenarekin, JokoAukerak).
    /// Menuan dron iluna, laborategian zurrumurru elektrikoa, energia-instalazioan makineria, erreaktorean dardara sakona. SoX-ekin sintetizatuak.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class GiroSoinua : MonoBehaviour
    {
        private const float Bolumena = 0.55f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Kargatuta(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua)
        {
            if (modua != LoadSceneMode.Single)
            {
                return;
            }

            AudioClip klipa = Resources.Load<AudioClip>($"Audioa/Giroa_{eszena.name}");
            if (klipa != null && FindAnyObjectByType<GiroSoinua>() == null)
            {
                var o = new GameObject("GiroSoinua");
                SceneManager.MoveGameObjectToScene(o, eszena);
                var s = o.AddComponent<AudioSource>();
                s.clip = klipa;
                s.loop = true;
                s.spatialBlend = 0f;
                // A11 audioa v2: geletako iturriak (GelaGiroak) gainean daudenez, oheko giroa apalago.
                s.volume = Bolumena * (SoinuLaguntzailea.V2 ? 0.45f : 1f);
                s.playOnAwake = false;
                o.AddComponent<GiroSoinua>();
                s.Play();
            }

            JokoAukerak.Aplikatu(false);
        }
    }
}
