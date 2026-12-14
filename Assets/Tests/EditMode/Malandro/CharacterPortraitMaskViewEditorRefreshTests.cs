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

        [Test]
        public void SuperCaidaBannerMaskAsset_UsesPersistedAlphaSprite()
        {
            // Evita generatedSprite vacío: Mask UI no recorta sin sprite.
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                UnityEngine.Application.dataPath,
                "Malandro/Content/Masks/SuperCaidaBannerMask.asset"));
            Assert.That(System.IO.File.Exists(path), Is.True);
            string yaml = System.IO.File.ReadAllText(path);
            StringAssert.Contains("SourceKind: 0", yaml);
            StringAssert.Contains("guid: 7c9e4a1b5d8f2036e4a7b9c0d1e2f345", yaml);
        }
    }
}
