using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Color del texto del botón de menú.
    /// TextColor y HoverTextColor se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MenuButtonTextColor : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Texto del botón. Si queda vacío, se busca Label en los hijos.")]
        public Text Label;

        [Tooltip("Color del texto en reposo.")]
        public Color TextColor = Color.white;

        [Tooltip("Color del texto al pasar el mouse.")]
        public Color HoverTextColor = new Color(1f, 0.85f, 0.35f, 1f);

        private bool hovered;

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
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
            Apply();
        }

        private void Apply()
        {
            if (Label == null)
            {
                Transform labelTransform = transform.Find("Label");
                if (labelTransform != null)
                    Label = labelTransform.GetComponent<Text>();
            }

            if (Label == null) return;

            Color next = hovered ? HoverTextColor : TextColor;
            if (Label.color != next)
                Label.color = next;
        }
    }
}
