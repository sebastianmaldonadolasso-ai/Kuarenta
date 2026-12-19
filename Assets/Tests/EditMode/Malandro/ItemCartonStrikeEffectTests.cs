using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Canica / CartonStrike: gasta cartas del cartón del equipo activador
    /// y daña al rival. Cooldown por mano.
    /// </summary>
    public sealed class ItemCartonStrikeEffectTests
    {
        [Test]
        public void Use_SpendsFiveCartonCardsAndDealsThree()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 6);
            FillCarton(sim, TeamId.Them, 2);
            int usHp = sim.State.GetHp(TeamId.Us);
            int themHp = sim.State.GetHp(TeamId.Them);

            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(1));
            Assert.That(sim.State.GetCarton(TeamId.Them).Count, Is.EqualTo(2));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp - 3));
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(usHp));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void FewerThanFive_DoesNotActivateOrSpend()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 4);
            int themHp = sim.State.GetHp(TeamId.Them);

            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(4));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void SecondUse_SameHand_IsBlocked()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 10);
            int themHp = sim.State.GetHp(TeamId.Them);

            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.False);
            FillCarton(sim, TeamId.Us, 5);
            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(10));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp - 3));
        }

        [Test]
        public void NextHand_MakesItAvailableAgain()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 10);
            int hand = sim.State.HandIndex;

            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);

            EmptyHandsAndDeal(sim, hand);
            Assert.That(sim.State.HandIndex, Is.GreaterThan(hand));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            sim.State.GetCarton(TeamId.Us).Clear();
            FillCarton(sim, TeamId.Us, 5);
            int themHp = sim.State.GetHp(TeamId.Them);
            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(0));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp - 3));
        }

        [Test]
        public void RivalActivator_SpendsThemCartonAndDamagesUsOnly()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 3);
            FillCarton(sim, TeamId.Them, 5);
            int usHp = sim.State.GetHp(TeamId.Us);
            int themHp = sim.State.GetHp(TeamId.Them);

            Assert.That(HasIllegal(sim.Apply(StrikeUse(TeamId.Them, SeatId.RivalA))), Is.False);
            Assert.That(sim.State.GetCarton(TeamId.Them).Count, Is.EqualTo(0));
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(3));
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(usHp - 3));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp));
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void EditableCounts_UseCommandValues()
        {
            MatchSimulation sim = new MatchSimulation(11);
            FillCarton(sim, TeamId.Us, 3);
            int themHp = sim.State.GetHp(TeamId.Them);

            Assert.That(
                HasIllegal(sim.Apply(StrikeUse(TeamId.Us, SeatId.Player, 2, 7))),
                Is.False);
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(1));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(themHp - 7));
        }

        [Test]
        public void KindAndClamps_StayInRange()
        {
            Assert.That(
                ItemEffectMath.ClampKind(ItemEffectKind.CartonStrike),
                Is.EqualTo(ItemEffectKind.CartonStrike));
            Assert.That(
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CartonStrike),
                Is.EqualTo("Cartón y daño"));
            Assert.That(ItemEffectMath.ClampCartonCardsRequired(0), Is.EqualTo(1));
            Assert.That(ItemEffectMath.ClampCartonCardsRequired(5), Is.EqualTo(5));
            Assert.That(ItemEffectMath.ClampCartonStrikeDamage(-2), Is.EqualTo(0));
            Assert.That(ItemEffectMath.ClampCartonStrikeDamage(3), Is.EqualTo(3));
            StringAssert.Contains("5 cartas", ItemEffectMath.CartonStrikeResumenSpanish(5, 3));
            StringAssert.Contains("3 HP", ItemEffectMath.CartonStrikeResumenSpanish(5, 3));
        }

        private static UseItemCommand StrikeUse(
            TeamId team,
            SeatId seat,
            int cardsRequired = 5,
            int damage = 3)
        {
            return new UseItemCommand(
                team,
                0,
                ItemEffectKind.CartonStrike,
                1,
                0,
                true,
                ItemCooldownKind.PorMano,
                1,
                0,
                ItemEffectDurationUnit.Turns,
                ItemEffectMath.DefaultHealHp,
                cardsRequired,
                damage).WithActivatingSeat(seat);
        }

        private static void FillCarton(MatchSimulation sim, TeamId team, int count)
        {
            List<Card> carton = sim.State.GetCarton(team);
            for (int i = 0; i < count; i++)
                carton.Add(new Card(Suit.S, 1 + (i % 7)));
        }

        private static void EmptyHandsAndDeal(MatchSimulation sim, int hand)
        {
            for (int guard = 0; guard < 40 && sim.State.HandIndex == hand; guard++)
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
