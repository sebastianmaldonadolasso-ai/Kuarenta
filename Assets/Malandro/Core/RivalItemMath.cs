using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Ítems propios de un rival dentro de los slots de su equipo.</summary>
    public static class RivalItemMath
    {
        /// <summary>
        /// Los ítems del rival ocupan primero los slots libres.
        /// Si no queda ninguno, reemplazan slots desde el último.
        /// </summary>
        public static T[] Loadout<T>(IList<T> teamSlots, IList<T> rivalItems) where T : class
        {
            int count = teamSlots != null ? teamSlots.Count : 0;
            var slots = new T[count];
            for (int i = 0; i < count; i++) slots[i] = teamSlots[i];
            if (rivalItems == null) return slots;

            var owned = new List<T>();
            for (int i = 0; i < rivalItems.Count; i++)
                if (rivalItems[i] != null && !owned.Contains(rivalItems[i])) owned.Add(rivalItems[i]);

            for (int i = 0; i < owned.Count; i++)
            {
                if (System.Array.IndexOf(slots, owned[i]) >= 0) continue;
                int target = System.Array.IndexOf(slots, null);
                if (target < 0)
                {
                    for (int s = count - 1; s >= 0; s--)
                    {
                        if (owned.Contains(slots[s])) continue;
                        target = s;
                        break;
                    }
                }
                if (target < 0) break;
                slots[target] = owned[i];
            }
            return slots;
        }
    }
}
