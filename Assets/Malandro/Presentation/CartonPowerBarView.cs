using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Barra de poder de cartón bajo el montón. Nodo editable en MatchCanvas (Image fill).
    /// </summary>
    public sealed class CartonPowerBarView : MonoBehaviour
    {
        public Image FillImage;
        public Image BackgroundImage;

        public void Apply(
            int cardCount,
            int maxCards,
            int readyThreshold,
            Color idleColor,
            Color readyColor)
        {
            int max = maxCards > 0 ? maxCards : 40;
            int ready = readyThreshold > 0 ? readyThreshold : 20;
            float fill = Mathf.Clamp01(cardCount / (float)max);
            bool isReady = cardCount >= ready;
            Color color = isReady ? readyColor : idleColor;

            if (FillImage != null)
            {
                FillImage.type = Image.Type.Filled;
                FillImage.fillMethod = Image.FillMethod.Horizontal;
                FillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                FillImage.fillAmount = fill;
                FillImage.color = color;
            }

            if (BackgroundImage != null)
            {
                Color bg = color;
                bg.a = Mathf.Clamp01(bg.a * 0.35f);
                BackgroundImage.color = bg;
            }
        }
    }
}
