using UnityEngine;

namespace Eclipse.Sarrera
{
    /// <summary>A13.1: azken erabilitako gailu-mota (HUD-eko laguntzak eta kurtsorea horren arabera).</summary>
    public enum GailuMota
    {
        Teklatua,
        Mandoa,
    }

    /// <summary>
    /// A13.1: kontrolen logika hutsa (MonoBehaviour-ik eta Input System-eko gailurik gabe, EditMode testekin): makilen zona hila,
    /// mandoaren sentikortasuna, gailu-aldaketaren erabakia, glifoen izenak eta bibrazioaren konbinazioa.
    /// </summary>
    public static class KontrolLogika
    {
        /// <summary>Zona hil lehenetsia (makila bakoitzak berea du aukeretan). Input System-ek berez 0,125 erabiltzen du.</summary>
        public const float ZonaHilLehenetsia = 0.15f;

        public const float ZonaHilMin = 0.05f;
        public const float ZonaHilMax = 0.35f;

        /// <summary>Kanpoko muga: hortik aurrera 1 (makila zaharrek ez dute beti 1 ematen).</summary>
        public const float ZonaGoia = 0.95f;

        /// <summary>Gailua aldatzeko gutxieneko makila-mugimendua (makila askatuta dagoenean mugitzen den zarata baztertzeko).</summary>
        public const float MakilaAldaketa = 0.4f;

        /// <summary>Saguaren mugimendua (pixel/fotograma) teklatu-modura pasatzeko.</summary>
        public const float SaguAldaketa = 6f;

        /// <summary>
        /// Zona hil erradiala, birreskalatuta: |v| &lt; min → 0; min..max → 0..1 (norabidea gordeta); &gt; max → 1. Horrela makila
        /// erdian geldirik dagoenean ez dago zaratarik, eta zona hilaren ertzean ez dago jauzirik.
        /// </summary>
        public static Vector2 ZonaHila(Vector2 v, float min, float max = ZonaGoia)
        {
            float m = v.magnitude;
            if (m <= min || m < 1e-5f)
            {
                return Vector2.zero;
            }

            float t = Mathf.Clamp01((m - min) / Mathf.Max(1e-4f, max - min));
            return v / m * t;
        }

        /// <summary>Eskuineko makilatik begirada-angelua (gradu) fotograma honetan: abiadura × sentikortasuna (horizontala eta bertikala bereizita).</summary>
        public static Vector2 MandoBegirada(Vector2 makila, float abiaduraMax, float sentH, float sentV, float dt)
        {
            return new Vector2(makila.x * abiaduraMax * sentH * dt, makila.y * abiaduraMax * sentV * dt);
        }

        /// <summary>Gailu-aldaketa: fotograma honetako jarduera kontuan hartuta zein den azken gailua (biak badaude, mandoa lehenetsi).</summary>
        public static GailuMota Erabaki(GailuMota unekoa, bool mandoJarduera, bool teklatuJarduera)
        {
            if (mandoJarduera)
            {
                return GailuMota.Mandoa;
            }

            return teklatuJarduera ? GailuMota.Teklatua : unekoa;
        }

        /// <summary>
        /// Mandoko edo saguko bide bat → glifo-irudiaren izena (Resources/Kontrolak/&lt;izena&gt;). Teklatuko teklentzat null
        /// (tekla marrazten da, <see cref="TeklaIzena"/>).
        /// </summary>
        public static string Glifoa(string bidea)
        {
            string b = Kontrola(bidea);
            switch (b)
            {
                case "buttonsouth": return "ps_gurutzea";
                case "buttoneast": return "ps_zirkulua";
                case "buttonwest": return "ps_karratua";
                case "buttonnorth": return "ps_triangelua";
                case "leftshoulder": return "ps_l1";
                case "rightshoulder": return "ps_r1";
                case "lefttrigger": return "ps_l2";
                case "righttrigger": return "ps_r2";
                case "leftstickpress": return "ps_l3";
                case "rightstickpress": return "ps_r3";
                case "leftstick": return "ps_ls";
                case "rightstick": return "ps_rs";
                case "dpad/up": return "ps_gora";
                case "dpad/down": return "ps_behera";
                case "dpad/left": return "ps_ezkerra";
                case "dpad/right": return "ps_eskuina";
                case "dpad": return "ps_dpad";
                case "start": return "ps_options";
                case "select": return "ps_create";
                case "touchpadbutton": return "ps_touchpad";
                case "leftbutton": return "sagua_ezkerra";
                case "rightbutton": return "sagua_eskuina";
                case "middlebutton": return "sagua_gurpila";
                case "scroll": return "sagua_gurpila";
                case "delta": return "sagua";
                default: return null;
            }
        }

