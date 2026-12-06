using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CardPileMathTests
    {
        [Test]
        public void StackOffset_UsGoesLeftAndUp()
        {
            float x, y;
            CardPileMath.StackOffsetCanvas(true, 3, 0.4f, 0.5f, out x, out y);
            Assert.That(x, Is.EqualTo(-1.2f).Within(0.001f));
            Assert.That(y, Is.EqualTo(1.5f).Within(0.001f));
        }

        [Test]
        public void StackOffset_ThemGoesRightAndUp()
        {
            float x, y;
            CardPileMath.StackOffsetCanvas(false, 2, 0.4f, 0.5f, out x, out y);
            Assert.That(x, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(y, Is.EqualTo(1.0f).Within(0.001f));
        }

        [Test]
        public void StackScale_ClampedToOne()
        {
            Assert.That(CardPileMath.StackScale(0, 0.9f, 0.01f), Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(CardPileMath.StackScale(20, 0.9f, 0.01f), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void TopCard_HasZeroAngle()
        {
            Assert.That(CardPileMath.StackAngleDeg(4, 5, true, 2f, 7f), Is.EqualTo(0f));
        }

        [Test]
        public void CanvasCenterFromGmNorm_PileUs()
        {
            float x, y;
            CardPileMath.CanvasCenterFromGmNorm(0.241f, 0.154f, out x, out y);
            Assert.That(x, Is.EqualTo(0.241f * 1920f - 960f).Within(0.1f));
            Assert.That(y, Is.EqualTo(540f - 0.154f * 1080f).Within(0.1f));
        }

        [Test]
        public void DefaultFrameSize_MatchesGmHalfCartonSprite()
        {
            // GM bg_carton 535×533 → canvas ×0.5 ≈ 267.5×266.5
            Assert.That(CardPileMath.DefaultFrameWidthCanvas, Is.EqualTo(268f).Within(1f));
            Assert.That(CardPileMath.DefaultFrameHeightCanvas, Is.EqualTo(266f).Within(1f));
            Assert.That(CardPileMath.DefaultFrameWidthCanvas, Is.GreaterThan(225f),
                "El marco debe ser más ancho que CardSize típico (450×0.5).");
        }
    }
}
