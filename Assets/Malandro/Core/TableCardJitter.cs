using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Modo de asiento visual en mesa (solo presentación).</summary>
    public enum TableCardPlaceMode
    {
        /// <summary>Posición continua al azar en toda el área interior de la caja 3×3.</summary>
        FreeInBox = 0,
        /// <summary>Anclado al slot lógico 3×3 con jitter pequeño (GM ±8).</summary>
        SlotWithJitter = 1
    }

    /// <summary>
    /// Pose visual de una carta en mesa. En FreeInBox, LocalX/Y son coords del centro
    /// de la caja (Unity UI, Y↑). En SlotWithJitter, son offsets respecto al slot.
    /// </summary>
    public struct TableCardVisualPose
    {
        public float LocalX;
        public float LocalY;
        public float AngleDeg;
        public int ArrivalOrder;

        public static TableCardVisualPose Zero
        {
            get
            {
                return new TableCardVisualPose
                {
                    LocalX = 0f,
                    LocalY = 0f,
                    AngleDeg = 0f,
                    ArrivalOrder = 0
                };
            }
        }
    }

    /// <summary>RNG inyectable (semilla) para asiento visual de mesa.</summary>
    public sealed class TableCardJitterRng
    {
        /// <summary>Fracción máx. de área cubierta por otras cartas (~30% → ≥70% visible).</summary>
        public const float DefaultMaxOverlapFraction = 0.30f;

        /// <summary>Intentos por defecto FreeInBox (más candidatos = mejor reparto).</summary>
        public const int DefaultFreeInBoxAttempts = 48;

        private Random random;

        public TableCardJitterRng()
        {
            random = new Random();
        }

        public TableCardJitterRng(int seed)
        {
            random = new Random(seed);
        }

        public void Reseed(int seed)
        {
            random = new Random(seed);
        }

        public float NextRange(float min, float max)
        {
            if (max < min)
            {
                float t = min;
                min = max;
                max = t;
            }
            return (float)(min + random.NextDouble() * (max - min));
        }

        /// <summary>Slot+jitter GM: offsets ±offsetRange y ángulo ±angleRange.</summary>
        public TableCardVisualPose NextSlotJitter(float offsetRange, float angleRangeDeg, bool enabled, int arrivalOrder)
        {
            if (!enabled)
            {
                TableCardVisualPose z = TableCardVisualPose.Zero;
                z.ArrivalOrder = arrivalOrder;
                return z;
            }

            return new TableCardVisualPose
            {
                LocalX = offsetRange > 0f ? NextRange(-offsetRange, offsetRange) : 0f,
                LocalY = offsetRange > 0f ? NextRange(-offsetRange, offsetRange) : 0f,
                AngleDeg = angleRangeDeg > 0f ? NextRange(-angleRangeDeg, angleRangeDeg) : 0f,
                ArrivalOrder = arrivalOrder
            };
        }

        /// <summary>
        /// Elige un punto maximizando separación y penalizando solapamiento AABB.
        /// Prefiere candidatos con cobertura ≤ maxOverlapFraction; si ninguno, el de menor cobertura.
        /// </summary>
        public TableCardVisualPose ChooseFreeInBox(
            float halfWidth,
            float halfHeight,
            float angleRangeDeg,
            int attempts,
            IReadOnlyList<TableCardVisualPose> occupied,
            int arrivalOrder,
            bool enabled,
            float cardSize = 225f,
            float maxOverlapFraction = DefaultMaxOverlapFraction)
        {
            if (!enabled || halfWidth <= 0f || halfHeight <= 0f)
            {
                TableCardVisualPose z = TableCardVisualPose.Zero;
                z.ArrivalOrder = arrivalOrder;
                return z;
            }

            int n = attempts < 1 ? DefaultFreeInBoxAttempts : attempts;
            if (n < 1) n = 1;
            float maxOverlap = maxOverlapFraction < 0f ? 0f : (maxOverlapFraction > 1f ? 1f : maxOverlapFraction);
            float size = cardSize > 1f ? cardSize : 225f;

            float bestScore = float.NegativeInfinity;
            float bestOverlap = float.PositiveInfinity;
            TableCardVisualPose best = TableCardVisualPose.Zero;
            best.ArrivalOrder = arrivalOrder;
            bool foundAcceptable = false;

            // Muestreo estratificado (rejilla) + jitter, luego relleno aleatorio.
            int grid = (int)Math.Ceiling(Math.Sqrt(n * 0.55));
            if (grid < 2) grid = 2;
            int stratified = 0;

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    if (stratified >= n) break;
                    float cellW = (halfWidth * 2f) / grid;
                    float cellH = (halfHeight * 2f) / grid;
                    float cx = -halfWidth + (gx + 0.5f) * cellW;
                    float cy = -halfHeight + (gy + 0.5f) * cellH;
                    float x = cx + NextRange(-cellW * 0.4f, cellW * 0.4f);
                    float y = cy + NextRange(-cellH * 0.4f, cellH * 0.4f);
                    x = Clamp(x, -halfWidth, halfWidth);
                    y = Clamp(y, -halfHeight, halfHeight);
                    ConsiderCandidate(
                        x, y, angleRangeDeg, occupied, size, maxOverlap, arrivalOrder,
                        ref bestScore, ref bestOverlap, ref best, ref foundAcceptable);
                    stratified++;
                }
            }

            for (int i = stratified; i < n; i++)
            {
                float x = NextRange(-halfWidth, halfWidth);
                float y = NextRange(-halfHeight, halfHeight);
                ConsiderCandidate(
                    x, y, angleRangeDeg, occupied, size, maxOverlap, arrivalOrder,
                    ref bestScore, ref bestOverlap, ref best, ref foundAcceptable);
            }

            return best;
        }

        private void ConsiderCandidate(
            float x,
            float y,
            float angleRangeDeg,
            IReadOnlyList<TableCardVisualPose> occupied,
            float cardSize,
            float maxOverlap,
            int arrivalOrder,
            ref float bestScore,
            ref float bestOverlap,
            ref TableCardVisualPose best,
            ref bool foundAcceptable)
        {
            float ang = angleRangeDeg > 0f ? NextRange(-angleRangeDeg, angleRangeDeg) : 0f;
            float overlap = CoveredFractionByOccupied(x, y, cardSize, occupied);
            float minDistSq = MinDistanceSqToOccupied(x, y, occupied);
            bool acceptable = overlap <= maxOverlap + 1e-5f;

            // Score: prioriza cumplir el límite; luego menos overlap; luego más separación.
            float score;
            if (acceptable)
                score = 1000f - overlap * 100f + (float)Math.Sqrt(minDistSq);
            else
                score = -overlap * 1000f + (float)Math.Sqrt(minDistSq) * 0.01f;

            bool better;
            if (!foundAcceptable && acceptable)
                better = true;
            else if (foundAcceptable && !acceptable)
                better = false;
            else if (acceptable == foundAcceptable)
                better = score > bestScore || (Math.Abs(score - bestScore) < 1e-4f && overlap < bestOverlap);
            else
                better = score > bestScore;

            if (!better && bestScore > float.NegativeInfinity)
                return;

            foundAcceptable = foundAcceptable || acceptable;
            bestScore = score;
            bestOverlap = overlap;
            best = new TableCardVisualPose
            {
                LocalX = x,
                LocalY = y,
                AngleDeg = ang,
                ArrivalOrder = arrivalOrder
            };
        }

        /// <summary>
        /// Estimación de cobertura: suma de fracciones AABB pairwise, clamp [0,1].
        /// (Aprox. conservadora; basta para legibilidad ≥70%.)
        /// </summary>
        public static float CoveredFractionByOccupied(
            float x, float y, float cardSize, IReadOnlyList<TableCardVisualPose> occupied)
        {
            if (occupied == null || occupied.Count == 0 || cardSize <= 0f)
                return 0f;

            float sum = 0f;
            for (int i = 0; i < occupied.Count; i++)
            {
                sum += AxisAlignedOverlapFraction(x, y, occupied[i].LocalX, occupied[i].LocalY, cardSize);
                if (sum >= 1f) return 1f;
            }
            return sum;
        }

        /// <summary>Área de intersección AABB / área de la carta (cuadrado cardSize×cardSize).</summary>
        public static float AxisAlignedOverlapFraction(float ax, float ay, float bx, float by, float cardSize)
        {
            if (cardSize <= 0f) return 0f;
            float h = cardSize * 0.5f;
            float left = ax - h > bx - h ? ax - h : bx - h;
            float right = ax + h < bx + h ? ax + h : bx + h;
            float bottom = ay - h > by - h ? ay - h : by - h;
            float top = ay + h < by + h ? ay + h : by + h;
            float ow = right - left;
            float oh = top - bottom;
            if (ow <= 0f || oh <= 0f) return 0f;
            return (ow * oh) / (cardSize * cardSize);
        }

        /// <summary>True si ninguna carta del conjunto cubre a otra más de maxOverlap (chequeo pairwise).</summary>
        public static bool AllCardsRespectOverlapLimit(
            IReadOnlyList<TableCardVisualPose> poses,
            float cardSize,
            float maxOverlapFraction)
        {
            if (poses == null || poses.Count <= 1) return true;
            float maxOverlap = maxOverlapFraction < 0f ? 0f : maxOverlapFraction;
            for (int i = 0; i < poses.Count; i++)
            {
                List<TableCardVisualPose> others = new List<TableCardVisualPose>(poses.Count - 1);
                for (int j = 0; j < poses.Count; j++)
                {
                    if (j == i) continue;
                    others.Add(poses[j]);
                }
                float covered = CoveredFractionByOccupied(poses[i].LocalX, poses[i].LocalY, cardSize, others);
                if (covered > maxOverlap + 1e-4f)
                    return false;
            }
            return true;
        }

        public static float MinDistanceSqToOccupied(float x, float y, IReadOnlyList<TableCardVisualPose> occupied)
        {
            if (occupied == null || occupied.Count == 0)
                return float.MaxValue;

            float best = float.MaxValue;
            for (int i = 0; i < occupied.Count; i++)
            {
                float dx = x - occupied[i].LocalX;
                float dy = y - occupied[i].LocalY;
                float d = dx * dx + dy * dy;
                if (d < best) best = d;
            }
            return best;
        }

        public static bool IsInsideBox(float x, float y, float halfWidth, float halfHeight)
        {
            return x >= -halfWidth && x <= halfWidth && y >= -halfHeight && y <= halfHeight;
        }

        /// <summary>Half-extents usables: mitad de caja menos inset (media carta + margen).</summary>
        public static void UsableHalfExtents(
            float boxWidth,
            float boxHeight,
            float cardSize,
            float margin,
            out float halfWidth,
            out float halfHeight)
        {
            // Diámetro AABB aprox. con rotación: media diagonal de la carta.
            float inset = (cardSize * 0.70710678f) + (margin < 0f ? 0f : margin);
            float hw = boxWidth * 0.5f - inset;
            float hh = boxHeight * 0.5f - inset;
            halfWidth = hw > 0f ? hw : 0f;
            halfHeight = hh > 0f ? hh : 0f;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
