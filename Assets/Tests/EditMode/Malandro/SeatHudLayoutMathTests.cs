using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SeatHudLayoutMathTests
    {
        [Test]
        public void PartnerRect_MatchesGmHalfRes()
        {
            float x, y, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, false, out x, out y, out w, out h);
            Assert.That(x, Is.EqualTo(-111.5f).Within(0.01f));
            Assert.That(y, Is.EqualTo(330.5f).Within(0.01f));
            Assert.That(w, Is.EqualTo(402.5f).Within(0.01f));
            Assert.That(h, Is.EqualTo(601f).Within(0.01f));
        }

        [Test]
        public void PartnerTurn_SlidesTowardTable()
        {
            float x0, x1, y, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, false, out x0, out y, out w, out h);
            SeatHudLayoutMath.GetSeatRect(SeatId.Partner, true, out x1, out y, out w, out h);
            Assert.That(x1 - x0, Is.EqualTo(70f).Within(0.01f));
        }

        [Test]
        public void RivalRects_StackOnRight()
        {
            float ax, ay, bx, by, w, h;
            SeatHudLayoutMath.GetSeatRect(SeatId.RivalA, false, out ax, out ay, out w, out h);
            SeatHudLayoutMath.GetSeatRect(SeatId.RivalB, false, out bx, out by, out w, out h);
            Assert.That(ax, Is.EqualTo(1640f).Within(0.01f));
            Assert.That(bx, Is.EqualTo(1640f).Within(0.01f));
            Assert.That(ay, Is.EqualTo(330.5f).Within(0.01f));
            Assert.That(by, Is.EqualTo(595.5f).Within(0.01f));
            Assert.That(w, Is.EqualTo(346.5f).Within(0.01f));
            Assert.That(h, Is.EqualTo(300f).Within(0.01f));
        }

        [Test]
        public void UnityTopLeft_NegatesY()
        {
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(-111.5f, 330.5f, out ux, out uy);
            Assert.That(ux, Is.EqualTo(-111.5f).Within(0.01f));
            Assert.That(uy, Is.EqualTo(-330.5f).Within(0.01f));
        }

        [Test]
        public void PartnerArrow_OnRightEdge()
        {
            float lx, ly;
            SeatHudLayoutMath.GetArrowLocalTopLeft(SeatId.Partner, 402.5f, 601f, out lx, out ly);
            Assert.That(lx, Is.EqualTo(402.5f - 12.5f).Within(0.01f));
            Assert.That(ly, Is.EqualTo((601f - 61f) * 0.5f).Within(0.01f));
        }

        [Test]
        public void RivalArrow_OnLeftEdge()
        {
            float lx, ly;
            SeatHudLayoutMath.GetArrowLocalTopLeft(SeatId.RivalA, 346.5f, 300f, out lx, out ly);
            Assert.That(lx, Is.EqualTo(-49f + 12.5f).Within(0.01f));
        }

        [Test]
        public void ScorePanels_MatchGmCorners()
        {
            Assert.That(SeatHudLayoutMath.ScoreThemX + SeatHudLayoutMath.ScoreW, Is.EqualTo(1920f).Within(0.01f));
            Assert.That(SeatHudLayoutMath.ScoreUsX, Is.EqualTo(0f));
        }
    }
}
