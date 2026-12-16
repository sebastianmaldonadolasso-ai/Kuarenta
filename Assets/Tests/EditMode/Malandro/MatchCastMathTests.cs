using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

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
            // Regresión: TestSeat=Player + TestSeatCharacter (Lombriz/Dante) → CharacterForSeat(Player)
            // devolvía el override y la super caída del cast real (p. ej. PCerdos/Selena) mostraba Dante.
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.Player, SeatId.Player, hasCharacter: true),
                Is.True,
                "Override activo en Player; el banner FX no debe usar CharacterForSeat con TestSeat.");
            Assert.That(MatchCastMath.KnockdownBannerIgnoresTestSeatOverride(), Is.True);
            // Cleared TestSeatCharacter → override inactive even if TestSeat points at Player.
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.Player, SeatId.Player, hasCharacter: false),
                Is.False);
            // Rival seats also must resolve actor cast, not a Player TestSeat override.
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.RivalA, SeatId.Player, hasCharacter: true),
                Is.False);
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.RivalB, SeatId.Player, hasCharacter: true),
                Is.False);
        }

        [Test]
        public void Layout_PlayerTeam_IsPCerdos_WithSelenaSeatA()
        {
            // Cast contract for Play Super Caída: CharacterFromTeamCast(Player) → Selena.
            string layoutPath = Path.Combine(Application.dataPath, "Resources/Malandro/MatchLayoutSettings.asset");
            string teamPath = Path.Combine(Application.dataPath, "Teams/PCerdos/PCerdos.asset");
            Assert.That(File.Exists(layoutPath), Is.True);
            Assert.That(File.Exists(teamPath), Is.True);

            string layout = File.ReadAllText(layoutPath);
            StringAssert.Contains("guid: 7e61215b565343efa23abddc458cfa1f", layout,
                "PlayerTeam = PCerdos");

            string team = File.ReadAllText(teamPath);
            StringAssert.Contains("guid: d904a3ff6ab9a6b47a96f5d0958bfd19", team,
                "PCerdos SeatA = Selena");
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
