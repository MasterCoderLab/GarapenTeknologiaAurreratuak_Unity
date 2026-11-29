namespace Eclipse.Borroka
{
    /// <summary>
    /// A12.9: Esperimentua 004 nagusiaren logika hutsa (MonoBehaviour gabe; EditMode probak). Esperimentua004-k erabiltzen du:
    /// - Faseak bizitzaren arabera (66 % / 33 %).
    /// - Gainkarga: EMP-aren kaltea ×5 edonon eta ahulezietakoa ×2 metatzen dira; <see cref="GainkargaMuga"/>-ra iristean lurrera, eta
    ///   <see cref="GainkargaTartea"/> s itxaron behar da berriz gainkargatzeko (blokeo-katerik ez).
    /// - Parada: lehenengoak lurrera botatzen du (<see cref="ParadaLuzea"/> s, nukleoa agerian); <see cref="ParadaTartea"/> s barruan beste bat
    ///   egiten bada, dardara laburra bakarrik (<see cref="ParadaLaburra"/> s), agerian jarri gabe.
    /// - Kalte-biderkatzaileak: gorputz trinkoa (katana ×1,3, tiroak ×0,6); agerian (lurrean) katana ×1,8 eta tiroak ×1,4 gehiago;
    ///   babestuta (jokalaria eremutik kanpo edo hilda) dena ×0,2.
    /// </summary>
    public sealed class NagusiLogika
    {
        public const float GainkargaMuga = 200f;
        public const float GainkargaTartea = 12f;
        public const float EmpBiderkatzailea = 5f;
        public const float AhuleziaBiderkatzailea = 2f;
        public const float ParadaTartea = 5f;
        public const float ParadaLuzea = 1.8f;
        public const float ParadaLaburra = 0.6f;
        public const float KatanaOinarria = 1.3f;
        public const float TiroOinarria = 0.6f;
        public const float KatanaAgerian = 1.8f;
        public const float TiroAgerian = 1.4f;
        public const float Babesa = 0.2f;

        private float _hurrengoGainkarga = float.NegativeInfinity;
        private float _hurrengoParada = float.NegativeInfinity;

        /// <summary>Metatutako gainkarga (0 .. muga).</summary>
        public float Gainkarga { get; private set; }

        /// <summary>Fasea (1-3) bizitzaren ehunekoaren arabera (0..1).</summary>
        public static int FaseaKalkulatu(float ehunekoa) => ehunekoa > 0.66f ? 1 : ehunekoa > 0.33f ? 2 : 3;

        /// <summary>
        /// Kalte bat gainkargara gehitu. True: muga gainditu da eta tartea igaro da → lurrera bota (gainkarga hutsik geratzen da).
        /// </summary>
        public bool GainkargaGehitu(float kaltea, bool emp, bool ahulezia, float orain)
        {
            if (kaltea <= 0f)
            {
                return false;
            }

            float gehitu = (emp ? kaltea * EmpBiderkatzailea : 0f) + (ahulezia ? kaltea * AhuleziaBiderkatzailea : 0f);
            if (gehitu <= 0f)
            {
                return false;
            }

            Gainkarga += gehitu;
            if (Gainkarga < GainkargaMuga || orain < _hurrengoGainkarga)
            {
                if (Gainkarga > GainkargaMuga)
                {
                    Gainkarga = GainkargaMuga;
                }

                return false;
            }

            Gainkarga = 0f;
            _hurrengoGainkarga = orain + GainkargaTartea;
            return true;
        }

        /// <summary>Parada baten ondorioa: iraupena eta nukleoa agerian geratzen den.</summary>
        public (float Iraupena, bool Agerian) Parada(float orain)
        {
            if (orain >= _hurrengoParada)
            {
                _hurrengoParada = orain + ParadaTartea;
                return (ParadaLuzea, true);
            }

            return (ParadaLaburra, false);
        }

        /// <summary>Katanaren eta tiroen biderkatzaileak (Etsaia.BiderkatzaileakEzarri).</summary>
        public static (float Katana, float Tiroa) Biderkatzaileak(bool agerian, bool babestuta)
        {
            float b = babestuta ? Babesa : 1f;
            return (KatanaOinarria * (agerian ? KatanaAgerian : 1f) * b, TiroOinarria * (agerian ? TiroAgerian : 1f) * b);
        }
    }
}
