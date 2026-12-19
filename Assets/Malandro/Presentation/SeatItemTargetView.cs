using System;
using Malandro.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Caja del personaje. En Play, durante la elección de ítem, el click elige este asiento.
    /// </summary>
    public sealed class SeatItemTargetView : MonoBehaviour, IPointerClickHandler
    {
        public SeatId Seat = SeatId.Partner;
        public Image HitImage;

        public event Action<SeatId> Clicked;

        public void SetTargeting(bool targeting)
        {
            if (HitImage == null)
                HitImage = GetComponent<Image>();
            if (HitImage == null) return;

            // El Image es invisible (alpha 0, sin sprite). Con Cull Transparent Mesh,
            // Unity marca canvasRenderer.cull y GraphicRaycaster ignora el click.
            CanvasRenderer canvasRenderer = HitImage.canvasRenderer;
            if (canvasRenderer != null)
            {
                canvasRenderer.cullTransparentMesh = false;
                if (targeting)
                    canvasRenderer.cull = false;
            }

            HitImage.raycastTarget = targeting;
            if (targeting)
                HitImage.SetAllDirty();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;
            if (Clicked != null)
                Clicked.Invoke(Seat);
        }
    }
}
