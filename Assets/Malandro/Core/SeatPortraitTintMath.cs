namespace Malandro.Core
{
    /// <summary>
    /// Oscurece retratos fuera de turno (multiplicador editable, default 0.5).
    /// </summary>
    public static class SeatPortraitTintMath
    {
        public const float DefaultDimFactor = 0.5f;
        public const float DefaultTintSeconds = 0.12f;

        public static float TargetMultiplier(bool isActiveTurn, float dimFactor)
        {
            float dim = dimFactor > 0f && dimFactor < 1f ? dimFactor : DefaultDimFactor;
            return isActiveTurn ? 1f : dim;
        }

        /// <summary>
        /// Activo = asiento actual en AwaitingPlay (incluye pausa previa a su jugada).
        /// </summary>
        public static bool IsPortraitActiveTurn(bool awaitingPlay, bool isCurrentSeat)
        {
            return awaitingPlay && isCurrentSeat;
        }

        public static float StepMultiplier(float current, float target, float tintSeconds, float deltaTime)
        {
            if (tintSeconds <= 0.0001f) return target;
            float t = deltaTime / tintSeconds;
            if (t >= 1f) return target;
            if (t <= 0f) return current;
            return current + (target - current) * t;
        }

        public static void ToRgb(float multiplier, out float r, out float g, out float b)
        {
            float m = multiplier < 0f ? 0f : (multiplier > 1f ? 1f : multiplier);
            r = g = b = m;
        }
    }
}
