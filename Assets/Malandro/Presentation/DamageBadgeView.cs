using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Único badge −N de un equipo. Cambia de color según el tipo de daño y respeta
    /// la posición, el tamaño, la rotación, la escala y el sprite que tenga en escena.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class DamageBadgeView : BaseMeshEffect
    {
        /// <summary>Color original del sprite puntaje_resta_bk.</summary>
        public static readonly Color DefaultDamageColor = new Color(187f / 255f, 34f / 255f, 72f / 255f, 1f);
        public static readonly Color DefaultPoisonColor = new Color(0.18f, 0.62f, 0.22f, 1f);

        public Color CaidaColor = DefaultDamageColor;
        public Color LimpiaColor = DefaultDamageColor;
        public Color VenenoColor = DefaultPoisonColor;
        public Color SuperCaidaColor = DefaultDamageColor;
        public Color CartonColor = DefaultDamageColor;
        public Color PoderCartonColor = DefaultDamageColor;

        [Tooltip("Tipo de daño cuyo color se ve en la escena mientras editás. No afecta al juego.")]
        public DamageBadgeKind PreviewKind = DamageBadgeKind.Caida;

        [Tooltip("Voltea en horizontal solo el arte de este objeto. El número y el transform quedan como están.")]
        public bool FlipArtHorizontal;

        [Min(0f)]
        [Tooltip("Segundos mínimos que se ve un daño antes de dar paso al siguiente cuando llegan varios juntos.")]
        public float MinVisibleSec = DamageBadgeMath.DefaultMinVisibleSec;

        [Tooltip("Gráfico que toma el color del tipo de daño. Usá un sprite blanco para que el color se vea fiel.")]
        public Image Background;
        [Tooltip("Texto del daño. Conserva el color que le pongas en su componente Text.")]
        public Text Label;

        private readonly DamageBadgeQueue queue = new DamageBadgeQueue();
        private RectTransform rect;
        private Graphic[] graphics;
        private float[] baseAlpha;
        private Vector2 basePosition;
        private float y;
        private float speedY;
        private float startSpeedY;
        private bool shown;

        public bool IsShowing { get { return shown; } }
        public DamageBadgeKind ShownKind { get { return queue.Kind; } }

        public Color ColorFor(DamageBadgeKind kind)
        {
            switch (kind)
            {
                case DamageBadgeKind.Limpia: return LimpiaColor;
                case DamageBadgeKind.Veneno: return VenenoColor;
                case DamageBadgeKind.SuperCaida: return SuperCaidaColor;
                case DamageBadgeKind.Carton: return CartonColor;
                case DamageBadgeKind.PoderCarton: return PoderCartonColor;
                default: return CaidaColor;
            }
        }

        public Image ResolveBackground()
        {
            return Background != null ? Background : GetComponent<Image>();
        }

        public Text ResolveLabel()
        {
            return Label != null ? Label : GetComponentInChildren<Text>(true);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!FlipArtHorizontal || !IsActive()) return;
            float twiceCenter = ((RectTransform)transform).rect.center.x * 2f;
            UIVertex v = default(UIVertex);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x = twiceCenter - v.position.x;
                vh.SetUIVertex(v, i);
            }
        }

        public void Play(DamageBadgeKind kind, int amount, float duration, float speed, float mergeWindow)
        {
            if (amount <= 0) return;
            if (!shown) Capture();
            startSpeedY = speed;
            if (queue.Push(kind, amount, duration, mergeWindow, MinVisibleSec)) ShowCurrent();
        }

        public void Tick(float dt, float slowdown, float fadeSec)
        {
            if (!shown) return;
            if (queue.Tick(dt, MinVisibleSec))
            {
                ShowCurrent();
                return;
            }
            if (!queue.Active)
            {
                Hide();
                return;
            }
            DamageFeedbackMath.StepFloatMotion(ref y, ref speedY, slowdown, dt);
            rect.anchoredPosition = new Vector2(basePosition.x, y);
            ApplyFade(DamageFeedbackMath.AlphaForTimer(queue.Remaining, fadeSec));
        }

        public void Hide()
        {
            queue.Clear();
            if (shown)
            {
                rect.anchoredPosition = basePosition;
                ApplyFade(1f);
                shown = false;
            }
            gameObject.SetActive(false);
        }

        private void Capture()
        {
            rect = (RectTransform)transform;
            basePosition = rect.anchoredPosition;
            graphics = GetComponentsInChildren<Graphic>(true);
            baseAlpha = new float[graphics.Length];
            for (int i = 0; i < graphics.Length; i++) baseAlpha[i] = graphics[i].color.a;
            shown = true;
        }

        private void ShowCurrent()
        {
            y = basePosition.y;
            speedY = startSpeedY;
            rect.anchoredPosition = basePosition;
            gameObject.SetActive(true);
            Text label = ResolveLabel();
            if (label != null) label.text = DamageFeedbackMath.FormatDeltaText(queue.Amount, false);
            ApplyFade(1f);
        }

        private void ApplyFade(float fade)
        {
            Image background = ResolveBackground();
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic g = graphics[i];
                if (g == null) continue;
                Color c = g.color;
                c.a = baseAlpha[i];
                if (g == background) c = ColorFor(queue.Kind);
                c.a *= fade;
                g.color = c;
            }
        }
    }
}
