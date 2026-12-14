using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Raíz editable del banner Super caída (prefab propio).
    /// MatchCanvas referencia una instancia anidada; MatchFxOverlay usa estas refs en Play.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class SuperCaidaBannerView : MonoBehaviour
    {
        [Header("Capas (editables en Prefab Mode)")]
        public CanvasGroup Group;
        public Image Background;
        public Image Portrait;
        public CharacterPortraitMaskView PortraitMask;
        public Image Frame;
        public Text Label;

        private void OnEnable()
        {
            if (Application.isPlaying) return;
            // Una sola vez al abrir: sprite + framing. Luego Rect tool libre (sin OnValidate Apply).
            if (PortraitMask != null)
                PortraitMask.RefreshPreview();
        }
    }
}
