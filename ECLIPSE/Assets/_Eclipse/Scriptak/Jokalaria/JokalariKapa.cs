using System.Collections.Generic;
using Eclipse.Proba;
using UnityEngine;

namespace Eclipse.Jokalaria
{
    /// <summary>
    /// A11: HypJo-ren kapa eta txanoa (PF_Kapa, KapaTresna-k sortua). Kaparen armadura propioa bularreko hezurrari lotzen zaio eta txanoa
    /// buruari (desplazamenduak T-posean kalkulatuak). Kateak (3 × 4 hezur) bigarren mailako simulazio batekin mugitzen dira (Verlet):
    /// erroaren mugimenduaren zati bat zuzenean partikulei (gainerakoa atzerapena da), abiadura erlatiboaren moteltzea, grabitatea,
    /// haize txikia, atseden-poserako tira elastikoa eta gehienezko desbideratzea, segmentuen luzerak, kateen arteko distantzia,
    /// gorputzaren kapsulen kontrako talkak (enborra, aldakak, izterrak, zangoak) eta lurra. Teleportazioan edo berpiztean berrezartzen da.
    /// Instantzia bisualaren umea da: lehen pertsonan JokalariBisuala-k ezkutatzen ditu (itzala bakarrik).
    /// ERRETIRATUTA (A11, 28/11, Ion-en erabakia): ez da jokoan gehitzen; kodea eta baliabideak babeskopia gisa gordetzen dira.
    /// </summary>
    public sealed class JokalariKapa : MonoBehaviour
    {
        public const string AurrefabBidea = "Jokalaria/PF_Kapa";
        private const string Marka = "ECL_KAPA";
        private const float Urratsa = 1f / 60f;

        [SerializeField] private Vector3 _kapaLekua;
        [SerializeField] private Quaternion _kapaBira = Quaternion.identity;
        [SerializeField] private Vector3 _txanoLekua;
        [SerializeField] private Quaternion _txanoBira = Quaternion.identity;
        [SerializeField] private Transform _kapaErroa;
        [SerializeField] private Transform _txanoa;
        [SerializeField] private Transform[] _hezurrak = new Transform[0];

        // Doikuntzak (Play-n aldatzeko; balioak A11-ko proban neurtuta).
        public static float Grabitatea = 9.0f;
        public static float Moteltzea = 0.1f;
        public static float Jarraitzea = 0.8f;
        public static float Elastikotasuna = 0.015f;
        public static float GehienezkoDesbideratzea = 0.6f;
        public static float Haizea = 0.25f;

        private struct Katea
        {
            public Transform[] Hezurrak;
            public Quaternion[] BindLokala;
            public Vector3[] BeheraLokala;   // hezurraren ardatza (hurrengo artikulaziorantz), lokalean
            public float[] Luzerak;
            public Vector3[] P;
            public Vector3[] Aurrekoa;
            public Vector3[] Atseden;        // fotograma honetako atseden-posea (bularrari lotuta)
        }

        private readonly List<Katea> _kateak = new List<Katea>();
        private Animator _an;
        private Transform _hanka1, _hanka2, _belauna1, _belauna2, _orkatila1, _orkatila2, _aldaka, _lepoa;
        private float _metatua;
        private Vector3 _azkenErroa;
        private float _haizeFasea;
        private bool _prest;

        /// <summary>Talken zuzenketak azken urratsean (probetarako).</summary>
        public int Talkak { get; private set; }

        /// <summary>Kaparen behe-erdiko puntua (probetarako).</summary>
        public Vector3 BehekoPuntua => _kateak.Count > 1 ? _kateak[1].P[_kateak[1].P.Length - 1] : transform.position;

        /// <summary>Atseden-poseko behe-erdiko puntua (probetarako: desbideratzea neurtzeko).</summary>
        public Vector3 AtsedenBehekoPuntua => _kateak.Count > 1 ? _kateak[1].Atseden[_kateak[1].Atseden.Length - 1] : transform.position;

        /// <summary>Kaparen erroa (bularrari lotuta; probetarako).</summary>
        public Transform KapaErroa => _kapaErroa;

        public bool Prest => _prest;

