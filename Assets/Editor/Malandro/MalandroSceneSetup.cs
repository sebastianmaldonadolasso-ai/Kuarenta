using System.IO;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Malandro.Editor
{
    public static class MalandroSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/MalandroMatch.unity";
        private const string BuildSettingsPath = "ProjectSettings/EditorBuildSettings.asset";

        [MenuItem("Malandro/Create Playable Match Scene")]
        public static void CreatePlayableMatchScene()
        {
            CardArtLibrary library = CardArtLibraryBuilder.Build();
            if (library == null) return;
            MatchPresentationLibraryBuilder.Build();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string restoreFolder = Path.Combine(projectRoot, "Temp/restore/Malandro");
            Directory.CreateDirectory(restoreFolder);
            string settingsBackup = Path.Combine(restoreFolder, "EditorBuildSettings.asset");
            string settingsSource = Path.Combine(projectRoot, BuildSettingsPath);
            if (File.Exists(settingsSource) && !File.Exists(settingsBackup))
                File.Copy(settingsSource, settingsBackup);

            string absoluteScenePath = Path.Combine(projectRoot, ScenePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (File.Exists(absoluteScenePath))
            {
                string sceneBackup = Path.Combine(restoreFolder, "MalandroMatch.unity");
                if (!File.Exists(sceneBackup)) File.Copy(absoluteScenePath, sceneBackup);
            }

            EnsureBaseScene();
            MatchPrefabBuilder.BuildAll();

            EditorBuildSettingsScene[] oldScenes = EditorBuildSettings.scenes;
            bool found = false;
            for (int i = 0; i < oldScenes.Length; i++)
                if (oldScenes[i].path == ScenePath) found = true;
            if (!found)
            {
                EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[oldScenes.Length + 1];
                oldScenes.CopyTo(updated, 0);
                updated[oldScenes.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = updated;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorUtility.DisplayDialog("Malandro",
                "Escena jugable lista.\n\n" +
                "Edita SIEMPRE MatchCanvas.prefab (Ctrl+S) o Apply Overrides desde la escena.\n" +
                "Build Editable Match Prefabs ya NO regenera posiciones de Powerups/Piles/asientos existentes.\n" +
                "Ver Assets/Malandro/Docs/editable-match-ui.md.",
                "Entendido");
        }

        private static void EnsureBaseScene()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absoluteScenePath = Path.Combine(projectRoot, ScenePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (File.Exists(absoluteScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.12f, 0.095f);
                camera.orthographic = true;
                cameraObject.AddComponent<AudioListener>();
                GameObject match = new GameObject("Malandro Match");
                match.AddComponent<MalandroMatchView>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            if (GameObject.Find("Malandro Match") == null)
            {
                GameObject match = new GameObject("Malandro Match");
                match.AddComponent<MalandroMatchView>();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
        }
    }
}
