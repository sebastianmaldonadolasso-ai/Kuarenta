namespace Malandro.Core
{
    /// <summary>
    /// Pausas entre jugadas (capa de vista). Post* ≈ GM turn_delay 50 f; hold impacto 60 f.
    /// </summary>
    public static class TurnPaceMath
    {
        public const float PaceScale = 0.4f;
        /// <summary>GM turn_delay / cpu_turn_delay default 50 @ 60 — también para jugadas sin captura.</summary>
        public const float DefaultTurnPauseSec = 50f / 60f;
        public const float DefaultExtraAfterKnockdownSec = 0.14f; // was 0.35
        public const float DefaultExtraAfterLimpiaSec = 0.2f; // was 0.5
        /// <summary>GM hold lectura tras impacto (obj_vfx_caida hold_timer=60).</summary>
        public const float DefaultHoldAfterImpactSec = 60f / 60f;
        /// <summary>GM turn_delay tras animando=false (cpu_turn_delay default 50 @ 60).</summary>
        public const float DefaultPostCaptureTurnPauseSec = 50f / 60f;
        /// <summary>Misma base GM; super ya tuvo banner 80 f de lectura.</summary>
        public const float DefaultPostSuperCaptureTurnPauseSec = 50f / 60f;
        /// <summary>Tras limpia (VFX 90 f ya dio lectura); espera turno ~50 f.</summary>
        public const float DefaultPostLimpiaTurnPauseSec = 50f / 60f;
        public const float DefaultCaptureStopPauseSec = (8f / 60f) * PaceScale;
        public const float DefaultCaptureImpactPauseSec = (20f / 60f) * PaceScale;
        public const float DefaultDealStaggerSec = 1.1f * PaceScale;
        /// <summary>GM default cpu_turn_delay 50 @ 60 fps.</summary>
        public const float GmDefaultCpuDelaySec = 50f / 60f;
        /// <summary>GM ia_turno_pensar_min = room_speed*0.1 @60.</summary>
        public const float DefaultAiThinkMinSec = 6f / 60f;
        /// <summary>GM ia_turno_pensar_max = room_speed @60.</summary>
        public const float DefaultAiThinkMaxSec = 60f / 60f;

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

        /// <summary>
        /// Pausa desde el fin real de la secuencia (VFX + recolección + cartón / limpia).
        /// Si hubo captura con FX, usa Post* (no el TurnPause corto). Si no, TurnPause normal.
        /// </summary>
        public static float ResolveAfterSequencePause(
            bool hadKnockdown,
            bool hadSuperKnockdown,
            bool hadLimpia,
            float normalTurnPauseSec,
            float postCaptureSec,
            float postSuperSec,
            float postLimpiaSec)
        {
            float special = 0f;
            if (hadSuperKnockdown)
                special = Max(special, postSuperSec > 0f ? postSuperSec : DefaultPostSuperCaptureTurnPauseSec);
            else if (hadKnockdown)
                special = Max(special, postCaptureSec > 0f ? postCaptureSec : DefaultPostCaptureTurnPauseSec);
            if (hadLimpia)
                special = Max(special, postLimpiaSec > 0f ? postLimpiaSec : DefaultPostLimpiaTurnPauseSec);
            if (special > 0f) return special;
            return normalTurnPauseSec > 0f ? normalTurnPauseSec : 0f;
        }

        private static float Max(float a, float b)
        {
            return a >= b ? a : b;
        }

        /// <summary>True mientras la vista debe bloquear la siguiente jugada (IA/humano).</summary>
        public static bool BlocksNextPlay(bool resolvingMotionOrFx, float turnPauseRemaining)
        {
            return resolvingMotionOrFx || turnPauseRemaining > 0f;
        }

        /// <summary>
        /// GM: durante turn_delay el <c>turno</c> aún no avanza (siguienteTurno al llegar a 0).
        /// Unity ya avanzó CurrentSeat en Apply → el HUD debe congelar el asiento del actor
        /// mientras dura la pausa, y solo entonces mostrar el CurrentSeat simulado.
        /// </summary>
        public static SeatId HudTurnSeat(bool interTurnPauseActive, SeatId lastActorSeat, SeatId simCurrentSeat)
        {
            return interTurnPauseActive ? lastActorSeat : simCurrentSeat;
        }

        public static bool InterTurnPauseActive(float turnPauseRemaining)
        {
            return turnPauseRemaining > 0f;
        }

        /// <summary>
        /// Delay de “pensar” al entregar el turno a la IA (tras acabar turn_delay).
        /// Si overrideSec &gt; 0 lo usa; si no, cpuDelaySec; si no, default GM min.
        /// </summary>
        public static float ResolveAiHandoffDelaySec(float cpuDelaySec, float overrideSec)
        {
            if (overrideSec > 0f) return overrideSec;
            if (cpuDelaySec > 0f) return cpuDelaySec;
            return DefaultAiThinkMinSec;
        }
    }
}
