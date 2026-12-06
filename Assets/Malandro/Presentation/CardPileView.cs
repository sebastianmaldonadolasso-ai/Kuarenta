using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Montón editable (Pile Us / Pile Them): marco, ancla de aterrizaje, stack de dorsos y contador.
    /// Los dorsos se crean bajo <see cref="StackRoot"/> (excepción runtime tipo cartas).
    /// </summary>
    public sealed class CardPileView : MonoBehaviour
    {
        /// <summary>Contrato: el número sobre el montón no se muestra.</summary>
        public const bool DefaultShowCountLabel = false;

        public RectTransform Root;
        public Image Frame;
        public RectTransform LandingAnchor;
        public RectTransform StackRoot;
        [Tooltip("Legacy: contador de cartas. Debe permanecer oculto (Randi).")]
        public Text CountLabel;

        [Tooltip("Si false (default), el Count no se muestra ni se actualiza en pantalla.")]
        public bool ShowCountLabel = DefaultShowCountLabel;

        [Tooltip("Si true, offsets de apilado van a la izquierda (nosotros).")]
        public bool UsTeam = true;

        private MatchLayoutSettings layout;
        private Sprite backSprite;
        private int displayedCount;
        private float emptyAlpha = 0.5f;
        private float filledAlpha = 1f;

        public int DisplayedCount { get { return displayedCount; } }

        public void Configure(MatchLayoutSettings settings, Sprite cardBack, Sprite frameSprite, bool usTeam)
        {
            layout = settings;
            backSprite = cardBack;
            UsTeam = usTeam;
            if (Root == null) Root = transform as RectTransform;
            if (Frame != null && frameSprite != null) Frame.sprite = frameSprite;
            ApplyCountVisibility();
            ApplyFrameAlpha();
        }

        public Vector2 LandingCanvasPos(RectTransform canvasRoot)
        {
            RectTransform anchor = LandingAnchor != null ? LandingAnchor : (StackRoot != null ? StackRoot : Root);
            if (anchor == null || canvasRoot == null) return Vector2.zero;
            Vector3 world = anchor.position;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRoot,
                RectTransformUtility.WorldToScreenPoint(null, world),
                null,
                out local);
            // Prefer anchored when same canvas space:
            if (anchor.parent == canvasRoot || IsDescendantOf(anchor, canvasRoot))
                return GetCanvasAnchored(anchor, canvasRoot);
            return local;
        }

        private static bool IsDescendantOf(Transform t, Transform ancestor)
        {
            while (t != null)
            {
                if (t == ancestor) return true;
                t = t.parent;
            }
            return false;
        }

        private static Vector2 GetCanvasAnchored(RectTransform target, RectTransform canvasRoot)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRoot,
                RectTransformUtility.WorldToScreenPoint(null, center),
                null,
                out local);
            return local;
        }

        public void SetCount(int count)
        {
            int n = count < 0 ? 0 : count;
            if (n == displayedCount && StackRoot != null && StackRoot.childCount == n)
            {
                ApplyCountVisibility();
                ApplyFrameAlpha();
                return;
            }
            displayedCount = n;
            RebuildStack();
            ApplyCountVisibility();
            ApplyFrameAlpha();
        }

        private void ApplyCountVisibility()
        {
            if (CountLabel == null) return;
            if (ShowCountLabel)
            {
                CountLabel.gameObject.SetActive(true);
                CountLabel.text = displayedCount.ToString();
            }
            else
            {
                CountLabel.gameObject.SetActive(false);
            }
        }

        public void Clear()
        {
            SetCount(0);
        }

        private void ApplyFrameAlpha()
        {
            if (Frame == null) return;
            Color c = Frame.color;
            c.a = displayedCount > 0 ? filledAlpha : emptyAlpha;
            Frame.color = c;
        }

        private void RebuildStack()
        {
            if (StackRoot == null) return;
            for (int i = StackRoot.childCount - 1; i >= 0; i--)
                Destroy(StackRoot.GetChild(i).gameObject);

            if (displayedCount <= 0 || backSprite == null) return;

            float gmScale = layout != null ? layout.GmScale : 0.5f;
            float stepX = (layout != null ? layout.PileStepXGm : CardPileMath.DefaultStepXGm) * gmScale;
            float stepY = (layout != null ? layout.PileStepYGm : CardPileMath.DefaultStepYGm) * gmScale;
            float scaleBase = layout != null ? layout.PileScaleBase : CardPileMath.DefaultScaleBase;
            float scaleStep = layout != null ? layout.PileScaleStep : CardPileMath.DefaultScaleStep;
            float angMin = layout != null ? layout.PileAngleMinDeg : CardPileMath.DefaultAngleMinDeg;
            float angMax = layout != null ? layout.PileAngleMaxDeg : CardPileMath.DefaultAngleMaxDeg;
            float cardSize = layout != null ? layout.CardSize : 225f;

            for (int i = 0; i < displayedCount; i++)
            {
                float ox, oy;
                CardPileMath.StackOffsetCanvas(UsTeam, i, stepX, stepY, out ox, out oy);
                float scale = CardPileMath.StackScale(i, scaleBase, scaleStep);
                float angle = CardPileMath.StackAngleDeg(i, displayedCount, UsTeam, angMin, angMax);

                GameObject go = new GameObject("Pile card " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(StackRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cardSize, cardSize);
                rt.anchoredPosition = new Vector2(ox, oy);
                rt.localRotation = Quaternion.Euler(0f, 0f, angle);
                rt.localScale = new Vector3(scale, scale, 1f);
                Image img = go.GetComponent<Image>();
                img.sprite = backSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }
    }
}
