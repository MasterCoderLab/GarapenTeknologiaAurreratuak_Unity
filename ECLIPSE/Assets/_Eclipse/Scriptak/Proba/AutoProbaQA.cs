#if ECLIPSE_AUTOPROBA
using System;
using System.Collections;
using System.Linq;
using Eclipse.Misioak;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Proba
{
    /// <summary>
    /// QA build-eko proba automatikoa: misioak zuzenean osatzen ditu, oinez ibili gabe, jokalaria eta eszena-aldaketak egiaztatzeko.
    /// Fitxategi osoa ECLIPSE_AUTOPROBA ikurraren barruan dago: ikur hori BatchReleaseProba-ren QA build-ak bakarrik ematen du,
    /// eta ez da ez Editorean ez azken Release-an konpilatzen. QA build-ean ere -eclipseAutoProba argumentuarekin bakarrik aktibatzen da.
    /// </summary>
    public sealed class AutoProbaQA : MonoBehaviour
    {
        private const string Marka = "ECL_AUTOPROBA";
        private const string Argumentua = "-eclipseAutoProba";
        private const string KontrolArgumentua = "-eclipseAutoProbaKontrola";
        private const string AzkenEszena = "Mision03_Erreaktorea";
        private const float EszenaDenbora = 60f;
        private const int TxandaGehienez = 50;

        private static AutoProbaQA _instantzia;

        private bool _kontrola;

        /// <summary>Domain Reload desaktibatuta dago: egoera estatikoa Play bakoitzean garbitu.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Garbitu()
        {
            _instantzia = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Abiarazi()
        {
            string[] argumentuak = Environment.GetCommandLineArgs();
            if (_instantzia != null || !argumentuak.Contains(Argumentua))
            {
                return;
            }

            var objektua = new GameObject("ECLIPSE_AutoProbaQA");
            DontDestroyOnLoad(objektua);
            _instantzia = objektua.AddComponent<AutoProbaQA>();
            _instantzia._kontrola = argumentuak.Contains(KontrolArgumentua);
            _instantzia.StartCoroutine(_instantzia.Exekutatu());
        }

        private IEnumerator Exekutatu()
        {
            Debug.Log($"{Marka}_HASI debug={Debug.isDebugBuild} kontrola={_kontrola} eszena={SceneManager.GetActiveScene().name} produktua={Application.productName} datuak={Application.persistentDataPath}");
            // A9: build-a menutik hasten da (00_Hasiera): menua prest dagoela egiaztatu eta PARTIDA BERRIA simulatu.
            if (SceneManager.GetActiveScene().name == Hud.JokoMenua.HasieraEszena)
            {
                float menuMuga = Time.realtimeSinceStartup + 30f;
                while (Hud.JokoMenua.Instantzia == null)
                {
                    if (Time.realtimeSinceStartup > menuMuga)
                    {
                        Hutsa("Menu nagusia ez da sortu.");
                        yield break;
                    }

                    yield return null;
                }

                yield return new WaitForSecondsRealtime(3f);
                Debug.Log($"{Marka}_MENUA {Hud.JokoMenua.Instantzia.Pantaila}");
                Misioak.JokoGordetzailea.Instantzia.PartidaBerria();
                SceneManager.LoadScene(Hud.JokoMenua.LehenMisioa);
            }

            LevelManager aurrekoa = null;
            while (true)
            {
                // Laginketaz: ez da suposatzen Start edo eszenaren karga noiz gertatzen den.
                LevelManager kudeatzailea = null;
                float muga = Time.realtimeSinceStartup + EszenaDenbora;
                while (kudeatzailea == null)
                {
                    LevelManager aurkitua = FindAnyObjectByType<LevelManager>();
                    if (aurkitua != null && aurkitua != aurrekoa && aurkitua.Logika != null && aurkitua.HudAktibo)
                    {
                        kudeatzailea = aurkitua;
                    }
                    else if (Time.realtimeSinceStartup > muga)
                    {
                        Hutsa($"{EszenaDenbora} s igaro dira LevelManager prest egon gabe.");
                        yield break;
                    }
                    else
                    {
                        yield return null;
                    }
                }

                string eszena = kudeatzailea.gameObject.scene.name;
                Debug.Log($"{Marka}_ESZENA {eszena}");

                // Kontrol negatiboa: jokalaria kenduta, egiaztapenak huts egin behar du.
                if (_kontrola)
                {
                    CharacterController kentzekoa = FindAnyObjectByType<CharacterController>();
                    if (kentzekoa != null)
                    {
                        Destroy(kentzekoa.gameObject);
                    }

                    yield return null;
                }

                if (!JokalariaDago(eszena))
                {
                    Hutsa($"{eszena}: ez dago jokalaririk.");
                    yield break;
                }

                // A9: misioko ebidentzia (armak, fusilaren bilketa, nukleoak, HUD-a): edukia kargatu arte itxaron.
                yield return new WaitForSecondsRealtime(2f);
                Borroka.JokalariArma arma = FindAnyObjectByType<Borroka.JokalariArma>();
                Debug.Log($"{Marka}_A9 {eszena} arma={arma != null} aktiboa={(arma != null ? arma.Aktiboa.ToString() : "-")} fusila={(arma != null && arma.FusilaDu)}"
                          + $" fusilBilketa={FindAnyObjectByType<Borroka.FusilBilketa>() != null} nukleoak={kudeatzailea.BildumakGuztira}"
                          + $" etsaiak={FindObjectsByType<Borroka.Etsaia>(FindObjectsInactive.Exclude).Length} hud={kudeatzailea.HudAktibo}");

                int txandak = 0;
                while (!kudeatzailea.Logika.Amaituta)
                {
                    if (++txandak > TxandaGehienez)
                    {
                        Hutsa($"{eszena}: {TxandaGehienez} txandatan ez da misioa amaitu.");
                        yield break;
                    }

                    foreach (MisioTerminala terminala in FindObjectsByType<MisioTerminala>(FindObjectsInactive.Exclude))
                    {
                        if (kudeatzailea.Logika.Aktibo(terminala.Helburua))
                        {
                            kudeatzailea.HelburuaBete(terminala.Helburua);
                        }
                    }

                    yield return null;
                }

                kudeatzailea.IrteeraLortu();
                if (!kudeatzailea.MisioaAmaituta)
                {
                    Hutsa($"{eszena}: irteerak ez du misioa amaitu.");
                    yield break;
                }

                if (eszena == AzkenEszena)
                {
                    Debug.Log($"{Marka}_AMAITUTA {eszena}");
                    yield return Amaiera();
                    yield break;
                }

                aurrekoa = kudeatzailea;
                yield return null;
            }
        }

        /// <summary>
        /// A9: M3 → 07_AmaieraZinematika (MisioEdukiKargatzailea) → zinematika amaierara → garaipen-pantaila (partida osatuta gordeta) →
        /// menu nagusia: JARRAITU-k ez du M3 berriro irekitzen. Ondo bada, Application.Quit(0).
        /// </summary>
        private IEnumerator Amaiera()
        {
            float muga = Time.realtimeSinceStartup + EszenaDenbora;
            UnityEngine.Playables.PlayableDirector zuzendaria;
            while ((zuzendaria = FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>()) == null)
            {
                if (Time.realtimeSinceStartup > muga)
                {
                    Hutsa("07_AmaieraZinematika ez da kargatu.");
                    yield break;
                }

                yield return null;
            }

            Debug.Log($"{Marka}_ESZENA {SceneManager.GetActiveScene().name} iraupena={zuzendaria.duration:0.0} s");
            yield return new WaitForSecondsRealtime(4f);
            zuzendaria.time = zuzendaria.duration - 0.02;
            zuzendaria.Evaluate();
            muga = Time.realtimeSinceStartup + 30f;
            while (Hud.JokoMenua.Instantzia == null || !Hud.JokoMenua.Instantzia.GaraipenaErakutsita)
            {
                if (Time.realtimeSinceStartup > muga)
                {
                    Hutsa("Garaipen-pantaila ez da agertu.");
                    yield break;
                }

                yield return null;
            }

            Jokoa.GordetzeDatuak d = Jokoa.JokoGordeketa.Kargatu();
            Debug.Log($"{Marka}_GARAIPENA amaituta={d != null && d.Amaituta} puntuak={(d != null ? d.Puntuak : -1)} misioak={(d != null ? d.Misioak : -1)}");
            yield return new WaitForSecondsRealtime(2f);
            SceneManager.LoadScene(Hud.JokoMenua.HasieraEszena);
            muga = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != Hud.JokoMenua.HasieraEszena || Hud.JokoMenua.Instantzia == null)
            {
                if (Time.realtimeSinceStartup > muga)
                {
                    Hutsa("Garaipenaren ondoren ez da menura itzuli.");
                    yield break;
                }

                yield return null;
            }

            yield return new WaitForSecondsRealtime(2f);
            bool osatua = Jokoa.JokoGordeketa.Kargatu()?.Amaituta == true && !Misioak.JokoGordetzailea.Instantzia.Jarraitu(_ => { });
            Debug.Log($"{Marka}_MENUA_OSATUTA {osatua}");
            if (!osatua)
            {
                Hutsa("Garaipenaren ondoren partida ez dago osatuta edo JARRAITU-k M3 irekiko luke.");
                yield break;
            }

            Debug.Log($"{Marka}_IBILBIDEA_OK menua → M1 → M2 → M3 → zinematika → garaipena → menua");
            Application.Quit(0);
        }

        private static bool JokalariaDago(string eszena)
        {
            CharacterController jokalaria = FindAnyObjectByType<CharacterController>();
            bool kontrolagailua = jokalaria != null && jokalaria.enabled && jokalaria.gameObject.activeInHierarchy;
            bool esploratzailea = kontrolagailua && jokalaria.GetComponent<EsploratzaileKontrola>() != null;
            Debug.Log($"{Marka}_JOKALARIA {eszena} cc={kontrolagailua} kontrola={esploratzailea}");
            return kontrolagailua && esploratzailea;
        }

        private static void Hutsa(string arrazoia)
        {
            Debug.LogError($"{Marka}_ERROR {arrazoia}");
            Application.Quit(1);
        }
    }
}
#endif
