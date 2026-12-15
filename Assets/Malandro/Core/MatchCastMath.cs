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
        /// Banner de caída/supercaída: siempre el cast del equipo del actor, nunca TestSeatCharacter.
        /// Regresión: TestSeat=Player + Lombriz hacía que la super caída de Dante mostrara Lombriz.
        /// </summary>
        public static bool KnockdownBannerIgnoresTestSeatOverride()
        {
            return true;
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

        /// <summary>
        /// Parsea "Seat RivalA" / "Seat Partner" (nodos MatchCanvas) → SeatId.
        /// </summary>
        public static bool TryParseSeatIdFromObjectName(string objectName, out SeatId seat)
        {
            seat = SeatId.Player;
            if (string.IsNullOrEmpty(objectName)) return false;
            if (objectName == "Seat Player") { seat = SeatId.Player; return true; }
            if (objectName == "Seat Partner") { seat = SeatId.Partner; return true; }
            if (objectName == "Seat RivalA") { seat = SeatId.RivalA; return true; }
            if (objectName == "Seat RivalB") { seat = SeatId.RivalB; return true; }
            return false;
        }

        /// <summary>
        /// Edit Mode: el cast del equipo manda; PreviewCharacter del panel es fallback
        /// (asiento vacío o sin equipos asignados). No borra el campo PreviewCharacter.
        /// </summary>
        public static T ResolveEditModeSeatArt<T>(T castCharacter, T previewCharacter)
            where T : class
        {
            return castCharacter != null ? castCharacter : previewCharacter;
        }

        /// <summary>
        /// Us (Player/Partner) → Portrait; Them (RivalA/RivalB) → PortraitRival.
        /// Así Perro/Dante pueden tener encuadre distinto de aliado vs rival.
        /// </summary>
        public static CharacterArtSituation PortraitSituationForSeat(SeatId seat)
        {
            return SideForSeat(seat) == TeamId.Them
                ? CharacterArtSituation.PortraitRival
                : CharacterArtSituation.Portrait;
        }

        public static bool IsRivalSideSeat(SeatId seat)
        {
            return SideForSeat(seat) == TeamId.Them;
        }
    }
}
