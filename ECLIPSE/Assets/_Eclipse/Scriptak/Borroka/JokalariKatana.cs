using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Eclipse.Proba;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>
    /// A11: katana, jokalariaren 3. arma (JokalariArma-k gidatzen du: sarrera eta arma-aldaketa).
    /// - Zorroa (PF_Saya) bizkarrean, bularreko hezurrari jarraituz (diagonalean: heldulekua eskuineko sorbaldaren gainean).
    /// - Ateratzea: eskuineko eskua IK-z heldulekura (lehen erdia), katana eskura, eta besoa prest-jarrerara. Gordetzea: alderantziz.
    /// - Erasoak <see cref="KatanaLogika"/>-k erabakitzen ditu; animazioak "KatanaErasoa" geruzan CrossFade bidez.
    /// - Kolpeak fase aktiboan: arku-proba (KatanaLogika.ArkuanDago) eta ikusmen-lerroa; KalteZonaKolisioa → IKalteHartzailea.
    ///   Helburu bakoitza behin eraso bakoitzean. Hormaren kontra: metal-soinua.
    /// Poseen doikuntzak (EskuLekua, EskuBira, Saya*) estatikoak dira Play-n Pipeline bidez doitzeko; balioak kapturekin finkatuak.
    /// </summary>
    public sealed class JokalariKatana : MonoBehaviour, IJokalariDefentsa
    {
        private const string Marka = "ECL_KATANA";
        public const string KatanaBidea = "Borroka/PF_Katana";
        public const string SayaBidea = "Borroka/PF_Saya";

        // ---------- Doikuntzak (m eta graduak) ----------
        /// <summary>Katanaren erroa (heldulekua) eskuaren hezurrarekiko, lokala.</summary>
        public static Vector3 EskuLekua = new Vector3(0f, 0.08f, 0.02f);

        /// <summary>Katanaren biraketa eskuaren hezurrarekiko (Euler, lokala). Kalibratua (EskuaKalibratu, 27/11): besoa zintzilik, pala aurrera eta 30° behera.</summary>
        public static Vector3 EskuBira = new Vector3(325.3f, 83.9f, 345f);

        /// <summary>Zorroaren euskarria bularretik (erroaren ardatzetan: eskuina, gora, aurrera).</summary>
        public static Vector3 SayaLekua = new Vector3(0.04f, 0.05f, -0.2f);

        /// <summary>Zorroaren norabidea (puntarantz) erroaren ardatzetan: behera eta ezkerrera.</summary>
        public static Vector3 SayaNorabidea = new Vector3(-0.5f, -0.86f, 0f);

        /// <summary>
        /// A11: erasoetan gorputzaren biraketaren zenbat konpentsatzen den (JokalariBisuala.GorputzKonpentsazioa), egoera bakoitzeko
        /// (ErasoEgoerak). UAL1 Sword_Attack: 0,6 (pala aurrealdetik pasatzen da: −105°..−24°). UAL2: 0 (biraketa posetik kanpo inportatuta).
        /// </summary>
        public const float Ual1Konpentsazioa = 0.6f;

        public KatanaLogika Logika { get; } = new KatanaLogika();

        /// <summary>A12.1: blokeoa, parada eta kontraerasoaren leihoa.</summary>
        public KatanaDefentsaLogika Defentsa { get; } = new KatanaDefentsaLogika();

        /// <summary>A12.1: parada baten ondoren kontraerasoa egin daiteke (HUD-erako).</summary>
        public bool KontraEskuragarri => Defentsa.KontraEskuragarri(Time.time);

        /// <summary>
        /// A12.1: blokeoko goarda: palaren norabidea gorputzaren ardatzetan (eskuina, gora, aurrera): diagonalean bularraren aurretik,
        /// punta gora eta ezkerrera (Sword_Block-en goarda horizontala gerrian zegoen: ez zuen gorputza estaltzen).
        /// </summary>
        public static Vector3 BlokeoPala = new Vector3(-0.62f, 0.68f, 0.38f);

        /// <summary>A12.1: blokeoan eskuineko eskuaren helburua (IK) bularretik (erroaren ardatzetan: eskuina, gora, aurrera).</summary>
        public static Vector3 BlokeoEskua = new Vector3(0.14f, -0.12f, 0.34f);

        /// <summary>A12.1: blokeoaren pisua (0..1): IK-a eta palaren biraketa.</summary>
        public float BlokeoPisua => _blokeoPisua;

        /// <summary>Probetarako: azken defentsa-emaitza eta unea.</summary>
        public DefentsaEmaitza AzkenDefentsa { get; private set; }

        public int Kontraerasoak { get; private set; }

        /// <summary>Katana eskuan dago (edo eskurantz/zorrorantz doa).</summary>
        public bool Eskuan => _eskuan > 0.5f;

        /// <summary>Emandako kolpe guztiak (probetarako).</summary>
        public int Kolpeak { get; private set; }

        /// <summary>Hormaren kontrako kolpeak (probetarako).</summary>
        public int HormaKolpeak { get; private set; }

        public KatanaBisuala Katana => _katana;

        public Transform Saya => _saya;

        /// <summary>Kolpe bat eman da: hartzailea, kaltea eta zona.</summary>
        public event Action<IKalteHartzailea, float, KalteZona> KolpeaEmanda;

        private JokalariArma _arma;
        private EsploratzaileKontrola _kontrola;
        private Animator _an;
        private Transform _eskua;
        private Transform _bularra;
        private KatanaBisuala _katana;
        private Transform _saya;
        private Transform _katanaPunta;
        private float _palaAngeluaAurrekoa = float.NaN;
        private bool _geldialdia;
        private float _geldialdiAmaiera;
        private Transform _sayaGordeta;
        private int _geruzaKatana = -1;
        private int _geruzaErasoa = -1;
        private int _geruzaArma = -1;
        private float _blokeoPisua;
        private float _defentsaAnimAmaiera;
        private DefentsaEgoera _aurrekoDefentsa = DefentsaEgoera.Ez;
        private float _katanaPisua;
        private float _erasoPisua;
        private float _eskuan;
        private float _ateraHasiera = -10f;
        private bool _ateratzen;
        private bool _hormaJota;
        private KatanaEgoera _aurrekoEgoera = KatanaEgoera.Gordeta;
        private Vector3 _erasoNorabidea = Vector3.forward;
        private Vector3 _sayaLokala;
        private Quaternion _sayaBiraLokala = Quaternion.identity;
        private bool _sayaKalibratuta;
        private readonly HashSet<IKalteHartzailea> _ikusitakoak = new HashSet<IKalteHartzailea>();
        private readonly Collider[] _kolisioak = new Collider[48];
        private readonly Dictionary<IKalteHartzailea, (KalteZonaKolisioa Zona, Vector3 Puntua, float Dist)> _hautagaiak =
            new Dictionary<IKalteHartzailea, (KalteZonaKolisioa Zona, Vector3 Puntua, float Dist)>();

        /// <summary>Katana gehitu jokalariari (JokalariArma-k deitzen du). Null: aurrefabrikatuak falta dira.</summary>
        public static JokalariKatana Gehitu(JokalariArma arma, EsploratzaileKontrola kontrola, Animator an)
        {
            GameObject katanaAurrefab = Resources.Load<GameObject>(KatanaBidea);
            GameObject sayaAurrefab = Resources.Load<GameObject>(SayaBidea);
            if (katanaAurrefab == null || sayaAurrefab == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA Ez daude Resources/{KatanaBidea} edo {SayaBidea}: katanarik gabe (exekutatu ECLIPSE/Borroka/Katana: aplikatu).");
                return null;
            }

            var k = kontrola.gameObject.AddComponent<JokalariKatana>();
            k._arma = arma;
            k._kontrola = kontrola;
            k._an = an;
            k._eskua = an != null ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            k._bularra = an != null ? an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest) : null;
            k._saya = Instantiate(sayaAurrefab).transform;
            k._saya.name = "Saya_Jokalaria";
            k._sayaGordeta = k._saya.Find("KatanaGordeta");
            k._katana = Instantiate(katanaAurrefab).GetComponent<KatanaBisuala>();
            k._katana.name = "Katana_Jokalaria";
            k._katana.Bolumena = Jokoa.JokoAukerak.Efektuak;
            k._katanaPunta = k._katana.transform.Find("Punta");
            // A11 (kapa-proba, 27/11): zorroa eta katana bisualaren umeak, jokalariaren geruzan, JokalariBisuala-k gorputzarekin batera
            // ezkutatu ditzan (lehen pertsona, kamera hurbil). Posizioa LateUpdate-n ezartzen da (munduan); arrastoa erroan geratzen da.
            Jokalaria.JokalariBisuala bisuala = kontrola.Bisuala;
            if (bisuala != null)
            {
                foreach (Transform t in new[] { k._saya, k._katana.transform })
                {
                    t.SetParent(bisuala.transform, false);
                    foreach (Transform u in t.GetComponentsInChildren<Transform>(true))
                    {
                        u.gameObject.layer = kontrola.gameObject.layer;
                    }
                }

                bisuala.ErrendatzaileakEguneratu();
            }

            if (an != null)
            {
                k._geruzaKatana = an.GetLayerIndex("Katana");
                k._geruzaErasoa = an.GetLayerIndex("KatanaErasoa");
                k._geruzaArma = an.GetLayerIndex("Arma");
            }

            JokalariBizitza bizitza = kontrola.GetComponent<JokalariBizitza>();
            if (bizitza != null)
            {
                bizitza.Defentsa = k;
            }

            k.Logika.ErasoaHasi += k.ErasoaHasi;
            k.Logika.AktiboaHasi += k.AktiboaHasi;
            k.Logika.AktiboaAmaitu += k.AktiboaAmaitu;
            Debug.Log($"{Marka}_OK katana prest: geruzak {k._geruzaKatana}/{k._geruzaErasoa}, eskua {k._eskua != null}, bularra {k._bularra != null}");
            return k;
        }

        private void OnDestroy()
        {
            if (_katana != null)
            {
                Destroy(_katana.gameObject);
            }

            if (_saya != null)
            {
                Destroy(_saya.gameObject);
            }
        }

        /// <summary>Atera (arma-aldaketa katanara).</summary>
        public bool Atera()
        {
            if (!Logika.Atera(Time.time))
            {
                return false;
            }

            _ateraHasiera = Time.time;
            _ateratzen = true;
            return true;
        }

        /// <summary>Gorde (beste arma batera aldatzean): katana berehala zorrora itzultzen da (0,25 s).</summary>
        public bool Gorde()
        {
            bool gordeta = Logika.Gorde(Time.time);
            Defentsa.Berrezarri();
            if (gordeta)
            {
                _katana.Gorde();
                _katana.KargaEzarri(0f);
                _katana.ArrastoaEzarri(false);
                _ateratzen = false;
                CrossFade("Hutsa", 0.1f);
            }

            return gordeta;
        }

        /// <summary>Heriotza edo berpiztea: gordeta, gertaerarik gabe.</summary>
        public void Berrezarri()
        {
            Logika.Berrezarri();
            Defentsa.Berrezarri();
            _blokeoPisua = 0f;
            _aurrekoDefentsa = DefentsaEgoera.Ez;
            _katana.KargaEzarri(0f);
            _katana.ArrastoaEzarri(false);
            _ateratzen = false;
            _eskuan = 0f;
            _aurrekoEgoera = KatanaEgoera.Gordeta;
        }

        /// <summary>Fotograma bakoitzean (JokalariArma-tik): botoiaren egoera. Katana aktiboa ez denean, false guztiak.</summary>
        public void Eguneratu(bool sakatu, bool eutsi, bool askatu, bool blokeoa = false)
        {
            float t = Time.time;
            // A12.1: defentsa lehenik. Blokeoa hastean karga edo berreskuratzea eteten da.
            bool lehenBlokeatzen = Defentsa.Blokeatzen;
            Defentsa.Eguneratu(t, blokeoa, Logika.BlokeatuDaiteke);
            if (!lehenBlokeatzen && Defentsa.Blokeatzen && !Logika.Eten(t))
            {
                Defentsa.Utzi();
            }

            if (sakatu && Defentsa.KontraEskuragarri(t) && Logika.Egoera == KatanaEgoera.Prest)
            {
                // Parada ondoren: kontraerasoa (eraso arinaren ordez).
                Defentsa.KontraErabili();
                if (Logika.KontraerasoaAbiatu(t))
                {
                    Kontraerasoak++;
                    Debug.Log($"{Marka}_KONTRAERASOA");
                }

                sakatu = false;
                eutsi = false;
            }
            else if (Defentsa.Egoera == DefentsaEgoera.Apurtuta || Defentsa.Egoera == DefentsaEgoera.Kolpatuta)
            {
                // Goarda hautsita edo kolpearen berreskuratzean: ezin da erasotu.
                sakatu = eutsi = false;
                askatu = false;
            }
            else if (Defentsa.Blokeatzen)
            {
                if (sakatu)
                {
                    // Blokeotik erasora: goarda jaitsi.
                    Defentsa.Utzi();
                }
                else
                {
                    eutsi = false;
                    askatu = false;
                }
            }

            Logika.Eguneratu(t, sakatu, eutsi, askatu);
            DefentsaAnimazioa();
            KatanaEgoera egoera = Logika.Egoera;
            if (egoera == KatanaEgoera.Kargatzen && _aurrekoEgoera != KatanaEgoera.Kargatzen)
            {
                UnekoEgoera = "Karga";
                CrossFade("Karga", 0.1f, Hasiera("Karga"));
                ErasoNorabideaFinkatu();
            }

            if (egoera != KatanaEgoera.Kargatzen && _aurrekoEgoera == KatanaEgoera.Kargatzen && egoera != KatanaEgoera.Erasotzen)
            {
                CrossFade("Hutsa", 0.15f);
            }

            _aurrekoEgoera = egoera;
            _katana.KargaEzarri(egoera == KatanaEgoera.Kargatzen ? Mathf.Max(0.05f, Logika.Karga) : 0f);

            // Mugimendua: erasoan motelago, fase aktiboan aurrerapen txiki bat (urratsa).
            if (_kontrola != null)
            {
                _kontrola.AbiaduraBiderkatzailea = Mathf.Min(Logika.MugimenduBiderkatzailea, Defentsa.MugimenduBiderkatzailea);
                float aurrerapena = Logika.AurrerapenAbiadura;
                if (aurrerapena > 0f)
                {
                    _kontrola.KanpoMugimendua(_erasoNorabidea * (aurrerapena * Time.deltaTime));
                }
            }

            if (Logika.Egoera == KatanaEgoera.Erasotzen && Logika.Fasea == ErasoFasea.Aktiboa)
            {
                KolpeakBilatu();
            }

            PisuakEguneratu();
        }

        /// <summary>
        /// Eraso-egoerak (iturri bakarra: JokalariBisualTresna-k Animator-eko "KatanaErasoa" geruza hemendik eraikitzen du): klipa, abiadura,
        /// hasiera normalizatua, gorputz-konpentsazioa eta gorputzaren biraketa finkoa (°, bisuala helburuarekiko). KatanaLogika-ren denborak ez
        /// dira aldatzen: abiadura = palaren ekortzea fase aktiboan sartzeko; hasiera = ekortzearen hasiera − prestaketa × abiadura / klipa.
        /// - A11.10 (28/11), UAL2 (Sword_* biraketa posetik kanpo: gorputza aurrera, konpentsaziorik gabe). A11Ual2Klipak-ekin laginduta
        ///   (angelua helburuarekiko, altuera, puntaren irismena r):
        ///   · Arina1 = Sword_Regular_B, n 0,38–0,56: −77°→85° horizontala, aurrea r 1,62 m eta 0,75 m-ko altueran; eskuinean goian amaitzen da.
        ///   · Arina2 = Sword_Regular_A, n 0,46–0,66: 129°→24° gorantz; irismen handiena (1,43 m) 41–48°-an → gorputza −40° biratuta, tajuak
        ///     aurrea gerri-bular altueran gurutza dezan. Beheko eskuinetik hasten da (Arina1 eskuinean amaitzen da).
        ///   · Arina3 = Sword_Dash, n 0,18–0,23: −56°→91° horizontal baxua, aurrea r 1,56 m, 0,89 m; jarrera baxuan amaitzen da (oinak lurrean).
        ///   Baztertuak (kapturak): Sword_Regular_C eta Sword_Heavy_Combo-ren amaierak (jokalaria lurrean etzanda), 3. kolpea (aurrea goian, gertu).
        /// - Karga eta Astuna: UAL1 Sword_Attack (A11, frogatuta: beherakoa n 0,26–0,335).
        /// - "U1_": A11-ko lehen bertsioa (UAL1, klip bakarra), A/B konparaziorako (JokoAukerak.KatanaUal2 = false).
        /// </summary>
        public static readonly (string Egoera, string Klipa, float Abiadura, float Hasiera, float Konpentsazioa, float Biraketa)[] ErasoEgoerak =
        {
            ("Arina1", "Sword_Regular_B", 0.80f, 0.14f, 0f, 0f),
            ("Arina2", "Sword_Regular_A", 0.72f, 0.26f, 0f, -40f),
            ("Arina3", "Sword_Dash", 0.60f, 0.10f, 0f, 0f),
            ("Astuna", "Sword_Attack", 0.605f, 0.2008f, Ual1Konpentsazioa, 0f),
            ("Karga", "Sword_Attack", 0.08f, 0.15f, Ual1Konpentsazioa, 0f),
            ("U1_Arina1", "Sword_Attack", 0.82f, 0.174f, Ual1Konpentsazioa, 0f),
            ("U1_Arina2", "Sword_Attack", 0.89f, 0.46f, Ual1Konpentsazioa, 0f),
            ("U1_Arina3", "Sword_Attack", 0.72f, 0.1615f, Ual1Konpentsazioa, 0f),
            // A12.1: defentsa. Blokeoa = Sword_Block-en goarda (n 0,24–0,40 egonkorra; abiadura 0,01: ia geldirik, DefentsaAnimazioa-k berritzen du);
            // BlokeoKolpea = goardara itzultzea kolpearen ondoren; Parada = hasierako ekortze azkarra (n 0,03–0,08, 15,9 m/s);
            // Apurtuta = UAL2 Idle_Shield_Break (atzera kulunkatu eta berreskuratu); Kontra = Sword_Heavy_Combo-ren goranzko tajua (n 0,19→).
            ("Blokeoa", "Sword_Block", 0.01f, 0.30f, 0f, 0f),
            ("BlokeoKolpea", "Sword_Block", 1.0f, 0.12f, 0f, 0f),
            ("Parada", "Sword_Block", 1.5f, 0.0f, 0f, 0f),
            ("Apurtuta", "Idle_Shield_Break", 1.0f, 0.0f, 0f, 0f),
            ("Kontra", "Sword_Heavy_Combo", 1.3f, 0.19f, 0f, 0f),
        };

        private static int Indizea(string egoera) => Array.FindIndex(ErasoEgoerak, e => e.Egoera == egoera);

        /// <summary>Eraso-egoeraren abiadura (1 ezezaguna bada).</summary>
        public static float Abiadura(string egoera)
        {
            int i = Indizea(egoera);
            return i >= 0 ? ErasoEgoerak[i].Abiadura : 1f;
        }

        /// <summary>Eraso-egoeraren klipa (null ezezaguna bada).</summary>
        public static string Klipa(string egoera)
        {
            int i = Indizea(egoera);
            return i >= 0 ? ErasoEgoerak[i].Klipa : null;
        }

        /// <summary>Eraso-egoeraren gorputz-konpentsazioa (0 ezezaguna bada).</summary>
        public static float Konpentsazioa(string egoera)
        {
            int i = Indizea(egoera);
            return i >= 0 ? ErasoEgoerak[i].Konpentsazioa : 0f;
        }

        private static float Hasiera(string egoera)
        {
            int i = Indizea(egoera);
            return i >= 0 ? ErasoEgoerak[i].Hasiera : 0f;
        }

        /// <summary>Eraso-egoeraren gorputz-biraketa finkoa (°; 0 ezezaguna bada).</summary>
        public static float Biraketa(string egoera)
        {
            int i = Indizea(egoera);
            return i >= 0 ? ErasoEgoerak[i].Biraketa : 0f;
        }

        // ---------- A12.1: defentsa ----------

        private const string SoinuKarpeta = "Audioa/A12/Katana/";
        private const string KontraTxistua = SoinuKarpeta + "Katana_Kontra_Txistua";

        /// <summary>
        /// A12.1: eraso bat ebatzi (JokalariBizitza-k deitzen du kaltea aplikatu aurretik). Katana aktibo eta blokeatzen badago bakarrik.
        /// Angelua: jokalariaren aurrea (kameraren yaw-a: blokeatzean gorputza hara biratzen da) eta erasotzailearen norabidea.
        /// </summary>
        public DefentsaEmaitza Ebatzi(in KalteInfo kaltea, bool gorputzKolpea, bool metalikoa, out float biderkatzailea)
        {
            biderkatzailea = 1f;
            if (_arma == null || _arma.Aktiboa != ArmaMota.Katana || _eskuan < 0.5f)
            {
                return DefentsaEmaitza.Ezer;
            }

            Vector3 aurrea = _kontrola != null ? _kontrola.transform.forward : transform.forward;
            Vector3 erasotzailea = -kaltea.Norabidea;
            aurrea.y = 0f;
            erasotzailea.y = 0f;
            float angelua = erasotzailea.sqrMagnitude > 1e-6f && aurrea.sqrMagnitude > 1e-6f ? Vector3.Angle(aurrea, erasotzailea) : 0f;
            float t = Time.time;
            DefentsaEmaitza emaitza = Defentsa.Ebatzi(t, kaltea.Kopurua, angelua, gorputzKolpea, out biderkatzailea);
            AzkenDefentsa = emaitza;
            if (emaitza == DefentsaEmaitza.Ezer)
            {
                return emaitza;
            }

            // Talka-puntua: palaren erdia (erasotzailearen alderantz begira).
            Vector3 heldu = _katana.transform.position;
            Vector3 talka = _katanaPunta != null ? Vector3.Lerp(heldu, _katanaPunta.position, 0.45f) : heldu;
            Vector3 norabidea = (erasotzailea.normalized + Vector3.up * 0.3f).normalized;
            switch (emaitza)
            {
                case DefentsaEmaitza.Parada:
                    CrossFade("Parada", 0.04f, Hasiera("Parada"));
                    _defentsaAnimAmaiera = t + 0.28f;
                    _katana.DefentsaSoinua(SoinuKarpeta + $"Katana_Parada_{UnityEngine.Random.Range(1, 3)}", 1f, UnityEngine.Random.Range(1.0f, 1.04f));
                    _katana.Txinpartak(talka, norabidea, 34, new Color(0.75f, 0.95f, 1f, 1f), 1.4f);
                    _kontrola?.Dardara(0.06f, 0.18f);
                    _arma?.ParadaHud();
                    Geldialdia(0.09f);
                    Debug.Log($"{Marka}_PARADA angelua {angelua:0}° blokeoa {t - Defentsa.BlokeoHasiera:0.000} s lehenago");
                    break;
                case DefentsaEmaitza.Blokeatua:
                    CrossFade("BlokeoKolpea", 0.05f, Hasiera("BlokeoKolpea"));
                    _defentsaAnimAmaiera = t + 0.22f;
                    _katana.DefentsaSoinua(metalikoa ? SoinuKarpeta + $"Katana_Blokeoa_Metala_{UnityEngine.Random.Range(1, 4)}"
                        : SoinuKarpeta + $"Katana_Blokeoa_Organikoa_{UnityEngine.Random.Range(1, 3)}", 0.9f, UnityEngine.Random.Range(0.95f, 1.05f));
                    _katana.Txinpartak(talka, norabidea, metalikoa ? 14 : 6, new Color(1f, 0.75f, 0.4f, 1f));
                    _kontrola?.Dardara(0.035f, 0.14f);
                    Geldialdia(0.04f);
                    break;
                case DefentsaEmaitza.Apurtua:
                    CrossFade("Apurtuta", 0.06f, Hasiera("Apurtuta"));
                    _defentsaAnimAmaiera = t + KatanaDefentsaLogika.ApurtutaDenbora;
                    _katana.DefentsaSoinua(SoinuKarpeta + "Katana_Apurtuta", 1f, UnityEngine.Random.Range(0.96f, 1.02f));
                    _katana.Txinpartak(talka, norabidea, 20, new Color(1f, 0.6f, 0.3f, 1f));
                    _kontrola?.Dardara(0.08f, 0.3f);
                    Debug.Log($"{Marka}_GOARDA_HAUTSITA");
                    break;
            }

            return emaitza;
        }

        /// <summary>Jokalariaren animazioaren geldialdi laburra (inpaktua; denbora-eskala ez da ukitzen).</summary>
        private void Geldialdia(float iraupena)
        {
            if (_an != null)
            {
                _an.speed = 0f;
                _geldialdiAmaiera = Time.time + iraupena;
                _geldialdia = true;
            }
        }

        /// <summary>Blokeoaren animazioa: goarda hastean eta kolpe/parada baten ondoren goardara itzultzean; ia geldirik dagoen egoera berritu.</summary>
        private void DefentsaAnimazioa()
        {
            DefentsaEgoera egoera = Defentsa.Egoera;
            float t = Time.time;
            if (egoera == DefentsaEgoera.Blokeatzen && t >= _defentsaAnimAmaiera && _an != null && _geruzaErasoa >= 0)
            {
                AnimatorStateInfo info = _an.GetCurrentAnimatorStateInfo(_geruzaErasoa);
                bool goardan = info.IsName("Blokeoa") && info.normalizedTime < 0.38f;
                if (!goardan && !_an.IsInTransition(_geruzaErasoa))
                {
                    CrossFade("Blokeoa", _aurrekoDefentsa == DefentsaEgoera.Ez ? 0.12f : 0.15f, Hasiera("Blokeoa"));
                    ErasoNorabideaFinkatu();
                }
            }

            if (egoera == DefentsaEgoera.Ez && _aurrekoDefentsa != DefentsaEgoera.Ez && Logika.Egoera == KatanaEgoera.Prest && t >= _defentsaAnimAmaiera)
            {
                CrossFade("Hutsa", 0.15f);
            }

            _aurrekoDefentsa = egoera;
        }

        /// <summary>A12.1: blokeoaren IK-a (JokalariKatanaIK): eskuineko eskua bularraren aurrean. False: ez dago blokeatzen.</summary>
        public bool BlokeoIK(out Vector3 eskuina, out float pisua)
        {
            pisua = _blokeoPisua;
            eskuina = Vector3.zero;
            if (pisua <= 0f || _bularra == null)
            {
                return false;
            }

            Transform erroa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            eskuina = _bularra.position + erroa.right * BlokeoEskua.x + Vector3.up * BlokeoEskua.y + erroa.forward * BlokeoEskua.z;
            return true;
        }

        /// <summary>Urratsaren egoera: 0–2 arinak (UAL2 edo, A/B-n, UAL1), 3 astuna.</summary>
        public static string ErasoEgoera(int urratsa) =>
            urratsa == KatanaLogika.KontraUrratsa ? "Kontra" : urratsa >= 3 ? "Astuna" : $"{(Jokoa.JokoAukerak.KatanaUal2 ? string.Empty : "U1_")}Arina{Mathf.Clamp(urratsa, 0, 2) + 1}";

        /// <summary>Uneko eraso-egoera (konpentsaziorako eta probetarako).</summary>
        public string UnekoEgoera { get; private set; } = string.Empty;

        /// <summary>A11: palaren puntak lurrarekiko gutxieneko altuera (Sword_Attack-en jarraipen baxuan pala lurrean sartzen zen).</summary>
        public const float PuntaLurMarjina = 0.05f;

        private void ErasoaHasi(int urratsa)
        {
            ErasoNorabideaFinkatu();
            _hormaJota = false;
            _ikusitakoak.Clear();
            string egoera = ErasoEgoera(urratsa);
            UnekoEgoera = egoera;
            CrossFade(egoera, urratsa >= 3 ? 0.06f : 0.08f, Hasiera(egoera));
            if (urratsa == KatanaLogika.KontraUrratsa)
            {
                _katana.DefentsaSoinua(KontraTxistua, 1f, UnityEngine.Random.Range(0.97f, 1.03f));
            }
            else
            {
                _katana.Txistua(urratsa);
            }
        }

        private void AktiboaHasi()
        {
            _katana.ArrastoaEzarri(true, Logika.Urratsa == 3);
            _palaAngeluaAurrekoa = float.NaN;
        }

        /// <summary>Palaren norabide horizontala (gradu) erasoaren norabidearekiko, bularretik puntara. NaN: katana eskuan ez.</summary>
        public float PalaAngelua()
        {
            if (_katanaPunta == null || _eskuan < 0.5f)
            {
                return float.NaN;
            }

            Vector3 d = Vector3.ProjectOnPlane(_katanaPunta.position - (transform.position + Vector3.up * 1.2f), Vector3.up);
            return d.sqrMagnitude < 1e-4f ? float.NaN : Vector3.SignedAngle(_erasoNorabidea, d, Vector3.up);
        }

        /// <summary>A11: kolpea palak helburuaren angelua igarotzean bakarrik (aurreko eta uneko fotogramaren artean ± tolerantzia).</summary>
        public const float PalaTolerantzia = 25f;

        private void AktiboaAmaitu() => _katana.ArrastoaEzarri(false);

        /// <summary>Erasoaren norabidea: kameraren yaw-a (hirugarren pertsonan, apuntatzean bezala); bisuala hara biratzen da.</summary>
        private void ErasoNorabideaFinkatu()
        {
            Vector3 aurrera = _kontrola != null ? _kontrola.transform.forward : transform.forward;
            aurrera.y = 0f;
            _erasoNorabidea = aurrera.sqrMagnitude > 1e-4f ? aurrera.normalized : Vector3.forward;
        }

        private void KolpeakBilatu()
        {
            ErasoDef d = Logika.UnekoErasoa;
            Vector3 oinak = transform.position;
            Vector3 bularra = oinak + Vector3.up * 1.3f;
            int n = Physics.OverlapSphereNonAlloc(oinak + Vector3.up * 1.0f + _erasoNorabidea * (d.Irismena * 0.5f), d.Irismena * 0.75f, _kolisioak,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            bool norbait = false;
            bool metala = false;
            // Hartzaile bakoitzeko zona onena: kolpe-puntutik (bularraren altueran, aurrean) hurbilen dagoena (adib. enborra, ez hanka).
            Vector3 kolpePuntua = oinak + Vector3.up * 1.15f + _erasoNorabidea * Mathf.Min(1.0f, d.Irismena * 0.5f);
            _hautagaiak.Clear();
            for (int i = 0; i < n; i++)
            {
                var z = _kolisioak[i].GetComponent<KalteZonaKolisioa>();
                if (z == null || z.Jabea == null || !z.Jabea.Bizirik || _ikusitakoak.Contains(z.Jabea))
                {
                    continue;
                }

                Vector3 p = _kolisioak[i].ClosestPoint(kolpePuntua);
                float dist = (p - kolpePuntua).sqrMagnitude;
                if (!_hautagaiak.TryGetValue(z.Jabea, out (KalteZonaKolisioa Zona, Vector3 Puntua, float Dist) aurrekoa) || dist < aurrekoa.Dist)
                {
                    _hautagaiak[z.Jabea] = (z, p, dist);
                }
            }

            // Palaren ekortzea fotograma honetan (aurreko angelutik unekora): helburua tarte horretan badago bakarrik jotzen da, animazioarekin bat.
            float palaOrain = PalaAngelua();
            float palaAurrekoa = float.IsNaN(_palaAngeluaAurrekoa) ? palaOrain : _palaAngeluaAurrekoa;
            _palaAngeluaAurrekoa = palaOrain;
            foreach ((KalteZonaKolisioa zona, Vector3 puntua, float _) in _hautagaiak.Values)
            {
                if (!KatanaLogika.ArkuanDago(oinak, _erasoNorabidea, puntua, d.Irismena, d.Angelua))
                {
                    continue;
                }

                if (!float.IsNaN(palaOrain))
                {
                    float helburua = Vector3.SignedAngle(_erasoNorabidea, Vector3.ProjectOnPlane(puntua - oinak, Vector3.up), Vector3.up);
                    if (helburua < Mathf.Min(palaAurrekoa, palaOrain) - PalaTolerantzia || helburua > Mathf.Max(palaAurrekoa, palaOrain) + PalaTolerantzia)
                    {
                        continue;
                    }
                }

                // Ikusmen-lerroa: horma batek ez du kolpea pasatzen uzten (helburuaren beraren kolisioak alde batera).
                Vector3 lerroa = puntua - bularra;
                if (lerroa.sqrMagnitude > 0.01f && Physics.Raycast(bularra, lerroa.normalized, out RaycastHit oztopoa, lerroa.magnitude - 0.05f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && oztopoa.collider.GetComponent<KalteZonaKolisioa>() == null && !oztopoa.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                _ikusitakoak.Add(zona.Jabea);
                if (!Logika.KolpeaOnartu(RuntimeHelpers.GetHashCode(zona.Jabea)))
                {
                    continue;
                }

                float kaltea = Logika.UnekoKaltea * (zona.Jabea is Etsaia familia ? familia.KatanaBiderkatzailea : 1f);
                zona.Jabea.KalteaJaso(new KalteInfo(zona.Zona, kaltea, puntua, (puntua - bularra).normalized));
                if (Logika.Urratsa == KatanaLogika.KontraUrratsa && zona.Jabea is Etsaia kontraHelburua && kontraHelburua.Bizirik)
                {
                    // A12.1: kontraerasoak beti txunditzen du eta atzera botatzen du.
                    kontraHelburua.Txunditu(0.9f, _erasoNorabidea * 0.45f);
                }
                Kolpeak++;
                norbait = true;
                metala |= zona.Jabea is Etsaia armaduraz && armaduraz.Armadura && zona.Zona != KalteZona.Burua;
                KolpeaEmanda?.Invoke(zona.Jabea, kaltea, zona.Zona);
                _arma?.KatanaKolpea(zona.Jabea);
            }

            if (norbait)
            {
                // A12.5: armaduraren kontra metal-soinua (haragiaren ordez).
                _katana.Kolpea(metala);
                // A11: inpaktua: kameraren dardara eta animazioaren geldialdi laburra (jokalariarena bakarrik; denbora-eskala ez da ukitzen).
                int u = Logika.Urratsa;
                if (_kontrola != null)
                {
                    _kontrola.Dardara(u >= 3 ? 0.07f : u == 2 ? 0.05f : 0.03f, u >= 2 ? 0.22f : 0.15f);
                }

                if (_an != null)
                {
                    _an.speed = 0f;
                    _geldialdiAmaiera = Time.time + (u >= 2 ? 0.07f : 0.045f);
                    _geldialdia = true;
                }

                return;
            }

            // Hormaren kontra (erasoko lehen aldiz): metal-soinua.
            if (!_hormaJota && Physics.SphereCast(bularra, 0.12f, _erasoNorabidea, out RaycastHit horma, Mathf.Min(1.1f, d.Irismena * 0.55f),
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && horma.collider.GetComponent<KalteZonaKolisioa>() == null && !horma.collider.transform.IsChildOf(transform))
            {
                _hormaJota = true;
                HormaKolpeak++;
                _katana.Kolpea(true);
            }
        }

        private void PisuakEguneratu()
        {
            bool defentsan = Defentsa.Blokeatzen || Defentsa.Egoera == DefentsaEgoera.Apurtuta || Time.time < _defentsaAnimAmaiera;
            bool erasoan = Logika.Egoera == KatanaEgoera.Erasotzen || Logika.Egoera == KatanaEgoera.Kargatzen || defentsan;
            _blokeoPisua = Mathf.MoveTowards(_blokeoPisua, Defentsa.Blokeatzen && Logika.Egoera == KatanaEgoera.Prest ? 1f : 0f, Time.deltaTime / 0.1f);
            _erasoPisua = Mathf.MoveTowards(_erasoPisua, erasoan ? 1f : 0f, Time.deltaTime / (erasoan ? 0.06f : 0.2f));
            bool eskuan = Logika.Egoera != KatanaEgoera.Gordeta && Logika.Egoera != KatanaEgoera.Gordetzen;
            _katanaPisua = Mathf.MoveTowards(_katanaPisua, eskuan ? 1f : 0f, Time.deltaTime / 0.2f);
            if (_an == null)
            {
                return;
            }

            // Katana eskuan: besoak oinarrizko lokomozioarekin (eramate naturala). "Arma" geruza (pistola eutsita) itzali egiten da;
            // "Katana" geruza (Sword_Idle, goarda makurtua) ez da erabiltzen: gorputz-enbor tolestua hanka zuzenekin ez zen egokia (A11 kapturak).
            if (_geruzaArma >= 0 && _arma != null)
            {
                _an.SetLayerWeight(_geruzaArma, 1f - _katanaPisua);
            }

            if (_geruzaKatana >= 0)
            {
                _an.SetLayerWeight(_geruzaKatana, 0f);
            }

            if (_geruzaErasoa >= 0)
            {
                _an.SetLayerWeight(_geruzaErasoa, _erasoPisua);
                if (_erasoPisua <= 0f && !erasoan)
                {
                    AnimatorStateInfo info = _an.GetCurrentAnimatorStateInfo(_geruzaErasoa);
                    if (!info.IsName("Hutsa"))
                    {
                        _an.Play("Hutsa", _geruzaErasoa, 0f);
                    }
                }
            }

            if (_kontrola != null && _kontrola.Bisuala != null && _arma != null && !_arma.Apuntatzen && _arma.Aktiboa == ArmaMota.Katana)
            {
                _kontrola.Bisuala.Modua = erasoan ? Jokalaria.OrientazioModua.Kamera : Jokalaria.OrientazioModua.Mugimendua;
            }

            if (_kontrola != null && _kontrola.Bisuala != null)
            {
                bool katanaz = erasoan && _arma != null && _arma.Aktiboa == ArmaMota.Katana;
                _kontrola.Bisuala.GorputzKonpentsazioa = katanaz ? Konpentsazioa(UnekoEgoera) : 0f;
                _kontrola.Bisuala.GorputzBiraketa = katanaz ? Biraketa(UnekoEgoera) : 0f;
            }
        }

        private void CrossFade(string egoera, float iraupena, float hasieraNormalizatua = 0f)
        {
            if (_an != null && _geruzaErasoa >= 0)
            {
                // Desplazamendua egoeraren denboran (abiadurak eskalatua): normalizatua × klipa / abiadura.
                _an.CrossFadeInFixedTime(egoera, iraupena, _geruzaErasoa, hasieraNormalizatua * KlipLuzera(egoera) / Mathf.Max(0.01f, Abiadura(egoera)));
            }
        }

        private readonly Dictionary<string, float> _klipLuzerak = new Dictionary<string, float>();

        /// <summary>Egoeraren kliparen luzera (s), behin kalkulatua (desplazamendu normalizatua segundo bihurtzeko).</summary>
        private float KlipLuzera(string egoera)
        {
            string izena = Klipa(egoera) ?? "Sword_Attack";
            if (!_klipLuzerak.TryGetValue(izena, out float luzera))
            {
                AnimationClip klipa = _an.runtimeAnimatorController != null
                    ? Array.Find(_an.runtimeAnimatorController.animationClips, c => c != null && c.name == izena)
                    : null;
                luzera = klipa != null ? klipa.length : 1.5f;
                _klipLuzerak[izena] = luzera;
            }

            return luzera;
        }

        private void LateUpdate()
        {
            if (_geldialdia && Time.time >= _geldialdiAmaiera)
            {
                _geldialdia = false;
                if (_an != null)
                {
                    _an.speed = 1f;
                }
            }

            if (_katana == null || _saya == null)
            {
                return;
            }

            SayaKokatu();

            // Ateratzea: lehen %45-ean eskua heldulekura (IK), gero katana eskuan. Gordetzea: berehala zorrora (0,25 s).
            bool eskuNahi = Logika.Egoera != KatanaEgoera.Gordeta && Logika.Egoera != KatanaEgoera.Gordetzen;
            if (_ateratzen)
            {
                float u = (Time.time - _ateraHasiera) / KatanaLogika.AteraDenbora;
                if (u >= 0.45f && _eskuan < 1f)
                {
                    if (_eskuan <= 0f)
                    {
                        _katana.Atera();
                    }

                    _eskuan = 1f;
                }

                if (u >= 1f)
                {
                    _ateratzen = false;
                }
            }
            else
            {
                _eskuan = Mathf.MoveTowards(_eskuan, eskuNahi ? 1f : 0f, Time.deltaTime / 0.25f);
            }

            Pose zorroan = new Pose(_sayaGordeta.position, _sayaGordeta.rotation);
            Pose eskuan = EskuPosea();
            float t = Mathf.SmoothStep(0f, 1f, _eskuan);
            _katana.transform.SetPositionAndRotation(Vector3.Lerp(zorroan.position, eskuan.position, t), Quaternion.Slerp(zorroan.rotation, eskuan.rotation, t));
            if (_blokeoPisua > 0f && _eskuan >= 1f)
            {
                // A12.1: goarda: pala diagonalean gorputzaren aurretik (ertza aurrera), heldulekua eskuan.
                Transform erroa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
                Vector3 pala = (erroa.right * BlokeoPala.x + erroa.up * BlokeoPala.y + erroa.forward * BlokeoPala.z).normalized;
                Vector3 ertza = Vector3.ProjectOnPlane(erroa.forward, pala).normalized;
                Quaternion goarda = Quaternion.LookRotation(ertza, pala);
                _katana.transform.rotation = Quaternion.Slerp(_katana.transform.rotation, goarda, Mathf.SmoothStep(0f, 1f, _blokeoPisua));
            }

            LurraZaindu();
        }

        /// <summary>Katana eskuan dagoela, punta lurraren azpian badago, heldulekuaren inguruan altxatu (norabide horizontala mantenduz).</summary>
        private void LurraZaindu()
        {
            if (_eskuan < 0.5f || _katanaPunta == null)
            {
                return;
            }

            Transform erroa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            float lurra = erroa.position.y + PuntaLurMarjina;
            Vector3 heldu = _katana.transform.position;
            Vector3 pala = _katanaPunta.position - heldu;
            float luzera = pala.magnitude;
            if (_katanaPunta.position.y >= lurra || luzera < 1e-3f)
            {
                return;
            }

            float s = Mathf.Clamp((lurra - heldu.y) / luzera, -1f, 1f);
            Vector3 horizontala = Vector3.ProjectOnPlane(pala, Vector3.up);
            if (horizontala.sqrMagnitude < 1e-6f)
            {
                horizontala = erroa.forward;
            }

            Vector3 berria = horizontala.normalized * Mathf.Sqrt(1f - s * s) + Vector3.up * s;
            _katana.transform.rotation = Quaternion.FromToRotation(pala / luzera, berria) * _katana.transform.rotation;
        }

        /// <summary>Katana eskuan: heldulekua eskuaren hezurrean (EskuLekua, EskuBira lokalak).</summary>
        public Pose EskuPosea()
        {
            if (_eskua == null)
            {
                return new Pose(transform.position + Vector3.up * 1.0f + transform.forward * 0.4f, transform.rotation);
            }

            Quaternion bira = _eskua.rotation * Quaternion.Euler(EskuBira);
            return new Pose(_eskua.position + _eskua.rotation * EskuLekua, bira);
        }

        /// <summary>Zorroa bizkarrean: bularreko hezurrari jarraitzen dio (lehen fotograman kalibratuta, erroaren ardatzetatik).</summary>
        private void SayaKokatu()
        {
            Transform erroa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            Vector3 eskuina = erroa.right;
            Vector3 gora = erroa.up;
            Vector3 aurrera = erroa.forward;
            Vector3 bularra = _bularra != null ? _bularra.position : erroa.position + Vector3.up * 1.35f;
            Vector3 lekua = bularra + eskuina * SayaLekua.x + gora * SayaLekua.y + aurrera * SayaLekua.z;
            Vector3 norabidea = (eskuina * SayaNorabidea.x + gora * SayaNorabidea.y + aurrera * SayaNorabidea.z).normalized;
            // Zorroaren +Y puntarantz; -Z (euskarria) bizkarraren kontra, hau da, aurrerantz: +Z atzerantz.
            Quaternion bira = Quaternion.LookRotation(Vector3.ProjectOnPlane(-aurrera, norabidea).normalized, norabidea);
            if (_bularra == null)
            {
                _saya.SetPositionAndRotation(lekua, bira);
                return;
            }

            if (!_sayaKalibratuta)
            {
                _sayaLokala = Quaternion.Inverse(_bularra.rotation) * (lekua - _bularra.position);
                _sayaBiraLokala = Quaternion.Inverse(_bularra.rotation) * bira;
                _sayaKalibratuta = true;
            }

            _saya.SetPositionAndRotation(_bularra.position + _bularra.rotation * _sayaLokala, _bularra.rotation * _sayaBiraLokala);
        }

        /// <summary>
        /// Eskuaren biraketa kalibratu uneko posetik (Play-n, katana eskuan eta geldirik): pala aurrera eta behera (EskuBiraBehera gradu),
        /// ertza behera. Emaitza EskuBira-n gordetzen da eta itzultzen da (kodean finkatzeko).
        /// </summary>
        public Vector3 EskuaKalibratu(float behera = 30f)
        {
            if (_eskua == null)
            {
                return EskuBira;
            }

            Transform erroa = _kontrola != null && _kontrola.Bisuala != null ? _kontrola.Bisuala.transform : transform;
            Vector3 pala = Quaternion.AngleAxis(behera, erroa.right) * erroa.forward;
            Vector3 ertza = Vector3.ProjectOnPlane(-erroa.up, pala).normalized;
            Quaternion nahi = Quaternion.LookRotation(ertza, pala);
            EskuBira = (Quaternion.Inverse(_eskua.rotation) * nahi).eulerAngles;
            return EskuBira;
        }

        /// <summary>Kalibrazioa berriro egin (doikuntzak Play-n aldatu ondoren).</summary>
        public void Birkalibratu() => _sayaKalibratuta = false;

        /// <summary>Ateratzearen IK-a (JokalariKatanaIK-k deitzen du OnAnimatorIK-n): eskuineko eskua heldulekura.</summary>
        public bool AteratzeIK(out Vector3 helburua, out float pisua)
        {
            helburua = _sayaGordeta != null ? _sayaGordeta.position : Vector3.zero;
            pisua = 0f;
            if (!_ateratzen)
            {
                return false;
            }

            float u = (Time.time - _ateraHasiera) / KatanaLogika.AteraDenbora;
            // 0 → 0,45: eskua heldulekura (gora); 0,45 → 1: atzera prest-jarrerara.
            pisua = u < 0.45f ? Mathf.SmoothStep(0f, 1f, u / 0.3f) : Mathf.SmoothStep(1f, 0f, (u - 0.45f) / 0.45f);
            return pisua > 0f;
        }
    }
}
