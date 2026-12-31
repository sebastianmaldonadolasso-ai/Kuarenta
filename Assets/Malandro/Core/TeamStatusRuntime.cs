using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Estados por equipo. Poison se apila: cada fuente suma su cantidad
    /// y el daño por turno es la suma de cantidad × daño de cada fuente.
    /// </summary>
    public sealed class TeamStatusRuntime
    {
        private struct PoisonStack
        {
            public int Amount;
            public int DamagePerTurn;
        }

        private readonly List<PoisonStack>[] poison =
        {
            new List<PoisonStack>(),
            new List<PoisonStack>()
        };

        public void Reset()
        {
            poison[0].Clear();
            poison[1].Clear();
        }

        public bool Has(TeamId team, TeamStatusKind kind)
        {
            kind = TeamStatusMath.Clamp(kind);
            if (kind == TeamStatusKind.Poison) return poison[(int)team].Count > 0;
            return false;
        }

        public void ApplyPoison(TeamId team, int amount, int damagePerTurn)
        {
            int qty = TeamStatusMath.ClampPoisonAmount(amount);
            int dmg = TeamStatusMath.ClampPoisonDamagePerTurn(damagePerTurn);
            if (qty <= 0 || dmg <= 0) return;
            poison[(int)team].Add(new PoisonStack { Amount = qty, DamagePerTurn = dmg });
        }

        public void Clear(TeamId team, TeamStatusKind kind)
        {
            if (TeamStatusMath.Clamp(kind) == TeamStatusKind.Poison)
                poison[(int)team].Clear();
        }

        /// <summary>Cantidad total apilada. 0 si el equipo no está envenenado.</summary>
        public int PoisonAmount(TeamId team)
        {
            int sum = 0;
            List<PoisonStack> stacks = poison[(int)team];
            for (int i = 0; i < stacks.Count; i++)
                sum += stacks[i].Amount;
            return sum;
        }

        /// <summary>Vida que pierde el equipo al terminar el turno de cualquier asiento.</summary>
        public int PoisonDamagePerTurn(TeamId team)
        {
            int sum = 0;
            List<PoisonStack> stacks = poison[(int)team];
            for (int i = 0; i < stacks.Count; i++)
                sum += stacks[i].Amount * stacks[i].DamagePerTurn;
            return sum;
        }
    }
}
