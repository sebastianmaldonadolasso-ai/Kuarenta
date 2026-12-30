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

    /// <summary>
    /// Origen del personaje/sprite para el banner F5 (misma política que portraits).
    /// </summary>
    public enum MatchFxDebugBannerSource
    {
        /// <summary>Cast del equipo (Master/Legacy).</summary>
        CastCharacter = 0,
        /// <summary>Asiento vacío: PreviewCharacter del PortraitMask del panel.</summary>
        SeatPreviewCharacter = 1,
        /// <summary>Asiento vacío: sprite Panel/Knockdown de MatchPresentationLibrary.</summary>
        LibraryLegacySprite = 2,
        None = 3
    }

    public static class MatchFxDebugMath
    {
        /// <summary>Sobre el HUD (0) y los efectos (100), debajo del cursor (1000).</summary>
        public const int DefaultSortingOrder = 900;
        private const int MaxSortingOrder = 32767;

        /// <summary>Conserva el orden elegido salvo que otra capa lo alcance.</summary>
        public static int ResolveSortingOrder(int authored, int highestOther)
        {
            int order = authored > highestOther ? authored : highestOther + 1;
            return order > MaxSortingOrder - 1 ? MaxSortingOrder - 1 : order;
        }

        /// <summary>El cursor del juego es lo único que queda encima del menú.</summary>
        public static int ResolveCursorSortingOrder(int cursor, int menu)
        {
            return cursor > menu ? cursor : menu + 1;
        }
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
        /// Elige origen del banner alineado a <see cref="SeatPortraitResolveMath.Choose"/>.
        /// Cast manda; asiento vacío → PreviewCharacter del panel, si no library sprite.
        /// </summary>
        public static MatchFxDebugBannerSource ChooseBannerSource(
            bool hasCastCharacter,
            bool castUsesMasterArtPipeline,
            bool castHasAnyCharacterArt,
            bool hasSeatPreviewCharacter,
            bool hasLibraryVisual)
        {
            SeatPortraitArtSource portraitSource = SeatPortraitResolveMath.Choose(
                hasCastCharacter,
                castUsesMasterArtPipeline,
                castHasAnyCharacterArt,
                hasLibraryVisual);

            if (portraitSource == SeatPortraitArtSource.MasterMask
                || portraitSource == SeatPortraitArtSource.LegacyPortrait)
                return MatchFxDebugBannerSource.CastCharacter;

            // Cast presente sin arte → Clear en portraits; el menú usa la ficha y avisa sin arte.
            if (hasCastCharacter)
                return MatchFxDebugBannerSource.CastCharacter;

            // PresentationLibrary (asiento vacío): preferir PreviewCharacter (ficha con framing).
            if (portraitSource == SeatPortraitArtSource.PresentationLibrary)
            {
                if (hasSeatPreviewCharacter)
                    return MatchFxDebugBannerSource.SeatPreviewCharacter;
                if (hasLibraryVisual)
                    return MatchFxDebugBannerSource.LibraryLegacySprite;
            }

            return MatchFxDebugBannerSource.None;
        }

        public static bool LibraryHasVisual(
            bool hasPanel,
            bool hasPanelHold,
            bool hasKnockdownBanner,
            bool hasSeatBannerPortrait)
        {
            return hasPanel || hasPanelHold || hasKnockdownBanner || hasSeatBannerPortrait;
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

        public static bool HasPlayableBanner(
            MatchFxDebugBannerSource source,
            bool characterHasBannerArt,
            bool hasLibraryVisual)
        {
            switch (source)
            {
                case MatchFxDebugBannerSource.CastCharacter:
                case MatchFxDebugBannerSource.SeatPreviewCharacter:
                    return characterHasBannerArt;
                case MatchFxDebugBannerSource.LibraryLegacySprite:
                    return hasLibraryVisual;
                default:
                    return false;
            }
        }

        public static string StatusMessage(
            MatchFxDebugSeatRole role,
            bool hasVisibleCharacter,
            bool hasBannerArt)
        {
            string who = ButtonLabel(role);
            if (!hasVisibleCharacter)
                return who + ": sin personaje visible en ese asiento.";
            if (!hasBannerArt)
                return who + ": sin MasterArt / SuperCaída / portrait.";
            return string.Empty;
        }
    }
}
