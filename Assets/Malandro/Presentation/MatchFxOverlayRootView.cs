using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Canvas propio del FX Overlay (banner Super caída / VFX) con Override Sorting.
    /// Editable en Inspector: Sorting Order alto ⇒ encima de Pile Us/Them, scores, HUD.
    /// No altera el orden interno del banner (BG → Label → Portrait → Frame).
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MatchFxOverlayRootView : MonoBehaviour
    {
        [Tooltip("Canvas anidado en FX Overlay (Override Sorting). Se asigna en el prefab.")]
        public Canvas OverlayCanvas;

        [Tooltip("Si true, este canvas ignora el orden de hermanos del MatchCanvas.")]
        public bool OverrideSorting = true;

        [Tooltip(
            "Orden de dibujo sobre el MatchCanvas (0). "
            + "Pile Us/Them y HUD viven en sorting 0 → usar un valor alto (p.ej. 100).")]
        public int SortingOrder = MatchFxMath.DefaultFxOverlaySortingOrder;

        private void OnEnable()
        {
            ApplySorting();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplySorting();
        }
#endif

        /// <summary>Aplica Override Sorting / Sorting Order al Canvas del prefab (no crea Canvas en Play).</summary>
        public void ApplySorting()
        {
            if (OverlayCanvas == null)
                OverlayCanvas = GetComponent<Canvas>();
            if (OverlayCanvas == null)
            {
                Debug.LogError(
                    "MatchFxOverlayRootView: falta Canvas en FX Overlay. "
                    + "Agregalo en el prefab MatchCanvas (no se crea en Play).");
                return;
            }

            OverlayCanvas.overrideSorting = OverrideSorting;
            OverlayCanvas.sortingOrder = SortingOrder;
            // Screen Space Overlay nested: renderMode hereda del root; no forzar Camera.
            if (OverlayCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                && OverlayCanvas.renderMode != RenderMode.ScreenSpaceCamera
                && OverlayCanvas.renderMode != RenderMode.WorldSpace)
            {
                OverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }
    }
}
