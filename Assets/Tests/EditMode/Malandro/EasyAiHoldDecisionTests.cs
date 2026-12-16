using System;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Evidencia: PlaceHold de IA no depende de DisplayName / InferActingSeat/Team.
    /// Brigada B12 vs Borbotones solo cambian SuperCaída vía ApplySeatLoadout.
    /// </summary>
    public sealed class EasyAiHoldDecisionTests
    {
        [Test]
        public void HoldMath_IgnoresDisplayNameAndSuperCaida()
        {
            Assert.That(EasyAiHoldMath.MayAttemptHold(false, false, 2), Is.True);
            Assert.That(EasyAiHoldMath.MayAttemptHold(true, false, 5), Is.False);
            Assert.That(EasyAiHoldMath.MayAttemptHold(false, true, 5), Is.False);
            Assert.That(EasyAiHoldMath.MayAttemptHold(false, false, 1), Is.False);
            Assert.That(EasyAiHoldMath.AcceptHoldRoll(0.0), Is.True);
            Assert.That(EasyAiHoldMath.AcceptHoldRoll(0.179), Is.True);
            Assert.That(EasyAiHoldMath.AcceptHoldRoll(0.18), Is.False);
            Assert.That(EasyAiHoldMath.CardIsHoldCandidate(0), Is.True);
            Assert.That(EasyAiHoldMath.CardIsHoldCandidate(1), Is.False);
            Assert.That(EasyAiHoldMath.CardIsHoldCandidate(1, alwaysHold: true), Is.True);
            Assert.That(EasyAiHoldMath.ShouldAttemptHold(true, 0.99, alwaysHold: false), Is.False);
            Assert.That(EasyAiHoldMath.ShouldAttemptHold(true, 0.99, alwaysHold: true), Is.True);
            Assert.That(EasyAiHoldMath.ShouldAttemptHold(false, 0.0, alwaysHold: true), Is.False,
                "alwaysHold no fuerza si MayAttemptHold=false (Used / hold activo / mano≤1)");
        }

        [Test]
        public void CanPlaceHold_UnaffectedByCharacterDisplayName()
        {
            MatchSimulation sim = FreshAiSeat(SeatId.RivalA);
            SeatState seat = sim.State.GetSeat(SeatId.RivalA);
            Card a = seat.Hand[0];
            Card b = seat.Hand[1];

            seat.DisplayName = "Tio borracho";
            Assert.That(sim.CanPlaceHold(SeatId.RivalA, a.Id), Is.True);

            seat.DisplayName = "Rival A";
            Assert.That(sim.CanPlaceHold(SeatId.RivalA, b.Id), Is.True);

            // InferActing* no participa en CanPlaceHold (solo FX post-CardPlayed).
            Assert.That(
                MatchKnockdownSeatMath.InferActingTeamFromEvents(
                    new[] { "Tio borracho juega 1O." },
                    "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(TeamId.Them));
        }

        [Test]
        public void AiDecide_PlacesHold_WithBrigadaB12Loadout_WhenRollAccepts()
        {
            // RivalTeam Brigada: SeatA Tío SuperCaída=false, SeatB Lombriz=false.
            MatchSimulation sim = FreshAiSeat(SeatId.RivalA);
            ApplyBrigadaLoadout(sim);
            sim.State.Table.Clear(); // todas las cartas sin captura → candidatas a hold

            MatchCommand cmd = EasyAiAgent.Decide(
                sim, SeatId.RivalA, new Random(1), rivalAAutoCartonPower: true, holdRollOverride: 0.05);
            Assert.That(cmd, Is.InstanceOf<PlaceHoldCommand>(),
                "Con roll 0.05 y mesa vacía, RivalA (Tío/Brigada) debe PlaceHold");
            PlaceHoldCommand hold = (PlaceHoldCommand)cmd;
            Assert.That(hold.Seat, Is.EqualTo(SeatId.RivalA));

            sim.Apply(hold);
            Assert.That(sim.State.GetSeat(SeatId.RivalA).Hold.Card, Is.Not.Null);
            Assert.That(sim.State.GetSeat(SeatId.RivalA).Hold.Used, Is.True);
        }

        [Test]
        public void AiDecide_PlacesHold_WithBorbotonesPartnerLoadout_WhenRollAccepts()
        {
            // PlayerTeam Borbotones: Partner = Perro SuperCaída=true (no bloquea hold).
            MatchSimulation sim = FreshAiSeat(SeatId.Partner);
            ApplyBorbotonesLoadout(sim);
            sim.State.Table.Clear();

            MatchCommand cmd = EasyAiAgent.Decide(
                sim, SeatId.Partner, new Random(1), rivalAAutoCartonPower: true, holdRollOverride: 0.05);
            Assert.That(cmd, Is.InstanceOf<PlaceHoldCommand>(),
                "Con roll 0.05 y mesa vacía, Partner (Perro/Borbotones) debe PlaceHold");
            PlaceHoldCommand hold = (PlaceHoldCommand)cmd;
            Assert.That(hold.Seat, Is.EqualTo(SeatId.Partner));

            sim.Apply(hold);
            Assert.That(sim.State.GetSeat(SeatId.Partner).Hold.Card, Is.Not.Null);
        }

        [Test]
        public void AiDecide_SkipsHold_WhenRollRejects_EvenWithBrigadaLoadout()
        {
            MatchSimulation sim = FreshAiSeat(SeatId.RivalA);
            ApplyBrigadaLoadout(sim);
            sim.State.Table.Clear();

            MatchCommand cmd = EasyAiAgent.Decide(
                sim, SeatId.RivalA, new Random(1), rivalAAutoCartonPower: true, holdRollOverride: 0.5);
            Assert.That(cmd, Is.Not.InstanceOf<PlaceHoldCommand>(),
                "Roll 0.5 >= 0.18 → no hold; evidencia de que el gate es el roll, no el equipo");
            Assert.That(cmd, Is.InstanceOf<PlayCardCommand>());
        }

        [Test]
        public void AiDecide_CartonPowerBeforeHold_OnlyWhenSuperCaidaAndThreshold()
        {
            // Evidencia del único acoplamiento cast→IA: SuperCaída + cartón ≥20 antes del hold.
            MatchSimulation sim = FreshAiSeat(SeatId.RivalA);
            ApplyBrigadaLoadout(sim); // Tío SuperCaída=false
            for (int i = 0; i < 20; i++)
                sim.State.GetCarton(TeamId.Them).Add(new Card(Suit.S, 1));
            sim.State.Table.Clear();

            MatchCommand withBrigada = EasyAiAgent.Decide(
                sim, SeatId.RivalA, new Random(1), true, holdRollOverride: 0.05);
            Assert.That(withBrigada, Is.InstanceOf<PlaceHoldCommand>(),
                "Tío SuperCaída=false → no poder de cartón; hold sigue disponible");

            // Mismo asiento con SuperCaída default (como PCerdos vacío dejaba RivalA).
            sim.ApplySeatLoadout(SeatId.RivalA, "Rival A", superCaida: true);
            MatchCommand withDefaultSuper = EasyAiAgent.Decide(
                sim, SeatId.RivalA, new Random(1), true, holdRollOverride: 0.05);
            Assert.That(withDefaultSuper, Is.InstanceOf<UseCartonPowerCommand>(),
                "SuperCaída=true + 20 cartón → poder ANTES del hold (único cambio por equipo vacío vs Brigada)");
        }

        [Test]
        public void AiDecide_AlwaysHold_PlacesHoldEvenWhenRollRejects()
        {
            MatchSimulation sim = FreshAiSeat(SeatId.Partner);
            sim.State.Table.Clear();

            MatchCommand withoutFlag = EasyAiAgent.Decide(
                sim, SeatId.Partner, new Random(1), true, holdRollOverride: 0.5, aiAlwaysHold: false);
            Assert.That(withoutFlag, Is.InstanceOf<PlayCardCommand>(),
                "Sin flag, roll 0.5 no hace hold");

            MatchCommand withFlag = EasyAiAgent.Decide(
                sim, SeatId.Partner, new Random(1), true, holdRollOverride: 0.5, aiAlwaysHold: true);
            Assert.That(withFlag, Is.InstanceOf<PlaceHoldCommand>(),
                "Con AiAlwaysHold, roll alto no importa: HOLD si MayAttemptHold");
        }

        [Test]
        public void AiDecide_AlwaysHold_SkipsWhenAlreadyUsedThisRound()
        {
            MatchSimulation sim = FreshAiSeat(SeatId.RivalB);
            sim.State.Table.Clear();

            MatchCommand first = EasyAiAgent.Decide(
                sim, SeatId.RivalB, new Random(2), true, holdRollOverride: 0.99, aiAlwaysHold: true);
            Assert.That(first, Is.InstanceOf<PlaceHoldCommand>());
            sim.Apply(first);
            Assert.That(sim.State.GetSeat(SeatId.RivalB).Hold.Used, Is.True);

            // Tras PlaceHold el turno suele avanzar; forzar mismo asiento AI para el 2º Decide.
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.CurrentSeat = SeatId.RivalB;

            MatchCommand second = EasyAiAgent.Decide(
                sim, SeatId.RivalB, new Random(2), true, holdRollOverride: 0.0, aiAlwaysHold: true);
            Assert.That(second, Is.Not.InstanceOf<PlaceHoldCommand>(),
                "Hold.Used=true → no segundo HOLD aunque alwaysHold y roll 0");
            Assert.That(second, Is.InstanceOf<PlayCardCommand>());
        }

        [Test]
        public void AiDecide_AlwaysHold_DoesNotAffectHumanPlayerController()
        {
            MatchSimulation sim = FreshAiSeat(SeatId.Player);
            sim.State.GetSeat(SeatId.Player).Controller = ControllerKind.Human;
            sim.State.Table.Clear();

            MatchCommand cmd = EasyAiAgent.Decide(
                sim, SeatId.Player, new Random(1), true, holdRollOverride: 0.0, aiAlwaysHold: true);
            Assert.That(cmd, Is.Null, "Decide solo actúa en ControllerKind.Ai; el jugador humano no se fuerza");
        }

        private static MatchSimulation FreshAiSeat(SeatId seatId)
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.CurrentSeat = seatId;
            SeatState seat = sim.State.GetSeat(seatId);
            seat.Controller = ControllerKind.Ai;
            seat.Hand.Clear();
            seat.Hold = new HoldState();
            seat.Hand.Add(new Card(Suit.S, 1));
            seat.Hand.Add(new Card(Suit.H, 2));
            seat.Hand.Add(new Card(Suit.D, 3));
            return sim;
        }

        private static void ApplyBrigadaLoadout(MatchSimulation sim)
        {
            // Mirror Brigada B12: Tío A / Lombriz B (SuperCaída false en ambos assets).
            sim.ApplySeatLoadout(SeatId.RivalA, "Tio borracho", superCaida: false);
            sim.ApplySeatLoadout(SeatId.RivalB, "Lombriz", superCaida: false);
        }

        private static void ApplyBorbotonesLoadout(MatchSimulation sim)
        {
            // Mirror Los Borbotones: Dante A / Perro B.
            sim.ApplySeatLoadout(SeatId.Player, "Dante", superCaida: true);
            sim.ApplySeatLoadout(SeatId.Partner, "Perro", superCaida: true);
        }
    }
}
