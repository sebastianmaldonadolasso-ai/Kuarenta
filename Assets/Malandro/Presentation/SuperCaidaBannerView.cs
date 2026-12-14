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
            if (Application.isPlaying)
            {
                // Play: el FX Overlay padre ya bloquea raycasts; hijos no deben robar input.
                if (Group != null)
                {
                    Group.blocksRaycasts = false;
                    Group.interactable = false;
                }

                return;
            }

            // Prefab Mode / Edit: permitir seleccionar capas en Scene (Rect tool).
            EnsureEditModePicking();
            if (PortraitMask != null)
                PortraitMask.RefreshPreview();
        }

        /// <summary>
        /// CanvasGroup.blocksRaycasts=false impide pick en Prefab Mode (Canvas Environment).
        /// </summary>
        public void EnsureEditModePicking()
        {
            if (Group == null)
                Group = GetComponent<CanvasGroup>();
            if (Group != null)
            {
                Group.blocksRaycasts = true;
                Group.interactable = true;
            }

            EnableRaycast(Background);
            EnableRaycast(Portrait);
            EnableRaycast(Frame);
            EnableRaycast(Label);
            if (PortraitMask != null)
            {
                EnableRaycast(PortraitMask.MaskImage);
                EnableRaycast(PortraitMask.ArtImage);
            }
        }

        private static void EnableRaycast(Behaviour graphic)
        {
            if (graphic == null) return;
            var g = graphic as Graphic;
            if (g != null) g.raycastTarget = true;
        }
    }
}
