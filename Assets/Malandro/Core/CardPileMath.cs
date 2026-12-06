using System;

namespace Malandro.Core
{
    /// <summary>
    /// Apilado de montón / cartón (GM <c>obj_bk_mesa</c> Draw carton).
    /// Offsets en px de canvas (ya escalados); ángulos en grados.
    /// </summary>
    public static class CardPileMath
    {
        public const float DefaultStepXGm = 0.8f;
        public const float DefaultStepYGm = 1.0f;
        public const float DefaultScaleBase = 0.9f;
        public const float DefaultScaleStep = 0.01f;
        public const float DefaultAngleMinDeg = 2f;
        public const float DefaultAngleMaxDeg = 7f;

        /// <summary>GM <c>bg_carton_*</c> 535×533 en room; canvas half-res ≈ 267.5×266.5.</summary>
        public const float DefaultFrameWidthCanvas = 268f;
        public const float DefaultFrameHeightCanvas = 266f;

        /// <summary>El contador numérico sobre el montón no se muestra (Randi).</summary>
        public const bool DefaultShowCountLabel = false;

        /// <summary>
        /// Offset canvas del dorso <paramref name="indexFromBottom"/> (0 = fondo).
        /// Nosotros: izquierda-arriba (−x, +y). Rivales: derecha-arriba (+x, +y).
        /// </summary>
        public static void StackOffsetCanvas(
            bool usTeam,
            int indexFromBottom,
            float stepXCanvas,
            float stepYCanvas,
            out float offsetX,
            out float offsetY)
        {
            int i = indexFromBottom < 0 ? 0 : indexFromBottom;
            float dx = i * stepXCanvas;
            float dy = i * stepYCanvas;
            if (usTeam)
            {
                offsetX = -dx;
                offsetY = dy;
            }
            else
            {
                offsetX = dx;
                offsetY = dy;
            }
        }

        public static float StackScale(int indexFromBottom, float scaleBase, float scaleStep)
        {
            int i = indexFromBottom < 0 ? 0 : indexFromBottom;
            float s = scaleBase + i * scaleStep;
            return s > 1f ? 1f : s;
        }

        /// <summary>
        /// Ángulo pseudoaleatorio determinista (GM <c>frac(sin(...))</c>); 0 en la carta superior.
        /// </summary>
        public static float StackAngleDeg(
            int indexFromBottom,
            int visibleCount,
            bool usTeam,
            float angleMinDeg,
            float angleMaxDeg)
        {
            int i = indexFromBottom < 0 ? 0 : indexFromBottom;
            int n = visibleCount < 0 ? 0 : visibleCount;
            int distTop = (n - 1) - i;
            if (distTop <= 0) return 0f;

            double seedA = usTeam ? 12.9898 : 19.1357;
            double seedB = usTeam ? 78.233 : 63.7264;
            double seedC = usTeam ? 43758.5453 : 24634.6345;
            double rand = Frac(Math.Sin((i + 1) * seedA + n * seedB) * seedC);
            double sign = rand < 0.5 ? -1.0 : 1.0;
            double mag = angleMinDeg + (angleMaxDeg - angleMinDeg) * rand;
            return (float)(sign * mag);
        }

        /// <summary>Posición canvas centro desde norma GM room (0–1) en ref 1920×1080 centro.</summary>
        public static void CanvasCenterFromGmNorm(float xNorm, float yNorm, out float canvasX, out float canvasY)
        {
            const float w = 1920f;
            const float h = 1080f;
            canvasX = xNorm * w - w * 0.5f;
            canvasY = h * 0.5f - yNorm * h;
        }

        private static double Frac(double v)
        {
            return v - Math.Floor(v);
        }
    }
}
