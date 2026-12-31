namespace Malandro.Core
{
    /// <summary>
    /// Estados de equipo. Para ampliar la lista del Inspector, sumá un valor acá
    /// y su nombre en TeamStatusMath.DisplaySpanish.
    /// </summary>
    public enum TeamStatusKind
    {
        None = 0,
        Poison = 1
    }

    /// <summary>Textos y límites del estado de equipo.</summary>
    public static class TeamStatusMath
    {
        public const int MinPoisonDamagePerTurn = 0;
        public const int MaxPoisonDamagePerTurn = 99;
        public const int DefaultPoisonDamagePerTurn = 2;
        public const int MinPoisonAmount = 1;
        public const int MaxPoisonAmount = 99;
        public const int DefaultPoisonAmount = 1;
        public const int MinPoisonDurationRounds = 1;
        public const int MaxPoisonDurationRounds = 99;
        public const int DefaultPoisonDurationRounds = 1;

        public static TeamStatusKind Clamp(TeamStatusKind kind)
        {
            int i = (int)kind;
            if (i < (int)TeamStatusKind.None) return TeamStatusKind.None;
            if (i > (int)TeamStatusKind.Poison) return TeamStatusKind.Poison;
            return kind;
        }

        public static string DisplaySpanish(TeamStatusKind kind)
        {
            switch (Clamp(kind))
            {
                case TeamStatusKind.Poison:
                    return "Poison";
                default:
                    return "Ninguno";
            }
        }

        public static int ClampPoisonDamagePerTurn(int damage)
        {
            if (damage < MinPoisonDamagePerTurn) return MinPoisonDamagePerTurn;
            if (damage > MaxPoisonDamagePerTurn) return MaxPoisonDamagePerTurn;
            return damage;
        }

        public static int ClampPoisonDurationRounds(int rounds)
        {
            if (rounds < MinPoisonDurationRounds) return MinPoisonDurationRounds;
            if (rounds > MaxPoisonDurationRounds) return MaxPoisonDurationRounds;
            return rounds;
        }

        public static int ClampPoisonAmount(int amount)
        {
            if (amount < MinPoisonAmount) return MinPoisonAmount;
            if (amount > MaxPoisonAmount) return MaxPoisonAmount;
            return amount;
        }
    }
}
