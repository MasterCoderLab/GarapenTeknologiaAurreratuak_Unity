using UnityEngine;
using UnityEngine.UI;

namespace Eclipse.Borroka
{
    /// <summary>
    /// Borrokaren HUD taktikoa (A7): erretikula mehea eta jotze-markatzailea; EMP-a (zenbakiak, kargadore-pipak, erreserba anbarra, birkarga);
    /// bizitza (zenbaki handia, barra segmentatua, kalte-arrastoa, egoera kritikoa taupadaz); mezu laburrak eta heriotza-pantaila. Belo arinak,
    /// laukizuzen beltz opakurik gabe.
    /// Bere oihal propioa du; misioetan HudKudeatzailea-rekin batera bizi daiteke. Testuak euskaraz.
    /// </summary>
    public sealed class BorrokaHud : MonoBehaviour
    {
        private static readonly Color Ziana = new Color(0.55f, 0.95f, 1f, 0.95f);
        private static readonly Color ZianIluna = new Color(0.45f, 0.8f, 0.9f, 0.9f);
        private static readonly Color Anbarra = new Color(1f, 0.72f, 0.25f, 0.95f);
        private static readonly Color Gorria = new Color(1f, 0.28f, 0.2f, 1f);
        private static readonly Color Iluna = new Color(0f, 0f, 0f, 0.65f);
        private static readonly Color Belo = new Color(0.01f, 0.03f, 0.05f, 0.32f);
        private const int Segmentuak = 10;

        private Canvas _oihala;
        private RectTransform _erretikula;
        private RectTransform _markatzailea;
        private Image[] _markatzaileZatiak;
        private Text _munizioa;
        private Image _kargadoreBarra;
        private Image _erreserbaBarra;
        private Image[] _pipak = new Image[0];
        private Text _birkarga;
        private Text _bizitzaTestua;
        private Text _bizitzaZenbakia;
        private Text _kritikoa;
        private Image _bizitzaBarra;
        private Image _bizitzaArrastoa;
        private Image _distira;
        private Image _paradaDistira;
        private float _paradaAlfa;
        private Text _mezua;
        private Text _heriotza;
        private Text _puntuak;
        private Text _puntuGehiketa;
        private Text _armaEtiketa;
        private Text _armaZerrenda;
        private ArmaMota _erakutsitakoArma = (ArmaMota)(-1);
        private bool _erakutsitakoFusila;
        private int _erakutsitakoPuntuak = -1;
        private float _gehiketaAlfa;
        private float _mezuAlfa;
        private float _heriotzaAlfa;
        private float _distiraAlfa;
        private float _markaAlfa;
        private float _arrastoa = 1f;
        private float _arrastoItxaron;
        private float _azkenBizitza = 1f;
        private bool _kritikoaDa;
        private Color _markaKolorea = Color.white;
        private float _zabalera = 10f;
        private static BorrokaHud _azkena;

        /// <summary>A12.9: azken HUD-a (nagusiaren barrarako).</summary>
        public static BorrokaHud Azkena => _azkena;

        public Canvas Oihala => _oihala;

        public string MunizioTestua => _munizioa != null ? _munizioa.text : string.Empty;

        public string BizitzaTestua => _bizitzaTestua != null ? $"{_bizitzaTestua.text}  {_bizitzaZenbakia.text}" : string.Empty;

        public float BizitzaBetetzea => _bizitzaBarra != null ? _bizitzaBarra.fillAmount : 0f;

        public float DistiraAlfa => _distiraAlfa;

        public float MarkaAlfa => _markaAlfa;

        public string AzkenMezua { get; private set; } = string.Empty;

        /// <summary>A8: HUD-eko puntuazio-testua (probetarako).</summary>
        public string PuntuTestua => _puntuak != null ? _puntuak.text : string.Empty;

        /// <summary>A9: esku artean dagoen armaren etiketa (probetarako).</summary>
        public string ArmaTestua => _armaEtiketa != null ? _armaEtiketa.text : string.Empty;

        /// <summary>A9: armen zerrenda (bi arma daudenean bakarrik ikusgai).</summary>
        public string ArmaZerrendaTestua => _armaZerrenda != null && _armaZerrenda.gameObject.activeSelf ? _armaZerrenda.text : string.Empty;

        /// <summary>Erretikularen tamaina pantailan (px, 1080p erreferentzia): probetarako.</summary>
        public float ErretikulaTamaina => _erretikula != null ? _erretikula.sizeDelta.x : 0f;

        public static BorrokaHud Sortu()
        {
            var objektua = new GameObject("BorrokaHud");
            var hud = objektua.AddComponent<BorrokaHud>();
            hud.Eraiki();
            _azkena = hud;
            return hud;
        }

