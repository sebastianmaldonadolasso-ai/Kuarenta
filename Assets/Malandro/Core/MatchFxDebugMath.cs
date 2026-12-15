namespace Malandro.Core
{
    /// <summary>
    /// Roles del menú F5 → asientos de mesa / slots de equipo.
    /// </summary>
    public enum MatchFxDebugSeatRole
    {
        Player = 0,
        Partner = 1,
        Rival1 = 2,
        Rival2 = 3
    }

    public static class MatchFxDebugMath
    {
        public static SeatId SeatForRole(MatchFxDebugSeatRole role)
        {
            switch (role)
            {
                case MatchFxDebugSeatRole.Partner: return SeatId.Partner;
                case MatchFxDebugSeatRole.Rival1: return SeatId.RivalA;
                case MatchFxDebugSeatRole.Rival2: return SeatId.RivalB;
                default: return SeatId.Player;
            }
        }

        public static string ButtonLabel(MatchFxDebugSeatRole role)
        {
            switch (role)
            {
                case MatchFxDebugSeatRole.Partner: return "Super caída compañero";
                case MatchFxDebugSeatRole.Rival1: return "Super caída (Rival 1)";
                case MatchFxDebugSeatRole.Rival2: return "Super caída (Rival 2)";
                default: return "Super caída jugador";
            }
        }

        /// <summary>
        /// True si la ficha puede pintar banner SuperCaída (override, MasterArt o legacy).
        /// </summary>
        public static bool HasBannerArt(
            bool hasCharacter,
            bool hasSuperCaidaOverride,
            bool hasMasterArt,
            bool hasKnockdownBanner,
            bool hasPortrait)
        {
            if (!hasCharacter) return false;
            return hasSuperCaidaOverride || hasMasterArt || hasKnockdownBanner || hasPortrait;
        }

        public static string StatusMessage(
            MatchFxDebugSeatRole role,
            bool hasCharacter,
            bool hasBannerArt)
        {
            string who = ButtonLabel(role);
            if (!hasCharacter)
                return who + ": sin personaje en ese asiento del equipo.";
            if (!hasBannerArt)
                return who + ": sin MasterArt / SuperCaída / portrait.";
            return string.Empty;
        }
    }
}
