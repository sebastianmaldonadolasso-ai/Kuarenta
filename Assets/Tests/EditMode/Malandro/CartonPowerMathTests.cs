using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CartonPowerMathTests
    {
        [Test]
        public void CartonPower_ReleasesInputBeforeRedrawingTheHand()
        {
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            int start = view.IndexOf("private void CompleteCartonPowerDamage()", System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            int release = view.IndexOf("SetResolving(false", start, System.StringComparison.Ordinal);
            int redraw = view.IndexOf("RefreshUI();", start, System.StringComparison.Ordinal);
            Assert.That(release, Is.GreaterThan(start).And.LessThan(redraw));
        }

        [Test]
        public void Damage_IsCardsMinusFourteen_FromTwentyToForty()
        {
            Assert.That(CartonPowerMath.DamageFromCards(19), Is.EqualTo(0));
            Assert.That(CartonPowerMath.DamageFromCards(20), Is.EqualTo(6));
            Assert.That(CartonPowerMath.DamageFromCards(21), Is.EqualTo(7));
            Assert.That(CartonPowerMath.DamageFromCards(22), Is.EqualTo(8));
            Assert.That(CartonPowerMath.DamageFromCards(40), Is.EqualTo(26));
            Assert.That(CartonPowerMath.DamageFromCards(50), Is.EqualTo(26));
            Assert.That(CaptureRules.DamageFromCarton(21), Is.EqualTo(7));
        }

        [Test]
        public void Fill01_AndThreshold()
        {
            Assert.That(CartonPowerMath.Fill01(0), Is.EqualTo(0f));
            Assert.That(CartonPowerMath.Fill01(20), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(CartonPowerMath.Fill01(40), Is.EqualTo(1f));
            Assert.That(CartonPowerMath.MeetsUseThreshold(19), Is.False);
            Assert.That(CartonPowerMath.MeetsUseThreshold(20), Is.True);
        }

        [Test]
        public void FillUsesReadyColor_OnlyAtOrAboveThreshold()
        {
            // Fondo blanco fijo; el relleno pasa a rojo solo ≥ 20.
            Assert.That(CartonPowerMath.FillUsesReadyColor(0, 20), Is.False);
            Assert.That(CartonPowerMath.FillUsesReadyColor(19, 20), Is.False);
            Assert.That(CartonPowerMath.FillUsesReadyColor(20, 20), Is.True);
            Assert.That(CartonPowerMath.FillUsesReadyColor(40, 20), Is.True);
        }

        [Test]
        public void FillAnchorX_LeftToRight_And_RightToLeft()
        {
            float minX, maxX;
            CartonPowerMath.FillAnchorX(0f, false, out minX, out maxX);
            Assert.That(minX, Is.EqualTo(0f));
            Assert.That(maxX, Is.EqualTo(0f));

            CartonPowerMath.FillAnchorX(0.5f, false, out minX, out maxX);
            Assert.That(minX, Is.EqualTo(0f));
            Assert.That(maxX, Is.EqualTo(0.5f).Within(0.0001f));

            CartonPowerMath.FillAnchorX(0.5f, true, out minX, out maxX);
            Assert.That(minX, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(maxX, Is.EqualTo(1f));

            CartonPowerMath.FillAnchorX(0f, true, out minX, out maxX);
            Assert.That(minX, Is.EqualTo(1f));
            Assert.That(maxX, Is.EqualTo(1f));

            Assert.That(CartonPowerMath.FillOriginHorizontal(false), Is.EqualTo(0));
            Assert.That(CartonPowerMath.FillOriginHorizontal(true), Is.EqualTo(1));
        }

        [Test]
        public void SeatMayActivate_OnlyPlayerAndRivalA()
        {
            Assert.That(CartonPowerMath.SeatMayActivate(SeatId.Player), Is.True);
            Assert.That(CartonPowerMath.SeatMayActivate(SeatId.RivalA), Is.True);
            Assert.That(CartonPowerMath.SeatMayActivate(SeatId.Partner), Is.False);
            Assert.That(CartonPowerMath.SeatMayActivate(SeatId.RivalB), Is.False);
        }

        [Test]
        public void CanUse_RequiresOwnTurnAndThreshold()
        {
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.Player, SeatId.Player, 20),
                Is.True);
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.RivalA, SeatId.Player, 20),
                Is.False);
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.Partner, SeatId.Partner, 40),
                Is.False);
            Assert.That(
                CartonPowerMath.CanUse(MatchPhase.AwaitingPlay, false, SeatId.Player, SeatId.Player, 19),
                Is.False);
        }

        [Test]
        public void AiShouldUseNow_OnlyRivalAWhenEnabled()
        {
            Assert.That(CartonPowerMath.AiShouldUseNow(true, SeatId.RivalA, true), Is.True);
            Assert.That(CartonPowerMath.AiShouldUseNow(false, SeatId.RivalA, true), Is.False);
            Assert.That(CartonPowerMath.AiShouldUseNow(true, SeatId.RivalB, true), Is.False);
            Assert.That(CartonPowerMath.AiShouldUseNow(true, SeatId.Partner, true), Is.False);
        }

        [Test]
        public void Simulation_UseConsumesCartonAndDamages_DoesNotAdvanceTurn()
        {
            MatchSimulation sim = new MatchSimulation(1);
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            FillCarton(sim, TeamId.Us, 22);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            SeatId seatBefore = sim.State.CurrentSeat;

            Assert.That(sim.CanUseCartonPower(SeatId.Player), Is.True);
            Assert.That(sim.CanUseCartonPower(SeatId.Partner), Is.False);

            List<MatchEvent> ev = sim.Apply(new UseCartonPowerCommand(SeatId.Player));
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(0));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hpBefore - 8));
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(seatBefore));
            Assert.That(sim.State.Phase, Is.EqualTo(MatchPhase.AwaitingPlay));
            Assert.That(HasKind(ev, "CartonPowerUsed"), Is.True);
            Assert.That(HasKind(ev, "DamageDealt"), Is.True);
        }

        [Test]
        public void Simulation_RivalACanUse_RivalBAndPartnerCannot()
        {
            MatchSimulation sim = new MatchSimulation(2);
            FillCarton(sim, TeamId.Them, 25);
            sim.State.Phase = MatchPhase.AwaitingPlay;

            sim.State.CurrentSeat = SeatId.RivalA;
            Assert.That(sim.CanUseCartonPower(SeatId.RivalA), Is.True);

            sim.State.CurrentSeat = SeatId.RivalB;
            Assert.That(sim.CanUseCartonPower(SeatId.RivalB), Is.False);

            FillCarton(sim, TeamId.Us, 25);
            sim.State.CurrentSeat = SeatId.Partner;
            Assert.That(sim.CanUseCartonPower(SeatId.Partner), Is.False);
        }

        [Test]
        public void EndRound_NoLongerAppliesCartonDamageOrClearsPile()
        {
            MatchSimulation sim = new MatchSimulation(3);
            FillCarton(sim, TeamId.Us, 30);
            FillCarton(sim, TeamId.Them, 22);
            int hpUs = sim.State.GetHp(TeamId.Us);
            int hpThem = sim.State.GetHp(TeamId.Them);

            // Vaciar manos y mazo para forzar EndRound vía FinishResolvedPlay path.
            for (int i = 0; i < sim.State.Seats.Length; i++)
                sim.State.Seats[i].Hand.Clear();
            sim.State.Deck.Clear();
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.CurrentSeat = SeatId.Player;
            // Jugar nada: forzar EndRound con reflexión no; usar Apply de carta ilegal.
            // Llamar StartNewMatch no. Mejor: dejar una carta y jugar a mesa sin captura
            // hasta vaciar — más simple invocar vía capturar hasta vaciar manos.
            // Acceso: EndRound es private. Vaciar y avanzar con un play dummy.
            Card c = new Card(Suit.S, 7);
            sim.State.GetSeat(SeatId.Player).Hand.Add(c);
            sim.Apply(new PlayCardCommand(SeatId.Player, c.Id));

            // Tras fin de mano sin mazo → nueva ronda; cartón debe persistir y HP intacto por cartón.
            Assert.That(sim.State.GetCarton(TeamId.Us).Count, Is.EqualTo(30));
            Assert.That(sim.State.GetCarton(TeamId.Them).Count, Is.EqualTo(22));
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hpUs));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hpThem));
            Assert.That(sim.State.RoundNumber, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void EasyAi_RivalAReturnsPowerWhenReady()
        {
            MatchSimulation sim = new MatchSimulation(4);
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            FillCarton(sim, TeamId.Them, 20);
            // Asegurar mano no vacía
            if (sim.State.GetSeat(SeatId.RivalA).Hand.Count == 0)
                sim.State.GetSeat(SeatId.RivalA).Hand.Add(new Card(Suit.H, 2));

            MatchCommand cmd = EasyAiAgent.Decide(sim, SeatId.RivalA, new System.Random(1), true);
            Assert.That(cmd, Is.InstanceOf<UseCartonPowerCommand>());

            MatchCommand disabled = EasyAiAgent.Decide(sim, SeatId.RivalA, new System.Random(1), false);
            Assert.That(disabled, Is.Not.InstanceOf<UseCartonPowerCommand>());
        }

        private static void FillCarton(MatchSimulation sim, TeamId team, int count)
        {
            List<Card> carton = sim.State.GetCarton(team);
            carton.Clear();
            for (int i = 0; i < count; i++)
                carton.Add(new Card(Suit.C, (i % 13) + 1));
        }

        private static bool HasKind(List<MatchEvent> events, string kind)
        {
            for (int i = 0; i < events.Count; i++)
                if (events[i].Kind == kind) return true;
            return false;
        }
    }
}
