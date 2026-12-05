namespace Malandro.Core
{
    /// <summary>
    /// Pausas entre jugadas (capa de vista). Defaults = ritmos previos × 0.4 (−60%).
    /// </summary>
    public static class TurnPaceMath
    {
        public const float PaceScale = 0.4f;
        public const float DefaultTurnPauseSec = 0.8f; // was 2.0
        public const float DefaultExtraAfterKnockdownSec = 0.14f; // was 0.35
        public const float DefaultExtraAfterLimpiaSec = 0.2f; // was 0.5
        public const float DefaultCaptureStopPauseSec = (8f / 60f) * PaceScale;
        public const float DefaultCaptureImpactPauseSec = (20f / 60f) * PaceScale;
        public const float DefaultDealStaggerSec = 1.1f * PaceScale;
        /// <summary>GM default cpu_turn_delay 50 @ 60 fps.</summary>
        public const float GmDefaultCpuDelaySec = 50f / 60f;

        public static float ScalePace(float seconds)
        {
            return seconds > 0f ? seconds * PaceScale : 0f;
        }

        public static float ResolvePauseSec(float turnPauseSec, float extraSec)
        {
            float basePause = turnPauseSec > 0f ? turnPauseSec : 0f;
            float extra = extraSec > 0f ? extraSec : 0f;
            return basePause + extra;
        }

        public static float ExtraForResolvedPlay(bool hadKnockdown, bool hadLimpia, float knockdownExtra, float limpiaExtra)
        {
            float extra = 0f;
            if (hadKnockdown) extra += knockdownExtra > 0f ? knockdownExtra : 0f;
            if (hadLimpia) extra += limpiaExtra > 0f ? limpiaExtra : 0f;
            return extra;
        }

        /// <summary>True mientras la vista debe bloquear la siguiente jugada (IA/humano).</summary>
        public static bool BlocksNextPlay(bool resolvingMotionOrFx, float turnPauseRemaining)
        {
            return resolvingMotionOrFx || turnPauseRemaining > 0f;
        }
    }
}
