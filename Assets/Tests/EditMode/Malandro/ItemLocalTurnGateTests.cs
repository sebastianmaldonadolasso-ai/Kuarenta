using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Los ítems del equipo local solo se usan en el turno del jugador.
    /// </summary>
    public sealed class ItemLocalTurnGateTests
    {
        [Test]
        public void PlayerTurn_AllowsLocalTeamItem()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            sim.State.Hp[(int)TeamId.Us] = 30;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(34));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void PartnerTurn_RejectsLocalTeamItem_AndDoesNotSpend()
        {
            MatchSimulation sim = new MatchSimulation(11);
            AdvanceToSeat(sim, SeatId.Partner);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Partner));
            sim.State.Hp[(int)TeamId.Us] = 30;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(30));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void RivalTurns_RejectLocalTeamItem()
        {
            MatchSimulation sim = new MatchSimulation(11);
            AdvanceToSeat(sim, SeatId.RivalA);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            sim.State.Hp[(int)TeamId.Us] = 30;
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            AdvanceToSeat(sim, SeatId.RivalB);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalB));
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(30));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void NextPlayerTurn_AllowsLocalTeamItemAgain()
        {
            MatchSimulation sim = new MatchSimulation(11);
            AdvanceToSeat(sim, SeatId.Partner);
            sim.State.Hp[(int)TeamId.Us] = 30;
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);

            AdvanceToSeat(sim, SeatId.Player);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(34));
        }

        [Test]
        public void PartnerTurn_DoesNotBlockRivalTeamItem()
        {
            MatchSimulation sim = new MatchSimulation(11);
            AdvanceToSeat(sim, SeatId.Partner);
            sim.State.Hp[(int)TeamId.Them] = 30;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Them, SeatId.RivalA))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(34));
        }

        private static void AdvanceToSeat(MatchSimulation sim, SeatId target)
        {
            for (int guard = 0; guard < 24; guard++)
            {
                if (sim.State.CurrentSeat == target
                    && sim.State.Phase == MatchPhase.AwaitingPlay)
                    return;

                if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                {
                    sim.Apply(new ChooseCaptureCommand(0));
                    continue;
                }

                if (sim.State.Phase != MatchPhase.AwaitingPlay)
                    break;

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

        private static UseItemCommand RecoverUse(TeamId team, SeatId seat)
        {
            return new UseItemCommand(
                team,
                0,
                ItemEffectKind.HpRecover,
                1,
                0,
                true,
                ItemCooldownKind.PorRonda,
                1,
                0,
                ItemEffectDurationUnit.Turns,
                4).WithActivatingSeat(seat);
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
