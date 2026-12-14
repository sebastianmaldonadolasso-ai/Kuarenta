using System;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Malandro.Editor
{
    /// <summary>
    /// Estado de editor (SessionState) para previsualizar Hold Art en Inspector/Scene.
    /// No se serializa en el asset ni afecta Play/builds.
    /// </summary>
    [InitializeOnLoad]
    public static class CharacterArtEditorPreview
    {
        private const string KeyPrefix = "Malandro.HoldArtPreview.";
        private const string IndexKey = "Malandro.HoldArtPreview.Index";

        static CharacterArtEditorPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode
                && state != PlayModeStateChange.EnteredPlayMode)
                return;

            ClearAllHoldPreviews();
            RefreshAllMaskViewsMasterArt();
        }

        public static bool GetHoldPreview(CharacterDefinition character)
        {
            string guid = GuidOf(character);
            if (string.IsNullOrEmpty(guid)) return false;
            return SessionState.GetBool(KeyPrefix + guid, false);
        }

        public static void SetHoldPreview(CharacterDefinition character, bool enabled)
        {
            string guid = GuidOf(character);
            if (string.IsNullOrEmpty(guid)) return;

            SessionState.SetBool(KeyPrefix + guid, enabled);
            HashSet<string> index = ReadIndex();
            if (enabled) index.Add(guid);
            else index.Remove(guid);
            WriteIndex(index);
        }

        public static void ClearAllHoldPreviews()
        {
            HashSet<string> index = ReadIndex();
            foreach (string guid in index)
                SessionState.EraseBool(KeyPrefix + guid);
            SessionState.EraseString(IndexKey);
        }

        private static void RefreshAllMaskViewsMasterArt()
        {
            // Alias Object=UnityEngine.Object: evita CS0104 (System.Object) que tumba
            // Assembly-CSharp-Editor y hace desaparecer todos los menús Malandro.
            CharacterPortraitMaskView[] views =
                Object.FindObjectsByType<CharacterPortraitMaskView>(FindObjectsInactive.Include);
            for (int i = 0; i < views.Length; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;
                if (Application.isPlaying) continue;
                view.RefreshPreview();
            }

            SceneView.RepaintAll();
        }

        private static string GuidOf(CharacterDefinition character)
        {
            if (character == null) return null;
            string path = AssetDatabase.GetAssetPath(character);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.AssetPathToGUID(path);
        }

        private static HashSet<string> ReadIndex()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            string raw = SessionState.GetString(IndexKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return set;
            string[] parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
                set.Add(parts[i]);
            return set;
        }

        private static void WriteIndex(HashSet<string> index)
        {
            if (index == null || index.Count == 0)
            {
                SessionState.EraseString(IndexKey);
                return;
            }

            SessionState.SetString(IndexKey, string.Join(";", index));
        }
    }
}
