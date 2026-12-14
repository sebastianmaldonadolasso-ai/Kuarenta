using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Pool editable de mensajes para pantallas de victoria / derrota.
    /// Editar en Inspector (asset Resources/Malandro/MatchResultMessages).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Match Result Messages", fileName = "MatchResultMessages")]
    public sealed class MatchResultMessages : ScriptableObject
    {
        [Header("Victoria (Nosotros ganamos)")]
        [Tooltip("Uno al azar al terminar en victoria. Si está vacío → texto fallback.")]
        [TextArea(1, 4)]
        public string[] VictoryMessages =
        {
            MatchResultMessageMath.FallbackVictory
        };

        [Header("Derrota (Nosotros perdimos)")]
        [Tooltip("Uno al azar al terminar en derrota. Si está vacío → texto fallback.")]
        [TextArea(1, 4)]
        public string[] DefeatMessages =
        {
            MatchResultMessageMath.FallbackDefeat
        };

        public IList<string> PoolFor(MatchResult result)
        {
            if (result == MatchResult.Victory) return VictoryMessages;
            if (result == MatchResult.Defeat) return DefeatMessages;
            return System.Array.Empty<string>();
        }
    }
}
