using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Nodo del mapa de prueba. Icono y texto se editan en el objeto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProceduralMapNodeView : MonoBehaviour
    {
        public int NodeId;
        public MapNodeKind Kind;
        public Image Icon;
        public Text Label;
        public Sprite NormalSprite;
        public Sprite HoverSprite;
    }
}
