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
            // Al entrar a Play: limpiar Hold preview de editor.
            if (state == PlayModeStateChange.ExitingEditMode
                || state == PlayModeStateChange.EnteredPlayMode)
            {
                ClearAllHoldPreviews();
                RefreshAllMaskViewsMasterArt();
                return;
            }

            // Tras Stop: Art vivo (asientos Portrait + Banner) no debe quedar con layout de Play.
            if (state == PlayModeStateChange.ExitingPlayMode
                || state == PlayModeStateChange.EnteredEditMode)
            {
                CharacterPortraitMaskView.SetSuspendFramingApply(false);
                // delayCall: rects/layout ya restaurados por Unity al salir de Play.
                EditorApplication.delayCall += RestoreFramingAfterPlayMode;
            }
        }

        private static void RestoreFramingAfterPlayMode()
        {
            if (Application.isPlaying) return;
            CharacterPortraitMaskView.EditorRestoreAllViewsFromFraming();
            SceneView.RepaintAll();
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
            if (Application.isPlaying) return;
            CharacterPortraitMaskView.EditorRestoreAllViewsFromFraming();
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
