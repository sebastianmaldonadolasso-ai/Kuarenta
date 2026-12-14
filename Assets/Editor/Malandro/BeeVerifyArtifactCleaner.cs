using System.IO;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Compiles de verificación del agent a veces dejan DLL *verify* en
    /// Library/Bee/artifacts/... Si Assembly-CSharp referencia Malandro.Core.verify,
    /// el ILPostProcessor revienta y bloquea Play (AssemblyResolutionException).
    /// Este cleaner borra esos artefactos al cargar el editor y antes de entrar a Play.
    /// </summary>
    [InitializeOnLoad]
    public static class BeeVerifyArtifactCleaner
    {
        static BeeVerifyArtifactCleaner()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= CleanupVerifyArtifacts;
            AssemblyReloadEvents.beforeAssemblyReload += CleanupVerifyArtifacts;
            // Diferido: no tocar disco durante el ctor de domain reload.
            EditorApplication.delayCall += CleanupVerifyArtifacts;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode
                || state == PlayModeStateChange.EnteredEditMode)
            {
                CleanupVerifyArtifacts();
            }
        }

        public static void CleanupVerifyArtifacts()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(projectRoot)) return;

            string dag = Path.Combine(projectRoot, "Library", "Bee", "artifacts", "1900b0aE.dag");
            if (!Directory.Exists(dag)) return;

            int removed = 0;
            try
            {
                foreach (string path in Directory.GetFiles(dag, "*verify*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        File.Delete(path);
                        removed++;
                    }
                    catch
                    {
                        // Archivo bloqueado: Unity lo reintentará en el próximo reload.
                    }
                }
            }
            catch
            {
                return;
            }

            if (removed > 0)
                Debug.Log("Malandro: eliminados " + removed + " artefactos *verify* de Library/Bee (evitan ILPP/Play roto).");
        }

        [MenuItem("Malandro/Clean Bee verify artifacts (fix Play)", false, 5)]
        public static void MenuCleanup()
        {
            CleanupVerifyArtifacts();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "Malandro",
                "Limpieza de *verify* en Library/Bee hecha.\n"
                + "Si Play sigue bloqueado: cerrá Unity, borrá Library/ScriptAssemblies y Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp*, reabrí.",
                "OK");
        }
    }
}
