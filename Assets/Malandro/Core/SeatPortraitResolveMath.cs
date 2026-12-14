namespace Malandro.Core
{
    /// <summary>
    /// Política de arte del retrato de asiento: el cast del equipo manda;
    /// la library por SeatId no debe pintar un personaje hardcodeado (p. ej. Tío en Partner).
    /// </summary>
    public enum SeatPortraitArtSource
    {
        MasterMask = 0,
        LegacyPortrait = 1,
        ClearFallback = 2,
        PresentationLibrary = 3
    }

    public static class SeatPortraitResolveMath
    {
        /// <summary>
        /// Elige origen del sprite del asiento. Con equipos configurados, nunca cae a
        /// MatchPresentationLibrary (evita Partner=Tío u otros defaults de asiento).
        /// </summary>
        public static SeatPortraitArtSource Choose(
            bool hasCastCharacter,
            bool usesMasterArtPipeline,
            bool hasAnyCharacterArt,
            bool teamsConfigured,
            bool presentationLibraryAvailable)
        {
            if (hasCastCharacter && usesMasterArtPipeline)
                return SeatPortraitArtSource.MasterMask;
            if (hasCastCharacter && hasAnyCharacterArt)
                return SeatPortraitArtSource.LegacyPortrait;
            if (hasCastCharacter)
                return SeatPortraitArtSource.ClearFallback;
            if (teamsConfigured)
                return SeatPortraitArtSource.ClearFallback;
            if (presentationLibraryAvailable)
                return SeatPortraitArtSource.PresentationLibrary;
            return SeatPortraitArtSource.ClearFallback;
        }

        public static bool HasAnyCharacterArt(
            bool hasMasterArt,
            bool hasHoldArt,
            bool hasPortrait,
            bool hasPortraitHold)
        {
            return hasMasterArt || hasHoldArt || hasPortrait || hasPortraitHold;
        }
    }
}
