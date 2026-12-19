using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Licor de durazno / HandRefresh: descarta la mano de quien activa,
    /// incluido el hold, y roba la misma cantidad. Un uso por partida.
    /// </summary>
    public sealed class ItemHandRefreshEffectTests
    {
        [Test]
        public void Use_KeepsHandCountAndSpendsOnce()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            int before = player.Hand.Count;
            Assert.That(before, Is.GreaterThan(0));

            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(player.Hand.Count, Is.EqualTo(before));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Us, SeatId.Player))), Is.True);
        }

        [Test]
        public void HoldCard_IsDiscardedAndHoldIsLost()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            Card holdCard = player.Hand[0];
            holdCard.InHold = true;
            holdCard.HoldReady = true;
            player.Hold.Card = holdCard;
            player.Hold.Used = true;

            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(player.Hold.Card, Is.Null);
            Assert.That(holdCard.InHold, Is.False);
            for (int i = 0; i < player.Hand.Count; i++)
                Assert.That(player.Hand[i].InHold, Is.False);
        }

        [Test]
        public void DiscardedCards_ReturnThroughTheDeck()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            List<System.Guid> before = HandIds(player);
            int deckBefore = sim.State.Deck.Count;

            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.Deck.Count, Is.EqualTo(deckBefore));

            for (int i = 0; i < before.Count; i++)
            {
                Assert.That(
                    ContainsId(player.Hand, before[i]) || ContainsId(sim.State.Deck, before[i]),
                    Is.True);
            }
        }

        [Test]
        public void RivalActivator_RefreshesRivalHandOnly()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            List<System.Guid> playerBefore = HandIds(player);
            int rivalCount = rival.Hand.Count;

            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Them, SeatId.RivalA))), Is.False);
            Assert.That(rival.Hand.Count, Is.EqualTo(rivalCount));
            Assert.That(HandIds(player), Is.EqualTo(playerBefore));
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void EmptyHand_DoesNotSpend()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState player = sim.State.GetSeat(SeatId.Player);
            player.Hand.Clear();

            Assert.That(HasIllegal(sim.Apply(RefreshUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        private static UseItemCommand RefreshUse(TeamId team, SeatId seat)
        {
            return new UseItemCommand(
                team,
                0,
                ItemEffectKind.HandRefresh,
                1,
                0,
                true,
                ItemCooldownKind.PorPartida,
                1,
                0,
                ItemEffectDurationUnit.Turns).WithActivatingSeat(seat);
        }

        private static List<System.Guid> HandIds(SeatState seat)
        {
            List<System.Guid> ids = new List<System.Guid>();
            for (int i = 0; i < seat.Hand.Count; i++)
                ids.Add(seat.Hand[i].Id);
            return ids;
        }

        private static bool ContainsId(List<Card> cards, System.Guid id)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && cards[i].Id == id) return true;
            }

            return false;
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
