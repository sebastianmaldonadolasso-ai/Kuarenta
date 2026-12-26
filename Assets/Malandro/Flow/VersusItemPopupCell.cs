using Malandro.Content;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Casilla del popup de ítems. El frame y el arte viven en la escena.
    /// Click equipa. Click derecho desequipa solo si es un slot equipado.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemPopupCell : MonoBehaviour,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public VersusItemPopup Popup;
        public VersusItemView View;
        public Image FrameImage;
        public bool EquippedSlot;
        public int SlotIndex;

        [System.NonSerialized] public ItemDefinition Item;

        public void Show(ItemDefinition item)
        {
            Item = item;
            if (View != null)
                View.Show(item);
            if (FrameImage != null)
            {
                FrameImage.enabled = FrameImage.sprite != null;
                FrameImage.raycastTarget = true;
            }
            if (View != null && View.FrameOffImage != null)
                View.FrameOffImage.raycastTarget = true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Popup == null || eventData == null) return;
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (EquippedSlot)
                    Popup.Unequip(SlotIndex);
                return;
            }

            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (!EquippedSlot && Item != null)
                Popup.Equip(Item);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Popup != null && Item != null)
                Popup.ShowDetail(Item);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
        }
    }
}
