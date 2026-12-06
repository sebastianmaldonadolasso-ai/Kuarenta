using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class HpVisualCommitMathTests
    {
        [Test]
        public void AfterDamage_ClampsAtZero()
        {
            Assert.That(HpVisualCommitMath.AfterDamage(5, 2), Is.EqualTo(3));
            Assert.That(HpVisualCommitMath.AfterDamage(1, 4), Is.EqualTo(0));
            Assert.That(HpVisualCommitMath.AfterDamage(3, 0), Is.EqualTo(3));
        }

        [Test]
        public void ResolveDisplay_UsesLockWhenActive()
        {
            Assert.That(HpVisualCommitMath.ResolveDisplay(true, 7, 3), Is.EqualTo(7));
            Assert.That(HpVisualCommitMath.ResolveDisplay(false, 7, 3), Is.EqualTo(3));
        }

        [Test]
        public void ShouldLock_WhenDeferredKnockdownOrLimpia()
        {
            Assert.That(HpVisualCommitMath.ShouldLockForDeferredDamage(true, false), Is.True);
            Assert.That(HpVisualCommitMath.ShouldLockForDeferredDamage(false, true), Is.True);
            Assert.That(HpVisualCommitMath.ShouldLockForDeferredDamage(false, false), Is.False);
        }

        [Test]
        public void CaidaThenLimpia_PartialCommits()
        {
            int display = 10;
            display = HpVisualCommitMath.AfterDamage(display, 2);
            Assert.That(display, Is.EqualTo(8));
            display = HpVisualCommitMath.AfterDamage(display, 2);
            Assert.That(display, Is.EqualTo(6));
        }
    }
}
