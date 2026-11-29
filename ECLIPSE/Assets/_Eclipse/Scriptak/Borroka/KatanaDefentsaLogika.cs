using UnityEngine;

namespace Eclipse.Borroka
{
    /// <summary>A12: katanaren defentsa-egoera.</summary>
    public enum DefentsaEgoera
    {
        /// <summary>Ez dago blokeatzen.</summary>
        Ez,
        /// <summary>Goarda altxatuta (botoia sakatuta).</summary>
        Blokeatzen,
        /// <summary>Kolpe bat blokeatu berri du: berreskuratze laburra (goardari eusten dio, ezin du erasotu).</summary>
        Kolpatuta,
        /// <summary>Goarda hautsita (egonkortasuna agortuta): ezin du blokeatu ez erasotu denbora batez.</summary>
        Apurtuta,
    }

    /// <summary>A12: eraso baten aurrean defentsak zer egin duen.</summary>
    public enum DefentsaEmaitza
    {
        /// <summary>Defentsarik ez (ez dago blokeatzen, atzetik edo goarda hautsita): kalte osoa.</summary>
        Ezer,
        /// <summary>Blokeatuta: kaltearen zati txiki bat eta egonkortasun-kostua.</summary>
        Blokeatua,
        /// <summary>Parada zehatza: kalterik ez, erasotzailea txundituta eta kontraerasorako leihoa.</summary>
        Parada,
        /// <summary>Kolpe honek goarda hautsi du: kalte partziala eta jokalaria txundituta.</summary>
        Apurtua,
    }

    /// <summary>
    /// A12.1: katanaren blokeoa, parada zehatza eta kontraerasoaren leihoa (logika hutsa, EditMode-n probatua).
    /// - Blokeoa: aurreko arkuan (<see cref="BlokeoArkua"/>) kaltearen <see cref="BlokeoBiderkatzailea"/> bakarrik iristen da, baina kolpe bakoitzak
    ///   egonkortasuna kentzen du (kaltea × <see cref="EgonkortasunKostua"/>). Agortzean goarda hausten da: ez dago blokeo infinitorik.
    ///   Egonkortasuna kolperik gabe <see cref="BerreskuratzeAtzerapena"/> igaro ondoren berreskuratzen da.
    /// - Parada: blokeoa kolpea iritsi baino <see cref="ParadaLeihoa"/> lehenago (edo gutxiago) hasi bada, gorputz-kolpe baten aurrean.
    ///   Sakatze bakoitzak parada bakarra; eta sakatzeak elkarrengandik <see cref="ParadaBerrikarga"/> tartea behar du (zapaltze
    ///   etengabeak ez du parada ematen). Arrakastak <see cref="KontraLeihoa"/> irekitzen du.
    /// - Atzetik edo arkutik kanpo: ez du babesten.
    /// Balioak 04_BorrokaProba-n neurtuta (A12.1 informea): etsaiaren abisua 0,45 s da (EtsaiEgoeraMakina.KolpeUnea).
    /// </summary>
    public sealed class KatanaDefentsaLogika
    {
        public const float ParadaLeihoa = 0.2f;
        public const float ParadaBerrikarga = 0.35f;
        public const float BlokeoBiderkatzailea = 0.25f;
        public const float ApurtuBiderkatzailea = 0.6f;
        public const float EgonkortasunGehienez = 100f;
        public const float EgonkortasunKostua = 2.2f;
        public const float BerreskuratzeAtzerapena = 1.0f;
        public const float BerreskuratzeAbiadura = 35f;
        public const float KolpatutaDenbora = 0.3f;
        public const float ApurtutaDenbora = 1.2f;
        public const float KontraLeihoa = 0.8f;
        public const float BlokeoArkua = 140f;

        public DefentsaEgoera Egoera { get; private set; } = DefentsaEgoera.Ez;

        public float Egonkortasuna { get; private set; } = EgonkortasunGehienez;

        public float EgonkortasunEhunekoa => Egonkortasuna / EgonkortasunGehienez;

        /// <summary>Goarda altxatuta dago (blokeatzen edo kolpe baten berreskuratzean).</summary>
        public bool Blokeatzen => Egoera == DefentsaEgoera.Blokeatzen || Egoera == DefentsaEgoera.Kolpatuta;

        /// <summary>Uneko blokeoa noiz hasi zen (s).</summary>
        public float BlokeoHasiera { get; private set; } = float.NegativeInfinity;

        public int Paradak { get; private set; }

        public int Blokeoak { get; private set; }

        public int Apurketak { get; private set; }

        /// <summary>Mugimendu-abiaduraren biderkatzailea.</summary>
        public float MugimenduBiderkatzailea => Egoera == DefentsaEgoera.Apurtuta ? 0.35f : Blokeatzen ? 0.45f : 1f;

        private float _egoeraAmaiera;
        private float _azkenKolpea = float.NegativeInfinity;
        private float _aurrekoSakatzea = float.NegativeInfinity;
        private float _kontraAmaiera = float.NegativeInfinity;
        private float _azkenDenbora = float.NaN;
        private bool _paradaHautagai;
        private bool _zainAskatu;

