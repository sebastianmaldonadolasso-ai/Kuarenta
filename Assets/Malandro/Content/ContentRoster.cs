using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Catálogo de personajes y equipos (pool futuro de campaña).</summary>
    [CreateAssetMenu(menuName = "Malandro/Content Roster", fileName = "ContentRoster")]
    public sealed class ContentRoster : ScriptableObject
    {
        public CharacterDefinition[] Characters;
        public TeamDefinition[] Teams;

        public IList<string> CollectCharacterIds()
        {
            var ids = new List<string>();
            if (Characters == null) return ids;
            for (int i = 0; i < Characters.Length; i++)
            {
                CharacterDefinition c = Characters[i];
                if (c == null) continue;
                ids.Add(c.ResolvedId);
            }
            return ids;
        }

        public IList<string> FindDuplicateCharacterIds()
        {
            return ContentIdRules.FindDuplicateIds(CollectCharacterIds());
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            IList<string> dupes = FindDuplicateCharacterIds();
            if (dupes != null && dupes.Count > 0)
            {
                Debug.LogWarning(
                    "[ContentRoster] Character Id duplicado(s): " + string.Join(", ", dupes),
                    this);
            }
        }
#endif
    }
}
