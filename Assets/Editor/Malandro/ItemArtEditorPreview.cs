using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Tras Play/Stop: reaplicar framing de ItemDefinition (asset) a Powerup 0/1.
    /// El layout de Mask/Art en Scene no debe quedar con valores de Play ni defaults del prefab.
    /// </summary>
    [InitializeOnLoad]
    public static class ItemArtEditorPreview
    {
        static ItemArtEditorPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode
                || state == PlayModeStateChange.EnteredEditMode)
            {
                // delayCall: Unity ya restauró RectTransforms al estado pre-Play.
                EditorApplication.delayCall += RestoreFramingAfterPlayMode;
            }
        }

        private static void RestoreFramingAfterPlayMode()
        {
            if (Application.isPlaying) return;
            ItemSlotView.EditorRestoreAllViewsFromFraming();
            SceneView.RepaintAll();
        }
    }
}
