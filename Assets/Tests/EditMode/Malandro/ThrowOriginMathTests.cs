using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Paridad GM de orígenes de lanzamiento (obtenerOrigenFallbackPorJugador).
    /// </summary>
    public sealed class ThrowOriginMathTests
    {
        [Test]
        public void PlayerFallback_IsBottomCenter()
        {
            float x;
            float y;
            ThrowOriginMath.PlayerFallback(out x, out y);
            Assert.That(x, Is.EqualTo(0f));
            Assert.That(y, Is.EqualTo(-648f).Within(0.01f));
        }

        [Test]
        public void PartnerFallback_IsLeftSide()
        {
            float x;
            float y;
            ThrowOriginMath.PartnerFallback(out x, out y);
            Assert.That(x, Is.LessThan(0f));
            Assert.That(x, Is.EqualTo(-1720f).Within(0.01f));
        }

        [Test]
        public void RivalFallback_IsRightSide()
        {
            float x;
            float y;
            ThrowOriginMath.RivalFallback(out x, out y);
            Assert.That(x, Is.GreaterThan(0f));
            Assert.That(x, Is.EqualTo(1720f).Within(0.01f));
        }

        [Test]
        public void RivalA_IsAboveRivalB()
        {
            float ax, ay, bx, by;
            ThrowOriginMath.FallbackForSeat(SeatId.RivalA, out ax, out ay);
            ThrowOriginMath.FallbackForSeat(SeatId.RivalB, out bx, out by);
            Assert.That(ax, Is.EqualTo(bx));
            Assert.That(ay, Is.GreaterThan(by));
        }

        [Test]
        public void Defaults_MatchGmCartamesaCreate()
        {
            Assert.That(ThrowOriginMath.DefaultFlightStartScale, Is.EqualTo(0.9f));
            Assert.That(ThrowOriginMath.DefaultFlightStartAngleDeg, Is.EqualTo(10f));
        }
    }
}
