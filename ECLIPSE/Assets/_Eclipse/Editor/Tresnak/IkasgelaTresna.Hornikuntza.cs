using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Narratiba;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11.11: 2AG3 ikasgelaren hornikuntza A11AtrezzoTresna-ren aurrefabrikatuekin (Poly Haven CC0 + diseinu propioa): ikasleen lanpostuak,
    /// irakaslearen mahaia, zerbitzari-gunea, sentsore-laborategiko mahaia, apalategia, iragarki-taula (kartelekin), sabaiko argiak, aire-hodiak
    /// eta hodiak, kableak eta zoruko kable-babesak. Kokapen guztiak gurasoaren espazio lokalean (posizioa eta yaw-a). Bankuak (EszenaEraiki) eta
    /// misioko multzoak (MultzoaEraiki) erabiltzen dituzte. Testuak (pantailak, arbela, kartelak) istorioarekin bat: 004 esperimentua, 02:43ko
    /// commit-a, Protocol Zero, AGINTARITZA-ROOT, 1AG3 eta 2AG3.
    /// </summary>
    public static partial class IkasgelaTresna
    {
        private static readonly Color PantailaBerdea = new Color(0.62f, 1f, 0.72f);

        /// <summary>Atrezzoa prest dago (A11AtrezzoTresna aplikatuta): bestela, hornikuntza zaharra (primitiboak).</summary>
        internal static bool AtrezzoaPrest => A11AtrezzoTresna.Kargatu("IM_IkasMahaia") != null && A11AtrezzoTresna.Kargatu("PF_PH_Aulkia") != null;

        private static GameObject Jarri(string izena, Transform gurasoa, Vector3 lekua, Vector3 bira, float eskala = 1f)
        {
            GameObject a = A11AtrezzoTresna.Kargatu(izena) ?? throw new FileNotFoundException($"Ez dago {A11AtrezzoTresna.Bidea(izena)}: exekutatu A11AtrezzoTresna");
            var o = (GameObject)PrefabUtility.InstantiatePrefab(a, gurasoa.gameObject.scene);
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = lekua;
            o.transform.localRotation = Quaternion.Euler(bira);
            if (!Mathf.Approximately(eskala, 1f))
            {
                o.transform.localScale = Vector3.one * eskala;
            }

            return o;
        }

        private static Transform Taldea(Transform gurasoa, string izena, Vector3 lekua, float yaw)
        {
            var t = new GameObject(izena).transform;
            t.SetParent(gurasoa, false);
            t.localPosition = lekua;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        /// <summary>Monitore baten pantailako testua (pantaila +Z lokalera begira; testua haren aurrean, 180°: aurretik irakurtzen da).</summary>
        private static void PantailaTestua(GameObject monitorea, string izena, string testua, int letra = 18, Color? kolorea = null)
        {
            Transform m = monitorea.transform;
            MunduTestua(m, izena, m.TransformPoint(new Vector3(0f, 0.276f, 0.0135f)), m.rotation * Quaternion.Euler(0f, 180f, 0f), new Vector2(0.5f, 0.28f),
                testua, letra, kolorea ?? PantailaBerdea, TextAnchor.UpperLeft, 0.0007f);
        }

        /// <summary>
        /// Ikaslearen lanpostua (1,6 m-ko mahaia): bi monitore kodearekin, teklatuak, saguak, bi dorre, bi aulki, kableak eta, nahi bada, paperak.
        /// Erabiltzailea +Z lokalean (monitoreak -Z aldean, +Z-ra begira).
        /// </summary>
        private static Transform IkasPostua(Transform gurasoa, string izena, Vector3 lekua, float yaw, string[] testuak, ref int pantaila, int hazia, bool paperak)
        {
            Transform p = Taldea(gurasoa, izena, lekua, yaw);
            var r = new System.Random(hazia);
            float Aus(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Jarri("IM_IkasMahaia", p, Vector3.zero, Vector3.zero);
            Jarri("IM_Kableak_Mahaia", p, Vector3.zero, Vector3.zero);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * 0.38f;
                GameObject mon = Jarri("IM_Monitorea", p, new Vector3(x, 0.75f, -0.2f), new Vector3(0f, Aus(-4f, 4f), 0f));
                PantailaTestua(mon, $"Pantaila_{pantaila}", testuak[pantaila % testuak.Length]);
                pantaila++;
                Jarri("IM_Teklatua", p, new Vector3(x + Aus(-0.03f, 0.03f), 0.752f, 0.12f), new Vector3(0f, Aus(-5f, 5f), 0f));
                Jarri("IM_Sagua", p, new Vector3(x - 0.29f, 0.752f, 0.14f + Aus(-0.03f, 0.03f)), new Vector3(0f, Aus(-15f, 15f), 0f));
                Jarri("PF_PH_Aulkia", p, new Vector3(x + Aus(-0.06f, 0.06f), 0f, 0.72f + Aus(0f, 0.16f)), new Vector3(0f, 180f + Aus(-14f, 14f), 0f));
                Jarri("IM_Dorrea", p, new Vector3(sx * 0.53f, 0f, -0.12f), Vector3.zero);
            }

            if (paperak)
            {
                Jarri("PF_PH_PaperMultzoa", p, new Vector3(Aus(-0.1f, 0.1f), 0.751f, 0.26f), new Vector3(0f, Aus(-25f, 25f), 0f));
                Jarri("PF_PH_Boligrafoa", p, new Vector3(Aus(-0.05f, 0.15f), 0.762f, 0.3f), new Vector3(0f, Aus(0f, 180f), 0f));
                if (r.NextDouble() < 0.6)
                {
                    Jarri("PF_PH_OharItsaskorrak", p, new Vector3(Aus(0.55f, 0.7f), 0.751f, Aus(-0.05f, 0.2f)), new Vector3(0f, Aus(-30f, 30f), 0f));
                }
            }

            return p;
        }

        /// <summary>Irakaslearen mahaia (Poly Haven, 2 m): irakaslea +Z lokalean. Monitorea irakasleari begira (commit-terminala), teklatua, paperak...</summary>
        private static (Transform Taldea, GameObject Monitorea) IrakasleGunea(Transform gurasoa, Vector3 lekua, float yaw)
        {
            Transform g = Taldea(gurasoa, "IrakasleMahaia", lekua, yaw);
            Jarri("PF_PH_IrakasleMahaia", g, Vector3.zero, Vector3.zero);
            GameObject mon = Jarri("IM_Monitorea", g, new Vector3(0.45f, 0.79f, -0.22f), new Vector3(0f, -8f, 0f));
            Jarri("IM_Teklatua", g, new Vector3(0.42f, 0.792f, 0.14f), new Vector3(0f, -6f, 0f));
            Jarri("IM_Sagua", g, new Vector3(0.12f, 0.792f, 0.16f), new Vector3(0f, 10f, 0f));
            Jarri("PF_PH_Arbelatxoa", g, new Vector3(-0.42f, 0.79f, 0.12f), new Vector3(0f, 14f, 0f));
            Jarri("PF_PH_PaperMultzoa", g, new Vector3(-0.12f, 0.791f, -0.05f), new Vector3(0f, -8f, 0f));
            Jarri("PF_PH_Koadernoa", g, new Vector3(-0.72f, 0.79f, -0.22f), new Vector3(0f, 6f, 0f));
            Jarri("PF_PH_Koadernoa", g, new Vector3(-0.73f, 0.815f, -0.21f), new Vector3(0f, -4f, 0f));
            Jarri("PF_PH_BoligrafoOntzia", g, new Vector3(-0.88f, 0.79f, 0.05f), Vector3.zero);
            Jarri("PF_PH_OharItsaskorrak", g, new Vector3(0.82f, 0.79f, 0.2f), new Vector3(0f, 20f, 0f));
            Jarri("PF_PH_Aulkia", g, new Vector3(0.3f, 0f, 0.85f), new Vector3(0f, 196f, 0f));
            return (g, mon);
        }

        /// <summary>Zerbitzari-armairuak (aurrealdea +Z lokalera) errenkadan X lokalean, kable-bide bertikalak eta hozte-hodiak atzean.</summary>
        private static void ZerbitzariGunea(Transform gurasoa, Vector3 lekua, float yaw, int kopurua, bool hodiak)
        {
            Transform g = Taldea(gurasoa, "ZerbitzariGunea", lekua, yaw);
            for (int i = 0; i < kopurua; i++)
            {
                float x = (i - (kopurua - 1) / 2f) * 0.61f;
                Jarri("IM_Zerbitzaria", g, new Vector3(x, 0f, 0f), Vector3.zero);
            }

            // Armairuen gaineko kable-bideak hormatik sabaira (atzeko horma Z lokal -0,5-ean): bi zutabe.
            foreach (float x in new[] { -0.3f * kopurua, 0.3f * kopurua })
            {
                for (int k = 0; k < 2; k++)
                {
                    Jarri("PF_PH_Kablea_Bikoitza", g, new Vector3(x, 2.14f + k * 0.61f, -0.49f), Vector3.zero);
                }
            }

            if (hodiak)
            {
                foreach (float x in new[] { -0.31f * kopurua - 0.2f, 0.31f * kopurua + 0.2f })
                {
                    Jarri("PF_PH_Hodia_Balbula", g, new Vector3(x, 0.95f, -0.32f), new Vector3(0f, 90f, 0f));
                    Jarri("PF_PH_Hodia_Luzea", g, new Vector3(x, 1.33f, -0.36f), Vector3.zero);
                }
            }
        }

        /// <summary>Sentsore-laborategiko mahaia (004 esperimentuaren biosentsoreak): tresneria, zirkuitu-plakak, multimetroa eta telemetria-monitorea.</summary>
        private static Transform SentsoreMahaia(Transform gurasoa, Vector3 lekua, float yaw)
        {
            Transform g = Taldea(gurasoa, "SentsoreMahaia", lekua, yaw);
            Jarri("IM_IkasMahaia", g, Vector3.zero, Vector3.zero);
            Jarri("IM_Kableak_Mahaia", g, Vector3.zero, Vector3.zero);
            GameObject mon = Jarri("IM_Monitorea", g, new Vector3(0f, 0.75f, -0.22f), Vector3.zero);
            PantailaTestua(mon, "Pantaila_Biosentsoreak",
                "<color=#40D9FF><b>BIOSENTSOREAK · 004</b></color>   <color=#FF6B5A>● GRABATZEN</color>\n"
                + "ikaslea01  ♥ 142  EEG ▲▲▲  ahotsa ✓\nikaslea03  ♥ 151  EEG ▲▲▲  ahotsa ✓\nikaslea07  ♥ 168  EEG ▲▲▲▲ ahotsa ✓\n"
                + "<color=#FFB833>baimena: EZ DAGO · helmuga: agintaritza.eus</color>\n<color=#5E7380>03:04:58  laginak: 1 337 412</color>", 18);
            Jarri("PF_PH_Instrumentua", g, new Vector3(-0.55f, 0.75f, -0.08f), new Vector3(0f, 12f, 0f));
            Jarri("PF_PH_ZirkuituPlaka", g, new Vector3(0.38f, 0.75f, -0.12f), new Vector3(0f, -18f, 0f), 0.8f);
            Jarri("PF_PH_Multimetroa", g, new Vector3(0.62f, 0.75f, 0.14f), new Vector3(0f, -28f, 0f));
            Jarri("PF_PH_Aliateak", g, new Vector3(0.22f, 0.758f, 0.24f), new Vector3(90f, 35f, 0f));
            Jarri("PF_PH_Torlojutzea", g, new Vector3(0.34f, 0.765f, 0.3f), new Vector3(90f, -60f, 0f));
            Jarri("IM_Teklatua", g, new Vector3(-0.05f, 0.752f, 0.12f), Vector3.zero);
            Jarri("PF_PH_Aulkia", g, new Vector3(0f, 0f, 0.78f), new Vector3(0f, 172f, 0f));
            return g;
        }

        /// <summary>Apalategia (Poly Haven, aurrealdea +Z) eta gaineko gauzak (karpetak, tresna-kutxa, zirkuitu-plaka).</summary>
        private static void Apalategia(Transform gurasoa, Vector3 lekua, float yaw)
        {
            Transform g = Taldea(gurasoa, "Apalategia", lekua, yaw);
            Jarri("PF_PH_Apalategia", g, Vector3.zero, Vector3.zero);
            float[] mailak = ApalMailak();
            if (mailak.Length >= 3)
            {
                Jarri("PF_PH_TresnaKutxa", g, new Vector3(-0.22f, mailak[0], 0.02f), new Vector3(0f, 8f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Jarri("PF_PH_Koadernoa", g, new Vector3(0.25f, mailak[1] + i * 0.026f, 0f), new Vector3(0f, 90f + i * 7f, 0f));
                }

                Jarri("PF_PH_ZirkuituPlaka", g, new Vector3(-0.2f, mailak[1], 0f), new Vector3(0f, 4f, 0f), 0.7f);
                Jarri("PF_PH_Multimetroa", g, new Vector3(0.3f, mailak[2], 0.02f), new Vector3(0f, -12f, 0f));
                Jarri("PF_PH_KoadernoIrekia", g, new Vector3(-0.2f, mailak[2], 0f), new Vector3(0f, 180f, 0f));
            }
        }

        /// <summary>
        /// Apalategiaren mailen goiko gainazalak (Y lokalak): erpin-histograma (oholak kutxa sinpleak dira: erpinak ertzetan bakarrik, beraz
        /// X iragazkirik gabe), 1 cm-ko ontzietan, ≥ 30 erpin; 6 cm-ko multzoetan goiko balioa. Lurra eta goiko estalkia (≥ 1,9 m) kanpo.
        /// </summary>
        private static float[] ApalMailak()
        {
            GameObject a = A11AtrezzoTresna.Kargatu("PF_PH_Apalategia");
            var kont = new Dictionary<int, int>();
            foreach (MeshFilter mf in a.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 mx = mf.transform.localToWorldMatrix;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    int k = Mathf.RoundToInt(mx.MultiplyPoint3x4(v).y * 100f);
                    kont[k] = kont.TryGetValue(k, out int n) ? n + 1 : 1;
                }
            }

            var mailak = new List<int>();
            foreach (int k in kont.Where(kv => kv.Value >= 30 && kv.Key > 4).Select(kv => kv.Key).OrderBy(k => k))
            {
                if (mailak.Count > 0 && k - mailak[mailak.Count - 1] <= 6)
                {
                    mailak[mailak.Count - 1] = k;
                }
                else
                {
                    mailak.Add(k);
                }
            }

            return mailak.Select(k => k / 100f).Where(y => y < 1.9f).ToArray();
        }

        /// <summary>Iragarki-taula (hormaren kontra, aurrealdea +Z lokalera) eta kartelak (papera eta testua). Jatorria taularen erdian.</summary>
        private static void IragarkiTaula(Transform gurasoa, Vector3 lekua, float yaw, Dictionary<string, Material> m)
        {
            Transform g = Taldea(gurasoa, "IragarkiTaula", lekua, yaw);
            Jarri("IM_IragarkiTaula", g, Vector3.zero, Vector3.zero);
            Quaternion irak = g.rotation * Quaternion.Euler(0f, 180f, 0f);
            void Kartela(string izena, Vector3 erdia, Vector2 tamaina, string testua, int letra, Color kolorea)
            {
                Kutxa(g, izena, erdia + new Vector3(0f, 0f, 0.024f), new Vector3(tamaina.x, tamaina.y, 0.004f), m["zuria"], false);
                MunduTestua(g, izena + "_Testua", g.TransformPoint(erdia + new Vector3(0f, 0f, 0.0275f)), irak, tamaina * 0.92f, testua, letra, kolorea, TextAnchor.UpperLeft, 0.0012f);
            }

            Color tinta = new Color(0.1f, 0.12f, 0.15f);
            Kartela("Kartela_Arauak", new Vector3(-0.3f, 0.03f, 0f), new Vector2(0.5f, 0.74f),
                "<b><color=#0E6C8C>2AG3 · ARAUAK</color></b>\n\n1. Iruzkinik gabeko koderik ez.\n2. Javadoc-a derrigorrezkoa.\n3. Testak commit aurretik.\n"
                + "4. Erreaktorea: irakaslearen baimenarekin.\n5. «konpondu» ez da commit-mezu bat.\n\n<i>— A. Iruzkieta</i>", 30, tinta);
            Kartela("Kartela_Ordutegia", new Vector3(0.28f, 0.22f, 0f), new Vector2(0.52f, 0.36f),
                "<b>ORDUTEGIA · ASTEAZKENA</b>\n08:00  2AG3 · Garapen teknologia aurreratuak\n10:00  2AG3 · Zerbitzuak eta prozesuak\n"
                + "12:00  1AG3 · Sistemak eta sareak\n<color=#B03A2E>00:00  004 ESPERIMENTUA (2AG3 + 1AG3)</color>", 22, tinta);
            Kartela("Kartela_Commit", new Vector3(0.28f, -0.21f, 0f), new Vector2(0.52f, 0.4f),
                "<b>COMMIT MEZUAK</b>\n<color=#2E7D32>✓ feat(erreaktorea): muga-proba gehitu</color>\n<color=#2E7D32>✓ fix(sentsorea): NaN irakurketak baztertu</color>\n"
                + "<color=#B03A2E>✗ konpondu\n✗ asdf\n✗ azkena (benetan)</color>", 22, tinta);
            // Ohar itsaskorrak (horia): irakaslearen oharrak.
            Kutxa(g, "Oharra_1", new Vector3(-0.47f, -0.36f, 0.025f), new Vector3(0.09f, 0.09f, 0.003f), m["a11_karpeta"], false);
            MunduTestua(g, "Oharra_1_Testua", g.TransformPoint(new Vector3(-0.47f, -0.36f, 0.0285f)), irak, new Vector2(0.085f, 0.085f),
                "ikaslea07:\nhitz egin\nnirekin!!", 22, tinta, TextAnchor.MiddleCenter, 0.0008f);
        }

        /// <summary>Kartel fisikoa (PF_A11_SeinaleKartela): plaka, kolore-zerrenda eta TMP testuak; aurrealdea +Z lokalera (yaw-arekin).</summary>
        private static GameObject Kartela(Transform gurasoa, string izena, Vector3 lekua, float yaw, float eskala, string kodea, string izenLuzea, string id, Color kolorea)
        {
            GameObject a = AssetDatabase.LoadAssetAtPath<GameObject>(A11AtrezzoTresna.SeinaleBidea) ?? throw new FileNotFoundException(A11AtrezzoTresna.SeinaleBidea);
            var o = (GameObject)PrefabUtility.InstantiatePrefab(a, gurasoa.gameObject.scene);
            o.name = izena;
            o.transform.SetParent(gurasoa, false);
            o.transform.localPosition = lekua;
            o.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            o.transform.localScale = Vector3.one * eskala;
            o.GetComponent<SeinaleKartela>().Ezarri(kodea, izenLuzea, id, kolorea);
            return o;
        }

        /// <summary>Sabaiko fluoreszenteak (4 hodi argiko puntu bakoitzean) Y = sabaiaren azpia.</summary>
        private static void Fluoreszenteak(Transform gurasoa, IEnumerable<Vector3> puntuak, float sabaia)
        {
            Transform g = Taldea(gurasoa, "Fluoreszenteak", Vector3.zero, 0f);
            int n = 0;
            foreach (Vector3 p in puntuak)
            {
                foreach (float dx in new[] { -0.46f, 0.46f })
                {
                    foreach (float dz in new[] { -0.1f, 0.1f })
                    {
                        Jarri("PF_PH_Fluoreszentea", g, new Vector3(p.x + dx, sabaia - 0.036f, p.z + dz), new Vector3(0f, 0f, 0f)).name = $"Fluoreszentea_{n++}";
                    }
                }
            }
        }

        /// <summary>Aire-hodi zuzena X lokalean (1,8 m-ko zatiak), goiko aldea sabaian, eta azpiko aireztagailuak.</summary>
        private static void AireHodia(Transform gurasoa, float x0, float x1, float z, float sabaia)
        {
            Transform g = Taldea(gurasoa, "AireHodia", Vector3.zero, 0f);
            int zatiak = Mathf.CeilToInt((x1 - x0) / 1.8f);
            for (int i = 0; i < zatiak; i++)
            {
                Jarri("PF_PH_AireHodia", g, new Vector3(x0 + 0.9f + i * 1.8f, sabaia - 0.512f, z), new Vector3(0f, 90f, 0f));
                if (i % 2 == 1)
                {
                    Jarri("PF_PH_Aireztagailua", g, new Vector3(x0 + 0.9f + i * 1.8f, sabaia - 0.51f, z - 0.205f), new Vector3(90f, 0f, 0f));
                }
            }
        }

        /// <summary>Zoruko kable-babesak X lokalean (1 m-ko zatiak).</summary>
        private static void KableBabesak(Transform gurasoa, string izena, float x0, float x1, float z)
        {
            Transform g = Taldea(gurasoa, izena, Vector3.zero, 0f);
            for (float x = x0 + 0.5f; x < x1; x += 1f)
            {
                Jarri("IM_KableBabesa", g, new Vector3(x, 0.001f, z), new Vector3(0f, 90f, 0f));
            }
        }

        /// <summary>Koadro elektrikoa, etengailua eta hodi bertikala (horma, aurrealdea +Z lokalera; Y lurretik).</summary>
        private static void KoadroElektrikoa(Transform gurasoa, Vector3 lekua, float yaw, float sabaia)
        {
            Transform g = Taldea(gurasoa, "KoadroElektrikoa", lekua, yaw);
            Jarri("PF_PH_KoadroElektrikoa", g, new Vector3(0f, 1.25f, 0f), Vector3.zero);
            for (float y = 1.78f; y < sabaia - 0.05f; y += 0.61f)
            {
                Jarri("PF_PH_Kablea_Luzea", g, new Vector3(0f, y, 0.013f), Vector3.zero);
            }

            Jarri("PF_PH_Entxufea", g, new Vector3(0.45f, 0.35f, 0.02f), Vector3.zero);
        }

        /// <summary>Monitoreetako testuak (A11.11): Java, UML, SQL, testak, git, akatsak, 1AG3ko sarea... istorioarekin bat.</summary>
        private static string[] PantailaTestuak()
        {
            const string K = "<color=#FF9E4A>";
            const string I = "<color=#6FA36F>";
            const string S = "<color=#E6C07B>";
            const string G = "<color=#FF6B5A>";
            const string Z = "<color=#40D9FF>";
            const string A = "</color>";
            return new[]
            {
                $"{K}public void{A} abiaraziErreaktorea() {{\n  {K}if{A} (tenperatura > MUGA {G}&& !esperimentuaMartxan{A}) {{\n    protokoloZero.aktibatu();\n  }}\n"
                + $"  nukleoa.potentzia(1.4);\n}}\n{G}// ??? zergatik{A}",
                $"Exception in thread \"Kontrola\"\n{G}eclipse.ProtokoloZeroException:\n  aktibazioa blokeatuta (esperimentuaMartxan=true){A}\n"
                + "  at ErreaktoreKontrola.abiarazi(:143)\n  at Esperimentua004.run(:58)\n<color=#5E7380>03:05:12 · T = 112 %</color>",
                $"{Z}ErreaktoreKontrola{A}\n├─ - tenperatura : double\n├─ - esperimentuaMartxan : boolean\n├─ + abiarazi() : void\n└─ + protokoloZero() : void\n"
                + $"      ◇── Sentsorea [1..*]\n      ◇── {G}Esperimentua004{A} (biodatuak)",
                $"{I}-- 004: zein datu?{A}\n{K}SELECT{A} ikaslea, taupadak, garuna, ahotsa\n{K}FROM{A} biodatuak {K}WHERE{A} saioa = {S}'004'{A};\n\n"
                + $"ikaslea01 | 142 | ▲▲▲ | ✓\nikaslea07 | 168 | ▲▲▲▲ | ✓\n{S}(37 errenkada){A}",
                $"$ mvn test\n{G}[ERROR] ProtokoloZeroTest.blokeorikEz  HUTS{A}\n{G}[ERROR] ErreaktoreKontrolaTest.muga  HUTS{A}\n"
                + $"{S}Tests run: 14, Failures: 2{A}\n<color=#5E7380>(commit-a testik gabe egin zen)</color>",
                $"$ git log --oneline\n{G}7f3a9c1{A} 02:43 ikaslea07  konpondu\n{S}e1d04aa{A} 00:02 sistema    004 hedapena {G}(AGINTARITZA-ROOT){A}\n"
                + $"{S}b8f2c19{A} 18:30 ikaslea03  Javadoc: Sentsorea\n{S}52aa0f7{A} 16:05 iruzkieta  muga-testak",
                $"{I}/**\n * Protokolo Zeroa aktibatzen du muga gainditzean.\n * @param t tenperatura (%)\n * IRUZKIETA: honela idazten da Javadoc-a!\n */{A}\n"
                + $"{K}public void{A} babestu({K}double{A} t) {{ ... }}",
                $"{Z}ERREAKTOREA · MONITOREA{A}\nT nukleoa ...... {G}112 % ▲{A}\nhoztea ........ {G}0 %{A}\nenergia → 004 .. {S}73 %{A}\n"
                + $"PROTOKOLO ZEROA  {G}BLOKEATUTA{A}\n<color=#5E7380>03:05:00 · sare-isolamendua</color>",
                $"{Z}#2ag3-txata{A}\n02:31 ikaslea03: nork aldatu du Kontrola?\n02:38 ikaslea07: agindua da. ez galdetu\n02:41 ikaslea03: iruzkinik gabe??\n"
                + "02:43 ikaslea07: konpondu.\n<color=#5E7380>02:44 ikaslea07 saiotik irten da</color>",
                $"{I}# 1AG3 · Sistemak eta sareak{A}\nVLAN 40  sentsoreak   10.40.0.0/24\nVLAN 41  kontrola     10.41.0.0/24\n"
                + $"tunela   {G}agintaritza.eus:443{A}  ← ???\n{I}# ez ukitu: irakaslearen baimena{A}",
                $"{K}public class{A} Esperimentua004 {K}extends{A} Thread {{\n  {I}// TODO: baimena eskatu (?){A}\n  {K}public void{A} run() {{\n"
                + $"    {K}while{A} (martxan) {{\n      bidali(biosentsoreak.irakurri());\n    }}\n  }}\n}}",
                $"\n\n   <color=#5E7380>SAIOA BLOKEATUTA</color>\n   ikaslea07 · 2AG3\n   {G}02:44{A}\n\n   <color=#5E7380>[pasahitza]</color>",
            };
        }

        /// <summary>
        /// Arbelaren testuak arbelaren espazio lokalean (aurrealdea +Z; testua 180°). Ikuslearen ezkerra X lokal positiboa da. Bi zutabe:
        /// ezkerrean kodea, formulak eta abisua; eskuinean arkitektura, UML eta entrega. Goian, praktikaren izenburua.
        /// </summary>
        private static void ArbelaTestuakLokal(Transform arbela)
        {
            Color klera = new Color(0.9f, 0.93f, 0.9f);
            Color horia = new Color(1f, 0.92f, 0.6f);
            Color gorria = new Color(1f, 0.38f, 0.32f);
            Quaternion bira = arbela.rotation * Quaternion.Euler(0f, 180f, 0f);
            const float Z = 0.036f;
            void T(string izena, float x, float y, Vector2 tamaina, string testua, int letra, Color kolorea, TextAnchor l = TextAnchor.UpperLeft) =>
                MunduTestua(arbela, izena, arbela.TransformPoint(new Vector3(x, y, Z)), bira, tamaina, testua, letra, kolorea, l, 0.0022f);

            T("Arbela_Izenburua", 0f, 2.62f, new Vector2(5.9f, 0.3f), "2AG3 · 7. PRAKTIKA:  ERREAKTOREAREN KONTROL-SOFTWAREA (Java)", 62, new Color(0.25f, 0.85f, 1f), TextAnchor.MiddleCenter);
            // Ezkerreko zutabea (X +).
            T("Arbela_Kodea", 1.6f, 2.0f, new Vector2(2.8f, 0.78f),
                "<color=#FFB833>public void</color> abiaraziErreaktorea() {\n   <color=#FFB833>if</color> (t > MUGA)\n       protokoloZero.aktibatu();\n"
                + "   nukleoa.potentzia(1.0);\n}\n<color=#7FBF7F>/** Javadoc: zer, zergatik, nork, noiz */</color>", 48, klera);
            T("Arbela_Formulak", 1.6f, 1.22f, new Vector2(2.8f, 0.5f),
                "P(t) = P0 · e^(λt)          λ = ln2 / T½\nΔT > MUGA  ⇒  PZ.aktibatu()       Q = m·c·ΔT", 44, horia);
            T("Arbela_Abisua", 1.6f, 0.74f, new Vector2(2.8f, 0.24f), "<b>IRUZKINAK DERRIGORREZKOAK!!!</b>", 58, gorria, TextAnchor.MiddleCenter);
            // Eskuineko zutabea (X −).
            T("Arbela_Arkitektura", -1.6f, 2.14f, new Vector2(2.9f, 0.5f),
                "[SENTSOREAK] ─► [ErreaktoreKontrola] ─► [SORGAILUAK] ─► [SAREA]\n                              └─► <color=#FF6B5A>[PROTOKOLO ZEROA]</color>  nukleoa itzali",
                34, klera);
            T("Arbela_UML", -1.75f, 1.38f, new Vector2(2.4f, 0.9f),
                "<b>ErreaktoreKontrola</b>\n──────────────\n- tenperatura : double\n- esperimentuaMartxan : boolean\n──────────────\n+ abiarazi() : void\n+ protokoloZero() : void",
                34, klera);
            T("Arbela_Entrega", -1.9f, 0.74f, new Vector2(2.0f, 0.26f), "ENTREGA: 27/11 23:59   ·   1AG3-rekin: sarea (ostirala)", 32, horia);
        }
    }
}
