using Eclipse.Borroka;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14.2: XANI-ren aizkoraren abisua (buruzagi txikia): erasoa hastean marmar-orroa eta aizkoraren burua gorriz pizten da kolpe-unera arte
    /// (gero eta biziago, argi txiki batekin); kolpean txistu astuna eta distira laburra. Jokalariak ikusi eta entzun egiten du noiz paratu.
    /// Bizirik dagoen bitartean, XANI-ren bizitza-barra (BorrokaHud-eko nagusiaren barra bera).
    /// </summary>
    public sealed class XaniAizkora : MonoBehaviour
    {
        public const string Izena = "XANI  ·  DATU ATZIPENA";
        private static readonly int EmisioaId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Gorria = new Color(1f, 0.12f, 0.05f);

        private Etsaia _etsaia;
        private Renderer[] _buruak = new Renderer[0];
        private Light _argia;
        private float _kolpeUnea = 0.64f;
        private float _erasoHasiera = -10f;
        private bool _txistua;
        private bool _barra;
        private MaterialPropertyBlock _mpb;

        /// <summary>Probetarako: abisuaren uneko indarra (0..1) eta zenbat eraso abisatu diren.</summary>
        public float Abisua { get; private set; }

        public int Abisuak { get; private set; }

        public void Konfiguratu(Etsaia etsaia, Renderer[] buruak, float kolpeUnea)
        {
            if (_etsaia != null)
            {
                _etsaia.EgoeraAldatua -= EgoeraAldatua;
                _etsaia.Hildakoa -= Hilda;
            }

            _etsaia = etsaia;
            _buruak = buruak ?? new Renderer[0];
            _kolpeUnea = Mathf.Max(0.2f, kolpeUnea);
            _etsaia.EgoeraAldatua += EgoeraAldatua;
            _etsaia.Hildakoa += Hilda;
            if (_argia == null && _buruak.Length > 0)
            {
                var o = new GameObject("Aizkora_Abisua");
                o.transform.SetParent(_buruak[0].transform, false);
                _argia = o.AddComponent<Light>();
                _argia.type = LightType.Point;
                _argia.color = Gorria;
                _argia.range = 2.0f;
                _argia.intensity = 0f;
                _argia.shadows = LightShadows.None;
            }
        }

        private void OnDestroy()
        {
            if (_etsaia != null)
            {
                _etsaia.EgoeraAldatua -= EgoeraAldatua;
                _etsaia.Hildakoa -= Hilda;
            }

            BarraEzkutatu();
        }

        private void EgoeraAldatua(Etsaia e, EtsaiEgoera aurrekoa, EtsaiEgoera berria)
        {
            if (berria != EtsaiEgoera.Eraso)
            {
                return;
            }

            _erasoHasiera = Time.time;
            _txistua = false;
            Abisuak++;
            Soinua("Audioa/A12/Ustela/Erasoa_" + (Abisuak % 2 + 1), 1.12f, 0.9f);
        }

        private void Hilda(Etsaia e)
        {
            Abisua = 0f;
            Distira(0f);
            BarraEzkutatu();
        }

        private void Update()
        {
            if (_etsaia == null)
            {
                return;
            }

            float t = Time.time - _erasoHasiera;
            float u;
            if (t <= _kolpeUnea)
            {
                // Abisua: lehen erdian ahul, gero bizkor (beherakoa iristen ari dela).
                u = Mathf.Clamp01(t / _kolpeUnea);
                u = 0.15f + 0.85f * u * u;
            }
            else
            {
                if (!_txistua && t < _kolpeUnea + 0.3f)
                {
                    _txistua = true;
                    Soinua("Audioa/A12/Katana/Katana_Kontra_Txistua", 0.68f, 0.85f);
                }

                u = Mathf.Clamp01(1f - (t - _kolpeUnea) / 0.35f);
            }

            Abisua = _etsaia.Bizirik ? u : 0f;
            Distira(Abisua);
            BarraEguneratu();
        }

        private void Distira(float u)
        {
            _mpb ??= new MaterialPropertyBlock();
            foreach (Renderer r in _buruak)
            {
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmisioaId, Gorria * (u * 3.2f));
                r.SetPropertyBlock(_mpb);
            }

            if (_argia != null)
            {
                _argia.intensity = u * 1.1f;
            }
        }

        private void BarraEguneratu()
        {
            Proba.EsploratzaileKontrola j = Jokalaria();
            bool ikusgai = _etsaia.Bizirik && j != null && Vector3.Distance(j.transform.position, transform.position) < 30f;
            if (ikusgai || _barra)
            {
                float e = _etsaia.Bizitza != null && _etsaia.Bizitza.Gehienez > 0f ? _etsaia.Bizitza.Unekoa / _etsaia.Bizitza.Gehienez : 0f;
                BorrokaHud.Azkena?.NagusiBarra(Izena, e, 1, ikusgai);
                _barra = ikusgai;
            }
        }

        private void BarraEzkutatu()
        {
            if (_barra)
            {
                BorrokaHud.Azkena?.NagusiBarra(Izena, 0f, 1, false);
                _barra = false;
            }
        }

        private Proba.EsploratzaileKontrola _jokalaria;

        private Proba.EsploratzaileKontrola Jokalaria()
        {
            if (_jokalaria == null)
            {
                _jokalaria = FindAnyObjectByType<Proba.EsploratzaileKontrola>();
            }

            return _jokalaria;
        }

        private void Soinua(string bidea, float tonua, float bolumena)
        {
            AudioClip k = Resources.Load<AudioClip>(bidea);
            if (k == null)
            {
                return;
            }

            var o = new GameObject("Soinua_Aizkora");
            o.transform.position = transform.position + Vector3.up * 1.5f;
            var s = o.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 24f;
            s.dopplerLevel = 0f;
            s.pitch = tonua;
            s.PlayOneShot(k, bolumena * Jokoa.JokoAukerak.Efektuak);
            Destroy(o, k.length / Mathf.Max(0.1f, tonua) + 0.2f);
        }
    }
}
