using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Eclipse.Hud;
using Eclipse.Misioak;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// ECLIPSE QA, Editorea irekita (Pipeline): HypJo sarrera birtualekin kontrolatu eta diagnostikoak lortu. Adibidea:
    ///   unity command script eval --caller plugin --skill unity-pipeline -- --code 'return Eclipse.EditorTresnak.QA.Qa.Hasi("m1");'
    ///   unity command editor.playmode start
    ///   unity command script eval -- --code 'return await Eclipse.EditorTresnak.QA.Qa.Teklak("Aurrera", 2f);' --timeout 60
    /// Mugimendua, biraketa, interakzioa eta borroka SARRERA BIDEZ egiten dira beti (QaKontrolak: jokoaren benetako kontrolak).
    /// Egoera, Argia, Kamera, Gertaerak eta Kokatu DIAGNOSTIKOAK dira (ez sarrera-probak). Tresna Editorekoa da: ez da build-ean sartzen.
    /// </summary>
    public static class Qa
    {
        public static object Hasi(string izena = "proba") => QaSaioa.Hasi(izena);

        public static object Amaitu() => QaSaioa.Amaitu("eskuz");

        public static object Saioa() => QaSaioa.Egoera();

        /// <summary>Editore-saio honetako Play guztiak automatikoki isolatu (true) edo ez (false). Ikus QaSaioa.BetiIsolatu.</summary>
        public static object BetiIsolatu(bool aktibo)
        {
            QaSaioa.BetiIsolatu = aktibo;
            return new { betiIsolatu = QaSaioa.BetiIsolatu };
        }

        public static object Egoera() => QaEgoera.Osoa();

        public static object Kamera() => QaEgoera.KameraEgiaztatu();

        public static object Argia() => QaEgoera.ArgiaNeurtu();

        public static string[] Gertaerak(int azkenak = 20) =>
            QaEgoera.Gertaerak.Skip(Math.Max(0, QaEgoera.Gertaerak.Count - azkenak)).Select(g => $"{g.T:0.00} {g.Mota} {(g.Ondo ? "ONDO" : "-")} {g.Xehetasuna}").ToArray();

        private static Task<object> Exekutatu(QaLana lana)
        {
            if (!QaSaioa.Prest)
            {
                throw new InvalidOperationException("QA saioa ez dago prest: lehenik Qa.Hasi() (partida eta hobespenak babesteko).");
            }

            if (!QaSaioa.GordeketaIsolatuta)
            {
                throw new InvalidOperationException("Gordeketak ez daude isolatuta: ez da sarrerarik bidaltzen.");
            }

            if (!Application.isPlaying)
            {
                throw new InvalidOperationException("Play moduan bakarrik.");
            }

            QaSarrera.EzarpenakAldatu();
            return QaGidaria.Exekutatu(lana);
        }

        // ---------- Teklatua ----------

        /// <summary>Teklak eutsi (adib. "Aurrera", "Aurrera+Korrika", "W,D", "Makurtu"); ekintza-izenak QaKontrolak-en.</summary>
        public static Task<object> Teklak(string teklak, float segundoak = 0.12f) =>
            Exekutatu(new EutsiLana { Izena = $"teklak [{teklak}] {segundoak:0.##} s", Teklak = QaKontrolak.Teklak(teklak), Iraupena = segundoak, Muga = segundoak + 10f });

        /// <summary>Tekla bat sakatu eta askatu (adib. "Jauzi", "Erabili", "Birkargatu", "Argia", "Inbentarioa", "Pausa", "Arma2", "Enter").</summary>
        public static Task<object> Sakatu(string tekla) => Teklak(tekla, 0.12f);

        public static Task<object> Itxaron(float segundoak) =>
            Exekutatu(new EutsiLana { Izena = $"itxaron {segundoak:0.##} s", Iraupena = segundoak, Muga = segundoak + 10f });

        public static Task<object> Jauzi()
        {
            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            float y0 = j != null ? j.transform.position.y : 0f;
            float max = y0;
            return Exekutatu(new EutsiLana
            {
                Izena = "jauzi (Space)",
                Teklak = new[] { QaKontrolak.Jauzi },
                Iraupena = 1.2f,
                Lagina = () =>
                {
                    EsploratzaileKontrola jj = QaEgoera.Jokalaria();
                    max = jj != null ? Mathf.Max(max, jj.transform.position.y) : max;
                },
                Neurketa = () => new { altueraMax = QaEgoera.R(max - y0) },
            });
        }

        public static Task<object> Makurtu(float segundoak = 1f)
        {
            float min = float.MaxValue;
            bool makurtuta = false;
            return Exekutatu(new EutsiLana
            {
                Izena = "makurtu (LeftCtrl)",
                Teklak = new[] { QaKontrolak.Makurtu },
                Iraupena = segundoak,
                Lagina = () =>
                {
                    EsploratzaileKontrola j = QaEgoera.Jokalaria();
                    if (j != null)
                    {
                        min = Mathf.Min(min, j.UnekoAltuera);
                        makurtuta |= j.Makurtuta;
                    }
                },
                Neurketa = () => new { altueraMin = QaEgoera.R(min), makurtuta },
            });
        }

        /// <summary>Aurrera, korrika edo oinez (W + aukeran Shift); distantzia eta abiadura neurtzen ditu.</summary>
        public static Task<object> Ibili(float segundoak = 1.5f, bool korrika = false)
        {
            Vector3? p0 = null;
            float t0 = 0f;
            float vmax = 0f;
            Vector3 p1 = Vector3.zero;
            return Exekutatu(new EutsiLana
            {
                Izena = korrika ? "korrika (W+Shift)" : "oinez (W)",
                Teklak = korrika ? new[] { QaKontrolak.Aurrera, QaKontrolak.Korrika } : new[] { QaKontrolak.Aurrera },
                Iraupena = segundoak,
                Lagina = () =>
                {
                    EsploratzaileKontrola j = QaEgoera.Jokalaria();
                    if (j == null)
                    {
                        return;
                    }

                    p0 ??= j.transform.position;
                    t0 = t0 == 0f ? Time.unscaledTime : t0;
                    p1 = j.transform.position;
                    Vector3 v = j.UnekoAbiadura;
                    vmax = Mathf.Max(vmax, new Vector2(v.x, v.z).magnitude);
                },
                Neurketa = () => new
                {
                    distantzia = QaEgoera.R(p0.HasValue ? Vector3.Distance(new Vector3(p0.Value.x, 0f, p0.Value.z), new Vector3(p1.x, 0f, p1.z)) : 0f),
                    abiaduraMax = QaEgoera.R(vmax),
                },
            });
        }

        // ---------- Sagua ----------

        /// <summary>Kamera biratu saguaren deltarekin (graduak, erlatiboak): yaw + eskuinera, pitch + gora.</summary>
        public static Task<object> Biratu(float yaw, float pitch = 0f, float segundoak = 0.5f, bool kameraEgiaztatu = false) =>
            Exekutatu(new BiraketaLana { Izena = $"biratu yaw {yaw} pitch {pitch}", Yaw = yaw, Pitch = pitch, Iraupena = segundoak, KameraEgiaztatu = kameraEgiaztatu, Muga = segundoak + 8f });

        /// <summary>Saguaren botoiak eutsi: "Eskuina" (apuntatu), "Ezkerra" (tiro), "Eskuina+Ezkerra".</summary>
        public static Task<object> Sagua(string botoiak, float segundoak = 0.12f) =>
            Exekutatu(new EutsiLana { Izena = $"sagua [{botoiak}] {segundoak:0.##} s", SaguBotoiak = QaKontrolak.SaguBotoiak(botoiak), Iraupena = segundoak, Muga = segundoak + 10f });

        /// <summary>Saguaren gurpila (arma aldatu, JokalariArma.cs:331).</summary>
        public static Task<object> Gurpila(float y = 120f) => Exekutatu(new EutsiLana { Izena = $"gurpila {y}", Gurpila = y, Iraupena = 0.2f });

        // ---------- Mandoa ----------

        /// <summary>Mandoa: botoiak (GamepadButton: South, East, West, North, LeftShoulder, RightShoulder, Start, Select, DpadUp...), makilak eta gatiluak.</summary>
        public static Task<object> Mandoa(string botoiak = "", float lx = 0f, float ly = 0f, float rx = 0f, float ry = 0f, float lt = 0f, float rt = 0f, float segundoak = 0.12f) =>
            Exekutatu(new EutsiLana
            {
                Izena = $"mandoa [{botoiak}] L({lx},{ly}) R({rx},{ry}) LT {lt} RT {rt} {segundoak:0.##} s",
                MandoBotoiak = QaKontrolak.MandoBotoiak(botoiak),
                EzkerMakila = new Vector2(lx, ly),
                EskuinMakila = new Vector2(rx, ry),
                EzkerGatilua = lt,
                EskuinGatilua = rt,
                Iraupena = segundoak,
                Muga = segundoak + 10f,
            });

        /// <summary>Mandoaren eskuin-makilarekin biratu (yaw graduak): makila osoan MandoGraduakSegundoko.</summary>
        public static Task<object> MandoBiratu(float yaw)
        {
            float segundoak = Mathf.Abs(yaw) / Mathf.Max(1f, QaEgoera.MandoGraduakSegundoko);
            float? yaw0 = null;
            return Exekutatu(new EutsiLana
            {
                Izena = $"mando-biraketa {yaw}°",
                EskuinMakila = new Vector2(Mathf.Sign(yaw), 0f),
                Iraupena = segundoak,
                Muga = segundoak + 10f,
                Lagina = () =>
                {
                    EsploratzaileKontrola j = QaEgoera.Jokalaria();
                    yaw0 ??= j != null ? j.BegiradaYaw : 0f;
                },
                Neurketa = () =>
                {
                    EsploratzaileKontrola j = QaEgoera.Jokalaria();
                    return new { eskatutakoYaw = yaw, lortutakoYaw = j != null && yaw0.HasValue ? QaEgoera.R(Mathf.DeltaAngle(yaw0.Value, j.BegiradaYaw), 1) : 0f };
                },
            });
        }

        // ---------- Ibilbideak, interakzioa eta borroka ----------

        /// <summary>Puntu batera oinez (edo korrika), sarrera bidez (NavMesh-eko bidea, sagua eta W).</summary>
        public static Task<object> Joan(float x, float y, float z, bool korrika = false, float muga = 45f) =>
            Exekutatu(new IbilbideLana { Izena = "joan", Helburua = new Vector3(x, y, z), Korrika = korrika, Muga = muga });

        /// <summary>Terminal hurbilenera joan (uneko fasekoa, bete gabea) sarrera bidez eta E sakatu; helburua betetzen den egiaztatu.</summary>
        public static async Task<object> TerminalaErabili(float muga = 60f)
        {
            MisioTerminala t = QaEgoera.TerminalHurbilena();
            if (t == null)
            {
                return new { errorea = "ez dago terminalik eszenan" };
            }

            LevelManager km = UnityEngine.Object.FindAnyObjectByType<LevelManager>();
            bool aurretik = km != null && km.Logika != null && km.Logika.BetetaDago(t.Helburua);
            int helburuak0 = QaEgoera.Kopurua("helburua");
            object joan = await Exekutatu(new IbilbideLana
            {
                Izena = $"joan terminalera {t.Izena}",
                Helburua = t.transform.position,
                Iritsita = () => t != null && t.JokalariaBarruan,
                HelburuIzena = t.Izena,
                Muga = muga,
            });
            HudKudeatzailea hud = UnityEngine.Object.FindAnyObjectByType<HudKudeatzailea>();
            string eAbisua = hud != null ? hud.EAbisua : null;
            bool barruan = t != null && t.JokalariaBarruan;
            object e = await Sakatu("Erabili");
            await Itxaron(0.5f);
            return new
            {
                terminala = t.Izena,
                helburua = t.Helburua,
                joan,
                barruan,
                eAbisua,
                betetaAurretik = aurretik,
                betetaOndoren = km != null && km.Logika != null && km.Logika.BetetaDago(t.Helburua),
                helburuGertaerak = QaEgoera.Kopurua("helburua") - helburuak0,
                e,
            };
        }

        /// <summary>Etsai ikusgai hurbilenari tiro (sagua: eskuina eutsi, deltarekin apuntatu, ezkerra sakatu).</summary>
        public static Task<object> EtsaiariTiro(int tiroak = 1, float distantzia = 25f) =>
            Exekutatu(new TiroLana { Izena = $"tiro x{tiroak}", Tiroak = tiroak, Distantzia = distantzia, Muga = 10f + 3f * tiroak });

        // ---------- Menua ----------

        /// <summary>
        /// Menu nagusian "PARTIDA BERRIA" sarrera birtualarekin (gezia ↓ hautatu arte, gero Enter). Isolamendua aktibo badago bakarrik:
        /// bestela gordetako partida ezabatuko luke (JokoGordetzailea.PartidaBerria).
        /// </summary>
        public static async Task<object> MenuaPartidaBerria(float muga = 40f)
        {
            if (!QaSaioa.GordeketaIsolatuta)
            {
                throw new InvalidOperationException("Isolamendurik gabe ez: PARTIDA BERRIA-k gordetako partida ezabatzen du.");
            }

            string Hautatua() => EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null ? EventSystem.current.currentSelectedGameObject.name : "-";
            string hasieran = Hautatua();
            for (int i = 0; i < 5 && !Hautatua().Contains("PARTIDA BERRIA"); i++)
            {
                await Sakatu("DownArrow");
                await Itxaron(0.15f);
            }

            string hautatua = Hautatua();
            if (!hautatua.Contains("PARTIDA BERRIA"))
            {
                return new { errorea = "ezin izan da PARTIDA BERRIA hautatu", hasieran, hautatua };
            }

            await Sakatu("Enter");
            float t0 = Time.unscaledTime;
            while ((!SceneManager.GetActiveScene().name.StartsWith("Mision0", StringComparison.Ordinal) || QaEgoera.Jokalaria() == null) && Time.unscaledTime - t0 < muga)
            {
                await Itxaron(0.25f);
            }

            return new { hasieran, hautatua, eszena = SceneManager.GetActiveScene().name, jokalaria = QaEgoera.Jokalaria() != null, segundoak = QaEgoera.R(Time.unscaledTime - t0, 1) };
        }

        // ---------- Diagnostikoak (EZ sarrera) ----------

        /// <summary>
        /// DIAGNOSTIKOA, ez sarrera-proba: jokalaria zuzenean kokatu (posizio eta orientazio baliokideak alderatzeko, adib. A10 zuzenketa
        /// baten aurretik eta ondoren). Mugimendu-probetan ez erabili.
        /// </summary>
        public static object Kokatu(float x, float y, float z, float yaw, float pitch = 0f)
        {
            if (!QaSaioa.Prest || !Application.isPlaying)
            {
                throw new InvalidOperationException("QA saioa eta Play modua behar dira.");
            }

            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            if (j == null)
            {
                return new { errorea = "ez dago jokalaririk" };
            }

            CharacterController cc = j.GetComponent<CharacterController>();
            bool gaituta = cc != null && cc.enabled;
            if (cc != null)
            {
                cc.enabled = false;
            }

            j.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            typeof(EsploratzaileKontrola).GetField("_pitch", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(j, -pitch);
            Transform burua = QaEgoera.Burua(j);
            if (burua != null)
            {
                burua.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
            }

            if (cc != null)
            {
                cc.enabled = gaituta;
            }

            Debug.Log($"{QaSaioa.Marka}_KOKATU (diagnostikoa, ez sarrera) ({x:0.00}, {y:0.00}, {z:0.00}) yaw {yaw:0} pitch {pitch:0}");
            return new { oharra = "DIAGNOSTIKOA: kokapen zuzena, ez da sarrera-proba", egoera = QaEgoera.Laburpena() };
        }

        /// <summary>
        /// Neurketa-argazkia saioaren argazkiak.tsv-ra (posizioa, orientazioa, SH, argi zuzena, kamera, errendimendua): A10 zuzenketa
        /// baten aurretik eta ondoren posizio berberetan alderatzeko. Errendimendua: UnityStats (Editorea; Pipeline-ren diagnostics get_performance ere bai).
        /// </summary>
        public static object Argazkia(string izena)
        {
            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            if (j == null || !QaSaioa.Aktibo)
            {
                return new { errorea = "jokalaririk edo QA saiorik ez" };
            }

            QaEgoera.ArgiZenbakiak(j, out float shHoriz, out float shGora, out float zuzena);
            Type estatistikak = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.UnityStats");
            string Stat(string izena2) => estatistikak?.GetProperty(izena2, BindingFlags.Static | BindingFlags.Public)?.GetValue(null)?.ToString() ?? "?";
            Vector3 p = j.transform.position;
            string fitxategia = Path.Combine(QaSaioa.SaioKarpeta, "argazkiak.tsv");
            if (!File.Exists(fitxategia))
            {
                File.WriteAllText(fitxategia, "ordua\tizena\teszena\tx\ty\tz\tyaw\tpitch\tsh_horiz\tsh_gora\tzuzena\tkamera\tdrawCalls\tsetPass\tsrpBatcherDrawCalls\tframeTime_s" + Environment.NewLine);
            }

            string Z(float f, string formatua) => f.ToString(formatua, CultureInfo.InvariantCulture);
            string Garbia(string s) => s.Replace('\t', ' ').Replace('\n', ' ');
            string kamera = QaEgoera.KameraZeharkatzea(j) ?? "ondo";
            string lerroa = string.Join("\t", DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture), Garbia(izena), SceneManager.GetActiveScene().name,
                Z(p.x, "0.00"), Z(p.y, "0.00"), Z(p.z, "0.00"), Z(j.BegiradaYaw, "0.0"), Z(j.BegiradaPitch, "0.0"),
                Z(shHoriz, "0.0000"), Z(shGora, "0.0000"), Z(zuzena, "0.0000"), Garbia(kamera),
                Stat("drawCalls"), Stat("setPassCalls"), Stat("srpBatcherDrawCalls"), Stat("frameTime"));
            File.AppendAllText(fitxategia, lerroa + Environment.NewLine);
            return new { fitxategia, lerroa };
        }
    }
}
