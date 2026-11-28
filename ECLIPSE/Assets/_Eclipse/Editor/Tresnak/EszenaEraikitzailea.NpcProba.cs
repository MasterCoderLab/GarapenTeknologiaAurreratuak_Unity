using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Npc;
using Eclipse.Proba;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A3 (E blokea): NPC-en eta desmenbratzearen proba Play moduan, 06_NpcProba eszenan (batch). Eszenarik ez da gordetzen.
    /// Zientzialariak lanean, soldaduak patruilan, begiratzea, munstroa agertzean ihesa eta tiroak, gorpu aldi baterakoa, lanera
    /// itzultzea, eta jomuga geldian hanka/beso zatiak, herrena, narrastaka eta garbiketa. Kapturak neutro_* (eszena propioa eta CC0).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string NpMarka = "ECL_NPCPROBA";
        private const double NpDenbora = 400.0;
        private static double _npHasiera;
        private static readonly List<string> NpErroreak = new List<string>();

        public static void BatchNpcProba()
        {
            try
            {
                EditorSceneManager.OpenScene(NpcTresna.ProbaEszena, OpenSceneMode.Single);
                NpErroreak.Clear();
                Application.logMessageReceived += NpLog;
                _npHasiera = EditorApplication.timeSinceStartup;
                EditorApplication.update += NpEguneratu;
                EditorApplication.isPlaying = true;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{NpMarka}_ERROR {salbuespena}");
                EditorApplication.Exit(1);
            }
        }

        private static void NpLog(string mezua, string pila, LogType mota)
        {
            if ((mota == LogType.Error || mota == LogType.Exception) && !mezua.StartsWith(NpMarka, StringComparison.Ordinal) && NpErroreak.Count < 20)
            {
                NpErroreak.Add($"{mota}: {mezua.Split('\n')[0]}");
            }
        }

        private static void NpEguneratu()
        {
            NpcProbaKontrola kontrola = UnityEngine.Object.FindAnyObjectByType<NpcProbaKontrola>();
            if (EditorApplication.timeSinceStartup - _npHasiera > NpDenbora)
            {
                var l = kontrola != null ? kontrola.Lerroak : new List<string>();
                l.Add("HUTS: denbora agortuta");
                NpAmaitu(l);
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
                    kontrola = new GameObject("NpcProbaKontrola").AddComponent<NpcProbaKontrola>();
                    kontrola.Hasi();
                }

                return;
            }

            if (kontrola.Amaituta)
            {
                NpAmaitu(kontrola.Lerroak);
            }
        }

        private static void NpAmaitu(List<string> lerroak)
        {
            EditorApplication.update -= NpEguneratu;
            Application.logMessageReceived -= NpLog;
            lerroak.Add(NpErroreak.Count == 0 ? "ONDO: Play-n 0 errore/salbuespen log-ean" : $"HUTS: Play-n {NpErroreak.Count} errore: {string.Join(" | ", NpErroreak)}");
            var informea = new Informea("NpcProba", NpMarka, "A3 E: NPC-ak eta desmenbratzea Play-n (06_NpcProba)", NpcTresna.ProbaEszena, "Npc");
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

        private sealed class NpcProbaKontrola : MonoBehaviour
        {
            public readonly List<string> Lerroak = new List<string>();
            public bool Amaituta;
            private CharacterController _cc;
            private Camera _kamera;
            private string _kapturak;

            private void Oharra(string izena, bool ondo, string x = "") => Lerroak.Add($"{(ondo ? "ONDO" : "HUTS")}: {izena}{(string.IsNullOrEmpty(x) ? string.Empty : $" ({x})")}");

            public void Hasi()
            {
                DontDestroyOnLoad(gameObject);
                StartCoroutine(Exekutatu());
            }

            private static IEnumerator Itxaron(float s)
            {
                float amaiera = Time.time + s;
                while (Time.time < amaiera)
                {
                    yield return null;
                }
            }

            /// <summary>Baldintza bete arte (edo denbora-muga): betetzeko behar izan den denbora (s), edo -1.</summary>
            private IEnumerator Arte(Func<bool> baldintza, float muga, Action<float> emaitza)
            {
                float hasiera = Time.time;
                while (!baldintza())
                {
                    if (Time.time - hasiera > muga)
                    {
                        emaitza(-1f);
                        yield break;
                    }

                    yield return null;
                }

                emaitza(Time.time - hasiera);
            }

            private IEnumerator Kokatu(Vector3 oinak, float yaw)
            {
                _cc.enabled = false;
                _cc.transform.SetPositionAndRotation(oinak, Quaternion.Euler(0f, yaw, 0f));
                _cc.enabled = true;
                Physics.SyncTransforms();
                yield return Itxaron(0.2f);
            }

            private IEnumerator Argazkia(string izena, Vector3 lekua, Vector3 begira)
            {
                yield return null;
                _kamera.transform.position = lekua;
                _kamera.transform.LookAt(begira);
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                _kamera.targetTexture = rt;
                _kamera.Render();
                RenderTexture.active = rt;
                var irudia = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                irudia.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                irudia.Apply();
                RenderTexture.active = null;
                _kamera.targetTexture = null;
                QaKapturak.Gorde(irudia.EncodeToPNG(), _kapturak, $"neutro_{izena}.png");
                Destroy(irudia);
                rt.Release();
                Destroy(rt);
            }

            private static Etsaia Hurbilena(IEnumerable<Etsaia> etsaiak, string marka)
            {
                Vector3 p = GameObject.Find(marka).transform.position;
                return etsaiak.OrderBy(e => Vector3.Distance(e.transform.position, p)).First();
            }

            private static float Horiz(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

            private IEnumerator Exekutatu()
            {
                yield return Itxaron(1.5f);
                EsploratzaileKontrola jokalaria = FindAnyObjectByType<EsploratzaileKontrola>();
                _cc = jokalaria.GetComponent<CharacterController>();
                JokalariBizitza bizitza = jokalaria.GetComponent<JokalariBizitza>();
                jokalaria.enabled = false;
                _kapturak = QaKapturak.Azpikarpeta("A3_Npc");
                _kamera = new GameObject("NpcProba_Kamera").AddComponent<Camera>();
                _kamera.enabled = false;
                _kamera.fieldOfView = 50f;
                _kamera.nearClipPlane = 0.05f;

                NpcKontrola[] npcak = FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude).OrderBy(n => n.name, StringComparer.Ordinal).ToArray();
                NpcKontrola[] zientzialariak = npcak.Where(n => n.Rola == NpcRola.Zientzialaria).ToArray();
                NpcKontrola[] soldaduak = npcak.Where(n => n.Rola == NpcRola.Soldadua).ToArray();
                Etsaia[] etsaiak = FindAnyObjectByType<EtsaiSortzailea>().Sortuak.ToArray();
                Etsaia munstroa = Hurbilena(etsaiak, "Din_Marka_Etsaia_Biltegia");
                Etsaia jomuga = Hurbilena(etsaiak, "Din_Marka_Etsaia_Jomuga");

                // ---------- Konfigurazioa ----------
                Oharra("Jokalari bakarra, armarekin", FindObjectsByType<CharacterController>(FindObjectsInactive.Include).Length == 1 && jokalaria.GetComponent<JokalariArma>() != null);
                Oharra("3 zientzialari eta 2 soldadu", zientzialariak.Length == 3 && soldaduak.Length == 2, string.Join(", ", npcak.Select(n => n.name)));
                Oharra("NPC-ak ez dira etsaiak (rola)", npcak.All(n => !NpcEgoeraMakina.Etsaia(n.Rola)));
                Oharra("NPC guztiak NavMesh-ean", npcak.All(n => n.GetComponent<NavMeshAgent>().isOnNavMesh));
                Oharra("A8: NPC guztiek kalte-zona dute (jokalariaren tiroek zauritu ditzakete)", npcak.All(n => n.GetComponentInChildren<KalteZonaKolisioa>() != null && n.GetComponent<IKalteHartzailea>() != null));
                Oharra("A8: hasieran NPC guztiak aliatuak (inor ez etsaitua)", npcak.All(n => !n.Etsaitua));
                Oharra("2 etsai desmenbragarri (runtime, markatzaileetan)", etsaiak.Length == 2 && munstroa != jomuga && etsaiak.All(e => e.GetComponent<Desmenbratzea>() != null),
                    string.Join(", ", etsaiak.Select(e => e.name)));
                Oharra($"Etsai desmenbragarriaren bizitza {NpcTresna.DesmenBizitza}", etsaiak.All(e => Mathf.Approximately(e.Bizitza.Gehienez, NpcTresna.DesmenBizitza)));
                Oharra("Jomuga geldia (IA geldituta)", jomuga.AdimenaGelditu && !munstroa.AdimenaGelditu);
                float bizitza0 = bizitza.Logika.Unekoa;

                // ---------- Lanean eta patruilan ----------
                // Patruila joan-etorria da: ibilitako distantzia metatua neurtu (ez hasiera-amaiera).
                Vector3[] aurrekoak = soldaduak.Select(s => s.transform.position).ToArray();
                float[] mugituak = new float[soldaduak.Length];
                for (float amaiera = Time.time + 8f; Time.time < amaiera;)
                {
                    yield return Itxaron(0.25f);
                    for (int i = 0; i < soldaduak.Length; i++)
                    {
                        mugituak[i] += Horiz(soldaduak[i].transform.position, aurrekoak[i]);
                        aurrekoak[i] = soldaduak[i].transform.position;
                    }
                }

                Oharra("Zientzialariak lanean, lan-lekuan", zientzialariak.All(z => z.Egoera == NpcEgoera.Lanean && z.LanLekuan),
                    string.Join(", ", zientzialariak.Select(z => $"{z.name} {z.Egoera} {Horiz(z.transform.position, z.LanLekua.position):0.00} m")));
                Oharra("Soldaduak patruilan (≥ 3 m ibilita 8 s-tan)", soldaduak.All(s => s.Egoera == NpcEgoera.Patruila) && mugituak.All(m => m >= 3f),
                    string.Join(", ", mugituak.Select(m => $"{m:0.0} m")));
                Oharra("Munstroa biltegian zain (jokalaria ikusi gabe)", munstroa.Egoera == EtsaiEgoera.Zain, munstroa.Egoera.ToString());
                yield return Argazkia("01_ikuspegia", new Vector3(-16f, 9f, -12f), new Vector3(0f, 0f, -3f));
                NpcKontrola z1 = zientzialariak[0];
                yield return Argazkia("02_zientzialaria_lanean", z1.LanLekua.position + new Vector3(2.2f, 1.6f, 1.6f), z1.transform.position + Vector3.up * 1.1f);

                // ---------- Begiratu ----------
                yield return Kokatu(z1.LanLekua.position + new Vector3(0f, 0f, 2.3f), 180f);
                yield return Itxaron(2f);
                Vector3 nora = jokalaria.transform.position - z1.transform.position;
                nora.y = 0f;
                float angelua = Vector3.Angle(z1.transform.forward, nora);
                Oharra("Jokalaria hurbil: zientzialariak begiratu egiten du", z1.Egoera == NpcEgoera.Begiratu && angelua < 35f, $"{z1.Egoera}, {angelua:0} gradu");
                Oharra("Urruneko zientzialaria lanean jarraitzen du", zientzialariak[2].Egoera == NpcEgoera.Lanean);
                yield return Argazkia("03_begiratu", z1.transform.position + new Vector3(2.6f, 1.7f, 1.2f), z1.transform.position + new Vector3(0f, 1.3f, 1f));
                // Munstroa geldi lehenengo (laborategira eramango da), eta jokalaria biltegiko ekialdera: NPC-en ihes- eta patruila-bideetatik urrun (hurbil balego, begiratzen geratuko lirateke).
                munstroa.AdimenaGelditu = true;
                yield return Kokatu(new Vector3(14f, 0f, 10f), 180f);
                float laneraBueltan = -1f;
                yield return Arte(() => z1.Egoera == NpcEgoera.Lanean, 4f, t => laneraBueltan = t);
                Oharra("Jokalaria urrundu ondoren, lanera itzultzen da", laneraBueltan >= 0f, $"{laneraBueltan:0.0} s");

                // ---------- Mehatxua: munstroa laborategian ----------
                var desmen = munstroa.GetComponent<Desmenbratzea>();
                desmen.HilotzIraupena = 3f;
                desmen.ZatiIraupena = 3f;
                munstroa.AdimenaGelditu = true;
                munstroa.GetComponent<NavMeshAgent>().Warp(new Vector3(-2f, 0f, -7f));
                munstroa.Entzun(munstroa.transform.position);
                float[] d0 = zientzialariak.Select(z => Horiz(z.transform.position, munstroa.transform.position)).ToArray();
                float hp0 = munstroa.Bizitza.Unekoa;
                yield return Itxaron(1.2f);
                yield return Argazkia("04_mehatxua_ihes", new Vector3(-12f, 5.5f, -1.5f), new Vector3(-3f, 0.5f, -9f));
                yield return Itxaron(2.5f);
                float[] d1 = zientzialariak.Select(z => munstroa != null ? Horiz(z.transform.position, munstroa.transform.position) : 99f).ToArray();
                bool ihes = zientzialariak.All(z => z.Egoera == NpcEgoera.Ihes);
                Oharra("Munstroa ikustean zientzialari guztiek ihes egiten dute", ihes, string.Join(", ", zientzialariak.Select(z => z.Egoera.ToString())));
                Oharra("Ihesean munstrotik urruntzen dira (≥ 2 m)", d1.Select((d, i) => d - d0[i]).All(d => d >= 2f),
                    string.Join(", ", d0.Select((d, i) => $"{d:0.0}→{d1[i]:0.0} m")));
                Oharra("Soldaduek munstroari aurre egiten diote (Zaindu) eta tiro egiten dute", soldaduak.All(s => s.Egoera == NpcEgoera.Zaindu && s.Tiroak > 0),
                    string.Join(", ", soldaduak.Select(s => $"{s.name} {s.Egoera} {s.Tiroak} tiro/{s.Jotakoak} jo")));
                Oharra("Soldaduen tiroek munstroa zauritzen dute", munstroa != null && munstroa.Bizitza.Unekoa < hp0, munstroa != null ? $"{hp0:0} → {munstroa.Bizitza.Unekoa:0}" : "");
                NpcKontrola s1 = soldaduak[0];
                yield return Argazkia("05_soldadua_tiro", s1.transform.position + s1.transform.right * 2.2f + new Vector3(0f, 1.6f, 0f) - s1.transform.forward * 1.5f,
                    s1.transform.position + s1.transform.forward * 3f + Vector3.up * 1.2f);
                // A6: soldaduek % 35eraino bakarrik jaisten dute (azken kolpea jokalariarena); jokalariaren tiroak hiltzen du.
                float mugaArte = -1f;
                yield return Arte(() => munstroa == null || munstroa.Bizitza.Ehunekoa <= 0.351f, 25f, t => mugaArte = t);
                Oharra("Soldaduek munstroa mugaraino zauritzen dute, ez hil (% 35)", mugaArte >= 0f && munstroa != null && munstroa.Bizirik,
                    munstroa != null ? $"{mugaArte:0.0} s, {munstroa.Bizitza.Unekoa:0}/{munstroa.Bizitza.Gehienez:0}, NPC kaltea {munstroa.NpcKaltea:0}" : "ezabatuta");
                yield return Itxaron(1.5f);
                Oharra("Mugan geratzen da tiroek jarraitu arren", munstroa != null && munstroa.Bizirik && munstroa.Bizitza.Ehunekoa >= 0.349f, munstroa != null ? $"{munstroa.Bizitza.Unekoa:0}" : "");
                // A7: munstro alertatuak, jokalaria ikusten ez duela, soldadu bati erasotzen dio.
                if (munstroa != null)
                {
                    munstroa.AdimenaGelditu = false;
                    float npcArte = -1f;
                    bool helburua = false;
                    yield return Arte(() =>
                    {
                        helburua |= munstroa != null && munstroa.NpcHelburua != null;
                        return munstroa == null || munstroa.NpcKolpeak > 0;
                    }, 15f, t => npcArte = t);
                    NpcKontrola jota = soldaduak.FirstOrDefault(s => s.Bizitza != null && s.Bizitza.Unekoa < s.Bizitza.Gehienez);
                    Oharra("Munstroak soldadu bat hartzen du helburutzat (jokalaria ikusmenetik kanpo)", helburua, munstroa != null && munstroa.NpcHelburua != null ? munstroa.NpcHelburua.name : "-");
                    Lerroak.Add($"DATUA: Munstroa vs soldaduak: {munstroa?.NpcKolpeak ?? 0} kolpe ({(npcArte >= 0f ? $"{npcArte:0.0} s" : "15 s-tan ez")}); {(jota != null ? $"{jota.name} {jota.Bizitza.Unekoa:0}/{jota.Bizitza.Gehienez:0}" : "soldadurik ez jota")}");
                    Oharra("Jokalariaren bizitza ez da aldatu munstroaren eraso honetan", Mathf.Approximately(bizitza.Logika.Unekoa, bizitza0));
                }

                if (munstroa != null)
                {
                    munstroa.KalteaJaso(new KalteInfo(KalteZona.Burua, 500f, munstroa.transform.position + Vector3.up * 1.6f, Vector3.forward));
                }

                Oharra("Jokalariaren kolpeak hiltzen du", munstroa == null || !munstroa.Bizirik);
                float ezabatuArte = -1f;
                yield return Arte(() => munstroa == null, 8f, t => ezabatuArte = t);
                Oharra("Gorpua aldi baterakoa: hondoratu eta ezabatzen da", ezabatuArte >= 0f, $"{ezabatuArte:0.0} s (HilotzIraupena 3 s + hondoratzea)");
                float bueltan = -1f;
                yield return Arte(() => zientzialariak.All(z => z.Egoera == NpcEgoera.Lanean && z.LanLekuan), 30f, t => bueltan = t);
                Oharra("Arriskua igarota, zientzialariak lan-lekura itzultzen dira", bueltan >= 0f,
                    $"{bueltan:0.0} s; {string.Join(", ", zientzialariak.Select(z => $"{z.Egoera} {Horiz(z.transform.position, z.LanLekua.position):0.0} m"))}");
                Oharra("Soldaduak patruilara itzultzen dira", soldaduak.All(s => s.Egoera == NpcEgoera.Patruila), string.Join(", ", soldaduak.Select(s => s.Egoera.ToString())));
                Oharra("Jokalariaren bizitza ez da aldatu (NPC-ek ez diote inoiz erasotzen)", Mathf.Approximately(bizitza.Logika.Unekoa, bizitza0), $"{bizitza.Logika.Unekoa:0}");

                // ---------- Desmenbratzea: jomuga geldia ----------
                var d2 = jomuga.GetComponent<Desmenbratzea>();
                d2.ZatiIraupena = 5f;
                d2.HilotzIraupena = 3f;
                Animator an = jomuga.Animatzailea;
                Vector3 Hezurra(HumanBodyBones h) => an.GetBoneTransform(h).position;
                Vector3 tiroNorabidea = (jomuga.transform.position - new Vector3(-10f, 0f, 3f)).normalized;
                Vector3 kamera = jomuga.transform.position + new Vector3(3.2f, 1.6f, -2.4f);
                Vector3 begira = jomuga.transform.position + Vector3.up * 0.8f;

                jomuga.KalteaJaso(new KalteInfo(KalteZona.HankaEzkerra, 54f, Hezurra(HumanBodyBones.LeftLowerLeg), tiroNorabidea));
                yield return null;
                yield return null;
                GameObject hanka = d2.Zatiak.Count > 0 ? d2.Zatiak[0] : null;
                SkinnedMeshRenderer[] hankaR = hanka != null ? hanka.GetComponentsInChildren<SkinnedMeshRenderer>() : new SkinnedMeshRenderer[0];
                Oharra("Hanka ezkerra: zatia bereizita (Rigidbody + malla)", hanka != null && hanka.GetComponent<Rigidbody>() != null && hankaR.Length > 0);
                float zatiTamaina = hankaR.Length > 0 ? hankaR.Max(r => r.bounds.size.magnitude) : 99f;
                Oharra("Zatiak hanka bakarrik erakusten du (gorputza ebakiduran bilduta)", zatiTamaina < 1.1f, $"muga {zatiTamaina:0.00} m");
                Oharra("Etsaian hanka ezkutatuta (hezurra eskala ~0)", an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).lossyScale.x < 0.01f);
                Oharra("Herren: abiadura x0,5", Mathf.Approximately(jomuga.AbiaduraFaktorea, 0.5f), $"x{jomuga.AbiaduraFaktorea:0.##}");
                Oharra("Odol-zurrusta ebakiduran", jomuga.GetComponentsInChildren<ParticleSystem>().Any(p => p.name == "Zurrusta" && p.isPlaying));
                Oharra("Odol-orbana lurrean", d2.Orbanak.Count(o => o != null) >= 1);
                yield return Itxaron(1.5f);
                Rigidbody rb = hanka != null ? hanka.GetComponent<Rigidbody>() : null;
                Oharra("Zatia lurrera erori da eta ez du zorua zeharkatzen", rb != null && rb.position.y > -0.05f && rb.position.y < 0.6f,
                    rb != null ? $"y {rb.position.y:0.00}, abiadura {rb.linearVelocity.magnitude:0.00}" : "");
                yield return Argazkia("06_desmenbratzea_hanka", kamera, begira);

                jomuga.KalteaJaso(new KalteInfo(KalteZona.BesoEskuina, 67f, Hezurra(HumanBodyBones.RightLowerArm), tiroNorabidea));
                yield return null;
                Oharra("Beso eskuina: bigarren zatia eta erasoa x0,6", d2.Zatiak.Count == 2 && Mathf.Approximately(jomuga.ErasoFaktorea, 0.6f), $"{d2.Zatiak.Count} zati, x{jomuga.ErasoFaktorea:0.##}");
                jomuga.KalteaJaso(new KalteInfo(KalteZona.HankaEskuina, 54f, Hezurra(HumanBodyBones.RightLowerLeg), tiroNorabidea));
                yield return null;
                Oharra("Bi hankak galduta: narrastaka (Animator) eta abiadura x0,3", an.GetBool("Narrastaka") && Mathf.Approximately(jomuga.AbiaduraFaktorea, 0.3f), $"x{jomuga.AbiaduraFaktorea:0.##}");
                Oharra("Hiru zati galduta bizirik jarraitzen du", jomuga.Bizirik, $"{jomuga.Bizitza.Unekoa:0}/{jomuga.Bizitza.Gehienez:0}");
                yield return Itxaron(1.2f);
                yield return Argazkia("07_desmenbratzea_narrastaka", kamera, begira);

                jomuga.KalteaJaso(new KalteInfo(KalteZona.Burua, 25f, Hezurra(HumanBodyBones.Head), tiroNorabidea));
                Oharra("Buruan tiroa: hilda", !jomuga.Bizirik);
                yield return Itxaron(1.2f);
                yield return Argazkia("08_hilda", kamera, begira);
                List<GameObject> zatiak = d2.Zatiak.ToList();
                List<GameObject> orbanak = d2.Orbanak.ToList();
                float garbiArte = -1f;
                yield return Arte(() => jomuga == null && zatiak.All(z => z == null) && orbanak.All(o => o == null), 9f, t => garbiArte = t);
                Oharra("Gorpua, zatiak eta orbanak ezabatuta (aldi baterakoak)", garbiArte >= 0f, $"{garbiArte:0.0} s");
                yield return FuegoAmigoa(jokalaria, bizitza, soldaduak, zientzialariak);
                Amaituta = true;
            }

            /// <summary>
            /// A8: fuego amigoa eta zientzialari zaurgarriak. Jokalariaren kolpea armak bezala doa (izpiak kalte-zona jo → Jabea.KalteaJaso).
            /// Soldadu zauritua eta bere taldea etsai bihurtzen dira eta jokalariari tiro egiten diote; zientzialaria zauritzean ihes egiten du eta hil
            /// daiteke, soldaduak etsaitu gabe; jokalaria hiltzean etsaitasuna amaitzen da.
            /// </summary>
            private IEnumerator FuegoAmigoa(EsploratzaileKontrola jokalaria, JokalariBizitza bizitza, NpcKontrola[] soldaduak, NpcKontrola[] zientzialariak)
            {
                NpcKontrola s = soldaduak[0];
                NpcKontrola beste = soldaduak[1];
                bool taldekideak = Horiz(s.HasieraLekua, beste.HasieraLekua) <= 20f;
                Vector3 aurrean = s.transform.position + s.transform.forward * 5f;
                if (NavMesh.SamplePosition(aurrean, out NavMeshHit lekua, 3f, NavMesh.AllAreas))
                {
                    aurrean = lekua.position;
                }

                Vector3 nora = s.transform.position - aurrean;
                yield return Kokatu(aurrean, Mathf.Atan2(nora.x, nora.z) * Mathf.Rad2Deg);
                yield return Itxaron(0.5f);
                Oharra("Soldaduari begiratzeak ez du etsaitzen", !s.Etsaitua && !beste.Etsaitua);

                // Izpiak (armak bezala: trigger-ak barne, Default geruzak) soldaduaren kalte-zona jotzen du.
                Vector3 bularra = jokalaria.transform.position + Vector3.up * 1.4f;
                Vector3 jomuga = s.transform.position + Vector3.up * 1.1f;
                KalteZonaKolisioa zona = Physics.RaycastAll(bularra, (jomuga - bularra).normalized, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                    .OrderBy(h => h.distance).Select(h => h.collider.GetComponent<KalteZonaKolisioa>()).FirstOrDefault(z => z != null);
                Oharra("Jokalariaren izpiak soldaduaren kalte-zona jotzen du", zona != null && ReferenceEquals(zona.Jabea, s), zona != null ? zona.transform.parent.name : "ezer ez");
                float hp0 = s.Bizitza.Unekoa;
                float jHp0 = bizitza.Logika.Unekoa;
                (zona != null ? zona.Jabea : s).KalteaJaso(new KalteInfo(KalteZona.Enborra, 34f, jomuga, (jomuga - bularra).normalized));
                yield return null;
                Oharra("Soldadu zauritua (kalte erreala)", s.Bizitza.Unekoa < hp0, $"{hp0:0} → {s.Bizitza.Unekoa:0}");
                Oharra("Soldadu zauritua etsai bihurtu da", s.Etsaitua);
                Oharra(taldekideak ? "Bere taldekidea ere etsai (taldea)" : "Beste taldeko soldadua aliatu geratzen da", beste.Etsaitua == taldekideak,
                    $"hasierako tartea {Horiz(s.HasieraLekua, beste.HasieraLekua):0.0} m, {beste.name} etsaitua: {beste.Etsaitua}");
                float joArte = -1f;
                yield return Arte(() => s.JokalariaJo > 0 || !bizitza.Bizirik, 12f, t => joArte = t);
                Oharra("Soldadu etsaituak jokalaria bilatu, apuntatu eta zauritu du", s.JokalariariTiroak > 0 && s.JokalariaJo > 0 && bizitza.Logika.Unekoa < jHp0,
                    $"{s.JokalariariTiroak} tiro, {s.JokalariaJo} jo, {(joArte >= 0f ? $"{joArte:0.0} s" : "12 s-tan ez")}, bizitza {jHp0:0} → {bizitza.Logika.Unekoa:0}");
                for (int i = 0; i < 8 && s.Bizirik; i++)
                {
                    s.KalteaJaso(new KalteInfo(KalteZona.Enborra, 34f, s.transform.position + Vector3.up * 1.1f, s.transform.forward * -1f));
                }

                yield return Itxaron(0.6f);
                Animator sAn = s.GetComponentInChildren<Animator>();
                Oharra("Jokalariak soldadu etsaitua hil dezake (heriotza-animazioa, IArik gabe)", !s.Bizirik && !s.Etsaitua && sAn != null && sAn.GetBool("Hilda"));

                // ---------- Zientzialaria ----------
                NpcKontrola z = zientzialariak[1];
                bool besteEtsaitua = beste.Etsaitua;
                float zHp0 = z.Bizitza.Unekoa;
                z.KalteaJaso(new KalteInfo(KalteZona.Enborra, 30f, z.transform.position + Vector3.up * 1.1f, Vector3.forward));
                yield return Itxaron(1f);
                Oharra("Zientzialaria zauritu daiteke eta ihes egiten du", z.Bizirik && z.Bizitza.Unekoa < zHp0 && z.Egoera == NpcEgoera.Ihes, $"{zHp0:0} → {z.Bizitza.Unekoa:0}, {z.Egoera}");
                Oharra("Zientzialaria zauritzeak ez ditu soldaduak etsaitzen", beste.Etsaitua == besteEtsaitua);
                z.KalteaJaso(new KalteInfo(KalteZona.Burua, 30f, z.transform.position + Vector3.up * 1.6f, Vector3.forward));
                yield return Itxaron(1.2f);
                Animator zAn = z.GetComponentInChildren<Animator>();
                bool zHilda = zAn != null && zAn.parameters.Any(p => p.name == "Hilda") && zAn.GetBool("Hilda");
                Oharra("Zientzialaria hil daiteke (Death01 animazioa, IA eta kolisioak itzalita)", !z.Bizirik && zHilda && z.GetComponentsInChildren<Collider>().All(k => !k.enabled),
                    $"bizirik {z.Bizirik}, Hilda {zHilda}");
                Oharra("Beste zientzialariak bizirik", zientzialariak.Where(x => x != z).All(x => x.Bizirik));

                // ---------- Jokalaria hiltzean topaketa amaitzen da ----------
                if (beste.Bizirik && !beste.Etsaitua)
                {
                    beste.KalteaJaso(new KalteInfo(KalteZona.Enborra, 10f, beste.transform.position + Vector3.up * 1.1f, Vector3.forward));
                }

                bool etsaiaZen = beste.Etsaitua;
                // Ukiezintasun-tartea izan daiteke (azken kolpetik): saiatu hil arte.
                for (int i = 0; i < 30 && bizitza.Bizirik; i++)
                {
                    bizitza.KalteaJaso(new KalteInfo(KalteZona.Enborra, 1000f, jokalaria.transform.position + Vector3.up, Vector3.forward));
                    yield return Itxaron(0.1f);
                }

                yield return Itxaron(0.4f);
                Oharra("Jokalaria hiltzean etsaitasuna amaitzen da (berpiztean aliatuak)", etsaiaZen && !beste.Etsaitua && soldaduak.All(x => !x.Etsaitua));
                float berpiztuArte = -1f;
                yield return Arte(() => bizitza.Bizirik, 6f, t => berpiztuArte = t);
                Oharra("Jokalaria berpiztu da", berpiztuArte >= 0f, $"{berpiztuArte:0.0} s");

                // ---------- A9: fusila: benetako tiroak (JokalariArma.TiroEgin → KalteaJaso bide bera) soldadu aliatu baten aurka ----------
                yield return Itxaron(1.5f);
                Borroka.JokalariArma arma = jokalaria.GetComponent<Borroka.JokalariArma>();
                NpcKontrola helburua = soldaduak.FirstOrDefault(x => x.Bizirik && !x.Etsaitua);
                if (arma == null || helburua == null)
                {
                    Oharra("A9: fusilaren proba: arma eta soldadu aliatu bat", false, $"arma {arma != null}, soldadua {helburua != null}");
                    yield break;
                }

                Oharra("A9: fusila lortu NPC eszenan", arma.FusilaLortu(true) && arma.Aktiboa == Borroka.ArmaMota.Fusila);
                // Soldaduaren inguruan, 6 m-ra, ikusmen-lerro garbia duen lekua (06 eszenak trenkadak ditu): begietatik eta sorbaldako kameratik.
                Vector3 bularra2 = helburua.transform.position + Vector3.up * 1.15f;
                Vector3 aurrea = helburua.transform.position + helburua.transform.forward * 6f;
                for (int a = 0; a < 360; a += 20)
                {
                    Vector3 nahia = helburua.transform.position + Quaternion.Euler(0f, a, 0f) * helburua.transform.forward * 6f;
                    if (!NavMesh.SamplePosition(nahia, out NavMeshHit l2, 1.5f, NavMesh.AllAreas))
                    {
                        continue;
                    }

                    Vector3 nora2 = (helburua.transform.position - l2.position).normalized;
                    Vector3 eskuin2 = Vector3.Cross(Vector3.up, nora2);
                    Vector3 begiak = l2.position + Vector3.up * 1.5f;
                    Vector3 kameraLekua = l2.position + Vector3.up * 1.6f + eskuin2 * 0.6f - nora2 * 1.3f;
                    bool garbia = !Physics.Linecast(begiak, bularra2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                                  && !Physics.Linecast(kameraLekua, bularra2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (garbia)
                    {
                        aurrea = l2.position;
                        break;
                    }
                }

                Vector3 begira = helburua.transform.position - aurrea;
                yield return Kokatu(aurrea, Mathf.Atan2(begira.x, begira.z) * Mathf.Rad2Deg);
                yield return Itxaron(0.5f);
                float h0 = helburua.Bizitza.Unekoa;
                int tiroak = 0;
                for (int i = 0; i < 60 && helburua.Bizitza.Unekoa >= h0 - 0.01f; i++)
                {
                    yield return NpcBegiratu(jokalaria, helburua.transform.position + Vector3.up * 1.15f);
                    if (arma.TiroEgin() == Borroka.TiroEmaitza.Tiro)
                    {
                        tiroak++;
                    }

                    yield return Itxaron(0.12f);
                }

                yield return null;
                Borroka.TiroInfo azkena = arma.AzkenTiroa;
                Vector3 kameraNora = jokalaria.Kamera.transform.forward;
                Vector3 benetakoa = (helburua.transform.position + Vector3.up * 1.15f - jokalaria.Kamera.transform.position).normalized;
                Lerroak.Add($"DATUA: A9 fusila → soldadua: azken inpaktua {azkena.Inpaktua} ({(azkena.Kolisioa != null ? azkena.Kolisioa.name : "ezer ez")}), oztopatuta {azkena.Oztopatuta}, "
                            + $"kamera-helburu angelua {Vector3.Angle(kameraNora, benetakoa):0.0}°, distantzia {Vector3.Distance(jokalaria.transform.position, helburua.transform.position):0.0} m, "
                            + $"jokalaria {jokalaria.transform.position}, soldadua {helburua.transform.position}");
                Oharra("A9: fusilaren tiroak soldadua zauritu eta etsaitu du (jokalariaren erasoa, 13 kalte)", helburua.Bizitza.Unekoa < h0 && helburua.Etsaitua
                    && Mathf.Approximately(h0 - helburua.Bizitza.Unekoa, Borroka.JokalariArma.FusilKaltea * (arma.AzkenTiroa.Zona == KalteZona.Burua ? 2f : 1f)),
                    $"{tiroak} tiro, {h0:0} → {helburua.Bizitza.Unekoa:0}, zona {arma.AzkenTiroa.Zona}, etsaitua {helburua.Etsaitua}");
            }

            private static readonly System.Reflection.FieldInfo PitchF =
                typeof(EsploratzaileKontrola).GetField("_pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            /// <summary>A9: kameraren erdigunea helburura (yaw-a erroan, pitch-a buruan; kamera sorbaldan dagoenez, iterazio batzuk).</summary>
            private static IEnumerator NpcBegiratu(EsploratzaileKontrola k, Vector3 helburua)
            {
                Transform burua = k.transform.Find("Burua");
                for (int i = 0; i < 5; i++)
                {
                    Vector3 d = helburua - k.Kamera.transform.position;
                    float pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
                    k.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                    if (burua != null)
                    {
                        burua.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    }

                    PitchF?.SetValue(k, pitch);
                    yield return null;
                }
            }
        }
    }
}
