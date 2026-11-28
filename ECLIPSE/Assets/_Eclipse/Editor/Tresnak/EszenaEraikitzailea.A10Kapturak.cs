using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.3: argazki alderagarriak (A9 / A10), Ion-ek berrikusteko. Posizio berak (A10 auditoriako lagin-puntuak, bolumen bakoitzeko
    /// erdigunetik hurbilena), jokoaren kamera (FOV 60, HDR, postprozesua, DISTIRA 0, 1920×1080), HypJo puntuan eta haren argiak
    /// (kasko-fokua eta betegarria, JokalariArgia-ren balio berak). Irudiak gordetzen dira (Asset Store-ko aktiboak ageri dira: agenteak ez ditu irekitzen);
    /// zenbakiak bakarrik aztertzen dira: HypJo-ren eta irudiaren luminantzia. Ez du eszena gordetzen.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        public static void BatchA10Kapturak()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string irteera = A10Argumentua("-eclipseIrteera", null) ?? throw new ArgumentException("Erabili: -eclipseIrteera <karpeta>");
                string etiketa = A10Argumentua("-eclipseA10Etiketa", "A9");
                Directory.CreateDirectory(irteera);
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                Transform geometria = SemeaBilatu(erroa.transform, Geometria);
                List<A10Bolumena> bolumenak = A10Bolumenak(erroa, geometria);
                Physics.SyncTransforms();
                List<A10Puntua> puntuak = A10Laginak(bolumenak, 3f);

                // Bolumen eta maila bakoitzeko puntu bat (erdigunetik hurbilena), ordena egonkorrean.
                var hautatuak = puntuak.GroupBy(p => $"{p.Bol.Izena}|{A10Maila(p)}").OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => g.OrderBy(p => (new Vector2(p.Oinak.x, p.Oinak.z) - new Vector2(p.Bol.Kaxa.center.x, p.Bol.Kaxa.center.z)).sqrMagnitude).First())
                    .Where(p => !p.Bol.Izena.StartsWith("Pasilloa_", StringComparison.Ordinal)).ToList();

                GameObject prefaba = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Jokalaria/PF_Jokalaria_HypJo.prefab");
                var hypjo = (GameObject)PrefabUtility.InstantiatePrefab(prefaba, eszena);
                hypjo.hideFlags = HideFlags.DontSave;
                const int HypJoGeruza = 31;
                foreach (Transform t in hypjo.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = HypJoGeruza;
                }

                Animator animatzailea = hypjo.GetComponentInChildren<Animator>();
                AnimationClip geldirik = animatzailea != null && animatzailea.runtimeAnimatorController != null
                    ? animatzailea.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
                    : null;

                var kameraObjektua = new GameObject("A10_KapturaKamera") { hideFlags = HideFlags.HideAndDontSave };
                Camera kamera = kameraObjektua.AddComponent<Camera>();
                kamera.enabled = false;
                kamera.fieldOfView = 60f;
                kamera.nearClipPlane = 0.05f;
                kamera.allowHDR = true;
                kamera.allowMSAA = false;
                kamera.aspect = 16f / 9f;
                Efektuak.PostProzesua.Aplikatu(kamera);

                // JokalariArgia-ren balio berak (A9).
                Light fokua = new GameObject("A10_KaskoArgia") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
                fokua.type = LightType.Spot;
                fokua.color = new Color(0.86f, 0.94f, 1f);
                fokua.intensity = 5.5f;
                fokua.range = 16f;
                fokua.spotAngle = 62f;
                fokua.innerSpotAngle = 26f;
                fokua.shadows = LightShadows.Soft;
                fokua.shadowStrength = 0.85f;
                fokua.shadowNearPlane = 0.2f;
                Light betegarria = new GameObject("A10_KameraBetegarria") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
                betegarria.type = LightType.Point;
                betegarria.color = new Color(0.55f, 0.7f, 0.85f);
                betegarria.intensity = 0.7f;
                betegarria.range = 6.5f;
                betegarria.shadows = LightShadows.None;

                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var irudia = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                var maskara = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                var lerroak = new List<string> { "etiketa,zenbakia,bolumena,maila,x,y,z,yaw,hypjo_luminantzia,irudiaren_luminantzia,hypjo_pixelak" };
                int n = 0;
                foreach (A10Puntua p in hautatuak)
                {
                    n++;
                    Vector3 burua = p.Oinak + Vector3.up * A10BuruAltuera;
                    Vector3 norabidea = p.Bol.Kaxa.center - p.Oinak;
                    norabidea.y = 0f;
                    if (p.Bol.Izena.StartsWith("C_Pasilloa_", StringComparison.Ordinal))
                    {
                        norabidea = p.Bol.Kaxa.size.x >= p.Bol.Kaxa.size.z ? Vector3.right : Vector3.forward;
                    }

                    float yaw = norabidea.sqrMagnitude > 0.01f ? Quaternion.LookRotation(norabidea).eulerAngles.y : 0f;
                    Quaternion q = Quaternion.Euler(10f, yaw, 0f);
                    Physics.queriesHitBackfaces = false;
                    Vector3 kokapena = A10KameraKokapena(burua, q, out _, out _);
                    kamera.transform.SetPositionAndRotation(kokapena, q);
                    hypjo.transform.SetPositionAndRotation(p.Oinak, Quaternion.Euler(0f, yaw, 0f));
                    if (geldirik != null)
                    {
                        geldirik.SampleAnimation(animatzailea.gameObject, 0.5f);
                    }

                    fokua.transform.position = p.Oinak + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.18f, 1.5f, 0.45f);
                    fokua.transform.rotation = q;
                    betegarria.transform.position = kokapena + q * new Vector3(0f, 0f, 0.3f);

                    kamera.cullingMask = ~0;
                    kamera.clearFlags = CameraClearFlags.Skybox;
                    kamera.targetTexture = rt;
                    kamera.Render();
                    RenderTexture.active = rt;
                    irudia.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false);
                    irudia.Apply(false);

                    // HypJo-ren maskara: bere geruza bakarrik, atzealde beltzarekin eta giro-argi zuriarekin (pasillo ilunetan ere maskara osoa izateko).
                    Renderer[] hypjoRenderrak = hypjo.GetComponentsInChildren<Renderer>(true);
                    var probeak = hypjoRenderrak.Select(r => r.lightProbeUsage).ToArray();
                    Color giroa = RenderSettings.ambientLight;
                    UnityEngine.Rendering.AmbientMode giroModua = RenderSettings.ambientMode;
                    bool lainoa = RenderSettings.fog;
                    foreach (Renderer r in hypjoRenderrak)
                    {
                        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    }

                    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                    RenderSettings.ambientLight = Color.white;
                    RenderSettings.fog = false;
                    kamera.cullingMask = 1 << HypJoGeruza;
                    kamera.clearFlags = CameraClearFlags.SolidColor;
                    kamera.backgroundColor = Color.black;
                    kamera.Render();
                    maskara.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false);
                    RenderTexture.active = null;
                    kamera.targetTexture = null;
                    for (int i = 0; i < hypjoRenderrak.Length; i++)
                    {
                        hypjoRenderrak[i].lightProbeUsage = probeak[i];
                    }

                    RenderSettings.ambientMode = giroModua;
                    RenderSettings.ambientLight = giroa;
                    RenderSettings.fog = lainoa;

                    Color32[] a = irudia.GetPixels32();
                    Color32[] m = maskara.GetPixels32();
                    double hLum = 0, iLum = 0;
                    int hPix = 0;
                    for (int i = 0; i < a.Length; i++)
                    {
                        double l = (0.2126 * a[i].r + 0.7152 * a[i].g + 0.0722 * a[i].b) / 255.0;
                        iLum += l;
                        if (m[i].r + m[i].g + m[i].b > 6)
                        {
                            hLum += l;
                            hPix++;
                        }
                    }

                    string izena = $"{etiketa}_{n:00}_{p.Bol.Izena}_{A10Maila(p)}.png";
                    File.WriteAllBytes(Path.Combine(irteera, izena), irudia.EncodeToPNG());
                    lerroak.Add(string.Join(",", etiketa, n, A10Csv(p.Bol.Izena), A10Maila(p), F(p.Oinak.x), F(p.Oinak.y), F(p.Oinak.z), F(yaw),
                        (hPix > 0 ? hLum / hPix : 0).ToString("0.0000", CultureInfo.InvariantCulture), (iLum / a.Length).ToString("0.0000", CultureInfo.InvariantCulture), hPix));
                }

                rt.Release();
                UnityEngine.Object.DestroyImmediate(irudia);
                UnityEngine.Object.DestroyImmediate(maskara);
                UnityEngine.Object.DestroyImmediate(kameraObjektua);
                UnityEngine.Object.DestroyImmediate(fokua.gameObject);
                UnityEngine.Object.DestroyImmediate(betegarria.gameObject);
                UnityEngine.Object.DestroyImmediate(hypjo);
                File.WriteAllLines(Path.Combine(irteera, $"A10_{d.Aurrizkia}_kapturak_{etiketa}.csv"), lerroak);
                Debug.Log($"{A10Marka}_KAPTURAK_OK {d.Izena} {etiketa}: {n} argazki → {irteera} (agenteak ez ditu irekitzen)");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }
    }
}
