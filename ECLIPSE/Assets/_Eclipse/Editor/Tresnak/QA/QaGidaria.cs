using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// QA gidaria (Play moduan bakarrik): objektu ezkutu bat (DontDestroyOnLoad; Play modutik irtetean desagertzen da, ez da eszenan gordetzen).
    /// Fotograma bakoitzean (jokoaren Update-a) QA lanak aurrera eramaten ditu eta sarrera birtuala bidaltzen du.
    /// Lan bakoitzak Task bat itzultzen du: Pipeline-ko script eval-ek await egiten du, eta Editoreak fotogramak aurreratzen jarraitzen du.
    /// Osagaia klase habiaratua da (robotaren RobotKontrola-ren patroia): Unity-k ez du uzten Editor karpetako script baten
    /// MonoBehaviour-a gehitzen ("Can't add script behaviour ... because it is an editor script").
    /// </summary>
    public static class QaGidaria
    {
        private static Osagaia _instantzia;

        public static bool Badago => _instantzia != null;

        public static int Lanak => _instantzia != null ? _instantzia.LanZerrenda.Count : 0;

        /// <summary>Gidaria sortu (idenpotentea). Play moduan bakarrik.</summary>
        public static void Hasi()
        {
            if (!Application.isPlaying)
            {
                throw new InvalidOperationException("QA gidaria Play moduan bakarrik dabil.");
            }

            if (_instantzia != null)
            {
                return;
            }

            var objektua = new GameObject(QaSarrera.Aurrizkia + "Gidaria") { hideFlags = HideFlags.HideInHierarchy | HideFlags.NotEditable };
            UnityEngine.Object.DontDestroyOnLoad(objektua);
            _instantzia = objektua.AddComponent<Osagaia>();
            if (_instantzia == null)
            {
                UnityEngine.Object.DestroyImmediate(objektua);
                throw new InvalidOperationException("Ezin izan da QA gidaria sortu (AddComponent).");
            }
        }

        /// <summary>Lana ilaran jarri; amaitzean (edo denbora-mugan) Task-ak emaitza itzultzen du.</summary>
        public static Task<object> Exekutatu(QaLana lana)
        {
            Hasi();
            _instantzia.LanZerrenda.Add(lana);
            return lana.Emaitza.Task;
        }

        public static void Suntsitu()
        {
            if (_instantzia != null)
            {
                UnityEngine.Object.DestroyImmediate(_instantzia.gameObject);
            }

            _instantzia = null;
        }

        [AddComponentMenu("")]
        private sealed class Osagaia : MonoBehaviour
        {
            public readonly List<QaLana> LanZerrenda = new List<QaLana>();

            private void Update()
            {
                foreach (QaLana lana in LanZerrenda.ToArray())
                {
                    if (lana.Hasiera < 0f)
                    {
                        lana.Hasiera = Time.unscaledTime;
                    }

                    float t = Time.unscaledTime - lana.Hasiera;
                    bool muga = t > lana.Muga;
                    bool amaituta;
                    try
                    {
                        amaituta = lana.Urratsa(t) || muga;
                    }
                    catch (Exception salbuespena)
                    {
                        lana.Garbitu();
                        LanZerrenda.Remove(lana);
                        Debug.LogError($"{QaSaioa.Marka}_ERROR {lana.Izena}: {salbuespena.Message}");
                        lana.Emaitza.TrySetException(salbuespena);
                        continue;
                    }

                    if (!amaituta)
                    {
                        continue;
                    }

                    lana.Garbitu();
                    LanZerrenda.Remove(lana);
                    object emaitza;
                    try
                    {
                        emaitza = lana.Amaiera(muga);
                    }
                    catch (Exception salbuespena)
                    {
                        emaitza = new { lana = lana.Izena, errorea = salbuespena.Message };
                    }

                    lana.Emaitza.TrySetResult(emaitza);
                }

                QaSarrera.Bidali();
            }

            private void OnDestroy()
            {
                foreach (QaLana lana in LanZerrenda)
                {
                    lana.Garbitu();
                    lana.Emaitza.TrySetResult(new { lana = lana.Izena, etenda = "QA gidaria suntsitu da (Play modua amaitu da?)" });
                }

                LanZerrenda.Clear();
                QaSarrera.GuztiaAskatu();
                if (_instantzia == this)
                {
                    _instantzia = null;
                }
            }
        }
    }
}
