using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Pool de mensajes Victory/Defeat: pick aleatorio, sin repetir el último si hay &gt;1.
    /// Fallback = textos históricos de EndMatch.
    /// </summary>
    public static class MatchResultMessageMath
    {
        public const string FallbackVictory = "¡Victoria! Los rivales se quedaron sin vida.";
        public const string FallbackDefeat = "Derrota. Tu equipo se quedó sin vida.";

        public static string FallbackFor(MatchResult result)
        {
            return result == MatchResult.Victory ? FallbackVictory : FallbackDefeat;
        }

        /// <summary>
        /// Pool usable de un personaje: array si tiene entradas; si no, la línea legacy suelta.
        /// </summary>
        public static string[] ResolveCharacterPool(string[] messages, string legacyLine)
        {
            if (HasUsableEntry(messages))
                return messages;
            if (!string.IsNullOrWhiteSpace(legacyLine))
                return new[] { legacyLine.Trim() };
            return System.Array.Empty<string>();
        }

        public static bool HasUsableEntry(IList<string> pool)
        {
            if (pool == null || pool.Count == 0) return false;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(pool[i]))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Personaje primero; si su pool está vacío, global; si también vacío, fallback histórico.
        /// </summary>
        public static string PickWithFallbacks(
            MatchResult result,
            IList<string> characterPool,
            IList<string> globalPool,
            int lastIndex,
            Func<int, int> nextExclusive,
            out int chosenIndex)
        {
            string fallback = FallbackFor(result);
            if (HasUsableEntry(characterPool))
                return Pick(characterPool, fallback, lastIndex, nextExclusive, out chosenIndex);
            if (HasUsableEntry(globalPool))
                return Pick(globalPool, fallback, lastIndex, nextExclusive, out chosenIndex);
            chosenIndex = -1;
            return fallback;
        }

        /// <summary>
        /// Elige un mensaje del pool. <paramref name="nextExclusive"/> debe devolver
        /// un entero en [0, maxExclusive). Si el pool está vacío o solo tiene vacíos,
        /// devuelve <paramref name="fallback"/>.
        /// </summary>
        public static string Pick(
            IList<string> pool,
            string fallback,
            int lastIndex,
            Func<int, int> nextExclusive,
            out int chosenIndex)
        {
            chosenIndex = -1;
            if (nextExclusive == null)
                throw new ArgumentNullException("nextExclusive");

            if (pool == null || pool.Count == 0)
                return string.IsNullOrEmpty(fallback) ? string.Empty : fallback;

            var usable = new List<int>(pool.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(pool[i]))
                    usable.Add(i);
            }

            if (usable.Count == 0)
                return string.IsNullOrEmpty(fallback) ? string.Empty : fallback;

            if (usable.Count == 1)
            {
                chosenIndex = usable[0];
                return pool[chosenIndex];
            }

            var candidates = new List<int>(usable.Count);
            for (int i = 0; i < usable.Count; i++)
            {
                int idx = usable[i];
                if (idx != lastIndex)
                    candidates.Add(idx);
            }

            if (candidates.Count == 0)
                candidates.AddRange(usable);

            int pick = nextExclusive(candidates.Count);
            if (pick < 0) pick = 0;
            if (pick >= candidates.Count) pick = candidates.Count - 1;
            chosenIndex = candidates[pick];
            return pool[chosenIndex];
        }

        public static string PickForResult(
            MatchResult result,
            IList<string> victoryPool,
            IList<string> defeatPool,
            int lastVictoryIndex,
            int lastDefeatIndex,
            Func<int, int> nextExclusive,
            out int chosenIndex)
        {
            if (result == MatchResult.Victory)
            {
                return Pick(
                    victoryPool,
                    FallbackVictory,
                    lastVictoryIndex,
                    nextExclusive,
                    out chosenIndex);
            }

            if (result == MatchResult.Defeat)
            {
                return Pick(
                    defeatPool,
                    FallbackDefeat,
                    lastDefeatIndex,
                    nextExclusive,
                    out chosenIndex);
            }

            chosenIndex = -1;
            return string.Empty;
        }
    }
}
