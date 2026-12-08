using UnityEngine;
using UnityEngine.UI;
using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>
    /// Barra de poder de cartón: fondo blanco fijo + hijo Fill (celeste → rojo al umbral).
    /// Nodos editables en MatchCanvas (Background en root, Fill como hijo).
    /// </summary>
    public sealed class CartonPowerBarView : MonoBehaviour
    {
        [Tooltip("Contenedor blanco fijo (no cambia de color con el cartón).")]
        public Image BackgroundImage;
        [Tooltip("Relleno horizontal: celeste mientras carga, rojo cuando está listo (≥ umbral).")]
        public Image FillImage;

        public void Apply(
            int cardCount,
            int maxCards,
            int readyThreshold,
            Color backgroundColor,
            Color fillChargingColor,
            Color fillReadyColor)
        {
            float fill = CartonPowerMath.Fill01(cardCount, maxCards);
            bool ready = CartonPowerMath.FillUsesReadyColor(cardCount, readyThreshold);

            if (BackgroundImage != null)
                BackgroundImage.color = backgroundColor;

            if (FillImage != null)
            {
                FillImage.type = Image.Type.Filled;
                FillImage.fillMethod = Image.FillMethod.Horizontal;
                FillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                FillImage.fillAmount = fill;
                FillImage.color = ready ? fillReadyColor : fillChargingColor;
            }
        }
    }
}
