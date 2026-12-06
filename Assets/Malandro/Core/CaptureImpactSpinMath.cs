using System;

namespace Malandro.Core
{
    /// <summary>
    /// Spin de la carta JUGADA al impacto de caída (paridad GM <c>obj_cartaquecae</c>).
    /// +20°/frame × 20 f, rebote vertical y squash.
    /// </summary>
    public static class CaptureImpactSpinMath
    {
        public const int DurationFrames = 20;
        public const float DegreesPerFrame = 20f;
        public const float BounceHeightGm = 80f;
        public const float BounceSecondaryGm = 15f;
        public const float BaseScale = 0.9f;

        public static float DurationSec(float fps = 60f)
        {
            float f = fps > 0f ? fps : 60f;
            return DurationFrames / f;
        }

        /// <summary>Progreso 0..1 a partir del frame índice 0..DurationFrames.</summary>
        public static float Progress(int frameIndex)
        {
            if (frameIndex <= 0) return 0f;
            if (frameIndex >= DurationFrames) return 1f;
            return frameIndex / (float)DurationFrames;
        }

        public static float ProgressFromTimer(float timerSec, float durationSec)
        {
            float dur = durationSec > 0.0001f ? durationSec : DurationSec();
            float done = dur - timerSec;
            if (done <= 0f) return 0f;
            if (done >= dur) return 1f;
            return done / dur;
        }

        /// <summary>Offset Y en px GM (negativo = arriba en coords GM; en canvas Unity suele invertirse).</summary>
        public static float HeightOffsetGm(float t01)
        {
            float t = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
            float altura = -(float)Math.Sin(t * Math.PI) * BounceHeightGm;
            altura += -(float)Math.Sin(t * Math.PI * 2.0) * BounceSecondaryGm * (1f - t);
            return altura;
        }

        public static float HeightOffsetCanvas(float t01, float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            // Canvas Y up: invertir signo GM.
            return -HeightOffsetGm(t01) * s;
        }

        /// <summary>Ángulo acumulado desde el inicio del spin (grados).</summary>
        public static float AngleDeltaDegrees(int frameIndex)
        {
            int f = frameIndex;
            if (f < 0) f = 0;
            if (f > DurationFrames) f = DurationFrames;
            return f * DegreesPerFrame;
        }

        public static float AngleDeltaDegreesFromProgress(float t01)
        {
            float t = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
            return t * DurationFrames * DegreesPerFrame;
        }

        /// <summary>Escala uniforme × squash X (GM: scale = 1+sin(πt)·0.3; xscale=0.9·scale; yscale=0.9/scale).</summary>
        public static void Scales(float t01, out float scaleX, out float scaleY)
        {
            float t = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
            float scale = 1f + (float)Math.Sin(t * Math.PI) * 0.3f;
            if (scale < 0.05f) scale = 0.05f;
            scaleX = BaseScale * scale;
            scaleY = BaseScale / scale;
        }

        public static bool IsComplete(int frameIndex)
        {
            return frameIndex >= DurationFrames;
        }
    }
}
