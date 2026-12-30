using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Aviso "Nueva Ronda" entre rondas. Fondo y texto son hijos editables.
    /// El texto y sus traducciones viven en el LocalizedUiText del hijo Text.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NewRoundBannerView : MonoBehaviour
    {
        [Tooltip("Desmarcado = la ronda nueva empieza sin aviso.")]
        public bool ShowBanner = true;

        [Header("Objetos editables")]
        [Tooltip("Fondo que oscurece la pantalla. Su color se cambia en el Image del hijo Background.")]
        public CanvasGroup Background;
        [Tooltip("Texto del aviso. Contenido, idiomas, fuente y posición se editan en el hijo Text.")]
        public CanvasGroup Label;

        [Header("Oscurecido")]
        [Tooltip("Cuánto se oscurece la pantalla. 0 = nada, 1 = fondo opaco.")]
        [Range(0f, 1f)] public float DimOpacity = 0.65f;

        [Header("Tiempos (segundos)")]
        [Tooltip("Tiempo que tarda la pantalla en oscurecerse.")]
        [Min(0f)] public float DimInSec = 0.3f;
        [Tooltip("Tiempo que tarda el texto en aparecer.")]
        [Min(0f)] public float TextInSec = 0.25f;
        [Tooltip("Tiempo que el texto queda visible.")]
        [Min(0f)] public float HoldSec = 1.2f;
        [Tooltip("Tiempo que tarda el texto en irse.")]
        [Min(0f)] public float TextOutSec = 0.25f;
        [Tooltip("Tiempo que tarda la pantalla en volver a su color normal.")]
        [Min(0f)] public float DimOutSec = 0.3f;

        [Header("Reparto")]
        [Tooltip("Marcado = al terminar el aviso, las cartas entran una a una con la animación de reparto de MatchLayoutSettings. Desmarcado = aparecen de golpe.")]
        public bool AnimateDeal = true;

        [Header("Edición")]
        [Tooltip("Muestra el aviso en la escena para ajustarlo. En Play siempre arranca oculto.")]
        public bool PreviewInEditor;

        private float elapsed;

        public bool IsPlaying { get; private set; }

        public bool CanShow
        {
            get { return ShowBanner && enabled && gameObject.activeInHierarchy && Timing.Total > 0f; }
        }

        public bool FullyDimmed
        {
            get { return NewRoundBannerMath.FullyDimmed(Timing, elapsed); }
        }

        private NewRoundBannerTiming Timing
        {
            get
            {
                return new NewRoundBannerTiming
                {
                    DimIn = DimInSec, TextIn = TextInSec, Hold = HoldSec, TextOut = TextOutSec, DimOut = DimOutSec
                };
            }
        }

        private void Awake()
        {
            if (Application.isPlaying) Hide();
        }

        public void Play()
        {
            elapsed = 0f;
            IsPlaying = true;
            // Encima de todo el HUD. El cursor tiene su propio orden de dibujo.
            transform.SetAsLastSibling();
            SetBlocksRaycasts(true);
            Apply();
        }

        /// <summary>Avanza el aviso. True cuando terminó.</summary>
        public bool Tick(float dt)
        {
            if (!IsPlaying) return true;
            elapsed += Mathf.Max(0f, dt);
            if (elapsed >= Timing.Total)
            {
                Hide();
                return true;
            }
            Apply();
            return false;
        }

        public void Hide()
        {
            IsPlaying = false;
            elapsed = 0f;
            SetBlocksRaycasts(false);
            SetLayers(0f, 0f);
        }

        private void Apply()
        {
            float dim, text;
            NewRoundBannerMath.Evaluate(Timing, elapsed, out dim, out text);
            SetLayers(Mathf.SmoothStep(0f, 1f, dim), Mathf.SmoothStep(0f, 1f, text));
        }

        private void SetLayers(float dim, float text)
        {
            float background = Mathf.Clamp01(DimOpacity) * dim;
            if (Background != null && Background.alpha != background) Background.alpha = background;
            if (Label != null && Label.alpha != text) Label.alpha = text;
        }

        private void SetBlocksRaycasts(bool block)
        {
            if (Background != null) Background.blocksRaycasts = block;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += ApplyEditorPreview;
        }

        private void ApplyEditorPreview()
        {
            if (this == null || Application.isPlaying) return;
            if (UnityEditor.EditorUtility.IsPersistent(this)) return;
            float shown = PreviewInEditor ? 1f : 0f;
            SetLayers(shown, shown);
        }
#endif
    }
}
