using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Outline del botón de menú. Activar, grosor, color y color al hover
    /// se editan en el Inspector. El arte del botón no se cambia aquí.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(Outline))]
    public sealed class MenuButtonOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Outline de este botón. Si queda vacío, se usa el del mismo GameObject.")]
        public Outline Outline;

        [Tooltip("Activa o apaga el outline.")]
        public bool OutlineEnabled = true;

        [Tooltip("Grosor del outline, en píxeles de UI.")]
        public float Thickness = 8f;

        [Tooltip("Color del outline en reposo.")]
        public Color OutlineColor = Color.white;

        [Tooltip("Color del outline al pasar el mouse.")]
        public Color HoverOutlineColor = new Color(1f, 0.85f, 0.35f, 1f);

        private bool hovered;

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            if (Thickness < 0f) Thickness = 0f;
            Apply();
        }

        private void Update()
        {
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Apply();
        }

        private void OnDisable()
        {
            hovered = false;
        }

        private void Apply()
        {
            if (Outline == null)
                Outline = GetComponent<Outline>();
            if (Outline == null) return;

            Outline.enabled = OutlineEnabled;
            Outline.effectDistance = new Vector2(Thickness, -Thickness);
            Outline.effectColor = hovered ? HoverOutlineColor : OutlineColor;
            Outline.useGraphicAlpha = true;
        }
    }
}
