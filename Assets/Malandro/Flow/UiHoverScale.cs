using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Al pasar el mouse, agranda el objeto. Al salir, vuelve a la escala que ya tenía.
    /// HoverScale se edita en el Inspector. 1.2 es un 20% más grande que esa escala.
    /// No cambia posición, tamaño ni la escala de reposo guardada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Multiplicador al pasar el mouse. 1.2 agranda un 20% la escala actual.")]
        public float HoverScale = 1.2f;

        [Tooltip("Otro objeto que crece con este hover, por ejemplo la carta dentro del marco.")]
        public Transform AlsoScale;

        private Vector3 restScale;
        private Vector3 alsoRestScale;
        private bool hovering;

        private void OnDisable()
        {
            Restore();
        }

        private void OnValidate()
        {
            if (HoverScale < 0.01f)
                HoverScale = 0.01f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            if (!CanHover()) return;
            if (!hovering)
            {
                restScale = transform.localScale;
                if (AlsoScale != null)
                    alsoRestScale = AlsoScale.localScale;
            }
            hovering = true;
            float amount = HoverScale < 0.01f ? 0.01f : HoverScale;
            transform.localScale = restScale * amount;
            if (AlsoScale != null)
                AlsoScale.localScale = alsoRestScale * amount;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Restore();
        }

        private bool CanHover()
        {
            Button button = GetComponent<Button>();
            return button == null || button.IsInteractable();
        }

        private void Restore()
        {
            if (!hovering) return;
            hovering = false;
            transform.localScale = restScale;
            if (AlsoScale != null)
                AlsoScale.localScale = alsoRestScale;
        }
    }
}
