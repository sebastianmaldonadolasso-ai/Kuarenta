using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Una mini carta editable: arte de palo + rango. Hold usa el arte hold.
    /// </summary>
    public sealed class MiniCardView : MonoBehaviour
    {
        public Image FaceImage;
        public Text RankLabel;
        public GameObject HoldMarker;

        public void Show(Card card, Sprite face, Sprite holdFace)
        {
            gameObject.SetActive(card != null);
            if (card == null) return;

            bool hold = card.InHold;
            if (FaceImage != null)
            {
                FaceImage.enabled = true;
                FaceImage.sprite = hold && holdFace != null ? holdFace : face;
                FaceImage.preserveAspect = true;
                FaceImage.raycastTarget = false;
            }

            if (RankLabel != null)
            {
                RankLabel.text = Card.RankLabel(card.Rank);
                RankLabel.raycastTarget = false;
            }

            if (HoldMarker != null)
                HoldMarker.SetActive(hold);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
