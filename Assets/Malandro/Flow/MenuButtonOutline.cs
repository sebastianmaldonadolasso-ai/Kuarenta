using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Contorno del botón de menú. El arte negro de button_base no se puede
    /// teñir con el Outline de Unity, así que el contorno es un Image de escena
    /// detrás del botón. Activar, grosor, color y hover se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MenuButtonOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("RectTransform de este botón.")]
        public RectTransform Target;

        [Tooltip("Image de escena que dibuja el contorno, detrás del botón.")]
        public Image OutlineImage;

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
            if (Target == null)
                Target = transform as RectTransform;
            if (Target == null || OutlineImage == null) return;

            OutlineImage.enabled = OutlineEnabled;
            OutlineImage.raycastTarget = false;
            OutlineImage.sprite = null;
            OutlineImage.color = hovered ? HoverOutlineColor : OutlineColor;

            RectTransform outlineRt = OutlineImage.rectTransform;
            outlineRt.anchorMin = Target.anchorMin;
            outlineRt.anchorMax = Target.anchorMax;
            outlineRt.pivot = Target.pivot;
            outlineRt.anchoredPosition = Target.anchoredPosition;
            outlineRt.sizeDelta = Target.sizeDelta + new Vector2(Thickness * 2f, Thickness * 2f);
            outlineRt.localRotation = Target.localRotation;
            outlineRt.localScale = Target.localScale;
        }
    }
}
