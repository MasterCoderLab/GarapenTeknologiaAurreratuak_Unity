using Eclipse.Borroka;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Npc
{
    /// <summary>
    /// A12.8: soldadu aliatu baten eskolta-modua (NpcKontrola-ren gainean). Jokalaria <see cref="_aktibazioErradioa"/> barruan dagoenean batzen da
    /// (komunikazioa), eta orduan:
    /// - Mehatxurik gabe: jokalariaren atzean eta alboan (2,8 m atzean, ±1,6 m alboan) jarraitzen dio NavMesh bidez; urrun badago korrika.
    ///   Jokalaria oso hurbil badago (pasabidea oztopatzen), alde batera egiten du.
    /// - Mehatxuarekin: NpcKontrola-ren borroka-logika (begiratu, tiro; kaltea mugatua: azken kolpea jokalariarena da).
    /// - Geldialdi-eremua (adib. M3-ko azken borrokaren sarrera): eutsi puntu batean eta 8 m-tik gorako mehatxuei ez tiro egin (azken borroka
    ///   jokalariarena da).
    /// Aliatuak ez dira inoiz misioaren baldintza: hiltzen badira, misioak jarraitzen du.
    /// </summary>
    public sealed class NpcLaguna : MonoBehaviour
    {
        private const float AtzeraDistantzia = 2.8f;
        private const float AlboDistantzia = 1.6f;

        private NpcKontrola _npc;
        private int _aldea = 1;
        private Vector3 _aktibazioa;
        private float _aktibazioErradioa = 9f;
        private Bounds _geldiEremua;
        private bool _geldiEremuaDu;
        private Vector3[] _geldiPuntuak = new Vector3[0];
        private string _batuLerroa;
        private float _hurrengoBidea;
        private Etsaia _azkenMehatxua;
        private float _azkenBorroka = float.NegativeInfinity;
        private bool _garbiEsanda = true;
        private Light _lanpara;

        /// <summary>A12.12: lanpararen intentsitatea eta irismena (fokua, bularrean, aurrera).</summary>
        public const float LanparaIntentsitatea = 3.2f;
        public const float LanparaIrismena = 12f;

        /// <summary>"A" edo "B" (ahotsa eta azpitituluaren izena).</summary>
        public string Soldadua { get; private set; } = "A";

        public bool Aktibo { get; private set; }

        public bool Geldirik { get; private set; }

        public NpcKontrola Npc => _npc;

        public void Konfiguratu(NpcKontrola npc, string soldadua, int aldea, Vector3 aktibazioa, float erradioa, string batuLerroa, Bounds? geldiEremua, Vector3[] geldiPuntuak)
        {
            _npc = npc;
            Soldadua = soldadua;
            _aldea = aldea >= 0 ? 1 : -1;
            _aktibazioa = aktibazioa;
            _aktibazioErradioa = erradioa;
            _batuLerroa = batuLerroa;
            _geldiEremuaDu = geldiEremua.HasValue;
            _geldiEremua = geldiEremua ?? default;
            _geldiPuntuak = geldiPuntuak ?? new Vector3[0];
            npc.Laguna = this;
            Efektuak.PertsonaiArgiak.Markatu(gameObject);
            Lanpara();
        }

        /// <summary>
        /// A12.12: aliatuaren lanpara diegetikoa (bularrean, aurrera begira, itzal leunekin): ilunpean aliatuak etsaietatik bereizten dira (etsaiek
        /// ez dute argirik; soldadu ustelak argi gorri txiki bat) eta borrokaren eremua tokian-tokian argitzen da, argiztapen orokorra ukitu gabe.
        /// </summary>
        private void Lanpara()
        {
            if (_lanpara != null)
            {
                return;
            }

            Animator an = GetComponentInChildren<Animator>();
            Transform bularra = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest) : null;
            var o = new GameObject("AliatuLanpara") { layer = 2 };
            o.transform.SetParent(bularra != null ? bularra : transform, false);
            o.transform.position = (bularra != null ? bularra.position : transform.position + Vector3.up * 1.35f) + transform.forward * 0.3f + Vector3.up * 0.08f;
            o.transform.rotation = Quaternion.LookRotation(transform.forward + Vector3.down * 0.15f);
            _lanpara = o.AddComponent<Light>();
            _lanpara.type = LightType.Spot;
            _lanpara.color = new Color(0.85f, 0.93f, 1f);
            _lanpara.intensity = LanparaIntentsitatea;
            _lanpara.range = LanparaIrismena;
            _lanpara.spotAngle = 56f;
            _lanpara.innerSpotAngle = 24f;
            _lanpara.shadows = LightShadows.Soft;
            _lanpara.shadowStrength = 0.8f;
            _lanpara.shadowNearPlane = 0.2f;
            _lanpara.renderMode = LightRenderMode.ForcePixel;
        }

        private void LateUpdate()
        {
            // Hilda: lanpara itzali.
            if (_lanpara != null && _lanpara.enabled && _npc != null && !_npc.Bizirik)
            {
                _lanpara.enabled = false;
            }
        }

        /// <summary>
        /// NpcKontrola-k deitzen du mehatxurik ez dagoenean: true bada, mugimendua honek kudeatu du (Jokatu ez da exekutatzen).
        /// </summary>
        public bool Mugitu(Transform jokalaria)
        {
            if (_npc == null || jokalaria == null || !_npc.Bizirik)
            {
                return false;
            }

            Vector3 j = jokalaria.position;
            if (!Aktibo)
            {
                if (Horizontala(j - _aktibazioa).magnitude > _aktibazioErradioa)
                {
                    return false;
                }

                Aktibo = true;
                LagunAhotsak.Esan(this, _batuLerroa);
                Debug.Log($"ECL_NPC_LAGUNA_BATUA {name}");
            }

            if (Geldirik)
            {
                Vector3 eutsi = EutsiPuntua();
                if (Horizontala(eutsi - transform.position).magnitude > 0.6f)
                {
                    _npc.LagunJoan(eutsi, false);
                }
                else
                {
                    _npc.LagunGelditu(j);
                }

                GarbiEgiaztatu();
                return true;
            }

            float d = Horizontala(j - transform.position).magnitude;
            Vector3 aurrea = Horizontala(jokalaria.forward).normalized;
            Vector3 eskuina = Vector3.Cross(Vector3.up, aurrea);
            // Jokalaria gainean (pasabidea oztopatzen): alde batera egin.
            if (d < 1.3f)
            {
                Vector3 alde = transform.position + eskuina * (_aldea * 1.6f) - aurrea * 0.6f;
                if (NavMesh.SamplePosition(alde, out NavMeshHit h, 1.2f, NavMesh.AllAreas))
                {
                    _npc.LagunJoan(h.position, false);
                    return true;
                }
            }

            if (d > 3.4f && Time.time >= _hurrengoBidea)
            {
                _hurrengoBidea = Time.time + 0.3f;
                Vector3 lekua = j - aurrea * AtzeraDistantzia + eskuina * (_aldea * AlboDistantzia);
                if (!NavMesh.SamplePosition(lekua, out NavMeshHit h, 2f, NavMesh.AllAreas))
                {
                    NavMesh.SamplePosition(j, out h, 2f, NavMesh.AllAreas);
                }

                _npc.LagunJoan(h.position, d > 6.5f);
            }
            else if (d <= 3.4f)
            {
                _npc.LagunGelditu(transform.position + aurrea * 4f);
            }

            GarbiEgiaztatu();
            return true;
        }

        /// <summary>
        /// Fotograma bakoitzean (NpcKontrola, borrokan ere): jokalaria geldialdi-eremuan sartu bada, eutsi (geroztik ez du jarraitzen; 8 m-tik
        /// gorako mehatxuei ez die tiro egiten).
        /// </summary>
        public void GeldiEgiaztatu(Transform jokalaria)
        {
            if (!Aktibo || Geldirik || !_geldiEremuaDu || jokalaria == null)
            {
                return;
            }

            Vector3 j = jokalaria.position;
            if (_geldiEremua.Contains(new Vector3(j.x, _geldiEremua.center.y, j.z)))
            {
                Geldirik = true;
                LagunAhotsak.Esan(this, "geratu_m3");
                Debug.Log($"ECL_NPC_LAGUNA_GELDIRIK {name}");
            }
        }

        /// <summary>Mehatxu berria ikusi du (NpcKontrola-k jakinarazten du): mota bakoitzeko oharra.</summary>
        public void MehatxuaIkusi(Etsaia mehatxua)
        {
            if (!Aktibo || mehatxua == null || mehatxua == _azkenMehatxua)
            {
                return;
            }

            _azkenMehatxua = mehatxua;
            _azkenBorroka = Time.time;
            _garbiEsanda = false;
            EtsaiFamiliaOsagaia f = mehatxua.GetComponent<EtsaiFamiliaOsagaia>();
            string lerroa = f == null ? "creep" : f.Familia == EtsaiFamilia.SoldaduUstela ? "ustela" : f.Familia == EtsaiFamilia.Infektatua ? "infektatuak" : "kontaktua";
            LagunAhotsak.Esan(this, lerroa);
        }

        public void Borrokan() => _azkenBorroka = Time.time;

        public void Zauritua() => LagunAhotsak.Esan(this, "zauritua_" + Soldadua);

        public void JokalariakJo() => LagunAhotsak.Esan(this, "tiro_ez");

        public void Hilda()
        {
            foreach (NpcLaguna l in FindObjectsByType<NpcLaguna>(FindObjectsInactive.Exclude))
            {
                if (l != this && l.Aktibo && l._npc != null && l._npc.Bizirik)
                {
                    LagunAhotsak.Esan(l, "erori_" + l.Soldadua);
                    break;
                }
            }
        }

        private void GarbiEgiaztatu()
        {
            // "Garbi": 5 s borrokarik gabe eta 20 m-ra mehatxu bizirik gabe.
            Etsaia m = _npc != null ? _npc.Mehatxua : null;
            bool mehatxua = m != null && m.Bizirik && Vector3.Distance(m.transform.position, transform.position) < 20f;
            if (mehatxua)
            {
                _azkenBorroka = Time.time;
            }

            if (!_garbiEsanda && Time.time - _azkenBorroka > 5f)
            {
                _garbiEsanda = true;
                LagunAhotsak.Esan(this, "garbi");
            }
        }

        private Vector3 EutsiPuntua()
        {
            Vector3 onena = transform.position;
            float min = float.MaxValue;
            foreach (Vector3 p in _geldiPuntuak)
            {
                float d = (p - transform.position).sqrMagnitude;
                if (d < min)
                {
                    min = d;
                    onena = p;
                }
            }

            return onena + Vector3.Cross(Vector3.up, Vector3.forward) * (_aldea * 0.8f);
        }

        private static Vector3 Horizontala(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
