using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.3: postprozesua eta jokalariaren argiak eszena neutroan (04_BorrokaProba: aktibo propioak, HypJo CC BY): gris-karta (albedo ezagunak) eta HypJo,
    /// bi egoeratan (pasillo iluna: giroa ≈ 0,01, A10.0-ko pasilloen SH-a; sala: giroa 0,1 eta gako-argi bat). Aldaerak: A9 eta proposamena, postprozesuan
    /// eta kasko-argian. Dena memorian: ez da eszenarik edo aktiborik gordetzen. Argazkiak agenteak aztertu ditzake (Asset Store-ko aktiborik ez).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private static readonly float[] A10Albedoak = { 0.03f, 0.06f, 0.12f, 0.2f, 0.35f, 0.5f, 0.8f };

        public static void BatchA10Neutroa()
        {
            int kodea = 1;
            try
            {
                string irteera = A10Argumentua("-eclipseIrteera", null) ?? throw new ArgumentException("Erabili: -eclipseIrteera <karpeta>");
                Directory.CreateDirectory(irteera);
                Scene eszena = EditorSceneManager.OpenScene("Assets/_Eclipse/Eszenak/Proba/04_BorrokaProba.unity", OpenSceneMode.Single);

                // Eszenaren argi eta bolumen propioak itzali (egoera kontrolatua), memorian bakarrik.
                foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    l.enabled = false;
                }

                foreach (Volume v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                {
                    v.enabled = false;
                }

                var erroa = new GameObject("A10_Neutroa") { hideFlags = HideFlags.DontSave };
                Vector3 jatorria = new Vector3(0f, 0f, 40f);
                var lurra = GameObject.CreatePrimitive(PrimitiveType.Plane);
                lurra.transform.SetParent(erroa.transform);
                lurra.transform.position = jatorria;
                lurra.transform.localScale = new Vector3(3f, 1f, 3f);
                lurra.GetComponent<Renderer>().sharedMaterial = A10Materiala(0.15f);
                var horma = GameObject.CreatePrimitive(PrimitiveType.Cube);
                horma.transform.SetParent(erroa.transform);
                horma.transform.position = jatorria + new Vector3(0f, 2f, 3f);
                horma.transform.localScale = new Vector3(12f, 4f, 0.2f);
                horma.GetComponent<Renderer>().sharedMaterial = A10Materiala(0.25f);
                for (int i = 0; i < A10Albedoak.Length; i++)
                {
                    var karta = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    karta.name = $"Karta_{A10Albedoak[i]:0.00}";
                    karta.transform.SetParent(erroa.transform);
                    karta.transform.position = jatorria + new Vector3(-2.4f + i * 0.8f, 1.2f, 2.8f);
                    karta.transform.localScale = new Vector3(0.6f, 0.6f, 0.05f);
                    karta.GetComponent<Renderer>().sharedMaterial = A10Materiala(A10Albedoak[i]);
                }

                GameObject hypjo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Jokalaria/PF_Jokalaria_HypJo.prefab"), eszena);
                hypjo.hideFlags = HideFlags.DontSave;
                hypjo.transform.SetPositionAndRotation(jatorria + new Vector3(0.6f, 0f, 1.2f), Quaternion.identity);
                Animator animatzailea = hypjo.GetComponentInChildren<Animator>();
                AnimationClip geldirik = animatzailea != null && animatzailea.runtimeAnimatorController != null
                    ? animatzailea.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
                    : null;
                if (geldirik != null)
                {
                    geldirik.SampleAnimation(animatzailea.gameObject, 0.5f);
                }

                var kameraObjektua = new GameObject("A10_NeutroKamera") { hideFlags = HideFlags.HideAndDontSave };
                Camera kamera = kameraObjektua.AddComponent<Camera>();
                kamera.enabled = false;
                kamera.fieldOfView = 60f;
                kamera.nearClipPlane = 0.05f;
                kamera.allowHDR = true;
                kamera.aspect = 16f / 9f;
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.backgroundColor = Color.black;
                Efektuak.PostProzesua.Aplikatu(kamera);
                // Jokalariaren atzean, sorbaldaren gainetik (jokoaren desplazamendua), HypJo eta karta ikusteko.
                Vector3 burua = hypjo.transform.position + Vector3.up * A10BuruAltuera;
                Quaternion q = Quaternion.Euler(8f, 0f, 0f);
                kamera.transform.SetPositionAndRotation(burua + q * A10Sorbalda, q);

                var fokua = new GameObject("A10_KaskoArgia") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                fokua.type = LightType.Spot;
                fokua.color = new Color(0.86f, 0.94f, 1f);
                fokua.shadows = LightShadows.Soft;
                fokua.shadowStrength = 0.85f;
                fokua.transform.SetPositionAndRotation(hypjo.transform.position + hypjo.transform.rotation * new Vector3(0.18f, 1.5f, 0.45f), Quaternion.LookRotation(Vector3.forward + Vector3.down * 0.12f));
                var betegarria = new GameObject("A10_KameraBetegarria") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                betegarria.type = LightType.Point;
                betegarria.color = new Color(0.55f, 0.7f, 0.85f);
                betegarria.shadows = LightShadows.None;
                betegarria.transform.position = kamera.transform.position + kamera.transform.forward * 0.3f;
                const uint JokalariGeruza = 1u << 1;
                foreach (Renderer r in hypjo.GetComponentsInChildren<Renderer>(true))
                {
                    r.renderingLayerMask |= JokalariGeruza;
                }

                var pertsonaia = new GameObject("A10_PertsonaiaArgia") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                pertsonaia.type = LightType.Point;
                pertsonaia.color = new Color(0.8f, 0.88f, 1f);
                pertsonaia.intensity = 1.2f;
                pertsonaia.range = 2.4f;
                pertsonaia.shadows = LightShadows.None;
                pertsonaia.renderingLayerMask = (int)JokalariGeruza;
                pertsonaia.transform.position = hypjo.transform.position + hypjo.transform.rotation * new Vector3(0.15f, 1.7f, -0.9f);
                pertsonaia.enabled = false;
                var gakoa = new GameObject("A10_SalaArgia") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                gakoa.type = LightType.Point;
                gakoa.color = new Color(1f, 0.85f, 0.65f);
                gakoa.range = 12f;
                gakoa.shadows = LightShadows.Soft;
                gakoa.transform.position = jatorria + new Vector3(-1.5f, 3.6f, 0.5f);

                // Postprozesu-aldaera: profil-kopia memorian, lehentasun handiagoarekin.
                VolumeProfile jatorrizkoa = Resources.Load<VolumeProfile>(Efektuak.PostProzesua.ProfilBidea);
                // Ez klonatu: osagai berriak, aldatzen diren parametroak bakarrik gainidatzita; gainerakoa VP_Eclipse-tik dator (lehentasuna 10).
                VolumeProfile proposamena = ScriptableObject.CreateInstance<VolumeProfile>();
                ColorAdjustments ca = proposamena.Add<ColorAdjustments>();
                Vignette vg = proposamena.Add<Vignette>();
                FilmGrain fg = proposamena.Add<FilmGrain>();
                Bloom bl = proposamena.Add<Bloom>();
                jatorrizkoa.TryGet(out ColorAdjustments ca0);
                jatorrizkoa.TryGet(out Vignette vg0);
                jatorrizkoa.TryGet(out FilmGrain fg0);
                jatorrizkoa.TryGet(out Bloom bl0);
                void Aldaera(bool kontrastea, bool bloom, bool binieta)
                {
                    ca.contrast.overrideState = kontrastea;
                    ca.contrast.value = 4f;
                    bl.threshold.overrideState = bloom;
                    bl.threshold.value = 1.15f;
                    bl.intensity.overrideState = bloom;
                    bl.intensity.value = 0.5f;
                    vg.intensity.overrideState = binieta;
                    vg.intensity.value = 0.18f;
                    fg.intensity.overrideState = binieta;
                    fg.intensity.value = 0.12f;
                }
                var bolumenObjektua = new GameObject("A10_PostProposamena") { hideFlags = HideFlags.DontSave };
                Volume bolumena = bolumenObjektua.AddComponent<Volume>();
                bolumena.isGlobal = true;
                bolumena.priority = 50f;
                bolumena.sharedProfile = proposamena;

                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var irudia = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                var lerroak = new List<string> { "egoera,postprozesua,kaskoa,hypjo_luminantzia," + string.Join(",", A10Albedoak.Select(a => $"karta_{a:0.00}")) };
                foreach ((string egoera, float giroa, bool sala) in new[] { ("korridorea", 0.01f, false), ("sala", 0.10f, true) })
                {
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = new Color(giroa, giroa, giroa);
                    RenderSettings.fog = false;
                    gakoa.enabled = sala;
                    gakoa.intensity = 3f;
                    foreach ((string postIzena, bool post, bool kontr, bool bloom, bool bin) in new[]
                             { ("A9", false, false, false, false), ("kontrastea4", true, true, false, false), ("bloom", true, false, true, false), ("binieta-alea", true, false, false, true), ("proposamena", true, true, true, true) })
                    {
                        bolumena.enabled = post;
                        Aldaera(kontr, bloom, bin);
                        foreach ((string kaskoIzena, float fInt, float fBarne, float fKanpo, float fTartea, float bInt, float bTartea) in new[]
                                 { ("A9", 5.5f, 26f, 62f, 16f, 0.7f, 6.5f), ("proposamena", 4.5f, 40f, 70f, 14f, 1.0f, 7.5f), ("leuna", 3.8f, 45f, 75f, 14f, 1.0f, 7.5f), ("leuna+pertsonaia", 3.8f, 45f, 75f, 14f, 1.0f, 7.5f) })
                        {
                            pertsonaia.enabled = kaskoIzena.EndsWith("pertsonaia", StringComparison.Ordinal);
                            fokua.intensity = fInt;
                            fokua.innerSpotAngle = fBarne;
                            fokua.spotAngle = fKanpo;
                            fokua.range = fTartea;
                            betegarria.intensity = bInt;
                            betegarria.range = bTartea;
                            kamera.targetTexture = rt;
                            // Berotzeko bi render (baztertuak): lehen fotogramak itzal-atlasa eta bolumen-pila osatu gabe ditu (A10.3: lehen neurketa okerra).
                            kamera.Render();
                            kamera.Render();
                            kamera.Render();
                            RenderTexture.active = rt;
                            irudia.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false);
                            irudia.Apply(false);
                            RenderTexture.active = null;
                            kamera.targetTexture = null;
                            File.WriteAllBytes(Path.Combine(irteera, $"neutroa_{egoera}_post-{postIzena}_kaskoa-{kaskoIzena}.png"), irudia.EncodeToPNG());

                            // Neurketak: karta bakoitzaren erdiko pixela; HypJo-ren bularra (pantailako proiekzioa).
                            var balioak = new List<string>();
                            foreach (float a in A10Albedoak)
                            {
                                Vector3 sp = Vector3.Scale(kamera.WorldToViewportPoint(GameObject.Find($"Karta_{a:0.00}").transform.position + new Vector3(0f, 0f, -0.03f)), new Vector3(1920f, 1080f, 1f));
                                balioak.Add(A10PixelLum(irudia, sp).ToString("0.000", CultureInfo.InvariantCulture));
                            }

                            Vector3 bularra = Vector3.Scale(kamera.WorldToViewportPoint(hypjo.transform.position + Vector3.up * 1.25f), new Vector3(1920f, 1080f, 1f));
                            lerroak.Add($"{egoera},{postIzena},{kaskoIzena},{A10PixelLum(irudia, bularra).ToString("0.000", CultureInfo.InvariantCulture)},{string.Join(",", balioak)}");
                        }
                    }
                }

                File.WriteAllLines(Path.Combine(irteera, "A10_neutroa_neurketak.csv"), lerroak);
                rt.Release();
                Debug.Log($"{A10Marka}_NEUTROA_OK {lerroak.Count - 1} argazki → {irteera}");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10Marka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        private static Material A10Materiala(float albedo)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
            Color c = new Color(albedo, albedo, albedo).gamma;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.2f);
            return m;
        }

        /// <summary>Pantailako puntu baten inguruko 5×5 pixelen luminantzia (sRGB 0–1).</summary>
        private static float A10PixelLum(Texture2D irudia, Vector3 pantaila)
        {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(pantaila.x), 2, irudia.width - 3);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(pantaila.y), 2, irudia.height - 3);
            float batura = 0f;
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    Color c = irudia.GetPixel(x0 + dx, y0 + dy);
                    batura += 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                }
            }

            return batura / 25f;
        }
    }
}
