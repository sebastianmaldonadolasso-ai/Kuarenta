namespace Malandro.Core
{
    /// <summary>
    /// Reglas puras de cooldown / usos de ítem (sin efectos de partida).
    /// PorTurno = presupuesto de usos en toda la pelea (no recarga cada turno).
    /// </summary>
    public static class ItemCooldownMath
    {
        /// <summary>Multiplicador RGB del icono mientras el ítem no está disponible.</summary>
        public const float UnavailableDimFactor = 0.45f;

        public const string EventDealOccurred = "DealOccurred";
        public const string EventTurnStarted = "TurnStarted";
        public const string EventRoundEnded = "RoundEnded";
        public const string EventMatchEnded = "MatchEnded";

        /// <summary>
        /// True si este kind es presupuesto de usos por partida (PorTurno),
        /// no un cooldown que recarga por evento.
        /// </summary>
        public static bool IsMatchUseBudget(ItemCooldownKind kind)
        {
            return ItemMath.ClampCooldownKind(kind) == ItemCooldownKind.PorTurno;
        }

        public static bool EventTicksKind(string eventKind, ItemCooldownKind kind)
        {
            if (string.IsNullOrEmpty(eventKind)) return false;
            ItemCooldownKind k = ItemMath.ClampCooldownKind(kind);
            // PorTurno: no recarga por TurnStarted — usos totales en la pelea.
            if (IsMatchUseBudget(k)) return false;

            switch (k)
            {
                case ItemCooldownKind.PorMano:
                    return eventKind == EventDealOccurred;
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
        /// Unidades al usar / presupuesto: si HasCooldown → Count; si no → 1.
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

        public static string CooldownResumenSpanish(ItemCooldownKind kind, int count)
        {
            int n = ItemMath.ClampCooldownCount(count);
            if (n < 1) n = 1;
            ItemCooldownKind k = ItemMath.ClampCooldownKind(kind);
            if (IsMatchUseBudget(k))
            {
                if (n == 1)
                    return "Resumen: 1 uso en toda la partida (no se recarga cada turno).";
                return "Resumen: " + n
                    + " usos en toda la partida (no se recarga cada turno).";
            }

            return "Resumen: tras usar, espera "
                + n + " × "
                + ItemMath.CooldownKindDisplaySpanish(k).ToLowerInvariant()
                + ".";
        }
    }
}
