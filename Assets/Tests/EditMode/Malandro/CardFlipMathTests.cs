using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CardFlipMathTests
    {
        [Test]
        public void ShowBack_AtHalfAndAbove()
        {
            Assert.That(CardFlipMath.ShowBack(0f), Is.False);
            Assert.That(CardFlipMath.ShowBack(0.49f), Is.False);
            Assert.That(CardFlipMath.ShowBack(0.5f), Is.True);
            Assert.That(CardFlipMath.ShowBack(1f), Is.True);
        }

        [Test]
        public void Squash_MatchesGmCosCurve()
        {
            Assert.That(CardFlipMath.SquashScaleX(0f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(CardFlipMath.SquashScaleX(1f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(CardFlipMath.SquashScaleX(0.5f), Is.EqualTo(CardFlipMath.DefaultMinSquash).Within(0.001f));
        }

        [Test]
        public void Advance_ReachesOneInDefaultDuration()
        {
            float t = 0f;
            float dt = CardFlipMath.DefaultDurationSec / 22f;
            for (int i = 0; i < 22; i++)
                t = CardFlipMath.Advance(t, CardFlipMath.DefaultDurationSec, dt);
            Assert.That(t, Is.EqualTo(1f).Within(0.02f));
        }
    }
}
