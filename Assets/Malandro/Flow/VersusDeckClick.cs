using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Abre el popup del mazo al hacer click en el deck del jugador.
    /// No cambia el mazo elegido.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class VersusDeckClick : MonoBehaviour, IPointerClickHandler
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
            if (Screen == null) return;
            Screen.OpenDeckPopup();
        }

        public void EnsureHit()
        {
            if (Hit == null)
                Hit = GetComponent<Image>();
            if (Hit == null) return;
            Hit.raycastTarget = true;
        }
    }
}
