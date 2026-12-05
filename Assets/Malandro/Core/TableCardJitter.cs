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
        /// Elige un punto en el rectángulo [-halfW,halfW]×[-halfH,halfH] maximizando
        /// la distancia mínima a las poses ocupadas (varios candidatos).
        /// </summary>
        public TableCardVisualPose ChooseFreeInBox(
            float halfWidth,
            float halfHeight,
            float angleRangeDeg,
            int attempts,
            IReadOnlyList<TableCardVisualPose> occupied,
            int arrivalOrder,
            bool enabled)
        {
            if (!enabled || halfWidth <= 0f || halfHeight <= 0f)
            {
                TableCardVisualPose z = TableCardVisualPose.Zero;
                z.ArrivalOrder = arrivalOrder;
                return z;
            }

            int n = attempts < 1 ? 1 : attempts;
            float bestMinDistSq = -1f;
            TableCardVisualPose best = TableCardVisualPose.Zero;
            best.ArrivalOrder = arrivalOrder;

            for (int i = 0; i < n; i++)
            {
                float x = NextRange(-halfWidth, halfWidth);
                float y = NextRange(-halfHeight, halfHeight);
                float ang = angleRangeDeg > 0f ? NextRange(-angleRangeDeg, angleRangeDeg) : 0f;
                float minDistSq = MinDistanceSqToOccupied(x, y, occupied);
                if (minDistSq > bestMinDistSq)
                {
                    bestMinDistSq = minDistSq;
                    best = new TableCardVisualPose
                    {
                        LocalX = x,
                        LocalY = y,
                        AngleDeg = ang,
                        ArrivalOrder = arrivalOrder
                    };
                }
            }

            return best;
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
    }
}
