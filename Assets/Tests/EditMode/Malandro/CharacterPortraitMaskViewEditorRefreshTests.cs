using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato: framing SuperCaida alimenta Banner Mask; Portrait no.
    /// CollectEditorMaskViews (Prefab Stage) vive en CharacterPortraitMaskView (Assembly-CSharp).
    /// </summary>
    public sealed class CharacterPortraitMaskViewEditorRefreshTests
    {
        [Test]
        public void IsBannerMaskPreviewSituation_OnlySuperCaida()
        {
            Assert.That(
                CharacterArtMath.IsBannerMaskPreviewSituation(CharacterArtSituation.SuperCaida),
                Is.True);
            Assert.That(
                CharacterArtMath.IsBannerMaskPreviewSituation(CharacterArtSituation.Portrait),
                Is.False);
            Assert.That(
                CharacterArtMath.IsBannerMaskPreviewSituation(CharacterArtSituation.Caida),
                Is.False);
            Assert.That(
                CharacterArtMath.IsBannerMaskPreviewSituation(CharacterArtSituation.Hold),
                Is.False);
        }

        [Test]
        public void SuperCaidaSituation_IsDistinctFromPortrait()
        {
            Assert.That(CharacterArtSituation.SuperCaida, Is.Not.EqualTo(CharacterArtSituation.Portrait));
            Assert.That(
                CharacterArtMath.SituationKey(CharacterArtSituation.SuperCaida),
                Is.EqualTo("SuperCaida"));
        }
    }
}
