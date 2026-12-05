using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CaptureCollectSfxMathTests
    {
        [Test]
        public void ExpectedSfxCount_EqualsTableCardsCollected()
        {
            Assert.That(CaptureCollectSfxMath.ExpectedSfxCount(0), Is.EqualTo(0));
            Assert.That(CaptureCollectSfxMath.ExpectedSfxCount(1), Is.EqualTo(1));
            Assert.That(CaptureCollectSfxMath.ExpectedSfxCount(3), Is.EqualTo(3));
            Assert.That(CaptureCollectSfxMath.ExpectedSfxCount(-1), Is.EqualTo(0));
        }

        [Test]
        public void ShouldNotPlayOnCaptureStartedOrCartonFly()
        {
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnMatchEvent("CaptureStarted"), Is.False);
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnMatchEvent("CardPlayed"), Is.False);
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnCartonFly(), Is.False);
        }

        [Test]
        public void ShouldPlayExactlyOncePerStopArrival()
        {
            const int stops = 3;
            int plays = 0;
            for (int i = 0; i < stops; i++)
            {
                if (CaptureCollectSfxMath.ShouldPlayOnStopArrival(i, stops))
                    plays++;
            }
            // Cartón / evento global no suman.
            if (CaptureCollectSfxMath.ShouldPlayOnCartonFly()) plays++;
            if (CaptureCollectSfxMath.ShouldPlayOnMatchEvent("CaptureStarted")) plays++;

            Assert.That(plays, Is.EqualTo(CaptureCollectSfxMath.ExpectedSfxCount(stops)));
        }

        [Test]
        public void OutOfRangeStop_DoesNotPlay()
        {
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnStopArrival(-1, 2), Is.False);
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnStopArrival(2, 2), Is.False);
            Assert.That(CaptureCollectSfxMath.ShouldPlayOnStopArrival(0, 0), Is.False);
        }
    }
}
