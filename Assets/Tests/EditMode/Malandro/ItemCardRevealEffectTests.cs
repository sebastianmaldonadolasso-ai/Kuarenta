using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Licor / CardReveal: el uso pide asiento, la elección revela mano y hold
    /// durante la mano actual, y el siguiente reparto cierra el efecto.
    /// </summary>
    public sealed class ItemCardRevealEffectTests
    {
        [Test]
        public void Use_DoesNotSpendUntilSeatChosen()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(UseReveal(sim), Is.True);
            Assert.That(sim.Items.IsAwaitingTarget, Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            SeatId revealed;
            Assert.That(sim.Items.TryGetRevealedSeat(out revealed), Is.False);
        }

        [Test]
        public void ChoosePartner_RevealsHandIncludingHold_ForRestOfHand()
        {
            MatchSimulation sim = new MatchSimulation(11);
            SeatState partner = sim.State.GetSeat(SeatId.Partner);
            Assert.That(partner.Hand.Count, Is.GreaterThan(0));
            partner.Hand[0].InHold = true;

            Assert.That(UseReveal(sim), Is.True);
            List<MatchEvent> chosen = sim.Apply(new ChooseItemTargetCommand(SeatId.Partner));
            Assert.That(HasIllegal(chosen), Is.False);

            SeatId revealed;
            Assert.That(sim.Items.TryGetRevealedSeat(out revealed), Is.True);
            Assert.AreEqual(SeatId.Partner, revealed);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(partner.Hand[0].InHold, Is.True);
            Assert.That(partner.Hand.Count, Is.GreaterThan(0));
        }

        [Test]
        public void ChoosePlayer_IsRejected()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(UseReveal(sim), Is.True);
            List<MatchEvent> chosen = sim.Apply(new ChooseItemTargetCommand(SeatId.Player));
            Assert.That(HasIllegal(chosen), Is.True);
            Assert.That(sim.Items.IsAwaitingTarget, Is.True);
        }

        [Test]
        public void NextDeal_EndsOneHandReveal()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(UseReveal(sim), Is.True);
            sim.Apply(new ChooseItemTargetCommand(SeatId.RivalA));

            SeatId revealed;
            Assert.That(sim.Items.TryGetRevealedSeat(out revealed), Is.True);

            EmptyHandsAndDeal(sim);
            Assert.That(sim.Items.TryGetRevealedSeat(out revealed), Is.False);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
        }

        private static bool UseReveal(MatchSimulation sim)
        {
            List<MatchEvent> events = sim.Apply(
                new UseItemCommand(
                    TeamId.Us,
                    0,
                    ItemEffectKind.CardReveal,
                    1,
                    0,
                    true,
                    ItemCooldownKind.PorPartida,
                    1,
                    0,
                    ItemEffectDurationUnit.Hands));
            return !HasIllegal(events) && sim.Items.IsAwaitingTarget;
        }

        private static void EmptyHandsAndDeal(MatchSimulation sim)
        {
            for (int guard = 0; guard < 40 && sim.State.HandIndex == 0; guard++)
            {
                if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                {
                    sim.Apply(new ChooseCaptureCommand(0));
                    continue;
                }

                if (sim.State.Phase != MatchPhase.AwaitingPlay) break;
                SeatId seat = sim.State.CurrentSeat;
                SeatState st = sim.State.GetSeat(seat);
                Card play = null;
                for (int i = 0; i < st.Hand.Count; i++)
                {
                    if (st.Hand[i] != null && !st.Hand[i].InHold)
                    {
                        play = st.Hand[i];
                        break;
                    }
                }

                if (play == null) break;
                sim.Apply(new PlayCardCommand(seat, play.Id, 0));
            }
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
