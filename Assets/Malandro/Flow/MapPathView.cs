using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Tramo entre dos nodos. Los segmentos son objetos de escena.
    /// El tramo recorrido se pinta con TraversedColor, segmento a segmento.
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

        public int SegmentCount
        {
            get { return Segments != null ? Segments.Length : 0; }
        }

        public void ShowTraversed(bool traversed)
        {
            ShowPainted(traversed ? SegmentCount : 0, false);
        }

        /// <summary>
        /// Pinta los primeros segmentos ya recorridos. reverse pinta desde ToNode hacia FromNode.
        /// </summary>
        public void ShowPainted(int painted, bool reverse)
        {
            if (Segments == null) return;
            int total = Segments.Length;
            if (painted < 0) painted = 0;
            for (int i = 0; i < total; i++)
            {
                int order = reverse ? total - 1 - i : i;
                SetSegment(i, order < painted);
            }
        }

        public void SetSegment(int index, bool painted)
        {
            if (Segments == null || index < 0 || index >= Segments.Length) return;
            Image segment = Segments[index];
            if (segment == null || !segment) return;
            Color color = TraversedColor;
            color.a = painted ? 1f : 0f;
            segment.color = color;
            segment.raycastTarget = false;
        }

        /// <summary>
        /// Extremos del segmento en el mismo espacio anclado que los nodos.
        /// </summary>
        public bool TrySegmentEnds(int index, out Vector2 a, out Vector2 b)
        {
            a = Vector2.zero;
            b = Vector2.zero;
            if (Segments == null || index < 0 || index >= Segments.Length) return false;
            Image segment = Segments[index];
            if (segment == null || !segment) return false;
            RectTransform rect = segment.rectTransform;
            Vector3 axis3 = rect.localRotation * Vector3.right;
            Vector2 axis = new Vector2(axis3.x, axis3.y);
            if (axis.sqrMagnitude < 0.0001f) axis = Vector2.right;
            else axis.Normalize();
            float half = rect.sizeDelta.x * 0.5f;
            Vector2 center = rect.anchoredPosition;
            a = center - axis * half;
            b = center + axis * half;
            return true;
        }
    }
}
