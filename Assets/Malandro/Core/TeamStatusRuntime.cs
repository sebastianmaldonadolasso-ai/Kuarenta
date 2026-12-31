using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Estados por equipo. Poison se apila: cada fuente suma su cantidad
    /// y el daño por turno es la suma de cantidad × daño de cada fuente.
    /// Cada aplicación dura sus propias rondas, sin depender del ítem que la causó.
    /// </summary>
    public sealed class TeamStatusRuntime
    {
        private struct PoisonStack
        {
            public int Amount;
            public int DamagePerTurn;
            public int RoundsLeft;
        }

        private readonly List<PoisonStack>[] poison =
        {
            new List<PoisonStack>(),
            new List<PoisonStack>()
        };

        // Poison que se fue con la ronda anterior. Solo lo lee el HUD mientras muestra esa ronda.
        private readonly int[] endedAmount = new int[2];
        private readonly int[] endedDamage = new int[2];

        public void Reset()
        {
            System.Array.Clear(endedAmount, 0, endedAmount.Length);
            System.Array.Clear(endedDamage, 0, endedDamage.Length);
            poison[0].Clear();
            poison[1].Clear();
        }

        public bool Has(TeamId team, TeamStatusKind kind)
        {
            kind = TeamStatusMath.Clamp(kind);
            if (kind == TeamStatusKind.Poison) return poison[(int)team].Count > 0;
            return false;
        }

        public void ApplyPoison(TeamId team, int amount, int damagePerTurn,
            int durationRounds = TeamStatusMath.DefaultPoisonDurationRounds)
        {
            int qty = TeamStatusMath.ClampPoisonAmount(amount);
            int dmg = TeamStatusMath.ClampPoisonDamagePerTurn(damagePerTurn);
            if (qty <= 0 || dmg <= 0) return;
            poison[(int)team].Add(new PoisonStack
            {
                Amount = qty,
                DamagePerTurn = dmg,
                RoundsLeft = TeamStatusMath.ClampPoisonDurationRounds(durationRounds)
            });
        }

        /// <summary>Fin de ronda: quita las aplicaciones que agotaron sus rondas.</summary>
        public void OnRoundEnded()
        {
            for (int t = 0; t < poison.Length; t++)
            {
                endedAmount[t] = PoisonAmount((TeamId)t);
                endedDamage[t] = PoisonDamagePerTurn((TeamId)t);
                List<PoisonStack> stacks = poison[t];
                for (int i = stacks.Count - 1; i >= 0; i--)
                {
                    PoisonStack stack = stacks[i];
                    stack.RoundsLeft--;
                    if (stack.RoundsLeft <= 0) stacks.RemoveAt(i);
                    else stacks[i] = stack;
                }
            }
        }

        public int PoisonAmountBeforeRoundEnd(TeamId team) { return endedAmount[(int)team]; }

        public int PoisonDamageBeforeRoundEnd(TeamId team) { return endedDamage[(int)team]; }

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

        /// <summary>Vida que pierde el equipo cada vez que uno de sus dos jugadores lanza una carta.</summary>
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
