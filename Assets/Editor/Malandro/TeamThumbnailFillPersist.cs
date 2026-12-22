using System.Collections.Generic;
using Malandro.Flow;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Al salir de Play, Unity recarga la escena de antes del Play.
    /// Conserva el FillColor que se editó en cada Thumbnail y lo vuelve a escribir.
    /// </summary>
    [InitializeOnLoad]
    public static class TeamThumbnailFillPersist
    {
        private static Dictionary<string, Color> playFillColors;

        static TeamThumbnailFillPersist()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                playFillColors = Capture();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode && playFillColors != null)
                EditorApplication.delayCall += RestoreAfterPlay;
        }

        private static void RestoreAfterPlay()
        {
            EditorApplication.delayCall -= RestoreAfterPlay;
            if (Application.isPlaying || playFillColors == null) return;

            Dictionary<string, Color> saved = playFillColors;
            playFillColors = null;

            TeamThumbnailView[] views = Object.FindObjectsByType<TeamThumbnailView>(FindObjectsInactive.Include);
            for (int i = 0; i < views.Length; i++)
            {
                TeamThumbnailView view = views[i];
                if (view == null) continue;

                Color color;
                if (!saved.TryGetValue(KeyOf(view), out color)) continue;
                if (view.SerializedFillColor == color) continue;

                Undo.RecordObject(view, "Restore thumbnail fill color");
                view.SerializedFillColor = color;
                EditorUtility.SetDirty(view);
            }
        }

        private static Dictionary<string, Color> Capture()
        {
            var colors = new Dictionary<string, Color>();
            TeamThumbnailView[] views = Object.FindObjectsByType<TeamThumbnailView>(FindObjectsInactive.Include);
            for (int i = 0; i < views.Length; i++)
            {
                TeamThumbnailView view = views[i];
                if (view == null) continue;
                colors[KeyOf(view)] = view.SerializedFillColor;
            }

            return colors;
        }

        private static string KeyOf(TeamThumbnailView view)
        {
            Transform t = view.transform;
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return view.gameObject.scene.path + ":" + path;
        }
    }
}
