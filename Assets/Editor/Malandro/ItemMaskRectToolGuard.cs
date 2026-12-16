using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Rect Tool en Item Mask / Art: suspende Apply para no pisar el drag.
    /// Al guardar (Ctrl+S / Prefab Save) escribe MaskSize/MaskOffset (+ Art) al ItemDefinition.
    /// </summary>
    [InitializeOnLoad]
    public static class ItemMaskRectToolGuard
    {
        private static bool _lastRectEditing;

        static ItemMaskRectToolGuard()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            Selection.selectionChanged += OnSelectionChanged;
            PrefabStage.prefabSaving -= OnPrefabSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;
            EditorSceneManager.sceneSaving -= OnSceneSaving;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
        }

        private static void OnSceneSaving(UnityEngine.SceneManagement.Scene scene, string path)
        {
            CaptureAllSlotsToFraming(reapplyAfter: true);
        }

        private static void OnPrefabSaving(GameObject prefabContentsRoot)
        {
            if (prefabContentsRoot == null) return;
            ItemSlotView[] slots =
                prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
            for (int i = 0; i < slots.Length; i++)
                CaptureSlotToFraming(slots[i]);
            ItemSlotView.SetSuspendFramingApply(false);
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                    slots[i].RefreshPreview();
            }
        }

        private static void OnEditorUpdate()
        {
            if (Application.isPlaying) return;
            bool editing = SelectionOwnsItemMaskOrArt() && Tools.current == Tool.Rect;
            if (editing == _lastRectEditing) return;
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
        }

        private static void OnSelectionChanged()
        {
            if (Application.isPlaying) return;
            bool editing = SelectionOwnsItemMaskOrArt() && Tools.current == Tool.Rect;
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
        }

        /// <summary>
        /// Suspende Apply solo mientras Rect tool edita Item Mask / Art.
        /// Al soltar: escribe Hierarchy → ItemDefinition y reaplica (cuadrado limpio).
        /// </summary>
        private static void UpdateSuspendFromToolAndSelection(bool editingItemRect)
        {
            bool wasSuspended = ItemSlotView.IsFramingApplySuspended;
            ItemSlotView.SetSuspendFramingApply(editingItemRect);

            if (wasSuspended && !editingItemRect)
            {
                ItemSlotView slot = FindItemSlotInSelection();
                if (slot != null)
                {
                    CaptureSlotToFraming(slot);
                    ItemSlotView.SetSuspendFramingApply(false);
                    slot.RefreshPreview();
                }
            }
        }

        private static void CaptureAllSlotsToFraming(bool reapplyAfter)
        {
            var views = ItemSlotView.CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
                CaptureSlotToFraming(views[i]);

            if (!reapplyAfter) return;

            ItemSlotView.SetSuspendFramingApply(false);
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view != null)
                    view.RefreshPreview();
            }
        }

        /// <summary>
        /// MaskRoot sizeDelta/anchoredPosition → MaskSize/MaskOffset;
        /// Art → Offset/Zoom/Rot/Flip cuando hay ArtRect.
        /// </summary>
        public static bool CaptureSlotToFraming(ItemSlotView slot)
        {
            if (slot == null) return false;
            slot.EnsureWired();

            ItemDefinition item = slot.ResolveEditModeItem();
            if (item == null) return false;

            ItemMaskFraming framing = ItemArtResolve.FindIconFraming(item);
            if (framing == null) return false;

            Undo.RecordObject(item, "Capture Item Mask Rect to framing");

            RectTransform mask = slot.MaskRoot;
            if (mask != null)
            {
                framing.MaskSize = ItemMath.SquareMaskSizeFromSizeDelta(
                    mask.sizeDelta.x, mask.sizeDelta.y);
                framing.MaskOffset = mask.anchoredPosition;
            }

            RectTransform art = slot.ArtRect;
            if (art != null)
            {
                framing.Offset = art.anchoredPosition;
                float zoom = Mathf.Abs(art.localScale.x);
                if (zoom < CharacterArtMath.MinZoom) zoom = CharacterArtMath.MinZoom;
                if (zoom > CharacterArtMath.MaxZoom) zoom = CharacterArtMath.MaxZoom;
                framing.Zoom = zoom;
                framing.RotationDegrees =
                    CharacterArtMath.NormalizeRotationDegrees(art.localEulerAngles.z);
                framing.FlipHorizontal = art.localScale.x < 0f;
                framing.FlipVertical = art.localScale.y < 0f;
            }

            EditorUtility.SetDirty(item);
            return true;
        }

        private static bool SelectionOwnsItemMaskOrArt()
        {
            return FindItemSlotInSelection() != null
                   && SelectionIsItemMaskOrArt(Selection.activeGameObject);
        }

        private static bool SelectionIsItemMaskOrArt(GameObject go)
        {
            if (go == null) return false;
            if (go.name == "Item Mask") return true;
            if (go.name == "Art")
            {
                Transform parent = go.transform.parent;
                if (parent != null && parent.name == "Item Mask")
                    return true;
            }

            return false;
        }

        private static ItemSlotView FindItemSlotInSelection()
        {
            GameObject go = Selection.activeGameObject;
            if (go == null) return null;
            ItemSlotView slot = go.GetComponent<ItemSlotView>();
            if (slot != null) return slot;
            return go.GetComponentInParent<ItemSlotView>();
        }
    }
}