        /// <summary>Mezu laburra (goian erdian, desagertuz): munizioa jasota, partida gordeta, misio berria…</summary>
        public static void MezuaErakutsi(string testua, Color? kolorea = null)
        {
            if (_azkena == null)
            {
                return;
            }

            _azkena.AzkenMezua = testua;
            _azkena._mezua.text = testua;
            _azkena._mezua.color = kolorea ?? Ziana;
            _azkena._mezuAlfa = 3f;
        }

        /// <summary>Heriotza: "HIL ZARA" erdian, berpiztu arte.</summary>
        public void HeriotzaErakutsi(bool erakutsi)
        {
            _heriotzaAlfa = erakutsi ? 1f : 0f;
            if (!erakutsi)
            {
                // A12: berpiztean mezua berehala kendu (desagertze motelak bizirik zegoela "HIL ZARA" erakusten zuen).
                if (_heriotza != null)
                {
                    Color h0 = _heriotza.color;
                    h0.a = 0f;
                    _heriotza.color = h0;
                }

                // Berpiztean ez da kalte-geruzarik geratzen.
                _distiraAlfa = 0f;
                _kritikoaDa = false;
            }
        }

        /// <summary>Bineta-testura: erdigunea garden eta ertzak opako (kalte-distirarako).</summary>
        private static Sprite BinetaSprite()
        {
            const int n = 128;
            var testura = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ECL_Bineta" };
            var pixelak = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.25f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, d));
                    pixelak[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            testura.SetPixels32(pixelak);
            testura.Apply(false, true);
            return Sprite.Create(testura, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        private void Eraiki()
        {
            _oihala = gameObject.AddComponent<Canvas>();
            _oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            _oihala.sortingOrder = 50;
            var eskalatzailea = gameObject.AddComponent<CanvasScaler>();
            eskalatzailea.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            eskalatzailea.referenceResolution = new Vector2(1920f, 1080f);
            eskalatzailea.matchWidthOrHeight = 0.5f;
            Font letra = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // A8: kalte-distira ertzetan bakarrik (bineta): erdigunea garden, etsaiak eta erretikula beti ikusgai.
            _distira = Irudia("Distira", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.75f, 0.02f, 0.02f, 0f));
            // A12.1: parada zehatzaren distira (ziana, oso laburra), kalte-distiraren bineta beraz.
            _paradaDistira = Irudia("ParadaDistira", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.55f, 0.95f, 1f, 0f));
            _paradaDistira.sprite = _distira.sprite;
            _paradaDistira.raycastTarget = false;
            _distira.sprite = BinetaSprite();

            // Erretikula: marra meheak eta puntua, ertz ilunarekin (hondo argian eta ilunean ikusten da).
            _erretikula = Erdian("Erretikula", 64f);
            Gurutzea(_erretikula, Ziana, 2f, 10f, 6f, true, true);
            _markatzailea = Erdian("JotzeMarkatzailea", 64f);
            _markatzailea.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _markatzaileZatiak = Gurutzea(_markatzailea, Color.white, 2.5f, 9f, 9f, false, false);

            // ---------- EMP: behean eskuinean (belo arina, goiko marra ziana, zenbaki handiak, kargadore-pipak, erreserba anbarra) ----------
            var b = new Vector2(1f, 0f);
            Irudia("EMP_Beloa", transform, b, b, new Vector2(-404f, 30f), new Vector2(374f, 118f), Belo, Vector2.zero);
            Irudia("EMP_Marra", transform, b, b, new Vector2(-404f, 146f), new Vector2(374f, 2f), ZianIluna, Vector2.zero);
            Text emp = Testua("EMP_Etiketa", letra, 18, TextAnchor.MiddleLeft, b, new Vector2(-390f, 128f), new Vector2(330f, 22f));
            emp.text = "1   ·   E M P   P I S T O L A";
            emp.color = ZianIluna;
            emp.rectTransform.pivot = new Vector2(0f, 0.5f);
            _armaEtiketa = emp;
            // A9: bi arma daudenean, zerrenda txikia panelaren gainean (aktiboa argi, bestea grisa).
            _armaZerrenda = Testua("Arma_Zerrenda", letra, 16, TextAnchor.MiddleRight, b, new Vector2(-30f, 166f), new Vector2(374f, 22f));
            _armaZerrenda.rectTransform.pivot = new Vector2(1f, 0.5f);
            _armaZerrenda.supportRichText = true;
            Itzala(_armaZerrenda);
            _armaZerrenda.gameObject.SetActive(false);
            _munizioa = Testua("Munizioa", letra, 48, TextAnchor.MiddleRight, b, new Vector2(-48f, 96f), new Vector2(300f, 56f));
            _munizioa.color = Ziana;
            _munizioa.fontStyle = FontStyle.Bold;
            Itzala(_munizioa);
            _pipak = new Image[ArmaLogika.KargadoreLehenetsia];
            for (int i = 0; i < _pipak.Length; i++)
            {
                _pipak[i] = Irudia($"Pipa_{i}", transform, b, b, new Vector2(-390f + i * 22f, 70f), new Vector2(16f, 10f), Ziana, Vector2.zero);
            }

            Irudia("Erreserba_Atzea", transform, b, b, new Vector2(-390f, 48f), new Vector2(346f, 4f), new Color(0.3f, 0.2f, 0.05f, 0.5f), Vector2.zero);
            _erreserbaBarra = Irudia("Erreserba", transform, b, b, new Vector2(-390f, 48f), new Vector2(346f, 4f), Anbarra, Vector2.zero);
            Betegarria(_erreserbaBarra);
            _kargadoreBarra = Irudia("Kargadorea", transform, b, b, new Vector2(-390f, 40f), new Vector2(346f, 2f), Ziana, Vector2.zero);
            Betegarria(_kargadoreBarra);
            // A9: egoera-testua (birkarga, energiarik ez, larrialdiko karga) zenbakiaren ezkerrean eta pipen gainean: ez da zenbakiarekin gainjartzen.
            _birkarga = Testua("Birkarga", letra, 16, TextAnchor.MiddleLeft, b, new Vector2(-390f, 98f), new Vector2(200f, 22f));
            _birkarga.rectTransform.pivot = new Vector2(0f, 0.5f);
            _birkarga.color = Anbarra;
            _birkarga.fontStyle = FontStyle.Bold;

            // ---------- Bizitza: behean ezkerrean (zenbaki handia, barra segmentatua, kalte-arrastoa) ----------
            Irudia("Bizitza_Beloa", transform, Vector2.zero, Vector2.zero, new Vector2(30f, 30f), new Vector2(400f, 118f), Belo, Vector2.zero);
            Irudia("Bizitza_Marra", transform, Vector2.zero, Vector2.zero, new Vector2(30f, 146f), new Vector2(400f, 2f), ZianIluna, Vector2.zero);
            _bizitzaTestua = Testua("BizitzaTestua", letra, 18, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(44f, 128f), new Vector2(200f, 22f));
            _bizitzaTestua.rectTransform.pivot = new Vector2(0f, 0.5f);
            _bizitzaTestua.text = "BIZITZA";
            _bizitzaTestua.color = ZianIluna;
            _bizitzaZenbakia = Testua("BizitzaZenbakia", letra, 48, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(44f, 92f), new Vector2(160f, 56f));
            _bizitzaZenbakia.rectTransform.pivot = new Vector2(0f, 0.5f);
            _bizitzaZenbakia.fontStyle = FontStyle.Bold;
            _bizitzaZenbakia.color = Ziana;
            Itzala(_bizitzaZenbakia);
            _kritikoa = Testua("Kritikoa", letra, 18, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(170f, 96f), new Vector2(220f, 24f));
            _kritikoa.rectTransform.pivot = new Vector2(0f, 0.5f);
            _kritikoa.fontStyle = FontStyle.Bold;
            _kritikoa.color = Gorria;
            Irudia("Bizitza_Barra_Atzea", transform, Vector2.zero, Vector2.zero, new Vector2(44f, 50f), new Vector2(372f, 12f), new Color(0.05f, 0.12f, 0.15f, 0.6f), Vector2.zero);
            _bizitzaArrastoa = Irudia("Bizitza_Arrastoa", transform, Vector2.zero, Vector2.zero, new Vector2(44f, 50f), new Vector2(372f, 12f), new Color(1f, 0.9f, 0.85f, 0.75f), Vector2.zero);
            Betegarria(_bizitzaArrastoa);
            _bizitzaBarra = Irudia("Bizitza", transform, Vector2.zero, Vector2.zero, new Vector2(44f, 50f), new Vector2(372f, 12f), new Color(0.2f, 0.85f, 0.95f), Vector2.zero);
            Betegarria(_bizitzaBarra);
            for (int i = 1; i < Segmentuak; i++)
            {
                Irudia($"Bizitza_Zatia_{i}", transform, Vector2.zero, Vector2.zero, new Vector2(44f + i * 372f / Segmentuak - 1f, 50f), new Vector2(2f, 12f), new Color(0.01f, 0.03f, 0.05f, 0.9f), Vector2.zero);
            }

            // ---------- Puntuazioa (A8): goian eskuinean, trinkoa; gehiketa eta konboa azpian, desagertuz ----------
            var g = new Vector2(1f, 1f);
            Irudia("Puntuak_Beloa", transform, g, g, new Vector2(-28f, -28f), new Vector2(300f, 92f), Belo, new Vector2(1f, 1f));
            Irudia("Puntuak_Marra", transform, g, g, new Vector2(-28f, -28f), new Vector2(300f, 2f), ZianIluna, new Vector2(1f, 1f));
            Text etiketa = Testua("Puntuak_Etiketa", letra, 15, TextAnchor.MiddleRight, g, new Vector2(-44f, -46f), new Vector2(260f, 20f));
            etiketa.text = "P U N T U A K";
            etiketa.color = ZianIluna;
            _puntuak = Testua("Puntuak", letra, 40, TextAnchor.MiddleRight, g, new Vector2(-44f, -80f), new Vector2(260f, 46f));
            _puntuak.fontStyle = FontStyle.Bold;
            _puntuak.color = Color.white;
            _puntuak.text = "0";
            Itzala(_puntuak);
            _puntuGehiketa = Testua("Puntuak_Gehiketa", letra, 20, TextAnchor.MiddleRight, g, new Vector2(-44f, -136f), new Vector2(360f, 26f));
            _puntuGehiketa.fontStyle = FontStyle.Bold;
            _puntuGehiketa.color = new Color(Anbarra.r, Anbarra.g, Anbarra.b, 0f);
            Itzala(_puntuGehiketa);

            // ---------- Mezuak (A8: behean eskuinean, EMP-aren gainean; misio-sarrerarekin eta helburuarekin ez dira gainjartzen) eta heriotza ----------
            // A9: armen zerrendaren (y 166) gainetik, tarte garbiarekin.
            _mezua = Testua("Mezua", letra, 24, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-48f, 214f), new Vector2(900f, 36f));
            _mezua.fontStyle = FontStyle.Bold;
            Itzala(_mezua);
            _heriotza = Testua("Heriotza", letra, 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 120f));
            _heriotza.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _heriotza.fontStyle = FontStyle.Bold;
            _heriotza.text = "HIL ZARA\n<size=26>Azken puntutik berrabiarazten…</size>";
            _heriotza.color = new Color(1f, 0.25f, 0.2f, 0f);
            Itzala(_heriotza);
        }

        private static void Itzala(Text t)
        {
            var e = t.gameObject.AddComponent<Shadow>();
            e.effectColor = new Color(0f, 0f, 0f, 0.85f);
            e.effectDistance = new Vector2(2f, -2f);
        }

        private RectTransform Erdian(string izena, float tamaina)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(transform, false);
            var r = (RectTransform)o.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(tamaina, tamaina);
            return r;
        }

        /// <summary>Gurutzea: lau marra erdigunetik "tartea"-ra, "luzera" luze; ertz ilun bat azpian.</summary>
        private Image[] Gurutzea(RectTransform gurasoa, Color kolorea, float lodiera, float luzera, float tartea, bool puntua, bool ertza)
        {
            var zatiak = new System.Collections.Generic.List<Image>();
            foreach (Vector2 n in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                Vector2 erdia = n * (tartea + luzera * 0.5f);
                Vector2 tamaina = n.x != 0f ? new Vector2(luzera, lodiera) : new Vector2(lodiera, luzera);
                if (ertza)
                {
                    Irudia("Ertza", gurasoa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), erdia, tamaina + new Vector2(2f, 2f), Iluna, new Vector2(0.5f, 0.5f));
                }

                zatiak.Add(Irudia("Marra", gurasoa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), erdia, tamaina, kolorea, new Vector2(0.5f, 0.5f)));
            }

            if (puntua)
            {
                Irudia("Puntua_Ertza", gurasoa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f), Iluna, new Vector2(0.5f, 0.5f));
                zatiak.Add(Irudia("Puntua", gurasoa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 3f), kolorea, new Vector2(0.5f, 0.5f)));
            }

            return zatiak.ToArray();
        }

        private static void Betegarria(Image irudia)
        {
            irudia.type = Image.Type.Filled;
            irudia.fillMethod = Image.FillMethod.Horizontal;
            irudia.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
        }

        private Text Testua(string izena, Font letra, int tamaina, TextAnchor lerrokatzea, Vector2 aingura, Vector2 kokapena, Vector2 tamainaRect)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(transform, false);
            var r = (RectTransform)o.transform;
            r.anchorMin = r.anchorMax = aingura;
            r.pivot = new Vector2(aingura.x, 0.5f);
            r.anchoredPosition = kokapena;
            r.sizeDelta = tamainaRect;
            var t = o.AddComponent<Text>();
            t.font = letra;
            t.fontSize = tamaina;
            t.alignment = lerrokatzea;
            t.raycastTarget = false;
            return t;
        }

        private Image Irudia(string izena, Transform gurasoa, Vector2 min, Vector2 max, Vector2 kokapena, Vector2 tamaina, Color kolorea, Vector2? pibota = null)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, false);
            var r = (RectTransform)o.transform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.pivot = pibota ?? Vector2.zero;
            r.anchoredPosition = kokapena;
            r.sizeDelta = tamaina;
            var i = o.AddComponent<Image>();
            i.color = kolorea;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>A9: erretikula ezkutatu interfaze bat irekita dagoenean (inbentarioa, mapa, pausa): ez da panelen gainean marrazten.</summary>
        public void ErretikulaIkusgai(bool ikusgai)
        {
            if (_erretikula != null && _erretikula.gameObject.activeSelf != ikusgai)
            {
                _erretikula.gameObject.SetActive(ikusgai);
            }
        }

        /// <summary>A9: erretikula ikusgai dagoen (probetarako).</summary>
        public bool ErretikulaAktibo => _erretikula != null && _erretikula.gameObject.activeSelf;

        private Sarrera.KontrolLaguntza _armaIkonoak;
        private Sarrera.KontrolLaguntza _birkargaIkonoak;
        private Sarrera.GailuMota _erakutsitakoGailua;

        /// <summary>A13.1: "[R] BIRKARGATU" ikonoarekin (testua ezkutuan, BirkargaTestua probetarako berdin geratzen da).</summary>
        private void BirkargaAbisua(bool ikusgai)
        {
            if (_birkarga == null)
            {
                return;
            }

            if (_birkargaIkonoak == null && ikusgai)
            {
                _birkargaIkonoak = Sarrera.KontrolLaguntza.Sortu(_birkarga.transform.parent, "Birkarga_Ikonoak", 16, Anbarra, TextAnchor.MiddleLeft, FontStyle.Bold);
                var brt = (RectTransform)_birkargaIkonoak.transform;
                brt.anchorMin = brt.anchorMax = _birkarga.rectTransform.anchorMin;
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = _birkarga.rectTransform.anchoredPosition;
                _birkargaIkonoak.Ezarri("@Birkargatu", "BIRKARGATU");
            }

            _birkarga.enabled = !ikusgai;
            if (_birkargaIkonoak != null)
            {
                _birkargaIkonoak.gameObject.SetActive(ikusgai);
            }
        }

        /// <summary>A9: esku artean dagoen arma (etiketa) eta, fusila badu, armen zerrenda. Aldaketa dagoenean bakarrik idazten da.</summary>
        public void ArmaEzarri(ArmaMota aktiboa, bool fusilaDu)
        {
            if (_armaEtiketa == null || (aktiboa == _erakutsitakoArma && fusilaDu == _erakutsitakoFusila && _erakutsitakoGailua == Sarrera.Kontrolak.AzkenGailua))
            {
                return;
            }

            _erakutsitakoArma = aktiboa;
            _erakutsitakoFusila = fusilaDu;
            _erakutsitakoGailua = Sarrera.Kontrolak.AzkenGailua;
            bool fusila = aktiboa == ArmaMota.Fusila;
            bool katana = aktiboa == ArmaMota.Katana;
            _armaEtiketa.text = katana ? "3   ·   K A T A N A" : fusila ? "2   ·   F U S I L A   ( S C I - F I   A K )" : "1   ·   E M P   P I S T O L A";
            _armaEtiketa.color = katana ? new Color(0.75f, 0.95f, 1f, 0.95f) : fusila ? new Color(1f, 0.78f, 0.45f, 0.95f) : ZianIluna;
            _armaZerrenda.gameObject.SetActive(true);
            const string Aktiboa = "#8CF2FF";
            const string Bestea = "#7F909A";
            bool emp = !fusila && !katana;
            _armaZerrenda.text = $"<color={(emp ? Aktiboa : Bestea)}>[1] EMP</color>     "
                                 + (fusilaDu ? $"<color={(fusila ? Aktiboa : Bestea)}>[2] FUSILA</color>     " : string.Empty)
                                 + $"<color={(katana ? Aktiboa : Bestea)}>[3] KATANA</color>     <color={Bestea}>Q</color>";
            // A13.1: mandoan, zerrenda bera glifoekin (gurutzea ← ↑ → eta R1); teklatuan, lehengo testua.
            bool mandoa = Sarrera.Kontrolak.MandoModuan;
            if (_armaIkonoak == null)
            {
                _armaIkonoak = Sarrera.KontrolLaguntza.Sortu(_armaZerrenda.transform.parent, "Arma_Zerrenda_Ikonoak", 16, new Color(0.5f, 0.56f, 0.6f), TextAnchor.MiddleRight);
                var irt = (RectTransform)_armaIkonoak.transform;
                irt.anchorMin = irt.anchorMax = _armaZerrenda.rectTransform.anchorMin;
                irt.pivot = new Vector2(1f, 0.5f);
                irt.anchoredPosition = _armaZerrenda.rectTransform.anchoredPosition;
            }

            _armaZerrenda.enabled = !mandoa;
            _armaIkonoak.gameObject.SetActive(mandoa);
            if (mandoa)
            {
                var zatiak = new System.Collections.Generic.List<string> { "@ArmaEmp", $"<color={(emp ? Aktiboa : Bestea)}>EMP</color>" };
                if (fusilaDu)
                {
                    zatiak.Add("@ArmaFusila");
                    zatiak.Add($"<color={(fusila ? Aktiboa : Bestea)}>FUSILA</color>");
                }

                zatiak.Add("@ArmaKatana");
                zatiak.Add($"<color={(katana ? Aktiboa : Bestea)}>KATANA</color>");
                zatiak.Add("@ArmaHurrengoa");
                _armaIkonoak.Ezarri(zatiak.ToArray());
            }
        }

        public void Eguneratu(ArmaLogika arma, BizitzaLogika bizitza, bool apuntatzen)
        {
            // A11: katana: munizio gabe (ukitu = konboa, eutsi = karga).
            if (arma == null && _munizioa != null)
            {
                _munizioa.text = "∞";
                _munizioa.color = Ziana;
                _birkarga.text = "UKITU: KONBOA · EUTSI: KARGA";
                _kargadoreBarra.fillAmount = 1f;
                _kargadoreBarra.color = Ziana;
                _erreserbaBarra.fillAmount = 1f;
            }

            if (arma != null)
            {
                // A9: kargadore handietan (fusila, 30) pipak proportzionalak; "gutxi" kargadorearen laurdenetik behera.
                bool gutxi = arma.Kargadorean <= Mathf.Max(2, arma.KargadoreTamaina / 4);
                _munizioa.text = $"{arma.Kargadorean} / {arma.Erreserba}";
                _munizioa.color = gutxi ? Anbarra : Ziana;
                float betea = (float)arma.Kargadorean / arma.KargadoreTamaina;
                if (arma.Birkargatzen)
                {
                    // Birkarga: pipak txandaka betetzen dira (aurrerapen bisuala).
                    float f = Mathf.Repeat(Time.time * 1.4f, 1f);
                    betea = f;
                    _birkarga.text = "BIRKARGATZEN";
                }
                else
                {
                    // A9: energiarik gabe, larrialdiko karga motela (jokalaria ez da inoiz guztiz blokeatuta geratzen).
                    _birkarga.text = arma.LarrialdiKarga ? "LARRIALDIKO KARGA..." : arma.Kargadorean == 0 ? (arma.Erreserba > 0 ? "[R] BIRKARGATU" : "ENERGIARIK EZ") : string.Empty;
                }

                _kargadoreBarra.fillAmount = betea;
                _kargadoreBarra.color = gutxi ? Anbarra : Ziana;
                _erreserbaBarra.fillAmount = arma.ErreserbaGehienez > 0 ? (float)arma.Erreserba / arma.ErreserbaGehienez : 0f;
                int beteak = arma.Birkargatzen ? Mathf.RoundToInt(betea * _pipak.Length)
                    : arma.KargadoreTamaina == _pipak.Length ? arma.Kargadorean : Mathf.CeilToInt((float)arma.Kargadorean / arma.KargadoreTamaina * _pipak.Length);
                for (int i = 0; i < _pipak.Length; i++)
                {
                    bool bai = i < beteak;
                    _pipak[i].color = bai ? (!gutxi || arma.Birkargatzen ? Ziana : Anbarra) : new Color(0.1f, 0.2f, 0.25f, 0.55f);
                }
            }

            // A13.1: birkargatzeko abisua ikonoarekin (R edo □), azken gailuaren arabera; beste egoeretan testua.
            BirkargaAbisua(_birkarga != null && _birkarga.text == "[R] BIRKARGATU");

            if (bizitza != null)
            {
                float e = bizitza.Ehunekoa;
                if (e < _azkenBizitza - 0.0001f)
                {
                    _arrastoItxaron = 0.45f;
                }

                _azkenBizitza = e;
                _bizitzaBarra.fillAmount = e;
                _kritikoaDa = e <= 0.35f && bizitza.Bizirik;
                float pultsua = _kritikoaDa ? 0.65f + 0.35f * Mathf.Sin(Time.time * 7f) : 1f;
                _bizitzaBarra.color = _kritikoaDa ? new Color(0.95f, 0.25f, 0.15f, pultsua) : new Color(0.2f, 0.85f, 0.95f);
                _bizitzaZenbakia.text = $"{Mathf.CeilToInt(bizitza.Unekoa)}";
                _bizitzaZenbakia.color = _kritikoaDa ? Gorria : Ziana;
                _kritikoa.text = _kritikoaDa ? "! KRITIKOA" : string.Empty;
                _kritikoa.color = new Color(Gorria.r, Gorria.g, Gorria.b, pultsua);
            }

            // Apuntatzean erretikula estuagoa (zehaztasuna adierazteko).
            _zabalera = Mathf.MoveTowards(_zabalera, apuntatzen ? 4f : 10f, Time.deltaTime * 60f);
            float tamaina = 24f + _zabalera * 4f;
            _erretikula.sizeDelta = new Vector2(tamaina, tamaina);
            float eskala = tamaina / 64f;
            _erretikula.localScale = new Vector3(eskala, eskala, 1f);
        }

        /// <summary>A8: puntuazioa (JokoEstatistikak-etik irakurria): aldatzean "+N" eta konboa erakusten dira une batez.</summary>
        private void PuntuakEguneratu()
        {
            Misioak.JokoEstatistikak e = Misioak.JokoEstatistikak.Unekoa;
            if (_puntuak == null || e == null)
            {
                return;
            }

            int p = e.Logika.Puntuak;
            if (p != _erakutsitakoPuntuak)
            {
                if (_erakutsitakoPuntuak >= 0 && p > _erakutsitakoPuntuak)
                {
                    bool konboa = e.Logika.KonboaAktibo(Time.time);
                    _puntuGehiketa.text = konboa ? $"+{p - _erakutsitakoPuntuak}   KONBOA x{e.Logika.Konboa}" : $"+{p - _erakutsitakoPuntuak}";
                    _gehiketaAlfa = 2.2f;
                }

                _erakutsitakoPuntuak = p;
                _puntuak.text = p.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
            }

            _gehiketaAlfa = Mathf.MoveTowards(_gehiketaAlfa, 0f, Time.deltaTime);
            Color k = _puntuGehiketa.color;
            k.a = Mathf.Clamp01(_gehiketaAlfa);
            _puntuGehiketa.color = k;
        }

        /// <summary>Jotze-markatzailea: zuria jotzean, gorria hiltzean.</summary>
        public void Jo(bool hilda)
        {
            _markaAlfa = 1f;
            _markaKolorea = hilda ? new Color(1f, 0.25f, 0.2f) : Color.white;
        }

        // ---------- A12.9: nagusiaren barra (goian erdian, nagusia borrokan dagoenean bakarrik) ----------
        private GameObject _nagusia;
        private Image _nagusiBetea;
        private Image _nagusiArrastoa;
        private Text _nagusiIzena;
        private float _nagusiArrastoBalioa = 1f;

        /// <summary>A12.9: nagusiaren barra (izena, bizitza 0..1, fasea 1..3). Lehen deian eraikitzen da.</summary>
        public void NagusiBarra(string izena, float ehunekoa, int fasea, bool ikusgai)
        {
            if (_nagusia == null)
            {
                if (!ikusgai)
                {
                    return;
                }

                _nagusia = new GameObject("NagusiBarra", typeof(RectTransform));
                _nagusia.transform.SetParent(transform, false);
                var r = (RectTransform)_nagusia.transform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -54f);
                r.sizeDelta = new Vector2(760f, 64f);
                Vector2 e = new Vector2(0.5f, 0.5f);
                Irudia("Beloa", _nagusia.transform, e, e, new Vector2(0f, -6f), new Vector2(760f, 58f), Belo, e);
                Irudia("Atzea", _nagusia.transform, e, e, new Vector2(0f, -16f), new Vector2(700f, 12f), new Color(0.08f, 0.02f, 0.03f, 0.85f), e);
                _nagusiArrastoa = Irudia("Arrastoa", _nagusia.transform, e, e, new Vector2(0f, -16f), new Vector2(700f, 12f), new Color(1f, 0.85f, 0.8f, 0.7f), e);
                Betegarria(_nagusiArrastoa);
                _nagusiBetea = Irudia("Betea", _nagusia.transform, e, e, new Vector2(0f, -16f), new Vector2(700f, 12f), new Color(0.82f, 0.12f, 0.16f, 1f), e);
                Betegarria(_nagusiBetea);
                foreach (float f in new[] { 1f / 3f, 2f / 3f })
                {
                    Irudia("Fasea", _nagusia.transform, e, e, new Vector2(-350f + 700f * f, -16f), new Vector2(2f, 16f), new Color(0.02f, 0.02f, 0.03f, 0.95f), e);
                }

                var t = new GameObject("Izena", typeof(RectTransform));
                t.transform.SetParent(_nagusia.transform, false);
                var tr = (RectTransform)t.transform;
                tr.anchorMin = tr.anchorMax = e;
                tr.pivot = e;
                tr.anchoredPosition = new Vector2(0f, 8f);
                tr.sizeDelta = new Vector2(700f, 26f);
                _nagusiIzena = t.AddComponent<Text>();
                _nagusiIzena.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _nagusiIzena.fontSize = 20;
                _nagusiIzena.fontStyle = FontStyle.Bold;
                _nagusiIzena.alignment = TextAnchor.MiddleCenter;
                _nagusiIzena.color = new Color(1f, 0.55f, 0.5f, 0.95f);
                _nagusiIzena.raycastTarget = false;
                Itzala(_nagusiIzena);
            }

            _nagusia.SetActive(ikusgai);
            if (!ikusgai)
            {
                return;
            }

            _nagusiBetea.fillAmount = Mathf.Clamp01(ehunekoa);
            _nagusiArrastoBalioa = Mathf.Max(Mathf.Clamp01(ehunekoa), Mathf.MoveTowards(_nagusiArrastoBalioa, ehunekoa, Time.deltaTime * 0.25f));
            _nagusiArrastoa.fillAmount = _nagusiArrastoBalioa;
            _nagusiIzena.text = $"{izena}  ·  {new string('I', Mathf.Clamp(fasea, 1, 3))}";
        }

        /// <summary>Nagusiaren barra ikusgai dagoen (probetarako).</summary>
        public bool NagusiBarraIkusgai => _nagusia != null && _nagusia.activeSelf;

        public float NagusiBetetzea => _nagusiBetea != null ? _nagusiBetea.fillAmount : 0f;

        /// <summary>A12.1: parada zehatza: distira zian laburra (kalte-distiratik bereizia).</summary>
        public void ParadaDistira() => _paradaAlfa = 1f;

        /// <summary>A12.1: katanaren goarda (eraso-panelean): egonkortasun-barra eta egoeraren testua.</summary>
        public void KatanaDefentsa(KatanaDefentsaLogika d, bool kontra)
        {
            if (d == null || _erreserbaBarra == null)
            {
                return;
            }

            bool apurtuta = d.Egoera == DefentsaEgoera.Apurtuta;
            _erreserbaBarra.fillAmount = d.EgonkortasunEhunekoa;
            _erreserbaBarra.color = apurtuta ? Gorria : d.EgonkortasunEhunekoa < 0.35f ? Anbarra : Ziana;
            _birkarga.text = kontra ? "KONTRAERASOA!" : apurtuta ? "GOARDA HAUTSITA" : d.Blokeatzen ? "BLOKEATZEN"
                : Sarrera.Kontrolak.MandoModuan ? "R2: ERASO · L2: BLOKEATU" : "EZK: ERASO · ESK: BLOKEATU";
            _birkarga.color = kontra ? Color.white : apurtuta ? Gorria : Anbarra;
        }

        /// <summary>Kaltea jasotzean: pantaila gorri distira laburra.</summary>
        public void Distira(float indarra)
        {
            _distiraAlfa = Mathf.Clamp01(Mathf.Max(_distiraAlfa, indarra));
        }

        private void Update()
        {
            _distiraAlfa = Mathf.MoveTowards(_distiraAlfa, 0f, Time.deltaTime * 2.4f);
            Color k = _distira.color;
            // Bizitza kritikoan: ertz gorriaren taupada arina (bineta: erdigunea beti garbi).
            float taupada = _kritikoaDa ? 0.22f + 0.12f * Mathf.Sin(Time.time * 5f) : 0f;
            k.a = Mathf.Max(_distiraAlfa * 0.6f, taupada);
            _distira.color = k;
            if (_paradaDistira != null)
            {
                _paradaAlfa = Mathf.MoveTowards(_paradaAlfa, 0f, Time.unscaledDeltaTime * 4f);
                Color p0 = _paradaDistira.color;
                p0.a = _paradaAlfa * 0.55f;
                _paradaDistira.color = p0;
            }
            _arrastoItxaron -= Time.deltaTime;
            _arrastoa = _arrastoItxaron > 0f ? Mathf.Max(_arrastoa, _azkenBizitza) : Mathf.MoveTowards(_arrastoa, _azkenBizitza, Time.deltaTime * 0.6f);
            if (_bizitzaArrastoa != null)
            {
                _bizitzaArrastoa.fillAmount = _arrastoa;
            }

            _mezuAlfa = Mathf.MoveTowards(_mezuAlfa, 0f, Time.deltaTime);
            if (_mezua != null)
            {
                Color m0 = _mezua.color;
                m0.a = Mathf.Clamp01(_mezuAlfa);
                _mezua.color = m0;
            }

            if (_heriotza != null)
            {
                Color h0 = _heriotza.color;
                h0.a = Mathf.MoveTowards(h0.a, _heriotzaAlfa, Time.deltaTime * 2f);
                _heriotza.color = h0;
            }
            PuntuakEguneratu();
            _markaAlfa = Mathf.MoveTowards(_markaAlfa, 0f, Time.deltaTime * 3f);
            foreach (Image zatia in _markatzaileZatiak)
            {
                Color m = _markaKolorea;
                m.a = _markaAlfa;
                zatia.color = m;
            }
        }
    }
}
