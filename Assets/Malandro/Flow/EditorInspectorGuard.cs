using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>
    /// Al cambiar de escena, el Inspector puede seguir previsualizando una Image
    /// de la escena que se descarga. Esa Image ya está destruida y la consola
    /// muestra MissingReferenceException. Se suelta la selección antes de cargar.
    /// </summary>
    public static class EditorInspectorGuard
    {
        public static void ReleaseSceneSelection()
        {
#if UNITY_EDITOR
            UnityEditor.Selection.activeObject = null;
#endif
        }
    }
}
