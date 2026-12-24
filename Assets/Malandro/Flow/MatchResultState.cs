using Malandro.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Resultado de la última partida. La pantalla Resultados lo lee al abrirse.
    /// </summary>
    public static class MatchResultState
    {
        public static MatchResult LastResult;

        private const string ResultKey = "Malandro.MatchResult.Last";

        public static void Remember(MatchResult result)
        {
            LastResult = result;
            Persist();
        }

        public static MatchResult Current()
        {
            RestoreIfNeeded();
            return LastResult;
        }

        private static void Persist()
        {
#if UNITY_EDITOR
            SessionState.SetInt(ResultKey, (int)LastResult);
#endif
        }

        private static void RestoreIfNeeded()
        {
#if UNITY_EDITOR
            if (LastResult != MatchResult.None) return;
            LastResult = (MatchResult)SessionState.GetInt(ResultKey, (int)MatchResult.None);
#endif
        }
    }
}
