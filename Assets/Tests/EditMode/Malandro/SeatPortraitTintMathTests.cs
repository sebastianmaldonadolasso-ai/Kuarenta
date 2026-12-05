using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SeatPortraitTintMathTests
    {
        [Test]
        public void ActiveTurn_IsFullBrightness()
        {
            Assert.That(SeatPortraitTintMath.TargetMultiplier(true, 0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void InactiveTurn_UsesDimFactor()
        {
            Assert.That(SeatPortraitTintMath.TargetMultiplier(false, 0.5f), Is.EqualTo(0.5f));
            Assert.That(SeatPortraitTintMath.TargetMultiplier(false, 0.25f), Is.EqualTo(0.25f));
        }

        [Test]
        public void IsPortraitActiveTurn_OnlyCurrentAwaiting()
        {
            Assert.That(SeatPortraitTintMath.IsPortraitActiveTurn(true, true), Is.True);
            Assert.That(SeatPortraitTintMath.IsPortraitActiveTurn(true, false), Is.False);
            Assert.That(SeatPortraitTintMath.IsPortraitActiveTurn(false, true), Is.False);
        }

        [Test]
        public void StepMultiplier_ReachesTarget()
        {
            float m = 0.5f;
            m = SeatPortraitTintMath.StepMultiplier(m, 1f, 0.1f, 0.1f);
            Assert.That(m, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void ToRgb_CopiesMultiplier()
        {
            float r, g, b;
            SeatPortraitTintMath.ToRgb(0.5f, out r, out g, out b);
            Assert.That(r, Is.EqualTo(0.5f));
            Assert.That(g, Is.EqualTo(0.5f));
            Assert.That(b, Is.EqualTo(0.5f));
        }
    }
}
