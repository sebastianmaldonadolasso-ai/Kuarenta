using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CharacterArtMathTests
    {
        [Test]
        public void ResolveArtKind_OverrideEmptyFallsBackToMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: true,
                hasLegacyPortraitHold: true,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
        }

        [Test]
        public void ResolveArtKind_HoldPrefersHoldArt()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: true,
                hasLegacyPortraitHold: true,
                hasSituationOverride: true,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.HoldArt));
        }

        [Test]
        public void ResolveArtKind_HoldFallsBackToLegacyPortraitHold()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: false,
                hasLegacyPortraitHold: true,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.LegacyPortraitHold));
        }

        [Test]
        public void ResolveArtKind_HoldWithoutHoldArtUsesNormalPipeline()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
        }

        [Test]
        public void ResolveArtKind_HoldWorksWithoutLegacyPortraitFields()
        {
            // Tio: MasterArt+HoldArt, Portrait/PortraitHold vacíos.
            CharacterArtMath.ArtResolveKind normal = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: true,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: false);
            CharacterArtMath.ArtResolveKind hold = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: true,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: false);
            Assert.That(normal, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
            Assert.That(hold, Is.EqualTo(CharacterArtMath.ArtResolveKind.HoldArt));
        }

        [Test]
        public void ResolveArtKind_SituationOverrideBeatsMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: true,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.SituationOverride));
        }

        [Test]
        public void ResolveArtKind_LegacyWhenNoMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: false,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.LegacyPortrait));
        }

        [Test]
        public void Framing_PerCharacterIndependentAfterPanZoom()
        {
            ArtFraming tio = ArtFraming.Default;
            ArtFraming dante = ArtFraming.Default;
            tio = CharacterArtMath.WithPan(tio, 40f, -12f);
            tio = CharacterArtMath.WithZoom(tio, 0.35f);
            Assert.That(dante.OffsetX, Is.EqualTo(0f));
            Assert.That(dante.OffsetY, Is.EqualTo(0f));
            Assert.That(dante.Zoom, Is.EqualTo(1f));
            Assert.That(CharacterArtMath.FramingValuesDiffer(tio, dante), Is.True);
        }

        [Test]
        public void Framing_DifferentMasksStayIndependent()
        {
            ArtFraming portraitMask = CharacterArtMath.WithPan(ArtFraming.Default, 10f, 0f);
            ArtFraming caidaMask = CharacterArtMath.WithPan(ArtFraming.Default, -30f, 5f);
            Assert.That(CharacterArtMath.FramingValuesDiffer(portraitMask, caidaMask), Is.True);
        }

        [Test]
        public void Zoom_ClampsToRange()
        {
            ArtFraming f = ArtFraming.Default;
            f = CharacterArtMath.WithZoom(f, 100f);
            Assert.That(f.Zoom, Is.EqualTo(CharacterArtMath.MaxZoom));
            f = CharacterArtMath.WithZoom(f, -100f);
            Assert.That(f.Zoom, Is.EqualTo(CharacterArtMath.MinZoom));
        }

        [Test]
        public void ClampPortraitIndex_StaysInRange()
        {
            Assert.That(CharacterArtMath.ClampPortraitIndex(-1, 3), Is.EqualTo(0));
            Assert.That(CharacterArtMath.ClampPortraitIndex(99, 3), Is.EqualTo(2));
            Assert.That(CharacterArtMath.ClampPortraitIndex(1, 0), Is.EqualTo(0));
        }

        [Test]
        public void SituationKey_RoundTrip()
        {
            CharacterArtSituation sit;
            Assert.That(CharacterArtMath.TryParseSituationKey("FinPartidaVictoria", out sit), Is.True);
            Assert.That(sit, Is.EqualTo(CharacterArtSituation.FinPartidaVictoria));
            Assert.That(CharacterArtMath.SituationKey(CharacterArtSituation.Caida), Is.EqualTo("Caida"));
        }

        [Test]
        public void CoverSize_WiderArtExpandsWidth()
        {
            float w, h;
            CharacterArtMath.CoverSize(100f, 100f, 200f, 100f, out w, out h);
            Assert.That(h, Is.EqualTo(100f).Within(0.001f));
            Assert.That(w, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void CoverSize_TallerArtExpandsHeight()
        {
            float w, h;
            CharacterArtMath.CoverSize(100f, 100f, 50f, 100f, out w, out h);
            Assert.That(w, Is.EqualTo(100f).Within(0.001f));
            Assert.That(h, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void Framing_PanZoomSameValuesForSceneAndPlay()
        {
            // CharacterPortraitMaskView aplica Offset→anchoredPosition y Zoom→localScale
            // con los mismos campos ArtFraming que edita el Inspector.
            ArtFraming f = ArtFraming.Default;
            f = CharacterArtMath.WithPan(f, 40f, -12f);
            f = CharacterArtMath.WithZoom(f, 0.25f);
            Assert.That(f.OffsetX, Is.EqualTo(40f).Within(0.0001f));
            Assert.That(f.OffsetY, Is.EqualTo(-12f).Within(0.0001f));
            Assert.That(f.Zoom, Is.EqualTo(1.25f).Within(0.0001f));

            float coverW, coverH;
            CharacterArtMath.CoverSize(200f, 300f, 3845f, 3281f, out coverW, out coverH);
            float scaledW = coverW * f.Zoom;
            float scaledH = coverH * f.Zoom;
            Assert.That(scaledW, Is.GreaterThan(coverW));
            Assert.That(scaledH, Is.GreaterThan(coverH));
        }
    }
}
