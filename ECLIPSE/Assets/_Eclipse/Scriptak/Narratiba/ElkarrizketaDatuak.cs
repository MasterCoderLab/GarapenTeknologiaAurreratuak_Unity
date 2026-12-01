using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A11: elkarrizketa bat (datu gisa): nodoak, erantzunak (baldintzekin) eta ekintzak. NarratibaTresna-k sortzen ditu edukiaren
    /// definiziotik (Editor/Tresnak/NarratibaEdukia.cs); Inspector-ean ere edita daitezke, baina tresnak definiziora itzultzen ditu.
    /// </summary>
    [CreateAssetMenu(fileName = "EL_Berria", menuName = "ECLIPSE/Narratiba/Elkarrizketa")]
    public sealed class ElkarrizketaDatuak : ScriptableObject
    {
        public string Id = string.Empty;

        /// <summary>Hizlari nagusia (NPC-a).</summary>
        public string Hizlaria = string.Empty;

        /// <summary>Hizlariaren rola (adib. "Irakasle-ikertzailea · 2AG3").</summary>
        public string Rola = string.Empty;

        public string Hasiera = string.Empty;

        public List<ElkarrizketaNodoa> Nodoak = new List<ElkarrizketaNodoa>();

        public ElkarrizketaNodoa Nodoa(string id) => string.IsNullOrEmpty(id) ? null : Nodoak.Find(n => n.Id == id);
    }

    /// <summary>Elkarrizketaren une bat: hizlari baten testua eta, aukeran, jokalariaren erantzunak.</summary>
    [Serializable]
    public sealed class ElkarrizketaNodoa
    {
        public string Id = string.Empty;

        /// <summary>Hutsik: elkarrizketaren hizlaria. "HypJo": jokalaria.</summary>
        public string Hizlaria = string.Empty;

        [TextArea(2, 8)] public string Testua = string.Empty;

        /// <summary>
        /// A14: nodoarekin erakusten den kodea (Java edo XML), kode-panel monospazio batean, koloreztatuta (KodeNabarmentzailea). Hutsik: panelik ez.
        /// Bloke bat baino gehiago "\n---\n"-rekin bereizten dira (adib. XML dokumentua eta Java kodea).
        /// </summary>
        [TextArea(3, 14)] public string Kodea = string.Empty;

        /// <summary>Alerta-tonua (laranja/gorria interfazean).</summary>
        public bool Alerta;

        /// <summary>Erantzunik ez badago: hurrengo nodoa (hutsik: amaiera).</summary>
        public string Jarraitu = string.Empty;

        public List<ElkarrizketaErantzuna> Erantzunak = new List<ElkarrizketaErantzuna>();

        /// <summary>Nodora sartzean exekutatzen da.</summary>
        public NarratibaEkintza Ekintza = new NarratibaEkintza();
    }

    /// <summary>Jokalariaren erantzun bat: hurrengo nodoa, baldintzak (banderak) eta ekintza.</summary>
    [Serializable]
    public sealed class ElkarrizketaErantzuna
    {
        [TextArea(1, 4)] public string Testua = string.Empty;

        /// <summary>Hurrengo nodoa (hutsik: amaiera).</summary>
        public string Hurrengoa = string.Empty;

        /// <summary>Bandera hau behar da erantzuna ikusteko (hutsik: beti).</summary>
        public string Baldintza = string.Empty;

        /// <summary>Bandera hau badago, erantzuna ezkutatzen da.</summary>
        public string BaldintzaEz = string.Empty;

        public NarratibaEkintza Ekintza = new NarratibaEkintza();
    }

    /// <summary>
    /// Narratibaren ekintza bat: banderak (egoera), misio-helburu bat bete (LevelManager), dokumentu bat artxibora eta gertaera bat
    /// (adib. "irakaslea_etsai": NPC-a etsai bihurtzen da). Banderak eta dokumentuak NarratibaEgoera-k aplikatzen ditu; helburua eta
    /// gertaera NarratibaKudeatzailea-k (mundua).
    /// </summary>
    [Serializable]
    public sealed class NarratibaEkintza
    {
        public string[] Banderak = Array.Empty<string>();
        public string Helburua = string.Empty;
        public string Dokumentua = string.Empty;
        public string Gertaera = string.Empty;

        public bool Hutsa => (Banderak == null || Banderak.Length == 0) && string.IsNullOrEmpty(Helburua) && string.IsNullOrEmpty(Dokumentua)
                             && string.IsNullOrEmpty(Gertaera);
    }
}
