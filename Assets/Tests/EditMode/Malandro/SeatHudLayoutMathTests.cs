using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SeatHudLayoutMathTests
    {
        [Test]
        public void PartnerRect_MatchesGmNative4k()
        {
            float x, y, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, false, out x, out y, out w, out h);
            Assert.That(x, Is.EqualTo(-223f).Within(0.01f));
            Assert.That(y, Is.EqualTo(661f).Within(0.01f));
            Assert.That(w, Is.EqualTo(805f).Within(0.01f));
            Assert.That(h, Is.EqualTo(1202f).Within(0.01f));
        }

        [Test]
        public void PartnerTurn_SlidesTowardTable()
        {
            float x0, x1, y, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, false, out x0, out y, out w, out h);
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, true, out x1, out y, out w, out h);
            Assert.That(x1 - x0, Is.EqualTo(140f).Within(0.01f));
        }

        [Test]
        public void RivalRects_StackOnRight()
        {
            float ax, ay, bx, by, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.RivalA, false, out ax, out ay, out w, out h);
            SeatHudLayoutMath.GetSeatRect(SeatId.RivalB, false, out bx, out by, out w, out h);
            Assert.That(ax, Is.EqualTo(3280f).Within(0.01f));
            Assert.That(bx, Is.EqualTo(3280f).Within(0.01f));
            Assert.That(ay, Is.EqualTo(661f).Within(0.01f));
            Assert.That(by, Is.EqualTo(1191f).Within(0.01f));
            Assert.That(w, Is.EqualTo(693f).Within(0.01f));
            Assert.That(h, Is.EqualTo(600f).Within(0.01f));
        }

        [Test]
        public void UnityTopLeft_NegatesY()
        {
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(-223f, 661f, out ux, out uy);
            Assert.That(ux, Is.EqualTo(-223f).Within(0.01f));
            Assert.That(uy, Is.EqualTo(-661f).Within(0.01f));
        }

        [Test]
        public void PartnerArrow_OnRightEdge()
        {
            float lx, ly;
            SeatHudLayoutMath.GetArrowLocalTopLeft(SeatId.Partner, 805f, 1202f, out lx, out ly);
            Assert.That(lx, Is.EqualTo(805f - 25f).Within(0.01f));
            Assert.That(ly, Is.EqualTo((1202f - 122f) * 0.5f).Within(0.01f));
        }

        [Test]
        public void RivalArrow_OnLeftEdge()
        {
            float lx, ly;
            SeatHudLayoutMath.GetArrowLocalTopLeft(SeatId.RivalA, 693f, 600f, out lx, out ly);
            Assert.That(lx, Is.EqualTo(-98f + 25f).Within(0.01f));
        }

        [Test]
        public void ScorePanels_MatchGmCorners()
        {
            Assert.That(SeatHudLayoutMath.ScoreThemX + SeatHudLayoutMath.ScoreW, Is.EqualTo(3840f).Within(0.01f));
            Assert.That(SeatHudLayoutMath.ScoreUsX, Is.EqualTo(0f));
        }
    }
}
