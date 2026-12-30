using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Camino único de los ítems que afectan a un personaje individual.
    /// Un ítem nuevo de ese tipo solo se registra en RegisterBuiltInSeatEffects.
    /// </summary>
    public sealed partial class MatchSimulation
    {
        private readonly Dictionary<ItemEffectKind, SeatItemEffect> seatEffects =
            new Dictionary<ItemEffectKind, SeatItemEffect>();
        private SeatItemUse pendingSeatUse;

        private void RegisterBuiltInSeatEffects()
        {
            RegisterSeatEffect(ItemEffectKind.CardReveal, new SeatItemEffect
            {
                Timed = true,
                RequiresTarget = false,
                ChoosesTarget = use => true,
                CanTarget = (use, seat) => seat != SeatId.Player,
                TargetingText = "elige un asiento para revelar mano y hold.",
                UsedText = use => "Revela la mano y el hold de "
                    + string.Join(" y ", use.Affected.ConvertAll(s => State.GetSeat(s).DisplayName).ToArray()) + "."
            });

            RegisterSeatEffect(ItemEffectKind.CardBlock, new SeatItemEffect
            {
                CanUse = use => use.Activator == State.CurrentSeat && State.GetSeat(use.Activator).Team == use.Team,
                CanTarget = (use, seat) => MatchItemRuntime.SeatUsesTeamItems(seat, Opposite(use.Team)),
                CanAffect = (use, seat) => HandCanBeBlocked(State.GetSeat(seat), use.Command.CardBlockCount),
                Apply = (use, seat) => BlockSeatCards(use.Team, use.Slot, seat, use.Command.CardBlockCount),
                TargetingText = "elige un rival para bloquear cartas de su mano."
            });
        }

        public void RegisterSeatEffect(ItemEffectKind kind, SeatItemEffect effect)
        {
            if (effect == null) throw new ArgumentNullException("effect");
            seatEffects[kind] = effect;
        }

        public bool IsSeatEffect(ItemEffectKind kind)
        {
            return seatEffects.ContainsKey(kind);
        }

        /// <summary>Uso que espera la elección de un personaje. Null si no hay.</summary>
        public SeatItemUse PendingSeatUse
        {
            get { return items.IsAwaitingSeat ? pendingSeatUse : null; }
        }

        public bool CanChooseSeatTarget(SeatId seat)
        {
            SeatItemUse use = PendingSeatUse;
            if (use == null || State == null || State.MatchOver) return false;
            if ((int)seat < 0 || (int)seat >= State.Seats.Length) return false;
            return seatEffects[use.Kind].Targets(use, seat);
        }

        private bool UseSeatEffect(SeatItemUse use, SeatItemEffect effect)
        {
            if (items.IsAwaitingTarget || !items.IsAvailable(use.Team, use.Slot)) return false;
            if (effect.CanUse != null && !effect.CanUse(use)) return false;

            bool chooses = effect.AwaitsChoice(use);
            SeatId target;
            bool found = TryFindSeatTarget(use, effect, out target);
            if (!found && (!chooses || effect.RequiresTarget)) return false;

            if (chooses)
            {
                if (!items.BeginSeatTargeting(use)) return false;
                pendingSeatUse = use;
                Add("ItemTargeting", TeamName(use.Team) + " " + effect.TargetingText);
                return true;
            }
            return items.TrySpendSeatUse(use) && ApplySeatEffect(use, effect, target);
        }

        private bool TryFindSeatTarget(SeatItemUse use, SeatItemEffect effect, out SeatId target)
        {
            for (int i = 0; i < State.Seats.Length; i++)
            {
                target = State.Seats[i].Id;
                if (effect.Targets(use, target)) return true;
            }
            target = SeatId.Player;
            return false;
        }

        private bool ChooseItemTarget(SeatId seat)
        {
            if (!CanChooseSeatTarget(seat)) return false;
            SeatItemUse use = pendingSeatUse;
            SeatItemEffect effect = seatEffects[use.Kind];
            if (effect.CanUse != null && !effect.CanUse(use)) return false;
            if (!items.TrySpendSeatUse(use)) return false;
            items.CancelTargeting();
            pendingSeatUse = null;
            return ApplySeatEffect(use, effect, seat);
        }

        private bool ApplySeatEffect(SeatItemUse use, SeatItemEffect effect, SeatId target)
        {
            use.Affected.Add(target);
            SeatId spread;
            if (amulets.TryGetItemSpreadSeat(use.Team, target, out spread) && effect.Affects(use, spread))
                use.Affected.Add(spread);

            if (effect.Timed) items.StartSeatEffect(use);
            if (effect.Apply != null)
                for (int i = 0; i < use.Affected.Count; i++) effect.Apply(use, use.Affected[i]);
            if (effect.UsedText != null) Add("ItemUsed", effect.UsedText(use));
            return true;
        }
    }
}
