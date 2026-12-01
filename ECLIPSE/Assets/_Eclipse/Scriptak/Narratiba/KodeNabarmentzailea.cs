using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14: kode-zatien koloreztatzea TextMeshPro-ren testu aberatserako (logika hutsa, EditMode-n probatua).
    /// Java: gako-hitzak, motak (letra larriz hasten diren izenak), testu-kateak, iruzkinak eta zenbakiak. XML: etiketak, goiburua eta edukia.
    /// Kodeko «&lt;» eta «&gt;» karaktereak noparse etiketarekin babesten dira, TMP-k etiketa gisa ez irakurtzeko (adib. ArrayList&lt;String&gt;).
    /// A14.5: SQL (gako-hitzak letra larriz, 'testuak', -- iruzkinak, zenbakiak) eta emaitza-taulak (| zutabeak, goiburua eta bereizleak).
    /// </summary>
    public static class KodeNabarmentzailea
    {
        public const string GakoHitza = "#40D9FF";
        public const string Mota = "#7FE3C8";
        public const string Katea = "#FFB833";
        public const string Iruzkina = "#7E95A3";
        public const string Zenbakia = "#C9A0FF";
        public const string Etiketa = "#40D9FF";
        public const string Goiburua = "#7E95A3";

        /// <summary>Bloke-bereizlea (ElkarrizketaNodoa.Kodea): adib. XML dokumentua eta haren Java kodea.</summary>
        public const string Bereizlea = "\n---\n";

        private static readonly HashSet<string> GakoHitzak = new HashSet<string>
        {
            "public", "private", "protected", "static", "final", "void", "int", "boolean", "double", "float", "long", "char", "byte", "short",
            "return", "for", "while", "do", "if", "else", "new", "class", "interface", "true", "false", "null", "try", "catch", "finally", "throw",
            "throws", "import", "package", "this", "super", "extends", "implements", "break", "continue", "switch", "case", "default", "var",
        };

        private static readonly Regex JavaTokenak = new Regex(
            @"(?<iruzkina>//[^\n]*|/\*[\s\S]*?\*/)|(?<katea>""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])')|(?<zenbakia>\b\d+(?:\.\d+)?[fFdDlL]?\b)|(?<hitza>[A-Za-z_][A-Za-z0-9_]*)|(?<beste>[\s\S])",
            RegexOptions.Compiled);

        private static readonly Regex XmlTokenak = new Regex(@"(?<goiburua><\?[\s\S]*?\?>|<!--[\s\S]*?-->)|(?<etiketa><[^>]*>)|(?<testua>[^<]+)", RegexOptions.Compiled);

        private static readonly HashSet<string> SqlHitzak = new HashSet<string>
        {
            "SELECT", "FROM", "WHERE", "AND", "OR", "NOT", "NULL", "IS", "IN", "AS", "ON", "JOIN", "INNER", "LEFT", "RIGHT", "CROSS", "INSERT", "INTO",
            "VALUES", "UPDATE", "SET", "DELETE", "CREATE", "TABLE", "PRIMARY", "FOREIGN", "KEY", "REFERENCES", "UNIQUE", "GRANT", "REVOKE", "TO",
            "START", "TRANSACTION", "BEGIN", "COMMIT", "ROLLBACK", "ORDER", "BY", "GROUP", "LIMIT", "DROP", "ALTER", "INT", "VARCHAR", "DATETIME",
            "PK", "FK", "COUNT", "DISTINCT", "ALL", "PRIVILEGES",
        };

        private static readonly Regex SqlTokenak = new Regex(
            @"(?<iruzkina>--[^\n]*)|(?<katea>'(?:''|[^'\n])*')|(?<zenbakia>\b\d+(?:\.\d+)?\b)|(?<hitza>[A-Za-z_][A-Za-z0-9_]*)|(?<beste>[\s\S])",
            RegexOptions.Compiled);

        private static readonly Regex SqlHasiera = new Regex(
            @"^\s*(--|SELECT\b|INSERT\b|UPDATE\b|DELETE\b|START\b|BEGIN\b|COMMIT\b|ROLLBACK\b|CREATE\b|ALTER\b|DROP\b|GRANT\b|REVOKE\b|WITH\b)",
            RegexOptions.Compiled);

        private static readonly Regex Etiketak = new Regex(@"</?color(=[^>]*)?>|</?b>|</?i>", RegexOptions.Compiled);

        /// <summary>A14.5: blokea SQL da (lehen lerroa SQL agindu batekin edo «--» iruzkinarekin hasten da).</summary>
        public static bool SqlDa(string blokea) => !string.IsNullOrEmpty(blokea) && !TaulaDa(blokea) && SqlHasiera.IsMatch(blokea);

        /// <summary>A14.5: emaitza-taula bat (simulatua): lerro batek gutxienez «|» zutabe-bereizlea eta beste batek «-+-» bereizlea.</summary>
        public static bool TaulaDa(string blokea)
        {
            if (string.IsNullOrEmpty(blokea))
            {
                return false;
            }

            bool zutabeak = false, bereizlea = false;
            foreach (string l in blokea.Replace("\r\n", "\n").Split('\n'))
            {
                zutabeak |= l.Contains("|");
                bereizlea |= l.Contains("-+-");
            }

            return zutabeak && bereizlea;
        }

        /// <summary>A14.5: blokearen hizkuntza (kode-panelaren etiketa): XML, SQL, EMAITZA edo JAVA.</summary>
        public static string Hizkuntza(string blokea) => XmlDa(blokea) ? "XML" : TaulaDa(blokea) ? "EMAITZA" : SqlDa(blokea) ? "SQL" : "JAVA";

        /// <summary>A14.5: bloke bat bere hizkuntzarekin koloreztatu.</summary>
        public static string Blokea(string blokea) => XmlDa(blokea) ? Xml(blokea) : TaulaDa(blokea) ? Taula(blokea) : SqlDa(blokea) ? Sql(blokea) : Java(blokea);

        /// <summary>Blokea XML da (lehen karakterea «&lt;» da).</summary>
        public static bool XmlDa(string blokea) => !string.IsNullOrEmpty(blokea) && blokea.TrimStart().StartsWith("<", System.StringComparison.Ordinal);

        /// <summary>Kode osoa koloreztatu: bloke bakoitza bere hizkuntzarekin, blokeen artean lerro huts bat.</summary>
        public static string Koloreztatu(string kodea)
        {
            if (string.IsNullOrEmpty(kodea))
            {
                return string.Empty;
            }

            string[] blokeak = kodea.Replace("\r\n", "\n").Split(new[] { Bereizlea }, System.StringSplitOptions.None);
            var sb = new StringBuilder();
            for (int i = 0; i < blokeak.Length; i++)
            {
                if (i > 0)
                {
                    // Blokeen artean lerro huts bat (adib. XML dokumentua eta haren Java kodea).
                    sb.Append("\n\n");
                }

                sb.Append(Blokea(blokeak[i]));
            }

            return sb.ToString();
        }

        /// <summary>Lerro-kopurua (bloke-bereizleak lerro huts bat dira): lerro-zenbakietarako.</summary>
        public static int Lerroak(string kodea) => string.IsNullOrEmpty(kodea) ? 0 : Koloreztatu(kodea).Split('\n').Length;

        public static string Java(string kodea)
        {
            var sb = new StringBuilder(kodea.Length * 2);
            foreach (Match m in JavaTokenak.Matches(kodea))
            {
                if (m.Groups["iruzkina"].Success)
                {
                    Margotu(sb, Iruzkina, m.Value);
                }
                else if (m.Groups["katea"].Success)
                {
                    Margotu(sb, Katea, m.Value);
                }
                else if (m.Groups["zenbakia"].Success)
                {
                    Margotu(sb, Zenbakia, m.Value);
                }
                else if (m.Groups["hitza"].Success)
                {
                    string h = m.Value;
                    if (GakoHitzak.Contains(h))
                    {
                        Margotu(sb, GakoHitza, h);
                    }
                    else if (char.IsUpper(h[0]))
                    {
                        Margotu(sb, Mota, h);
                    }
                    else
                    {
                        sb.Append(h);
                    }
                }
                else
                {
                    Ihes(sb, m.Value);
                }
            }

            return sb.ToString();
        }

        /// <summary>A14.5: SQL: gako-hitzak (letra larriz), testuak, iruzkinak eta zenbakiak.</summary>
        public static string Sql(string kodea)
        {
            var sb = new StringBuilder(kodea.Length * 2);
            foreach (Match m in SqlTokenak.Matches(kodea))
            {
                if (m.Groups["iruzkina"].Success)
                {
                    Margotu(sb, Iruzkina, m.Value);
                }
                else if (m.Groups["katea"].Success)
                {
                    Margotu(sb, Katea, m.Value);
                }
                else if (m.Groups["zenbakia"].Success)
                {
                    Margotu(sb, Zenbakia, m.Value);
                }
                else if (m.Groups["hitza"].Success && SqlHitzak.Contains(m.Value))
                {
                    Margotu(sb, GakoHitza, m.Value);
                }
                else
                {
                    Ihes(sb, m.Value);
                }
            }

            return sb.ToString();
        }

        /// <summary>A14.5: emaitza-taula: goiburua (lehen lerroa) zianez, bereizleak eta oin-oharrak grisez, datuak bere horretan.</summary>
        public static string Taula(string kodea)
        {
            string[] lerroak = kodea.Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder(kodea.Length * 2);
            bool goiburua = true;
            for (int i = 0; i < lerroak.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append('\n');
                }

                string l = lerroak[i];
                if (l.Contains("-+-") || (!l.Contains("|") && !goiburua))
                {
                    Margotu(sb, Iruzkina, l);
                }
                else if (goiburua && l.Contains("|"))
                {
                    Margotu(sb, GakoHitza, l);
                    goiburua = false;
                }
                else
                {
                    Ihes(sb, l);
                }
            }

            return sb.ToString();
        }

        /// <summary>A14.5: erantzun bateko kode-lerroa (Java edo SQL, edukiaren arabera).</summary>
        public static string Lerroa(string kodea) => SqlDa(kodea) ? Sql(kodea) : Java(kodea);

        public static string Xml(string kodea)
        {
            var sb = new StringBuilder(kodea.Length * 2);
            foreach (Match m in XmlTokenak.Matches(kodea))
            {
                if (m.Groups["goiburua"].Success)
                {
                    Margotu(sb, Goiburua, m.Value);
                }
                else if (m.Groups["etiketa"].Success)
                {
                    Margotu(sb, Etiketa, m.Value);
                }
                else
                {
                    Ihes(sb, m.Value);
                }
            }

            return sb.ToString();
        }

        /// <summary>Testu arrunta TMP-n ezer koloreztatu gabe erakusteko: «&lt;» eta «&gt;» babestuta.</summary>
        public static string IhesTestua(string testua)
        {
            var sb = new StringBuilder(testua?.Length ?? 0);
            Ihes(sb, testua ?? string.Empty);
            return sb.ToString();
        }

        /// <summary>Probetarako: koloreztatutako testutik jatorrizkoa berreskuratu (etiketak kendu eta noparse desegin).</summary>
        public static string Garbitu(string aberatsa)
        {
            string s = aberatsa.Replace("<noparse><</noparse>", "\u0001").Replace("<noparse>></noparse>", "\u0002");
            s = Etiketak.Replace(s, string.Empty);
            return s.Replace("\u0001", "<").Replace("\u0002", ">");
        }

        private static void Margotu(StringBuilder sb, string kolorea, string testua)
        {
            sb.Append("<color=").Append(kolorea).Append('>');
            Ihes(sb, testua);
            sb.Append("</color>");
        }

        private static void Ihes(StringBuilder sb, string testua)
        {
            foreach (char c in testua)
            {
                if (c == '<')
                {
                    sb.Append("<noparse><</noparse>");
                }
                else if (c == '>')
                {
                    sb.Append("<noparse>></noparse>");
                }
                else
                {
                    sb.Append(c);
                }
            }
        }
    }
}
