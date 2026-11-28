using Eclipse.Jokoa;
using Eclipse.Proba;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11.11: irakaslearen jarrera jokalaria hurbiltzean: arbelean idazten dago; jokalaria Hurbil metrora iristean idazteari uzten dio,
    /// besoak gurutzatu ("Begira" parametroa) eta harengana biratzen da (leunki), marmar labur batekin (silabak, behin hurbilketa bakoitzeko);
    /// urruntzean (Urrun) arbelera itzultzen da. Elkarrizketan edo eraldatu ondoren ez du ezer egiten (NpcElkarrizketa eta IrakasleEtsaia).
    /// </summary>
    public sealed class IrakasleJarrera : MonoBehaviour
    {
        private const float Hurbil = 4.2f;
        private const float Urrun = 6f;
        private const float BiraAbiadura = 140f;
        private static readonly int BegiraId = Animator.StringToHash("Begira");

        private Animator _an;
        private NpcElkarrizketa _npc;
        private IrakasleEtsaia _etsaia;
        private EsploratzaileKontrola _jokalaria;
        private Quaternion _arbela;
        private bool _begira;
        private bool _parametroa;

        /// <summary>Probetarako: jokalariari begira dago.</summary>
        public bool Begira => _begira;

        private void Start()
        {
            _an = GetComponentInChildren<Animator>();
            _npc = GetComponent<NpcElkarrizketa>();
            _etsaia = GetComponent<IrakasleEtsaia>();
            _arbela = transform.rotation;
            if (_an != null)
            {
                foreach (AnimatorControllerParameter p in _an.parameters)
                {
                    _parametroa |= p.nameHash == BegiraId && p.type == AnimatorControllerParameterType.Bool;
                }
            }
        }

        private void Update()
        {
            if ((_etsaia != null && _etsaia.Eraldatuta) || (_npc != null && _npc.HitzEgiten) || NarratibaKudeatzailea.Irekita)
            {
                return;
            }

            _jokalaria ??= FindAnyObjectByType<EsploratzaileKontrola>();
            if (_jokalaria == null)
            {
                return;
            }

            Vector3 d = _jokalaria.transform.position - transform.position;
            d.y = 0f;
            float distantzia = d.magnitude;
            if (!_begira && distantzia < Hurbil)
            {
                _begira = true;
                Marmarra();
            }
            else if (_begira && distantzia > Urrun)
            {
                _begira = false;
            }

            if (_parametroa)
            {
                _an.SetBool(BegiraId, _begira);
            }

            Quaternion helburua = _begira && distantzia > 0.1f ? Quaternion.LookRotation(d / distantzia) : _arbela;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, helburua, BiraAbiadura * Time.deltaTime);
        }

        /// <summary>Marmar laburra: irakaslearen 2–3 silaba, tonu baxuan (jokalaria ikusi duela adierazteko).</summary>
        private void Marmarra()
        {
            AudioClip[] silabak = SoinuLaguntzailea.Multzoa("Audioa/A11/Ahotsak/Ahotsa_Irakaslea_", 6);
            int n = Random.Range(2, 4);
            for (int i = 0; i < n && silabak.Length > 0; i++)
            {
                SoinuLaguntzailea.Jo2D(silabak[Random.Range(0, silabak.Length)], 0.32f, Random.Range(0.86f, 0.95f), SoinuMota.Ahotsa);
            }
        }
    }
}
