using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Malandro.Presentation
{
    /// <summary>
    /// Slot de ítem editable en prefab/escena (Powerup 0/1).
    /// No crea UI en runtime: solo enlaza datos a nodos ya existentes.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ItemSlotView : MonoBehaviour
    {
        [Header("Editable en prefab")]
        public RectTransform SlotRoot;
        public Image BackgroundImage;
        public Image FrameImage;
        [Tooltip("Icono simple (hijo Item). Usado si no hay Mask/Art.")]
        public Image IconImage;

        [Header("Máscara opcional (pipeline como personajes)")]
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public RectTransform ArtRect;
        public Image ArtImage;
        public MaskDefinition DefaultMask;

        [Header("Slot / preview")]
        public ItemSlotId SlotId = ItemSlotId.Slot0;
        [Tooltip("Ítem mostrado en Edit Mode (y fallback si el equipo no asigna).")]
        public ItemDefinition PreviewItem;
        [Tooltip("Si true, el arte cubre la máscara antes de aplicar offset/zoom.")]
        public bool CoverMask = true;

        private ItemDefinition lastApplied;
        private bool lastHold;

        private void OnEnable()
        {
            EnsureWired();
            if (!Application.isPlaying)
                RefreshPreview();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            EnsureWired();
            UnityEditor.EditorApplication.delayCall += EditorRefreshIfAlive;
        }

        private void EditorRefreshIfAlive()
        {
            if (this == null || Application.isPlaying) return;
            RefreshPreview();
        }
#endif

        public void RefreshPreview()
        {
            Apply(PreviewItem, holdActive: false);
        }

        public void Apply(ItemDefinition item, bool holdActive = false)
        {
            EnsureWired();
            lastApplied = item;
            lastHold = holdActive;

            Sprite art = item != null
                ? item.ResolveArt(ItemArtSituation.Icon, holdActive)
                : null;

            if (ArtImage != null && MaskRoot != null)
            {
                ApplyMaskedArt(item, art);
                if (IconImage != null)
                    IconImage.enabled = false;
            }
            else if (IconImage != null)
            {
                IconImage.enabled = art != null;
                IconImage.sprite = art;
                IconImage.preserveAspect = true;
            }
        }

        public bool UsesItem(ItemDefinition item)
        {
            if (item == null) return false;
            return PreviewItem == item || lastApplied == item;
        }

        public static void EditorRefreshViewsForItem(ItemDefinition item)
        {
            if (item == null) return;
            List<ItemSlotView> views = CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null || !view.UsesItem(item)) continue;
                view.Apply(item, view.lastHold);
            }
#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        public static List<ItemSlotView> CollectEditorSlotViews()
        {
            var list = new List<ItemSlotView>(4);
            var seen = new HashSet<ItemSlotView>();

            ItemSlotView[] sceneViews =
                Object.FindObjectsByType<ItemSlotView>(FindObjectsInactive.Include);
            AddViews(list, seen, sceneViews);

#if UNITY_EDITOR
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                ItemSlotView[] stageViews =
                    stage.prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
                AddViews(list, seen, stageViews);
            }
#endif
            return list;
        }

        private static void AddViews(
            List<ItemSlotView> list,
            HashSet<ItemSlotView> seen,
            ItemSlotView[] views)
        {
            if (views == null) return;
            for (int i = 0; i < views.Length; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (!seen.Add(view)) continue;
                list.Add(view);
            }
        }

        private void ApplyMaskedArt(ItemDefinition item, Sprite art)
        {
            if (MaskImage != null && DefaultMask != null && DefaultMask.ResolvedMaskSprite != null)
                MaskImage.sprite = DefaultMask.ResolvedMaskSprite;

            if (ArtImage == null) return;
            ArtImage.enabled = art != null;
            ArtImage.sprite = art;
            ArtImage.preserveAspect = true;

            if (item == null || ArtRect == null || MaskRoot == null) return;

            MaskDefinition mask = DefaultMask;
            ArtFraming framing = ItemArtResolve.GetFramingOrDefault(
                item, mask, ItemArtSituation.Icon);

            Vector2 maskSize = MaskRoot.rect.size;
            if (maskSize.x < 1f) maskSize.x = 88f;
            if (maskSize.y < 1f) maskSize.y = 88f;
            float artW = art != null ? art.rect.width : 1f;
            float artH = art != null ? art.rect.height : 1f;

            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskSize.x, maskSize.y, artW, artH, framing, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.sizeDelta = new Vector2(sizeW, sizeH);
            ArtRect.localScale = new Vector3(scaleX, scaleY, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        public void EnsureWired()
        {
            if (SlotRoot == null)
                SlotRoot = transform as RectTransform;

            if (BackgroundImage == null)
                BackgroundImage = GetComponent<Image>();

            if (FrameImage == null)
            {
                Transform frame = transform.Find("Frame");
                if (frame != null) FrameImage = frame.GetComponent<Image>();
            }

            if (IconImage == null)
            {
                Transform item = transform.Find("Item");
                if (item != null) IconImage = item.GetComponent<Image>();
            }

            if (MaskRoot == null)
            {
                Transform mask = transform.Find("Item Mask");
                if (mask != null) MaskRoot = mask as RectTransform;
            }

            if (MaskRoot != null)
            {
                if (MaskImage == null) MaskImage = MaskRoot.GetComponent<Image>();
                if (UiMask == null) UiMask = MaskRoot.GetComponent<Mask>();
                if (ArtRect == null)
                {
                    Transform art = MaskRoot.Find("Art");
                    if (art != null) ArtRect = art as RectTransform;
                }
                if (ArtImage == null && ArtRect != null)
                    ArtImage = ArtRect.GetComponent<Image>();
            }
        }
    }
}
