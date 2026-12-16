namespace Malandro.Core
{
    /// <summary>
    /// Reglas puras de cooldown / usos de ítem (sin efectos de partida).
    /// PorTurno = hasta Cantidad usos por pelea; tras cada uso queda off hasta
    /// el INICIO del próximo turno del dueño (no al terminar el turno actual).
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
        /// PorTurno: presupuesto de usos + puerta hasta el próximo turno del dueño.
        /// </summary>
        public static bool IsMatchUseBudget(ItemCooldownKind kind)
        {
            return ItemMath.ClampCooldownKind(kind) == ItemCooldownKind.PorTurno;
        }

        public static bool EventTicksKind(string eventKind, ItemCooldownKind kind)
        {
            if (string.IsNullOrEmpty(eventKind)) return false;
            ItemCooldownKind k = ItemMath.ClampCooldownKind(kind);
            // PorTurno se restaura con RestorePorTurnoForTeam al TurnStarted del dueño.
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
                    return eventKind == EventMatchEnded;
                default:
                    return false;
            }
        }

        /// <summary>
        /// ¿Este asiento debe restaurar cargas PorTurno del equipo jugador / rival?
        /// Jugador = solo Seat Player (no Partner). Rival = RivalA o RivalB.
        /// </summary>
        public static bool SeatRestoresPorTurnoForUsTeam(SeatId seat)
        {
            return seat == SeatId.Player;
        }

        public static bool SeatRestoresPorTurnoForThemTeam(SeatId seat)
        {
            return seat == SeatId.RivalA || seat == SeatId.RivalB;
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

        public static bool SlotKeyBelongsToTeam(string slotKey, string teamKey)
        {
            if (string.IsNullOrEmpty(slotKey) || string.IsNullOrEmpty(teamKey)) return false;
            string prefix = teamKey + ":";
            return slotKey.Length >= prefix.Length
                && string.CompareOrdinal(slotKey, 0, prefix, 0, prefix.Length) == 0;
        }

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
                    return "Resumen: 1 uso en la pelea; tras usar, off hasta el inicio de tu próximo turno.";
                return "Resumen: " + n
                    + " usos en la pelea; tras cada uso, off hasta el inicio de tu próximo turno.";
            }

            return "Resumen: tras usar, espera "
                + n + " × "
                + ItemMath.CooldownKindDisplaySpanish(k).ToLowerInvariant()
                + ".";
        }
    }
}
