using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Tras recompilar, Unity puede reactivar inspectores cuyo objeto de escena
    /// ya fue destruido. El target queda null y la consola muestra
    /// SerializedObjectNotCreatableException.
    /// </summary>
    [InitializeOnLoad]
    public static class StaleInspectorTargetCleanup
    {
        static StaleInspectorTargetCleanup()
        {
            EditorApplication.delayCall += Cleanup;
        }

        private static void Cleanup()
        {
            EditorApplication.delayCall -= Cleanup;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Cleanup;
                return;
            }

            bool removed = false;
            UnityEditor.Editor[] editors = Resources.FindObjectsOfTypeAll<UnityEditor.Editor>();
            for (int i = 0; i < editors.Length; i++)
            {
                UnityEditor.Editor editor = editors[i];
                if (editor == null || !TargetsMissing(editor)) continue;
                Object.DestroyImmediate(editor);
                removed = true;
            }

            if (removed)
                ActiveEditorTracker.sharedTracker.ForceRebuild();
        }

        private static bool TargetsMissing(UnityEditor.Editor editor)
        {
            Object[] targets;
            try
            {
                targets = editor.targets;
            }
            catch (System.Exception)
            {
                return true;
            }

            if (targets == null || targets.Length == 0) return true;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) return true;
            }

            return false;
        }
    }
}
