using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Licor de Guaranda / CardSwap: mesa vacía no gasta, el intercambio usa
    /// la mano de quien activa, y un hold intercambiado pierde el hold.
    /// </summary>
    public sealed class ItemCardSwapEffectTests
    {
        [Test]
        public void EmptyTable_DoesNotActivateOrSpend()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(sim.State.Table.Count, Is.EqualTo(0));
            List<MatchEvent> events = sim.Apply(SwapUse(TeamId.Us, SeatId.Player));
            Assert.That(HasIllegal(events), Is.True);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void Use_DoesNotSpendUntilBothCardsChosen()
        {
            MatchSimulation sim = ReadyTable();
            Assert.That(UseSwap(sim, TeamId.Us, SeatId.Player), Is.True);
            Assert.That(sim.Items.IsAwaitingTableCard, Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            Card tableCard = sim.State.Table[0];
            Assert.That(HasIllegal(sim.Apply(new ChooseItemTableCardCommand(tableCard.Id))), Is.False);
            Assert.That(sim.Items.IsAwaitingHandCard, Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void Swap_ExchangesActivatorHandCardWithTableCard()
        {
            MatchSimulation sim = ReadyTable();
            SeatState player = sim.State.GetSeat(SeatId.Player);
            Card handCard = player.Hand[0];
            Card tableCard = sim.State.Table[0];

            Assert.That(UseSwap(sim, TeamId.Us, SeatId.Player), Is.True);
            Assert.That(HasIllegal(sim.Apply(new ChooseItemTableCardCommand(tableCard.Id))), Is.False);
            Assert.That(HasIllegal(sim.Apply(new ChooseItemHandCardCommand(handCard.Id))), Is.False);

            Assert.That(player.Hand.Contains(tableCard), Is.True);
            Assert.That(sim.State.Table.Contains(handCard), Is.True);
            Assert.That(player.Hand.Contains(handCard), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
        }

        [Test]
        public void SwappedHoldCard_LosesHold()
        {
            MatchSimulation sim = ReadyTable();
            SeatState player = sim.State.GetSeat(SeatId.Player);
            Card holdCard = player.Hand[0];
            holdCard.InHold = true;
            holdCard.HoldReady = true;
            player.Hold.Card = holdCard;
            player.Hold.Used = true;
            Card tableCard = sim.State.Table[0];

            Assert.That(UseSwap(sim, TeamId.Us, SeatId.Player), Is.True);
            sim.Apply(new ChooseItemTableCardCommand(tableCard.Id));
            Assert.That(HasIllegal(sim.Apply(new ChooseItemHandCardCommand(holdCard.Id))), Is.False);

            Assert.That(holdCard.InHold, Is.False);
            Assert.That(holdCard.HoldReady, Is.False);
            Assert.That(player.Hold.Card, Is.Null);
            Assert.That(sim.State.Table.Contains(holdCard), Is.True);
        }

        [Test]
        public void RivalActivator_SwapsFromRivalHand()
        {
            MatchSimulation sim = ReadyTable();
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            Card rivalHand = rival.Hand[0];
            Card playerHand = player.Hand[0];
            Card tableCard = sim.State.Table[0];

            Assert.That(UseSwap(sim, TeamId.Them, SeatId.RivalA), Is.True);
            sim.Apply(new ChooseItemTableCardCommand(tableCard.Id));
            Assert.That(HasIllegal(sim.Apply(new ChooseItemHandCardCommand(playerHand.Id))), Is.True);
            Assert.That(HasIllegal(sim.Apply(new ChooseItemHandCardCommand(rivalHand.Id))), Is.False);

            Assert.That(rival.Hand.Contains(tableCard), Is.True);
            Assert.That(sim.State.Table.Contains(rivalHand), Is.True);
            Assert.That(player.Hand.Contains(playerHand), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.False);
        }

        [Test]
        public void Cancel_DoesNotSpend()
        {
            MatchSimulation sim = ReadyTable();
            Assert.That(UseSwap(sim, TeamId.Us, SeatId.Player), Is.True);
            sim.Apply(new ChooseItemTableCardCommand(sim.State.Table[0].Id));
            Assert.That(HasIllegal(sim.Apply(new CancelItemTargetCommand())), Is.False);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        private static MatchSimulation ReadyTable()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Card tableCard = sim.State.GetSeat(SeatId.Partner).Hand[0];
            sim.State.GetSeat(SeatId.Partner).Hand.RemoveAt(0);
            sim.State.Table.Add(tableCard);
            return sim;
        }

        private static bool UseSwap(MatchSimulation sim, TeamId team, SeatId seat)
        {
            List<MatchEvent> events = sim.Apply(SwapUse(team, seat));
            return !HasIllegal(events) && sim.Items.IsAwaitingTableCard;
        }

        private static UseItemCommand SwapUse(TeamId team, SeatId seat)
        {
            return new UseItemCommand(
                team,
                0,
                ItemEffectKind.CardSwap,
                1,
                0,
                true,
                ItemCooldownKind.PorPartida,
                1,
                0,
                ItemEffectDurationUnit.Turns).WithActivatingSeat(seat);
        }

        private static bool HasIllegal(List<MatchEvent> events)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] != null && events[i].Kind == "IllegalCommand")
                    return true;
            }

            return false;
        }
    }
}
