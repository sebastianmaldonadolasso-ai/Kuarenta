using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ItemCooldownBoardTests
    {
        [Test]
        public void PorTurno_StaysDimUntilOwnerTurnStarted_ThenChargeReturns()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            // Tras usar con usos restantes: sigue dim (no disponible al instante).
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            // Fin de turno / turnos ajenos no restauran.
            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.False);

            // Inicio del próximo turno del dueño → una carga vuelve.
            board.RestorePorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(0));

            // Sin usos: TurnStarted del dueño no revive.
            board.RestorePorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.False);
        }

        [Test]
        public void PorTurno_CountOne_SingleUseWholeFight()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 1),
                Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            board.RestorePorTurnoForTeam("player");
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorTurno, 1),
                Is.False);
        }

        [Test]
        public void SeatRestoresPorTurno_PlayerNotPartner()
        {
            Assert.That(ItemCooldownMath.SeatRestoresPorTurnoForUsTeam(SeatId.Player), Is.True);
            Assert.That(ItemCooldownMath.SeatRestoresPorTurnoForUsTeam(SeatId.Partner), Is.False);
            Assert.That(ItemCooldownMath.SeatRestoresPorTurnoForThemTeam(SeatId.RivalA), Is.True);
            Assert.That(ItemCooldownMath.SeatRestoresPorTurnoForThemTeam(SeatId.Player), Is.False);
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
        public void CooldownResumenSpanish_PorTurnoMentionsNextTurnStart()
        {
            string s = ItemCooldownMath.CooldownResumenSpanish(ItemCooldownKind.PorTurno, 2);
            StringAssert.Contains("próximo turno", s);
            StringAssert.Contains("2 usos", s);
        }
    }
}
