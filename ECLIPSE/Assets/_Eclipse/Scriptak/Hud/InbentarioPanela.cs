using System.Collections.Generic;
using Eclipse.Borroka;
using Eclipse.Inbentarioak;
using Eclipse.Misioak;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eclipse.Hud
{
    /// <summary>
    /// Inbentarioa (Tab), A9: pantaila txiki bat EKIPAMENDUA ETA DATUAK — benetan dagoena bakarrik: bi armak (EMP pistola eta fusila,
    /// ereduen ikonoekin; fusila lortu arte, blokeatuta eta non dagoen), objektuak (bizitza eta osasun-kitak, EMP energia, fusil-balak)
    /// eta datu-nukleoak misioz misio (zertarako balio duten). Ranura hutsik eta motxila-sarearik ez. Araurik ez: egoera Inbentarioa,
    /// GameSession, JokalariArma eta JokalariBizitza-rena da.
    /// </summary>
    internal sealed class InbentarioPanela
    {
        private const float Zabalera = 900f;
        private const float Altuera = 704f;
        private const float Tartea = 0.1f;

        private static readonly (string Eszena, string Izena)[] Misioak =
        {
            ("Mision01_Laborategia", "1. LABORATEGIA"),
            ("Mision02_Energia", "2. ENERGIA"),
            ("Mision03_Erreaktorea", "3. ERREAKTOREA"),
        };

        private readonly GameSession _saioa;
        private readonly LevelManager _kudeatzailea;
        private readonly RectTransform _erroa;
        private readonly ArmaTxartela[] _armak = new ArmaTxartela[2];
        private readonly Lauza _bizitza;
        private readonly Lauza _emp;
        private readonly Lauza _fusil;
        private readonly List<MisioZutabea> _misioak = new List<MisioZutabea>();
        private readonly Text _nukleoGuztira;
        private readonly Text _artxiboa;
        private JokalariArma _arma;
        private JokalariBizitza _jokalariBizitza;
        private float _hurrengoa;

        public InbentarioPanela(HudFabrika f, Transform gurasoa, Transform jokoGeruza, GameSession saioa, LevelManager kudeatzailea)
        {
            _saioa = saioa;
            _kudeatzailea = kudeatzailea;

            Image estalkia = f.Irudia("Inbentarioa", gurasoa, f.Karratua, new Color(0.01f, 0.025f, 0.04f, 0.72f));
            _erroa = estalkia.rectTransform;
            HudFabrika.Bete(_erroa);

            RectTransform kaxa = f.Panela("Kaxa", _erroa, HudKoloreak.Ziana, new Color(0.02f, 0.05f, 0.075f, 0.95f));
            HudFabrika.Kokatu(kaxa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Zabalera, Altuera));
            Irudia(f, kaxa, "GoikoMarra", new Vector2(0f, 0f), new Vector2(Zabalera, 2f), HudKoloreak.Ziana);

            Testua(f, kaxa, "Azpititulua", "E K I P A M E N D U A   E T A   D A T U A K", 15, HudKoloreak.Ziana, new Vector2(36f, -24f), new Vector2(600f, 20f), FontStyle.Bold);
            Testua(f, kaxa, "Izenburua", "INBENTARIOA", 34, HudKoloreak.Zuria, new Vector2(36f, -44f), new Vector2(600f, 44f), FontStyle.Bold, itzala: true);
            // A13.1: itxi eta (mandoan) datu-panelak, ikonoekin azken gailuaren arabera.
            Sarrera.KontrolLaguntza itxi = Sarrera.KontrolLaguntza.Sortu(kaxa, "Itxi", 17, HudKoloreak.Grisa, TextAnchor.MiddleRight);
            itxi.Ezarri("@Inbentarioa", "@PanelAtzera", "Itxi", "ps:·", "@PanelFitxaAurrekoa", "@PanelFitxaHurrengoa", "ps:Mapa · artxiboa");
            var irt = (RectTransform)itxi.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(1f, 1f);
            irt.anchoredPosition = new Vector2(-36f, -46f);

            Atala(f, kaxa, "ARMAK", -98f);
            _armak[0] = new ArmaTxartela(f, kaxa, new Vector2(36f, -124f), "1", "EMP PISTOLA", "Talka elektromagnetikoa · tiro bakarra · larrialdiko karga",
                Resources.Load<Sprite>("Hud/T_Ikonoa_EmpPistola"), HudKoloreak.Ziana);
            _armak[1] = new ArmaTxartela(f, kaxa, new Vector2(454f, -124f), "2", "FUSILA · SCI-FI AK", "Automatikoa · 30 balako kargadorea · atzerakada txikia",
                Resources.Load<Sprite>("Hud/T_Ikonoa_Fusila"), new Color(1f, 0.78f, 0.45f));

            Atala(f, kaxa, "OBJEKTUAK", -290f);
            _bizitza = new Lauza(f, kaxa, new Vector2(36f, -316f), "BIZITZA", Ikonoa.Gurutzea, new Color(0.4f, 1f, 0.55f));
            _emp = new Lauza(f, kaxa, new Vector2(315f, -316f), "EMP ENERGIA", Ikonoa.Zelula, HudKoloreak.Ziana);
            _fusil = new Lauza(f, kaxa, new Vector2(594f, -316f), "FUSIL-BALAK", Ikonoa.Balak, new Color(1f, 0.78f, 0.45f));

            Atala(f, kaxa, "DATU-NUKLEOAK", -436f);
            _nukleoGuztira = Testua(f, kaxa, "NukleoGuztira", string.Empty, 17, HudKoloreak.Zuria, new Vector2(-36f, -436f), new Vector2(360f, 24f), FontStyle.Bold, TextAnchor.UpperRight);
            Eskuinera(_nukleoGuztira.rectTransform);
            Testua(f, kaxa, "NukleoAzalpena", "Ikertzaileen azken erregistroak. Nukleo bakoitza +150 puntu; misio bateko guztiak biltzean, bilduma osatua: +500.",
                15, HudKoloreak.Grisa, new Vector2(36f, -462f), new Vector2(Zabalera - 72f, 22f));
            for (int i = 0; i < Misioak.Length; i++)
            {
                _misioak.Add(new MisioZutabea(f, kaxa, new Vector2(36f + i * 279f, -492f), Misioak[i].Izena));
            }

            // A11.11: artxiboa (dokumentuak, pistak eta erabakiak): laburpena eta nola ireki (irakurgailu bakarra: ArtxiboPanela).
            Atala(f, kaxa, "ARTXIBOA", -618f);
            _artxiboa = Testua(f, kaxa, "Artxiboa", string.Empty, 17, HudKoloreak.Zuria, new Vector2(36f, -646f), new Vector2(Zabalera - 72f, 26f));
            _artxiboa.supportRichText = true;

            Erakutsi(false);
        }

        public bool Irekita => _erroa.gameObject.activeSelf;

        /// <summary>A9: ikusgai dauden arma-ranurak (2: EMP eta fusila). Probetarako.</summary>
        public int ArmaRanurak => _armak.Length;

        /// <summary>A9: panelaren laburpena (armak, objektuak, nukleoak), probetarako eta erregistrorako.</summary>
        public string Laburpena { get; private set; } = string.Empty;

        public void Erakutsi(bool ikusgai)
        {
            _erroa.gameObject.SetActive(ikusgai);
            _hurrengoa = 0f;
            if (ikusgai)
            {
                Eguneratu();
            }
        }

        public void Eguneratu()
        {
            if (!Irekita || Time.unscaledTime < _hurrengoa)
            {
                return;
            }

            _hurrengoa = Time.unscaledTime + Tartea;
            _arma ??= Object.FindAnyObjectByType<JokalariArma>();
            _jokalariBizitza ??= _arma != null ? _arma.GetComponent<JokalariBizitza>() : null;
            bool fusilaDu = _arma != null && _arma.FusilaDu;
            ArmaMota aktiboa = _arma != null ? _arma.Aktiboa : ArmaMota.Emp;

            _armak[0].Erakutsi(true, aktiboa == ArmaMota.Emp, _arma != null ? _arma.Logika : null, null);
            _armak[1].Erakutsi(fusilaDu, fusilaDu && aktiboa == ArmaMota.Fusila, fusilaDu ? _arma.FusilLogika : null, "Energia-sektoreko armategian dago (2. misioaren hasieran)");

            BizitzaLogika b = _jokalariBizitza != null ? _jokalariBizitza.Logika : null;
            _bizitza.Erakutsi(b != null ? $"{Mathf.CeilToInt(b.Unekoa)} / {Mathf.CeilToInt(b.Gehienez)}" : "—", b != null ? b.Unekoa / b.Gehienez : 0f,
                "Osasun-kitak: +30, berehala", true);
            ArmaLogika emp = _arma != null ? _arma.Logika : null;
            _emp.Erakutsi(emp != null ? $"{emp.Erreserba} / {emp.ErreserbaGehienez}" : "—", emp != null ? (float)emp.Erreserba / emp.ErreserbaGehienez : 0f,
                "Munstroek eta terminalek uzten dituzte", true);
            ArmaLogika fusil = fusilaDu ? _arma.FusilLogika : null;
            _fusil.Erakutsi(fusil != null ? $"{fusil.Erreserba} / {fusil.ErreserbaGehienez}" : "—", fusil != null ? (float)fusil.Erreserba / fusil.ErreserbaGehienez : 0f,
                fusil != null ? "Bala-kaxak: munstroek uzten dituzte" : "Fusila lortu arte ez", fusil != null);

            _artxiboa.text = Narratiba.NarratibaKudeatzailea.ArtxiboLaburpena();
            string unekoa = SceneManager.GetActiveScene().name;
            int bildutakoak = 0;
            int guztira = 0;
            var laburpena = new System.Text.StringBuilder();
            for (int i = 0; i < Misioak.Length; i++)
            {
                string eszena = Misioak[i].Eszena;
                int g = _saioa.Guztirak.TryGetValue(eszena, out int balioa) ? balioa : -1;
                if (eszena == unekoa && _kudeatzailea != null)
                {
                    g = _kudeatzailea.BildumakGuztira;
                }

                int n = _saioa.EszenakoBildutakoak(eszena);
                bildutakoak += n;
                guztira += Mathf.Max(0, g);
                _misioak[i].Erakutsi(n, g, eszena == unekoa);
                laburpena.Append($"{Misioak[i].Izena} {n}/{(g < 0 ? "?" : g.ToString())}; ");
            }

            _nukleoGuztira.text = $"GUZTIRA  {bildutakoak} / {guztira}";
            Laburpena = $"EMP {(emp != null ? $"{emp.Kargadorean}/{emp.Erreserba}" : "-")} {(aktiboa == ArmaMota.Emp ? "[aktiboa]" : string.Empty)} | "
                        + $"FUSILA {(fusil != null ? $"{fusil.Kargadorean}/{fusil.Erreserba}" : "blokeatuta")} {(aktiboa == ArmaMota.Fusila ? "[aktiboa]" : string.Empty)} | "
                        + $"bizitza {_bizitza.Balioa} | nukleoak {laburpena}";
        }

        // ---------- Laguntzaileak (HudFabrika gainean: goiko-ezkerreko aingura, pixelak 1920×1080 erreferentzian) ----------

        private static Image Irudia(HudFabrika f, Transform gurasoa, string izena, Vector2 pos, Vector2 tamaina, Color kolorea, Sprite sprite = null)
        {
            Image i = f.Irudia(izena, gurasoa, sprite != null ? sprite : f.Karratua, kolorea);
            HudFabrika.Kokatu(i.rectTransform, Vector2.up, Vector2.up, pos, tamaina);
            return i;
        }

        private static Text Testua(HudFabrika f, Transform gurasoa, string izena, string testua, int tamaina, Color kolorea, Vector2 pos, Vector2 neurria,
            FontStyle estiloa = FontStyle.Normal, TextAnchor lerrokatzea = TextAnchor.UpperLeft, bool itzala = false)
        {
            Text t = f.Testua(izena, gurasoa, tamaina, kolorea, lerrokatzea, estiloa, itzala);
            t.text = testua;
            HudFabrika.Kokatu(t.rectTransform, Vector2.up, Vector2.up, pos, neurria);
            return t;
        }

        /// <summary>Eskuineko ertzetik neurtua (goiko-eskuineko aingura).</summary>
        private static void Eskuinera(RectTransform r)
        {
            Vector2 pos = r.anchoredPosition;
            r.anchorMin = Vector2.one;
            r.anchorMax = Vector2.one;
            r.pivot = Vector2.one;
            r.anchoredPosition = pos;
        }

        private static void Atala(HudFabrika f, RectTransform kaxa, string izena, float y)
        {
            Testua(f, kaxa, izena, Tartekatu(izena), 15, HudKoloreak.Anbarra, new Vector2(36f, y), new Vector2(400f, 20f), FontStyle.Bold);
            Irudia(f, kaxa, $"{izena}_Marra", new Vector2(36f, y - 20f), new Vector2(Zabalera - 72f, 1f), new Color(1f, 0.72f, 0.2f, 0.25f));
        }

        private static string Tartekatu(string s) => string.Join(" ", s.ToCharArray()).Replace("   ", "     ");

        private enum Ikonoa
        {
            Gurutzea,
            Zelula,
            Balak,
        }

        /// <summary>Arma baten txartela: tekla, ereduaren ikonoa, izena, azalpena, munizioa eta egoera (aktiboa / hautatu / blokeatuta).</summary>
        private sealed class ArmaTxartela
        {
            private const float W = 410f;
            private const float H = 150f;
            private readonly Image _fondoa;
            private readonly Image _marra;
            private readonly Image _ikonoa;
            private readonly Text _izena;
            private readonly Text _azalpena;
            private readonly Text _munizioa;
            private readonly Text _munizioEtiketa;
            private readonly Text _egoera;
            private readonly Image _teklaFondoa;
            private readonly Text _tekla;
            private readonly string _azalpenTestua;
            private readonly Color _kolorea;

            public ArmaTxartela(HudFabrika f, RectTransform kaxa, Vector2 pos, string tekla, string izena, string azalpena, Sprite ikonoa, Color kolorea)
            {
                _kolorea = kolorea;
                _azalpenTestua = azalpena;
                _fondoa = Irudia(f, kaxa, $"Arma_{tekla}", pos, new Vector2(W, H), HudKoloreak.Ranura);
                _marra = Irudia(f, _fondoa.transform, "Marra", Vector2.zero, new Vector2(4f, H), kolorea);
                _teklaFondoa = Irudia(f, _fondoa.transform, "Tekla", new Vector2(16f, -14f), new Vector2(30f, 30f), HudKoloreak.ZianIluna);
                _tekla = Testua(f, _teklaFondoa.transform, "Zenbakia", tekla, 20, HudKoloreak.Zuria, Vector2.zero, new Vector2(30f, 30f), FontStyle.Bold, TextAnchor.MiddleCenter);
                // A13.1: aukeratzeko kontrola ikonoarekin (1 / 2 teklak edo gurutzea ← / ↑); lauki zaharra ezkutuan.
                _teklaFondoa.enabled = false;
                _tekla.enabled = false;
                Sarrera.KontrolLaguntza glifoa = Sarrera.KontrolLaguntza.Sortu(_teklaFondoa.transform, "Kontrola", 18, HudKoloreak.Zuria, TextAnchor.MiddleLeft);
                glifoa.Ezarri(tekla == "1" ? "@ArmaEmp" : tekla == "2" ? "@ArmaFusila" : "@ArmaKatana");
                var grt = (RectTransform)glifoa.transform;
                grt.anchorMin = grt.anchorMax = new Vector2(0f, 0.5f);
                grt.anchoredPosition = Vector2.zero;
                _ikonoa = Irudia(f, _fondoa.transform, "Ikonoa", new Vector2(54f, -6f), new Vector2(226f, 86f), kolorea, ikonoa);
                _ikonoa.preserveAspect = true;
                _ikonoa.enabled = ikonoa != null;
                _izena = Testua(f, _fondoa.transform, "Izena", izena, 22, HudKoloreak.Zuria, new Vector2(16f, -92f), new Vector2(W - 150f, 28f), FontStyle.Bold);
                _azalpena = Testua(f, _fondoa.transform, "Azalpena", azalpena, 14, HudKoloreak.Grisa, new Vector2(16f, -120f), new Vector2(W - 32f, 20f));
                _munizioa = Testua(f, _fondoa.transform, "Munizioa", string.Empty, 32, kolorea, new Vector2(-16f, -16f), new Vector2(150f, 40f), FontStyle.Bold, TextAnchor.UpperRight, true);
                Eskuinera(_munizioa.rectTransform);
                _munizioEtiketa = Testua(f, _fondoa.transform, "MunizioEtiketa", "KARGADOREA / ERRESERBA", 11, HudKoloreak.Grisa, new Vector2(-16f, -58f), new Vector2(170f, 16f),
                    lerrokatzea: TextAnchor.UpperRight);
                Eskuinera(_munizioEtiketa.rectTransform);
                _egoera = Testua(f, _fondoa.transform, "Egoera", string.Empty, 13, kolorea, new Vector2(-16f, -98f), new Vector2(130f, 18f), FontStyle.Bold, TextAnchor.UpperRight);
                Eskuinera(_egoera.rectTransform);
            }

            public void Erakutsi(bool lortuta, bool aktiboa, ArmaLogika logika, string nonDagoen)
            {
                _fondoa.color = aktiboa ? new Color(0.07f, 0.2f, 0.27f, 0.95f) : lortuta ? HudKoloreak.Ranura : new Color(0.05f, 0.08f, 0.1f, 0.9f);
                _marra.color = aktiboa ? _kolorea : lortuta ? new Color(_kolorea.r, _kolorea.g, _kolorea.b, 0.35f) : new Color(0.4f, 0.45f, 0.5f, 0.3f);
                _teklaFondoa.color = aktiboa ? new Color(_kolorea.r * 0.5f, _kolorea.g * 0.5f, _kolorea.b * 0.5f, 1f) : new Color(0.12f, 0.2f, 0.25f, lortuta ? 1f : 0.5f);
                _tekla.color = lortuta ? HudKoloreak.Zuria : HudKoloreak.Grisa;
                _ikonoa.color = aktiboa ? Color.Lerp(_kolorea, Color.white, 0.3f) : lortuta ? new Color(0.78f, 0.85f, 0.9f, 0.85f) : new Color(0.35f, 0.4f, 0.45f, 0.45f);
                _izena.color = lortuta ? HudKoloreak.Zuria : HudKoloreak.Grisa;
                _azalpena.text = lortuta ? _azalpenTestua : nonDagoen;
                _munizioa.text = logika != null ? $"{logika.Kargadorean} / {logika.Erreserba}" : "— / —";
                _munizioa.color = lortuta ? _kolorea : new Color(0.45f, 0.5f, 0.55f);
                _munizioEtiketa.enabled = lortuta;
                _egoera.text = aktiboa ? "● ESKUAN" : lortuta ? "HAUTATU" : "BLOKEATUTA";
                _egoera.color = aktiboa ? _kolorea : lortuta ? HudKoloreak.Grisa : new Color(1f, 0.45f, 0.4f, 0.9f);
            }
        }

        /// <summary>Objektu baten lauza: ikonoa, izena, balioa, barra eta ohar laburra.</summary>
        private sealed class Lauza
        {
            private const float W = 270f;
            private const float H = 104f;
            private readonly Text _balioa;
            private readonly Text _oharra;
            private readonly Image _barra;
            private readonly Color _kolorea;

            public Lauza(HudFabrika f, RectTransform kaxa, Vector2 pos, string izena, Ikonoa ikonoa, Color kolorea)
            {
                _kolorea = kolorea;
                Image fondoa = Irudia(f, kaxa, $"Lauza_{izena}", pos, new Vector2(W, H), HudKoloreak.Ranura);
                IkonoaMarraztu(f, fondoa.transform, ikonoa, kolorea);
                Testua(f, fondoa.transform, "Izena", Tartekatu(izena), 13, HudKoloreak.Grisa, new Vector2(66f, -14f), new Vector2(W - 80f, 18f), FontStyle.Bold);
                _balioa = Testua(f, fondoa.transform, "Balioa", string.Empty, 26, kolorea, new Vector2(66f, -32f), new Vector2(W - 80f, 34f), FontStyle.Bold, itzala: true);
                Irudia(f, fondoa.transform, "BarraAtzea", new Vector2(16f, -74f), new Vector2(W - 32f, 4f), new Color(1f, 1f, 1f, 0.08f));
                _barra = Irudia(f, fondoa.transform, "Barra", new Vector2(16f, -74f), new Vector2(W - 32f, 4f), kolorea);
                _barra.type = Image.Type.Filled;
                _barra.fillMethod = Image.FillMethod.Horizontal;
                _oharra = Testua(f, fondoa.transform, "Oharra", string.Empty, 13, HudKoloreak.Grisa, new Vector2(16f, -84f), new Vector2(W - 32f, 18f));
            }

            public string Balioa => _balioa.text;

            public void Erakutsi(string balioa, float betetzea, string oharra, bool aktiboa)
            {
                _balioa.text = balioa;
                _balioa.color = aktiboa ? _kolorea : new Color(0.45f, 0.5f, 0.55f);
                _barra.fillAmount = Mathf.Clamp01(betetzea);
                _oharra.text = oharra;
            }

            private static void IkonoaMarraztu(HudFabrika f, Transform gurasoa, Ikonoa ikonoa, Color k)
            {
                switch (ikonoa)
                {
                    case Ikonoa.Gurutzea:
                        Irudia(f, gurasoa, "Ikonoa_H", new Vector2(18f, -30f), new Vector2(34f, 12f), k);
                        Irudia(f, gurasoa, "Ikonoa_V", new Vector2(29f, -19f), new Vector2(12f, 34f), k);
                        break;
                    case Ikonoa.Zelula:
                        Irudia(f, gurasoa, "Ikonoa_Gorputza", new Vector2(24f, -20f), new Vector2(20f, 34f), new Color(k.r, k.g, k.b, 0.35f));
                        Irudia(f, gurasoa, "Ikonoa_Betea", new Vector2(27f, -32f), new Vector2(14f, 19f), k);
                        Irudia(f, gurasoa, "Ikonoa_Txapela", new Vector2(29f, -15f), new Vector2(10f, 5f), k);
                        break;
                    default:
                        for (int i = 0; i < 3; i++)
                        {
                            Irudia(f, gurasoa, $"Ikonoa_Bala{i}", new Vector2(18f + i * 11f, -24f), new Vector2(7f, 28f), k);
                            Irudia(f, gurasoa, $"Ikonoa_Punta{i}", new Vector2(19f + i * 11f, -18f), new Vector2(5f, 6f), new Color(1f, 0.9f, 0.7f));
                        }

                        break;
                }
            }
        }

        /// <summary>Misio baten datu-nukleoak: izena, kopurua, erronbo-ilara eta egoera.</summary>
        private sealed class MisioZutabea
        {
            private const float W = 270f;
            private const int ErronboGehienez = 8;
            private readonly Image _fondoa;
            private readonly Text _izena;
            private readonly Text _kopurua;
            private readonly Text _egoera;
            private readonly Image[] _erronboak = new Image[ErronboGehienez];

            public MisioZutabea(HudFabrika f, RectTransform kaxa, Vector2 pos, string izena)
            {
                _fondoa = Irudia(f, kaxa, $"Misioa_{izena}", pos, new Vector2(W, 88f), HudKoloreak.Ranura);
                _izena = Testua(f, _fondoa.transform, "Izena", izena, 15, HudKoloreak.Zuria, new Vector2(14f, -12f), new Vector2(170f, 20f), FontStyle.Bold);
                _kopurua = Testua(f, _fondoa.transform, "Kopurua", string.Empty, 24, HudKoloreak.Ziana, new Vector2(-14f, -8f), new Vector2(100f, 30f), FontStyle.Bold, TextAnchor.UpperRight);
                Eskuinera(_kopurua.rectTransform);
                for (int i = 0; i < ErronboGehienez; i++)
                {
                    _erronboak[i] = Irudia(f, _fondoa.transform, $"Nukleoa_{i}", new Vector2(14f + i * 26f, -42f), new Vector2(18f, 18f), HudKoloreak.Ziana, f.Erronboa);
                }

                _egoera = Testua(f, _fondoa.transform, "Egoera", string.Empty, 12, HudKoloreak.Grisa, new Vector2(14f, -66f), new Vector2(W - 28f, 16f));
            }

            public void Erakutsi(int bildutakoak, int guztira, bool unekoa)
            {
                bool ezaguna = guztira >= 0;
                _fondoa.color = unekoa ? new Color(0.07f, 0.2f, 0.27f, 0.95f) : HudKoloreak.Ranura;
                _izena.color = ezaguna ? HudKoloreak.Zuria : HudKoloreak.Grisa;
                _kopurua.text = ezaguna ? $"{bildutakoak} / {guztira}" : "— / —";
                bool osatua = ezaguna && guztira > 0 && bildutakoak >= guztira;
                _kopurua.color = osatua ? HudKoloreak.Anbarra : ezaguna ? HudKoloreak.Ziana : new Color(0.45f, 0.5f, 0.55f);
                for (int i = 0; i < _erronboak.Length; i++)
                {
                    _erronboak[i].enabled = ezaguna && i < guztira;
                    _erronboak[i].color = i < bildutakoak ? (osatua ? HudKoloreak.Anbarra : HudKoloreak.Ziana) : new Color(0.25f, 0.4f, 0.48f, 0.5f);
                }

                _egoera.text = !ezaguna ? "Oraindik ez da bisitatu" : osatua ? "BILDUMA OSATUA  ·  +500" : unekoa ? "Misio honetan" : $"{guztira - bildutakoak} falta";
                _egoera.color = osatua ? HudKoloreak.Anbarra : HudKoloreak.Grisa;
            }
        }
    }
}
