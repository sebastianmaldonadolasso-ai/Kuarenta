namespace Malandro.Core
{
    /// <summary>
    /// Reglas del show del banner Super caída (layout / sprite) testeables sin UI.
    /// </summary>
    public static class MatchFxBannerShowMath
    {
        public const float MinValidMaskAxis = 2f;
        public const float FallbackMaskAxis = 100f;

        public const string LogNullMasterSprite =
            "MatchFxOverlay: Super caída — sprite MasterArt/override null tras Apply (retrato vacío).";

        public const string LogNullLegacySprite =
            "MatchFxOverlay: Super caída — sin sprite legacy (KnockdownBanner/Portrait/library).";

        public const string LogInvalidMaskRect =
            "MatchFxOverlay: Super caída — Banner Mask rect inválido al aplicar framing; se fuerza rebuild.";

        /// <summary>
        /// True si el rect medido de la máscara no sirve para CoverSize (p. ej. GO inactivo).
        /// </summary>
        public static bool MaskRectLooksInvalid(float absWidth, float absHeight)
        {
            return absWidth < MinValidMaskAxis || absHeight < MinValidMaskAxis;
        }

        public static float EffectiveMaskAxis(float measured)
        {
            return measured < 1f ? FallbackMaskAxis : measured;
        }

        /// <summary>
        /// Tras HideBanner el mask queda inactivo: hay que activar + rebuild antes de Apply.
        /// </summary>
        public static bool MustRebuildLayoutBeforeFraming(bool maskHierarchyWasInactive)
        {
            return maskHierarchyWasInactive;
        }

        /// <summary>
        /// Legacy path: sprite provisto, si no KnockdownBanner, si no Portrait.
        /// </summary>
        public static bool TryResolveLegacyPortrait(
            bool hasProvided,
            bool hasKnockdownBanner,
            bool hasPortrait,
            out int sourceIndex)
        {
            if (hasProvided)
            {
                sourceIndex = 0;
                return true;
            }

            if (hasKnockdownBanner)
            {
                sourceIndex = 1;
                return true;
            }

            if (hasPortrait)
            {
                sourceIndex = 2;
                return true;
            }

            sourceIndex = -1;
            return false;
        }
    }
}
