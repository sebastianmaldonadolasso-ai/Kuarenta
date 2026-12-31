using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Nodo del mapa de prueba. El token solo avanza a un nodo conectado de una columna posterior.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProceduralMapNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public ProceduralMapScreen Screen;
        public int NodeId;
        public int Column;
        public MapNodeKind Kind;
        public int[] Connected;
        public Image Icon;
        public Text Label;
        public Sprite NormalSprite;
        public Sprite HoverSprite;

        private bool hovered;

        public void ShowHover(bool on)
        {
            hovered = on;
            if (Icon == null || !Icon) return;
            Sprite next = on && HoverSprite != null ? HoverSprite : NormalSprite;
            if (Icon.sprite != next)
                Icon.sprite = next;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Screen != null && Screen.CanChoose(NodeId))
                ShowHover(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ShowHover(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Screen != null)
                Screen.Choose(NodeId);
        }

        private void OnDisable()
        {
            if (hovered)
                ShowHover(false);
        }
    }
}
