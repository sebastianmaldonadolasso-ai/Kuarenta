using Malandro.Content;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class SeatPortraitResolveMathTests
    {
        [Test]
        public void Choose_MasterMask_WhenCastHasMasterArtAndMask()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(true, true, true, true, true),
                Is.EqualTo(SeatPortraitArtSource.MasterMask));
        }

        [Test]
        public void Choose_Legacy_WhenCastHasArtButNoMasterPipeline()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(true, false, true, true, true),
                Is.EqualTo(SeatPortraitArtSource.LegacyPortrait));
        }

        [Test]
        public void Choose_Clear_WhenCastCharacterHasNoArt_EvenIfLibraryHasPanel()
        {
            // Evita Partner=Tío hardcodeado en MatchPresentationLibrary.
            Assert.That(
                SeatPortraitResolveMath.Choose(true, false, false, true, true),
                Is.EqualTo(SeatPortraitArtSource.ClearFallback));
        }

        [Test]
        public void Choose_Clear_WhenSeatEmptyButTeamsConfigured_IgnoresLibrary()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(false, false, false, true, true),
                Is.EqualTo(SeatPortraitArtSource.ClearFallback));
        }

        [Test]
        public void Choose_Library_OnlyWithoutTeams()
        {
            Assert.That(
                SeatPortraitResolveMath.Choose(false, false, false, false, true),
                Is.EqualTo(SeatPortraitArtSource.PresentationLibrary));
        }

        [Test]
        public void HasAnyCharacterArt_AnySlotCounts()
        {
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(true, false, false, false), Is.True);
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(false, false, true, false), Is.True);
            Assert.That(SeatPortraitResolveMath.HasAnyCharacterArt(false, false, false, false), Is.False);
        }

        [Test]
        public void Borbotones_SeatB_MapsToPartner_NotTestSeatTio()
        {
            TeamDefinition us = ScriptableObject.CreateInstance<TeamDefinition>();
            CharacterDefinition dante = ScriptableObject.CreateInstance<CharacterDefinition>();
            CharacterDefinition perro = ScriptableObject.CreateInstance<CharacterDefinition>();
            dante.Id = "Dante";
            perro.Id = "Perro";
            us.SeatA = dante;
            us.SeatB = perro;

            CharacterDefinition tio = ScriptableObject.CreateInstance<CharacterDefinition>();
            tio.Id = "Tio_borracho";

            CharacterDefinition partner = MatchCastResolver.CharacterForSeat(
                us, null, SeatId.Partner, SeatId.RivalA, tio);
            Assert.That(partner, Is.SameAs(perro));
            Assert.That(partner.ResolvedId, Is.EqualTo("Perro"));

            CharacterDefinition rivalA = MatchCastResolver.CharacterForSeat(
                us, null, SeatId.RivalA, SeatId.RivalA, tio);
            Assert.That(rivalA, Is.SameAs(tio));

            Object.DestroyImmediate(us);
            Object.DestroyImmediate(dante);
            Object.DestroyImmediate(perro);
            Object.DestroyImmediate(tio);
        }

        [Test]
        public void Partner_WithoutOverride_UsesTeamSeatB()
        {
            TeamDefinition us = ScriptableObject.CreateInstance<TeamDefinition>();
            CharacterDefinition seatB = ScriptableObject.CreateInstance<CharacterDefinition>();
            seatB.Id = "Companion";
            us.SeatB = seatB;

            CharacterDefinition partner = MatchCastResolver.CharacterForSeat(
                us, null, SeatId.Partner, SeatId.RivalA, null);
            Assert.That(partner, Is.SameAs(seatB));

            Object.DestroyImmediate(us);
            Object.DestroyImmediate(seatB);
        }
    }
}
