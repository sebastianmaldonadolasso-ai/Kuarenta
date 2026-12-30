using Malandro.Content;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Cada ItemDefinition nuevo bajo Assets/Items entra a ContentRoster.Items.
    /// No quita ítems. Para dejar uno fuera: FueraDelPool, ExclusiveCharacter o ExclusiveTeam.
    /// Los de Assets/Items/rivales quedan marcados como ítem de rival.
    /// </summary>
    public sealed class ItemPoolRosterSync : AssetPostprocessor
    {
        private const string RosterPath = "Assets/Resources/Malandro/ContentRoster.asset";

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool dirty = false;
            if (importedAssets != null)
            {
                for (int i = 0; i < importedAssets.Length; i++)
                    dirty |= TryAddPath(importedAssets[i]);
            }
            if (movedAssets != null)
            {
                for (int i = 0; i < movedAssets.Length; i++)
                    dirty |= TryAddPath(movedAssets[i]);
            }
            if (dirty)
                AssetDatabase.SaveAssets();
        }

        private static bool TryAddPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".asset")) return false;
            if (!path.StartsWith(ItemPool.ItemsFolder + "/")) return false;
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null) return false;
            bool marked = MarkRivalFolderItem(item, path);
            return AddToRoster(item) || marked;
        }

        public static bool InRivalFolder(string path)
        {
            return !string.IsNullOrEmpty(path)
                && path.StartsWith(ItemPool.RivalItemsFolder + "/", System.StringComparison.OrdinalIgnoreCase);
        }

        private static bool MarkRivalFolderItem(ItemDefinition item, string path)
        {
            if (item.RivalItem || !InRivalFolder(path)) return false;
            item.RivalItem = true;
            EditorUtility.SetDirty(item);
            return true;
        }

        private static bool AddToRoster(ItemDefinition item)
        {
            ContentRoster roster = AssetDatabase.LoadAssetAtPath<ContentRoster>(RosterPath);
            if (roster == null || item == null) return false;

            int count = roster.Items != null ? roster.Items.Length : 0;
            for (int i = 0; i < count; i++)
            {
                if (roster.Items[i] == item) return false;
            }

            var next = new ItemDefinition[count + 1];
            for (int i = 0; i < count; i++)
                next[i] = roster.Items[i];
            next[count] = item;
            roster.Items = next;
            EditorUtility.SetDirty(roster);
            return true;
        }
    }
}
