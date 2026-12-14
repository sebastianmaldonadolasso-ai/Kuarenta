using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Solo Malandro.Core (asmdef de tests no referencia Assembly-CSharp).
    /// </summary>
    public sealed class MatchBannerSetTests
    {
        [Test]
        public void SequenceFor_SuperCaidaIncludesBanner_CaidaDoesNot()
        {
            Assert.That(MatchFxMath.SequenceFor(MatchFxKind.SuperCaida),
                Does.Contain(MatchFxPhase.Banner));
            Assert.That(MatchFxMath.SequenceFor(MatchFxKind.Caida),
                Does.Not.Contain(MatchFxPhase.Banner));
        }

        [Test]
        public void ShowsBanner_OnlySuperUnlessLayoutAllowsNormal()
        {
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.SuperCaida, false), Is.True);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Caida, false), Is.False);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Caida, true), Is.True);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Limpia, true), Is.False);
        }

        [Test]
        public void ResolveBannerTitle_ConfiguredWins_ElseConstant()
        {
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.SuperCaida, "Hola"),
                Is.EqualTo("Hola"));
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.SuperCaida, null),
                Is.EqualTo(MatchFxMath.TitleSuperCaida));
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.Caida, null),
                Is.EqualTo(string.Empty));
        }

        [Test]
        public void SituationKey_SuperCaidaIsStableForFramingLookup()
        {
            Assert.That(
                CharacterArtMath.SituationKey(CharacterArtSituation.SuperCaida),
                Is.EqualTo("SuperCaida"));
            Assert.That(
                CharacterArtMath.SituationKey(CharacterArtSituation.Portrait),
                Is.EqualTo("Portrait"));
        }
    }
}