        /// <summary>Editoreko tresnak (aurrefabrikatua): desplazamenduak eta hezurrak.</summary>
        public void Konfiguratu(Vector3 kapaLekua, Quaternion kapaBira, Vector3 txanoLekua, Quaternion txanoBira, Transform kapaErroa, Transform txanoa, Transform[] hezurrak)
        {
            _kapaLekua = kapaLekua;
            _kapaBira = kapaBira;
            _txanoLekua = txanoLekua;
            _txanoBira = txanoBira;
            _kapaErroa = kapaErroa;
            _txanoa = txanoa;
            _hezurrak = hezurrak;
        }

        /// <summary>Kapa jokalariari gehitu (JokalariArma.Gehitu-tik). Null: aurrefabrikaturik edo eredurik ez.</summary>
        public static JokalariKapa Gehitu(EsploratzaileKontrola kontrola)
        {
            JokalariBisuala bisuala = kontrola != null ? kontrola.Bisuala : null;
            Animator an = bisuala != null ? bisuala.Animatzailea : null;
            GameObject aurrefab = Resources.Load<GameObject>(AurrefabBidea);
            if (an == null || aurrefab == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA kaparik gabe (animatzailea {an != null}, Resources/{AurrefabBidea} {aurrefab != null})");
                return null;
            }

            GameObject o = Instantiate(aurrefab, bisuala.transform, false);
            o.name = "Kapa_HypJo";
            var kapa = o.GetComponent<JokalariKapa>();
            kapa.Lotu(an, bisuala, kontrola.gameObject.layer);
            return kapa;
        }

        private static Transform Hezurra(Animator an, HumanBodyBones h, HumanBodyBones ordezkoa)
        {
            Transform t = an.GetBoneTransform(h);
            return t != null ? t : an.GetBoneTransform(ordezkoa);
        }

        private void Lotu(Animator an, JokalariBisuala bisuala, int geruza)
        {
            _an = an;
            Transform bularra = Hezurra(an, HumanBodyBones.UpperChest, HumanBodyBones.Chest);
            Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
            _aldaka = an.GetBoneTransform(HumanBodyBones.Hips);
            _lepoa = Hezurra(an, HumanBodyBones.Neck, HumanBodyBones.Head);
            _hanka1 = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _hanka2 = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _belauna1 = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _belauna2 = an.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _orkatila1 = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            _orkatila2 = an.GetBoneTransform(HumanBodyBones.RightFoot);
            if (bularra == null || burua == null || _kapaErroa == null)
            {
                Debug.LogWarning($"{Marka}_OHARRA hezurrak falta dira");
                return;
            }

            _kapaErroa.SetParent(bularra, false);
            _kapaErroa.SetLocalPositionAndRotation(_kapaLekua, _kapaBira);
            if (_txanoa != null)
            {
                _txanoa.SetParent(burua, false);
                _txanoa.SetLocalPositionAndRotation(_txanoLekua, _txanoBira);
            }

            // Errendatzaileak (kapa eta txanoa) jokalariaren geruzan (kamerak ez ditu jotzen) eta bisualaren ikusgaitasunean.
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = geruza;
            }

            foreach (Transform t in _kapaErroa.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = geruza;
            }

            if (_txanoa != null)
            {
                _txanoa.gameObject.layer = geruza;
            }

            KateakPrestatu();
            if (bisuala != null)
            {
                bisuala.ErrendatzaileakEguneratu();
            }

            _azkenErroa = _kapaErroa.position;
            _prest = true;
            Debug.Log($"{Marka}_OK kapa lotuta: {_kateak.Count} kate, txanoa {(_txanoa != null)}");
        }

        private void OnDestroy()
        {
            if (_kapaErroa != null)
            {
                Destroy(_kapaErroa.gameObject);
            }

            if (_txanoa != null)
            {
                Destroy(_txanoa.gameObject);
            }
        }

