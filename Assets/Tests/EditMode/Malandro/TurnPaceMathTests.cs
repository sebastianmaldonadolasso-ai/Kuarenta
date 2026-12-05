using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class TurnPaceMathTests
    {
        [Test]
        public void DefaultPause_IsPointEightSeconds()
        {
            Assert.That(TurnPaceMath.DefaultTurnPauseSec, Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void PaceScale_IsFortyPercent()
        {
            Assert.That(TurnPaceMath.PaceScale, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(TurnPaceMath.ScalePace(2f), Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(TurnPaceMath.ScalePace(0.35f), Is.EqualTo(0.14f).Within(0.0001f));
            Assert.That(TurnPaceMath.ScalePace(0.5f), Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void CaptureAndDealPauses_ScaledSixtyPercentDown()
        {
            Assert.That(TurnPaceMath.DefaultCaptureStopPauseSec, Is.EqualTo((8f / 60f) * 0.4f).Within(0.0001f));
            Assert.That(TurnPaceMath.DefaultCaptureImpactPauseSec, Is.EqualTo((20f / 60f) * 0.4f).Within(0.0001f));
            Assert.That(TurnPaceMath.DefaultDealStaggerSec, Is.EqualTo(1.1f * 0.4f).Within(0.0001f));
        }

        [Test]
        public void ResolvePauseSec_AddsExtras()
        {
            float pause = TurnPaceMath.ResolvePauseSec(0.8f, 0.14f + 0.2f);
            Assert.That(pause, Is.EqualTo(1.14f).Within(0.0001f));
        }

        [Test]
        public void ExtraForResolvedPlay_StacksKnockdownAndLimpia()
        {
            float extra = TurnPaceMath.ExtraForResolvedPlay(true, true, 0.14f, 0.2f);
            Assert.That(extra, Is.EqualTo(0.34f).Within(0.0001f));
        }

        [Test]
        public void ExtraForResolvedPlay_ZeroWhenNoFx()
        {
            Assert.That(TurnPaceMath.ExtraForResolvedPlay(false, false, 0.14f, 0.2f), Is.EqualTo(0f));
        }

        [Test]
        public void BlocksNextPlay_WhileResolvingOrPausing()
        {
            Assert.That(TurnPaceMath.BlocksNextPlay(true, 0f), Is.True);
            Assert.That(TurnPaceMath.BlocksNextPlay(false, 0.8f), Is.True);
            Assert.That(TurnPaceMath.BlocksNextPlay(false, 0f), Is.False);
        }

        [Test]
        public void GmCpuDelay_StillAvailableAsReference()
        {
            Assert.That(TurnPaceMath.GmDefaultCpuDelaySec, Is.EqualTo(50f / 60f).Within(0.0001f));
        }
    }
}
