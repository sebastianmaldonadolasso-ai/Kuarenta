using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SeatSuperCaidaTests
    {
        [Test]
        public void NewMatch_DefaultSuperCaida_OnPlayerAndRivalA()
        {
            MatchSimulation sim = new MatchSimulation(7);
            Assert.That(sim.State.GetSeat(SeatId.Player).SuperCaida, Is.True);
            Assert.That(sim.State.GetSeat(SeatId.RivalA).SuperCaida, Is.True);
            Assert.That(sim.State.GetSeat(SeatId.Partner).SuperCaida, Is.False);
            Assert.That(sim.State.GetSeat(SeatId.RivalB).SuperCaida, Is.False);
        }

        [Test]
        public void ApplySeatLoadout_OverridesSuperCaidaAndName()
        {
            MatchSimulation sim = new MatchSimulation(8);
            sim.ApplySeatLoadout(SeatId.Partner, "Tio", true);
            sim.ApplySeatLoadout(SeatId.Player, "Dante", false);

            Assert.That(sim.State.GetSeat(SeatId.Partner).DisplayName, Is.EqualTo("Tio"));
            Assert.That(sim.State.GetSeat(SeatId.Partner).SuperCaida, Is.True);
            Assert.That(sim.State.GetSeat(SeatId.Player).SuperCaida, Is.False);

            FillCarton(sim, TeamId.Us, 25);
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.CurrentSeat = SeatId.Partner;
            Assert.That(sim.CanUseCartonPower(SeatId.Partner), Is.True);

            sim.State.CurrentSeat = SeatId.Player;
            Assert.That(sim.CanUseCartonPower(SeatId.Player), Is.False);
        }

        [Test]
        public void CanUse_UsesExplicitSuperCaidaFlag()
        {
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.Partner, SeatId.Partner, 20, true),
                Is.True);
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.Player, SeatId.Player, 20, false),
                Is.False);
        }

        [Test]
        public void AiShouldUseNow_AnySeatWhenCanUse()
        {
            Assert.That(CartonPowerMath.AiShouldUseNow(true, true), Is.True);
            Assert.That(CartonPowerMath.AiShouldUseNow(true, false), Is.False);
            Assert.That(CartonPowerMath.AiShouldUseNow(false, true), Is.False);
        }

        private static void FillCarton(MatchSimulation sim, TeamId team, int count)
        {
            List<Card> carton = sim.State.GetCarton(team);
            carton.Clear();
            for (int i = 0; i < count; i++)
                carton.Add(new Card(Suit.S, 1 + (i % 13)));
        }
    }
}
