namespace Malandro.Core
{
    /// <summary>
    /// Monto de la recompensa de sucres. Solo múltiplos de 10 entre mínimo y máximo.
    /// 100 pesa menos que los demás montos. Randi todavía no dio el porcentaje exacto.
    /// </summary>
    public static class SucreRewardMath
    {
        public const int Step = 10;
        public const int DefaultMin = 30;
        public const int DefaultMax = 100;
        public const int CommonWeight = 4;
        public const int HundredWeight = 1;

        public static int ClampBound(int value)
        {
            if (value < Step) value = Step;
            int rem = value % Step;
            if (rem != 0) value -= rem;
            if (value < Step) value = Step;
            return value;
        }

        public static void Normalize(ref int min, ref int max)
        {
            min = ClampBound(min);
            max = ClampBound(max);
            if (max < min)
            {
                int swap = min;
                min = max;
                max = swap;
            }
        }

        public static int[] Amounts(int min, int max)
        {
            Normalize(ref min, ref max);
            int count = ((max - min) / Step) + 1;
            var amounts = new int[count];
            for (int i = 0; i < count; i++)
                amounts[i] = min + (i * Step);
            return amounts;
        }

        public static int WeightFor(int amount)
        {
            return amount == DefaultMax ? HundredWeight : CommonWeight;
        }

        public static int TotalWeight(int min, int max)
        {
            int[] amounts = Amounts(min, max);
            int total = 0;
            for (int i = 0; i < amounts.Length; i++)
                total += WeightFor(amounts[i]);
            return total;
        }

        /// <summary>Elige un monto. roll va de 0 a TotalWeight-1.</summary>
        public static int Pick(int min, int max, int roll)
        {
            int[] amounts = Amounts(min, max);
            int total = 0;
            for (int i = 0; i < amounts.Length; i++)
                total += WeightFor(amounts[i]);
            if (total <= 0) return amounts[0];
            if (roll < 0) roll = 0;
            if (roll >= total) roll = total - 1;

            int cursor = 0;
            for (int i = 0; i < amounts.Length; i++)
            {
                cursor += WeightFor(amounts[i]);
                if (roll < cursor) return amounts[i];
            }
            return amounts[amounts.Length - 1];
        }
    }
}
