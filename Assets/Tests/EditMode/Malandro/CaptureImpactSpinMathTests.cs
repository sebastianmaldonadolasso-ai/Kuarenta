using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CaptureImpactSpinMathTests
    {
        [Test]
        public void Duration_IsTwentyFramesAt60Fps()
        {
            Assert.That(CaptureImpactSpinMath.DurationFrames, Is.EqualTo(20));
            Assert.That(CaptureImpactSpinMath.DurationSec(), Is.EqualTo(20f / 60f).Within(0.0001f));
        }

        [Test]
        public void Angle_AccumulatesTwentyDegreesPerFrame()
        {
            Assert.That(CaptureImpactSpinMath.AngleDeltaDegrees(0), Is.EqualTo(0f));
            Assert.That(CaptureImpactSpinMath.AngleDeltaDegrees(1), Is.EqualTo(20f));
            Assert.That(CaptureImpactSpinMath.AngleDeltaDegrees(20), Is.EqualTo(400f));
            Assert.That(CaptureImpactSpinMath.AngleDeltaDegreesFromProgress(1f), Is.EqualTo(400f).Within(0.001f));
        }

        [Test]
        public void Bounce_PeaksMidwayAndReturnsNearZeroAtEnds()
        {
            float mid = CaptureImpactSpinMath.HeightOffsetGm(0.5f);
            float start = CaptureImpactSpinMath.HeightOffsetGm(0f);
            float end = CaptureImpactSpinMath.HeightOffsetGm(1f);
            Assert.That(start, Is.EqualTo(0f).Within(0.01f));
            Assert.That(end, Is.EqualTo(0f).Within(0.01f));
            Assert.That(mid, Is.LessThan(-50f));
        }

        [Test]
        public void Scales_SquashAroundBase()
        {
            float sx, sy;
            CaptureImpactSpinMath.Scales(0f, out sx, out sy);
            Assert.That(sx, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(sy, Is.EqualTo(0.9f).Within(0.001f));

            CaptureImpactSpinMath.Scales(0.5f, out sx, out sy);
            Assert.That(sx, Is.GreaterThan(0.9f));
            Assert.That(sy, Is.LessThan(0.9f));
        }

        [Test]
        public void ProgressFromTimer_MatchesElapsed()
        {
            float dur = CaptureImpactSpinMath.DurationSec();
            Assert.That(CaptureImpactSpinMath.ProgressFromTimer(dur, dur), Is.EqualTo(0f));
            Assert.That(CaptureImpactSpinMath.ProgressFromTimer(0f, dur), Is.EqualTo(1f));
            Assert.That(CaptureImpactSpinMath.ProgressFromTimer(dur * 0.5f, dur), Is.EqualTo(0.5f).Within(0.001f));
        }
    }
}
