namespace Malandro.Core
{
    /// <summary>
    /// Mapeo Team Slot A/B ↔ SeatId de la mesa actual.
    /// Us A = Player, Us B = Partner, Them A = RivalA, Them B = RivalB.
    /// </summary>
    public enum TeamSlot
    {
        A = 0,
        B = 1
    }

    public static class MatchCastMath
    {
        public static SeatId SeatFor(TeamId side, TeamSlot slot)
        {
            if (side == TeamId.Us)
                return slot == TeamSlot.A ? SeatId.Player : SeatId.Partner;
            return slot == TeamSlot.A ? SeatId.RivalA : SeatId.RivalB;
        }

        public static TeamId SideForSeat(SeatId seat)
        {
            return CartonPowerMath.TeamForSeat(seat);
        }

        public static TeamSlot SlotForSeat(SeatId seat)
        {
            switch (seat)
            {
                case SeatId.Player:
                case SeatId.RivalA:
                    return TeamSlot.A;
                default:
                    return TeamSlot.B;
            }
        }

        /// <summary>
        /// Cast default (partida actual): Player y RivalA pueden SuperCaída; Partner y RivalB no.
        /// </summary>
        public static bool DefaultSuperCaidaForSeat(SeatId seat)
        {
            return seat == SeatId.Player || seat == SeatId.RivalA;
        }

        /// <summary>
        /// Si hay override de prueba para un asiento concreto, úsalo en ese SeatId.
        /// </summary>
        public static bool UseTestSeatOverride(SeatId seat, SeatId overrideSeat, bool hasCharacter)
        {
            return hasCharacter && seat == overrideSeat;
        }

        /// <summary>
        /// Test Seat / cast solo cambian arte de personaje (máscara / hold).
        /// Nunca deben pisar Frame/Light/Arrow/Back del asiento: en MatchCanvas,
        /// RivalAFrame apunta a "Seat RivalA Back" (chrome rival). Si RefreshSeats
        /// copia CharacterDefinition.Frame (p. ej. frame_ally de Tio/Brigada),
        /// Play reemplaza el marco/fondo naranja del rival por azul de aliado.
        /// </summary>
        public static bool CharacterDefinitionMayReplaceSeatChrome()
        {
            return false;
        }

        /// <summary>Nombre del objeto de asiento en MatchCanvas (p. ej. Seat RivalA).</summary>
        public static string SeatObjectName(SeatId seat)
        {
            switch (seat)
            {
                case SeatId.Player: return "Seat Player";
                case SeatId.Partner: return "Seat Partner";
                case SeatId.RivalA: return "Seat RivalA";
                case SeatId.RivalB: return "Seat RivalB";
                default: return "Seat ?";
            }
        }
    }
}
