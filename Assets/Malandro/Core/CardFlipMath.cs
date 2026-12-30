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

        /// <summary>Duración por defecto del giro de las cartas de la mesa.</summary>
        public const float DefaultTableDurationSec = 0.7f;
        /// <summary>Separación por defecto entre el arranque de una carta de la mesa y la siguiente.</summary>
        public const float DefaultTableStaggerSec = 0.12f;
        public const float DefaultTableStaggerVariation = 0.3f;
        public const float DefaultTableStaggerMaxSec = 0.5f;

        /// <summary>
        /// Retraso de arranque de cada carta, repartido en orden aleatorio.
        /// La primera arranca en 0 y cada hueco varía ±variation (fracción del paso).
        /// Si la última pasaría de maxSec, se comprimen todos los huecos. maxSec 0 = sin tope.
        /// </summary>
        public static float[] StaggerDelays(int count, float stepSec, float variation, float maxSec, Random rng)
        {
            float[] delays = new float[Math.Max(0, count)];
            if (delays.Length < 2 || stepSec <= 0f) return delays;

            float spread = Clamp01(variation);
            float total = 0f;
            for (int i = 1; i < delays.Length; i++)
            {
                float roll = rng != null ? (float)rng.NextDouble() * 2f - 1f : 0f;
                total += stepSec * (1f + spread * roll);
                delays[i] = total;
            }
            if (maxSec > 0f && total > maxSec)
                for (int i = 1; i < delays.Length; i++)
                    delays[i] *= maxSec / total;

            if (rng != null)
                for (int i = delays.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    float swap = delays[i];
                    delays[i] = delays[j];
                    delays[j] = swap;
                }
            return delays;
        }

        /// <summary>Avanza hacia el dorso o hacia la cara. Duración 0 = instantáneo.</summary>
        public static float AdvanceToward(float flipT, bool toBack, float durationSec, float deltaTime)
        {
            float target = toBack ? 1f : 0f;
            if (durationSec <= 0.0001f) return target;
            float step = Math.Max(0f, deltaTime) / durationSec;
            float t = Clamp01(flipT);
            return toBack ? Math.Min(1f, t + step) : Math.Max(0f, t - step);
        }

        /// <summary>Arranque y llegada suaves.</summary>
        public static float Ease(float flipT)
        {
            float t = Clamp01(flipT);
            return t * t * (3f - 2f * t);
        }

        /// <summary>0 en reposo, 1 a mitad del giro.</summary>
        public static float Lift(float flipT)
        {
            return (float)Math.Sin(Clamp01(flipT) * Math.PI);
        }

        /// <summary>
        /// Proyecta un punto de la carta girada sobre su eje vertical.
        /// x, y relativos al centro. halfWidth = media carta. perspective 0 = plano.
        /// La cara visible nunca sale en espejo.
        /// </summary>
        public static void Project(
            float x, float y, float halfWidth, float flipT, float perspective, float minSquash,
            out float outX, out float outY)
        {
            float t = Clamp01(flipT);
            double angle = t * Math.PI;
            float side = ShowBack(t) ? -1f : 1f;
            float cos = Math.Max(Math.Abs((float)Math.Cos(angle)), Math.Max(0.01f, minSquash));
            float depth = x * (float)Math.Sin(angle) * side;
            float distance = Math.Max(1f, halfWidth) * 2f / Math.Max(0.05f, Math.Min(1.5f, perspective));
            float scale = perspective <= 0f ? 1f : distance / (distance + depth);
            outX = x * cos * scale;
            outY = y * scale;
        }
    }
}
