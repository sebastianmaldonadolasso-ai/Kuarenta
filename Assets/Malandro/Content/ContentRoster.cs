using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Catálogo de personajes, equipos e ítems. Items es el pool general.</summary>
    [CreateAssetMenu(menuName = "Malandro/Content Roster", fileName = "ContentRoster")]
    public sealed class ContentRoster : ScriptableObject
    {
        public CharacterDefinition[] Characters;
        public TeamDefinition[] Teams;
        [Tooltip("Pool general de ítems y amuletos. Tienda, inicio de mapa y reward sacan de aquí. Un ítem exclusivo o con FueraDelPool no se sortea.")]
        public ItemDefinition[] Items;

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

        public IList<string> CollectItemIds()
        {
            var ids = new List<string>();
            if (Items == null) return ids;
            for (int i = 0; i < Items.Length; i++)
            {
                ItemDefinition item = Items[i];
                if (item == null) continue;
                ids.Add(item.ResolvedId);
            }
            return ids;
        }

        public IList<string> FindDuplicateItemIds()
        {
            return ContentIdRules.FindDuplicateIds(CollectItemIds());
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

            IList<string> itemDupes = FindDuplicateItemIds();
            if (itemDupes != null && itemDupes.Count > 0)
            {
                Debug.LogWarning(
                    "[ContentRoster] Item Id duplicado(s): " + string.Join(", ", itemDupes),
                    this);
            }

            WarnCharactersSharedAcrossTeams();
        }

        private void WarnCharactersSharedAcrossTeams()
        {
            if (Teams == null || Teams.Length < 2) return;

            for (int i = 0; i < Teams.Length; i++)
            {
                TeamDefinition a = Teams[i];
                if (a == null) continue;
                WarnSlotShared(a, a.SeatA, "SeatA");
                WarnSlotShared(a, a.SeatB, "SeatB");
            }
        }

        private void WarnSlotShared(TeamDefinition owner, CharacterDefinition character, string slot)
        {
            if (character == null || Teams == null) return;
            for (int i = 0; i < Teams.Length; i++)
            {
                TeamDefinition other = Teams[i];
                if (other == null || other == owner) continue;
                if (other.SeatA != character && other.SeatB != character) continue;
                Debug.LogWarning(
                    "[ContentRoster] \"" + character.ResolvedDisplayName
                    + "\" está en " + owner.ResolvedDisplayName() + "." + slot
                    + " y también en " + other.ResolvedDisplayName()
                    + ". Recomendación: quítalo de uno.",
                    owner);
            }
        }
#endif
    }
}
