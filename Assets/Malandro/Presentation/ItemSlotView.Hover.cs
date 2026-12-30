using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Malandro.Presentation
{
    /// <summary>
    /// Hover en combate: muestra el efecto en el tooltip de amuletos y agranda el slot.
    /// Solo actúa cuando la partida lo activa; en otras pantallas el slot no reacciona.
    /// </summary>
    public sealed partial class ItemSlotView : IPointerEnterHandler, IPointerExitHandler
    {
        private MatchUiRefs hoverRefs;
        private AmuletTooltipView hoverTooltip;
        private ItemDefinition hoveredItem;
        private bool pointerInside;
        private float hoverProgress;
        private bool hoverGrowthLocked;

        private bool hoverApplied;
        private Vector3 hoverBaseScale;
        private Vector2 hoverBasePos;

        /// <summary>Activa el hover de combate con los ajustes y el tooltip de MatchCanvas.</summary>
        public void EnableMatchHover(MatchUiRefs refs)
        {
            hoverRefs = refs;
            hoverTooltip = refs != null ? refs.AmuletTooltip : null;
            if (hoverTooltip == null && refs != null)
                hoverTooltip = refs.GetComponentInChildren<AmuletTooltipView>(true);
        }

        /// <summary>False = el hover muestra el tooltip sin agrandar el slot. Si estaba grande, vuelve suave.</summary>
        public void SetHoverGrowth(bool allowed)
        {
            hoverGrowthLocked = !allowed;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Application.isPlaying || hoverRefs == null) return;
            SetPointerInside(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Application.isPlaying || hoverRefs == null) return;
            SetPointerInside(false);
        }

        private void OnDisable()
        {
            if (hoverRefs == null) return;
            pointerInside = false;
            EndHover();
            hoverProgress = 0f;
            ApplyHoverScale(1f);
        }

        private void LateUpdate()
        {
            if (hoverRefs == null || !Application.isPlaying) return;
            TickHover(Time.unscaledDeltaTime);
        }

        private RectTransform HoverRect
        {
            get { return SlotRoot != null ? SlotRoot : transform as RectTransform; }
        }

        private void SetPointerInside(bool inside)
        {
            pointerInside = inside;
            RefreshHover();
        }

        /// <summary>Sincroniza el hover con el ítem que muestra el slot.</summary>
        private void RefreshHover()
        {
            if (hoverRefs == null) return;
            ItemDefinition item = pointerInside ? lastApplied : null;
            if (item == hoveredItem) return;
            if (item == null)
            {
                EndHover();
                return;
            }

            hoveredItem = item;
            RectTransform rect = HoverRect;
            if (hoverTooltip == null || rect == null) return;

            // Mide el slot ya agrandado para que el tooltip conserve su separación.
            float current = ItemHoverMath.Scale(hoverProgress, hoverRefs.ItemHoverScale);
            ApplyHoverScale(ItemHoverMath.Scale(1f, hoverRefs.ItemHoverScale));
            hoverTooltip.ShowForItem(item, rect, this);
            ApplyHoverScale(current);
        }

        private void EndHover()
        {
            if (hoveredItem != null && hoverTooltip != null)
                hoverTooltip.HideFor(this);
            hoveredItem = null;
        }

        private void TickHover(float dt)
        {
            bool hovered = hoveredItem != null;
            if (!hovered && !hoverApplied && hoverProgress <= 0f) return;
            hoverProgress = ItemHoverMath.Advance(
                hoverProgress, hovered && !hoverGrowthLocked, dt, hoverRefs.ItemHoverDurationSec);
            ApplyHoverScale(ItemHoverMath.Scale(hoverProgress, hoverRefs.ItemHoverScale));
        }

        /// <summary>
        /// Escala el slot entero desde su centro. Los hijos conservan su encuadre.
        /// La base se toma una sola vez al empezar el hover: sacudir el canvas padre
        /// mete error de redondeo en anchoredPosition, y releerla acumularía el desplazamiento.
        /// </summary>
        private void ApplyHoverScale(float factor)
        {
            RectTransform rect = HoverRect;
            if (rect == null) return;
            bool rest = Mathf.Approximately(factor, 1f);
            if (rest && !hoverApplied) return;

            if (!hoverApplied)
            {
                hoverBaseScale = rect.localScale;
                hoverBasePos = rect.anchoredPosition;
            }

            if (rest)
            {
                rect.localScale = hoverBaseScale;
                rect.anchoredPosition = hoverBasePos;
                hoverApplied = false;
                return;
            }

            Vector2 center = rect.rect.center;
            Vector3 offset = rect.localRotation * new Vector3(
                center.x * hoverBaseScale.x, center.y * hoverBaseScale.y, 0f);
            rect.localScale = new Vector3(hoverBaseScale.x * factor, hoverBaseScale.y * factor, hoverBaseScale.z);
            rect.anchoredPosition = hoverBasePos + new Vector2(
                ItemHoverMath.CenterShift(offset.x, factor),
                ItemHoverMath.CenterShift(offset.y, factor));

            hoverApplied = true;
        }
    }
}
