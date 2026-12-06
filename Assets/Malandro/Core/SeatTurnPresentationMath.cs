namespace Malandro.Core
{
    /// <summary>
    /// Slide del casillero hacia la mesa al turno (GM obj_character_panel move_lerp 0.12).
    /// Offsets canvas = GM ÷ 2 (Partner +70, Rival −60).
    /// </summary>
    public static class SeatTurnPresentationMath
    {
        public const float DefaultMoveLerp = 0.12f;
        public const float DefaultPartnerOffsetX = SeatHudLayoutMath.PartnerTurnOffsetX;
        public const float DefaultRivalOffsetX = SeatHudLayoutMath.RivalTurnOffsetX;

        public static float OffsetXForSeat(SeatId seat, float partnerOffsetX, float rivalOffsetX)
        {
            switch (seat)
            {
                case SeatId.Partner:
                    return partnerOffsetX;
                case SeatId.RivalA:
                case SeatId.RivalB:
                    return rivalOffsetX;
                default:
                    return 0f;
            }
        }

        public static void TargetPosition(
            float baseX,
            float baseY,
            bool turnActive,
            float offsetX,
            out float targetX,
            out float targetY)
        {
            targetX = turnActive ? baseX + offsetX : baseX;
            targetY = baseY;
        }

        /// <summary>Lerp por frame estilo GM: pos = lerp(pos, target, moveLerp) cada step @60.</summary>
        public static float StepToward(float current, float target, float moveLerp, float dtSec)
        {
            float t = moveLerp;
            if (t <= 0f) return target;
            if (t >= 1f) return target;
            // Equivalente multi-step a 60 fps.
            float frame = 1f / 60f;
            if (dtSec <= 0f) return current;
            float steps = dtSec / frame;
            if (steps < 1f) steps = 1f;
            if (steps > 8f) steps = 8f;
            float v = current;
            for (int i = 0; i < (int)steps; i++)
                v = v + (target - v) * t;
            return v;
        }

        public static bool LightEnabledForTurn(bool hasSprite, bool isCurrentTurn, bool lightOnlyWhenCurrent)
        {
            if (!hasSprite) return false;
            if (!lightOnlyWhenCurrent) return true;
            return isCurrentTurn;
        }

        public static bool ThinkBubbleVisible(
            bool isAi,
            bool isCurrent,
            bool turnPauseActive,
            bool aiDecideTimerActive,
            bool motionBlocked)
        {
            if (!isAi || !isCurrent || motionBlocked) return false;
            return turnPauseActive || aiDecideTimerActive;
        }
    }
}
