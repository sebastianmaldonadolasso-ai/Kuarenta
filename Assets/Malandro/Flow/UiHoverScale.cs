using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Al pasar el mouse, agranda el objeto con un tween corto. Al salir, vuelve a la escala que ya tenía.
    /// HoverScale y HoverDuration se editan en el Inspector. 1.2 es un 20% más grande que esa escala.
    /// No cambia posición, tamaño ni la escala de reposo guardada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Multiplicador al pasar el mouse. 1.2 agranda un 20% la escala actual.")]
        public float HoverScale = 1.2f;

        [Tooltip("Segundos del tween al agrandar y al volver. 0.12 es un tween corto.")]
        public float HoverDuration = 0.12f;

        [Tooltip("Otro objeto que crece con este hover, por ejemplo la carta dentro del marco.")]
        public Transform AlsoScale;

        private Vector3 restScale;
        private Vector3 alsoRestScale;
        private Vector3 fromScale;
        private Vector3 alsoFromScale;
        private Vector3 targetScale;
        private Vector3 alsoTargetScale;
        private float tweenTime;
        private bool hovering;
        private bool captured;
        private bool tweening;

        private void OnDisable()
        {
            RestoreNow();
        }

        private void OnValidate()
        {
            if (HoverScale < 0.01f)
                HoverScale = 0.01f;
            if (HoverDuration < 0.01f)
                HoverDuration = 0.01f;
        }

        private void Update()
        {
            if (!Application.isPlaying || !tweening) return;
            float duration = HoverDuration < 0.01f ? 0.01f : HoverDuration;
            tweenTime += Time.unscaledDeltaTime;
            float t = tweenTime / duration;
            if (t >= 1f)
            {
                ApplyScale(targetScale, alsoTargetScale);
                tweening = false;
                if (!hovering)
                    captured = false;
                return;
            }

            float eased = t * t * (3f - 2f * t);
            ApplyScale(
                Vector3.LerpUnclamped(fromScale, targetScale, eased),
                Vector3.LerpUnclamped(alsoFromScale, alsoTargetScale, eased));
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            if (!CanHover()) return;
            if (!captured)
            {
                restScale = transform.localScale;
                if (AlsoScale != null)
                    alsoRestScale = AlsoScale.localScale;
                captured = true;
            }

            hovering = true;
            float amount = HoverScale < 0.01f ? 0.01f : HoverScale;
            BeginTween(restScale * amount, alsoRestScale * amount);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            BeginReturn();
        }

        /// <summary>
        /// Quita el hover y vuelve a la escala de reposo. No mueve el layout.
        /// </summary>
        public void StopHover()
        {
            RestoreNow();
            enabled = false;
        }

        private bool CanHover()
        {
            if (!enabled) return false;
            Button button = GetComponent<Button>();
            return button == null || button.IsInteractable();
        }

        private void BeginReturn()
        {
            if (!captured) return;
            hovering = false;
            BeginTween(restScale, alsoRestScale);
        }

        private void RestoreNow()
        {
            if (!captured) return;
            hovering = false;
            tweening = false;
            ApplyScale(restScale, alsoRestScale);
            captured = false;
        }

        private void BeginTween(Vector3 nextScale, Vector3 nextAlsoScale)
        {
            fromScale = transform.localScale;
            alsoFromScale = AlsoScale != null ? AlsoScale.localScale : nextAlsoScale;
            targetScale = nextScale;
            alsoTargetScale = nextAlsoScale;
            tweenTime = 0f;
            tweening = true;
        }

        private void ApplyScale(Vector3 scale, Vector3 alsoScale)
        {
            transform.localScale = scale;
            if (AlsoScale != null)
                AlsoScale.localScale = alsoScale;
        }
    }
}
