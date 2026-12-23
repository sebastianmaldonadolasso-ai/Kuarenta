using Malandro.Flow;
using UnityEditor;

namespace Malandro.Editor
{
    /// <summary>
    /// Un Play nuevo borra la run del mapa. Volver de un combate no pasa por aquí.
    /// Hace falta porque el domain reload está apagado y SessionState sobrevive.
    /// </summary>
    [InitializeOnLoad]
    public static class RunMapPlayReset
    {
        static RunMapPlayReset()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                RunMapState.ResetForNewPlay();
        }
    }
}
