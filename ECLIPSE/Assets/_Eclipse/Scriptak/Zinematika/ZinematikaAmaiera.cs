using Eclipse.Hud;
using Eclipse.Jokoa;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Eclipse.Zinematika
{
    /// <summary>
    /// Amaierako zinematika (07_AmaieraZinematika): PlayableDirector-a amaitzean marka bat idazten du eta Amaituta jartzen du; JokoMenua-k
    /// orduan garaipen-pantaila erakusten du (estatistikak eta HASIERARA botoia).
    /// A11.12: Agintaritzaren azken irrati-mezua (ahotsa badago: Piper bertsioa) azpitituluarekin, 3. segundoan; HypJo-k ez du erantzuten.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class ZinematikaAmaiera : MonoBehaviour
    {
        private const float MezuaNoiz = 3f;
        private const string MezuaBidea = "Audioa/A11/Ahotsak/Ahotsa_Amaiera";
        private const string MezuaTestua = "AGINTARITZA:  HypJo, hemen Agintaritza. Nukleoaren seinalea galdu dugu. Datuak dituzu? Erantzun, HypJo... HypJo?";

        private PlayableDirector _zuzendaria;
        private HudFabrika _f;
        private Text _azpititulua;
        private float _mezuaAmaiera = -1f;
        private bool _mezuaJota;

        public bool Amaituta { get; private set; }

        /// <summary>Probetarako: uneko azpititulua (hutsik, ez badago).</summary>
        public string Azpititulua => _azpititulua != null && _azpititulua.enabled ? _azpititulua.text : string.Empty;

        private void Awake()
        {
            _zuzendaria = GetComponent<PlayableDirector>();
        }

        private void Update()
        {
            if (Amaituta || _zuzendaria.playableAsset == null)
            {
                return;
            }

            // A13.1: amaierako zinematika ere salta daiteke (Esc / Zuriunea / E edo ○ / Options), sarrerakoa bezala: garaipen-pantailara.
            if (_zuzendaria.time > 0.5 && Sarrera.Kontrolak.SakatuEdonon(Sarrera.Ekintza.Saltatu))
            {
                SoinuLaguntzailea.AhotsaGelditu();
                _mezuaJota = true;
                _zuzendaria.time = _zuzendaria.duration;
                _zuzendaria.Evaluate();
                Debug.Log("ECL_ZINEMATIKA_SALTATUTA");
            }

            if (!_mezuaJota && _zuzendaria.time >= MezuaNoiz)
            {
                _mezuaJota = true;
                MezuaJo();
            }

            if (_azpititulua != null && _azpititulua.enabled && Time.time >= _mezuaAmaiera)
            {
                _azpititulua.enabled = false;
            }

            if (_zuzendaria.time >= _zuzendaria.duration - 0.05)
            {
                Amaituta = true;
                if (_azpititulua != null)
                {
                    _azpititulua.enabled = false;
                }

                Debug.Log($"ECL_ZINEMATIKA_AMAITUTA {_zuzendaria.duration:0.0} s");
            }
        }

        private void OnDestroy() => _f?.Dispose();

        private void MezuaJo()
        {
            AudioClip klipa = SoinuLaguntzailea.Klipa(MezuaBidea);
            if (klipa == null)
            {
                return;
            }

            SoinuLaguntzailea.Ahotsa(klipa, 0.95f);
            _f ??= new HudFabrika();
            var o = new GameObject("Amaiera_Azpititulua");
            o.transform.SetParent(transform, false);
            var oihala = o.AddComponent<Canvas>();
            oihala.renderMode = RenderMode.ScreenSpaceOverlay;
            oihala.sortingOrder = 85;
            var es = o.AddComponent<CanvasScaler>();
            es.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            es.referenceResolution = new Vector2(1920f, 1080f);
            es.matchWidthOrHeight = 0.5f;
            _azpititulua = _f.Testua("Azpititulua", o.transform, 30, HudKoloreak.Zuria, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            HudFabrika.Kokatu(_azpititulua.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 90f));
            _azpititulua.text = MezuaTestua;
            _mezuaAmaiera = Time.time + klipa.length + 0.6f;
            Debug.Log($"ECL_ZINEMATIKA_MEZUA {klipa.name} {klipa.length:0.0} s");
        }
    }
}
