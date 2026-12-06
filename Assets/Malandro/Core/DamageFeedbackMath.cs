namespace Malandro.Core
{
    /// <summary>
    /// Timing del badge −N y del callout HIT (paridad GM obj_game Create/Step).
    /// Frames a 60 fps → segundos.
    /// </summary>
    public static class DamageFeedbackMath
    {
        // Badge / puntaje_delta
        public const int DeltaDurationFrames = 42;
        public const int DeltaFadeFrames = 10;
        public const float DeltaSpeedYGm = -18f;
        public const float DeltaSlowdown = 0.88f;
        public const float DeltaOffsetXGm = 195f;

        // Hit callout
        public const int CalloutDurationFrames = 34;
        public const int CalloutFadeFrames = 10;
        public const int CalloutMergeWindowFrames = 6;
        public const float CalloutSpeedYGm = -5f;
        public const float CalloutSlowdown = 0.9f;
        public const float CalloutScalePop = 0.32f;
        public const float CalloutScaleLerp = 0.18f;
        public const float CalloutYRoomNorm = 0.39f;

        // Score panel shake (GM puntaje_shake_*)
        public const int ScoreShakeDurationFrames = 10;
        public const float ScoreShakeForceGm = 8f;

        // Cartón +N (GM delta montón)
        public const int CartonDeltaDurationFrames = 32;
        public const int CartonDeltaFadeFrames = 10;
        public const float CartonDeltaSpeedYGm = 12f;
        public const float CartonDeltaSlowdown = 0.9f;

        // Portrait/hand CA in GM: u_aberration = shake_t * 0.0075
        public const float ChromaticPerShakeT = 0.0075f;

        public static float DeltaDurationSec { get { return HitCalloutRules.FramesToSec(DeltaDurationFrames); } }
        public static float DeltaFadeSec { get { return HitCalloutRules.FramesToSec(DeltaFadeFrames); } }
        public static float CalloutDurationSec { get { return HitCalloutRules.FramesToSec(CalloutDurationFrames); } }
        public static float CalloutFadeSec { get { return HitCalloutRules.FramesToSec(CalloutFadeFrames); } }
        public static float CalloutMergeWindowSec { get { return HitCalloutRules.FramesToSec(CalloutMergeWindowFrames); } }
        public static float ScoreShakeDurationSec { get { return HitCalloutRules.FramesToSec(ScoreShakeDurationFrames); } }
        public static float CartonDeltaDurationSec { get { return HitCalloutRules.FramesToSec(CartonDeltaDurationFrames); } }
        public static float CartonDeltaFadeSec { get { return HitCalloutRules.FramesToSec(CartonDeltaFadeFrames); } }

        public static float AlphaForTimer(float timerSec, float fadeSec)
        {
            if (timerSec <= 0f) return 0f;
            if (fadeSec <= 0f || timerSec > fadeSec) return 1f;
            return timerSec / fadeSec;
        }

        /// <summary>Integración discreta GM: y += speed; speed *= slowdown.</summary>
        public static void StepFloatMotion(ref float y, ref float speedY, float slowdown, float dtSec, float referenceDt = 1f / 60f)
        {
            if (dtSec <= 0f) return;
            // Aprox. multi-step si el frame es más largo que 1/60.
            float steps = dtSec / (referenceDt > 0f ? referenceDt : 1f / 60f);
            if (steps < 1f) steps = 1f;
            int n = (int)steps;
            if (n > 8) n = 8;
            float s = slowdown > 0f ? slowdown : 1f;
            for (int i = 0; i < n; i++)
            {
                y += speedY;
                speedY *= s;
            }
        }

        public static float ScaleBoostStep(float scaleBoost, float lerpFactor)
        {
            float t = lerpFactor;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return scaleBoost + (0f - scaleBoost) * t;
        }

        public static float BadgeOffsetXCanvas(bool targetUs, float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            float ox = DeltaOffsetXGm * s;
            return targetUs ? ox : -ox;
        }

        public static string FormatDeltaText(int amount, bool heal)
        {
            if (amount <= 0) return string.Empty;
            return heal ? ("+" + amount) : ("-" + amount);
        }
    }
}
