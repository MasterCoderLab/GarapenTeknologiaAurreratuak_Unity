using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Eclipse.Narratiba
{
    /// <summary>
    /// A14: elkarrizketako erantzun-lerro bat saguarentzat: gainetik pasatzean hautatzen da eta klik egitean baieztatzen da
    /// (teklatua eta mandoa NarratibaKudeatzailea-n bertan). Testu arrunta (Text) edo kodea (TMP monospazioa, «//» iruzkinak).
    /// </summary>
    public sealed class ErantzunLerroa : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        private NarratibaKudeatzailea _kudeatzailea;

        public int Indizea { get; private set; }

        public Image Atzealdea { get; private set; }

        public Text Testua { get; private set; }

        public TMPro.TextMeshProUGUI Kodea { get; private set; }

        public void Konfiguratu(NarratibaKudeatzailea kudeatzailea, int indizea, Image atzealdea, Text testua, TMPro.TextMeshProUGUI kodea)
        {
            _kudeatzailea = kudeatzailea;
            Indizea = indizea;
            Atzealdea = atzealdea;
            Testua = testua;
            Kodea = kodea;
        }

        public void OnPointerEnter(PointerEventData datuak) => _kudeatzailea?.SaguaGainetik(Indizea);

        public void OnPointerClick(PointerEventData datuak)
        {
            if (datuak.button == PointerEventData.InputButton.Left)
            {
                _kudeatzailea?.SaguKlik(Indizea);
            }
        }
    }
}
