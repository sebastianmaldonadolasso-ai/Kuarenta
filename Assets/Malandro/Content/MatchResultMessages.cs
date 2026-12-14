using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Fallback global de mensajes Victory/Defeat cuando el CharacterDefinition
    /// del jugador local no tiene entradas en sus listas.
    /// Preferir editar el pool en cada ficha (CharacterDefinition).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Match Result Messages (fallback)", fileName = "MatchResultMessages")]
    public sealed class MatchResultMessages : ScriptableObject
    {
        [Header("Fallback Victoria (solo si el personaje no tiene pool)")]
        [Tooltip("Usado si CharacterDefinition.VictoryMessages (y VictoryLine) están vacíos.")]
        [TextArea(1, 4)]
        public string[] VictoryMessages =
        {
            MatchResultMessageMath.FallbackVictory
        };

        [Tooltip("Usado si CharacterDefinition.DefeatMessages (y DefeatLine) están vacíos.")]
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
