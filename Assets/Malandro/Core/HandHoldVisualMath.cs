using System;

namespace Malandro.Core
{
    /// <summary>
    /// Sincroniza la llama de hold en la mano por <see cref="Card.Id"/>,
    /// no por índice (el abanico reordena: normales primero, hold al final).
    /// </summary>
    public static class HandHoldVisualMath
    {
        /// <summary>
        /// Escribe <paramref name="visualInHoldOut"/> desde el estado de la mano emparejando por ID.
        /// Devuelve cuántas cartas visuales quedan con hold (debe ser 0 o 1).
        /// </summary>
        public static int ApplyHoldFlagsByCardId(
            Guid[] visualCardIds,
            bool[] visualInHoldOut,
            Guid[] handCardIds,
            bool[] handInHold)
        {
            if (visualCardIds == null || visualInHoldOut == null)
                return 0;
            if (visualCardIds.Length != visualInHoldOut.Length)
                throw new ArgumentException("visualCardIds and visualInHoldOut length mismatch.");

            for (int i = 0; i < visualInHoldOut.Length; i++)
                visualInHoldOut[i] = false;

            if (handCardIds == null || handInHold == null || handCardIds.Length != handInHold.Length)
                return 0;

            int holdCount = 0;
            for (int v = 0; v < visualCardIds.Length; v++)
            {
                Guid id = visualCardIds[v];
                for (int h = 0; h < handCardIds.Length; h++)
                {
                    if (handCardIds[h] != id) continue;
                    if (handInHold[h])
                    {
                        visualInHoldOut[v] = true;
                        holdCount++;
                    }
                    break;
                }
            }

            return holdCount;
        }

        /// <summary>GM: como máximo una carta del jugador en hold a la vez.</summary>
        public static bool IsValidHoldFlameCount(int holdFlameCount)
        {
            return holdFlameCount <= 1;
        }
    }
}
