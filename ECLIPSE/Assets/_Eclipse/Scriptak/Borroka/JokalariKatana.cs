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
    public sealed class JokalariKatana : MonoBehaviour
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
            _katana.KargaEzarri(0f);
            _katana.ArrastoaEzarri(false);
            _ateratzen = false;
            _eskuan = 0f;
            _aurrekoEgoera = KatanaEgoera.Gordeta;
        }

        /// <summary>Fotograma bakoitzean (JokalariArma-tik): botoiaren egoera. Katana aktiboa ez denean, false guztiak.</summary>
        public void Eguneratu(bool sakatu, bool eutsi, bool askatu)
        {
            Logika.Eguneratu(Time.time, sakatu, eutsi, askatu);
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
                _kontrola.AbiaduraBiderkatzailea = Logika.MugimenduBiderkatzailea;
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

        /// <summary>Urratsaren egoera: 0–2 arinak (UAL2 edo, A/B-n, UAL1), 3 astuna.</summary>
        public static string ErasoEgoera(int urratsa) =>
            urratsa >= 3 ? "Astuna" : $"{(Jokoa.JokoAukerak.KatanaUal2 ? string.Empty : "U1_")}Arina{Mathf.Clamp(urratsa, 0, 2) + 1}";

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
            _katana.Txistua(urratsa);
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

                float kaltea = Logika.UnekoKaltea;
                zona.Jabea.KalteaJaso(new KalteInfo(zona.Zona, kaltea, puntua, (puntua - bularra).normalized));
                Kolpeak++;
                norbait = true;
                KolpeaEmanda?.Invoke(zona.Jabea, kaltea, zona.Zona);
                _arma?.KatanaKolpea(zona.Jabea);
            }

            if (norbait)
            {
                _katana.Kolpea(false);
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
            bool erasoan = Logika.Egoera == KatanaEgoera.Erasotzen || Logika.Egoera == KatanaEgoera.Kargatzen;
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
