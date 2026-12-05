using System;

namespace Malandro.Core
{
    /// <summary>
    /// Offset/ángulo visual de una carta en mesa (paridad GM:
    /// <c>mesaElegirDestinoAleatorio</c> ox/oy ±8; <c>obj_cartamesa</c> Create image_angle ±10).
    /// La lógica de reglas 3×3 no usa estos valores.
    /// </summary>
    public struct TableCardJitter
    {
        public float OffsetXGm;
        public float OffsetYGm;
        public float AngleDeg;

        public static TableCardJitter Zero
        {
            get { return new TableCardJitter { OffsetXGm = 0f, OffsetYGm = 0f, AngleDeg = 0f }; }
        }
    }

    /// <summary>
    /// RNG inyectable (semilla) para jitter de mesa. Determinista si se construye con seed.
    /// </summary>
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

        /// <summary>
        /// GM: <c>random_range(-offsetRange, offsetRange)</c> en X/Y (room px);
        /// ángulo de asiento <c>random_range(-angleRange, angleRange)</c>.
        /// </summary>
        public TableCardJitter Next(float offsetRangeGm, float angleRangeDeg, bool enabled)
        {
            if (!enabled || offsetRangeGm <= 0f && angleRangeDeg <= 0f)
                return TableCardJitter.Zero;

            float ox = offsetRangeGm > 0f ? NextRange(-offsetRangeGm, offsetRangeGm) : 0f;
            float oy = offsetRangeGm > 0f ? NextRange(-offsetRangeGm, offsetRangeGm) : 0f;
            float ang = angleRangeDeg > 0f ? NextRange(-angleRangeDeg, angleRangeDeg) : 0f;
            return new TableCardJitter
            {
                OffsetXGm = ox,
                OffsetYGm = oy,
                AngleDeg = ang
            };
        }

        private float NextRange(float min, float max)
        {
            return (float)(min + random.NextDouble() * (max - min));
        }
    }
}