        /// <summary>Teklatuko bide baten etiketa (euskaraz, teklan idatzita dagoena). Ez bada teklatukoa, null.</summary>
        public static string TeklaIzena(string bidea)
        {
            if (string.IsNullOrEmpty(bidea) || !bidea.StartsWith("<Keyboard>/", System.StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string k = Kontrola(bidea);
            switch (k)
            {
                case "space": return "Zuriunea";
                case "shift": case "leftshift": case "rightshift": return "Shift";
                case "leftctrl": case "ctrl": case "rightctrl": return "Ctrl";
                case "escape": return "Esc";
                case "tab": return "Tab";
                case "enter": case "numpadenter": return "Enter";
                case "uparrow": return "↑";
                case "downarrow": return "↓";
                case "leftarrow": return "←";
                case "rightarrow": return "→";
                case "pageup": return "PgUp";
                case "pagedown": return "PgDn";
                default: return k.Length == 1 ? k.ToUpperInvariant() : char.ToUpperInvariant(k[0]) + k.Substring(1);
            }
        }

        /// <summary>WASD konposatuaren etiketa bakarra.</summary>
        public static string KonposatuIzena(string lotura)
        {
            if (!lotura.StartsWith("2DVector:", System.StringComparison.Ordinal))
            {
                return null;
            }

            string[] zatiak = lotura.Substring(9).Split(',');
            var sb = new System.Text.StringBuilder();
            // Ordena ohikoa: goia, ezkerra, behea, eskuina (W A S D).
            foreach (int i in new[] { 0, 2, 1, 3 })
            {
                if (i < zatiak.Length)
                {
                    sb.Append(sb.Length > 0 ? " " : string.Empty).Append(TeklaIzena(zatiak[i]));
                }
            }

            return sb.ToString();
        }

        /// <summary>"&lt;Gamepad&gt;/dpad/up" → "dpad/up" (minuskulaz).</summary>
        public static string Kontrola(string bidea)
        {
            if (string.IsNullOrEmpty(bidea))
            {
                return string.Empty;
            }

            int i = bidea.IndexOf('>');
            string k = i >= 0 && i + 2 <= bidea.Length ? bidea.Substring(i + 2) : bidea;
            return k.ToLowerInvariant();
        }

        /// <summary>Mandoko bidea den (Gamepad edo haren azpiklaseak).</summary>
        public static bool MandokoBidea(string bidea) =>
            bidea != null && (bidea.StartsWith("<Gamepad>", System.StringComparison.OrdinalIgnoreCase) || bidea.StartsWith("<DualShockGamepad>", System.StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Bibrazio-eskaera bat unekoarekin konbinatu: motor bakoitzean handiena, amaiera beranduena. Biderkatzailea (aukeretako
        /// intentsitatea) 0 bada, ezer ez.
        /// </summary>
        public static (float baxua, float altua, float amaiera) BibrazioaKonbinatu(float uBaxua, float uAltua, float uAmaiera, float orain,
            float baxua, float altua, float iraupena, float biderkatzailea)
        {
            if (biderkatzailea <= 0f || iraupena <= 0f)
            {
                return orain < uAmaiera ? (uBaxua, uAltua, uAmaiera) : (0f, 0f, 0f);
            }

            bool aktibo = orain < uAmaiera;
            float b = Mathf.Clamp01(baxua * biderkatzailea);
            float a = Mathf.Clamp01(altua * biderkatzailea);
            return aktibo
                ? (Mathf.Max(uBaxua, b), Mathf.Max(uAltua, a), Mathf.Max(uAmaiera, orain + iraupena))
                : (b, a, orain + iraupena);
        }
    }
}
