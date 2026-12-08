using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Pure capture helpers (igual, suma, arrastre, preferred AI index).
    /// No UnityEngine dependency — EditMode tests target this class.
    /// </summary>
    public static class CaptureRules
    {
        public static readonly int[] Ranks = { 1, 2, 3, 4, 5, 6, 7, 11, 12, 13 };
        public static readonly int[] Sequence = { 1, 2, 3, 4, 5, 6, 7, 11, 12, 13 };
        public const int TableSlotCount = 9;

        /// <summary>Daño de limpia (mesa vacía tras captura). Paridad GM: limpia_danio = 2.</summary>
        public const int LimpiaDamage = 2;

        /// <summary>Daño de caída normal (sin hold). Paridad GM: danio_caida = 2.</summary>
        public const int KnockdownDamage = 2;

        /// <summary>Daño de supercaída (carta jugada desde hold). Paridad GM: danio_caida = 4.</summary>
        public const int SuperKnockdownDamage = 4;

        public static List<CaptureOption> GetCaptureOptions(
            Card card,
            IList<Card> table,
            Card lastUncaptured,
            TeamId? lastUncapturedTeam,
            TeamId team)
        {
            List<CaptureOption> options = new List<CaptureOption>();
            if (card == null || table == null) return options;

            for (int i = 0; i < table.Count; i++)
            {
                Card target = table[i];
                if (target.Rank != card.Rank) continue;
                bool knockdown = lastUncaptured != null
                    && lastUncaptured.Rank == target.Rank
                    && lastUncaptured.Suit == target.Suit
                    && lastUncapturedTeam.HasValue
                    && lastUncapturedTeam.Value != team;
                options.Add(new CaptureOption
                {
                    Kind = CaptureKind.Equal,
                    TableCards = new List<Card> { target },
                    IsKnockdown = knockdown
                });
            }

            if (card.Rank <= 7)
            {
                for (int aIndex = 0; aIndex < table.Count; aIndex++)
                {
                    Card a = table[aIndex];
                    if (a.Rank > 7) continue;
                    for (int bIndex = aIndex + 1; bIndex < table.Count; bIndex++)
                    {
                        Card b = table[bIndex];
                        if (b.Rank <= 7 && a.Rank + b.Rank == card.Rank)
                        {
                            options.Add(new CaptureOption
                            {
                                Kind = CaptureKind.Sum,
                                TableCards = new List<Card> { a, b },
                                IsKnockdown = false
                            });
                        }
                    }
                }
            }

            return options;
        }

        public static int PreferredCaptureIndex(IList<CaptureOption> options)
        {
            if (options == null || options.Count == 0) return 0;
            for (int i = 0; i < options.Count; i++)
                if (options[i].IsKnockdown) return i;
            return 0;
        }

        /// <summary>
        /// After removing the option targets, keep taking the next SEQUENCE rank
        /// present on the table (scan from the end, GM parity).
        /// </summary>
        public static List<Card> TakeChain(IList<Card> table, int startRank)
        {
            List<Card> taken = new List<Card>();
            int rank = startRank;
            while (true)
            {
                int index = Array.IndexOf(Sequence, rank);
                if (index < 0 || index >= Sequence.Length - 1) break;
                int nextRank = Sequence[index + 1];
                Card chain = null;
                for (int i = table.Count - 1; i >= 0; i--)
                {
                    if (table[i].Rank == nextRank)
                    {
                        chain = table[i];
                        table.RemoveAt(i);
                        break;
                    }
                }
                if (chain == null) break;
                taken.Add(chain);
                rank = nextRank;
            }
            return taken;
        }

        public static int FindFreeGridSlot(IList<Card> table)
        {
            bool[] used = new bool[TableSlotCount];
            if (table != null)
            {
                for (int i = 0; i < table.Count; i++)
                {
                    int? slot = table[i].GridIndex;
                    if (slot.HasValue && slot.Value >= 0 && slot.Value < TableSlotCount)
                        used[slot.Value] = true;
                }
            }
            for (int i = 0; i < TableSlotCount; i++)
                if (!used[i]) return i;
            return table == null || table.Count == 0 ? 0 : (table.Count - 1) % TableSlotCount;
        }

        /// <summary>
        /// Daño del poder de cartón (cartas − 14, umbral 20, tope 40).
        /// Ya no se usa al fin de ronda; el conteo por ronda fue retirado.
        /// </summary>
        public static int DamageFromCarton(int count)
        {
            return CartonPowerMath.DamageFromCards(count);
        }
    }
}
