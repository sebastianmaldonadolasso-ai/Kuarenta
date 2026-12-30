using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Prefab de carta de mano: cara, sombra, glow/front hold y etiquetas LANZAR/MANTENER.
    /// </summary>
    public sealed class HandCardView : MonoBehaviour
    {
        public RectTransform Rect;
        public Image Face;
        public Image Shadow;
        public Image Glow;
        public Image Front;
        public Text ThrowLabel;
        public Text HoldLabel;
        public RectTransform ShadowRect;
        public RectTransform GlowRect;
        public RectTransform FrontRect;
        public RectTransform ThrowRect;
        public RectTransform HoldRect;
        public CardHandTag Tag;
        [Header("Bloqueo")]
        [Tooltip("X que se muestra sobre la carta mientras está bloqueada. Conserva su propio color, tamaño y posición. En edición podés activarla para ajustarla; en Play arranca oculta.")]
        public GameObject BlockedMark;

        private void Reset()
        {
            Rect = GetComponent<RectTransform>();
            Face = transform.Find("Face") ? transform.Find("Face").GetComponent<Image>() : GetComponent<Image>();
            Transform shadow = transform.Find("Shadow");
            if (shadow != null)
            {
                Shadow = shadow.GetComponent<Image>();
                ShadowRect = shadow as RectTransform;
            }
            Transform glow = transform.Find("HoldGlow");
            if (glow != null)
            {
                Glow = glow.GetComponent<Image>();
                GlowRect = glow as RectTransform;
            }
            Transform front = transform.Find("HoldFront");
            if (front != null)
            {
                Front = front.GetComponent<Image>();
                FrontRect = front as RectTransform;
                Transform throwT = front.Find("ThrowLabel");
                if (throwT != null)
                {
                    ThrowLabel = throwT.GetComponent<Text>();
                    ThrowRect = throwT as RectTransform;
                }
                Transform holdT = front.Find("HoldLabel");
                if (holdT != null)
                {
                    HoldLabel = holdT.GetComponent<Text>();
                    HoldRect = holdT as RectTransform;
                }
            }
            Tag = GetComponentInChildren<CardHandTag>(true);
        }
    }
}
