using System;

namespace Malandro.Core
{
    /// <summary>
    /// Giro cara→dorso estilo GM (<c>capture_flip_display_t</c>, squash <c>cos(t·π)</c>).
    /// 0 = cara, 1 = dorso; cambio visual a 0.5.
    /// </summary>
    public static class CardFlipMath
    {
        /// <summary>GM <c>capture_flip_anim_duration = 22</c> frames a 60 fps.</summary>
        public const float DefaultDurationSec = 22f / 60f;
        public const float DefaultMinSquash = 0.07f;

        public static float Clamp01(float t)
        {
            if (t < 0f) return 0f;
            if (t > 1f) return 1f;
            return t;
        }

        public static bool ShowBack(float flipT)
        {
            return Clamp01(flipT) >= 0.5f;
        }

        /// <summary>Escala X del squash (GM <c>max(abs(cos(t*pi)), 0.07)</c>).</summary>
        public static float SquashScaleX(float flipT, float minSquash = DefaultMinSquash)
        {
            float t = Clamp01(flipT);
            float squash = Math.Abs((float)Math.Cos(t * Math.PI));
            float min = minSquash < 0.01f ? 0.01f : minSquash;
            return squash < min ? min : squash;
        }

        public static float Advance(float flipT, float durationSec, float deltaTime)
        {
            float dur = durationSec <= 0.0001f ? DefaultDurationSec : durationSec;
            return Clamp01(flipT + deltaTime / dur);
        }
    }
}
