using UnityEngine;
using UnityEngine.UI;
using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>
    /// Barra de poder de cartón: fondo blanco fijo + hijo Fill (celeste → rojo al umbral).
    /// Sin sprite, Filled no recorta: usamos anchors (Simple) o Filled si hay sprite.
    /// Us: L→R; Them: R→L (<see cref="FillFromRight"/>).
    /// </summary>
    public sealed class CartonPowerBarView : MonoBehaviour
    {
        [Tooltip("Contenedor blanco fijo (no cambia de color con el cartón).")]
        public Image BackgroundImage;
        [Tooltip("Relleno: celeste mientras carga, rojo cuando está listo (≥ umbral).")]
        public Image FillImage;
        [Tooltip("Si true (rivales), el relleno crece de derecha a izquierda.")]
        public bool FillFromRight;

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

            if (FillImage == null) return;

            FillImage.color = ready ? fillReadyColor : fillChargingColor;
            FillImage.enabled = fill > 0.0001f;

            RectTransform rt = FillImage.rectTransform;
            if (rt == null) return;

            // Preferir Filled si hay sprite (recorta bien); si no, anchors + Simple.
            if (FillImage.sprite != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                FillImage.type = Image.Type.Filled;
                FillImage.fillMethod = Image.FillMethod.Horizontal;
                FillImage.fillOrigin = CartonPowerMath.FillOriginHorizontal(FillFromRight);
                FillImage.fillAmount = fill;
            }
            else
            {
                float minX;
                float maxX;
                CartonPowerMath.FillAnchorX(fill, FillFromRight, out minX, out maxX);
                rt.anchorMin = new Vector2(minX, 0f);
                rt.anchorMax = new Vector2(maxX, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.pivot = FillFromRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
                FillImage.type = Image.Type.Simple;
                FillImage.fillAmount = 1f;
            }
        }
    }
}
