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
        [Tooltip("X que se muestra sobre la mini carta mientras está bloqueada. Conserva su propio color, tamaño y posición.")]
        public GameObject BlockedMark;

        private bool darkened;
        private Color faceRestColor;
        private Color rankRestColor;

        /// <summary>Mano oculta: solo el dorso, sin rango ni hold.</summary>
        public void ShowBack(Sprite back)
        {
            gameObject.SetActive(true);
            if (FaceImage != null)
            {
                FaceImage.enabled = true;
                FaceImage.sprite = back;
                FaceImage.preserveAspect = true;
                FaceImage.raycastTarget = false;
            }
            if (RankLabel != null) RankLabel.text = string.Empty;
            if (HoldMarker != null) HoldMarker.SetActive(false);
        }

        /// <summary>Oscurece la carta y muestra la X. darkening 0.4 = 40% más oscura.</summary>
        public void SetBlocked(bool blocked, float darkening)
        {
            if (BlockedMark != null && BlockedMark.activeSelf != blocked) BlockedMark.SetActive(blocked);
            if (!blocked && !darkened) return;
            if (!darkened)
            {
                if (FaceImage != null) faceRestColor = FaceImage.color;
                if (RankLabel != null) rankRestColor = RankLabel.color;
            }
            darkened = blocked;
            float k = blocked ? 1f - Mathf.Clamp01(darkening) : 1f;
            if (FaceImage != null) FaceImage.color = Darken(faceRestColor, k);
            if (RankLabel != null) RankLabel.color = Darken(rankRestColor, k);
        }

        private static Color Darken(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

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
            SetBlocked(false, 0f);
            gameObject.SetActive(false);
        }
    }
}
