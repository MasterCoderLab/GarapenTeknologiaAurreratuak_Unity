namespace Eclipse.Efektuak
{
    /// <summary>A14.4: kasko-argiaren modua (AUKERAK).</summary>
    public enum KaskoArgiModua
    {
        /// <summary>Ilunegi dagoenean pizten da (atalase bereiziak eta atzerapen txiki bat); teklak/mandoak eskuz gainidatz dezake.</summary>
        Automatikoa = 0,

        /// <summary>F edo gurutzea ↓ bakarrik (A8–A13ko portaera).</summary>
        Eskuzkoa = 1,

        /// <summary>Beti itzalita (teklak ez du pizten).</summary>
        Itzalita = 2,
    }

    /// <summary>
    /// A14.4: kasko-argiaren erabakia, logika hutsa (EditMode testekin). Sarrera: inguruaren argitasuna (luminantzia erlatiboa, kasko-argia
    /// kanpo) eta denbora. Modu automatikoan histeresia: <see cref="PiztuAtalasea"/>-tik behera <see cref="PiztuAtzerapena"/> segundoz → piztu;
    /// <see cref="ItzaliAtalasea"/>-tik gora <see cref="ItzaliAtzerapena"/> segundoz → itzali. Bien artean ez da aldatzen (keinurik ez).
    /// Eskuzko sakatze batek erabaki automatikoa gainidazten du, erabaki automatikoa bera aldatu arte (adib. gela argitsu batera sartu arte).
    /// </summary>
    public sealed class KaskoArgiLogika
    {
        // A14.4 kalibrazioa (M1–M3, 3 688 puntu ibilgarri, InguruArgitasuna): pasilloak eta mantentzea 0,006–0,05; gela ilunak 0,05–0,10;
        // ertainak 0,10–0,16; gela argiak (kontrolak, laborategiak, irteerak) 0,17–0,35. Ilunetan eta ilunabarrean pizten da; argietan bakarrik
        // itzaltzen da; ertainetan aurreko egoera mantentzen da. Itzaltzeko atzerapena luzeagoa: pasilloko lanpara baten azpitik pasatzean ez itzali.
        public const float PiztuAtalasea = 0.085f;
        public const float ItzaliAtalasea = 0.2f;
        public const float PiztuAtzerapena = 0.5f;
        public const float ItzaliAtzerapena = 2.0f;

        private KaskoArgiModua _modua;
        private bool _ilun;
        private bool _gainidatzita;
        private float _denbora;

        public KaskoArgiLogika(KaskoArgiModua modua, float hasierakoArgitasuna, bool eskuzkoHasiera = true)
        {
            _modua = modua;
            _ilun = hasierakoArgitasuna < (PiztuAtalasea + ItzaliAtalasea) * 0.5f;
            Piztuta = modua == KaskoArgiModua.Automatikoa ? _ilun : modua == KaskoArgiModua.Eskuzkoa && eskuzkoHasiera;
        }

        public KaskoArgiModua Modua => _modua;

        /// <summary>Argia piztuta egon behar den (erabakia; trantsizio bisuala MonoBehaviour-ak egiten du).</summary>
        public bool Piztuta { get; private set; }

        /// <summary>Modu automatikoaren azken erabakia (ilun = argia behar da), gainidazketa kontuan hartu gabe.</summary>
        public bool Ilun => _ilun;

        public bool Gainidatzita => _gainidatzita;

        /// <summary>Fotograma bakoitzean (edo laginketa bakoitzean): true itzultzen du egoera aldatu bada.</summary>
        public bool Eguneratu(float dt, float argitasuna)
        {
            bool lehen = Piztuta;
            if (_modua == KaskoArgiModua.Itzalita)
            {
                Piztuta = false;
                return lehen != Piztuta;
            }

            bool aldatzeko = _ilun ? argitasuna > ItzaliAtalasea : argitasuna < PiztuAtalasea;
            _denbora = aldatzeko ? _denbora + dt : 0f;
            if (aldatzeko && _denbora >= (_ilun ? ItzaliAtzerapena : PiztuAtzerapena))
            {
                _ilun = !_ilun;
                _denbora = 0f;
                _gainidatzita = false;
            }

            if (_modua == KaskoArgiModua.Automatikoa && !_gainidatzita)
            {
                Piztuta = _ilun;
            }

            return lehen != Piztuta;
        }

        /// <summary>Tekla/mandoa: eskuzkoan txandakatu; automatikoan txandakatu eta gainidatzi (hurrengo erabaki automatikora arte). Itzalitan: false.</summary>
        public bool Sakatu()
        {
            if (_modua == KaskoArgiModua.Itzalita)
            {
                return false;
            }

            Piztuta = !Piztuta;
            _gainidatzita = _modua == KaskoArgiModua.Automatikoa;
            return true;
        }

        /// <summary>Modua aldatu (AUKERAK, jokoan bertan): automatikora itzultzean gainidazketa kendu eta uneko erabakia hartu.</summary>
        public void ModuaEzarri(KaskoArgiModua modua)
        {
            if (modua == _modua)
            {
                return;
            }

            _modua = modua;
            _gainidatzita = false;
            Piztuta = modua == KaskoArgiModua.Automatikoa ? _ilun : modua == KaskoArgiModua.Eskuzkoa && Piztuta;
        }

        /// <summary>Hurrengo modua zikloan (AUKERAK: &lt; eta &gt;).</summary>
        public static KaskoArgiModua Hurrengoa(KaskoArgiModua m, int norabidea) => (KaskoArgiModua)(((int)m + (norabidea < 0 ? 2 : 1)) % 3);

        public static string Izena(KaskoArgiModua m) => m switch
        {
            KaskoArgiModua.Automatikoa => "AUTOMATIKOA",
            KaskoArgiModua.Eskuzkoa => "ESKUZKOA",
            _ => "ITZALITA",
        };
    }
}
