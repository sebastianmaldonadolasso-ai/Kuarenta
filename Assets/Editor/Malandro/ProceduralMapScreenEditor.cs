using Malandro.Flow;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(ProceduralMapScreen))]
    public sealed class ProceduralMapScreenEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Generar mapa"))
            {
                var screen = (ProceduralMapScreen)target;
                Undo.RegisterFullObjectHierarchyUndo(screen.gameObject, "Generar mapa");
                if (screen.MapRoot != null)
                    Undo.RegisterFullObjectHierarchyUndo(screen.MapRoot.gameObject, "Generar mapa");
                screen.GenerateForRun();
                EditorUtility.SetDirty(screen);
                if (screen.MapRoot != null)
                    EditorUtility.SetDirty(screen.MapRoot.gameObject);
            }
        }
    }
}
