using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchCastMathTests
    {
        [Test]
        public void SeatFor_MapsUsAndThemSlots()
        {
            Assert.That(MatchCastMath.SeatFor(TeamId.Us, TeamSlot.A), Is.EqualTo(SeatId.Player));
            Assert.That(MatchCastMath.SeatFor(TeamId.Us, TeamSlot.B), Is.EqualTo(SeatId.Partner));
            Assert.That(MatchCastMath.SeatFor(TeamId.Them, TeamSlot.A), Is.EqualTo(SeatId.RivalA));
            Assert.That(MatchCastMath.SeatFor(TeamId.Them, TeamSlot.B), Is.EqualTo(SeatId.RivalB));
        }

        [Test]
        public void SlotAndSide_RoundTrip()
        {
            SeatId[] seats = { SeatId.Player, SeatId.Partner, SeatId.RivalA, SeatId.RivalB };
            for (int i = 0; i < seats.Length; i++)
            {
                SeatId seat = seats[i];
                TeamId side = MatchCastMath.SideForSeat(seat);
                TeamSlot slot = MatchCastMath.SlotForSeat(seat);
                Assert.That(MatchCastMath.SeatFor(side, slot), Is.EqualTo(seat));
            }
        }

        [Test]
        public void DefaultSuperCaida_MatchesLegacyPlayerAndRivalA()
        {
            Assert.That(MatchCastMath.DefaultSuperCaidaForSeat(SeatId.Player), Is.True);
            Assert.That(MatchCastMath.DefaultSuperCaidaForSeat(SeatId.RivalA), Is.True);
            Assert.That(MatchCastMath.DefaultSuperCaidaForSeat(SeatId.Partner), Is.False);
            Assert.That(MatchCastMath.DefaultSuperCaidaForSeat(SeatId.RivalB), Is.False);
        }

        [Test]
        public void TestPartnerOverride_OnlyAppliesToPartnerSeat()
        {
            Assert.That(MatchCastMath.UseTestPartnerOverride(SeatId.Partner, true), Is.True);
            Assert.That(MatchCastMath.UseTestPartnerOverride(SeatId.Partner, false), Is.False);
            Assert.That(MatchCastMath.UseTestPartnerOverride(SeatId.Player, true), Is.False);
            Assert.That(MatchCastMath.UseTestPartnerOverride(SeatId.RivalA, true), Is.False);
        }
    }
}
