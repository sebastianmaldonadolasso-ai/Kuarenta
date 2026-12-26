using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Abre el popup de equipar al hacer click en un slot de ítem del jugador.
    /// El lado del rival no usa este componente.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemSlotClick : MonoBehaviour, IPointerClickHandler
    {
        public VersusScreen Screen;
        public Image Hit;

        private void OnEnable()
        {
            EnsureHit();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (Screen != null)
                Screen.OpenItemPopup();
        }

        private void EnsureHit()
        {
            if (Hit == null)
                Hit = GetComponent<Image>();
            if (Hit == null)
                Hit = gameObject.AddComponent<Image>();
            Hit.color = new Color(1f, 1f, 1f, 0f);
            Hit.raycastTarget = true;
        }
    }
}
