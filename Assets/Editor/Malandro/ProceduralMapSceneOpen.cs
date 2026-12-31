using Malandro.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Malandro.Editor
{
    /// <summary>
    /// Al abrir MapaProcedural en el editor, genera el mapa con los valores de MapCanvas.
    /// No corre en Play: ahí genera ProceduralMapScreen.Awake.
    /// </summary>
    [InitializeOnLoad]
    public static class ProceduralMapSceneOpen
    {
        public const string ScenePath = "Assets/Scenes/MapaProcedural.unity";

        static ProceduralMapSceneOpen()
        {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (scene.path != ScenePath)
                return;

            EditorApplication.delayCall += () => GenerateOpenScene(scene);
        }

        private static void GenerateOpenScene(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                return;

            ProceduralMapScreen screen = FindScreen(scene);
            if (screen == null)
                return;

            Undo.RegisterFullObjectHierarchyUndo(screen.gameObject, "Generar mapa al abrir");
            if (screen.MapRoot != null)
                Undo.RegisterFullObjectHierarchyUndo(screen.MapRoot.gameObject, "Generar mapa al abrir");
            screen.GenerateOnOpen();
            EditorUtility.SetDirty(screen);
            if (screen.MapRoot != null)
                EditorUtility.SetDirty(screen.MapRoot.gameObject);
            if (screen.Summary != null)
                EditorUtility.SetDirty(screen.Summary);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static ProceduralMapScreen FindScreen(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                ProceduralMapScreen screen = roots[i].GetComponentInChildren<ProceduralMapScreen>(true);
                if (screen != null)
                    return screen;
            }

            return null;
        }
    }
}
