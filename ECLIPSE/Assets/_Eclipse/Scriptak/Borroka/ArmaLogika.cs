using System;

namespace Eclipse.Borroka
{
    public enum TiroEmaitza
    {
        /// <summary>Tiroa egin da: bala bat gutxiago kargadorean.</summary>
        Tiro,

        /// <summary>Kargadorea hutsik: klik bat, ez dago tirorik.</summary>
        Hutsik,

        /// <summary>Kadentzia: aurreko tirotik denbora gutxiegi.</summary>
        Itxaron,

        /// <summary>Birkargatzen ari da.</summary>
        Birkargatzen,
    }

    /// <summary>
    /// Arma baten logika hutsa (EMP pistola): kargadorea, erreserba, kadentzia eta birkarga.
    /// Denbora kanpotik ematen da (segundoak), testetan errepikagarria izateko.
    /// </summary>
    public sealed class ArmaLogika
    {
        /// <summary>Kargadorearen tamaina lehenetsia (HUD-aren pipak).</summary>
        public const int KargadoreLehenetsia = 8;

        /// <param name="larrialdiKarga">A9: energia-arma (EMP): erreserbarik gabe, larrialdiko karga motela. Fusilak ez du (balak).</param>
        public ArmaLogika(int kargadorea = KargadoreLehenetsia, int erreserba = 24, int erreserbaGehienez = 64, float kadentzia = 0.3f, float birkargaDenbora = 1.5f,
            bool larrialdiKarga = true)
        {
            if (kargadorea <= 0 || erreserba < 0 || erreserbaGehienez < erreserba || kadentzia < 0f || birkargaDenbora < 0f)
            {
                throw new ArgumentException("Armaren balio baliogabeak");
            }

            KargadoreTamaina = kargadorea;
            Kargadorean = kargadorea;
            Erreserba = erreserba;
            ErreserbaGehienez = erreserbaGehienez;
            Kadentzia = kadentzia;
            BirkargaDenbora = birkargaDenbora;
            LarrialdiKargaDu = larrialdiKarga;
        }

        /// <summary>A9: arma honek larrialdiko karga du (EMP-a bai; fusila ez).</summary>
        public bool LarrialdiKargaDu { get; }

        /// <summary>A9: birkargaren aurrerapena, 0 (hasi berria) – 1 (amaituta); birkargatzen ez badago, 0. Animazio prozeduralerako.</summary>
        public float BirkargaAurrerapena(float orain) =>
            !Birkargatzen || BirkargaDenbora <= 0f ? 0f : Math.Max(0f, Math.Min(1f, 1f - (_birkargaAmaiera - orain) / BirkargaDenbora));

        public int KargadoreTamaina { get; }

        public int Kargadorean { get; private set; }

        public int Erreserba { get; private set; }

        public int ErreserbaGehienez { get; }

        public float Kadentzia { get; }

        public float BirkargaDenbora { get; }

        public bool Birkargatzen => _birkargaAmaiera > 0f;

        /// <summary>A9: energiarik gabe (erreserba hutsik eta kargadorean LarrialdiGehienez baino gutxiago), EMP-ak tiro bat kargatzen du tarte honetan (s).</summary>
        public const float LarrialdiTartea = 6f;

        /// <summary>A9: larrialdiko kargaren muga. Survival horror-a: urria, baina jokalaria ez da inoiz guztiz armarik gabe geratzen (0 / 0).</summary>
        public const int LarrialdiGehienez = 2;

        /// <summary>A9: misio-hasieran bermatutako gutxieneko energia (kargadorea + erreserba).</summary>
        public const int MisioGutxienekoa = 16;

        /// <summary>Larrialdiko karga martxan (HUD-ak erakusteko).</summary>
        public bool LarrialdiKarga => _larrialdiHurrengoa > 0f;

        private float _azkenTiroa = float.NegativeInfinity;
        private float _birkargaAmaiera;
        private float _larrialdiHurrengoa;

        /// <summary>Birkarga amaitzen da denbora iristean; energiarik gabe, larrialdiko karga motela. Fotograma bakoitzean deitu.</summary>
        public void Eguneratu(float orain)
        {
            if (Birkargatzen && orain >= _birkargaAmaiera)
            {
                int behar = KargadoreTamaina - Kargadorean;
                int hartu = Math.Min(behar, Erreserba);
                Kargadorean += hartu;
                Erreserba -= hartu;
                _birkargaAmaiera = 0f;
            }

            if (LarrialdiKargaDu && !Birkargatzen && Erreserba == 0 && Kargadorean < Math.Min(LarrialdiGehienez, KargadoreTamaina))
            {
                if (_larrialdiHurrengoa <= 0f)
                {
                    _larrialdiHurrengoa = orain + LarrialdiTartea;
                }
                else if (orain >= _larrialdiHurrengoa)
                {
                    Kargadorean++;
                    _larrialdiHurrengoa = 0f;
                }
            }
            else
            {
                _larrialdiHurrengoa = 0f;
            }
        }

        /// <summary>A9: gutxieneko energia bermatu (kargadorea + erreserba), erreserbari gehituta. Benetan gehitutakoa itzultzen du.</summary>
        public int GutxienekoaBermatu(int guztira)
        {
            int falta = guztira - (Kargadorean + Erreserba);
            return falta > 0 ? MunizioaGehitu(falta) : 0;
        }

        public TiroEmaitza Tiro(float orain)
        {
            Eguneratu(orain);
            if (Birkargatzen)
            {
                return TiroEmaitza.Birkargatzen;
            }

            if (orain - _azkenTiroa < Kadentzia)
            {
                return TiroEmaitza.Itxaron;
            }

            if (Kargadorean == 0)
            {
                _azkenTiroa = orain;
                return TiroEmaitza.Hutsik;
            }

            Kargadorean--;
            _azkenTiroa = orain;
            return TiroEmaitza.Tiro;
        }

        /// <summary>Birkarga hasi: kargadorea beteta edo erreserba hutsik badago, ez.</summary>
        public bool BirkargaHasi(float orain)
        {
            Eguneratu(orain);
            if (Birkargatzen || Kargadorean == KargadoreTamaina || Erreserba == 0)
            {
                return false;
            }

            _birkargaAmaiera = orain + BirkargaDenbora;
            return true;
        }

        /// <summary>Partida gordetik egoera berrezarri (balioak mugatuta; birkargarik gabe).</summary>
        public void EgoeraEzarri(int kargadorea, int erreserba)
        {
            Kargadorean = Math.Max(0, Math.Min(kargadorea, KargadoreTamaina));
            Erreserba = Math.Max(0, Math.Min(erreserba, ErreserbaGehienez));
        }

        /// <summary>Munizio-kaxa: erreserbara, mugaraino. Benetan gehitutakoa itzultzen du.</summary>
        public int MunizioaGehitu(int kopurua)
        {
            int gehitua = Math.Max(0, Math.Min(kopurua, ErreserbaGehienez - Erreserba));
            Erreserba += gehitua;
            return gehitua;
        }
    }
}
