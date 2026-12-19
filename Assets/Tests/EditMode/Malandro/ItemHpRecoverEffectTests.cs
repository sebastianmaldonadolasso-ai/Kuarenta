using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Guagua de pan rellena / HpRecover: el equipo que activa recupera HP.
    /// Los personajes no tienen vidas aparte. Un uso por ronda.
    /// </summary>
    public sealed class ItemHpRecoverEffectTests
    {
        [Test]
        public void Use_RecoversFourTeamHpAndSpends()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 30;
            int themBefore = sim.State.GetHp(TeamId.Them);

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(34));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themBefore));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void Use_CapsAtMaxHp()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 38;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(sim.State.MaxHp));
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(40));
        }

        [Test]
        public void FullHp_DoesNotSpend()
        {
            MatchSimulation sim = new MatchSimulation(11);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(sim.State.MaxHp));

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(sim.State.MaxHp));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void SecondUse_SameRound_IsBlocked()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 28;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(32));
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(32));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void NextHand_DoesNotRechargePorRonda()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 30;
            int round = sim.State.RoundNumber;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            EmptyHandsAndDeal(sim);
            Assert.That(sim.State.RoundNumber, Is.EqualTo(round));
            Assert.That(sim.State.HandIndex, Is.GreaterThan(0));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            int hpAfterHand = sim.State.GetHp(TeamId.Us);
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hpAfterHand));
        }

        [Test]
        public void RoundEnd_MakesItAvailableAgain()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 30;
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);

            FinishCurrentRound(sim);
            Assert.That(sim.State.RoundNumber, Is.GreaterThanOrEqualTo(2));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            AdvanceToPlayerTurn(sim);
            sim.State.Hp[(int)TeamId.Us] = 30;
            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(34));
        }

        [Test]
        public void RivalActivator_HealsThemOnly()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[(int)TeamId.Us] = 30;
            sim.State.Hp[(int)TeamId.Them] = 26;

            Assert.That(HasIllegal(sim.Apply(RecoverUse(TeamId.Them, SeatId.RivalA))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(30));
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(30));
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void KindAndHealClamp_StayInRange()
        {
            Assert.That(
                ItemEffectMath.ClampKind(ItemEffectKind.HpRecover),
                Is.EqualTo(ItemEffectKind.HpRecover));
            Assert.That(
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.HpRecover),
                Is.EqualTo("Recuperación HP"));
            Assert.That(ItemEffectMath.ClampHealHp(0), Is.EqualTo(1));
            Assert.That(ItemEffectMath.ClampHealHp(4), Is.EqualTo(4));
            Assert.That(ItemEffectMath.ClampHealHp(99), Is.EqualTo(40));
            StringAssert.Contains("+4 HP", ItemEffectMath.HpRecoverResumenSpanish(4));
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

        private static void EmptyHandsAndDeal(MatchSimulation sim)
        {
            int hand = sim.State.HandIndex;
            for (int guard = 0; guard < 40 && sim.State.HandIndex == hand && sim.State.RoundNumber == 1; guard++)
            {
                if (!PlayOneCard(sim)) break;
            }
        }

        private static void FinishCurrentRound(MatchSimulation sim)
        {
            int round = sim.State.RoundNumber;
            for (int guard = 0; guard < 200 && sim.State.RoundNumber == round; guard++)
            {
                if (!PlayOneCard(sim)) break;
            }
        }

        private static void AdvanceToPlayerTurn(MatchSimulation sim)
        {
            for (int guard = 0; guard < 24; guard++)
            {
                if (sim.State.CurrentSeat == SeatId.Player
                    && sim.State.Phase == MatchPhase.AwaitingPlay)
                    return;
                if (!PlayOneCard(sim)) return;
            }
        }

        private static bool PlayOneCard(MatchSimulation sim)
        {
            if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
            {
                sim.Apply(new ChooseCaptureCommand(0));
                return true;
            }

            if (sim.State.Phase != MatchPhase.AwaitingPlay) return false;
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

            if (play == null) return false;
            sim.Apply(new PlayCardCommand(seat, play.Id, 0));
            return true;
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
