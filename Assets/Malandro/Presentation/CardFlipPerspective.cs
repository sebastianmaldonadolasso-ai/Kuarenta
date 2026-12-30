using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Deforma la malla de una Image para que el giro de la carta tenga perspectiva
    /// en un canvas 2D. Lo maneja TwoFaceCardVisual.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class CardFlipPerspective : BaseMeshEffect
    {
        private const int Strips = 12;

        private float flipT;
        private float perspective;
        private float minSquash = CardFlipMath.DefaultMinSquash;
        private float scale = 1f;
        private float shade;

        public void Set(float t, float perspectiveAmount, float squash, float uniformScale, float shadeAmount)
        {
            bool wasFlat = IsFlat(flipT);
            flipT = t;
            perspective = perspectiveAmount;
            minSquash = squash;
            scale = uniformScale;
            shade = shadeAmount;
            if (wasFlat && IsFlat(t)) return;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        private static bool IsFlat(float t)
        {
            return t <= 0f || t >= 1f;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || IsFlat(flipT)) return;
            int count = vh.currentVertCount;
            if (count == 0) return;

            Rect rect = graphic.rectTransform.rect;
            Vector2 center = rect.center;
            float half = rect.width * 0.5f;

            if (count == 4)
            {
                UIVertex bl = default(UIVertex), tl = default(UIVertex), tr = default(UIVertex), br = default(UIVertex);
                vh.PopulateUIVertex(ref bl, 0);
                vh.PopulateUIVertex(ref tl, 1);
                vh.PopulateUIVertex(ref tr, 2);
                vh.PopulateUIVertex(ref br, 3);
                vh.Clear();
                for (int i = 0; i <= Strips; i++)
                {
                    float u = (float)i / Strips;
                    vh.AddVert(Warp(Lerp(bl, br, u), center, half));
                    vh.AddVert(Warp(Lerp(tl, tr, u), center, half));
                    if (i == 0) continue;
                    int k = i * 2;
                    vh.AddTriangle(k - 2, k - 1, k + 1);
                    vh.AddTriangle(k + 1, k, k - 2);
                }
                return;
            }

            UIVertex v = default(UIVertex);
            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                vh.SetUIVertex(Warp(v, center, half), i);
            }
        }

        private static UIVertex Lerp(UIVertex a, UIVertex b, float u)
        {
            UIVertex v = a;
            v.position = Vector3.Lerp(a.position, b.position, u);
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, u);
            v.color = Color32.Lerp(a.color, b.color, u);
            return v;
        }

        private UIVertex Warp(UIVertex v, Vector2 center, float half)
        {
            float x, y;
            CardFlipMath.Project(v.position.x - center.x, v.position.y - center.y,
                half, flipT, perspective, minSquash, out x, out y);
            v.position = new Vector3(center.x + x * scale, center.y + y * scale, v.position.z);
            if (shade > 0f)
            {
                float light = 1f - shade * CardFlipMath.Lift(flipT);
                Color c = v.color;
                v.color = new Color(c.r * light, c.g * light, c.b * light, c.a);
            }
            return v;
        }
    }
}
