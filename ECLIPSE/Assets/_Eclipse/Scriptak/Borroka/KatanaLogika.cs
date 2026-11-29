using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>A11: katanaren egoera nagusia.</summary>
    public enum KatanaEgoera
    {
        Gordeta,
        Ateratzen,
        Prest,
        Erasotzen,
        Kargatzen,
        Gordetzen,
    }

    /// <summary>A11: eraso baten fasea: prestatzea (besoa atzera), aktiboa (kolpea jotzen du) eta berreskuratzea.</summary>
    public enum ErasoFasea
    {
        Ezer,
        Prestatzea,
        Aktiboa,
        Berreskuratzea,
    }

    /// <summary>A11: eraso-urrats baten definizioa. Denborak segundotan; irismena metrotan; angelua gradutan (arku osoa).</summary>
    public readonly struct ErasoDef
    {
        public ErasoDef(string izena, float prestatzea, float aktiboa, float berreskuratzea, float kaltea, float irismena, float angelua, float aurrerapena)
        {
            Izena = izena;
            Prestatzea = prestatzea;
            Aktiboa = aktiboa;
            Berreskuratzea = berreskuratzea;
            Kaltea = kaltea;
            Irismena = irismena;
            Angelua = angelua;
            Aurrerapena = aurrerapena;
        }

        public string Izena { get; }

        public float Prestatzea { get; }

        public float Aktiboa { get; }

        public float Berreskuratzea { get; }

        public float Kaltea { get; }

        public float Irismena { get; }

        public float Angelua { get; }

        /// <summary>Fase aktiboan aurrera egiten den distantzia (urrats txiki bat erasoarekin).</summary>
        public float Aurrerapena { get; }

        public float Iraupena => Prestatzea + Aktiboa + Berreskuratzea;
    }

    /// <summary>
    /// A11: katanaren borroka-logika (MonoBehaviour gabe, EditMode-n probatua).
    /// - Ukitu (askatu <see cref="KargaAtalasea"/> baino lehen): eraso arina. Hiru arin kateatu daitezke (konboa): hurrengo ukitua
    ///   erasoan zehar gogoratzen da (bufferra) eta aurrekoaren berreskuratzea hastean abiatzen da.
    /// - Eutsi: kargatzen hasten da; askatzean eraso astuna, kaltea kargaren araberakoa. Konbo baten erdian eutsiz gero, astuna
    ///   konboaren amaiera da ("x3 + astuna").
    /// - Kolpe bakoitzak helburu bakoitza behin bakarrik jotzen du (<see cref="KolpeaOnartu"/>).
    /// </summary>
    public sealed class KatanaLogika
    {
        public static readonly ErasoDef[] Arinak =
        {
            // Denborak animazioarekin sinkronizatuta (A11: UAL1 Sword_Attack, abiadura eta hasiera-desplazamendua JokalariKatana-n):
            // fase aktiboa = ezpata gorputzaren aurretik igarotzen den tartea (klipean ~%33-%50).
            new ErasoDef("Arina1", 0.16f, 0.14f, 0.28f, 30f, 2.1f, 120f, 0.30f),
            new ErasoDef("Arina2", 0.12f, 0.12f, 0.28f, 30f, 2.1f, 120f, 0.30f),
            new ErasoDef("Arina3", 0.21f, 0.16f, 0.40f, 42f, 2.3f, 150f, 0.55f),
        };

        public static readonly ErasoDef Astuna = new ErasoDef("Astuna", 0.15f, 0.19f, 0.50f, 50f, 2.5f, 160f, 1.10f);

        /// <summary>
        /// A12.1: kontraerasoa (parada baten ondoren bakarrik): UAL2 Sword_Heavy_Combo-ren goranzko tajua (n 0,19–0,36, abiadura 1,3):
        /// prestatze laburra, irismen eta kalte handiagoak. Helburua beti txunditzen du (JokalariKatana).
        /// </summary>
        public static readonly ErasoDef Kontra = new ErasoDef("Kontra", 0.2f, 0.14f, 0.36f, 75f, 2.4f, 160f, 0.7f);

        /// <summary>Kontraerasoaren urrats-zenbakia.</summary>
        public const int KontraUrratsa = 4;

        /// <summary>Eutsi denbora hau (s): ukitua ez da, karga da.</summary>
        public const float KargaAtalasea = 0.3f;

        /// <summary>Karga osoa (s).</summary>
        public const float KargaGehienez = 1.0f;

        /// <summary>Karga osoarekin eraso astunari gehitzen zaion kaltea.</summary>
        public const float KargaKalteGehigarria = 30f;

        /// <summary>Karga osoan honenbeste gehiago eutsiz gero, berez askatzen da.</summary>
        public const float KargaEutsiGehienez = 0.8f;

        public const float AteraDenbora = 0.45f;
        public const float GordeDenbora = 0.4f;

        public KatanaEgoera Egoera { get; private set; } = KatanaEgoera.Gordeta;

        /// <summary>Uneko erasoa: 0..2 arinak, 3 astuna; -1 erasorik ez.</summary>
        public int Urratsa { get; private set; } = -1;

        public ErasoFasea Fasea { get; private set; } = ErasoFasea.Ezer;

        /// <summary>Karga, 0..1 (kargatzen ari denean edo eraso astunean).</summary>
        public float Karga { get; private set; }

        /// <summary>Eraso berri bakoitzean handitzen da (kolpe-erregistroa berrabiarazteko eta probetarako).</summary>
        public int ErasoZenbakia { get; private set; }

        /// <summary>Uneko erasoaren definizioa (erasorik ez badago, lehen arina).</summary>
        public ErasoDef UnekoErasoa => Urratsa == 3 ? Astuna : Urratsa == KontraUrratsa ? Kontra : Arinak[Mathf.Clamp(Urratsa, 0, Arinak.Length - 1)];

        /// <summary>Uneko erasoaren kaltea (astunean, karga barne).</summary>
        public float UnekoKaltea => Urratsa == 3 ? Astuna.Kaltea + Karga * KargaKalteGehigarria : UnekoErasoa.Kaltea;

        /// <summary>A12.1: blokeoa hasi daiteke (prest, kargatzen edo eraso baten berreskuratzean).</summary>
        public bool BlokeatuDaiteke => Egoera == KatanaEgoera.Prest || Egoera == KatanaEgoera.Kargatzen
                                       || (Egoera == KatanaEgoera.Erasotzen && Fasea == ErasoFasea.Berreskuratzea);

        /// <summary>A12.1: blokeoak karga edo berreskuratzea eteten ditu (prest-era). False: ezin da orain (prestatzea edo fase aktiboa).</summary>
        public bool Eten(float t)
        {
            if (Egoera == KatanaEgoera.Prest)
            {
                return true;
            }

            if (!BlokeatuDaiteke)
            {
                return false;
            }

            Garbitu();
            EgoeraAldatu(KatanaEgoera.Prest, t);
            return true;
        }

        /// <summary>A12.1: kontraerasoa abiatu (parada ondoren; JokalariKatana-k egiaztatzen du leihoa). Prest dagoenean bakarrik.</summary>
        public bool KontraerasoaAbiatu(float t)
        {
            if (Egoera != KatanaEgoera.Prest)
            {
                return false;
            }

            Garbitu();
            ErasoaAbiatu(KontraUrratsa, t);
            return true;
        }

        /// <summary>Mugimendu-abiaduraren biderkatzailea (kontrolatzaileak aplikatzen du).</summary>
        public float MugimenduBiderkatzailea => Egoera switch
        {
            KatanaEgoera.Erasotzen => Fasea == ErasoFasea.Berreskuratzea ? 0.55f : 0.25f,
            KatanaEgoera.Kargatzen => 0.45f,
            KatanaEgoera.Ateratzen => 0.8f,
            KatanaEgoera.Gordetzen => 0.85f,
            _ => 1f,
        };

        /// <summary>Fase aktiboan aurrera egiteko abiadura (m/s); bestela 0.</summary>
        public float AurrerapenAbiadura => Egoera == KatanaEgoera.Erasotzen && Fasea == ErasoFasea.Aktiboa && UnekoErasoa.Aktiboa > 0f
            ? UnekoErasoa.Aurrerapena / UnekoErasoa.Aktiboa
            : 0f;

        /// <summary>Uneko egoera edo fasean igarotako denbora (s).</summary>
        public float FaseDenbora(float t) => t - _faseHasiera;

        /// <summary>Eraso bat hasi da (urratsa: 0..2 arinak, 3 astuna).</summary>
        public event Action<int> ErasoaHasi;

        /// <summary>Fase aktiboa hasi da: kolpeak jotzen hasten dira.</summary>
        public event Action AktiboaHasi;

        public event Action AktiboaAmaitu;

        private readonly HashSet<int> _jotakoak = new HashSet<int>();
        private float _faseHasiera;
        private float _sakatzeHasiera;
        private bool _zainSakatzea;
        private bool _hurrengoArina;
        private bool _hurrengoKarga;

        /// <summary>Katana atera (gordeta dagoenean). False: ezin da orain.</summary>
        public bool Atera(float t)
        {
            if (Egoera != KatanaEgoera.Gordeta && Egoera != KatanaEgoera.Gordetzen)
            {
                return false;
            }

            EgoeraAldatu(KatanaEgoera.Ateratzen, t);
            return true;
        }

        /// <summary>Katana gorde. Erasoa edo karga bertan behera geratzen dira.</summary>
        public bool Gorde(float t)
        {
            if (Egoera == KatanaEgoera.Gordeta || Egoera == KatanaEgoera.Gordetzen)
            {
                return false;
            }

            if (Fasea == ErasoFasea.Aktiboa)
            {
                AktiboaAmaitu?.Invoke();
            }

            Garbitu();
            EgoeraAldatu(KatanaEgoera.Gordetzen, t);
            return true;
        }

        /// <summary>Berehala gorde (heriotza, misio-aldaketa): gertaerarik gabe.</summary>
        public void Berrezarri()
        {
            Garbitu();
            Egoera = KatanaEgoera.Gordeta;
        }

        /// <summary>Kolpe bat onartu: helburu bakoitza behin bakarrik eraso bakoitzean, eta fase aktiboan bakarrik.</summary>
        public bool KolpeaOnartu(int helburuId) => Egoera == KatanaEgoera.Erasotzen && Fasea == ErasoFasea.Aktiboa && _jotakoak.Add(helburuId);

        /// <summary>
        /// Fotograma bakoitzean: <paramref name="sakatu"/> botoia fotograma honetan sakatu da, <paramref name="eutsi"/> sakatuta dago,
        /// <paramref name="askatu"/> fotograma honetan askatu da.
        /// </summary>
        public void Eguneratu(float t, bool sakatu, bool eutsi, bool askatu)
        {
            if (sakatu)
            {
                _sakatzeHasiera = t;
                _zainSakatzea = true;
            }

            switch (Egoera)
            {
                case KatanaEgoera.Ateratzen:
                    if (FaseDenbora(t) >= AteraDenbora)
                    {
                        EgoeraAldatu(KatanaEgoera.Prest, t);
                        Prest(t, eutsi, askatu);
                    }

                    break;
                case KatanaEgoera.Gordetzen:
                    if (FaseDenbora(t) >= GordeDenbora)
                    {
                        EgoeraAldatu(KatanaEgoera.Gordeta, t);
                    }

                    _zainSakatzea = false;
                    break;
                case KatanaEgoera.Prest:
                    Prest(t, eutsi, askatu);
                    break;
                case KatanaEgoera.Erasotzen:
                    Erasotzen(t, eutsi, askatu);
                    break;
                case KatanaEgoera.Kargatzen:
                    Karga = Mathf.Clamp01(FaseDenbora(t) / KargaGehienez);
                    if (askatu || !eutsi || FaseDenbora(t) >= KargaGehienez + KargaEutsiGehienez)
                    {
                        _zainSakatzea = false;
                        ErasoaAbiatu(3, t);
                    }

                    break;
                default:
                    _zainSakatzea = false;
                    break;
            }
        }

        /// <summary>Gertu dago helburua erasoaren arkuan? Plano horizontalean irismena eta angelua; altueran tarte bat.</summary>
        public static bool ArkuanDago(Vector3 jatorria, Vector3 aurrera, Vector3 helburua, float irismena, float angelua, float altueraTartea = 1.6f)
        {
            Vector3 d = helburua - jatorria;
            if (Mathf.Abs(d.y) > altueraTartea)
            {
                return false;
            }

            d.y = 0f;
            aurrera.y = 0f;
            float dist = d.magnitude;
            if (dist > irismena)
            {
                return false;
            }

            // Oso gertu (gorputzen barruan): beti barruan.
            if (dist < 0.35f || aurrera.sqrMagnitude < 1e-6f)
            {
                return true;
            }

            return Vector3.Angle(aurrera, d) <= angelua * 0.5f;
        }

        private void Prest(float t, bool eutsi, bool askatu)
        {
            if (_hurrengoKarga)
            {
                _hurrengoKarga = false;
                EgoeraAldatu(KatanaEgoera.Kargatzen, t);
                return;
            }

            if (_hurrengoArina)
            {
                _hurrengoArina = false;
                ErasoaAbiatu(0, t);
                return;
            }

            if (!_zainSakatzea)
            {
                return;
            }

            if (askatu || !eutsi)
            {
                _zainSakatzea = false;
                ErasoaAbiatu(0, t);
            }
            else if (t - _sakatzeHasiera >= KargaAtalasea)
            {
                _zainSakatzea = false;
                EgoeraAldatu(KatanaEgoera.Kargatzen, t);
            }
        }

        private void Erasotzen(float t, bool eutsi, bool askatu)
        {
            // Sarrera erasoan zehar: ukitua → hurrengo arina; eutsia → karga (konboaren amaiera).
            if (_zainSakatzea && Urratsa != 3)
            {
                if (askatu || !eutsi)
                {
                    _zainSakatzea = false;
                    _hurrengoArina = true;
                    _hurrengoKarga = false;
                }
                else if (t - _sakatzeHasiera >= KargaAtalasea)
                {
                    _zainSakatzea = false;
                    _hurrengoKarga = true;
                    _hurrengoArina = false;
                }
            }

            ErasoDef d = UnekoErasoa;
            float denbora = FaseDenbora(t);
            if (Fasea == ErasoFasea.Prestatzea && denbora >= d.Prestatzea)
            {
                FaseaAldatu(ErasoFasea.Aktiboa, _faseHasiera + d.Prestatzea);
                AktiboaHasi?.Invoke();
                denbora = FaseDenbora(t);
            }

            if (Fasea == ErasoFasea.Aktiboa && denbora >= d.Aktiboa)
            {
                FaseaAldatu(ErasoFasea.Berreskuratzea, _faseHasiera + d.Aktiboa);
                AktiboaAmaitu?.Invoke();
                denbora = FaseDenbora(t);
            }

            if (Fasea != ErasoFasea.Berreskuratzea)
            {
                return;
            }

            // Konbo-leihoa: berreskuratzea hastean, eskatutako hurrengoa abiatzen da (berreskuratzearen gainerakoa ezeztatuta).
            if (_hurrengoKarga && Urratsa != 3)
            {
                _hurrengoKarga = false;
                _hurrengoArina = false;
                EgoeraAldatu(KatanaEgoera.Kargatzen, t);
                return;
            }

            if (_hurrengoArina && Urratsa >= 0 && Urratsa < Arinak.Length - 1)
            {
                _hurrengoArina = false;
                ErasoaAbiatu(Urratsa + 1, t);
                return;
            }

            if (denbora >= d.Berreskuratzea)
            {
                // Konboaren amaiera (hirugarrena edo astuna): ukitu bat gogoratzen bada, konbo berria hasten da Prest-etik.
                Urratsa = -1;
                Fasea = ErasoFasea.Ezer;
                EgoeraAldatu(KatanaEgoera.Prest, t);
            }
        }

        private void ErasoaAbiatu(int urratsa, float t)
        {
            Egoera = KatanaEgoera.Erasotzen;
            Urratsa = urratsa;
            if (urratsa != 3)
            {
                Karga = 0f;
            }

            _jotakoak.Clear();
            ErasoZenbakia++;
            FaseaAldatu(ErasoFasea.Prestatzea, t);
            ErasoaHasi?.Invoke(urratsa);
        }

        private void EgoeraAldatu(KatanaEgoera egoera, float t)
        {
            Egoera = egoera;
            _faseHasiera = t;
            if (egoera != KatanaEgoera.Erasotzen)
            {
                Fasea = ErasoFasea.Ezer;
                if (egoera != KatanaEgoera.Kargatzen)
                {
                    Urratsa = -1;
                }
            }

            if (egoera == KatanaEgoera.Kargatzen)
            {
                Karga = 0f;
            }
        }

        private void FaseaAldatu(ErasoFasea fasea, float t)
        {
            Fasea = fasea;
            _faseHasiera = t;
        }

        private void Garbitu()
        {
            _zainSakatzea = false;
            _hurrengoArina = false;
            _hurrengoKarga = false;
            _jotakoak.Clear();
            Urratsa = -1;
            Fasea = ErasoFasea.Ezer;
            Karga = 0f;
        }
    }
}
