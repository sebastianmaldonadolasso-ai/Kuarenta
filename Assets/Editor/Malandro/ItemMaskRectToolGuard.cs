using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Persistencia de máscara de ítem = mismo modelo que Portrait Mask:
    /// Hierarchy MaskRoot es la fuente del tamaño; al guardar se escribe al ItemDefinition
    /// vía SerializedProperty + SaveAssetIfDirty. Nunca re-Apply MaskRoot tras Ctrl+S.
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
            // Solo Hierarchy → asset. NO RefreshPreview / Apply (eso era el snap-back).
            CaptureAllSlotsToFraming();
        }

        private static void OnPrefabSaving(GameObject prefabContentsRoot)
        {
            if (prefabContentsRoot == null) return;
            ItemSlotView[] slots =
                prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
            for (int i = 0; i < slots.Length; i++)
                CaptureSlotToFraming(slots[i]);
            // No re-Apply: el prefab guarda el sizeDelta del Rect Tool tal cual.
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

        private static void UpdateSuspendFromToolAndSelection(bool editingItemRect)
        {
            bool wasSuspended = ItemSlotView.IsFramingApplySuspended;
            ItemSlotView.SetSuspendFramingApply(editingItemRect);

            if (wasSuspended && !editingItemRect)
            {
                ItemSlotView slot = FindItemSlotInSelection();
                if (slot == null) return;
                CaptureSlotToFraming(slot);
                ItemSlotView.SetSuspendFramingApply(false);
                // Solo arte (applyMaskBox=false): MaskRoot del Rect Tool se queda.
                slot.RefreshPreview();
            }
        }

        private static void CaptureAllSlotsToFraming()
        {
            var views = ItemSlotView.CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
                CaptureSlotToFraming(views[i]);
        }

        /// <summary>
        /// MaskRoot → MaskSize/MaskOffset (+ Art → Offset/Zoom) con SerializedProperty
        /// y SaveAssetIfDirty — mismo camino de persistencia que el Inspector de ítems.
        /// </summary>
        public static bool CaptureSlotToFraming(ItemSlotView slot)
        {
            if (slot == null) return false;
            slot.EnsureWired();

            RectTransform mask = slot.MaskRoot;
            if (mask == null) return false;

            ItemDefinition item = ResolveItemForCapture(slot);
            if (item == null) return false;

            int framingIndex = FindIconFramingIndex(item);
            if (framingIndex < 0)
            {
                // Sin framing Icon: crear uno mínimo para no perder el tamaño del Hierarchy.
                MaskDefinition maskDef = slot.DefaultMask;
                if (maskDef == null)
                {
                    maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                        "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
                }

                if (maskDef == null) return false;
                ItemMaskFraming created;
                if (!ItemArtResolve.TryAddDefaultSituationFraming(
                        item, ItemArtSituation.Icon, maskDef, out created))
                    return false;
                EditorUtility.SetDirty(item);
                framingIndex = FindIconFramingIndex(item);
                if (framingIndex < 0) return false;
            }

            float side = ItemMath.SquareMaskSizeFromSizeDelta(
                mask.sizeDelta.x, mask.sizeDelta.y);
            Vector2 maskOffset = mask.anchoredPosition;

            SerializedObject so = new SerializedObject(item);
            so.Update();
            SerializedProperty framings = so.FindProperty("MaskFramings");
            if (framings == null || !framings.isArray || framingIndex >= framings.arraySize)
                return false;

            SerializedProperty entry = framings.GetArrayElementAtIndex(framingIndex);
            SerializedProperty maskSizeProp = entry.FindPropertyRelative("MaskSize");
            SerializedProperty maskOffsetProp = entry.FindPropertyRelative("MaskOffset");
            if (maskSizeProp == null || maskOffsetProp == null) return false;

            Undo.RecordObject(item, "Capture Item Mask Rect to framing");
            maskSizeProp.floatValue = side;
            maskOffsetProp.vector2Value = maskOffset;

            RectTransform art = slot.ArtRect;
            if (art != null)
            {
                SerializedProperty offset = entry.FindPropertyRelative("Offset");
                SerializedProperty zoom = entry.FindPropertyRelative("Zoom");
                SerializedProperty rot = entry.FindPropertyRelative("RotationDegrees");
                SerializedProperty flipX = entry.FindPropertyRelative("FlipHorizontal");
                SerializedProperty flipY = entry.FindPropertyRelative("FlipVertical");
                if (offset != null) offset.vector2Value = art.anchoredPosition;
                if (zoom != null)
                {
                    float z = Mathf.Abs(art.localScale.x);
                    if (z < CharacterArtMath.MinZoom) z = CharacterArtMath.MinZoom;
                    if (z > CharacterArtMath.MaxZoom) z = CharacterArtMath.MaxZoom;
                    zoom.floatValue = z;
                }

                if (rot != null)
                {
                    rot.floatValue = CharacterArtMath.NormalizeRotationDegrees(
                        art.localEulerAngles.z);
                }

                if (flipX != null) flipX.boolValue = art.localScale.x < 0f;
                if (flipY != null) flipY.boolValue = art.localScale.y < 0f;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
            return true;
        }

        private static ItemDefinition ResolveItemForCapture(ItemSlotView slot)
        {
            if (slot == null) return null;
            ItemDefinition item = slot.ResolveEditModeItem();
            if (item != null) return item;
            return slot.LastAppliedItem;
        }

        private static int FindIconFramingIndex(ItemDefinition item)
        {
            if (item == null || item.MaskFramings == null) return -1;
            for (int i = 0; i < item.MaskFramings.Length; i++)
            {
                ItemMaskFraming entry = item.MaskFramings[i];
                if (entry == null) continue;
                if (!string.IsNullOrWhiteSpace(entry.CustomKey)) continue;
                if (entry.Situation != ItemArtSituation.Icon) continue;
                return i;
            }

            return -1;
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
