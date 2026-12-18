namespace Malandro.Core
{
    /// <summary>
    /// Tipo de efecto de combate del ítem. CaidaBonus = +Y daño de caída
    /// del equipo activador (jugador+compañero o rivales) durante X turnos.
    /// </summary>
    public enum ItemEffectKind
    {
        None = 0,
        CaidaBonus = 1
    }

    /// <summary>Clamps y textos del bloque de efecto (Inspector / runtime).</summary>
    public static class ItemEffectMath
    {
        public const int MinDurationTurns = 1;
        public const int MaxDurationTurns = 99;
        public const int DefaultDurationTurns = 1;
        public const int MinExtraCaidaDamage = 0;
        public const int MaxExtraCaidaDamage = 99;
        public const int DefaultExtraCaidaDamage = 3;

        public static ItemEffectKind ClampKind(ItemEffectKind kind)
        {
            int i = (int)kind;
            if (i < (int)ItemEffectKind.None) return ItemEffectKind.None;
            if (i > (int)ItemEffectKind.CaidaBonus) return ItemEffectKind.CaidaBonus;
            return kind;
        }

        public static int ClampDurationTurns(int turns)
        {
            if (turns < MinDurationTurns) return MinDurationTurns;
            if (turns > MaxDurationTurns) return MaxDurationTurns;
            return turns;
        }

        public static int ClampExtraCaidaDamage(int damage)
        {
            if (damage < MinExtraCaidaDamage) return MinExtraCaidaDamage;
            if (damage > MaxExtraCaidaDamage) return MaxExtraCaidaDamage;
            return damage;
        }

        public static string KindDisplaySpanish(ItemEffectKind kind)
        {
            switch (ClampKind(kind))
            {
                case ItemEffectKind.CaidaBonus:
                    return "Bono de daño en caída";
                default:
                    return "Ninguno";
            }
        }

        public static string CaidaBonusResumenSpanish(int durationTurns, int extraDamage)
        {
            int x = ClampDurationTurns(durationTurns);
            int y = ClampExtraCaidaDamage(extraDamage);
            return "Resumen: durante " + x + " turno(s), caída tuya o de tu compañero +"
                + y + " daño. Cooldown empieza al terminar el efecto.";
        }

        public static string TeamKey(TeamId team)
        {
            return team == TeamId.Them ? "Them" : "Us";
        }
    }
}
