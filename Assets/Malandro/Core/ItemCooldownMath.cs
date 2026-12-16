namespace Malandro.Core
{
    /// <summary>
    /// Reglas puras de cooldown de ítem (uso → no disponible; evento → resta unidades).
    /// Sin efectos de partida aún — solo disponibilidad / visual.
    /// </summary>
    public static class ItemCooldownMath
    {
        /// <summary>Multiplicador RGB del icono mientras el ítem no está disponible.</summary>
        public const float UnavailableDimFactor = 0.45f;

        public const string EventDealOccurred = "DealOccurred";
        public const string EventTurnStarted = "TurnStarted";
        public const string EventRoundEnded = "RoundEnded";
        public const string EventMatchEnded = "MatchEnded";

        public static bool EventTicksKind(string eventKind, ItemCooldownKind kind)
        {
            if (string.IsNullOrEmpty(eventKind)) return false;
            switch (ItemMath.ClampCooldownKind(kind))
            {
                case ItemCooldownKind.PorMano:
                    return eventKind == EventDealOccurred;
                case ItemCooldownKind.PorTurno:
                    return eventKind == EventTurnStarted;
                case ItemCooldownKind.PorRonda:
                    return eventKind == EventRoundEnded;
                case ItemCooldownKind.PorPartida:
                    return eventKind == EventMatchEnded;
                case ItemCooldownKind.PorRun:
                    // Sin lifecycle de run aún: partida cuenta como fin de ciclo.
                    return eventKind == EventMatchEnded;
                default:
                    return false;
            }
        }

        public static void UnavailableRgb(out float r, out float g, out float b)
        {
            float m = UnavailableDimFactor;
            if (m < 0f) m = 0f;
            if (m > 1f) m = 1f;
            r = g = b = m;
        }

        public static string SlotKey(string teamKey, int slotIndex)
        {
            if (string.IsNullOrEmpty(teamKey)) teamKey = "team";
            int s = ItemMath.IsValidSlotIndex(slotIndex) ? slotIndex : 0;
            return teamKey + ":" + s;
        }

        /// <summary>
        /// Unidades al usar: si HasCooldown → Count; si no → 1 (queda off hasta fin de partida).
        /// </summary>
        public static int UnitsOnUse(bool hasCooldown, int cooldownCount)
        {
            if (!hasCooldown) return 1;
            int n = ItemMath.ClampCooldownCount(cooldownCount);
            return n < 1 ? 1 : n;
        }

        public static ItemCooldownKind KindOnUse(bool hasCooldown, ItemCooldownKind kind)
        {
            if (!hasCooldown) return ItemCooldownKind.PorPartida;
            return ItemMath.ClampCooldownKind(kind);
        }
    }
}
