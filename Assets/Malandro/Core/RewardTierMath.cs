using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Tier de cada una de las dos opciones de recompensa.</summary>
    [Serializable]
    public sealed class RewardTierPair
    {
        public ItemTier Opcion1 = ItemTier.Gris;
        public ItemTier Opcion2 = ItemTier.Gris;

        public RewardTierPair() { }

        public RewardTierPair(ItemTier first, ItemTier second)
        {
            Opcion1 = first;
            Opcion2 = second;
        }
    }

    /// <summary>Recompensas de un combate de la run, por calificación.</summary>
    [Serializable]
    public sealed class RewardTierRow
    {
        public string Combate;
        public RewardTierPair S = new RewardTierPair();
        public RewardTierPair A = new RewardTierPair();
        public RewardTierPair B = new RewardTierPair();
        public RewardTierPair C = new RewardTierPair();
        public RewardTierPair D = new RewardTierPair();

        /// <summary>Las notas por debajo de D usan D.</summary>
        public RewardTierPair For(char grade)
        {
            switch (char.ToUpperInvariant(grade))
            {
                case 'S': return S;
                case 'A': return A;
                case 'B': return B;
                case 'C': return C;
                default: return D;
            }
        }
    }

    /// <summary>
    /// Sorteo de la recompensa post combate según el número de combate de la run y la nota.
    /// </summary>
    public static class RewardTierMath
    {
        public const int DefaultSucreChancePercent = 10;

        public static RewardTierRow[] DefaultTable()
        {
            const ItemTier g = ItemTier.Gris, b = ItemTier.Azul, p = ItemTier.Morado, o = ItemTier.Dorado;
            return new[]
            {
                Row(1, g, g, g, g, g, g, g, g, g, g),
                Row(2, b, g, b, g, g, g, g, g, g, g),
                Row(3, p, p, p, b, b, b, g, g, g, g),
                Row(4, o, p, p, p, p, b, b, b, g, g),
                Row(5, o, o, o, p, p, p, p, b, b, b)
            };
        }

        private static RewardTierRow Row(int n, params ItemTier[] t)
        {
            return new RewardTierRow
            {
                Combate = "Combate " + n,
                S = new RewardTierPair(t[0], t[1]),
                A = new RewardTierPair(t[2], t[3]),
                B = new RewardTierPair(t[4], t[5]),
                C = new RewardTierPair(t[6], t[7]),
                D = new RewardTierPair(t[8], t[9])
            };
        }

        /// <summary>
        /// combatNumber empieza en 1. Pasado el final de la tabla se usa la última fila.
        /// Una tabla vacía usa la tabla por defecto.
        /// </summary>
        public static RewardTierPair TiersFor(IList<RewardTierRow> table, int combatNumber, char grade)
        {
            if (table == null || table.Count == 0) table = DefaultTable();
            int index = Math.Max(0, Math.Min(combatNumber - 1, table.Count - 1));
            for (int i = index; i >= 0; i--)
            {
                RewardTierPair pair = table[i] != null ? table[i].For(grade) : null;
                if (pair != null) return pair;
            }
            return TiersFor(DefaultTable(), combatNumber, grade);
        }

        /// <summary>Orden de búsqueda: el tier pedido y luego los más cercanos, primero el de abajo.</summary>
        public static ItemTier[] FallbackOrder(ItemTier wanted)
        {
            int center = ItemMath.ClampTier((int)wanted);
            var order = new List<ItemTier> { (ItemTier)center };
            for (int d = 1; d <= ItemMath.MaxTier - ItemMath.MinTier; d++)
            {
                if (center - d >= ItemMath.MinTier) order.Add((ItemTier)(center - d));
                if (center + d <= ItemMath.MaxTier) order.Add((ItemTier)(center + d));
            }
            return order.ToArray();
        }

        /// <summary>
        /// Sortea dos opciones distintas. Los sucres no dependen de la nota ni del tier:
        /// con sucreChancePercent reemplazan una de las dos.
        /// </summary>
        public static T[] Draw<T>(
            IList<T> pool,
            Func<T, ItemTier> tierOf,
            Func<T, bool> isSucre,
            RewardTierPair tiers,
            float sucreChancePercent,
            Func<int, int> randomIndex,
            float sucreRoll,
            IList<T> guaranteed = null,
            int guaranteedSlot = 0) where T : class
        {
            var items = new List<T>();
            var sucres = new List<T>();
            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    T entry = pool[i];
                    if (entry == null) continue;
                    List<T> target = isSucre(entry) ? sucres : items;
                    if (!target.Contains(entry)) target.Add(entry);
                }
            }

            bool sucre = sucres.Count > 0 && sucreChancePercent > 0f
                && (sucreChancePercent >= 100f || sucreRoll * 100f < sucreChancePercent);
            var wanted = new[] { ItemMath.ClampTier(tiers.Opcion1), ItemMath.ClampTier(tiers.Opcion2) };
            var picked = new T[2];

            // Recompensas garantizadas: ocupan su opción sin mirar la tabla de tiers.
            if (guaranteed != null)
            {
                int slot = guaranteedSlot == 1 ? 1 : 0;
                for (int i = 0; i < guaranteed.Count; i++)
                {
                    T drop = guaranteed[i];
                    if (drop == null || drop == picked[0] || drop == picked[1]) continue;
                    if (picked[slot] != null) slot = 1 - slot;
                    if (picked[slot] != null) break;
                    picked[slot] = drop;
                    items.Remove(drop);
                    sucres.Remove(drop);
                }
            }
            if (sucres.Count == 0 || (picked[0] != null && picked[1] != null)) sucre = false;

            if (sucre)
            {
                int slot = picked[0] != null ? 1 : picked[1] != null ? 0 : Index(randomIndex, 2);
                picked[slot] = sucres[Index(randomIndex, sucres.Count)];
            }

            // Primero los tiers exactos, para que un reemplazo no le quite el ítem a la otra opción.
            for (int i = 0; i < 2; i++)
                if (picked[i] == null) picked[i] = Take(items, tierOf, wanted[i], randomIndex);
            for (int i = 0; i < 2; i++)
            {
                if (picked[i] != null) continue;
                foreach (ItemTier tier in FallbackOrder(wanted[i]))
                {
                    picked[i] = Take(items, tierOf, tier, randomIndex);
                    if (picked[i] != null) break;
                }
            }
            if (!sucre && sucres.Count > 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (picked[i] != null) continue;
                    picked[i] = sucres[Index(randomIndex, sucres.Count)];
                    break;
                }
            }

            var result = new List<T>();
            for (int i = 0; i < 2; i++)
                if (picked[i] != null) result.Add(picked[i]);
            return result.ToArray();
        }

        private static T Take<T>(List<T> items, Func<T, ItemTier> tierOf, ItemTier tier, Func<int, int> randomIndex)
            where T : class
        {
            var matches = new List<T>();
            for (int i = 0; i < items.Count; i++)
                if (ItemMath.ClampTier(tierOf(items[i])) == tier) matches.Add(items[i]);
            if (matches.Count == 0) return null;
            T chosen = matches[Index(randomIndex, matches.Count)];
            items.Remove(chosen);
            return chosen;
        }

        private static int Index(Func<int, int> randomIndex, int count)
        {
            int i = randomIndex != null ? randomIndex(count) : 0;
            return Math.Max(0, Math.Min(i, count - 1));
        }
    }
}
