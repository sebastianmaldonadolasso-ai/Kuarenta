namespace Malandro.Core
{
    /// <summary>
    /// Reglas puras de cooldown / usos de ítem (sin efectos de partida).
    /// Cantidad pertenece a la Unidad: Por turno espera Cantidad turnos del dueño.
    /// El tope de usos de toda la pelea es solo Por partida.
    /// </summary>
    public static class ItemCooldownMath
    {
        /// <summary>Multiplicador RGB del icono mientras el ítem no está disponible.</summary>
        public const float UnavailableDimFactor = 0.45f;

        /// <summary>Tinte azul del icono mientras el efecto del ítem está activo.</summary>
        public const float EffectActiveR = 0.45f;
        public const float EffectActiveG = 0.72f;
        public const float EffectActiveB = 1f;

        public const string EventDealOccurred = "DealOccurred";
        public const string EventTurnStarted = "TurnStarted";
        public const string EventRoundEnded = "RoundEnded";
        public const string EventMatchEnded = "MatchEnded";

        /// <summary>
        /// Por partida: presupuesto de usos en la pelea (Cantidad).
        /// </summary>
        public static bool IsMatchUseBudget(ItemCooldownKind kind)
        {
            return ItemMath.ClampCooldownKind(kind) == ItemCooldownKind.PorPartida;
        }

        public static bool EventTicksKind(string eventKind, ItemCooldownKind kind)
        {
            if (string.IsNullOrEmpty(eventKind)) return false;
            ItemCooldownKind k = ItemMath.ClampCooldownKind(kind);
            // Por turno se descuenta al TurnStarted del dueño, no en cada asiento.
            if (k == ItemCooldownKind.PorTurno) return false;
            if (IsMatchUseBudget(k)) return false;

            switch (k)
            {
                case ItemCooldownKind.PorMano:
                    return eventKind == EventDealOccurred;
                case ItemCooldownKind.PorRonda:
                    return eventKind == EventRoundEnded;
                case ItemCooldownKind.PorRun:
                    return eventKind == EventMatchEnded;
                default:
                    return false;
            }
        }

        /// <summary>
        /// ¿Este asiento cuenta un turno Por turno del equipo jugador / rival?
        /// Jugador = solo Seat Player (no Partner). Rival = RivalA o RivalB.
        /// </summary>
        public static bool SeatTicksPorTurnoForUsTeam(SeatId seat)
        {
            return seat == SeatId.Player;
        }

        public static bool SeatTicksPorTurnoForThemTeam(SeatId seat)
        {
            return seat == SeatId.RivalA || seat == SeatId.RivalB;
        }

        /// <summary>Compat: mismos asientos dueño que el tick Por turno.</summary>
        public static bool SeatRestoresPorTurnoForUsTeam(SeatId seat)
        {
            return SeatTicksPorTurnoForUsTeam(seat);
        }

        public static bool SeatRestoresPorTurnoForThemTeam(SeatId seat)
        {
            return SeatTicksPorTurnoForThemTeam(seat);
        }

        public static void UnavailableRgb(out float r, out float g, out float b)
        {
            float m = UnavailableDimFactor;
            if (m < 0f) m = 0f;
            if (m > 1f) m = 1f;
            r = g = b = m;
        }

        public static void EffectActiveRgb(out float r, out float g, out float b)
        {
            r = EffectActiveR;
            g = EffectActiveG;
            b = EffectActiveB;
        }

        /// <summary>
        /// HUD: efecto activo gana sobre cooldown. Disponible = look normal.
        /// </summary>
        /// <summary>Los ítems del jugador solo valen en su propio turno, ya entregado en pantalla.</summary>
        public static bool PlayerHasTurnForItems(SeatId currentSeat, bool waitingForHandoff)
        {
            return currentSeat == SeatId.Player && !waitingForHandoff;
        }

        /// <summary>
        /// Los ítems del rival se encienden en el turno de un rival, según lo que se ve en pantalla:
        /// quien jugó conserva el turno hasta la entrega. Entre rondas quedan apagados.
        /// </summary>
        public static bool RivalHasTurnForItems(SeatId shownSeat, bool betweenRounds)
        {
            return !betweenRounds && SeatTicksPorTurnoForThemTeam(shownSeat);
        }

        /// <summary>True si el ícono del jugador debe verse apagado por ser turno ajeno.</summary>
        public static bool DimItemOffTurn(bool hasTurn, bool effectActive, bool keepActiveEffectLook)
        {
            if (hasTurn) return false;
            return !(effectActive && keepActiveEffectLook);
        }

        /// <summary>Un slot vacío del jugador se ve siempre apagado. Con ítem, manda PlayerItemLooksInactive.</summary>
        public static bool PlayerSlotLooksInactive(
            bool hasItem, bool hasTurn, bool available, bool blocked, bool effectActive, bool keepActiveEffectLook)
        {
            if (!hasItem) return true;
            return PlayerItemLooksInactive(hasTurn, available, blocked, effectActive, keepActiveEffectLook);
        }

        /// <summary>Un ítem del jugador se ve apagado en turno ajeno, en cooldown o si no cumple su condición.</summary>
        public static bool PlayerItemLooksInactive(
            bool hasTurn, bool available, bool blocked, bool effectActive, bool keepActiveEffectLook)
        {
            if (DimItemOffTurn(hasTurn, effectActive, keepActiveEffectLook)) return true;
            return !effectActive && (!available || blocked);
        }

        /// <summary>
        /// Marca de cooldown sobre el ítem usado: aparece al terminar el turno en que se usó,
        /// aunque su efecto siga en curso. La X de bloqueo la oculta.
        /// </summary>
        public static bool ShowsCooldownMark(bool hasItem, bool onCooldown, bool usedThisTurn, bool blocked)
        {
            return hasItem && onCooldown && !usedThisTurn && !blocked;
        }

        public static ItemHudIconState ResolveHudIconState(bool effectActive, bool available)
        {
            if (effectActive) return ItemHudIconState.EffectActive;
            if (!available) return ItemHudIconState.Cooldown;
            return ItemHudIconState.Available;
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
                    return "Resumen: 1 uso en la pelea.";
                return "Resumen: " + n + " usos en la pelea.";
            }

            if (k == ItemCooldownKind.PorTurno)
            {
                if (n == 1)
                    return "Resumen: tras usar, espera 1 turno tuyo antes de poder activarlo otra vez.";
                return "Resumen: tras usar, espera " + n
                    + " turnos tuyos antes de poder activarlo otra vez.";
            }

            return "Resumen: tras usar, espera "
                + n + " × "
                + ItemMath.CooldownKindDisplaySpanish(k).ToLowerInvariant()
                + ".";
        }
    }
}