        private void KateakPrestatu()
        {
            _kateak.Clear();
            foreach (string izena in new[] { "Ezk", "Erdi", "Esk" })
            {
                var hezurrak = new List<Transform>();
                for (int s = 0; s < 8; s++)
                {
                    Transform h = System.Array.Find(_hezurrak, x => x != null && x.name == $"Kapa_{izena}_{s}");
                    if (h == null)
                    {
                        break;
                    }

                    hezurrak.Add(h);
                }

                if (hezurrak.Count < 2)
                {
                    continue;
                }

                int n = hezurrak.Count;
                var k = new Katea
                {
                    Hezurrak = hezurrak.ToArray(),
                    BindLokala = new Quaternion[n],
                    BeheraLokala = new Vector3[n],
                    Luzerak = new float[n],
                    P = new Vector3[n + 1],
                    Aurrekoa = new Vector3[n + 1],
                    Atseden = new Vector3[n + 1],
                };
                for (int i = 0; i < n; i++)
                {
                    k.BindLokala[i] = hezurrak[i].localRotation;
                    Vector3 hurrengoa = i + 1 < n ? hezurrak[i + 1].position : hezurrak[i].position + (hezurrak[i].position - hezurrak[i - 1].position) * 0.8f;
                    Vector3 d = hurrengoa - hezurrak[i].position;
                    k.Luzerak[i] = d.magnitude;
                    k.BeheraLokala[i] = Quaternion.Inverse(hezurrak[i].rotation) * d.normalized;
                }

                _kateak.Add(k);
            }

            Berrezarri();
        }

        /// <summary>Atseden-posea kalkulatu: hezurrak lotura-posera (goitik behera) eta artikulazioen posizioak irakurri.</summary>
        private void AtsedenaKalkulatu()
        {
            foreach (Katea k in _kateak)
            {
                int n = k.Hezurrak.Length;
                for (int i = 0; i < n; i++)
                {
                    k.Hezurrak[i].localRotation = k.BindLokala[i];
                }

                for (int i = 0; i < n; i++)
                {
                    k.Atseden[i] = k.Hezurrak[i].position;
                }

                k.Atseden[n] = k.Hezurrak[n - 1].position + k.Hezurrak[n - 1].rotation * k.BeheraLokala[n - 1] * k.Luzerak[n - 1];
            }
        }

        /// <summary>Simulazioa berrezarri (teleportazioa, berpiztea): kateak atseden-posera, abiadurarik gabe.</summary>
        public void Berrezarri()
        {
            AtsedenaKalkulatu();
            foreach (Katea k in _kateak)
            {
                System.Array.Copy(k.Atseden, k.P, k.P.Length);
                System.Array.Copy(k.Atseden, k.Aurrekoa, k.P.Length);
            }

            _azkenErroa = _kapaErroa != null ? _kapaErroa.position : _azkenErroa;
            _metatua = 0f;
        }

        private void LateUpdate()
        {
            if (!_prest || _kapaErroa == null || _kateak.Count == 0)
            {
                return;
            }

            Vector3 erroa = _kapaErroa.position;
            Vector3 mugimendua = erroa - _azkenErroa;
            if (mugimendua.sqrMagnitude > 1f)
            {
                Berrezarri();
                mugimendua = Vector3.zero;
            }

            _azkenErroa = erroa;
            AtsedenaKalkulatu();

            // Erroaren mugimenduaren zati bat zuzenean partikulei (abiadura aldatu gabe): gainerakoa atzerapena da (inertzia).
            Vector3 zuzenean = mugimendua * Jarraitzea;
            foreach (Katea k in _kateak)
            {
                for (int i = 1; i < k.P.Length; i++)
                {
                    k.P[i] += zuzenean;
                    k.Aurrekoa[i] += zuzenean;
                }
            }

            _metatua = Mathf.Min(_metatua + Time.deltaTime, Urratsa * 4f);
            int talkak = 0;
            while (_metatua >= Urratsa)
            {
                _metatua -= Urratsa;
                talkak = Simulatu(Urratsa);
            }

            Talkak = talkak;
            Aplikatu();
        }

