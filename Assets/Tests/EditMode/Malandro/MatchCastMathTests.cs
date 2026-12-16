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
        public void TestSeatOverride_OnlyAppliesToSelectedSeat()
        {
            Assert.That(MatchCastMath.UseTestSeatOverride(SeatId.RivalA, SeatId.RivalA, true), Is.True);
            Assert.That(MatchCastMath.UseTestSeatOverride(SeatId.Partner, SeatId.RivalA, true), Is.False);
            Assert.That(MatchCastMath.UseTestSeatOverride(SeatId.RivalA, SeatId.RivalA, false), Is.False);
            Assert.That(MatchCastMath.UseTestSeatOverride(SeatId.RivalB, SeatId.RivalB, true), Is.True);
        }

        [Test]
        public void TestSeatOverride_PlayerPlusForeignCharacter_WouldStealBannerArt()
        {
            // Regresión: TestSeat=Player + TestSeatCharacter=Lombriz → CharacterForSeat(Player)
            // devolvía Lombriz y la super caída de Dante mostraba arte de Lombriz.
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.Player, SeatId.Player, hasCharacter: true),
                Is.True,
                "Override activo en Player; el banner FX no debe usar CharacterForSeat con TestSeat.");
            Assert.That(MatchCastMath.KnockdownBannerIgnoresTestSeatOverride(), Is.True);
            // Rival seats also must resolve actor cast, not a Player TestSeat override.
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.RivalA, SeatId.Player, hasCharacter: true),
                Is.False);
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.RivalB, SeatId.Player, hasCharacter: true),
                Is.False);
        }

        [Test]
        public void SeatObjectName_MatchesMatchCanvasNodes()
        {
            Assert.That(MatchCastMath.SeatObjectName(SeatId.RivalA), Is.EqualTo("Seat RivalA"));
            Assert.That(MatchCastMath.SeatObjectName(SeatId.RivalB), Is.EqualTo("Seat RivalB"));
            Assert.That(MatchCastMath.SeatObjectName(SeatId.Partner), Is.EqualTo("Seat Partner"));
        }

        [Test]
        public void CharacterDefinition_MustNotReplaceSeatChrome()
        {
            // Test Seat (Tio en RivalA) solo cambia arte; Scene chrome (frame_rival / Back) se conserva en Play.
            Assert.That(MatchCastMath.CharacterDefinitionMayReplaceSeatChrome(), Is.False);
        }

        [Test]
        public void TryParseSeatIdFromObjectName_MatchCanvasNodes()
        {
            SeatId seat;
            Assert.That(MatchCastMath.TryParseSeatIdFromObjectName("Seat RivalA", out seat), Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.RivalA));
            Assert.That(MatchCastMath.TryParseSeatIdFromObjectName("Seat RivalB", out seat), Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.RivalB));
            Assert.That(MatchCastMath.TryParseSeatIdFromObjectName("Seat Partner", out seat), Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.Partner));
            Assert.That(MatchCastMath.TryParseSeatIdFromObjectName("Portrait Mask", out seat), Is.False);
        }

        [Test]
        public void ResolveEditModeSeatArt_CastWinsPreviewIsFallback()
        {
            object cast = new object();
            object preview = new object();
            Assert.That(MatchCastMath.ResolveEditModeSeatArt(cast, preview), Is.SameAs(cast));
            Assert.That(MatchCastMath.ResolveEditModeSeatArt<object>(null, preview), Is.SameAs(preview));
            Assert.That(MatchCastMath.ResolveEditModeSeatArt<object>(null, null), Is.Null);
        }

        [Test]
        public void PortraitSituationForSeat_UsPortrait_ThemPortraitRival()
        {
            Assert.That(
                MatchCastMath.PortraitSituationForSeat(SeatId.Player),
                Is.EqualTo(CharacterArtSituation.Portrait));
            Assert.That(
                MatchCastMath.PortraitSituationForSeat(SeatId.Partner),
                Is.EqualTo(CharacterArtSituation.Portrait));
            Assert.That(
                MatchCastMath.PortraitSituationForSeat(SeatId.RivalA),
                Is.EqualTo(CharacterArtSituation.PortraitRival));
            Assert.That(
                MatchCastMath.PortraitSituationForSeat(SeatId.RivalB),
                Is.EqualTo(CharacterArtSituation.PortraitRival));
            Assert.That(MatchCastMath.IsRivalSideSeat(SeatId.RivalB), Is.True);
            Assert.That(MatchCastMath.IsRivalSideSeat(SeatId.Partner), Is.False);
        }
    }
}
