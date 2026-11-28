using System.Collections.Generic;
using Eclipse.Jokoa;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.Jokalaria
{
    /// <summary>Oinatsen soinu-multzoa (A11 audioa v2).</summary>
    public enum OinatsMota
    {
        HypJo,
        Zientzialaria,
        Soldadua,
        Munstroa,
    }

    /// <summary>
    /// A11: oinatsak (jokalaria, NPC-ak eta munstroak).
    /// <list type="bullet">
    /// <item>v2 (A11 audioa v2, 28/11): urratsa oinak benetan lurra ukitzen duenean (giza-hezurdurako oinak: altuera-atalase autokalibratuak),
    /// gainazala gelaren arabera (Gela_* kaxak: korridoreak metala, M1-eko gelak lauza, M2-koak hormigoia eta M3 metala), multzoa motaren arabera
    /// (HypJo: oinez/korrika/makurtuta eta lurreratzea; zientzialaria, soldadua, munstroa) eta NPC-en iturria 3D. Oinik gabe: distantziaren arabera.</item>
    /// <item>v1 (A/B konparaziorako, SoinuLaguntzailea.V2 = false): jokalariaren lehengo oinats metalikoak distantziaren arabera; NPC-ak isilik.</item>
    /// </list>
    /// </summary>
    public sealed class OinatsSoinuak : MonoBehaviour
    {
        private const string V1Aurrizkia = "Audioa/A11/Oinatsak/SFX_Oinatsa_Metala_";
        private const string V1Lurreratzea = "Audioa/A11/Oinatsak/SFX_Lurreratzea";

        private OinatsMota _mota;
        private CharacterController _cc;
        private NavMeshAgent _agentea;
        private EsploratzaileKontrola _kontrola;
        private Animator _an;
        private Transform[] _oinak = new Transform[0];
        private float[] _minimoa = new float[0];
        private bool[] _airean = new bool[0];
        private AudioSource _iturria;
        private Vector3 _azkenPosizioa;
        private float _metatua;
        private float _aireanDenbora;
        private bool _lurreanZegoen = true;
        private float _azkenUrratsa = -10f;
        private int _azkena = -1;

        /// <summary>Jotako urratsak eta lurreratzeak (probetarako).</summary>
        public int Urratsak { get; private set; }

        public int Lurreratzeak { get; private set; }

        /// <summary>Oinen kontaktuz jotako urratsak (gainerakoak distantziaz).</summary>
        public int KontaktuUrratsak { get; private set; }

        public string AzkenGainazala { get; private set; } = string.Empty;

        public OinatsMota Mota => _mota;

        public static OinatsSoinuak Gehitu(EsploratzaileKontrola kontrola)
        {
            OinatsSoinuak o = kontrola.GetComponent<OinatsSoinuak>();
            if (o == null)
            {
                o = kontrola.gameObject.AddComponent<OinatsSoinuak>();
                o.Hasieratu(OinatsMota.HypJo);
            }

            return o;
        }

        /// <summary>NPC edo munstro bati oinatsak (3D). Behin bakarrik.</summary>
        public static OinatsSoinuak GehituNpc(GameObject o, OinatsMota mota)
        {
            if (o == null)
            {
                return null;
            }

            OinatsSoinuak s = o.GetComponent<OinatsSoinuak>();
            if (s == null)
            {
                s = o.AddComponent<OinatsSoinuak>();
                s.Hasieratu(mota);
            }

            return s;
        }

        private void Hasieratu(OinatsMota mota)
        {
            _mota = mota;
            _cc = GetComponent<CharacterController>();
            _agentea = GetComponent<NavMeshAgent>();
            _kontrola = GetComponent<EsploratzaileKontrola>();
            if (_iturria == null)
            {
                _iturria = gameObject.AddComponent<AudioSource>();
            }

            _iturria.playOnAwake = false;
            _iturria.dopplerLevel = 0f;
            bool jokalaria = mota == OinatsMota.HypJo;
            _iturria.spatialBlend = jokalaria ? 0.35f : 1f;
            _iturria.rolloffMode = AudioRolloffMode.Logarithmic;
            _iturria.minDistance = jokalaria ? 1.5f : 1.2f;
            _iturria.maxDistance = mota == OinatsMota.Munstroa ? 24f : 16f;
            _azkenPosizioa = transform.position;
        }


        private bool OinakBilatu()
        {
            if (_oinak.Length > 0)
            {
                return true;
            }

            _an = GetComponentInChildren<Animator>();
            if (_an == null || !_an.isHuman)
            {
                return false;
            }

            Transform ezk = _an.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform esk = _an.GetBoneTransform(HumanBodyBones.RightFoot);
            if (ezk == null || esk == null)
            {
                return false;
            }

            _oinak = new[] { ezk, esk };
            _minimoa = new[] { float.MaxValue, float.MaxValue };
            _airean = new[] { false, false };
            return true;
        }

        private void Update()
        {
            // Osagaia zuzenean gehitu bada (Gehitu/GehituNpc gabe): jokalaria. AddComponent-en Awake Hasieratu baino lehen doa.
            if (_iturria == null)
            {
                Hasieratu(OinatsMota.HypJo);
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // Abiadura horizontala eta lurrean dagoen.
            Vector3 v;
            bool lurrean;
            if (_cc != null)
            {
                if (!_cc.enabled)
                {
                    return;
                }

                v = _cc.velocity;
                lurrean = _cc.isGrounded;
            }
            else
            {
                v = _agentea != null && _agentea.enabled ? _agentea.velocity : (transform.position - _azkenPosizioa) / dt;
                lurrean = true;
            }

            _azkenPosizioa = transform.position;
            v.y = 0f;
            float abiadura = v.magnitude;
            Lurreratzea(lurrean, dt);
            if (!lurrean)
            {
                return;
            }

            if (abiadura < 0.35f)
            {
                _metatua = Mathf.Min(_metatua, 0.4f);
                for (int i = 0; i < _airean.Length; i++)
                {
                    _airean[i] = false;
                }

                return;
            }

            bool v2 = SoinuLaguntzailea.V2;
            if (!v2 && _mota != OinatsMota.HypJo)
            {
                return;
            }

            // v2: oinen kontaktua (giza-hezurdura); urratsik ez bada denbora luzez mugitzen, distantziaren arabera (segurtasuna).
            if (v2 && OinakBilatu())
            {
                float erroa = _an.transform.position.y;
                for (int i = 0; i < _oinak.Length; i++)
                {
                    float h = _oinak[i].position.y - erroa;
                    _minimoa[i] = Mathf.Min(_minimoa[i] + 0.05f * dt, h);
                    float behera = _minimoa[i] + 0.035f;
                    float gora = _minimoa[i] + 0.07f;
                    if (_airean[i] && h < behera)
                    {
                        _airean[i] = false;
                        float tartea = abiadura > 4.2f ? 0.17f : 0.24f;
                        if (Time.time - _azkenUrratsa >= tartea)
                        {
                            Urratsa(abiadura, true);
                        }
                    }
                    else if (!_airean[i] && h > gora)
                    {
                        _airean[i] = true;
                    }
                }

                if (Time.time - _azkenUrratsa < 1.2f)
                {
                    return;
                }
            }

            bool makurtuta = _kontrola != null && _kontrola.Makurtuta;
            float luzera = makurtuta ? 0.55f : abiadura > 4.5f ? 1.05f : 0.72f;
            _metatua += abiadura * dt;
            if (_metatua >= luzera)
            {
                _metatua -= luzera;
                Urratsa(abiadura, false);
            }
        }

        private void Lurreratzea(bool lurrean, float dt)
        {
            if (!lurrean)
            {
                _aireanDenbora += dt;
                _lurreanZegoen = false;
                return;
            }

            if (!_lurreanZegoen && _aireanDenbora > 0.3f && _mota == OinatsMota.HypJo)
            {
                AudioClip k;
                if (SoinuLaguntzailea.V2)
                {
                    string g = Gainazala(transform.position);
                    AudioClip[] m = SoinuLaguntzailea.Multzoa($"{SoinuLaguntzailea.V2Karpeta}Oinatsak/HypJo_{g}_lurreratzea_", 2);
                    k = m.Length > 0 ? m[Random.Range(0, m.Length)] : null;
                }
                else
                {
                    k = SoinuLaguntzailea.Klipa(V1Lurreratzea);
                }

                if (k != null)
                {
                    _iturria.pitch = Random.Range(0.94f, 1.04f);
                    _iturria.PlayOneShot(k, Mathf.Clamp01(0.55f + _aireanDenbora * 0.4f) * JokoAukerak.Efektuak);
                    Lurreratzeak++;
                    _metatua = 0f;
                    _azkenUrratsa = Time.time;
                }
            }

            _aireanDenbora = 0f;
            _lurreanZegoen = true;
        }

        private void Urratsa(float abiadura, bool kontaktua)
        {
            bool makurtuta = _kontrola != null && _kontrola.Makurtuta;
            AudioClip[] m;
            float bolumena;
            if (!SoinuLaguntzailea.V2)
            {
                m = SoinuLaguntzailea.Multzoa(V1Aurrizkia, 6);
                bolumena = Mathf.Clamp01(0.22f + abiadura * 0.07f) * (makurtuta ? 0.45f : 1f);
            }
            else if (_mota == OinatsMota.HypJo)
            {
                string g = Gainazala(transform.position);
                string modua = makurtuta ? "makurtuta" : abiadura > 4.2f ? "korrika" : "oinez";
                m = SoinuLaguntzailea.Multzoa($"{SoinuLaguntzailea.V2Karpeta}Oinatsak/HypJo_{g}_{modua}_", 6);
                bolumena = makurtuta ? 0.35f : abiadura > 4.2f ? 0.85f : 0.65f;
                AzkenGainazala = g;
            }
            else
            {
                m = SoinuLaguntzailea.Multzoa($"{SoinuLaguntzailea.V2Karpeta}NpcOinatsak/{_mota}_", 6);
                bolumena = _mota == OinatsMota.Munstroa ? 1f : _mota == OinatsMota.Soldadua ? 0.75f : 0.5f;
            }

            if (m == null || m.Length == 0)
            {
                return;
            }

            int i = Random.Range(0, m.Length);
            if (i == _azkena && m.Length > 1)
            {
                i = (i + 1) % m.Length;
            }

            _azkena = i;
            _iturria.pitch = Random.Range(0.96f, 1.04f);
            _iturria.PlayOneShot(m[i], bolumena * Random.Range(0.85f, 1f) * JokoAukerak.Efektuak);
            _azkenUrratsa = Time.time;
            Urratsak++;
            if (kontaktua)
            {
                KontaktuUrratsak++;
            }
        }

        // ---------- Gainazala gelaren arabera ----------

        private static string _gainazalEszena;
        private static readonly List<(Bounds Mugak, string Gainazala)> Gelak = new List<(Bounds, string)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Garbitu()
        {
            _gainazalEszena = null;
            Gelak.Clear();
        }

        /// <summary>Gainazala (Metala, Hormigoia, Lauza): Gela_* kaxa barruan, misioaren arauen arabera; kaxarik ez: metala.</summary>
        public static string Gainazala(Vector3 p)
        {
            Scene eszena = SceneManager.GetActiveScene();
            if (_gainazalEszena != eszena.name)
            {
                _gainazalEszena = eszena.name;
                Gelak.Clear();
                foreach (BoxCollider b in FindObjectsByType<BoxCollider>(FindObjectsInactive.Include))
                {
                    if (b.name.StartsWith("Gela_", System.StringComparison.Ordinal))
                    {
                        Gelak.Add((b.bounds, GelarenGainazala(eszena.name, b.name.Substring(5))));
                    }
                }
            }

            string emaitza = null;
            float tamaina = float.MaxValue;
            foreach ((Bounds mugak, string g) in Gelak)
            {
                // Gela txikiena (korridoreak eta bidegurutzeak gelen barruan egon daitezke).
                if (p.x >= mugak.min.x && p.x <= mugak.max.x && p.z >= mugak.min.z && p.z <= mugak.max.z && mugak.size.x * mugak.size.z < tamaina)
                {
                    tamaina = mugak.size.x * mugak.size.z;
                    emaitza = g;
                }
            }

            return emaitza ?? "Metala";
        }

        /// <summary>Arauak (zoruen materialetatik: korridoreetan kitaren metala; geletan M_Zorua_Maila; LabNagusia M_Metal_Iluna).</summary>
        public static string GelarenGainazala(string eszena, string id)
        {
            bool korridorea = id.StartsWith("C_", System.StringComparison.Ordinal) || (id.Length >= 2 && id[0] == 'J' && char.IsDigit(id[1]));
            if (korridorea)
            {
                return "Metala";
            }

            if (eszena.StartsWith("Mision01", System.StringComparison.Ordinal))
            {
                return id == "LabNagusia" ? "Metala" : "Lauza";
            }

            if (eszena.StartsWith("Mision02", System.StringComparison.Ordinal))
            {
                return id == "Sorgailuak" || id == "Bobinak" ? "Metala" : "Hormigoia";
            }

            return "Metala";
        }
    }
}
