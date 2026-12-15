using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Solo Malandro.Core: Malandro.Tests.asmdef no referencia Assembly-CSharp (Content).
    /// </summary>
    public sealed class SeatPortraitResolveMathTests
    {
        [Test]
        public void Choose_MasterMask_WhenCastHasMasterArtAndMask()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(true, true, true, true),
                Is.EqualTo(SeatPortraitArtSource.MasterMask));
        }

        [Test]
        public void Choose_Legacy_WhenCastHasArtButNoMasterPipeline()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(true, false, true, true),
                Is.EqualTo(SeatPortraitArtSource.LegacyPortrait));
        }

        [Test]
        public void Choose_Clear_WhenCastCharacterHasNoArt_EvenIfLibraryHasPanel()
        {
            // Personaje asignado sin arte → clear (no library; evita Tío en Partner).
            Assert.That(
                SeatPortraitResolveMath.Choose(true, false, false, true),
                Is.EqualTo(SeatPortraitArtSource.ClearFallback));
        }

        [Test]
        public void Choose_Library_WhenSeatEmpty_EvenIfTeamsConfigured()
        {
            // PCerdos SeatA/B vacíos: rivales usan library, no cuadro blanco.
            Assert.That(
                SeatPortraitResolveMath.Choose(false, false, false, true, true),
                Is.EqualTo(SeatPortraitArtSource.PresentationLibrary));
            Assert.That(
                SeatPortraitResolveMath.Choose(false, false, false, true),
                Is.EqualTo(SeatPortraitArtSource.PresentationLibrary));
        }

        [Test]
        public void Choose_Clear_WhenSeatEmptyAndNoLibrary()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(false, false, false, false),
                Is.EqualTo(SeatPortraitArtSource.ClearFallback));
        }

        [Test]
        public void LegacyPortraitShouldShow_OnlyWithSprite()
        {
            Assert.That(SeatPortraitResolveMath.LegacyPortraitShouldShow(true), Is.True);
            Assert.That(SeatPortraitResolveMath.LegacyPortraitShouldShow(false), Is.False);
        }

        [Test]
        public void HasAnyCharacterArt_AnySlotCounts()
        {
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(true, false, false, false), Is.True);
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(false, false, true, false), Is.True);
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(false, false, false, false), Is.False);
        }

        [Test]
        public void UsSeatB_MapsToPartner_SeatId()
        {
            Assert.That(MatchCastMath.SeatFor(TeamId.Us, TeamSlot.B), Is.EqualTo(SeatId.Partner));
            Assert.That(MatchCastMath.SlotForSeat(SeatId.Partner), Is.EqualTo(TeamSlot.B));
            Assert.That(
                MatchCastMath.UseTestSeatOverride(SeatId.Partner, SeatId.RivalA, true),
                Is.False);
        }
    }
}
