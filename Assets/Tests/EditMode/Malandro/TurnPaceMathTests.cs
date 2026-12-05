using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class TurnPaceMathTests
    {
        [Test]
        public void DefaultPause_IsTwoSeconds()
        {
            Assert.That(TurnPaceMath.DefaultTurnPauseSec, Is.EqualTo(2f));
        }

        [Test]
        public void ResolvePauseSec_AddsExtras()
        {
            float pause = TurnPaceMath.ResolvePauseSec(2f, 0.35f + 0.5f);
            Assert.That(pause, Is.EqualTo(2.85f).Within(0.0001f));
        }

        [Test]
        public void ExtraForResolvedPlay_StacksKnockdownAndLimpia()
        {
            float extra = TurnPaceMath.ExtraForResolvedPlay(true, true, 0.35f, 0.5f);
            Assert.That(extra, Is.EqualTo(0.85f).Within(0.0001f));
        }

        [Test]
        public void ExtraForResolvedPlay_ZeroWhenNoFx()
        {
            Assert.That(TurnPaceMath.ExtraForResolvedPlay(false, false, 0.35f, 0.5f), Is.EqualTo(0f));
        }

        [Test]
        public void BlocksNextPlay_WhileResolvingOrPausing()
        {
            Assert.That(TurnPaceMath.BlocksNextPlay(true, 0f), Is.True);
            Assert.That(TurnPaceMath.BlocksNextPlay(false, 1.5f), Is.True);
            Assert.That(TurnPaceMath.BlocksNextPlay(false, 0f), Is.False);
        }

        [Test]
        public void GmCpuDelay_IsFiftyFramesAt60()
        {
            Assert.That(TurnPaceMath.GmDefaultCpuDelaySec, Is.EqualTo(50f / 60f).Within(0.0001f));
            Assert.That(TurnPaceMath.DefaultTurnPauseSec, Is.GreaterThan(TurnPaceMath.GmDefaultCpuDelaySec));
        }
    }
}
