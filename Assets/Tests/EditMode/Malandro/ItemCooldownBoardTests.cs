using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ItemCooldownBoardTests
    {
        [Test]
        public void PorTurno_CountTwo_WaitsTwoOwnerTurns()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(2));

            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.False);

            board.TickPorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            board.TickPorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(0));

            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
        }

        [Test]
        public void PorTurno_CountOne_ReturnsAfterOneOwnerTurn()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 1),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            board.TickPorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.True);
        }

        [Test]
        public void PorPartida_CountTwo_AllowsTwoUsesThenStops()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorPartida, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorPartida, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(0));
        }

        [Test]
        public void SeatTicksPorTurno_PlayerNotPartner()
        {
            Assert.That(ItemCooldownMath.SeatTicksPorTurnoForUsTeam(SeatId.Player), Is.True);
            Assert.That(ItemCooldownMath.SeatTicksPorTurnoForUsTeam(SeatId.Partner), Is.False);
            Assert.That(ItemCooldownMath.SeatTicksPorTurnoForThemTeam(SeatId.RivalA), Is.True);
            Assert.That(ItemCooldownMath.SeatTicksPorTurnoForThemTeam(SeatId.Player), Is.False);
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

            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.IsAvailable("rival", 0), Is.True);
        }

        [Test]
        public void EventTicksKind_PorTurnoNeverViaGenericTick()
        {
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventTurnStarted, ItemCooldownKind.PorTurno),
                Is.False);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventDealOccurred, ItemCooldownKind.PorMano),
                Is.True);
        }

        [Test]
        public void CooldownResumenSpanish_PorTurnoWaitsOwnerTurns()
        {
            string s = ItemCooldownMath.CooldownResumenSpanish(ItemCooldownKind.PorTurno, 2);
            StringAssert.Contains("2 turnos", s);
            StringAssert.DoesNotContain("usos en la pelea", s);
        }

        [Test]
        public void CooldownResumenSpanish_PorPartidaIsMatchUseCap()
        {
            string s = ItemCooldownMath.CooldownResumenSpanish(ItemCooldownKind.PorPartida, 2);
            StringAssert.Contains("2 usos en la pelea", s);
        }

        [Test]
        public void ClearSlot_FreesOnlyThatSlot()
        {
            var board = new ItemCooldownBoard();
            Assert.That(board.TryBeginUse("us", 0, true, ItemCooldownKind.PorPartida, 1), Is.True);
            Assert.That(board.TryBeginUse("us", 1, true, ItemCooldownKind.PorPartida, 1), Is.True);
            board.ClearSlot("us", 0);
            Assert.That(board.IsAvailable("us", 0), Is.True);
            Assert.That(board.IsAvailable("us", 1), Is.False);
        }
    }
}
