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
    [ExecuteAlways]
    public sealed class VersusItemSlotClick : MonoBehaviour, IPointerClickHandler
    {
        public VersusScreen Screen;
        public Image Hit;
        public bool OpensAmulets;

        private void OnEnable()
        {
            EnsureHit();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (Screen == null) return;
            if (OpensAmulets)
                Screen.OpenAmuletPopup();
            else
                Screen.OpenItemPopup();
        }

        /// <summary>
        /// El slot no tenía Graphic. Frame, arte y máscara no reciben raycast,
        /// así que el click atravesaba el ítem equipado.
        /// </summary>
        public void EnsureHit()
        {
            if (Hit == null)
                Hit = GetComponent<Image>();
            if (Hit == null)
                Hit = gameObject.AddComponent<Image>();
            Hit.color = new Color(1f, 1f, 1f, 0f);
            Hit.raycastTarget = true;
            Hit.enabled = true;

            VersusItemView view = GetComponent<VersusItemView>();
            if (view == null) return;
            EnableRaycast(view.FrameImage);
            EnableRaycast(view.FrameOffImage);
        }

        private static void EnableRaycast(Image image)
        {
            if (image == null) return;
            image.raycastTarget = true;
        }
    }
}
