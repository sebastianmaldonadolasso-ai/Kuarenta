using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Un uso de un ítem que aplica su efecto a un personaje.</summary>
    public sealed class SeatItemUse
    {
        public readonly UseItemCommand Command;
        public readonly ItemEffectKind Kind;
        public readonly SeatId Activator;
        /// <summary>Personajes alcanzados: primero el objetivo y después los que suma un amuleto.</summary>
        public readonly List<SeatId> Affected = new List<SeatId>();

        public SeatItemUse(UseItemCommand command, ItemEffectKind kind, SeatId activator)
        {
            Command = command;
            Kind = kind;
            Activator = activator;
        }

        public TeamId Team { get { return Command.Team; } }
        public int Slot { get { return Command.SlotIndex; } }
    }

    /// <summary>
    /// Efecto de ítem sobre un personaje individual. Todo ítem de ese tipo se registra con
    /// MatchSimulation.RegisterSeatEffect y pasa por el mismo camino: elección o objetivo
    /// automático, un solo gasto y la extensión de Chanchito al compañero del rival.
    /// </summary>
    public sealed class SeatItemEffect
    {
        /// <summary>Aplica el efecto a un personaje. Se llama una vez por personaje alcanzado.</summary>
        public Action<SeatItemUse, SeatId> Apply;

        /// <summary>Condición del ítem sobre un personaje. Se revisa en el objetivo y en su compañero.</summary>
        public Func<SeatItemUse, SeatId, bool> CanAffect;

        /// <summary>Quién puede ser el objetivo principal. Null = cualquier rival.</summary>
        public Func<SeatItemUse, SeatId, bool> CanTarget;

        /// <summary>Condición para usar el ítem. Null = ninguna.</summary>
        public Func<SeatItemUse, bool> CanUse;

        /// <summary>True = espera la elección. Null = el jugador elige y el rival usa el primer objetivo válido.</summary>
        public Func<SeatItemUse, bool> ChoosesTarget;

        /// <summary>False = la elección se abre aunque ahora no haya objetivo válido.</summary>
        public bool RequiresTarget = true;

        /// <summary>True = queda activo sobre los personajes alcanzados durante la duración del ítem.</summary>
        public bool Timed;

        public string TargetingText = "elige un personaje para su ítem.";

        /// <summary>Mensaje al terminar. Null = sin mensaje adicional.</summary>
        public Func<SeatItemUse, string> UsedText;

        public bool AwaitsChoice(SeatItemUse use)
        {
            return ChoosesTarget != null ? ChoosesTarget(use) : use.Team == TeamId.Us;
        }

        public bool Affects(SeatItemUse use, SeatId seat)
        {
            return CanAffect == null || CanAffect(use, seat);
        }

        public bool Targets(SeatItemUse use, SeatId seat)
        {
            bool allowed = CanTarget != null
                ? CanTarget(use, seat)
                : MatchAmuletRuntime.TeamForSeat(seat) != use.Team;
            return allowed && Affects(use, seat);
        }
    }
}
