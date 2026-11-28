using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>A11: dokumentu motak (artxiboan ikonoa eta kolorea).</summary>
    public enum DokumentuMota
    {
        Erregistroa,
        Mezua,
        Txostena,
        Kodea,
        Oharra,
    }

    /// <summary>A11.11: segurtasun-maila (artxiboko bereizgarria eta kolorea: informazioa ziana/berdea, alertak laranja/gorria).</summary>
    public enum DokumentuMaila
    {
        Arrunta,
        Barnekoa,
        Pertsonala,
        Konfidentziala,
        Sailkatua,
        Larrialdia,
    }

    /// <summary>
    /// A11: irakur daitekeen dokumentu bat (erregistroa, mezua, txostena, kode-zatia, oharra). Lehen aldiz irakurtzean artxibora
    /// gehitzen da eta haren ekintza exekutatzen da (adib. pista bat edo helburu bat). Pista: artxiboko "PISTAK" zerrendan.
    /// </summary>
    [CreateAssetMenu(fileName = "DOK_Berria", menuName = "ECLIPSE/Narratiba/Dokumentua")]
    public sealed class DokumentuDatuak : ScriptableObject
    {
        public string Id = string.Empty;
        public string Izenburua = string.Empty;
        public string Egilea = string.Empty;

        /// <summary>Jokoko data eta ordua (adib. "27/11 · 02:43").</summary>
        public string Data = string.Empty;

        public DokumentuMota Mota = DokumentuMota.Erregistroa;

        [TextArea(4, 20)] public string Testua = string.Empty;

        /// <summary>Pista laburra (hutsik: pistarik ez).</summary>
        [TextArea(1, 3)] public string Pista = string.Empty;

        public NarratibaEkintza Ekintza = new NarratibaEkintza();

        /// <summary>A11.11: artxiboko kodea (adib. "ECL-EXP-004"); hutsik: Id-tik.</summary>
        public string Kodea = string.Empty;

        /// <summary>A11.11: saila edo jatorria (adib. "2AG3 · Garapen Laborategia").</summary>
        public string Saila = string.Empty;

        /// <summary>A11.11: gaia (laburra); hutsik: izenburua.</summary>
        public string Gaia = string.Empty;

        public DokumentuMaila Maila = DokumentuMaila.Arrunta;

        /// <summary>A11: aukerako ahotsa (Resources bidea, adib. sistemaren larrialdi-mezua): dokumentua irakurtzean entzuten da.</summary>
        public string Ahotsa = string.Empty;
    }
}
