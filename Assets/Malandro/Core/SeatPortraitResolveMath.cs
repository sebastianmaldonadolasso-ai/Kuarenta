namespace Malandro.Core
{
    /// <summary>
    /// Política de arte del retrato de asiento: el cast del equipo manda;
    /// asiento vacío → library por SeatId; personaje sin arte → clear (sin cuadro blanco).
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
        /// Elige origen del sprite del asiento.
        /// Cast con arte → Master/Legacy. Cast sin arte → Clear (no library, evita Tío en Partner).
        /// Asiento vacío (p. ej. PCerdos sin fichas) → PresentationLibrary si hay panel.
        /// </summary>
        public static SeatPortraitArtSource Choose(
            bool hasCastCharacter,
            bool usesMasterArtPipeline,
            bool hasAnyCharacterArt,
            bool presentationLibraryAvailable)
        {
            if (hasCastCharacter && usesMasterArtPipeline)
                return SeatPortraitArtSource.MasterMask;
            if (hasCastCharacter && hasAnyCharacterArt)
                return SeatPortraitArtSource.LegacyPortrait;
            if (hasCastCharacter)
                return SeatPortraitArtSource.ClearFallback;
            if (presentationLibraryAvailable)
                return SeatPortraitArtSource.PresentationLibrary;
            return SeatPortraitArtSource.ClearFallback;
        }

        /// <summary>Compat: ignora teamsConfigured; asiento vacío usa library.</summary>
        public static SeatPortraitArtSource Choose(
            bool hasCastCharacter,
            bool usesMasterArtPipeline,
            bool hasAnyCharacterArt,
            bool teamsConfigured,
            bool presentationLibraryAvailable)
        {
            return Choose(
                hasCastCharacter,
                usesMasterArtPipeline,
                hasAnyCharacterArt,
                presentationLibraryAvailable);
        }

        public static bool HasAnyCharacterArt(
            bool hasMasterArt,
            bool hasHoldArt,
            bool hasPortrait,
            bool hasPortraitHold)
        {
            return hasMasterArt || hasHoldArt || hasPortrait || hasPortraitHold;
        }

        /// <summary>True si el Image legacy debe verse (hay sprite). False → ocultar, no blanco.</summary>
        public static bool LegacyPortraitShouldShow(bool hasSprite)
        {
            return hasSprite;
        }
    }
}
