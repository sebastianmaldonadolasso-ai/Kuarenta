namespace Malandro.Core
{
    /// <summary>
    /// Condiciones de hold de la IA fácil (testeable sin Random / sin DisplayName).
    /// </summary>
    public static class EasyAiHoldMath
    {
        public const double HoldAttemptChance = 0.18;

        /// <summary>
        /// Gates previos al roll: no usa DisplayName, SuperCaída ni equipo.
        /// </summary>
        public static bool MayAttemptHold(bool holdUsed, bool hasHoldCard, int handCount)
        {
            if (holdUsed) return false;
            if (hasHoldCard) return false;
            return handCount > 1;
        }

        public static bool AcceptHoldRoll(double roll, double chance = HoldAttemptChance)
        {
            return roll >= 0.0 && roll < chance;
        }

        /// <summary>Carta sin opciones de captura en mesa = candidata a hold.</summary>
        public static bool CardIsHoldCandidate(int captureOptionCount)
        {
            return captureOptionCount <= 0;
        }
    }
}