        /// <summary>
        /// Fotograma bakoitzean. <paramref name="eutsi"/>: blokeo-botoia sakatuta; <paramref name="ahal"/>: katana prest dago (ez erasotzen,
        /// ez ateratzen); false bada, blokeoa uzten da.
        /// </summary>
        public void Eguneratu(float t, bool eutsi, bool ahal)
        {
            float dt = float.IsNaN(_azkenDenbora) ? 0f : Mathf.Max(0f, t - _azkenDenbora);
            _azkenDenbora = t;
            // Berreskuratzea kolpearen atzerapenaren ondoren bakarrik (fotogramaren zatia atzerapenaren barruan badago, ez da kontatzen).
            float berreskuratzeDenbora = Mathf.Min(dt, t - (_azkenKolpea + BerreskuratzeAtzerapena));
            if (Egoera != DefentsaEgoera.Apurtuta && berreskuratzeDenbora > 0f)
            {
                Egonkortasuna = Mathf.Min(EgonkortasunGehienez, Egonkortasuna + BerreskuratzeAbiadura * berreskuratzeDenbora);
            }

            if (!eutsi)
            {
                _zainAskatu = false;
            }

            switch (Egoera)
            {
                case DefentsaEgoera.Apurtuta:
                    if (t >= _egoeraAmaiera)
                    {
                        Egoera = DefentsaEgoera.Ez;
                        Egonkortasuna = Mathf.Max(Egonkortasuna, EgonkortasunGehienez * 0.4f);
                    }

                    break;
                case DefentsaEgoera.Kolpatuta:
                    if (!ahal)
                    {
                        Egoera = DefentsaEgoera.Ez;
                    }
                    else if (t >= _egoeraAmaiera)
                    {
                        Egoera = eutsi ? DefentsaEgoera.Blokeatzen : DefentsaEgoera.Ez;
                    }

                    break;
                case DefentsaEgoera.Blokeatzen:
                    if (!eutsi || !ahal)
                    {
                        Egoera = DefentsaEgoera.Ez;
                    }

                    break;
                default:
                    if (eutsi && ahal && !_zainAskatu)
                    {
                        Egoera = DefentsaEgoera.Blokeatzen;
                        _paradaHautagai = t - _aurrekoSakatzea >= ParadaBerrikarga;
                        _aurrekoSakatzea = t;
                        BlokeoHasiera = t;
                        _zainAskatu = true;
                    }

                    break;
            }
        }

        /// <summary>
        /// Eraso bat iritsi da. <paramref name="angelua"/>: jokalariaren aurrearen eta erasotzailearen norabidearen arteko angelua (gradu);
        /// <paramref name="gorputzKolpea"/>: hurbileko kolpea (paradak onartzen ditu; tiroek ez). <paramref name="biderkatzailea"/>: kaltearena.
        /// </summary>
        public DefentsaEmaitza Ebatzi(float t, float kaltea, float angelua, bool gorputzKolpea, out float biderkatzailea)
        {
            biderkatzailea = 1f;
            if (!Blokeatzen || Mathf.Abs(angelua) > BlokeoArkua * 0.5f)
            {
                return DefentsaEmaitza.Ezer;
            }

            if (gorputzKolpea && _paradaHautagai && Egoera == DefentsaEgoera.Blokeatzen && t - BlokeoHasiera <= ParadaLeihoa)
            {
                _paradaHautagai = false;
                _kontraAmaiera = t + KontraLeihoa;
                biderkatzailea = 0f;
                Paradak++;
                return DefentsaEmaitza.Parada;
            }

            _paradaHautagai = false;
            _azkenKolpea = t;
            Egonkortasuna -= Mathf.Max(0f, kaltea) * EgonkortasunKostua;
            if (Egonkortasuna <= 0f)
            {
                Egonkortasuna = 0f;
                Egoera = DefentsaEgoera.Apurtuta;
                _egoeraAmaiera = t + ApurtutaDenbora;
                _zainAskatu = true;
                biderkatzailea = ApurtuBiderkatzailea;
                Apurketak++;
                return DefentsaEmaitza.Apurtua;
            }

            Egoera = DefentsaEgoera.Kolpatuta;
            _egoeraAmaiera = t + KolpatutaDenbora;
            biderkatzailea = BlokeoBiderkatzailea;
            Blokeoak++;
            return DefentsaEmaitza.Blokeatua;
        }

        /// <summary>Parada baten ondoren kontraerasoa egin daiteke oraindik.</summary>
        public bool KontraEskuragarri(float t) => t < _kontraAmaiera;

        /// <summary>Kontraerasoa abiatu da (edo erasoa beste batekin hasi): leihoa itxi eta blokeoa utzi.</summary>
        public void KontraErabili()
        {
            _kontraAmaiera = float.NegativeInfinity;
            Utzi();
        }

        /// <summary>Blokeoa utzi (erasoa hasi da): botoia askatu arte ez da berriz altxatzen.</summary>
        public void Utzi()
        {
            if (Blokeatzen)
            {
                Egoera = DefentsaEgoera.Ez;
                _zainAskatu = true;
            }
        }

        /// <summary>Heriotza edo arma-aldaketa: hasierako egoera.</summary>
        public void Berrezarri()
        {
            Egoera = DefentsaEgoera.Ez;
            Egonkortasuna = EgonkortasunGehienez;
            _kontraAmaiera = float.NegativeInfinity;
            _azkenKolpea = float.NegativeInfinity;
            _paradaHautagai = false;
            _zainAskatu = false;
            _azkenDenbora = float.NaN;
        }
    }
}
