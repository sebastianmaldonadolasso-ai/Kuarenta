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

        /// <summary>
        /// ¿Intentar PlaceHold ahora? Respeta <paramref name="mayAttempt"/> (Used / carta en hold / mano).
        /// Con <paramref name="alwaysHold"/> salta el roll (debug); si no, usa <see cref="AcceptHoldRoll"/>.
        /// </summary>
        public static bool ShouldAttemptHold(
            bool mayAttempt,
            double roll,
            bool alwaysHold,
            double chance = HoldAttemptChance)
        {
            if (!mayAttempt) return false;
            if (alwaysHold) return true;
            return AcceptHoldRoll(roll, chance);
        }

        /// <summary>Carta sin opciones de captura en mesa = candidata a hold (modo normal).</summary>
        public static bool CardIsHoldCandidate(int captureOptionCount)
        {
            return captureOptionCount <= 0;
        }

        /// <summary>
        /// En modo always-hold cualquier carta no-held es candidata (las reglas CanPlaceHold ya filtraron Used/mano).
        /// En modo normal solo cartas sin captura en mesa.
        /// </summary>
        public static bool CardIsHoldCandidate(int captureOptionCount, bool alwaysHold)
        {
            if (alwaysHold) return true;
            return CardIsHoldCandidate(captureOptionCount);
        }
    }
}