        private int Simulatu(float dt)
        {
            int talkak = 0;
            _haizeFasea += dt;
            Vector3 haizea = new Vector3(Mathf.Sin(_haizeFasea * 1.3f), 0f, Mathf.Sin(_haizeFasea * 0.9f + 1.7f)) * Haizea;
            Vector3 indarra = (Vector3.down * Grabitatea + haizea) * (dt * dt);
            float lurra = _an != null ? _an.transform.position.y + 0.03f : float.NegativeInfinity;
            foreach (Katea k in _kateak)
            {
                int n = k.Hezurrak.Length;
                k.P[0] = k.Atseden[0];
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    Vector3 abiadura = k.P[i] - k.Aurrekoa[i];
                    k.Aurrekoa[i] = k.P[i];
                    k.P[i] += abiadura * (1f - Moteltzea) + indarra;
                    k.P[i] += (k.Atseden[i] - k.P[i]) * (Elastikotasuna * (1f - 0.5f * t));
                    Vector3 desbideratzea = k.P[i] - k.Atseden[i];
                    float muga = GehienezkoDesbideratzea * t;
                    if (desbideratzea.sqrMagnitude > muga * muga)
                    {
                        k.P[i] = k.Atseden[i] + desbideratzea.normalized * muga;
                    }
                }

                for (int iter = 0; iter < 3; iter++)
                {
                    for (int i = 1; i <= n; i++)
                    {
                        Vector3 d = k.P[i] - k.P[i - 1];
                        float m = d.magnitude;
                        if (m > 1e-5f)
                        {
                            k.P[i] = k.P[i - 1] + d * (k.Luzerak[i - 1] / m);
                        }

                        talkak += Talka(ref k.P[i]);
                        if (k.P[i].y < lurra)
                        {
                            k.P[i].y = lurra;
                        }
                    }
                }
            }

            // Kateen arteko distantzia (kapa ez dadin estutu edo gurutzatu): artikulazio bakoitzean bizilagunarekin, atseden-distantziaren tartean.
            for (int c = 0; c + 1 < _kateak.Count; c++)
            {
                Katea a = _kateak[c];
                Katea b = _kateak[c + 1];
                int n = Mathf.Min(a.P.Length, b.P.Length);
                for (int i = 1; i < n; i++)
                {
                    float atseden = Vector3.Distance(a.Atseden[i], b.Atseden[i]);
                    Vector3 d = b.P[i] - a.P[i];
                    float m = d.magnitude;
                    if (m < atseden * 0.7f && m > 1e-5f)
                    {
                        Vector3 zuzenketa = d * ((atseden * 0.7f - m) / m * 0.5f);
                        a.P[i] -= zuzenketa;
                        b.P[i] += zuzenketa;
                    }
                }
            }

            return talkak;
        }

        /// <summary>Puntua gorputzaren kapsuletatik kanpora (enborra, aldakak, izterrak eta zangoak). Itzultzen du: 1 zuzendu bada.</summary>
        private int Talka(ref Vector3 p)
        {
            int z = 0;
            z += Kapsula(ref p, _aldaka, _lepoa, 0.2f);
            z += Kapsula(ref p, _hanka1, _hanka2, 0.17f);
            z += Kapsula(ref p, _hanka1, _belauna1, 0.12f);
            z += Kapsula(ref p, _hanka2, _belauna2, 0.12f);
            z += Kapsula(ref p, _belauna1, _orkatila1, 0.09f);
            z += Kapsula(ref p, _belauna2, _orkatila2, 0.09f);
            return z > 0 ? 1 : 0;
        }

        private static int Kapsula(ref Vector3 p, Transform a, Transform b, float r)
        {
            if (a == null || b == null)
            {
                return 0;
            }

            Vector3 pa = a.position;
            Vector3 ab = b.position - pa;
            float t = Mathf.Clamp01(Vector3.Dot(p - pa, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            Vector3 q = pa + ab * t;
            Vector3 d = p - q;
            float m = d.magnitude;
            if (m >= r)
            {
                return 0;
            }

            p = q + (m > 1e-5f ? d / m : Vector3.back) * r;
            return 1;
        }

        /// <summary>Hezurrak simulatutako puntuetara biratu (goitik behera).</summary>
        private void Aplikatu()
        {
            foreach (Katea k in _kateak)
            {
                for (int i = 0; i < k.Hezurrak.Length; i++)
                {
                    Transform h = k.Hezurrak[i];
                    h.localRotation = k.BindLokala[i];
                    Vector3 orain = h.rotation * k.BeheraLokala[i];
                    Vector3 nahi = k.P[i + 1] - h.position;
                    if (nahi.sqrMagnitude > 1e-6f)
                    {
                        h.rotation = Quaternion.FromToRotation(orain, nahi.normalized) * h.rotation;
                    }
                }
            }
        }
    }
}
