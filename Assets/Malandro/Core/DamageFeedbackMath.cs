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

        // Badge sprite GM bg_puntaje_resta_bk
        public const float BadgeSpriteWidthGm = 211f;
        public const float BadgeSpriteHeightGm = 208f;
        public const float DefaultGmScale = 0.5f;

        // Score hit tint (GM puntaje_panel_hit_*)
        public const float ScoreHitTintMix = 0.4f;
        public const float ScoreHitTintR = 1f;
        public const float ScoreHitTintG = 160f / 255f;
        public const float ScoreHitTintB = 160f / 255f;

        // Hitspark (GM puntaje_hitspark_speed = 15/room_speed)
        public const float HitsparkFrameSpeedPerSec = 15f;

        // Cartón +N (GM delta montón)
        public const int CartonDeltaDurationFrames = 32;
        public const int CartonDeltaFadeFrames = 10;
        public const float CartonDeltaSpeedYGm = 12f;
        public const float CartonDeltaSlowdown = 0.9f;

        // Portrait/hand CA in GM: u_aberration = shake_t * 0.0075
        public const float ChromaticPerShakeT = 0.0075f;

        public static float BadgeWidthCanvas(float gmScale = DefaultGmScale)
        {
            float s = gmScale > 0f ? gmScale : DefaultGmScale;
            return BadgeSpriteWidthGm * s;
        }

        public static float BadgeHeightCanvas(float gmScale = DefaultGmScale)
        {
            float s = gmScale > 0f ? gmScale : DefaultGmScale;
            return BadgeSpriteHeightGm * s;
        }

        /// <summary>GM merge_color(white, hit, (timer/dur)*intensidad).</summary>
        public static void ScoreHitTintRgb(float timerSec, float durationSec, float mixMax,
            out float r, out float g, out float b)
        {
            float t = 0f;
            if (durationSec > 0f && timerSec > 0f)
            {
                t = timerSec / durationSec;
                if (t > 1f) t = 1f;
            }
            float mix = t * (mixMax > 0f ? mixMax : 0f);
            if (mix < 0f) mix = 0f;
            if (mix > 1f) mix = 1f;
            r = 1f + (ScoreHitTintR - 1f) * mix;
            g = 1f + (ScoreHitTintG - 1f) * mix;
            b = 1f + (ScoreHitTintB - 1f) * mix;
        }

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
