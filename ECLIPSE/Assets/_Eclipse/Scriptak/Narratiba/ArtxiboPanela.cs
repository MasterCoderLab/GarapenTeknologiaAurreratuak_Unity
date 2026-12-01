using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11.11: ARTXIBOA, dokumentuen irakurgailua (TextMeshPro + uGUI, kodez eraikia): marko industriala (ertzak, izkinetako euskarriak,
    /// eskaner-lerroak), fitxak (dokumentuak / pistak / erabakiak), zerrenda (segurtasun-mailaren kolorea, "BERRIA" ikusi gabeentzat,
    /// pista eta ahotsaren ikurrak), fitxa (kodea, maila, egilea, data, saila, gaia, mota), gorputza korritzeko barrarekin, pistaren kaxa,
    /// eta oina (aurrekoa / hurrengoa, itxi, kontrolen laguntza). Saguarekin klik eta gurpila; teklatua eta mandoa NarratibaKudeatzailea-k.
    /// Ez du egoerarik gordetzen: kudeatzaileak <see cref="Eguneratu"/> deitzen du datuekin.
    /// </summary>
    internal sealed class ArtxiboPanela
    {
        public readonly struct Sarrera
        {
            public Sarrera(string izenburua, string azpia, Color maila, bool berria, bool pista, bool ahotsa)
            {
                Izenburua = izenburua;
                Azpia = azpia;
                Maila = maila;
                Berria = berria;
                Pista = pista;
                Ahotsa = ahotsa;
            }

            public string Izenburua { get; }
            public string Azpia { get; }
            public Color Maila { get; }
            public bool Berria { get; }
            public bool Pista { get; }
            public bool Ahotsa { get; }
        }

        public sealed class Edukia
        {
            public string MailaTestua = string.Empty;
            public Color MailaKolorea = Ziana;
            public bool MailaKliska;
            public string Izenburua = string.Empty;
            public string[] Datuak = Array.Empty<string>();
            public string Gorputza = string.Empty;
            public Color GorputzKolorea = TestuArgia;
            public string Pista = string.Empty;
            public bool Ahotsa;
        }

        // ---------- Paleta (HUD-aren ildoan: ziana informazioa, laranja/gorria alertak) ----------
        internal static readonly Color Ziana = new Color(0.25f, 0.85f, 1f);
        internal static readonly Color ZianIluna = new Color(0.16f, 0.42f, 0.52f);
        internal static readonly Color Anbarra = new Color(1f, 0.72f, 0.2f);
        internal static readonly Color Gorria = new Color(1f, 0.33f, 0.28f);
        internal static readonly Color Berdea = new Color(0.45f, 0.95f, 0.6f);
        internal static readonly Color TestuArgia = new Color(0.86f, 0.92f, 0.95f);
        internal static readonly Color Grisa = new Color(0.5f, 0.58f, 0.63f);
        private static readonly Color Fondoa = new Color(0.02f, 0.035f, 0.05f, 0.97f);
        private static readonly Color Ranura = new Color(0.035f, 0.055f, 0.075f, 1f);

        private const float Zabalera = 1640f;
        private const float Altuera = 920f;
        private const float ZerrendaZabalera = 500f;
        private const float SarreraAltuera = 66f;

        private readonly TMP_FontAsset _izenburuLetra;
        private readonly TMP_FontAsset _izenburuLodia;
        private readonly TMP_FontAsset _testuLetra;
        private readonly TMP_FontAsset _testuLodia;
        private readonly Sprite _karratua;

        private readonly RectTransform _erroa;
        private readonly TextMeshProUGUI[] _fitxak = new TextMeshProUGUI[3];
        private readonly Image[] _fitxaFondoak = new Image[3];
        private readonly TextMeshProUGUI _kontagailua;
        private readonly RectTransform _zerrendaEdukia;
        private readonly ScrollRect _zerrendaKorritu;
        private readonly List<(RectTransform Rt, Image Fondoa, Image Marra, Image Maila, TextMeshProUGUI Izena, TextMeshProUGUI Azpia, TextMeshProUGUI Etiketa)> _sarrerak =
            new List<(RectTransform, Image, Image, Image, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI)>();

        private readonly Image _mailaZerrenda;
        private readonly TextMeshProUGUI _mailaTestua;
        private readonly TextMeshProUGUI _izenburua;
        private readonly TextMeshProUGUI _datuak;
        private readonly ScrollRect _gorputzKorritu;
        private readonly TextMeshProUGUI _gorputza;
        private readonly RectTransform _pistaKaxa;
        private readonly TextMeshProUGUI _pista;
        private readonly TextMeshProUGUI _laguntza;
        private readonly Button _aurrekoa;
        private readonly Button _hurrengoa;
        private bool _kliska;

        /// <summary>Saguaren ekintzak (kudeatzaileak entzuten ditu): zerrendako indizea, fitxa, aurrekoa/hurrengoa (−1/+1), itxi.</summary>
        public event Action<int> Hautatu;

        public event Action<int> FitxaAukeratu;

        public event Action<int> Mugitu;

        public event Action Itxi;

        public bool Ikusgai => _erroa.gameObject.activeSelf;

        public int ZerrendaKopurua { get; private set; }

        /// <summary>Probetarako: gorputzaren korritze-posizioa (1 = goian, 0 = behean) eta korritu daitekeen.</summary>
        public float Korritzea => _gorputzKorritu.verticalNormalizedPosition;

        public bool Korritzekoa => _gorputza.rectTransform.rect.height > ((RectTransform)_gorputzKorritu.transform).rect.height + 1f;

        public string GorputzTestua => _gorputza.text;

        public string IzenburuTestua => _izenburua.text;

        public ArtxiboPanela(Transform gurasoa)
        {
            _izenburuLetra = Letra("Montserrat-SemiBold SDF");
            _izenburuLodia = Letra("Montserrat-Bold SDF");
            _testuLetra = Letra("SourceCodePro-Regular SDF");
            _testuLodia = Letra("SourceCodePro-Semibold SDF");
            var tx = new Texture2D(4, 4) { name = "Artxiboa_Karratua" };
            var pix = new Color[16];
            for (int i = 0; i < pix.Length; i++)
            {
                pix[i] = Color.white;
            }

            tx.SetPixels(pix);
            tx.Apply();
            _karratua = Sprite.Create(tx, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);

            // Estalkia: jokoa iluntzen du eta saguaren klikak harrapatzen ditu.
            _erroa = Irudia("Artxiboa", gurasoa, new Color(0.005f, 0.012f, 0.02f, 0.86f));
            Bete(_erroa);
            RectTransform m = Irudia("Markoa", _erroa, Fondoa);
            Kokatu(m, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Zabalera, Altuera));
            Eskanerra(m);
            Ertzak(m);

            // Goiburua.
            RectTransform goi = Irudia("Goiburua", m, new Color(0.035f, 0.06f, 0.08f, 1f));
            Goian(goi, 0f, 62f);
            RectTransform marra = Irudia("GoiMarra", goi, new Color(Anbarra.r, Anbarra.g, Anbarra.b, 0.85f));
            marra.anchorMin = new Vector2(0f, 0f);
            marra.anchorMax = new Vector2(1f, 0f);
            marra.pivot = new Vector2(0.5f, 1f);
            marra.anchoredPosition = Vector2.zero;
            marra.sizeDelta = new Vector2(0f, 2f);
            TextMeshProUGUI logoa = Testua("Logoa", goi, _izenburuLodia, 26, Ziana, TextAlignmentOptions.MidlineLeft);
            logoa.text = "ECLIPSE<color=#5E7380><size=19>   ·   IKERKETA-SISTEMA   //   </size></color><color=#FFB833>ARTXIBOA</color>";
            logoa.characterSpacing = 6f;
            Ezkerrean(logoa.rectTransform, 30f, 0f, 900f, 62f);
            TextMeshProUGUI saioa = Testua("Saioa", goi, _testuLetra, 15, Grisa, TextAlignmentOptions.MidlineRight);
            saioa.text = "AGENTEA H-7  ·  SARBIDEA: AGINTARITZA  ·  KONEXIOA: ZIFRATUA";
            Eskuinean(saioa.rectTransform, 30f, 0f, 560f, 62f);

            // Fitxak.
            string[] izenak = { "DOKUMENTUAK", "PISTAK", "ERABAKIAK" };
            for (int i = 0; i < 3; i++)
            {
                int f = i;
                RectTransform b = Irudia($"Fitxa_{i}", m, new Color(0.04f, 0.07f, 0.09f, 1f));
                Kokatu(b, new Vector2(0f, 1f), new Vector2(30f + i * 168f, -80f), new Vector2(162f, 40f), new Vector2(0f, 1f));
                _fitxaFondoak[i] = b.GetComponent<Image>();
                Botoia(b, () => FitxaAukeratu?.Invoke(f));
                _fitxak[i] = Testua("Testua", b, _izenburuLetra, 14, Grisa, TextAlignmentOptions.Center);
                _fitxak[i].characterSpacing = 1.5f;
                _fitxak[i].text = izenak[i];
                Bete(_fitxak[i].rectTransform);
            }

            _kontagailua = Testua("Kontagailua", m, _testuLetra, 15, Grisa, TextAlignmentOptions.MidlineRight);
            Kokatu(_kontagailua.rectTransform, new Vector2(0f, 1f), new Vector2(30f + ZerrendaZabalera - 300f, -136f), new Vector2(300f, 24f), new Vector2(0f, 1f));

            // Zerrenda (ezkerra).
            RectTransform zerr = Irudia("Zerrenda", m, Ranura);
            Kokatu(zerr, new Vector2(0f, 1f), new Vector2(30f, -166f), new Vector2(ZerrendaZabalera, 660f), new Vector2(0f, 1f));
            (_zerrendaKorritu, _zerrendaEdukia) = Korritzailea(zerr, false);
            var vl = _zerrendaEdukia.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 4f;
            vl.padding = new RectOffset(6, 14, 6, 6);
            vl.childControlHeight = false;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            _zerrendaEdukia.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Dokumentua (eskuina).
            float x0 = 30f + ZerrendaZabalera + 30f;
            float zab = Zabalera - x0 - 30f;
            RectTransform mailaRt = Irudia("Maila", m, Ziana);
            Kokatu(mailaRt, new Vector2(0f, 1f), new Vector2(x0, -80f), new Vector2(zab, 34f), new Vector2(0f, 1f));
            _mailaZerrenda = mailaRt.GetComponent<Image>();
            _mailaTestua = Testua("Testua", mailaRt, _izenburuLodia, 16, new Color(0.02f, 0.03f, 0.04f), TextAlignmentOptions.MidlineLeft);
            _mailaTestua.characterSpacing = 4f;
            Ezkerrean(_mailaTestua.rectTransform, 14f, 0f, zab - 28f, 34f);
            _izenburua = Testua("Izenburua", m, _izenburuLetra, 30, Color.white, TextAlignmentOptions.TopLeft);
            _izenburua.textWrappingMode = TextWrappingModes.Normal;
            Kokatu(_izenburua.rectTransform, new Vector2(0f, 1f), new Vector2(x0, -126f), new Vector2(zab, 76f), new Vector2(0f, 1f));
            _datuak = Testua("Datuak", m, _testuLetra, 16, TestuArgia, TextAlignmentOptions.TopLeft);
            _datuak.lineSpacing = 18f;
            Kokatu(_datuak.rectTransform, new Vector2(0f, 1f), new Vector2(x0, -204f), new Vector2(zab, 86f), new Vector2(0f, 1f));
            RectTransform bereizlea = Irudia("Bereizlea", m, new Color(Ziana.r, Ziana.g, Ziana.b, 0.25f));
            Kokatu(bereizlea, new Vector2(0f, 1f), new Vector2(x0, -294f), new Vector2(zab, 2f), new Vector2(0f, 1f));
            RectTransform gorp = Irudia("Gorputza", m, new Color(0.012f, 0.022f, 0.03f, 1f));
            Kokatu(gorp, new Vector2(0f, 1f), new Vector2(x0, -304f), new Vector2(zab, 420f), new Vector2(0f, 1f));
            RectTransform gorpEdukia;
            (_gorputzKorritu, gorpEdukia) = Korritzailea(gorp, true);
            _gorputza = Testua("Testua", gorpEdukia, _testuLetra, 22, TestuArgia, TextAlignmentOptions.TopLeft);
            _gorputza.textWrappingMode = TextWrappingModes.Normal;
            _gorputza.lineSpacing = 6f;
            _gorputza.margin = new Vector4(22f, 18f, 30f, 18f);
            RectTransform grt = _gorputza.rectTransform;
            grt.anchorMin = new Vector2(0f, 1f);
            grt.anchorMax = new Vector2(1f, 1f);
            grt.pivot = new Vector2(0.5f, 1f);
            grt.anchoredPosition = Vector2.zero;
            grt.sizeDelta = Vector2.zero;
            var gf = gorpEdukia.gameObject.AddComponent<VerticalLayoutGroup>();
            gf.childControlHeight = true;
            gf.childControlWidth = true;
            gf.childForceExpandHeight = false;
            gorpEdukia.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _pistaKaxa = Irudia("Pista", m, new Color(0.1f, 0.07f, 0.02f, 0.95f));
            Kokatu(_pistaKaxa, new Vector2(0f, 1f), new Vector2(x0, -736f), new Vector2(zab, 74f), new Vector2(0f, 1f));
            RectTransform pistaMarra = Irudia("Marra", _pistaKaxa, Anbarra);
            Kokatu(pistaMarra, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 74f), new Vector2(0f, 0.5f));
            _pista = Testua("Testua", _pistaKaxa, _izenburuLetra, 18, Anbarra, TextAlignmentOptions.MidlineLeft);
            _pista.textWrappingMode = TextWrappingModes.Normal;
            Ezkerrean(_pista.rectTransform, 22f, 0f, zab - 40f, 70f);

            // Oina: aurrekoa / hurrengoa, laguntza eta itxi.
            _aurrekoa = OinBotoia(m, "Aurrekoa", "◄  AURREKOA", new Vector2(30f, 26f), 190f, () => Mugitu?.Invoke(-1));
            _hurrengoa = OinBotoia(m, "Hurrengoa", "HURRENGOA  ►", new Vector2(230f, 26f), 190f, () => Mugitu?.Invoke(1));
            Button itxi = OinBotoia(m, "Itxi", "✕  ITXI", new Vector2(Zabalera - 30f - 150f, 26f), 150f, () => Itxi?.Invoke());
            itxi.GetComponent<Image>().color = new Color(0.16f, 0.05f, 0.04f, 1f);
            _laguntza = Testua("Laguntza", m, _testuLetra, 14, Grisa, TextAlignmentOptions.MidlineLeft);
            Laguntza(false);
            _laguntza.lineSpacing = 10f;
            Kokatu(_laguntza.rectTransform, new Vector2(0f, 0f), new Vector2(450f, 18f), new Vector2(980f, 52f), new Vector2(0f, 0f));

            _erroa.gameObject.SetActive(false);
        }

        public void Erakutsi(bool ikusgai)
        {
            _erroa.gameObject.SetActive(ikusgai);
            if (ikusgai)
            {
                _erroa.SetAsLastSibling();
            }
        }

        /// <summary>Fitxak, zerrenda eta edukia eguneratu.</summary>
        public void Eguneratu(int fitxa, int[] kopuruak, string kontagailua, IReadOnlyList<Sarrera> sarrerak, int hautatua, Edukia e, bool korrituGora)
        {
            for (int i = 0; i < 3; i++)
            {
                bool aktiboa = i == fitxa;
                _fitxaFondoak[i].color = aktiboa ? new Color(0.06f, 0.2f, 0.26f, 1f) : new Color(0.04f, 0.07f, 0.09f, 1f);
                string izena = i == 0 ? "DOKUMENTUAK" : i == 1 ? "PISTAK" : "ERABAKIAK";
                _fitxak[i].text = $"{izena}  <color=#{(aktiboa ? "FFB833" : "5E7380")}>{kopuruak[i]}</color>";
                _fitxak[i].color = aktiboa ? Ziana : Grisa;
            }

            _kontagailua.text = kontagailua;
            ZerrendaKopurua = sarrerak.Count;
            while (_sarrerak.Count < sarrerak.Count)
            {
                _sarrerak.Add(SarreraSortu(_sarrerak.Count));
            }

            for (int i = 0; i < _sarrerak.Count; i++)
            {
                bool badago = i < sarrerak.Count;
                _sarrerak[i].Rt.gameObject.SetActive(badago);
                if (!badago)
                {
                    continue;
                }

                Sarrera s = sarrerak[i];
                bool hautatuta = i == hautatua;
                _sarrerak[i].Fondoa.color = hautatuta ? new Color(0.05f, 0.17f, 0.22f, 1f) : new Color(0.04f, 0.06f, 0.08f, 1f);
                _sarrerak[i].Marra.color = hautatuta ? Ziana : new Color(0f, 0f, 0f, 0f);
                _sarrerak[i].Maila.color = s.Maila;
                _sarrerak[i].Izena.text = s.Izenburua;
                _sarrerak[i].Izena.color = hautatuta ? Color.white : TestuArgia;
                _sarrerak[i].Azpia.text = s.Azpia;
                _sarrerak[i].Etiketa.text = (s.Berria ? "<color=#FFB833>● BERRIA</color>" : string.Empty)
                                             + (s.Pista ? "  <color=#FFB833>◆</color>" : string.Empty) + (s.Ahotsa ? "  <color=#40D9FF>♪</color>" : string.Empty);
            }

            if (hautatua >= 0 && hautatua < sarrerak.Count)
            {
                ZerrendaIkusgai(hautatua);
            }

            _aurrekoa.interactable = hautatua > 0;
            _hurrengoa.interactable = hautatua < sarrerak.Count - 1;
            _mailaZerrenda.gameObject.SetActive(!string.IsNullOrEmpty(e.MailaTestua));
            _mailaZerrenda.color = e.MailaKolorea;
            _mailaTestua.text = e.MailaTestua;
            _kliska = e.MailaKliska;
            _izenburua.text = e.Izenburua;
            _datuak.text = string.Join("\n", e.Datuak);
            _gorputza.color = e.GorputzKolorea;
            _gorputza.text = e.Gorputza + (e.Ahotsa ? "\n\n<color=#40D9FF>♪ ahots-erregistroa erreproduzitzen</color>" : string.Empty);
            _pistaKaxa.gameObject.SetActive(!string.IsNullOrEmpty(e.Pista));
            _pista.text = string.IsNullOrEmpty(e.Pista) ? string.Empty : "◆  PISTA:  " + e.Pista;
            ((RectTransform)_gorputzKorritu.transform).sizeDelta = new Vector2(((RectTransform)_gorputzKorritu.transform).sizeDelta.x, string.IsNullOrEmpty(e.Pista) ? 506f : 420f);
            Canvas.ForceUpdateCanvases();
            if (korrituGora)
            {
                _gorputzKorritu.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>Gorputza korritu (pixeletan, + behera): teklatua eta mandoa.</summary>
        public void Korritu(float pixelak)
        {
            float gehiegizkoa = _gorputza.rectTransform.rect.height - ((RectTransform)_gorputzKorritu.transform).rect.height;
            if (gehiegizkoa <= 1f)
            {
                return;
            }

            _gorputzKorritu.verticalNormalizedPosition = Mathf.Clamp01(_gorputzKorritu.verticalNormalizedPosition - pixelak / gehiegizkoa);
        }

        /// <summary>Maila larrietan (larrialdia, sailkatua) bandaren kliska (denbora errealean).</summary>
        private int _laguntzaModua = -1;

        /// <summary>
        /// A13.1: oineko laguntza azken gailuaren arabera (teklatua edo DualSense). Mandoan: gurutzea ↑ ↓ hautatu, ← → fitxa, eskuineko
        /// makila korritu, zirkulua itxi eta L1 / R1 datu-panelak (mapa, inbentarioa).
        /// </summary>
        public void Laguntza(bool mandoa)
        {
            int modua = mandoa ? 1 : 0;
            if (modua == _laguntzaModua)
            {
                return;
            }

            _laguntzaModua = modua;
            _laguntza.text = mandoa
                ? "DUALSENSE  gurutzea ↑↓ hautatu · gurutzea ←→ fitxa · eskuineko makila korritu\nZirkulua itxi · L1 / R1 inbentarioa eta mapa"
                : "TEKLATUA  W/S hautatu · A/D fitxa · PgUp/PgDn edo gurpila korritu\nEsc / J itxi · M mapa · Tab inbentarioa";
        }

        public void Animatu()
        {
            if (_kliska && _mailaZerrenda.gameObject.activeSelf)
            {
                Color c = _mailaZerrenda.color;
                c.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
                _mailaZerrenda.color = c;
            }
        }

        // ---------- Eraikuntza-laguntzaileak ----------

        private (RectTransform Rt, Image Fondoa, Image Marra, Image Maila, TextMeshProUGUI Izena, TextMeshProUGUI Azpia, TextMeshProUGUI Etiketa) SarreraSortu(int i)
        {
            RectTransform rt = Irudia($"Sarrera_{i}", _zerrendaEdukia, new Color(0.04f, 0.06f, 0.08f, 1f));
            rt.sizeDelta = new Vector2(0f, SarreraAltuera);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = SarreraAltuera;
            int indizea = i;
            Botoia(rt, () => Hautatu?.Invoke(indizea));
            RectTransform marra = Irudia("Hautatua", rt, new Color(0f, 0f, 0f, 0f));
            Kokatu(marra, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, SarreraAltuera), new Vector2(0f, 0.5f));
            RectTransform maila = Irudia("Maila", rt, Ziana);
            Kokatu(maila, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(6f, SarreraAltuera - 18f), new Vector2(0f, 0.5f));
            TextMeshProUGUI izena = Testua("Izena", rt, _izenburuLetra, 17, TestuArgia, TextAlignmentOptions.TopLeft);
            izena.overflowMode = TextOverflowModes.Ellipsis;
            izena.textWrappingMode = TextWrappingModes.NoWrap;
            Kokatu(izena.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -9f), new Vector2(ZerrendaZabalera - 60f, 24f), new Vector2(0f, 1f));
            TextMeshProUGUI azpia = Testua("Azpia", rt, _testuLetra, 13, Grisa, TextAlignmentOptions.TopLeft);
            azpia.overflowMode = TextOverflowModes.Ellipsis;
            azpia.textWrappingMode = TextWrappingModes.NoWrap;
            Kokatu(azpia.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -37f), new Vector2(ZerrendaZabalera - 190f, 20f), new Vector2(0f, 1f));
            TextMeshProUGUI etiketa = Testua("Etiketa", rt, _testuLodia, 13, Anbarra, TextAlignmentOptions.TopRight);
            Kokatu(etiketa.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -37f), new Vector2(160f, 20f), new Vector2(1f, 1f));
            return (rt, rt.GetComponent<Image>(), marra.GetComponent<Image>(), maila.GetComponent<Image>(), izena, azpia, etiketa);
        }

        private void ZerrendaIkusgai(int i)
        {
            Canvas.ForceUpdateCanvases();
            float leihoa = ((RectTransform)_zerrendaKorritu.transform).rect.height;
            float edukia = _zerrendaEdukia.rect.height;
            if (edukia <= leihoa)
            {
                return;
            }

            float goia = 6f + i * (SarreraAltuera + 4f);
            float behea = goia + SarreraAltuera;
            float unekoa = (1f - _zerrendaKorritu.verticalNormalizedPosition) * (edukia - leihoa);
            if (goia < unekoa)
            {
                unekoa = goia;
            }
            else if (behea > unekoa + leihoa)
            {
                unekoa = behea - leihoa;
            }

            _zerrendaKorritu.verticalNormalizedPosition = 1f - Mathf.Clamp01(unekoa / (edukia - leihoa));
        }

        private (ScrollRect, RectTransform) Korritzailea(RectTransform gurasoa, bool barra)
        {
            var sr = gurasoa.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 36f;
            sr.inertia = true;
            sr.decelerationRate = 0.08f;
            RectTransform leihoa = Elementua("Leihoa", gurasoa);
            Bete(leihoa);
            leihoa.offsetMax = new Vector2(barra ? -14f : 0f, 0f);
            leihoa.gameObject.AddComponent<RectMask2D>();
            leihoa.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            RectTransform edukia = Elementua("Edukia", leihoa);
            edukia.anchorMin = new Vector2(0f, 1f);
            edukia.anchorMax = new Vector2(1f, 1f);
            edukia.pivot = new Vector2(0.5f, 1f);
            edukia.anchoredPosition = Vector2.zero;
            edukia.sizeDelta = Vector2.zero;
            sr.viewport = leihoa;
            sr.content = edukia;
            if (barra)
            {
                RectTransform b = Irudia("Barra", gurasoa, new Color(0.05f, 0.09f, 0.11f, 1f));
                b.anchorMin = new Vector2(1f, 0f);
                b.anchorMax = new Vector2(1f, 1f);
                b.pivot = new Vector2(1f, 0.5f);
                b.anchoredPosition = new Vector2(-3f, 0f);
                b.sizeDelta = new Vector2(8f, -12f);
                RectTransform eremua = Elementua("Eremua", b);
                Bete(eremua);
                RectTransform heldulekua = Irudia("Heldulekua", eremua, new Color(Ziana.r, Ziana.g, Ziana.b, 0.75f));
                Bete(heldulekua);
                var sb = b.gameObject.AddComponent<Scrollbar>();
                sb.direction = Scrollbar.Direction.BottomToTop;
                sb.handleRect = heldulekua;
                sb.targetGraphic = heldulekua.GetComponent<Image>();
                sb.navigation = new Navigation { mode = Navigation.Mode.None };
                sr.verticalScrollbar = sb;
                sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
                sr.verticalScrollbarSpacing = 2f;
            }

            return (sr, edukia);
        }

        private Button OinBotoia(RectTransform gurasoa, string izena, string testua, Vector2 lekua, float zabalera, Action ekintza)
        {
            RectTransform rt = Irudia(izena, gurasoa, new Color(0.05f, 0.09f, 0.11f, 1f));
            Kokatu(rt, new Vector2(0f, 0f), lekua, new Vector2(zabalera, 40f), new Vector2(0f, 0f));
            Button b = Botoia(rt, ekintza);
            RectTransform ertza = Irudia("Ertza", rt, new Color(Ziana.r, Ziana.g, Ziana.b, 0.35f));
            ertza.anchorMin = new Vector2(0f, 1f);
            ertza.anchorMax = new Vector2(1f, 1f);
            ertza.pivot = new Vector2(0.5f, 1f);
            ertza.sizeDelta = new Vector2(0f, 2f);
            ertza.anchoredPosition = Vector2.zero;
            ertza.GetComponent<Image>().raycastTarget = false;
            TextMeshProUGUI t = Testua("Testua", rt, _izenburuLetra, 15, Ziana, TextAlignmentOptions.Center);
            t.characterSpacing = 3f;
            t.text = testua;
            Bete(t.rectTransform);
            return b;
        }

        private Button Botoia(RectTransform rt, Action ekintza)
        {
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock c = b.colors;
            c.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            c.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            c.colorMultiplier = 1.4f;
            b.colors = c;
            // Nabigazio automatikorik ez: teklatua eta mandoa NarratibaKudeatzailea-k kudeatzen ditu (bikoiztu gabe).
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => ekintza());
            return b;
        }

        private void Ertzak(RectTransform m)
        {
            Color ertza = new Color(Ziana.r, Ziana.g, Ziana.b, 0.4f);
            foreach ((Vector2 a, Vector2 p, Vector2 t) in new[]
                     {
                         (new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(Zabalera, 2f)), (new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(Zabalera, 2f)),
                         (new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, Altuera)), (new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(2f, Altuera)),
                     })
            {
                RectTransform l = Irudia("Ertza", m, ertza);
                Kokatu(l, a, Vector2.zero, t, p);
            }

            // Izkinetako euskarriak (L): anbar-koloreko torloju-plakak.
            foreach (Vector2 iz in new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) })
            {
                Vector2 kanpora = new Vector2(iz.x < 0.5f ? -6f : 6f, iz.y < 0.5f ? -6f : 6f);
                RectTransform h = Irudia("Izkina_H", m, Anbarra);
                Kokatu(h, iz, kanpora, new Vector2(46f, 5f), new Vector2(iz.x, iz.y));
                RectTransform v = Irudia("Izkina_V", m, Anbarra);
                Kokatu(v, iz, kanpora, new Vector2(5f, 46f), new Vector2(iz.x, iz.y));
                RectTransform torlojua = Irudia("Torlojua", m, new Color(0.55f, 0.6f, 0.62f, 1f));
                Kokatu(torlojua, iz, new Vector2(iz.x < 0.5f ? 10f : -10f, iz.y < 0.5f ? 10f : -10f), new Vector2(6f, 6f), new Vector2(iz.x, iz.y));
            }
        }

        /// <summary>Eskaner-lerro ahulak (CRT itxura) markoaren gainean: testura prozedurala, errepikatuta.</summary>
        private static void Eskanerra(RectTransform m)
        {
            var tx = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "Artxiboa_Lerroak" };
            tx.SetPixels(new[] { new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 1f) });
            tx.Apply();
            var o = new GameObject("Lerroak", typeof(RectTransform));
            o.transform.SetParent(m, false);
            var ri = o.AddComponent<RawImage>();
            ri.texture = tx;
            ri.color = new Color(0.6f, 0.9f, 1f, 0.025f);
            ri.uvRect = new Rect(0f, 0f, 1f, Altuera / 4f);
            ri.raycastTarget = false;
            Bete((RectTransform)o.transform);
        }

        private RectTransform Irudia(string izena, Transform gurasoa, Color kolorea)
        {
            RectTransform rt = Elementua(izena, gurasoa);
            var i = rt.gameObject.AddComponent<Image>();
            i.sprite = _karratua;
            i.color = kolorea;
            return rt;
        }

        private static RectTransform Elementua(string izena, Transform gurasoa)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, false);
            return (RectTransform)o.transform;
        }

        private static TextMeshProUGUI Testua(string izena, Transform gurasoa, TMP_FontAsset letra, float neurria, Color kolorea, TextAlignmentOptions lerrokatzea)
        {
            RectTransform rt = Elementua(izena, gurasoa);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (letra != null)
            {
                t.font = letra;
            }

            t.fontSize = neurria;
            t.color = kolorea;
            t.alignment = lerrokatzea;
            t.richText = true;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static TMP_FontAsset Letra(string izena)
        {
            var f = Resources.Load<TMP_FontAsset>("Letrak/" + izena);
            if (f == null)
            {
                Debug.LogWarning($"ECL_ARTXIBOA_OHARRA ez dago Resources/Letrak/{izena}: TMP-ren lehenetsia");
            }

            return f;
        }

        private static void Bete(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Kokatu(RectTransform rt, Vector2 aingura, Vector2 lekua, Vector2 tamaina, Vector2? pibota = null)
        {
            rt.anchorMin = aingura;
            rt.anchorMax = aingura;
            rt.pivot = pibota ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = lekua;
            rt.sizeDelta = tamaina;
        }

        private static void Goian(RectTransform rt, float y, float altuera)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(0f, altuera);
        }

        private static void Ezkerrean(RectTransform rt, float x, float y, float zabalera, float altuera) =>
            Kokatu(rt, new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(zabalera, altuera), new Vector2(0f, 0.5f));

        private static void Eskuinean(RectTransform rt, float x, float y, float zabalera, float altuera) =>
            Kokatu(rt, new Vector2(1f, 0.5f), new Vector2(-x, y), new Vector2(zabalera, altuera), new Vector2(1f, 0.5f));
    }
}
