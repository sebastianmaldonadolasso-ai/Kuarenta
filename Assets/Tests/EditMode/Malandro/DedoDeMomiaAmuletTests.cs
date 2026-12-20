using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Dedo de Momia: la primera caída de cada ronda contra el portador
    /// no hace daño de caída. La limpia de esa jugada sí daña.
    /// </summary>
    public sealed class DedoDeMomiaAmuletTests
    {
        [Test]
        public void FirstIncomingCaida_DealsNoKnockdownDamage()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayIncomingKnockdown(sim, rank: 5, leaveCard: true);
            Assert.AreEqual(hpBefore, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void SecondIncomingCaida_StillDamages()
        {
            MatchSimulation sim = EquippedUs();
            PlayIncomingKnockdown(sim, rank: 5, leaveCard: true);
            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayIncomingKnockdown(sim, rank: 6, leaveCard: true);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void NextRound_BlocksTheFirstIncomingCaidaAgain()
        {
            MatchSimulation sim = EquippedUs();
            PlayIncomingKnockdown(sim, rank: 5, leaveCard: true);
            PlayIncomingKnockdown(sim, rank: 6, leaveCard: true);
            int round = sim.State.RoundNumber;
            PlayUntilNextRound(sim, round);
            Assert.AreEqual(round + 1, sim.State.RoundNumber);

            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayIncomingKnockdown(sim, rank: 4, leaveCard: true);
            Assert.AreEqual(hpBefore, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void BlockedCaida_StillTakesLimpiaDamage()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayIncomingKnockdown(sim, rank: 5, leaveCard: false);
            Assert.AreEqual(hpBefore - CaptureRules.LimpiaDamage, sim.State.GetHp(TeamId.Us));
        }

        private static MatchSimulation EquippedUs()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetFirstIncomingKnockdownBlock(TeamId.Us, true);
            return sim;
        }

        private static void PlayIncomingKnockdown(MatchSimulation sim, int rank, bool leaveCard)
        {
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card last = new Card(Suit.D, rank);
            sim.State.Table.Add(last);
            if (leaveCard)
                sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;
            Card played = Give(sim, SeatId.RivalA, Suit.C, rank);
            sim.Apply(new PlayCardCommand(SeatId.RivalA, played.Id));
        }

        private static void PlayUntilNextRound(MatchSimulation sim, int round)
        {
            int guard = 0;
            while (sim.State.RoundNumber == round && !sim.State.MatchOver && guard < 200)
            {
                guard++;
                if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                {
                    sim.Apply(new ChooseCaptureCommand(0));
                    continue;
                }

                SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
                if (seat.Hand.Count == 0)
                {
                    sim.Apply(new PlayCardCommand(seat.Id, System.Guid.Empty));
                    continue;
                }

                sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id));
            }

            Assert.That(sim.State.MatchOver, Is.False);
            Assert.That(guard, Is.LessThan(200));
        }

        private static MatchSimulation FreshPlaySeat()
        {
            MatchSimulation sim = new MatchSimulation(11);
            for (int i = 0; i < sim.State.Seats.Length; i++)
            {
                SeatState seat = sim.State.GetSeat(sim.State.Seats[i].Id);
                seat.Hand.Clear();
                seat.Hold = new HoldState();
            }

            Give(sim, SeatId.RivalA, Suit.S, 1);
            Give(sim, SeatId.Partner, Suit.H, 1);
            Give(sim, SeatId.RivalB, Suit.D, 1);
            Give(sim, SeatId.Player, Suit.H, 2);

            sim.State.Table.Clear();
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            sim.State.PendingPlayedCard = null;
            sim.State.PendingOptions.Clear();
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.MatchOver = false;
            sim.State.Result = MatchResult.None;
            sim.State.Hp[0] = 40;
            sim.State.Hp[1] = 40;
            return sim;
        }

        private static Card Give(MatchSimulation sim, SeatId seatId, Suit suit, int rank)
        {
            Card card = new Card(suit, rank);
            sim.State.GetSeat(seatId).Hand.Add(card);
            return card;
        }
    }
}
