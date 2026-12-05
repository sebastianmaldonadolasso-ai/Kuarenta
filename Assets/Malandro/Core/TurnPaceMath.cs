namespace Malandro.Core
{
    /// <summary>
    /// Pausas entre jugadas (capa de vista). GM usa <c>turn_delay = cpu_turn_delay</c>
    /// (default 50 frames ≈ 0.83 s); Randi pide ~2 s editables.
    /// </summary>
    public static class TurnPaceMath
    {
        public const float DefaultTurnPauseSec = 2f;
        public const float DefaultExtraAfterKnockdownSec = 0.35f;
        public const float DefaultExtraAfterLimpiaSec = 0.5f;
        /// <summary>GM default cpu_turn_delay 50 @ 60 fps.</summary>
        public const float GmDefaultCpuDelaySec = 50f / 60f;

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
