using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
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
        private static ItemSlotView _editedSlot;
        private static VersusItemView _editedVersus;
        private static MapStartOfferOption _editedMap;
        private static RewardItemOption _editedReward;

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
            // Las pantallas cuadradas comparten un framing: no capturar todos los
            // previews del mismo ítem, porque el último pisaría la edición.
            if (FindItemVisScreen() != null)
            {
                CaptureEditedPreview();
                return;
            }

            CaptureAllSlotsToFraming();
        }

        private static void OnPrefabSaving(GameObject prefabContentsRoot)
        {
            if (prefabContentsRoot == null) return;
            ItemSlotView[] slots =
                prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
            for (int i = 0; i < slots.Length; i++)
                CaptureSavedSlot(slots[i]);
            // No re-Apply: el prefab guarda el sizeDelta del Rect Tool tal cual.
        }

        private static void OnEditorUpdate()
        {
            if (Application.isPlaying) return;
            bool editing = SelectionOwnsItemMaskOrArt() && Tools.current == Tool.Rect;
            if (editing)
                RememberEditedPreview();
            if (editing == _lastRectEditing) return;
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
        }

        private static void OnSelectionChanged()
        {
            if (Application.isPlaying) return;
            bool editing = SelectionOwnsItemMaskOrArt() && Tools.current == Tool.Rect;
            if (editing)
                RememberEditedPreview();
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
        }

        private static void UpdateSuspendFromToolAndSelection(bool editingItemRect)
        {
            bool wasSuspended = ItemSlotView.IsFramingApplySuspended;
            ItemSlotView.SetSuspendFramingApply(editingItemRect);

            if (wasSuspended && !editingItemRect)
            {
                CaptureEditedPreview();
                ItemSlotView.SetSuspendFramingApply(false);
                if (_editedSlot != null)
                    _editedSlot.RefreshPreview();
                else
                    ItemVisScreen.EditorRefreshAll();
                ClearEditedPreview();
            }
        }

        private static void CaptureAllSlotsToFraming()
        {
            var views = ItemSlotView.CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
                CaptureSavedSlot(views[i]);
            CaptureItemVisPreviews();
        }

        /// <summary>Los slots rivales solo guardan el encuadre cuando se edita su Art o Mask.</summary>
        private static void CaptureSavedSlot(ItemSlotView slot)
        {
            if (slot != null && slot.RivalSide && slot != _editedSlot) return;
            CaptureSlotToFraming(slot);
        }

        private static void CaptureItemVisPreviews()
        {
            ItemVisScreen[] screens = Object.FindObjectsByType<ItemVisScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                ItemVisScreen screen = screens[i];
                if (screen == null || screen.Item == null) continue;
                CaptureVersusPreview(screen.VersusPreview, screen.Item);
                CaptureVersusPreview(screen.VersusPopupPreview, screen.Item);
                CaptureMapPreview(screen.MapRewardPreview, screen.Item);
                CaptureRewardPreview(screen.RewardPreview, screen.Item);
            }
        }

        private static ItemVisScreen FindItemVisScreen()
        {
            ItemVisScreen[] screens = Object.FindObjectsByType<ItemVisScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null) return screens[i];
            }

            return null;
        }

        private static void RememberEditedPreview()
        {
            _editedSlot = FindItemSlotInSelection();
            _editedVersus = _editedSlot == null ? FindVersusInSelection() : null;
            _editedMap = _editedSlot == null && _editedVersus == null ? FindMapInSelection() : null;
            _editedReward = _editedSlot == null && _editedVersus == null && _editedMap == null
                ? FindRewardInSelection()
                : null;
        }

        private static void CaptureEditedPreview()
        {
            if (_editedSlot != null)
            {
                CaptureSlotToFraming(_editedSlot);
                return;
            }

            ItemVisScreen screen = FindItemVisScreen();
            ItemDefinition item = screen != null ? screen.Item : null;
            if (item == null) return;
            if (_editedVersus != null)
                CaptureVersusPreview(_editedVersus, item);
            else if (_editedMap != null)
                CaptureMapPreview(_editedMap, item);
            else if (_editedReward != null)
                CaptureRewardPreview(_editedReward, item);
        }

        private static void ClearEditedPreview()
        {
            _editedSlot = null;
            _editedVersus = null;
            _editedMap = null;
            _editedReward = null;
        }

        private static void CaptureVersusPreview(VersusItemView view, ItemDefinition item)
        {
            if (view == null || view.ArtImage == null || view.MaskRoot == null) return;
            CaptureMaskedArt(
                item,
                ItemArtSituation.Icon,
                view.MaskRoot,
                view.ArtImage.rectTransform,
                view.DefaultMask);
        }

        private static void CaptureMapPreview(MapStartOfferOption view, ItemDefinition item)
        {
            if (view == null || view.MaskRoot == null || view.ArtRect == null) return;
            CaptureMaskedArt(
                item,
                ItemArtSituation.Icon,
                view.MaskRoot,
                view.ArtRect,
                view.DefaultMask);
        }

        private static void CaptureRewardPreview(RewardItemOption view, ItemDefinition item)
        {
            if (view == null || view.Icon == null || !view.IconRestStored) return;
            RectTransform icon = view.Icon.rectTransform;
            int framingIndex = EnsureSituationFraming(item, ItemArtSituation.Reward, null);
            if (framingIndex < 0) return;

            SerializedObject so = new SerializedObject(item);
            so.Update();
            SerializedProperty entry = so.FindProperty("MaskFramings").GetArrayElementAtIndex(framingIndex);
            Undo.RecordObject(item, "Capture Reward item framing");
            entry.FindPropertyRelative("Offset").vector2Value = icon.anchoredPosition - view.IconRestPosition;
            float rest = Mathf.Abs(view.IconRestScale.x);
            if (rest < 0.001f) rest = 1f;
            float zoom = Mathf.Abs(icon.localScale.x) / rest;
            if (zoom < CharacterArtMath.MinZoom) zoom = CharacterArtMath.MinZoom;
            if (zoom > CharacterArtMath.MaxZoom) zoom = CharacterArtMath.MaxZoom;
            entry.FindPropertyRelative("Zoom").floatValue = zoom;
            entry.FindPropertyRelative("RotationDegrees").floatValue =
                CharacterArtMath.NormalizeRotationDegrees(icon.localEulerAngles.z);
            entry.FindPropertyRelative("FlipHorizontal").boolValue = icon.localScale.x < 0f;
            entry.FindPropertyRelative("FlipVertical").boolValue = icon.localScale.y < 0f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
        }

        private static bool CaptureMaskedArt(
            ItemDefinition item,
            ItemArtSituation situation,
            RectTransform mask,
            RectTransform art,
            MaskDefinition fallbackMask)
        {
            if (item == null || mask == null) return false;
            int framingIndex = EnsureSituationFraming(item, situation, fallbackMask);
            if (framingIndex < 0) return false;

            float side = ItemMath.SquareMaskSizeFromSizeDelta(mask.sizeDelta.x, mask.sizeDelta.y);
            SerializedObject so = new SerializedObject(item);
            so.Update();
            SerializedProperty entry = so.FindProperty("MaskFramings").GetArrayElementAtIndex(framingIndex);
            Undo.RecordObject(item, "Capture item preview framing");
            entry.FindPropertyRelative("MaskSize").floatValue = side;
            entry.FindPropertyRelative("MaskOffset").vector2Value = mask.anchoredPosition;
            if (art != null)
            {
                entry.FindPropertyRelative("Offset").vector2Value = art.anchoredPosition;
                float z = Mathf.Abs(art.localScale.x);
                if (z < CharacterArtMath.MinZoom) z = CharacterArtMath.MinZoom;
                if (z > CharacterArtMath.MaxZoom) z = CharacterArtMath.MaxZoom;
                entry.FindPropertyRelative("Zoom").floatValue = z;
                entry.FindPropertyRelative("RotationDegrees").floatValue =
                    CharacterArtMath.NormalizeRotationDegrees(art.localEulerAngles.z);
                entry.FindPropertyRelative("FlipHorizontal").boolValue = art.localScale.x < 0f;
                entry.FindPropertyRelative("FlipVertical").boolValue = art.localScale.y < 0f;
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
            return true;
        }

        private static int EnsureSituationFraming(
            ItemDefinition item,
            ItemArtSituation situation,
            MaskDefinition fallbackMask)
        {
            situation = ItemArtResolve.FramingSituationForScreen(situation);
            int index = FindSituationFramingIndex(item, situation);
            if (index >= 0) return index;
            MaskDefinition maskDef = fallbackMask;
            if (maskDef == null)
            {
                maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                    "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
            }
            if (maskDef == null && situation != ItemArtSituation.Reward) return -1;
            if (maskDef == null)
            {
                maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                    "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
            }
            ItemMaskFraming created;
            if (!ItemArtResolve.TryAddDefaultSituationFraming(item, situation, maskDef, out created))
                return FindSituationFramingIndex(item, situation);
            if (situation == ItemArtSituation.Reward && created != null)
            {
                created.Offset = Vector2.zero;
                created.Zoom = 1f;
            }
            EditorUtility.SetDirty(item);
            return FindSituationFramingIndex(item, situation);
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

            ItemArtSituation stored = ItemArtResolve.FramingSituationForScreen(slot.ArtSituation);
            int framingIndex = FindSituationFramingIndex(item, stored);
            if (framingIndex < 0)
            {
                // Sin framing cuadrado: crear uno mínimo para no perder el tamaño del Hierarchy.
                MaskDefinition maskDef = slot.DefaultMask;
                if (maskDef == null)
                {
                    maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                        "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
                }

                if (maskDef == null) return false;
                ItemMaskFraming created;
                if (!ItemArtResolve.TryAddDefaultSituationFraming(
                        item, stored, maskDef, out created))
                    return false;
                EditorUtility.SetDirty(item);
                framingIndex = FindSituationFramingIndex(item, stored);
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

        private static int FindSituationFramingIndex(ItemDefinition item, ItemArtSituation situation)
        {
            if (item == null || item.MaskFramings == null) return -1;
            for (int i = 0; i < item.MaskFramings.Length; i++)
            {
                ItemMaskFraming entry = item.MaskFramings[i];
                if (entry == null) continue;
                if (!string.IsNullOrWhiteSpace(entry.CustomKey)) continue;
                if (entry.Situation != situation) continue;
                return i;
            }

            return -1;
        }

        private static bool SelectionOwnsItemMaskOrArt()
        {
            if (!SelectionIsItemPreviewPart(Selection.activeGameObject)) return false;
            if (FindItemSlotInSelection() != null) return true;
            if (FindVersusInSelection() != null) return true;
            if (FindMapInSelection() != null) return true;
            return FindRewardInSelection() != null;
        }

        private static bool SelectionIsItemMaskOrArt(GameObject go)
        {
            return SelectionIsItemPreviewPart(go) && go.name != "Icono";
        }

        private static bool SelectionIsItemPreviewPart(GameObject go)
        {
            if (go == null) return false;
            if (go.name == "Item Mask" || go.name == "Icono") return true;
            if (go.name == "Art")
            {
                Transform parent = go.transform.parent;
                if (parent != null && parent.name == "Item Mask")
                    return true;
            }

            return false;
        }

        private static VersusItemView FindVersusInSelection()
        {
            GameObject go = Selection.activeGameObject;
            if (go == null) return null;
            return go.GetComponentInParent<VersusItemView>();
        }

        private static MapStartOfferOption FindMapInSelection()
        {
            GameObject go = Selection.activeGameObject;
            if (go == null) return null;
            return go.GetComponentInParent<MapStartOfferOption>();
        }

        private static RewardItemOption FindRewardInSelection()
        {
            GameObject go = Selection.activeGameObject;
            if (go == null) return null;
            return go.GetComponentInParent<RewardItemOption>();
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
