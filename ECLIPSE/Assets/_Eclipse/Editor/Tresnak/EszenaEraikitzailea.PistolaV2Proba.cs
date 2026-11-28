using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eclipse.Borroka;
using Eclipse.Proba;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A5: EMP pistola v2-ren konparazioa Play-n (04_BorrokaProba, batch). Eszenarik ez da gordetzen. Gaur egungo pistola eta v2,
    /// kamera berberekin: eskuan (gertutik), HypJo 3/4, apuntatzen (3. pertsona, erretikularekin) eta tiroa (izpia eta distira).
    /// Egiaztapenak: eskuan dago, muturra kanoiaren aurrean, izpia muturretik ateratzen da, materialak ondo. PF_EmpPistola ez da aldatzen.
    /// Kapturak neutro_* (HypJo CC BY, eszena propioa, UAL CC0, pistola CC BY).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string PvMarka = "ECL_PISTOLAV2PROBA";
        private static double _pvHasiera;
        private static readonly List<string> PvErroreak = new List<string>();

        public static void BatchPistolaV2Proba()
        {
            try
            {
                EditorSceneManager.OpenScene(BorrokaTresna.ProbaEszena, OpenSceneMode.Single);
                PvErroreak.Clear();
                Application.logMessageReceived += PvLog;
                _pvHasiera = EditorApplication.timeSinceStartup;
                EditorApplication.update += PvEguneratu;
                EditorApplication.isPlaying = true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{PvMarka}_ERROR {salbuespena}");
                EditorApplication.Exit(1);
            }
        }

        private static void PvLog(string mezua, string pila, LogType mota)
        {
            if ((mota == LogType.Error || mota == LogType.Exception) && !mezua.StartsWith(PvMarka, StringComparison.Ordinal) && PvErroreak.Count < 20)
            {
                PvErroreak.Add($"{mota}: {mezua.Split('\n')[0]}");
            }
        }

        private static void PvEguneratu()
        {
            PistolaV2Kontrola kontrola = UnityEngine.Object.FindAnyObjectByType<PistolaV2Kontrola>();
            if (EditorApplication.timeSinceStartup - _pvHasiera > 240.0)
            {
                var l = kontrola != null ? kontrola.Lerroak : new List<string>();
                l.Add("HUTS: denbora agortuta");
                PvAmaitu(l);
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                return;
            }

            if (kontrola == null)
            {
                EtsaiSortzailea sortzailea = UnityEngine.Object.FindAnyObjectByType<EtsaiSortzailea>();
                if (UnityEngine.Object.FindAnyObjectByType<JokalariArma>() != null && sortzailea != null && sortzailea.Sortuak.Count > 0)
                {
                    kontrola = new GameObject("PistolaV2Kontrola").AddComponent<PistolaV2Kontrola>();
                    kontrola.Hasi(AssetDatabase.LoadAssetAtPath<GameObject>(EmpPistolaV2Tresna.Aurrefab));
                }

                return;
            }

            if (kontrola.Amaituta)
            {
                PvAmaitu(kontrola.Lerroak);
            }
        }

        private static void PvAmaitu(List<string> lerroak)
        {
            EditorApplication.update -= PvEguneratu;
            Application.logMessageReceived -= PvLog;
            lerroak.Add(PvErroreak.Count == 0 ? "ONDO: Play-n 0 errore/salbuespen log-ean" : $"HUTS: Play-n {PvErroreak.Count} errore: {string.Join(" | ", PvErroreak)}");
            var informea = new Informea("PistolaV2Proba", PvMarka, "A5: EMP pistola v2 eskuan (04_BorrokaProba, Play)", BorrokaTresna.ProbaEszena, "Borroka");
            informea.Atala("Emaitzak", lerroak);
            int hutsak = lerroak.Count(l => l.StartsWith("HUTS", StringComparison.Ordinal));
            if (hutsak == 0)
            {
                informea.AmaituOndo($"{lerroak.Count(l => l.StartsWith("ONDO", StringComparison.Ordinal))} egiaztapen, 0 huts");
            }
            else
            {
                informea.AmaituErrorearekin($"{hutsak} huts");
            }

            EditorApplication.isPlaying = false;
            EditorApplication.Exit(hutsak == 0 ? 0 : 1);
        }

        private sealed class PistolaV2Kontrola : MonoBehaviour
        {
            private const BindingFlags Pribatua = BindingFlags.Instance | BindingFlags.NonPublic;
            private static readonly MethodInfo MugituM = typeof(EsploratzaileKontrola).GetMethod("Mugitu", Pribatua);
            private static readonly MethodInfo KameraM = typeof(EsploratzaileKontrola).GetMethod("LateUpdate", Pribatua);
            private static readonly MethodInfo ModuaM = typeof(EsploratzaileKontrola).GetMethod("KameraModuaEzarri", Pribatua);

            public readonly List<string> Lerroak = new List<string>();
            public bool Amaituta;
            private GameObject _v2;
            private EsploratzaileKontrola _kontrola;
            private CharacterController _cc;
            private JokalariArma _arma;
            private BorrokaHud _hud;
            private Animator _an;
            private Camera _kamera;
            private Camera _gertukoa;
            private string _kapturak;

            private void Oharra(string izena, bool ondo, string x = "") => Lerroak.Add($"{(ondo ? "ONDO" : "HUTS")}: {izena}{(string.IsNullOrEmpty(x) ? string.Empty : $" ({x})")}");

            public void Hasi(GameObject v2)
            {
                _v2 = v2;
                DontDestroyOnLoad(gameObject);
                StartCoroutine(Exekutatu());
            }

            private void MuguFotograma()
            {
                MugituM.Invoke(_kontrola, new object[] { null });
                KameraM.Invoke(_kontrola, null);
            }

            private IEnumerator Itxaron(float s)
            {
                float amaiera = Time.time + s;
                while (Time.time < amaiera)
                {
                    MuguFotograma();
                    yield return null;
                }
            }

            /// <summary>Kamera bat RenderTexture-ra; HUD-a ScreenSpaceCamera moduan sartzen da (erretikula ikusteko) kamera nagusian bakarrik.</summary>
            private void Argazkia(string izena, Camera kamera, bool hud = false)
            {
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Canvas oihala = hud && _hud != null ? _hud.Oihala : null;
                RenderMode aurrekoa = oihala != null ? oihala.renderMode : RenderMode.ScreenSpaceOverlay;
                if (oihala != null)
                {
                    oihala.renderMode = RenderMode.ScreenSpaceCamera;
                    oihala.worldCamera = kamera;
                    oihala.planeDistance = 0.5f;
                    Canvas.ForceUpdateCanvases();
                }

                kamera.targetTexture = rt;
                kamera.Render();
                RenderTexture.active = rt;
                var irudia = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                irudia.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                irudia.Apply();
                RenderTexture.active = null;
                kamera.targetTexture = null;
                if (oihala != null)
                {
                    oihala.worldCamera = null;
                    oihala.renderMode = aurrekoa;
                }

                QaKapturak.Gorde(irudia.EncodeToPNG(), _kapturak, $"neutro_{izena}.png");
                Destroy(irudia);
                rt.Release();
                Destroy(rt);
            }

            /// <summary>Eskuko kamera: jokalariaren eskuinetik eta apur bat aurretik, pistolari begira.</summary>
            private void GertukoaKokatu(float aurrera, float alboa, float gora, float fov)
            {
                Transform j = _cc.transform;
                Vector3 helburua = _arma.Pistola.transform.position + _arma.Pistola.transform.forward * 0.06f;
                _gertukoa.transform.position = helburua + j.right * alboa + j.forward * aurrera + Vector3.up * gora;
                _gertukoa.transform.LookAt(helburua);
                _gertukoa.fieldOfView = fov;
            }

            private IEnumerator Saioa(string aurrizkia)
            {
                EmpPistolaBisuala p = _arma.Pistola;
                Transform eskua = _an.GetBoneTransform(HumanBodyBones.RightHand);
                Oharra($"{aurrizkia}: pistola eskuan", p != null && Vector3.Distance(p.transform.position, eskua.position) < 0.15f,
                    p != null ? $"{p.name}, {Vector3.Distance(p.transform.position, eskua.position):0.000} m" : "pistolarik ez");
                Renderer[] rr = p.GetComponentsInChildren<Renderer>().Where(r => !(r is LineRenderer) && !(r is ParticleSystemRenderer)).ToArray();
                string[] okerrak = rr.SelectMany(r => r.sharedMaterials.Select(m => m == null ? $"{r.name}: null" : !m.shader.isSupported ? $"{r.name}: {m.shader.name}" : null)).Where(s => s != null).ToArray();
                Oharra($"{aurrizkia}: materialak (null-ik eta magentarik ez)", rr.Length > 0 && okerrak.Length == 0, $"{rr.Length} errendatzaile {string.Join(", ", okerrak)}");
                Vector3 muturLokala = p.transform.InverseTransformPoint(p.Mutura.position);
                Oharra($"{aurrizkia}: muturra kanoiaren aurrean (+Z lokala)", muturLokala.z > 0.1f && Mathf.Abs(muturLokala.x) < 0.01f, $"{muturLokala.x:0.000} {muturLokala.y:0.000} {muturLokala.z:0.000}");

                yield return Itxaron(1f);
                GertukoaKokatu(0.35f, 0.75f, 0.12f, 30f);
                Argazkia($"{aurrizkia}_01_eskuan", _gertukoa);
                Transform bularra = _an.GetBoneTransform(HumanBodyBones.Chest);
                _gertukoa.transform.position = bularra.position + _cc.transform.forward * 2.3f + _cc.transform.right * 1.3f + Vector3.up * 0.15f;
                _gertukoa.transform.LookAt(bularra.position + Vector3.down * 0.15f);
                _gertukoa.fieldOfView = 38f;
                Argazkia($"{aurrizkia}_02_hypjo", _gertukoa);

                _arma.Apuntatu(true);
                yield return Itxaron(0.9f);
                Argazkia($"{aurrizkia}_03_apuntatu_3p", _kamera, hud: true);
                GertukoaKokatu(0.55f, 0.85f, 0.18f, 32f);
                Argazkia($"{aurrizkia}_04_apuntatu_alboa", _gertukoa);

                TiroEmaitza e = _arma.TiroEgin();
                yield return null;
                LineRenderer izpia = p.GetComponentsInChildren<LineRenderer>(true).FirstOrDefault();
                bool izpiaOndo = izpia != null && izpia.enabled && Vector3.Distance(izpia.GetPosition(0), p.Mutura.position) < 0.03f;
                Oharra($"{aurrizkia}: tiroa, izpia muturretik", e == TiroEmaitza.Tiro && izpiaOndo,
                    izpia != null ? $"{e}, izpia {(izpia.enabled ? "piztuta" : "itzalita")}, hasiera-muturra {Vector3.Distance(izpia.GetPosition(0), p.Mutura.position):0.000} m" : e.ToString());
                Argazkia($"{aurrizkia}_05_tiroa_alboa", _gertukoa);
                Argazkia($"{aurrizkia}_06_tiroa_3p", _kamera, hud: true);
                _arma.Apuntatu(false);
                yield return Itxaron(0.8f);
            }

            private IEnumerator Exekutatu()
            {
                _kontrola = FindAnyObjectByType<EsploratzaileKontrola>();
                _cc = _kontrola.GetComponent<CharacterController>();
                _arma = _kontrola.GetComponent<JokalariArma>();
                _hud = FindAnyObjectByType<BorrokaHud>();
                _kamera = _kontrola.Kamera;
                _an = _kontrola.Bisuala != null ? _kontrola.Bisuala.Animatzailea : null;
                foreach (Etsaia e in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
                {
                    e.AdimenaGelditu = true;
                }

                _kapturak = QaKapturak.Azpikarpeta("A5_PistolaV2");
                _gertukoa = new GameObject("PistolaV2_Kamera").AddComponent<Camera>();
                _gertukoa.enabled = false;
                _gertukoa.nearClipPlane = 0.02f;
                _kontrola.enabled = false;
                ModuaM.Invoke(_kontrola, new object[] { true });
                _cc.enabled = false;
                _cc.transform.SetPositionAndRotation(new Vector3(0f, 0f, -2f), Quaternion.Euler(0f, 20f, 0f));
                _cc.enabled = true;
                Physics.SyncTransforms();
                yield return Itxaron(0.5f);

                Oharra("Jokalaria HypJo-rekin, armarekin eta animatzailearekin", _an != null && _arma != null && _arma.Pistola != null && _hud != null);
                Oharra("PF_EmpPistola_v2 aurrefabrikatua badago", _v2 != null && _v2.GetComponent<EmpPistolaBisuala>() != null);
                if (_an == null || _arma == null || _arma.Pistola == null || _v2 == null)
                {
                    Amaituta = true;
                    yield break;
                }

                // A6: v2 da jokoko pistola; aurrekoa babeskopia da (Resources/Borroka/PF_EmpPistola). Konparaziorako, aurrekoa jarri eta itzuli.
                Oharra("Hasieran v2 pistola (JokalariArma.PistolaBidea)", _arma.Pistola.name == "PF_EmpPistola_v2", _arma.Pistola.name);
                GameObject zaharra = Resources.Load<GameObject>(JokalariArma.PistolaBideaZaharra);
                Oharra("Aurreko pistola babeskopia gisa (Resources)", zaharra != null && _arma.PistolaEreduaJarri(zaharra));
                yield return null;
                yield return Saioa("a_gaur");
                Oharra("v2 eredua berriro jarri (PistolaEreduaJarri)", _arma.PistolaEreduaJarri(_v2));
                yield return null;
                Oharra("Pistola bakarra eskuan (aurrekoa kenduta)", _an.GetBoneTransform(HumanBodyBones.RightHand).GetComponentsInChildren<EmpPistolaBisuala>(true).Length == 1);
                yield return Saioa("b_v2");
                Amaituta = true;
            }
        }
    }
}
