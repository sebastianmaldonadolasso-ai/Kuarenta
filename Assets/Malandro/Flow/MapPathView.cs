using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Tramo entre dos nodos. Los segmentos son objetos de escena.
    /// El tramo recorrido se pinta con TraversedColor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapPathView : MonoBehaviour
    {
        public int FromNode;
        public int ToNode;
        public Image[] Segments;
        public Color TraversedColor = new Color(33f / 255f, 181f / 255f, 222f / 255f, 1f);

        public bool Connects(int a, int b)
        {
            return (FromNode == a && ToNode == b) || (FromNode == b && ToNode == a);
        }

        public void ShowTraversed(bool traversed)
        {
            if (Segments == null) return;
            for (int i = 0; i < Segments.Length; i++)
            {
                Image segment = Segments[i];
                if (segment == null || !segment) continue;
                Color color = TraversedColor;
                color.a = traversed ? 1f : 0f;
                segment.color = color;
                segment.raycastTarget = false;
            }
        }
    }
}
