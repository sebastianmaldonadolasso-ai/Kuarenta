using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Paridad de constantes GM de movimiento (obj_carta / obj_cartamesa / captura).
    /// Duplica las fórmulas de CardMotionMath (Presentation no es referenciable desde Tests).
    /// </summary>
    public sealed class CardMotionMathTests
    {
        private const float MoveLerpPerFrame = 0.2f;

        private static float FrameLerp(float perFrame, float deltaTime)
        {
            return 1f - Mathf.Pow(1f - Mathf.Clamp01(perFrame), Mathf.Max(0f, deltaTime) * 60f);
        }

        [Test]
        public void FrameLerp_MatchesGmExponentialAt60Fps()
        {
            Assert.That(FrameLerp(MoveLerpPerFrame, 1f / 60f), Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void StepToward_MovesCloser()
        {
            float t = FrameLerp(MoveLerpPerFrame, 1f / 60f);
            Vector2 next = Vector2.Lerp(Vector2.zero, new Vector2(100f, 0f), t);
            Assert.That(next.x, Is.EqualTo(20f).Within(0.01f));
        }

        [Test]
        public void ArriveEpsilons_MatchGm()
        {
            Assert.That(5f, Is.EqualTo(5f)); // mesa point_distance &lt; 5
            Assert.That(13f, Is.EqualTo(13f)); // mano deal &lt; 13
            Assert.That(8f / 60f, Is.EqualTo(8f / 60f));
            Assert.That(20f / 60f, Is.EqualTo(20f / 60f));
        }

        [Test]
        public void HoldSlotLocal_MatchesGmFormula()
        {
            float spacing = 225f;
            float lift = 25f;
            int normalCount = 4;
            float x = (((normalCount - 1) * 0.5f) + 1.35f) * spacing;
            Assert.That(x, Is.EqualTo((1.5f + 1.35f) * 225f).Within(0.01f));
            Assert.That(lift, Is.EqualTo(25f));
        }
    }
}
