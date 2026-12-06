using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SeatTurnPresentationMathTests
    {
        [Test]
        public void Offsets_MatchHudHalfScale()
        {
            Assert.That(
                SeatTurnPresentationMath.OffsetXForSeat(SeatId.Partner, 70f, -60f),
                Is.EqualTo(70f));
            Assert.That(
                SeatTurnPresentationMath.OffsetXForSeat(SeatId.RivalA, 70f, -60f),
                Is.EqualTo(-60f));
            Assert.That(
                SeatTurnPresentationMath.OffsetXForSeat(SeatId.Player, 70f, -60f),
                Is.EqualTo(0f));
        }

        [Test]
        public void TargetPosition_AddsOffsetOnlyWhenActive()
        {
            float tx, ty;
            SeatTurnPresentationMath.TargetPosition(100f, 200f, false, 70f, out tx, out ty);
            Assert.That(tx, Is.EqualTo(100f));
            Assert.That(ty, Is.EqualTo(200f));
            SeatTurnPresentationMath.TargetPosition(100f, 200f, true, 70f, out tx, out ty);
            Assert.That(tx, Is.EqualTo(170f));
        }

        [Test]
        public void StepToward_MovesFractionTowardTarget()
        {
            float next = SeatTurnPresentationMath.StepToward(0f, 100f, 0.12f, 1f / 60f);
            Assert.That(next, Is.EqualTo(12f).Within(0.01f));
        }

        [Test]
        public void OverlayImage_AlwaysEnabledWhenSpritePresent()
        {
            Assert.That(SeatTurnPresentationMath.OverlayImageEnabled(true), Is.True);
            Assert.That(SeatTurnPresentationMath.OverlayImageEnabled(false), Is.False);
            // Turno / flag no deben apagar el marco (regresión bloque B).
            Assert.That(SeatTurnPresentationMath.LightEnabledForTurn(true, false, true), Is.True);
            Assert.That(SeatTurnPresentationMath.LightEnabledForTurn(true, true, true), Is.True);
            Assert.That(SeatTurnPresentationMath.LightEnabledForTurn(false, true, true), Is.False);
        }

        [Test]
        public void PortraitFullyLit_RespectsLightOnlyFlag()
        {
            Assert.That(SeatTurnPresentationMath.PortraitFullyLit(true, true), Is.True);
            Assert.That(SeatTurnPresentationMath.PortraitFullyLit(false, true), Is.False);
            Assert.That(SeatTurnPresentationMath.PortraitFullyLit(false, false), Is.True);
            Assert.That(SeatTurnPresentationMath.PortraitFullyLit(true, false), Is.True);
        }

        [Test]
        public void Think_ShowsDuringPauseOrAiTimer()
        {
            Assert.That(
                SeatTurnPresentationMath.ThinkBubbleVisible(true, true, true, false, false),
                Is.True);
            Assert.That(
                SeatTurnPresentationMath.ThinkBubbleVisible(true, true, false, true, false),
                Is.True);
            Assert.That(
                SeatTurnPresentationMath.ThinkBubbleVisible(true, true, false, false, false),
                Is.False);
            Assert.That(
                SeatTurnPresentationMath.ThinkBubbleVisible(true, true, true, true, true),
                Is.False);
        }
    }
}
