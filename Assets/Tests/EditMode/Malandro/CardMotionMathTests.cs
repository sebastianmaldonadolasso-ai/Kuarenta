using Malandro.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class CardMotionMathTests
    {
        [Test]
        public void FrameLerp_MatchesGmExponentialAt60Fps()
        {
            float t = CardMotionMath.FrameLerp(0.2f, 1f / 60f);
            Assert.That(t, Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void StepToward_MovesCloser()
        {
            Vector2 next = CardMotionMath.StepToward(Vector2.zero, new Vector2(100f, 0f), 0.2f, 1f / 60f);
            Assert.That(next.x, Is.EqualTo(20f).Within(0.01f));
        }

        [Test]
        public void Arrived_UsesEpsilon()
        {
            Assert.IsTrue(CardMotionMath.Arrived(new Vector2(1f, 1f), new Vector2(3f, 1f), 5f));
            Assert.IsFalse(CardMotionMath.Arrived(Vector2.zero, new Vector2(10f, 0f), 5f));
        }

        [Test]
        public void HoldSlotLocal_MatchesGmFormula()
        {
            Vector2 slot = CardMotionMath.HoldSlotLocal(4, 225f, 25f);
            Assert.That(slot.x, Is.EqualTo((1.5f + 1.35f) * 225f).Within(0.01f));
            Assert.That(slot.y, Is.EqualTo(25f));
        }
    }
}
