using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eclipse.Borroka;
using Eclipse.Efektuak;
using Eclipse.Hud;
using Eclipse.Jokoa;
using Eclipse.Misioak;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// QA: jokoaren egoera irakurtzea (DIAGNOSTIKOA: ez du ezer aldatzen) eta gertaeren erregistroa (tiroak, helburuak, kalteak, etsai hilak).
    /// Gertaerak jokoaren berezko ebentuetatik datoz (JokalariArma.TiroEginda, GameEvents.HelburuaBeteta...): behatu egiten dira, ez dira sortzen.
    /// </summary>
    public static class QaEgoera
    {
        public sealed class Gertaera
        {
            public float T;
            public string Mota;
            public bool Ondo;
            public string Xehetasuna;
        }

        private static readonly List<Gertaera> _gertaerak = new List<Gertaera>();
        private static readonly FieldInfo BuruaF = typeof(EsploratzaileKontrola).GetField("_burua", BindingFlags.Instance | BindingFlags.NonPublic);
        private static JokalariArma _arma;
        private static JokalariBizitza _bizitza;
        private static bool _estatikoak;

        public static IReadOnlyList<Gertaera> Gertaerak => _gertaerak;

        /// <summary>Saguaren delta-unitate bakoitzeko graduak (EsploratzaileProba.cs:97: 0,1 × JokoAukerak.Sentikortasuna). Irakurri bakarrik.</summary>
        public static float SaguGraduak => 0.1f * JokoAukerak.Sentikortasuna;

        /// <summary>Mandoaren eskuin-makila osoan graduak segundoko (EsploratzaileProba.cs:100, 276: MandoBegirada × Sentikortasuna).</summary>
        public static float MandoGraduakSegundoko => 170f * JokoAukerak.Sentikortasuna;

        public static int Kopurua(string mota, bool ondoBakarrik = false) => _gertaerak.Count(g => g.Mota == mota && (!ondoBakarrik || g.Ondo));

        public static Gertaera Azkena(string mota) => _gertaerak.LastOrDefault(g => g.Mota == mota);

        /// <summary>Jokoaren ebentuetara harpidetu (idenpotentea; eszena aldatzean jokalari berriarenera).</summary>
        public static void Harpidetu()
        {
            if (!_estatikoak)
            {
                GameEvents.HelburuaBeteta += HelburuaBeteta;
                Etsaia.EdozeinHil += EtsaiaHil;
                _estatikoak = true;
            }

            JokalariArma arma = UnityEngine.Object.FindAnyObjectByType<JokalariArma>();
            if (!ReferenceEquals(arma, _arma))
            {
                if (!ReferenceEquals(_arma, null))
                {
                    _arma.TiroEginda -= TiroEginda;
                }

                _arma = arma;
                if (arma != null)
                {
                    arma.TiroEginda += TiroEginda;
                }
            }

            JokalariBizitza bizitza = arma != null ? arma.GetComponent<JokalariBizitza>() : null;
            if (!ReferenceEquals(bizitza, _bizitza))
            {
                if (!ReferenceEquals(_bizitza, null))
                {
                    _bizitza.KalteaJasoDu -= KalteaJasoDu;
                }

                _bizitza = bizitza;
                if (bizitza != null)
                {
                    bizitza.KalteaJasoDu += KalteaJasoDu;
                }
            }
        }

        public static void HarpidetzaKendu()
        {
            if (_estatikoak)
            {
                GameEvents.HelburuaBeteta -= HelburuaBeteta;
                Etsaia.EdozeinHil -= EtsaiaHil;
                _estatikoak = false;
            }

            if (!ReferenceEquals(_arma, null))
            {
                _arma.TiroEginda -= TiroEginda;
            }

            if (!ReferenceEquals(_bizitza, null))
            {
                _bizitza.KalteaJasoDu -= KalteaJasoDu;
            }

            _arma = null;
            _bizitza = null;
        }

        public static void GertaerakGarbitu() => _gertaerak.Clear();

        private static void Gehitu(string mota, bool ondo, string xehetasuna) =>
            _gertaerak.Add(new Gertaera { T = Time.unscaledTime, Mota = mota, Ondo = ondo, Xehetasuna = xehetasuna });

        private static void TiroEginda(TiroInfo t) =>
            Gehitu("tiroa", t.Jo != null && !t.Oztopatuta,
                $"jo={(t.Jo is Component c ? Bidea(c.transform) : t.Jo != null ? t.Jo.GetType().Name : "-")} zona={t.Zona} oztopatuta={t.Oztopatuta} " +
                $"kolisioa={(t.Kolisioa != null ? Bidea(t.Kolisioa.transform) : "-")} inpaktua=({t.Inpaktua.x:0.00}, {t.Inpaktua.y:0.00}, {t.Inpaktua.z:0.00})");

        private static void HelburuaBeteta(string id) => Gehitu("helburua", true, id);

        private static void KalteaJasoDu(KalteInfo k) => Gehitu("kaltea", true, $"{k.Kopurua:0.0} ({k.Zona})");

        private static void EtsaiaHil(Etsaia e) => Gehitu("hila", true, e != null ? Bidea(e.transform) : "-");

        // ---------- Irakurketak ----------

        public static EsploratzaileKontrola Jokalaria() => UnityEngine.Object.FindAnyObjectByType<EsploratzaileKontrola>();

        public static Transform Burua(EsploratzaileKontrola j) => BuruaF?.GetValue(j) as Transform;

        public static float[] V(Vector3 v) => new[] { R(v.x), R(v.y), R(v.z) };

        public static float R(float f, int zifrak = 2) => (float)Math.Round(f, zifrak);

        public static string Bidea(Transform t) => t == null ? "-" : t.parent == null ? t.name : $"{Bidea(t.parent)}/{t.name}";

        public static object Laburpena()
        {
            EsploratzaileKontrola j = Jokalaria();
            if (j == null)
            {
                return new { jokalaria = "ez dago", eszena = SceneManager.GetActiveScene().name };
            }

            Vector3 v = j.UnekoAbiadura;
            return new
            {
                pos = V(j.transform.position),
                yaw = R(j.BegiradaYaw, 1),
                pitch = R(j.BegiradaPitch, 1),
                makurtuta = j.Makurtuta,
                altuera = R(j.UnekoAltuera),
                lurrean = j.Lurrean,
                abiaduraHoriz = R(new Vector2(v.x, v.z).magnitude),
                hirugarrena = j.HirugarrenPertsona,
            };
        }

        public static object Osoa()
        {
            Harpidetu();
            EsploratzaileKontrola j = Jokalaria();
            JokalariArma arma = UnityEngine.Object.FindAnyObjectByType<JokalariArma>();
            JokalariBizitza bizitza = arma != null ? arma.GetComponent<JokalariBizitza>() : null;
            LevelManager km = UnityEngine.Object.FindAnyObjectByType<LevelManager>();
            HudKudeatzailea hud = UnityEngine.Object.FindAnyObjectByType<HudKudeatzailea>();
            JokalariArgia argia = UnityEngine.Object.FindAnyObjectByType<JokalariArgia>();
            MisioLogika logika = km != null ? km.Logika : null;
            return new
            {
                t = R(Time.unscaledTime),
                frame = Time.frameCount,
                eszena = SceneManager.GetActiveScene().name,
                misioa = km == null ? null : new
                {
                    izena = km.MisioIzena,
                    fasea = logika?.UnekoFasea,
                    faseak = logika?.FaseKopurua,
                    deskribapena = logika?.UnekoDeskribapena,
                    beteak = logika?.FasekoBeteak,
                    guztiak = logika?.FasekoGuztiak,
                    helburuak = logika?.UnekoHelburuak().Select(h => new { id = h, beteta = logika.BetetaDago(h) }).ToArray(),
                    amaituta = km.MisioaAmaituta,
                },
                jokalaria = j == null ? null : Laburpena(),
                bizitza = bizitza == null ? null : new { unekoa = R(bizitza.Logika.Unekoa, 1), gehienez = R(bizitza.Logika.Gehienez, 1), bizirik = bizitza.Bizirik, heriotzak = bizitza.Heriotzak },
                arma = arma == null ? null : new
                {
                    aktiboa = arma.Aktiboa.ToString(),
                    fusilaDu = arma.FusilaDu,
                    kargadorean = arma.UnekoLogika.Kargadorean,
                    erreserba = arma.UnekoLogika.Erreserba,
                    tamaina = arma.UnekoLogika.KargadoreTamaina,
                    birkargatzen = arma.UnekoLogika.Birkargatzen,
                    apuntatzen = arma.Apuntatzen,
                    aldatzen = arma.Aldatzen,
                },
                kaskoArgia = argia != null && argia.Piztuta,
                hud = hud == null ? null : new { modua = hud.Modua.ToString(), eAbisua = hud.EAbisua, helburua = hud.HelburuTestua, oharra = hud.OharTestua },
                pausan = JokoMenua.PausanDago,
                kurtsorea = Cursor.lockState.ToString(),
                sarrera = new { ezarpenakAldatuta = QaSarrera.EzarpenakAldatuta, teklak = QaSarrera.SakatutakoTeklak.Select(k => k.ToString()).ToArray(), gailuak = QaSarrera.Gailuak() },
                gertaerak = new
                {
                    tiroak = Kopurua("tiroa"),
                    jo = Kopurua("tiroa", true),
                    helburuak = Kopurua("helburua"),
                    kalteak = Kopurua("kaltea"),
                    hilak = Kopurua("hila"),
                },
            };
        }

        // ---------- Bidea (NavMesh) ----------

        /// <summary>NavMesh bidea (izkinak) nondik nora; agente-mota guztiak probatzen dira. Ez badago, zuzeneko lerroa.</summary>
        public static Vector3[] BideaKalkulatu(Vector3 nondik, Vector3 nora)
        {
            var bidea = new NavMeshPath();
            int motak = NavMesh.GetSettingsCount();
            for (int i = 0; i < Mathf.Max(1, motak); i++)
            {
                var iragazkia = new NavMeshQueryFilter { agentTypeID = motak > 0 ? NavMesh.GetSettingsByIndex(i).agentTypeID : 0, areaMask = NavMesh.AllAreas };
                if (NavMesh.SamplePosition(nondik, out NavMeshHit a, 2.5f, iragazkia) && NavMesh.SamplePosition(nora, out NavMeshHit b, 2.5f, iragazkia)
                    && NavMesh.CalculatePath(a.position, b.position, iragazkia, bidea) && bidea.status == NavMeshPathStatus.PathComplete && bidea.corners.Length > 0)
                {
                    return bidea.corners.Skip(1).Append(nora).ToArray();
                }
            }

            return new[] { nora };
        }

        // ---------- Helburuak: terminalak eta etsaiak ----------

        /// <summary>Terminal hurbilena: lehenik uneko fasekoa eta bete gabea; bestela edozein.</summary>
        public static MisioTerminala TerminalHurbilena()
        {
            EsploratzaileKontrola j = Jokalaria();
            if (j == null)
            {
                return null;
            }

            LevelManager km = UnityEngine.Object.FindAnyObjectByType<LevelManager>();
            MisioLogika logika = km != null ? km.Logika : null;
            MisioTerminala[] denak = UnityEngine.Object.FindObjectsByType<MisioTerminala>(FindObjectsInactive.Exclude);
            IEnumerable<MisioTerminala> hautagaiak = denak;
            if (logika != null)
            {
                IReadOnlyList<string> unekoak = logika.UnekoHelburuak();
                MisioTerminala[] fasekoak = denak.Where(t => unekoak.Contains(t.Helburua) && !logika.BetetaDago(t.Helburua)).ToArray();
                if (fasekoak.Length > 0)
                {
                    hautagaiak = fasekoak;
                }
            }

            return hautagaiak.OrderBy(t => (t.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
        }

        /// <summary>
        /// Etsai bizi ikusgai hurbilena eta haren jomuga (burua lehenik, gero enborra), robotaren irizpide bera
        /// (EszenaEraikitzailea.MailaProba.cs, RobotKontrola.Borrokatu): kameratik ≤ muga, Linecast garbia 2. geruza gabe, edo oso hurbil.
        /// </summary>
        public static bool EtsaiHurbilena(float muga, out Etsaia etsaia, out Collider zona)
        {
            etsaia = null;
            zona = null;
            EsploratzaileKontrola j = Jokalaria();
            Camera kamera = j != null ? j.Kamera : null;
            if (kamera == null)
            {
                return false;
            }

            float onena = muga;
            foreach (Etsaia e in UnityEngine.Object.FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
            {
                if (!e.Bizirik)
                {
                    continue;
                }

                foreach (KalteZona z in new[] { KalteZona.Burua, KalteZona.Enborra })
                {
                    Collider k = e.GetComponentsInChildren<KalteZonaKolisioa>().FirstOrDefault(x => x.Zona == z)?.GetComponent<Collider>();
                    if (k == null || !k.enabled)
                    {
                        continue;
                    }

                    Vector3 p = k.bounds.center;
                    float d = Vector3.Distance(kamera.transform.position, p);
                    bool hurbil = Vector3.Distance(j.transform.position, e.transform.position) < 3.5f;
                    bool garbia = !Physics.Linecast(kamera.transform.position, p, out RaycastHit jo, Physics.DefaultRaycastLayers & ~(1 << 2), QueryTriggerInteraction.Ignore)
                                  || jo.collider.transform.IsChildOf(e.transform);
                    if (d < onena && (hurbil || garbia))
                    {
                        onena = d;
                        etsaia = e;
                        zona = k;
                        break;
                    }
                }
            }

            return etsaia != null;
        }

        // ---------- Kamera eta argia (A10-erako neurketak) ----------

        /// <summary>
        /// Kamera geometria barruan edo burutik kamerarako lerroa oztopatuta dagoen (jokoaren kamerak kolisioak erabiltzen ditu;
        /// A10.2-ko kamera-kolisioak barne). Null: ondo. Errendatutako mailen aurkako egiaztapen zehatza A10 auditoriak egiten du.
        /// </summary>
        public static string KameraZeharkatzea(EsploratzaileKontrola j)
        {
            Camera k = j != null ? j.Kamera : null;
            Transform burua = j != null ? Burua(j) : null;
            if (k == null)
            {
                return null;
            }

            Vector3 c = k.transform.position;
            Vector3 b = burua != null ? burua.position : j.transform.position + Vector3.up * 1.65f;
            Collider barruan = Physics.OverlapSphere(c, k.nearClipPlane + 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .FirstOrDefault(x => !x.transform.IsChildOf(j.transform));
            if (barruan != null)
            {
                return $"kamera barruan: {Bidea(barruan.transform)}";
            }

            return Physics.Linecast(b, c, out RaycastHit jo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !jo.collider.transform.IsChildOf(j.transform)
                ? $"burua→kamera oztopatuta: {Bidea(jo.collider.transform)}"
                : null;
        }

        public static object KameraEgiaztatu()
        {
            EsploratzaileKontrola j = Jokalaria();
            if (j == null || j.Kamera == null)
            {
                return new { kamera = "ez dago" };
            }

            Transform burua = Burua(j);
            return new
            {
                kamera = V(j.Kamera.transform.position),
                burua = burua != null ? V(burua.position) : null,
                distantzia = burua != null ? R(Vector3.Distance(burua.position, j.Kamera.transform.position)) : -1f,
                hirugarrena = j.HirugarrenPertsona,
                zeharkatzea = KameraZeharkatzea(j) ?? "ez",
            };
        }

        private static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>
        /// HypJo-k jasotzen duen argia bularraren altueran (1,2 m): Light Probe-en SH (A10 auditoriaren neurri bera: lau norabide horizontalen
        /// batez bestekoa eta gora) eta denbora errealeko argien zuzeneko ESTIMAZIOA (URP-ren erorketa; itzalik gabe, horma zeharkatzen dute).
        /// </summary>
        public static object ArgiaNeurtu()
        {
            EsploratzaileKontrola j = Jokalaria();
            if (j == null)
            {
                return new { jokalaria = "ez dago" };
            }

            List<string> argiak = ArgiZenbakiak(j, out float shHoriz, out float shGora, out float zuzena);
            JokalariArgia kaskoa = UnityEngine.Object.FindAnyObjectByType<JokalariArgia>();
            return new
            {
                pos = V(j.transform.position + Vector3.up * 1.2f),
                shHoriz = R(shHoriz, 4),
                shGora = R(shGora, 4),
                zuzenaEstimazioa = R(zuzena, 4),
                argiak = argiak.Take(8).ToArray(),
                kaskoArgia = kaskoa != null && kaskoa.Piztuta,
            };
        }

        /// <summary>ArgiaNeurtu-ren zenbakiak (Qa.Argazkia-k ere erabiltzen ditu). Itzultzen du: ekarpena duten denbora errealeko argiak.</summary>
        public static List<string> ArgiZenbakiak(EsploratzaileKontrola j, out float shHoriz, out float shGora, out float zuzena)
        {
            Vector3 p = j.transform.position + Vector3.up * 1.2f;
            LightProbes.GetInterpolatedProbe(p, null, out SphericalHarmonicsL2 sh);
            Vector3[] norabideak = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up };
            var kolorea = new Color[norabideak.Length];
            sh.Evaluate(norabideak, kolorea);
            shHoriz = (Lum(kolorea[0]) + Lum(kolorea[1]) + Lum(kolorea[2]) + Lum(kolorea[3])) * 0.25f;
            shGora = Lum(kolorea[4]);
            zuzena = 0f;
            var argiak = new List<string>();
            foreach (Light a in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (!a.enabled || a.type == LightType.Directional || a.lightmapBakeType == LightmapBakeType.Baked)
                {
                    continue;
                }

                float d2 = (a.transform.position - p).sqrMagnitude;
                float r2 = a.range * a.range;
                if (d2 >= r2)
                {
                    continue;
                }

                float leuna = Mathf.Clamp01(1f - (d2 / r2) * (d2 / r2));
                // Gutxieneko distantzia 0,3 m (gorputzaren erradioa gutxi gorabehera): argia jokalariaren barruan badago ere, zenbatekoa mugatua.
                float erorketa = leuna * leuna / Mathf.Max(d2, 0.09f);
                if (a.type == LightType.Spot)
                {
                    float cos = Vector3.Dot(a.transform.forward, (p - a.transform.position).normalized);
                    float kanpo = Mathf.Cos(a.spotAngle * 0.5f * Mathf.Deg2Rad);
                    float barne = Mathf.Cos(a.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                    erorketa *= Mathf.Clamp01((cos - kanpo) / Mathf.Max(1e-4f, barne - kanpo));
                }

                float l = erorketa * a.intensity * Lum(a.color);
                if (l > 1e-4f)
                {
                    zuzena += l;
                    argiak.Add($"{a.name} {l:0.000} (d={Mathf.Sqrt(d2):0.00} m)");
                }
            }

            return argiak;
        }
    }
}
