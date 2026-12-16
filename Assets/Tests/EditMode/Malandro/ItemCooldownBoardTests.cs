using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ItemCooldownBoardTests
    {
        [Test]
        public void TryBeginUse_DarkensUntilMatchingEventTicksCount()
        {
            var board = new ItemCooldownBoard();
            Assert.That(board.IsAvailable("player", 0), Is.True);

            bool ok = board.TryBeginUse(
                "player", 0, hasCooldown: true,
                ItemCooldownKind.PorTurno, cooldownCount: 2);
            Assert.That(ok, Is.True);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(2));

            // Wrong event: no tick.
            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(2));

            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.False);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(1));

            board.TickMatchEvent(ItemCooldownMath.EventTurnStarted);
            Assert.That(board.IsAvailable("player", 0), Is.True);
            Assert.That(board.GetRemaining("player", 0), Is.EqualTo(0));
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
        public void WithoutCooldownFlag_StaysUntilMatchEnded()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 1, hasCooldown: false, ItemCooldownKind.PorMano, 9),
                Is.True);
            board.TickMatchEvent(ItemCooldownMath.EventDealOccurred);
            Assert.That(board.IsAvailable("player", 1), Is.False);
            board.TickMatchEvent(ItemCooldownMath.EventMatchEnded);
            Assert.That(board.IsAvailable("player", 1), Is.True);
        }

        [Test]
        public void EventTicksKind_MapsSpanishUnits()
        {
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventDealOccurred, ItemCooldownKind.PorMano),
                Is.True);
            Assert.That(
                ItemCooldownMath.EventTicksKind(ItemCooldownMath.EventTurnStarted, ItemCooldownKind.PorTurno),
                Is.True);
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
        public void SecondUseWhileOnCooldown_Fails()
        {
            var board = new ItemCooldownBoard();
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorRonda, 1),
                Is.True);
            Assert.That(
                board.TryBeginUse("player", 0, true, ItemCooldownKind.PorRonda, 1),
                Is.False);
        }
    }
}
