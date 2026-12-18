using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Duplicar ItemDefinition en Project: si el Id copia y choca, asigna uno fresco.
    /// </summary>
    public sealed class ItemDefinitionIdGuard : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets == null) return;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                string path = importedAssets[i];
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".asset")) continue;
                ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null) continue;
                if (!HasDuplicateId(item)) continue;

                AssignUniqueId(item);
                Debug.LogWarning(
                    "[Malandro] ItemDefinition duplicado: Id nuevo «" + item.Id
                    + "» en " + path + " (el Id original ya existía).");
            }
        }

        public static bool HasDuplicateId(ItemDefinition item)
        {
            if (item == null) return false;
            string id = item.ResolvedId;
            if (!ContentIdRules.IsValidId(id)) return false;

            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition");
            int hits = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDefinition other = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (other == null) continue;
                if (!string.Equals(other.ResolvedId, id, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                hits++;
                if (hits > 1) return true;
            }

            return false;
        }

        public static void AssignUniqueId(ItemDefinition item)
        {
            if (item == null) return;
            string baseId = ContentIdRules.NormalizeId(item.name, "item");
            if (string.IsNullOrWhiteSpace(baseId)) baseId = "item";

            var used = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDefinition other = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (other == null || other == item) continue;
                if (ContentIdRules.IsValidId(other.ResolvedId))
                    used.Add(other.ResolvedId);
            }

            string candidate = baseId;
            int n = 2;
            while (used.Contains(candidate))
            {
                candidate = baseId + "_" + n;
                n++;
            }

            Undo.RecordObject(item, "Assign unique Item Id");
            item.Id = candidate;
            EditorUtility.SetDirty(item);
        }
    }
}
