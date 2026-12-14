using System.Collections.Generic;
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
            // Does.Contain(string) no acepta MatchFxPhase (CS1503); usar índice / ContainsPhase.
            IReadOnlyList<MatchFxPhase> super = MatchFxMath.SequenceFor(MatchFxKind.SuperCaida);
            Assert.That(super.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(super[0], Is.EqualTo(MatchFxPhase.Banner));
            Assert.That(ContainsPhase(super, MatchFxPhase.Banner), Is.True);

            IReadOnlyList<MatchFxPhase> caida = MatchFxMath.SequenceFor(MatchFxKind.Caida);
            Assert.That(ContainsPhase(caida, MatchFxPhase.Banner), Is.False);
            Assert.That(caida[0], Is.EqualTo(MatchFxPhase.ImpactVfx));
        }

        private static bool ContainsPhase(IReadOnlyList<MatchFxPhase> seq, MatchFxPhase phase)
        {
            if (seq == null) return false;
            for (int i = 0; i < seq.Count; i++)
            {
                if (seq[i] == phase) return true;
            }
            return false;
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
