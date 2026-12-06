using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class HandDealMathTests
    {
        [Test]
        public void OriginX_FromGmRoomHalfScale()
        {
            // 3840 + max(380,230) = 4220; centro 1920; (4220-1920)*0.5 = 1150
            Assert.That(HandDealMath.OriginXFromGmRoom(3840f, 0.5f), Is.EqualTo(1150f).Within(0.01f));
        }

        [Test]
        public void StackOffset_IncrementsPerIndex()
        {
            float ox, oy;
            HandDealMath.StackOffset(0, 2f, 1f, out ox, out oy);
            Assert.That(ox, Is.EqualTo(0f));
            HandDealMath.StackOffset(3, 2f, 1f, out ox, out oy);
            Assert.That(ox, Is.EqualTo(6f));
            Assert.That(oy, Is.EqualTo(3f));
        }

        [Test]
        public void Release_IsSequential()
        {
            Assert.That(HandDealMath.ShouldReleaseNext(-1, 0), Is.True);
            Assert.That(HandDealMath.ShouldReleaseNext(-1, 1), Is.False);
            Assert.That(HandDealMath.ShouldReleaseNext(0, 1), Is.True);
            Assert.That(HandDealMath.ShouldReleaseNext(2, 3), Is.True);
        }

        [Test]
        public void AllComplete_WhenLastArrived()
        {
            Assert.That(HandDealMath.AllComplete(4, 5), Is.True);
            Assert.That(HandDealMath.AllComplete(3, 5), Is.False);
            Assert.That(HandDealMath.AllComplete(-1, 0), Is.True);
        }

        [Test]
        public void Arrived_UsesEpsilon()
        {
            Assert.That(HandDealMath.Arrived(0f, 0f, 10f, 0f, 13f), Is.True);
            Assert.That(HandDealMath.Arrived(0f, 0f, 20f, 0f, 13f), Is.False);
        }
    }
}
