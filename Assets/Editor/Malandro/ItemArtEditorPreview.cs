using Malandro.Content;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Live preview + restore tras Play/Stop: framing siempre desde ItemDefinition (asset).
    /// </summary>
    [InitializeOnLoad]
    public static class ItemArtEditorPreview
    {
        private const string LivePreviewGuidKey = "Malandro.ItemLivePreview.Guid";

        static ItemArtEditorPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode
                || state == PlayModeStateChange.EnteredPlayMode)
            {
                ClearLivePreview();
                return;
            }

            if (state == PlayModeStateChange.ExitingPlayMode
                || state == PlayModeStateChange.EnteredEditMode)
            {
                // delayCall: RectTransforms ya restaurados al estado pre-Play.
                EditorApplication.delayCall += RestoreFramingAfterPlayMode;
            }
        }

        private static void RestoreFramingAfterPlayMode()
        {
            if (Application.isPlaying) return;
            ItemSlotView.EditorRestoreAllViewsFromFraming();
            SceneView.RepaintAll();
        }

        /// <summary>
        /// Ítem que el Inspector está editando: los Powerup lo resuelven si no hay PreviewItem/Team.
        /// </summary>
        public static void SetLivePreview(ItemDefinition item)
        {
            if (item == null)
            {
                ClearLivePreview();
                return;
            }

            string path = AssetDatabase.GetAssetPath(item);
            if (string.IsNullOrEmpty(path)) return;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;
            SessionState.SetString(LivePreviewGuidKey, guid);
        }

        public static void ClearLivePreview()
        {
            SessionState.EraseString(LivePreviewGuidKey);
        }

        public static ItemDefinition GetLivePreviewItem()
        {
            string guid = SessionState.GetString(LivePreviewGuidKey, string.Empty);
            if (string.IsNullOrEmpty(guid)) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        }
    }
}
