using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Eclipse.Sarrera
{
    /// <summary>
    /// A13.1: kontrol-ikonoak (Resources/Kontrolak/): PlayStation-en glifoak (✕ ○ □ △, L1/R1/L2/R2, L3/R3, makilak, gurutzea, Options,
    /// Create, panel taktila), saguarena eta tekla baten azala (9 zatitan). Irudi propioak (Python-ez sortuak, ECLIPSE-ren estiloan).
    /// </summary>
    public static class KontrolIkonoak
    {
        public const string Karpeta = "Kontrolak/";
        public const string Tekla = "tekla";

        private static readonly Dictionary<string, Sprite> Cachea = new Dictionary<string, Sprite>();

        /// <summary>Glifoaren sprite-a (null: ez dago). Inportazioa Sprite gisa konfiguratuta ez badago, testuratik sortzen da.</summary>
        public static Sprite Lortu(string izena)
        {
            if (string.IsNullOrEmpty(izena))
            {
                return null;
            }

            if (Cachea.TryGetValue(izena, out Sprite s) && s != null)
            {
                return s;
            }

            s = Resources.Load<Sprite>(Karpeta + izena);
            if (s == null)
            {
                Texture2D t = Resources.Load<Texture2D>(Karpeta + izena);
                if (t != null)
                {
                    float ertza = izena == Tekla ? t.width * 0.3f : 0f;
                    s = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                        new Vector4(ertza, ertza, ertza, ertza));
                    s.name = izena;
                }
            }

            Cachea[izena] = s;
            return s;
        }
    }

    /// <summary>
    /// A13.1: laguntza-lerro bat HUD-ean eta menuetan: ikonoak eta testua errenkadan. Zatiak:
    /// "@Ekintza" (ekintzaren benetako loturak, azken gailuaren arabera), Input System-eko bide bat (gailu horretakoa bada bakarrik),
    /// "pc:testua" / "ps:testua" (gailu-mota horretan bakarrik) edo testu hutsa. Gailua aldatzean berez marrazten da berriro.
    /// </summary>
    public sealed class KontrolLaguntza : MonoBehaviour
    {
        private static Font _letra;
        private readonly List<GameObject> _umeak = new List<GameObject>();
        private string[] _zatiak = Array.Empty<string>();
        private GailuMota? _behartua;
        private GailuMota _marraztua;
        private bool _marraztuta;
        private int _tamaina = 20;
        private Color _kolorea = Color.white;
        private Color _teklaKolorea = new Color(0.86f, 0.95f, 1f);
        private FontStyle _estiloa = FontStyle.Normal;
        private HorizontalLayoutGroup _taldea;

        public static Font Letra => _letra != null ? _letra : _letra = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Marraztutako elementu-kopurua (probetarako).</summary>
        public int ElementuKopurua => _umeak.Count;

        /// <summary>Marraztutako glifoen izenak (probetarako eta egiaztapenetarako).</summary>
        public List<string> Glifoak { get; } = new List<string>();

        /// <summary>Laguntza-lerro berria. Aingura eta pibota lerrokatzearen araberakoak (ezkerra, erdia, eskuina).</summary>
        public static KontrolLaguntza Sortu(Transform gurasoa, string izena, int tamaina, Color kolorea, TextAnchor lerrokatzea, FontStyle estiloa = FontStyle.Normal)
        {
            var o = new GameObject(izena, typeof(RectTransform));
            o.transform.SetParent(gurasoa, false);
            var rt = (RectTransform)o.transform;
            float px = lerrokatzea == TextAnchor.UpperLeft || lerrokatzea == TextAnchor.MiddleLeft || lerrokatzea == TextAnchor.LowerLeft ? 0f
                : lerrokatzea == TextAnchor.UpperRight || lerrokatzea == TextAnchor.MiddleRight || lerrokatzea == TextAnchor.LowerRight ? 1f : 0.5f;
            rt.pivot = new Vector2(px, 0.5f);
            KontrolLaguntza l = o.AddComponent<KontrolLaguntza>();
            l._tamaina = tamaina;
            l._kolorea = kolorea;
            l._estiloa = estiloa;
            l._taldea = o.AddComponent<HorizontalLayoutGroup>();
            l._taldea.childAlignment = lerrokatzea;
            l._taldea.spacing = Mathf.Round(tamaina * 0.3f);
            l._taldea.childControlWidth = true;
            l._taldea.childControlHeight = true;
            l._taldea.childForceExpandWidth = false;
            l._taldea.childForceExpandHeight = false;
            var egokitzailea = o.AddComponent<ContentSizeFitter>();
            egokitzailea.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            egokitzailea.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return l;
        }

        /// <summary>Gailu-mota finko batekin (KONTROLAK pantailako PC eta PS5 zatiak); null: azken gailua.</summary>
        public KontrolLaguntza Behartu(GailuMota? mota)
        {
            _behartua = mota;
            _marraztuta = false;
            Marraztu();
            return this;
        }

        public void Kolorea(Color kolorea)
        {
            if (kolorea == _kolorea)
            {
                return;
            }

            _kolorea = kolorea;
            foreach (GameObject u in _umeak)
            {
                if (u != null && u.TryGetComponent(out Text t))
                {
                    t.color = kolorea;
                }
            }
        }

        /// <summary>Zatiak ezarri; berdinak badira, ez da ezer berriro sortzen (fotograma bakoitzean deitu daiteke).</summary>
        public void Ezarri(params string[] zatiak)
        {
            zatiak ??= Array.Empty<string>();
            if (_marraztuta && Berdinak(zatiak, _zatiak) && _marraztua == Modua)
            {
                return;
            }

            _zatiak = (string[])zatiak.Clone();
            _marraztuta = false;
            Marraztu();
        }

        private GailuMota Modua => _behartua ?? Kontrolak.AzkenGailua;

        private void OnEnable()
        {
            Kontrolak.GailuaAldatu += GailuaAldatuta;
            if (_marraztuta && _marraztua != Modua)
            {
                _marraztuta = false;
                Marraztu();
            }
        }

        private void OnDisable() => Kontrolak.GailuaAldatu -= GailuaAldatuta;

        private void GailuaAldatuta(GailuMota mota)
        {
            if (_behartua == null && mota != _marraztua)
            {
                _marraztuta = false;
                Marraztu();
            }
        }

        private void Marraztu()
        {
            if (_marraztuta)
            {
                return;
            }

            foreach (GameObject u in _umeak)
            {
                if (u != null)
                {
                    u.SetActive(false);
                    if (Application.isPlaying)
                    {
                        Destroy(u);
                    }
                    else
                    {
                        DestroyImmediate(u);
                    }
                }
            }

            _umeak.Clear();
            Glifoak.Clear();
            GailuMota modua = Modua;
            foreach (string zatia in _zatiak)
            {
                if (string.IsNullOrEmpty(zatia))
                {
                    continue;
                }

                if (zatia.StartsWith("pc:", StringComparison.Ordinal) || zatia.StartsWith("ps:", StringComparison.Ordinal))
                {
                    if ((zatia[1] == 'c') == (modua == GailuMota.Teklatua))
                    {
                        TestuaGehitu(zatia.Substring(3));
                    }
                }
                else if (zatia[0] == '@')
                {
                    if (Enum.TryParse(zatia.Substring(1), out Ekintza e))
                    {
                        EkintzaGehitu(e, modua);
                    }
                }
                else if (BideaDa(zatia))
                {
                    if (KontrolLogika.MandokoBidea(zatia) == (modua == GailuMota.Mandoa))
                    {
                        BideaGehitu(zatia);
                    }
                }
                else
                {
                    TestuaGehitu(zatia);
                }
            }

            _marraztua = modua;
            _marraztuta = true;
        }

        private void EkintzaGehitu(Ekintza e, GailuMota modua)
        {
            EkintzaDef def = KontrolTaula.Def(e);
            foreach (string b in modua == GailuMota.Mandoa ? def.Mandoa : def.Teklatua)
            {
                if (b.StartsWith("2DVector:", StringComparison.Ordinal))
                {
                    string[] z = b.Substring(9).Split(',');
                    foreach (int i in new[] { 0, 2, 1, 3 })
                    {
                        BideaGehitu(z[i]);
                    }
                }
                else
                {
                    BideaGehitu(b);
                }
            }
        }

        private void BideaGehitu(string bidea)
        {
            string tekla = KontrolLogika.TeklaIzena(bidea);
            if (tekla != null)
            {
                TeklaGehitu(tekla);
                return;
            }

            string glifoa = KontrolLogika.Glifoa(bidea);
            Sprite s = KontrolIkonoak.Lortu(glifoa);
            if (s == null)
            {
                // Irudirik gabe (adib. inportatu gabe): izen laburra testu gisa, ez dadin hutsik geratu.
                TestuaGehitu($"[{KontrolLogika.Kontrola(bidea)}]");
                return;
            }

            var o = new GameObject($"Glifoa_{glifoa}", typeof(RectTransform));
            o.transform.SetParent(transform, false);
            Image irudia = o.AddComponent<Image>();
            irudia.sprite = s;
            irudia.preserveAspect = true;
            irudia.raycastTarget = false;
            float h = Mathf.Round(_tamaina * 1.35f);
            float w = Mathf.Round(h * (s.rect.width / Mathf.Max(1f, s.rect.height)));
            LayoutElement le = o.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
            _umeak.Add(o);
            Glifoak.Add(glifoa);
            // Saguaren ikonoak txikiak dira: zein botoi den, testu labur batekin.
            string saguTestua = glifoa == "sagua_ezkerra" ? "ezkerra" : glifoa == "sagua_eskuina" ? "eskuina" : glifoa == "sagua_gurpila" ? "gurpila" : glifoa == "sagua" ? "mugitu" : null;
            if (saguTestua != null)
            {
                TestuaGehitu(saguTestua);
            }
        }

        private void TeklaGehitu(string etiketa)
        {
            var o = new GameObject($"Tekla_{etiketa}", typeof(RectTransform));
            o.transform.SetParent(transform, false);
            Image azala = o.AddComponent<Image>();
            azala.sprite = KontrolIkonoak.Lortu(KontrolIkonoak.Tekla);
            azala.type = azala.sprite != null && azala.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            azala.color = azala.sprite != null ? Color.white : new Color(0.12f, 0.17f, 0.21f, 0.92f);
            azala.raycastTarget = false;
            float h = Mathf.Round(_tamaina * 1.35f);
            var testuObj = new GameObject("Testua", typeof(RectTransform));
            testuObj.transform.SetParent(o.transform, false);
            Text t = testuObj.AddComponent<Text>();
            t.font = Letra;
            t.fontSize = Mathf.RoundToInt(_tamaina * (etiketa.Length > 3 ? 0.8f : 0.92f));
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = _teklaKolorea;
            t.text = etiketa;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var trt = (RectTransform)testuObj.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            float w = Mathf.Max(h, Mathf.Round(t.preferredWidth + _tamaina * 0.9f));
            LayoutElement le = o.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
            _umeak.Add(o);
            Glifoak.Add("tekla:" + etiketa);
        }

        private void TestuaGehitu(string testua)
        {
            var o = new GameObject("Testua", typeof(RectTransform));
            o.transform.SetParent(transform, false);
            Text t = o.AddComponent<Text>();
            t.font = Letra;
            t.fontSize = _tamaina;
            t.fontStyle = _estiloa;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = _kolorea;
            t.text = testua;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow itzala = o.AddComponent<Shadow>();
            itzala.effectColor = new Color(0f, 0f, 0f, 0.6f);
            itzala.effectDistance = new Vector2(1f, -1f);
            _umeak.Add(o);
        }

        /// <summary>Input System-eko bide bat den (gailu-diseinu ezagun batekin hasten da); bestela testua (adib. &lt;color&gt; etiketak).</summary>
        public static bool BideaDa(string zatia) =>
            zatia.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase) || zatia.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase)
            || zatia.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase) || zatia.StartsWith("<DualShockGamepad>", StringComparison.OrdinalIgnoreCase)
            || zatia.StartsWith("<Pointer>", StringComparison.OrdinalIgnoreCase);

        private static bool Berdinak(string[] a, string[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
