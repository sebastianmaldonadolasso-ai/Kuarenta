using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchFxBannerShowMathTests
    {
        [Test]
        public void MaskRectLooksInvalid_WhenAxisBelowMin()
        {
            Assert.That(MatchFxBannerShowMath.MaskRectLooksInvalid(0f, 400f), Is.True);
            Assert.That(MatchFxBannerShowMath.MaskRectLooksInvalid(400f, 0f), Is.True);
            Assert.That(MatchFxBannerShowMath.MaskRectLooksInvalid(1f, 1f), Is.True);
            Assert.That(MatchFxBannerShowMath.MaskRectLooksInvalid(768f, 820f), Is.False);
        }

        [Test]
        public void EffectiveMaskAxis_FallsBackWhenZero()
        {
            Assert.That(MatchFxBannerShowMath.EffectiveMaskAxis(0f), Is.EqualTo(MatchFxBannerShowMath.FallbackMaskAxis));
            Assert.That(MatchFxBannerShowMath.EffectiveMaskAxis(640f), Is.EqualTo(640f));
        }

        [Test]
        public void MustRebuildLayoutBeforeFraming_WhenMaskWasInactive()
        {
            Assert.That(MatchFxBannerShowMath.MustRebuildLayoutBeforeFraming(true), Is.True);
            Assert.That(MatchFxBannerShowMath.MustRebuildLayoutBeforeFraming(false), Is.False);
        }

        [Test]
        public void TryResolveLegacyPortrait_PrefersProvidedThenKnockdownThenPortrait()
        {
            int source;
            Assert.That(MatchFxBannerShowMath.TryResolveLegacyPortrait(true, true, true, out source), Is.True);
            Assert.That(source, Is.EqualTo(0));
            Assert.That(MatchFxBannerShowMath.TryResolveLegacyPortrait(false, true, true, out source), Is.True);
            Assert.That(source, Is.EqualTo(1));
            Assert.That(MatchFxBannerShowMath.TryResolveLegacyPortrait(false, false, true, out source), Is.True);
            Assert.That(source, Is.EqualTo(2));
            Assert.That(MatchFxBannerShowMath.TryResolveLegacyPortrait(false, false, false, out source), Is.False);
            Assert.That(source, Is.EqualTo(-1));
        }

        [Test]
        public void NullSpriteLogMessages_AreNonEmpty()
        {
            StringAssert.Contains("null", MatchFxBannerShowMath.LogNullMasterSprite);
            StringAssert.Contains("legacy", MatchFxBannerShowMath.LogNullLegacySprite);
            StringAssert.Contains("rect", MatchFxBannerShowMath.LogInvalidMaskRect);
        }

        [Test]
        public void RestoreBannerBackgroundColor_ForcesOpaqueAlpha()
        {
            float r, g, b, a;
            MatchFxBannerShowMath.RestoreBannerBackgroundColor(1f, 1f, 1f, 0f, out r, out g, out b, out a);
            Assert.That(a, Is.EqualTo(1f));
            Assert.That(r, Is.EqualTo(1f));
            Assert.That(g, Is.EqualTo(1f));
            Assert.That(b, Is.EqualTo(1f));
        }

        [Test]
        public void RestoreBannerBackgroundColor_AfterBlackFlash_ReturnsWhiteTint()
        {
            float r, g, b, a;
            MatchFxBannerShowMath.RestoreBannerBackgroundColor(0f, 0f, 0f, 1f, out r, out g, out b, out a);
            Assert.That(a, Is.EqualTo(1f));
            Assert.That(r, Is.EqualTo(1f));
            Assert.That(g, Is.EqualTo(1f));
            Assert.That(b, Is.EqualTo(1f));
        }
    }
}
