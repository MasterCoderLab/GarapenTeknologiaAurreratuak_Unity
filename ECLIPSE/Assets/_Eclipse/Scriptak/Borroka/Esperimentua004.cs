using System.Collections.Generic;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Borroka
{
    /// <summary>A12.9: nagusiaren egoera (logika hutsa ez da; MonoBehaviour-ak gidatzen du).</summary>
    public enum NagusiEgoera
    {
        Itxaron,
        Ibili,
        Atzaparka,
        KolpeAstuna,
        OldarPrest,
        Oldarra,
        Jauzia,
        Txundituta,
        Orroa,
        Hilda,
    }

    /// <summary>
    /// A12.9: "ESPERIMENTUA 004" azken nagusia (M3, azken borrokaren eremua). Istorioa: 004 esperimentuak ikasleen datu biometrikoak (bihotz-taupada,
    /// garun-jarduera, ahotsa) baimenik gabe erabili zituen; erreaktorean hazitako organismoa da: teknikari baten gorputz eraldatua, ezpata-hezur
    /// handituak, inplante biomekanikoak eta bularrean "bihotz"-nukleo bat taupadaka (ikasleen taupada lapurtua). Etsaia (bizitza, kalte-zonak,
    /// heriotza) berrerabiltzen da; adimena hemen dago (Etsaia.AdimenaGelditu).
    /// Erasoak (aurreikuspen argiarekin, ikasteko modukoak):
    /// - Atzaparkada (arina, 0,54 s): katanaz blokeatu/paratu daiteke; parada → txundituta 1,8 s eta nukleoa agerian (kontraerasoa).
    /// - Kolpe astuna (1,1 s; inplanteak gorriz distiratzen): BLOKEAEZINA, urrundu behar da.
    /// - Oldarra (2. fasetik; makurtuta 0,9 s + orroa): blokeaezina; horma jotzen badu, txundituta 2,6 s.
    /// - Jauzia (3. fasea; lurrean eraztun gorria 1,4 s lehenago): eremu-kalte blokeaezina.
    /// Gorputz trinkoa: katana ×1,3, tiroak ×0,6 (balek gutxiago egiten diote; munizio mugatuarekin ez da fusilez soilik garaitzen).
    /// Ahuleziak (×2): bizkarreko bi nodoak beti; bularreko nukleoa lurrera erortzen denean bakarrik (bestela blindatuta, ×1).
    /// Gainkarga: EMP-aren kaltea ×5 edonon eta ahulezietakoa ×1 metatzen dira; 200era iristean lurrera (2,2 s; 12 s-ko tartea).
    /// Lurrera eroritakoan (parada, horma edo gainkarga) agerian: katana ×1,8 eta tiroak ×1,4 gehiago, eta nukleoa ahulezia.
    /// Armen rolak: katanak paratu eta zigortzen du, EMP-k lurrera botatzen du (munizio mugatua), fusilak urrutitik nodoak eta nukleo agerian
    /// dagoena jotzen ditu. Faseak bizitzaren arabera (66 % / 33 %): abiadura, erasoak eta bihotz-taupada areagotzen dira; 2. fasean bi
    /// infektatu gehigarri (munizio-harrapakinarekin).
    /// </summary>
    [RequireComponent(typeof(Etsaia))]
    public sealed class Esperimentua004 : MonoBehaviour
    {
        private const string Marka = "ECL_NAGUSIA";
        public const string Izena = "ESPERIMENTUA 004";
        public const float BizitzaMax = 2200f;
        public const float Eskala = 2.3f;
        private const string Soinuak = "Audioa/A12/Nagusia/Nagusia_";

        private Etsaia _etsaia;
        private Animator _an;
        private NavMeshAgent _ag;
        private JokalariBizitza _jok;
        private EsploratzaileKontrola _kontrola;
        private JokalariArma _arma;
        private AudioSource _ahotsa;
        private AudioSource _bihotzIturria;
        private Light _bihotzArgia;
        private Material _inplanteMat;
        private Bounds _arena;
        private Vector3 _hasiera;
        private Quaternion _hasieraBira;
        private float _egoeraHasiera;
        private float _txundiAmaiera;
        private bool _kolpeaEginda;
        private float _hurrengoBidea;
        private float _hurrengoAtzaparka;
        private float _hurrengoKolpeAstuna = 4f;
        private float _hurrengoOldarra = 6f;
        private float _hurrengoJauzia = 4f;
        private readonly NagusiLogika _logika = new NagusiLogika();
        private float _hurrengoTaupada;
        private Vector3 _oldarNorabidea;
        private float _oldarIbilia;
        private Vector3 _jauziHasiera;
        private Vector3 _jauziHelburua;
        private LineRenderer _eraztuna;
        private bool _gehigarriakSortuta;
        private MunstroJarrera _jarrera;
        private KalteZonaKolisioa _nukleoZona;
        private float _altxatuUnea = float.PositiveInfinity;
        private const float Irismena = 4.2f;
        private const float IrismenAstuna = 5.0f;
        private const float JauziErradioa = 3.5f;

        public NagusiEgoera Egoera { get; private set; } = NagusiEgoera.Itxaron;

        public int Fasea { get; private set; } = 1;

        public bool Bizirik => _etsaia != null && _etsaia.Bizirik;

        public float Ehunekoa => _etsaia != null && _etsaia.Bizitza != null ? _etsaia.Bizitza.Ehunekoa : 0f;

        /// <summary>Probetarako: egindako erasoak motaren arabera eta jokalariari emandako kolpeak.</summary>
        public Dictionary<NagusiEgoera, int> Erasoak { get; } = new Dictionary<NagusiEgoera, int>();

        public int JokalariaJo { get; private set; }

        public int Paratuak { get; private set; }

        public int HormaKolpeak { get; private set; }

        public int Gainkargak { get; private set; }

        public Etsaia Etsaia => _etsaia;

        /// <summary>Nagusia sortu: oinarria PF_Etsaia_Proba (Etsaia, kalte-zonak, NavMeshAgent), itxura eta proportzioak, inplanteak eta ahotsak.</summary>
        public static Esperimentua004 Sortu(Vector3 lekua, Quaternion biraketa, Bounds arena)
        {
            GameObject a = Resources.Load<GameObject>("Borroka/PF_Etsaia_Proba");
            if (a == null)
            {
                Debug.LogError($"{Marka}_ERROR ez dago Resources/Borroka/PF_Etsaia_Proba");
                return null;
            }

            GameObject go = Instantiate(a, lekua, biraketa);
            go.name = "Esperimentua_004";
            var n = go.AddComponent<Esperimentua004>();
            n._arena = arena;
            n._hasiera = lekua;
            n._hasieraBira = biraketa;
            n.Eraiki();
            return n;
        }

        private void Eraiki()
        {
            _etsaia = GetComponent<Etsaia>();
            _etsaia.AdimenaGelditu = true;
            _etsaia.ProfilaEzarri(new EtsaiProfila(BizitzaMax, 0f, 0f, 0f, 30f, 3f, 1f, 0.5f, 0f, 9999f, false, NagusiLogika.KatanaOinarria, NagusiLogika.TiroOinarria));
            Npc.NpcItxura.Aplikatu(gameObject, "Medical_Male_02_Esperimentua");
            _an = GetComponentInChildren<Animator>();
            _ag = GetComponent<NavMeshAgent>();
            RuntimeAnimatorController ac = Resources.Load<RuntimeAnimatorController>("Borroka/AC_Nagusia_004");
            if (_an != null && ac != null)
            {
                _an.runtimeAnimatorController = ac;
                _an.applyRootMotion = false;
            }

            // Tamaina eta proportzioak (silueta bereizia: beso luze-lodiak, esku handiak, sorbalda zabalak, buru txikia).
            _an.transform.localScale *= Eskala;
            _an.Rebind();
            Hezurra(HumanBodyBones.Spine, 1.1f);
            Hezurra(HumanBodyBones.LeftShoulder, 1.15f);
            Hezurra(HumanBodyBones.RightShoulder, 1.15f);
            Hezurra(HumanBodyBones.LeftUpperArm, 1.18f);
            Hezurra(HumanBodyBones.RightUpperArm, 1.18f);
            Hezurra(HumanBodyBones.LeftHand, 1.45f);
            Hezurra(HumanBodyBones.RightHand, 1.45f);
            Hezurra(HumanBodyBones.Neck, 0.9f);
            Hezurra(HumanBodyBones.Head, 0.78f);
            var kapsula = GetComponent<CapsuleCollider>();
            if (kapsula != null)
            {
                kapsula.radius = 1.0f;
                kapsula.height = 4.0f;
                kapsula.center = new Vector3(0f, 2.0f, 0f);
            }

            _ag.radius = 1.0f;
            _ag.height = 4.0f;
            _ag.stoppingDistance = 2.4f;
            _ag.acceleration = 12f;
            _ag.angularSpeed = 300f;
            _ag.speed = 1.9f;
            _an.Update(0f);
            Inplanteak();
            var j = gameObject.AddComponent<MunstroJarrera>();
            j.Konfiguratu(_an, _etsaia);
            j.Parametroak(12f, 8f, -20f, 12f, 4f, 6f, 4f);
            j.enabled = false;
            j.enabled = true;
            _jarrera = j;
            _ahotsa = Iturria(3f, 45f);
            _bihotzIturria = Iturria(2f, 26f);
            _etsaia.KalteaJasoa += KalteaJasoa;
            _etsaia.Hildakoa += Hildakoa;
            EgoeraAldatu(NagusiEgoera.Orroa);
            Jo("Orroa_1", 1f);
            Debug.Log($"{Marka}_SORTUA {transform.position} bizitza {BizitzaMax}");
        }

        private void Hezurra(HumanBodyBones h, float f)
        {
            Transform t = _an.GetBoneTransform(h);
            if (t != null)
            {
                t.localScale *= f;
            }
        }

        private AudioSource Iturria(float min, float max)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.minDistance = min;
            s.maxDistance = max;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.dopplerLevel = 0f;
            return s;
        }

        /// <summary>Inplante biomekanikoak (primitibo propioak): nukleoa bularrean, bi nodo bizkarrean (ahulezia-zonak) eta hodiak/arantzak.</summary>
        private void Inplanteak()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            _inplanteMat = new Material(lit) { name = "M_Nagusia_Inplantea (runtime)" };
            _inplanteMat.SetColor("_BaseColor", new Color(0.05f, 0.2f, 0.24f));
            _inplanteMat.EnableKeyword("_EMISSION");
            _inplanteMat.SetColor("_EmissionColor", new Color(0.2f, 1.4f, 1.8f));
            var metala = new Material(lit) { name = "M_Nagusia_Metala (runtime)" };
            metala.SetColor("_BaseColor", new Color(0.09f, 0.09f, 0.1f));
            metala.SetFloat("_Metallic", 0.8f);
            metala.SetFloat("_Smoothness", 0.45f);
            Transform bularra = _an.GetBoneTransform(HumanBodyBones.Chest);
            Transform aldaka = _an.GetBoneTransform(HumanBodyBones.Hips);
            Transform sorbEz = _an.GetBoneTransform(HumanBodyBones.LeftUpperArm), sorbEs = _an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            // Enborraren ardatzak (pose makurtuan): gora = aldakatik bularrera, eskuina = sorbaldetatik, aurrea = biderkadura bektoriala.
            Vector3 gora = (bularra.position - aldaka.position).normalized;
            Vector3 eskuina = (sorbEs.position - sorbEz.position).normalized;
            Vector3 aurrea = Vector3.Cross(eskuina, gora).normalized;
            if (Vector3.Dot(aurrea, transform.forward) < 0f)
            {
                aurrea = -aurrea;
            }

            float e = Eskala * 1.1f;
            Transform nukleoa = Pieza(PrimitiveType.Sphere, bularra, bularra.position + aurrea * (0.13f * e) - gora * (0.02f * e), Vector3.one * (0.17f * e), _inplanteMat, true);
            nukleoa.name = "Nukleoa";
            // Nukleoa blindatuta (×1) lurrera erori arte (Agerian).
            _nukleoZona = nukleoa.GetComponent<KalteZonaKolisioa>();
            _nukleoZona.Konfiguratu(KalteZona.Enborra, _etsaia);
            var argiObj = new GameObject("Nukleoa_Argia");
            argiObj.transform.SetParent(nukleoa, false);
            argiObj.transform.position = nukleoa.position + aurrea * 0.35f;
            _bihotzArgia = argiObj.AddComponent<Light>();
            _bihotzArgia.type = LightType.Point;
            _bihotzArgia.color = new Color(0.35f, 0.95f, 1f);
            _bihotzArgia.range = 5f;
            _bihotzArgia.intensity = 1.5f;
            _bihotzArgia.shadows = LightShadows.None;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 nodoLekua = bularra.position - aurrea * (0.12f * e) + eskuina * (0.09f * e * i) + gora * (0.03f * e);
                Pieza(PrimitiveType.Sphere, bularra, nodoLekua, Vector3.one * (0.1f * e), _inplanteMat, true).name = "Nodoa";
                // Aireztagailua: nodotik gora eta atzera (bizkarreko hodi laburra).
                Vector3 n = (gora * 0.6f - aurrea * 0.75f + eskuina * (0.3f * i)).normalized;
                Transform hodia = Pieza(PrimitiveType.Cylinder, bularra, nodoLekua + n * (0.08f * e), new Vector3(0.035f * e, 0.07f * e, 0.035f * e), metala, false);
                hodia.rotation = Quaternion.FromToRotation(Vector3.up, n);
            }

            // Bizkarrezurreko arantzak (atzera eta gora okertuta).
            Transform[] bizkarra = { _an.GetBoneTransform(HumanBodyBones.Spine), bularra, _an.GetBoneTransform(HumanBodyBones.UpperChest) };
            Vector3 arantzaNorabidea = (-aurrea * 0.7f + gora * 0.7f).normalized;
            for (int i = 0; i < bizkarra.Length; i++)
            {
                if (bizkarra[i] == null || (i == 2 && bizkarra[i] == bularra))
                {
                    continue;
                }

                Vector3 oina = bizkarra[i].position - aurrea * (0.11f * e) - gora * (0.05f * e);
                Transform arantza = Pieza(PrimitiveType.Cylinder, bizkarra[i], oina + arantzaNorabidea * (0.06f * e), new Vector3(0.022f * e, 0.065f * e, 0.022f * e), metala, false);
                arantza.rotation = Quaternion.FromToRotation(Vector3.up, arantzaNorabidea);
            }
        }

        private Transform Pieza(PrimitiveType mota, Transform gurasoa, Vector3 lekua, Vector3 eskala, Material m, bool ahulezia)
        {
            GameObject o = GameObject.CreatePrimitive(mota);
            Collider c = o.GetComponent<Collider>();
            o.transform.position = lekua;
            o.transform.localScale = eskala;
            o.GetComponent<Renderer>().sharedMaterial = m;
            o.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (ahulezia)
            {
                // Ahulezia-zona (×2, Burua bezala): katanak eta tiroek jotzen dute (trigger, Default geruza; gainerako zonak bezala).
                c.isTrigger = true;
                o.AddComponent<KalteZonaKolisioa>().Konfiguratu(KalteZona.Burua, _etsaia);
            }
            else
            {
                Destroy(c);
            }

            o.transform.SetParent(gurasoa, true);
            return o.transform;
        }

        private void Update()
        {
            if (!Bizirik)
            {
                return;
            }

            if (_jok == null)
            {
                _jok = FindAnyObjectByType<JokalariBizitza>();
                _kontrola = _jok != null ? _jok.GetComponent<EsploratzaileKontrola>() : null;
            }

            Taupadak();
            HudEguneratu(_jok != null && _jok.Bizirik && Barruan(_jok.transform.position, 6f));
            int fasea = NagusiLogika.FaseaKalkulatu(Ehunekoa);
            if (fasea > Fasea)
            {
                Fasea = fasea;
                Debug.Log($"{Marka}_FASEA {Fasea}");
                EgoeraAldatu(NagusiEgoera.Orroa);
                Jo(Fasea == 2 ? "Orroa_2" : "Orroa_3", 1f);
                _kontrola?.Dardara(0.06f, 0.6f);
                if (Fasea == 2 && !_gehigarriakSortuta)
                {
                    _gehigarriakSortuta = true;
                    Gehigarriak();
                }
            }

            if (_jok == null)
            {
                return;
            }

            // Jokalaria hilda edo eremutik kanpo: babestu eta itzuli. Orroa eta txundidura beren denbora amaitu arte (bestela, jokalaria kanpoan
            // dagoen bitartean egoera horietan geldituko litzateke: A12.9 proba).
            bool kanpoan = !_jok.Bizirik || !Barruan(_jok.transform.position, 2f);
            Babestu(kanpoan);
            if (kanpoan && Egoera != NagusiEgoera.Txundituta && Egoera != NagusiEgoera.Orroa)
            {
                Itzuli();
                return;
            }

            if (!kanpoan)
            {
                _itzultzen = false; // borroka berriz: hurrengo erretiratzean berriz sendatzen da (jokalariaren heriotzak aurrerapena kostatzen du).
            }

            float t = Time.time - _egoeraHasiera;
            Vector3 jp = _jok.transform.position;
            Vector3 bektorea = jp - transform.position;
            bektorea.y = 0f;
            float d = bektorea.magnitude;
            switch (Egoera)
            {
                case NagusiEgoera.Itxaron:
                case NagusiEgoera.Ibili:
                    Ibili(jp, d, bektorea);
                    break;
                case NagusiEgoera.Orroa:
                    Gelditu();
                    Begiratu(bektorea, 120f);
                    if (t > 2.0f)
                    {
                        EgoeraAldatu(NagusiEgoera.Ibili);
                    }

                    break;
                case NagusiEgoera.Atzaparka:
                    Gelditu();
                    if (t < 0.4f)
                    {
                        Begiratu(bektorea, 260f);
                    }

                    if (!_kolpeaEginda && t >= 0.54f)
                    {
                        _kolpeaEginda = true;
                        Kolpea(Irismena, 95f, 22f, false, 0.6f, NagusiEgoera.Atzaparka);
                    }

                    if (t >= (Fasea == 3 ? 1.0f : 1.25f))
                    {
                        EgoeraAldatu(NagusiEgoera.Ibili);
                    }

                    break;
                case NagusiEgoera.KolpeAstuna:
                    Gelditu();
                    if (t < 0.7f)
                    {
                        Begiratu(bektorea, 160f);
                    }

                    InplanteKolorea(t < 1.09f ? Mathf.PingPong(t * 6f, 1f) : 0f);
                    if (!_kolpeaEginda && t >= 1.09f)
                    {
                        _kolpeaEginda = true;
                        Kolpea(IrismenAstuna, 75f, 45f, true, 2.2f, NagusiEgoera.KolpeAstuna);
                        Jo("Lurreratzea", 1f);
                        _kontrola?.Dardara(0.09f, 0.45f);
                    }

                    if (t >= 2.1f)
                    {
                        EgoeraAldatu(NagusiEgoera.Ibili);
                    }

                    break;
                case NagusiEgoera.OldarPrest:
                    Gelditu();
                    Begiratu(bektorea, 200f);
                    InplanteKolorea(Mathf.PingPong(t * 8f, 1f));
                    if (t >= 0.9f)
                    {
                        _oldarNorabidea = bektorea.sqrMagnitude > 0.01f ? bektorea.normalized : transform.forward;
                        _oldarIbilia = 0f;
                        _kolpeaEginda = false;
                        EgoeraAldatu(NagusiEgoera.Oldarra);
                        Jo("Erasoa_1", 1f);
                        Erasoak[NagusiEgoera.Oldarra] = Erasoak.TryGetValue(NagusiEgoera.Oldarra, out int o) ? o + 1 : 1;
                    }

                    break;
                case NagusiEgoera.Oldarra:
                    Oldarra(t);
                    break;
                case NagusiEgoera.Jauzia:
                    Jauzia(t);
                    break;
                case NagusiEgoera.Txundituta:
                    Gelditu();
                    if (Time.time >= _altxatuUnea)
                    {
                        _altxatuUnea = float.PositiveInfinity;
                        _an.CrossFadeInFixedTime("Altxatu", 0.15f, 0, 0f);
                    }

                    if (Time.time >= _txundiAmaiera)
                    {
                        Agerian(false);
                        if (_jarrera != null)
                        {
                            _jarrera.enabled = true;
                        }

                        EgoeraAldatu(NagusiEgoera.Ibili);
                    }

                    break;
            }

            if (_an != null)
            {
                _an.SetFloat("Abiadura", _ag.enabled ? _ag.velocity.magnitude : 0f, 0.1f, Time.deltaTime);
            }
        }

        private void Ibili(Vector3 jp, float d, Vector3 bektorea)
        {
            if (Egoera == NagusiEgoera.Itxaron)
            {
                EgoeraAldatu(NagusiEgoera.Ibili);
            }

            float t = Time.time;
            if (d < Irismena && t >= _hurrengoKolpeAstuna && Random.value < 0.35f)
            {
                _hurrengoKolpeAstuna = t + 6.5f;
                Erasoa(NagusiEgoera.KolpeAstuna, "KolpeAstuna", "Orroa_1");
                return;
            }

            if (d < Irismena - 0.4f && t >= _hurrengoAtzaparka)
            {
                _hurrengoAtzaparka = t + (Fasea == 1 ? 1.8f : Fasea == 2 ? 1.4f : 1.1f);
                Erasoa(NagusiEgoera.Atzaparka, "Atzaparka", "Erasoa_2");
                return;
            }

            if (Fasea >= 2 && d > 7f && d < 16f && t >= _hurrengoOldarra)
            {
                _hurrengoOldarra = t + 8f;
                Erasoa(NagusiEgoera.OldarPrest, "OldarPrest", "Orroa_2");
                return;
            }

            if (Fasea == 3 && d > 5f && t >= _hurrengoJauzia)
            {
                _hurrengoJauzia = t + 9f;
                JauziaHasi(jp);
                return;
            }

            _ag.isStopped = false;
            _ag.speed = Fasea == 1 ? 1.9f : Fasea == 2 ? 2.3f : 2.7f;
            if (t >= _hurrengoBidea)
            {
                _hurrengoBidea = t + 0.25f;
                _ag.SetDestination(jp);
            }

            if (d < Irismena)
            {
                Begiratu(bektorea, 200f);
            }
        }

        private void Erasoa(NagusiEgoera egoera, string anim, string soinua)
        {
            Gelditu();
            EgoeraAldatu(egoera);
            _kolpeaEginda = false;
            _an.CrossFadeInFixedTime(anim, 0.12f, 0, 0f);
            Jo(soinua, 0.95f);
            if (egoera != NagusiEgoera.OldarPrest)
            {
                Erasoak[egoera] = Erasoak.TryGetValue(egoera, out int n) ? n + 1 : 1;
            }
        }

        /// <summary>Kolpe bat aurreko konoan: <paramref name="blokeaezina"/> bada, katanak ez du babesten (saihestu behar da).</summary>
        private void Kolpea(float irismena, float angelua, float kaltea, bool blokeaezina, float bultzada, NagusiEgoera mota)
        {
            if (_jok == null || !_jok.Bizirik)
            {
                return;
            }

            Vector3 b = _jok.transform.position - transform.position;
            b.y = 0f;
            if (b.magnitude > irismena || Vector3.Angle(transform.forward, b) > angelua * 0.5f || Mathf.Abs(_jok.transform.position.y - transform.position.y) > 1.6f)
            {
                return;
            }

            var info = new KalteInfo(KalteZona.Enborra, kaltea, _jok.transform.position + Vector3.up, b.normalized);
            DefentsaEmaitza e = _jok.ErasoaJaso(info, true, false, blokeaezina);
            JokalariaJo++;
            if (e == DefentsaEmaitza.Parada)
            {
                // Parada: nagusia kulunkatu eta nukleoa agerian (kontraerasorako aukera).
                Paratuak++;
                (float iraupena, bool agerian) = _logika.Parada(Time.time);
                Txunditu(iraupena, "Mina_1", agerian);
                return;
            }

            if (bultzada > 0f && _kontrola != null && e != DefentsaEmaitza.Blokeatua)
            {
                _kontrola.KanpoMugimendua(b.normalized * bultzada);
            }

            Debug.Log($"{Marka}_KOLPEA {mota} {kaltea} {(blokeaezina ? "blokeaezina" : "")} → {e}");
        }

        private void Oldarra(float t)
        {
            float abiadura = 9.5f;
            Vector3 aurretik = transform.position;
            if (_ag.isOnNavMesh)
            {
                _ag.Move(_oldarNorabidea * (abiadura * Time.deltaTime));
            }

            transform.rotation = Quaternion.LookRotation(_oldarNorabidea);
            float mugitu = (transform.position - aurretik).magnitude;
            _oldarIbilia += mugitu;
            if (!_kolpeaEginda && _jok != null)
            {
                Vector3 b = _jok.transform.position - transform.position;
                b.y = 0f;
                if (b.magnitude < 2.3f)
                {
                    _kolpeaEginda = true;
                    var info = new KalteInfo(KalteZona.Enborra, 38f, _jok.transform.position + Vector3.up, _oldarNorabidea);
                    DefentsaEmaitza e = _jok.ErasoaJaso(info, true, false, true);
                    JokalariaJo++;
                    _kontrola?.KanpoMugimendua(_oldarNorabidea * 3f);
                    _kontrola?.Dardara(0.1f, 0.4f);
                    Debug.Log($"{Marka}_KOLPEA Oldarra 38 blokeaezina → {e}");
                    EgoeraAldatu(NagusiEgoera.Ibili);
                    return;
                }
            }

            // Horma: aurrean oztopo solidoa (esfera-izpia bularraren altueran: hormak, kaxa handiak) edo NavMesh-aren ertzean blokeatuta
            // (aurrerantz espero zenaren % 35 baino gutxiago) → kolpea hormaren kontra, lurrera (nukleoa agerian).
            bool blokeatuta = t > 0.15f && Vector3.Dot(transform.position - aurretik, _oldarNorabidea) < abiadura * Time.deltaTime * 0.35f;
            bool oztopoa = Physics.SphereCast(transform.position + Vector3.up * 1.6f, 0.7f, _oldarNorabidea, out RaycastHit hh, 0.6f + abiadura * Time.deltaTime,
                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                           && hh.collider.GetComponentInParent<Etsaia>() == null && hh.collider.GetComponentInParent<JokalariBizitza>() == null;
            if (oztopoa || blokeatuta)
            {
                HormaKolpeak++;
                Jo("Lurreratzea", 1f);
                _kontrola?.Dardara(0.06f, 0.3f);
                Txunditu(2.6f, "Mina_1", true);
                Debug.Log($"{Marka}_HORMA txundituta");
                return;
            }

            if (t >= 1.6f || _oldarIbilia >= 15f)
            {
                EgoeraAldatu(NagusiEgoera.Ibili);
            }
        }

        private void JauziaHasi(Vector3 helburua)
        {
            Gelditu();
            EgoeraAldatu(NagusiEgoera.Jauzia);
            Erasoak[NagusiEgoera.Jauzia] = Erasoak.TryGetValue(NagusiEgoera.Jauzia, out int n) ? n + 1 : 1;
            _jauziHasiera = transform.position;
            _jauziHelburua = NavMesh.SamplePosition(helburua, out NavMeshHit h, 2f, NavMesh.AllAreas) ? h.position : helburua;
            _kolpeaEginda = false;
            _an.CrossFadeInFixedTime("JauziHasi", 0.1f, 0, 0f);
            Jo("Orroa_3", 1f);
            Eraztuna(_jauziHelburua, JauziErradioa, true);
        }

        private void Jauzia(float t)
        {
            // Abisua 1,6 s (eraztuna agertzetik lurreratu arte): oinez (3 m/s) erreakzio azkarrarekin edo korrika (6 m/s) eraztunetik irten daiteke.
            const float prest = 0.6f, hegaldia = 1.0f;
            if (t < prest)
            {
                Vector3 b = _jauziHelburua - transform.position;
                b.y = 0f;
                Begiratu(b, 300f);
                return;
            }

            if (t < prest + hegaldia)
            {
                if (_ag.enabled)
                {
                    _ag.enabled = false;
                    _an.CrossFadeInFixedTime("JauziAirean", 0.1f, 0, 0f);
                }

                float u = (t - prest) / hegaldia;
                Vector3 p = Vector3.Lerp(_jauziHasiera, _jauziHelburua, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 3f;
                transform.position = p;
                return;
            }

            if (!_kolpeaEginda)
            {
                _kolpeaEginda = true;
                transform.position = _jauziHelburua;
                _ag.enabled = true;
                _ag.Warp(_jauziHelburua);
                _an.CrossFadeInFixedTime("JauziLurra", 0.05f, 0, 0f);
                Eraztuna(_jauziHelburua, JauziErradioa, false);
                Jo("Lurreratzea", 1f);
                _kontrola?.Dardara(0.12f, 0.55f);
                if (_jok != null && _jok.Bizirik)
                {
                    Vector3 b = _jok.transform.position - _jauziHelburua;
                    b.y = 0f;
                    if (b.magnitude < JauziErradioa && Mathf.Abs(_jok.transform.position.y - _jauziHelburua.y) < 1.6f)
                    {
                        DefentsaEmaitza e = _jok.ErasoaJaso(new KalteInfo(KalteZona.Enborra, 40f, _jok.transform.position + Vector3.up, b.normalized), true, false, true);
                        JokalariaJo++;
                        _kontrola?.KanpoMugimendua((b.sqrMagnitude > 0.01f ? b.normalized : transform.forward) * 2.5f);
                        Debug.Log($"{Marka}_KOLPEA Jauzia 40 blokeaezina → {e}");
                    }
                }
            }

            if (t >= prest + hegaldia + 1.0f)
            {
                EgoeraAldatu(NagusiEgoera.Ibili);
            }
        }

        /// <summary>Lurreko eraztun gorria (jauziaren abisua): LineRenderer, 48 puntu.</summary>
        private void Eraztuna(Vector3 erdia, float erradioa, bool ikusgai)
        {
            if (_eraztuna == null)
            {
                var o = new GameObject("Nagusia_Eraztuna");
                _eraztuna = o.AddComponent<LineRenderer>();
                _eraztuna.loop = true;
                _eraztuna.positionCount = 48;
                _eraztuna.widthMultiplier = 0.12f;
                _eraztuna.useWorldSpace = true;
                _eraztuna.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Nagusia_Eraztuna (runtime)" };
                m.SetColor("_BaseColor", new Color(1f, 0.15f, 0.08f));
                _eraztuna.sharedMaterial = m;
            }

            _eraztuna.enabled = ikusgai;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                _eraztuna.SetPosition(i, erdia + new Vector3(Mathf.Cos(a) * erradioa, 0.06f, Mathf.Sin(a) * erradioa));
            }
        }

        /// <summary>
        /// Txundidura: luzea bada (≥ 1,5 s) lurrera erortzen da (Hit_Knockback) eta amaieran altxatzen (LayToIdle, 1 s); nukleoa agerian.
        /// Laburra: dardara (Hit_Chest), agerian jarri gabe.
        /// </summary>
        private void Txunditu(float iraupena, string soinua, bool agerian)
        {
            Gelditu();
            EgoeraAldatu(NagusiEgoera.Txundituta);
            _txundiAmaiera = Time.time + iraupena;
            bool erori = iraupena >= 1.5f;
            _altxatuUnea = erori ? Time.time + iraupena - 1.0f : float.PositiveInfinity;
            _an.CrossFadeInFixedTime(erori ? "Erori" : "Kolpatua", 0.1f, 0, 0f);
            if (erori && _jarrera != null)
            {
                _jarrera.enabled = false;
            }

            Agerian(agerian);
            Jo(soinua, 1f);
        }

        /// <summary>Nukleoa agerian (lurrera erorita): ahulezia (×2), katana ×1,8 eta tiroak ×1,4 gehiago; nukleoaren argia biziago (Taupadak).</summary>
        private void Agerian(bool bai)
        {
            _agerian = bai;
            _nukleoZona?.Konfiguratu(bai ? KalteZona.Burua : KalteZona.Enborra, _etsaia);
            BiderkatzaileakAplikatu();
            InplanteKolorea(0f);
        }

        private bool _agerian;
        private bool _babestuta;

        /// <summary>Jokalaria eremutik kanpo edo hilda: babes-modua (kalte ×0,2; urrutitik eremutik kanpo tiro egiteak ez du balio).</summary>
        private void Babestu(bool bai)
        {
            if (_babestuta == bai)
            {
                return;
            }

            _babestuta = bai;
            BiderkatzaileakAplikatu();
            Debug.Log($"{Marka}_BABESA {(bai ? "bai" : "ez")}");
        }

        private void BiderkatzaileakAplikatu()
        {
            (float katana, float tiroa) = NagusiLogika.Biderkatzaileak(_agerian, _babestuta);
            _etsaia.BiderkatzaileakEzarri(katana, tiroa);
        }

        private void KalteaJasoa(Etsaia e, KalteInfo kaltea, bool txundituta)
        {
            if (Egoera == NagusiEgoera.Txundituta)
            {
                return;
            }

            // Tiroak eskaneatze-izpiak dira (fotograma berean): arma aktiboa EMP bada, kaltea elektrikoa da.
            if (_arma == null)
            {
                _arma = FindAnyObjectByType<JokalariArma>();
            }

            bool emp = _arma != null && _arma.Aktiboa == ArmaMota.Emp;
            if (_logika.GainkargaGehitu(kaltea.Kopurua, emp, kaltea.Zona == KalteZona.Burua, Time.time))
            {
                Gainkargak++;
                Txunditu(2.2f, "Mina_1", true);
                Debug.Log($"{Marka}_GAINKARGA txundituta");
            }
        }

        private void Hildakoa(Etsaia e)
        {
            Egoera = NagusiEgoera.Hilda;
            if (_eraztuna != null)
            {
                _eraztuna.enabled = false;
            }

            Jo("Heriotza_1", 1f);
            HudEguneratu(false);
            StartCoroutine(Itzaltzen());
            Debug.Log($"{Marka}_HILDA");
        }

        private System.Collections.IEnumerator Itzaltzen()
        {
            // Bihotza moteltzen da eta gelditu egiten da; nukleoaren argia itzaltzen da.
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.9f + i * 0.5f);
                Taupada(0.8f - i * 0.15f);
            }

            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                if (_bihotzArgia != null)
                {
                    _bihotzArgia.intensity = Mathf.Lerp(1.5f, 0f, t / 2f);
                }

                _inplanteMat?.SetColor("_EmissionColor", Color.Lerp(new Color(0.2f, 1.4f, 1.8f), Color.black, t / 2f));
                yield return null;
            }
        }

        /// <summary>Jokalaria hil edo eremutik irten da: hasierara itzuli eta bizitzaren zati bat berreskuratu (ez osorik).</summary>
        private bool _itzultzen;

        private void Itzuli()
        {
            if (Egoera == NagusiEgoera.Itxaron)
            {
                return;
            }

            if (!_itzultzen)
            {
                _itzultzen = true;
                _etsaia.Bizitza.Sendatu(BizitzaMax * 0.2f);
                Debug.Log($"{Marka}_ITZULI bizitza {_etsaia.Bizitza.Unekoa:0}");
            }

            if (_ag.enabled && _ag.isOnNavMesh)
            {
                _ag.isStopped = false;
                _ag.speed = 2.2f;
                _ag.SetDestination(_hasiera);
                if ((transform.position - _hasiera).sqrMagnitude < 1f)
                {
                    Gelditu();
                    transform.rotation = _hasieraBira;
                    EgoeraAldatu(NagusiEgoera.Itxaron);
                    _itzultzen = false;
                }
            }
        }

        private void Gehigarriak()
        {
            // 2. fasea: bi infektatu eremuaren ertzetik (nagusiak "deitzen" ditu): ez dira asko, nagusia da protagonista. A12.12: infekzio
            // aurreratukoak (erreaktorea, esperimentuaren bihotza), familia eta profil berarekin; ez badago, berriak.
            GameObject a = Resources.Load<GameObject>("Borroka/PF_Etsaia_Infektatua_Aurreratua") ?? Resources.Load<GameObject>("Borroka/PF_Etsaia_Infektatua");
            if (a == null)
            {
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                Vector3 p = _arena.center + new Vector3((i == 0 ? -1f : 1f) * (_arena.extents.x - 2f), 0f, (i == 0 ? 1f : -1f) * (_arena.extents.z - 2f));
                if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas))
                {
                    GameObject g = Instantiate(a, h.position, Quaternion.identity);
                    g.name = $"Esperimentua_Gehigarria_{i + 1}";
                    g.GetComponent<Etsaia>().Entzun(_jok != null ? _jok.transform.position : transform.position);
                }
            }

            Debug.Log($"{Marka}_GEHIGARRIAK 2");
        }

        private void Taupadak()
        {
            float bpm = Egoera == NagusiEgoera.Txundituta ? 150f : Fasea == 1 ? 62f : Fasea == 2 ? 92f : 128f;
            if (Time.time >= _hurrengoTaupada)
            {
                _hurrengoTaupada = Time.time + 60f / bpm;
                Taupada(1f);
            }

            if (_bihotzArgia != null)
            {
                float fasea = 1f - Mathf.Clamp01((_hurrengoTaupada - Time.time) / (60f / bpm));
                float pultsua = Mathf.Exp(-fasea * 6f);
                bool agerian = Egoera == NagusiEgoera.Txundituta;
                _bihotzArgia.intensity = (agerian ? 3.5f : 1.2f) + pultsua * (agerian ? 4f : 2.2f);
            }
        }

        private void Taupada(float bolumena)
        {
            AudioClip k = Resources.Load<AudioClip>(Soinuak + "Bihotza");
            if (k != null && _bihotzIturria != null)
            {
                _bihotzIturria.PlayOneShot(k, bolumena * Jokoa.JokoAukerak.Efektuak);
            }
        }

        /// <summary>Inplanteen kolorea: 0 = zian (normala), 1 = gorri (eraso astunaren abisua).</summary>
        private void InplanteKolorea(float gorria)
        {
            if (_inplanteMat != null)
            {
                _inplanteMat.SetColor("_EmissionColor", Color.Lerp(new Color(0.2f, 1.4f, 1.8f), new Color(2.4f, 0.35f, 0.15f), gorria));
            }

            if (_bihotzArgia != null)
            {
                _bihotzArgia.color = Color.Lerp(new Color(0.35f, 0.95f, 1f), new Color(1f, 0.3f, 0.15f), gorria);
            }
        }

        private void Jo(string izena, float bolumena)
        {
            AudioClip k = Resources.Load<AudioClip>(Soinuak + izena);
            if (k != null && _ahotsa != null)
            {
                _ahotsa.pitch = Random.Range(0.95f, 1.03f);
                _ahotsa.PlayOneShot(k, bolumena * Jokoa.JokoAukerak.Efektuak);
            }
        }

        private void HudEguneratu(bool ikusgai) => BorrokaHud.Azkena?.NagusiBarra(Izena, Ehunekoa, Fasea, ikusgai);

        private bool Barruan(Vector3 p, float marjina)
        {
            Bounds b = _arena;
            b.Expand(new Vector3(marjina * 2f, 20f, marjina * 2f));
            return b.Contains(p);
        }

        private void EgoeraAldatu(NagusiEgoera e)
        {
            Egoera = e;
            _egoeraHasiera = Time.time;
            if (e == NagusiEgoera.Ibili || e == NagusiEgoera.Itxaron)
            {
                InplanteKolorea(0f);
                if (_an != null)
                {
                    _an.CrossFadeInFixedTime("Mugimendua", 0.2f, 0, 0f);
                }
            }
            else if (e == NagusiEgoera.Orroa && _an != null)
            {
                _an.CrossFadeInFixedTime("Orroa", 0.15f, 0, 0f);
            }
        }

        private void Gelditu()
        {
            if (_ag.enabled && _ag.isOnNavMesh)
            {
                _ag.isStopped = true;
                _ag.velocity = Vector3.zero;
            }
        }

        private void Begiratu(Vector3 norabidea, float gradu)
        {
            if (norabidea.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(norabidea), gradu * Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_etsaia != null)
            {
                _etsaia.KalteaJasoa -= KalteaJasoa;
                _etsaia.Hildakoa -= Hildakoa;
            }

            if (_eraztuna != null)
            {
                Destroy(_eraztuna.gameObject);
            }

            HudEguneratu(false);
        }
    }
}
