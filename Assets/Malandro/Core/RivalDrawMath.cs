using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Sorteo de rivales de una run. Cada rival sale una sola vez mientras queden rivales nuevos.
    /// </summary>
    public static class RivalDrawMath
    {
        /// <summary>
        /// Elige al azar un índice del pool entre los rivales elegibles que todavía no salieron.
        /// used guarda los rivales enfrentados, en orden. Devuelve -1 si no hay ningún rival elegible.
        /// Si todos ya salieron, recycled queda en true y se sortea otra vuelta entre todos
        /// los elegibles, menos el último enfrentado cuando hay otro.
        /// </summary>
        public static int Pick<T>(
            IList<T> pool,
            Func<T, bool> isEligible,
            IList<T> used,
            Func<int, int> randomIndex,
            out bool recycled)
        {
            recycled = false;
            if (pool == null || pool.Count == 0) return -1;

            var eligible = new List<int>();
            var fresh = new List<int>();
            for (int i = 0; i < pool.Count; i++)
            {
                T team = pool[i];
                if (isEligible != null && !isEligible(team)) continue;
                if (ContainsTeam(pool, eligible, team)) continue;
                eligible.Add(i);
                if (!Contains(used, team))
                    fresh.Add(i);
            }

            if (eligible.Count == 0) return -1;
            if (fresh.Count > 0) return Choose(fresh, randomIndex);

            recycled = true;
            if (eligible.Count > 1 && used != null && used.Count > 0)
            {
                T last = used[used.Count - 1];
                for (int i = 0; i < eligible.Count; i++)
                {
                    if (!Same(pool[eligible[i]], last)) continue;
                    eligible.RemoveAt(i);
                    break;
                }
            }
            return Choose(eligible, randomIndex);
        }

        private static int Choose(List<int> options, Func<int, int> randomIndex)
        {
            int choice = randomIndex != null ? randomIndex(options.Count) : 0;
            if (choice < 0) choice = 0;
            if (choice >= options.Count) choice = options.Count - 1;
            return options[choice];
        }

        private static bool ContainsTeam<T>(IList<T> pool, List<int> indices, T team)
        {
            for (int i = 0; i < indices.Count; i++)
            {
                if (Same(pool[indices[i]], team)) return true;
            }
            return false;
        }

        private static bool Contains<T>(IList<T> list, T team)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (Same(list[i], team)) return true;
            }
            return false;
        }

        private static bool Same<T>(T a, T b)
        {
            return EqualityComparer<T>.Default.Equals(a, b);
        }
    }
}
