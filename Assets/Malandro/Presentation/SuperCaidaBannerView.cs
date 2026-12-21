using Malandro.Core;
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

        [Header("Tamaño (Prefab Mode = Play)")]
        [Tooltip(
            "Si está activo, el root usa DesignSize centrado (no stretch al padre). "
            + "Así la máscara mide lo mismo en Prefab Mode y en MatchCanvas 3840×2160.")]
        public bool UseDesignSize = true;

        [Tooltip("Tamaño del banner en unidades del Canvas (MatchCanvas reference 3840×2160).")]
        public Vector2 DesignSize = new Vector2(
            MatchFxMath.RefWidth, MatchFxMath.RefHeight);

        private void OnEnable()
        {
            ApplyDesignSizeAndLayerOrder();
            // Prefab Mode: medir máscara con DesignSize antes de Apply (si no, CoverSize usa 100px).
            Canvas.ForceUpdateCanvases();
            RectTransform root = transform as RectTransform;
            if (root != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);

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
            {
                if (PortraitMask.ArtImage != null)
                    PortraitMask.ArtImage.enabled = true;
                PortraitMask.RefreshPreview();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (DesignSize.x < 1f) DesignSize.x = MatchFxMath.RefWidth;
            if (DesignSize.y < 1f) DesignSize.y = MatchFxMath.RefHeight;
            ApplyDesignSizeAndLayerOrder();
        }
#endif

        /// <summary>
        /// Misma caja y orden de capas que el prefab (portrait sobre el texto).
        /// Llamar también desde MatchFxOverlay.ShowBanner para no depender solo de OnEnable.
        /// </summary>
        public void ApplyDesignSizeAndLayerOrder()
        {
            RectTransform root = transform as RectTransform;
            if (UseDesignSize && root != null)
            {
                root.anchorMin = new Vector2(0.5f, 0.5f);
                root.anchorMax = new Vector2(0.5f, 0.5f);
                root.pivot = new Vector2(0.5f, 0.5f);
                root.sizeDelta = DesignSize;
                root.anchoredPosition = Vector2.zero;
                root.localScale = Vector3.one;
            }

            // Atrás→adelante: BG, Label, Portrait, Frame (portrait encima del texto).
            // No usar Label.SetSiblingIndex(2) como hacía ShowBanner (ponía texto sobre el arte).
            SetSiblingIfPresent(Background != null ? Background.transform : null, 0);
            SetSiblingIfPresent(Label != null ? Label.transform : null, 1);
            SetSiblingIfPresent(Portrait != null ? Portrait.transform : null, 2);
            SetSiblingIfPresent(Frame != null ? Frame.transform : null, 3);
        }

        private static void SetSiblingIfPresent(Transform t, int index)
        {
            if (t == null) return;
            t.SetSiblingIndex(index);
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
