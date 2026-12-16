using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ItemCooldownBoardTests
    {
        [Test]
        public void PorTurno_IsMatchUseBudget_NotPerTurnRecharge()
        {
            var board = new ItemCooldownBoard();
            Assert.That(ItemCooldownMath.IsMatchUseBudget(ItemCooldownKind.PorTurno), Is.True);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventTurnStarted, ItemCooldownKind.PorTurno),
                Is.False);

            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            // Turnos no recargan usos.
            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(0));

            // Sigue oscuro tras más turnos.
            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.False);

            board.ResetAll();
            Assert.That(board.IsAvailable("player", 0), Is.True);
        }

        [Test]
        public void PorTurno_CountOne_SingleUseWholeFight()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 1),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 1),
                Is.False);
        }

        [Test]
        public void PorMano_RechargesOnDeal()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorMano, 1),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 0), Is.True);
        }

        [Test]
        public void PlayerAndRival_IndependentSlots_SameRules()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorMano, 1),
                Is.True);
            Assert.That(
                board.TryBeginUse("rival", 0, true, ItemCooldownKind.PorMano, 1),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.IsAvailable("rival", 0), Is.False);

            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.IsAvailable("rival", 0), Is.True);
        }

        [Test]
        public void WithoutCooldownFlag_StaysUntilMatchReset()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 1, hasCooldown: false, ItemCooldownKind.PorMano, 9),
                Is.True);
            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 1), Is.False);
            board.TickMatchEvent(ItemCooldownMath.EventMatchEnded);
            // PorPartida still ticks MatchEnded for non-budget kinds.
            Assert.That(board.IsAvailable("player", 1), Is.True);
        }

        [Test]
        public void EventTicksKind_MapsUnits_ExceptPorTurno()
        {
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventDealOccurred, ItemCooldownKind.PorMano),
                Is.True);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventTurnStarted, ItemCooldownKind.PorTurno),
                Is.False);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventRoundEnded, ItemCooldownKind.PorRonda),
                Is.True);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventMatchEnded, ItemCooldownKind.PorPartida),
                Is.True);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventMatchEnded, ItemCooldownKind.PorRun),
                Is.True);
        }

        [Test]
        public void CooldownResumenSpanish_PorTurnoExplainsMatchBudget()
        {
            StringAssert.Contains(
                "toda la partida",
                ItemCooldownMath.CooldownResumenSpanish(ItemCooldownKind.PorTurno, 1));
            StringAssert.Contains(
                "no se recarga cada turno",
                ItemCooldownMath.CooldownResumenSpanish(ItemCooldownKind.PorTurno, 2));
        }
    }
}
