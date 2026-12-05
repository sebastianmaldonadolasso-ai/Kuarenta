using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Orden de paradas de recolección (GM obj_animacion_captura / paradas):
    /// primero la(s) carta(s) objetivo de la jugada, luego arrastre en secuencia ascendente.
    /// </summary>
    public static class CaptureCollectMath
    {
        /// <summary>GM delay_parada = 8 frames @ 60, ×0.4 ritmo actual.</summary>
        public const float DefaultStopPauseSec = (8f / 60f) * 0.4f;

        /// <summary>GM impacto timer = 20 frames, ×0.4 ritmo actual.</summary>
        public const float DefaultImpactPauseSec = (20f / 60f) * 0.4f;

        public static int SequenceIndex(int rank)
        {
            for (int i = 0; i < CaptureRules.Sequence.Length; i++)
            {
                if (CaptureRules.Sequence[i] == rank) return i;
            }
            return 999;
        }

        public static int CompareBySequenceAscending(int rankA, int rankB)
        {
            return SequenceIndex(rankA).CompareTo(SequenceIndex(rankB));
        }

        /// <summary>
        /// Ranks de arrastre (cadena) presentes en la mesa tras el rank jugado.
        /// </summary>
        public static HashSet<int> ChainRanksPresent(int playedRank, IList<int> tableRanks)
        {
            HashSet<int> chain = new HashSet<int>();
            if (tableRanks == null) return chain;
            int rank = playedRank;
            while (true)
            {
                int index = SequenceIndex(rank);
                if (index >= CaptureRules.Sequence.Length - 1) break;
                int nextRank = CaptureRules.Sequence[index + 1];
                bool present = false;
                for (int i = 0; i < tableRanks.Count; i++)
                {
                    if (tableRanks[i] == nextRank)
                    {
                        present = true;
                        break;
                    }
                }
                if (!present) break;
                chain.Add(nextRank);
                rank = nextRank;
            }
            return chain;
        }

        /// <summary>
        /// Ordena IDs de cartas de mesa a recoger: objetivo(s) primero (igual o suma),
        /// luego arrastre en orden de secuencia ascendente.
        /// </summary>
        public static List<Guid> OrderCollectCardIds(
            int playedRank,
            IList<Guid> tableCardIds,
            IList<int> tableRanks)
        {
            List<Guid> ordered = new List<Guid>();
            if (tableCardIds == null || tableRanks == null) return ordered;
            int n = tableCardIds.Count < tableRanks.Count ? tableCardIds.Count : tableRanks.Count;
            if (n == 0) return ordered;

            HashSet<int> chainRanks = ChainRanksPresent(playedRank, tableRanks);
            List<int> primaryIdx = new List<int>();
            List<int> chainIdx = new List<int>();

            for (int i = 0; i < n; i++)
            {
                int rank = tableRanks[i];
                if (rank == playedRank || !chainRanks.Contains(rank))
                    primaryIdx.Add(i);
                else
                    chainIdx.Add(i);
            }

            // Si hubo iguales, solo esos son primario; el resto (no cadena) no debería existir,
            // pero por seguridad: si hay equal, primario = equals; cadena = el resto ordenado.
            bool anyEqual = false;
            for (int i = 0; i < n; i++)
            {
                if (tableRanks[i] == playedRank)
                {
                    anyEqual = true;
                    break;
                }
            }
            if (anyEqual)
            {
                primaryIdx.Clear();
                chainIdx.Clear();
                for (int i = 0; i < n; i++)
                {
                    if (tableRanks[i] == playedRank) primaryIdx.Add(i);
                    else chainIdx.Add(i);
                }
            }

            primaryIdx.Sort((a, b) => CompareBySequenceAscending(tableRanks[a], tableRanks[b]));
            chainIdx.Sort((a, b) => CompareBySequenceAscending(tableRanks[a], tableRanks[b]));

            for (int k = 0; k < primaryIdx.Count; k++)
                ordered.Add(tableCardIds[primaryIdx[k]]);
            for (int k = 0; k < chainIdx.Count; k++)
                ordered.Add(tableCardIds[chainIdx[k]]);

            return ordered;
        }
    }
}
