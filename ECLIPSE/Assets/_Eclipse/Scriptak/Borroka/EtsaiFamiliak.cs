using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>A12.3: etsai-familiak. Creep-ak bere aurrefabrikatuak ditu (MunstroTresna); hauek PF_Etsaia_Proba-ren aldaerak dira.</summary>
    public enum EtsaiFamilia
    {
        /// <summary>Zientzialari ohi infektatua: motela, irregularra, atzaparkada abisatua (parada errazagoa).</summary>
        Infektatua,
        /// <summary>Teknikari ohi infektatua: azkarra eta oldarkorra, bizitza gutxi, abisu laburra (parada zailagoa).</summary>
        Azkarra,
        /// <summary>Soldadu ustela (A12.4): astuna, armadura, zaila etetea.</summary>
        SoldaduUstela,
        /// <summary>
        /// A14.2: XANI (irakasle fikziozkoa, eraldatua; buruzagi txikia): aizkora, kolpe astun eta abisatuak (paratu daitezke).
        /// Enum-aren amaieran: aurrefabrikatuetan serializatutako balioak ez aldatzeko.
        /// </summary>
        Xani,
    }

    /// <summary>A12.3: familia baten balioak (logika hutsa; EditMode-n probatua). Denborak segundotan, abiadurak m/s-tan.</summary>
    public readonly struct EtsaiProfila
    {
        public EtsaiProfila(float bizitza, float kaltea, float jarraitu, float bilatu, float ikusDistantzia, float erasoTartea, float erasoIraupena,
            float kolpeUnea, float txundiDenbora, float txundiTartea, bool metalikoa, float katanaBiderkatzailea, float tiroBiderkatzailea)
        {
            Bizitza = bizitza;
            Kaltea = kaltea;
            Jarraitu = jarraitu;
            Bilatu = bilatu;
            IkusDistantzia = ikusDistantzia;
            ErasoTartea = erasoTartea;
            ErasoIraupena = erasoIraupena;
            KolpeUnea = kolpeUnea;
            TxundiDenbora = txundiDenbora;
            TxundiTartea = txundiTartea;
            Metalikoa = metalikoa;
            KatanaBiderkatzailea = katanaBiderkatzailea;
            TiroBiderkatzailea = tiroBiderkatzailea;
        }

        public float Bizitza { get; }
        public float Kaltea { get; }
        public float Jarraitu { get; }
        public float Bilatu { get; }
        public float IkusDistantzia { get; }
        public float ErasoTartea { get; }
        public float ErasoIraupena { get; }
        public float KolpeUnea { get; }
        public float TxundiDenbora { get; }

        /// <summary>Txundidura baten ondoren beste bat onartu arte (s): ez dago betiko txunditzerik (Ion, A12 §7).</summary>
        public float TxundiTartea { get; }

        public bool Metalikoa { get; }
        public float KatanaBiderkatzailea { get; }
        public float TiroBiderkatzailea { get; }
    }

    /// <summary>
    /// A12.4/A12.12: MunstroJarrera-ren parametroak (graduak; besoZintzilik 0..1). Lehen zazpiak A12.4-koak dira; gainerakoak (A12.12) infektatu
    /// aurreratuen asimetria eta mugimendu anormalak, 0 lehenetsita (familia berriek ez dute aldaketarik).
    /// </summary>
    public readonly struct JarreraDatuak
    {
        public JarreraDatuak(float makurdura, float lepoa, float burua, float sorbaldak, float arnasa, float kolpeAngelua, float tirabira,
            float buruOkerra = 0f, float bizkarAlboa = 0f, float sorbaldaAsimetria = 0f, float besoZintzilik = 0f, bool besoEzkerra = true,
            float dardara = 0f, float buruKolpea = 0f, float herrena = 0f, float besoTirabira = 0f)
        {
            Makurdura = makurdura;
            Lepoa = lepoa;
            Burua = burua;
            Sorbaldak = sorbaldak;
            Arnasa = arnasa;
            KolpeAngelua = kolpeAngelua;
            Tirabira = tirabira;
            BuruOkerra = buruOkerra;
            BizkarAlboa = bizkarAlboa;
            SorbaldaAsimetria = sorbaldaAsimetria;
            BesoZintzilik = Mathf.Clamp01(besoZintzilik);
            BesoEzkerra = besoEzkerra;
            Dardara = dardara;
            BuruKolpea = buruKolpea;
            Herrena = herrena;
            BesoTirabira = besoTirabira;
        }

        public float Makurdura { get; }
        public float Lepoa { get; }
        public float Burua { get; }
        public float Sorbaldak { get; }
        public float Arnasa { get; }
        public float KolpeAngelua { get; }
        public float Tirabira { get; }

        /// <summary>Burua alboz okertuta (positiboa: eskuin-sorbaldarantz).</summary>
        public float BuruOkerra { get; }

        /// <summary>Bizkarrezurra alboz (eskoliosia; positiboa: eskuinerantz).</summary>
        public float BizkarAlboa { get; }

        /// <summary>Sorbalden asimetria (positiboa: eskuina gora eta ezkerra behera).</summary>
        public float SorbaldaAsimetria { get; }

        /// <summary>Beso bat zintzilik (0: animazioa; 1: erabat zintzilik).</summary>
        public float BesoZintzilik { get; }

        public bool BesoEzkerra { get; }

        /// <summary>Dardara txandakakoa (gradu, 8–12 Hz).</summary>
        public float Dardara { get; }

        /// <summary>Buru-kolpe bat-batekoak (gradu, alborantz begiratu eta eutsi).</summary>
        public float BuruKolpea { get; }

        /// <summary>Herrena ibiltzean (gradu, aldaka eta bizkarra pauso bakoitzean).</summary>
        public float Herrena { get; }

        /// <summary>Beso-tirabirak (gradu, bat-batekoak).</summary>
        public float BesoTirabira { get; }

        /// <summary>Jarrera asimetrikoa edo mugimendu anormalekin (A12.12).</summary>
        public bool Anormala => BuruOkerra != 0f || BizkarAlboa != 0f || SorbaldaAsimetria != 0f || BesoZintzilik > 0f || Dardara > 0f
                                || BuruKolpea > 0f || Herrena > 0f || BesoTirabira > 0f;
    }

    /// <summary>
    /// A12.3: familien profilak eta itxurak. Balioen arrazoiak:
    /// - Infektatua: Zombie_Walk-en abiadura naturala ≈ 1,1 m/s (oin-ibilbidetik neurtua) → jarraitu 1,9 (zuzenduta); Zombie_Scratch-en kolpe nagusia
    ///   n 0,33-an (0,6 s, abiadura 1) → KolpeUnea 0,6: abisu luzea, parada errazagoa. Haragi biguna: katana ×1,2.
    /// - Azkarra: korrika (Jog 4,59 m/s) → jarraitu 5,2; Zombie_Scratch abiadura 2 → KolpeUnea 0,3 (paradaren leihoa 0,2 s: erreakzio azkarra).
    ///   Bizitza 60: bi kolpe arinetan hiltzen da. Katana ×1,3.
    /// - Bi familietan TxundiTartea &gt; 0: konbo batek ez du betiko geldiarazten.
    /// </summary>
    public static class EtsaiFamiliak
    {
        public static EtsaiProfila Profila(EtsaiFamilia f) => f switch
        {
            EtsaiFamilia.Infektatua => new EtsaiProfila(110f, 18f, 1.9f, 1.1f, 14f, 1.6f, 1.35f, 0.6f, 0.6f, 1.2f, false, 1.2f, 1f),
            EtsaiFamilia.Azkarra => new EtsaiProfila(60f, 12f, 5.2f, 2.6f, 20f, 1.5f, 0.78f, 0.3f, 0.45f, 1.0f, false, 1.3f, 1f),
            EtsaiFamilia.SoldaduUstela => new EtsaiProfila(240f, 30f, 2.6f, 1.6f, 18f, 1.8f, 1.5f, 0.55f, 0.35f, 3.0f, true, 0.7f, 1.5f),
            // A14.2: XANI: Sword_Attack 0,72 abiaduran → aizkora-beherakoa n 0,30-ean = 0,64 s (aizkora goian ikusten da: paratzeko denbora);
            // 650 bizitza (irakaslea 360, nagusia 2200), 20 kalte (5 kolpe jasan daitezke), irismena 2,0 m.
            // A14.2: XANI-ren jarrera makurrean burua da kolpe-puntutik hurbilen (×2 katanarekin, infektatuetan bezala); katana ×0,6-rekin
            // parada + kontraerasoaren katea ez da bi ziklotan amaitzen (QA bota: ~3 ziklo perfektu). Tiroak bere horretan (EMP 25, fusila 13).
            EtsaiFamilia.Xani => new EtsaiProfila(650f, 20f, 2.3f, 1.4f, 18f, 2.0f, 1.35f, 0.64f, 0.6f, 2.5f, false, 0.6f, 1f),
            _ => new EtsaiProfila(100f, 20f, 4.2f, 2.2f, 18f, 1.6f, 1.1f, 0.45f, 0.5f, 0f, false, 1f, 1f),
        };

        /// <summary>Familiaren itxurak (Resources/Pertsonaiak/PF_RB_&lt;...&gt;): instantzia bakoitzak bat, txandaka.</summary>
        public static string[] Itxurak(EtsaiFamilia f) => f switch
        {
            // A12.11: instalazioko langileen bertsio hondatuak (biolaborategia, mantentzea).
            EtsaiFamilia.Infektatua => new[] { "Medical_Male_04_Infektatua", "Medical_Male_02_Infektatua", "Construction_Male_01_Infektatua" },
            EtsaiFamilia.Azkarra => new[] { "Medical_Female_03_Infektatua" },
            EtsaiFamilia.Xani => new[] { "Xani_Infektatua" },
            _ => new string[0],
        };

        /// <summary>
        /// A12.12: familiaren itxurak etaparen arabera. Berriak: A12.3-koak (aldatu gabe). Aurreratuak: langile berak (nortasuna mantenduta)
        /// infekzio aurreratuan: malla deformatua (hazkin asimetrikoak), arropa urratua eta haragia agerian, esperimentuaren inplanteak eta
        /// hezur-arantzak (RocketboxTresna, Testurak_Aurreratua/deformazioa.json). Jokabidea (profila) berdina: aldaketa bisuala eta mugimenduarena.
        /// </summary>
        public static string[] Itxurak(EtsaiFamilia f, bool aurreratua) => !aurreratua ? Itxurak(f) : f switch
        {
            EtsaiFamilia.Infektatua => new[] { "Medical_Male_02_Aurreratua", "Medical_Male_04_Aurreratua" },
            EtsaiFamilia.Azkarra => new[] { "Medical_Female_03_Aurreratua" },
            _ => Itxurak(f),
        };

        /// <summary>
        /// A12.4–A12.12: jarrera (MunstroJarrera). Berriak: A12.4-ko balioak, aldatu gabe. Aurreratuak (itxuraren arabera, asimetria
        /// koherentea gorputzarekin):
        /// - Medical_Male_02 (eskuineko trapezioan tumorea): eskuin-sorbalda gora, burua ezkerrera okertuta, ezkerreko beso argala zintzilik.
        /// - Medical_Male_04 (ezkerreko beso puztua, eskuin-belaunean zauria): ezker-sorbalda behera, beso astuna zintzilik, herren.
        /// - Medical_Female_03 (azkarra, eskuineko eskuan atzaparrak): burua eskuinera, eskuineko besoa luze eta zintzilik erdizka, dardara bizia.
        /// Guztietan: dardara txandakakoa, buru-kolpe bat-batekoak eta beso-tirabirak (mugimendu anormalak).
        /// </summary>
        public static JarreraDatuak Jarrera(EtsaiFamilia f, bool aurreratua, string itxura)
        {
            if (aurreratua)
            {
                switch (itxura)
                {
                    case "Medical_Male_02_Aurreratua":
                        return new JarreraDatuak(18f, 14f, -16f, 8f, 4.5f, 22f, 7f, buruOkerra: -19f, bizkarAlboa: -7f, sorbaldaAsimetria: 12f,
                            besoZintzilik: 0.65f, besoEzkerra: true, dardara: 1.3f, buruKolpea: 28f, besoTirabira: 12f);
                    case "Medical_Male_04_Aurreratua":
                        return new JarreraDatuak(16f, 12f, -14f, 6f, 4f, 22f, 5f, buruOkerra: 15f, bizkarAlboa: -8f, sorbaldaAsimetria: 10f,
                            besoZintzilik: 0.75f, besoEzkerra: true, dardara: 1.0f, buruKolpea: 20f, herrena: 8f, besoTirabira: 9f);
                    case "Medical_Female_03_Aurreratua":
                        return new JarreraDatuak(26f, 14f, -34f, 12f, 4f, 16f, 8f, buruOkerra: 21f, bizkarAlboa: 6f, sorbaldaAsimetria: -7f,
                            besoZintzilik: 0.35f, besoEzkerra: false, dardara: 1.6f, buruKolpea: 35f, besoTirabira: 14f);
                }

                if (f == EtsaiFamilia.Infektatua || f == EtsaiFamilia.Azkarra)
                {
                    return new JarreraDatuak(18f, 13f, -20f, 8f, 4f, 20f, 6f, buruOkerra: 12f, sorbaldaAsimetria: 6f, besoZintzilik: 0.4f,
                        dardara: 1.2f, buruKolpea: 24f, besoTirabira: 10f);
                }
            }

            return f switch
            {
                EtsaiFamilia.Infektatua => new JarreraDatuak(14f, 12f, -18f, 6f, 3.5f, 20f, 0f),
                EtsaiFamilia.Azkarra => new JarreraDatuak(20f, 12f, -30f, 10f, 4f, 16f, 0f),
                _ => new JarreraDatuak(6f, 6f, 0f, 4f, 1.2f, 7f, 10f),
            };
        }

        /// <summary>A12.3/A12.12: ahotsen tonu-tartea (pitch min, max). Aurreratuak baxuagoak (eztarri deformatua), soinu-fitxategi berberekin.</summary>
        public static (float Min, float Max) Tonua(EtsaiFamilia f, bool aurreratua) => f switch
        {
            EtsaiFamilia.Azkarra => aurreratua ? (0.92f, 1.06f) : (1.0f, 1.15f),
            EtsaiFamilia.SoldaduUstela => (0.9f, 1.0f),
            _ => aurreratua ? (0.76f, 0.9f) : (0.86f, 1.0f),
        };

        /// <summary>
        /// A12.4: Rocketbox ez den itxura (Resources-eko aurrefabrikatua, Animator-a ume batean): soldadu ustela = soldadu aliatuen eredu bera
        /// (estetika militar futurista koherentea), materialak itsu-itsuan ustelduta (Asset Store, EULA: ez da ikusten; Ion-ek baloratzen du).
        /// </summary>
        public static string ItxuraAurrefab(EtsaiFamilia f) => f == EtsaiFamilia.SoldaduUstela ? "Npc/PF_Npc_Soldadua" : null;

        /// <summary>Animator Controller-a (Resources), EtsaiFamiliaTresna-k eraikia.</summary>
        public static string Animatzailea(EtsaiFamilia f) => f switch
        {
            EtsaiFamilia.Infektatua => "Borroka/AC_Etsaia_Infektatua",
            EtsaiFamilia.Azkarra => "Borroka/AC_Etsaia_Azkarra",
            EtsaiFamilia.SoldaduUstela => "Borroka/AC_Etsaia_SoldaduUstela",
            EtsaiFamilia.Xani => "Borroka/AC_Etsaia_Xani",
            _ => null,
        };

        /// <summary>Soinuen karpeta (Resources/Audioa/A12/&lt;...&gt;/{Orroa,Erasoa,Mina,Heriotza}_n).</summary>
        public static string SoinuKarpeta(EtsaiFamilia f) => f switch
        {
            EtsaiFamilia.Infektatua => "Audioa/A12/Infektatua/",
            EtsaiFamilia.Azkarra => "Audioa/A12/Azkarra/",
            EtsaiFamilia.SoldaduUstela => "Audioa/A12/Ustela/",
            EtsaiFamilia.Xani => "Audioa/A12/Infektatua/",
            _ => null,
        };
    }
}
