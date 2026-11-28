using System;

namespace Eclipse.Jokoa
{
    /// <summary>
    /// Partidaren puntuazioa (A8, logika hutsa, EditMode testekin): munstroak (aldaeraren arabera), helburuak, misio-bonusa (denbora-saria
    /// barne) eta konbo sinplea: <see cref="KonboTartea"/> segundoren barruan hildako munstro bakoitzak biderkatzailea igotzen du (x5 gehienez).
    /// </summary>
    public sealed class PuntuazioLogika
    {
        public const int MunstroPuntuak = 100;
        public const int HelburuPuntuak = 250;
        public const int MisioBonusa = 1000;
        public const int DenboraSariaMuga = 600;
        public const float KonboTartea = 4f;
        public const int KonboGehienez = 5;

        private float _azkenHilketa = float.NegativeInfinity;

        public int Puntuak { get; private set; }

        public int Hilketak { get; private set; }

        public int Helburuak { get; private set; }

        public int Misioak { get; private set; }

        /// <summary>Uneko biderkatzailea (1 = konborik ez).</summary>
        public int Konboa { get; private set; } = 1;

        public int KonboMax { get; private set; } = 1;

        /// <summary>Munstroa hilda: puntuak × konboa. Itzultzen du emandako puntu kopurua.</summary>
        public int MunstroaHilda(float denbora, int oinarria = MunstroPuntuak)
        {
            Konboa = denbora - _azkenHilketa <= KonboTartea ? Math.Min(Konboa + 1, KonboGehienez) : 1;
            _azkenHilketa = denbora;
            KonboMax = Math.Max(KonboMax, Konboa);
            Hilketak++;
            int p = Math.Max(0, oinarria) * Konboa;
            Puntuak += p;
            return p;
        }

        public int HelburuaBeteta()
        {
            Helburuak++;
            Puntuak += HelburuPuntuak;
            return HelburuPuntuak;
        }

        /// <summary>Misioa amaituta: bonusa + denbora-saria (puntu bat <see cref="DenboraSariaMuga"/> segundotik beherako segundo bakoitzeko).</summary>
        public int MisioaAmaituta(float segundoak)
        {
            Misioak++;
            int p = MisioBonusa + Math.Max(0, DenboraSariaMuga - (int)Math.Max(0f, segundoak));
            Puntuak += p;
            return p;
        }

        /// <summary>A9: datu-nukleo bat bilduta (ikertzaileen erregistroa).</summary>
        public const int NukleoPuntuak = 150;

        /// <summary>A9: misio bateko datu-nukleo guztiak bilduta (bilduma osatua).</summary>
        public const int BildumaBonusa = 500;

        /// <summary>A9: datu-nukleoa bilduta; misioko azkena bada (bilduta == guztira), bilduma-bonusa ere bai. Emandako puntuak itzultzen ditu.</summary>
        public int NukleoaBildu(int bilduta, int guztira)
        {
            int p = NukleoPuntuak + (guztira > 0 && bilduta == guztira ? BildumaBonusa : 0);
            Puntuak += p;
            return p;
        }

        /// <summary>Konboa aktibo dago oraindik (azken hilketatik tartea igaro gabe).</summary>
        public bool KonboaAktibo(float denbora) => Konboa > 1 && denbora - _azkenHilketa <= KonboTartea;

        /// <summary>Partida gordetik berrezarri (konboa hasieratik).</summary>
        public void Berrezarri(int puntuak, int hilketak, int helburuak, int misioak, int konboMax)
        {
            Puntuak = Math.Max(0, puntuak);
            Hilketak = Math.Max(0, hilketak);
            Helburuak = Math.Max(0, helburuak);
            Misioak = Math.Max(0, misioak);
            KonboMax = Math.Max(1, konboMax);
            Konboa = 1;
            _azkenHilketa = float.NegativeInfinity;
        }
    }
}
