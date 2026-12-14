using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class MatchBannerSetTests
    {
        [Test]
        public void ResolveBannerSet_SuperVsCaidaAreIndependent()
        {
            MatchPresentationLibrary lib = ScriptableObject.CreateInstance<MatchPresentationLibrary>();
            lib.SuperCaidaBanner = new MatchBannerSet { DefaultTitle = "Super caída!" };
            lib.CaidaBanner = new MatchBannerSet { DefaultTitle = "Caída" };

            Assert.That(lib.ResolveBannerSet(MatchFxKind.SuperCaida), Is.SameAs(lib.SuperCaidaBanner));
            Assert.That(lib.ResolveBannerSet(MatchFxKind.Caida), Is.SameAs(lib.CaidaBanner));
            Assert.That(lib.ResolveBannerSet(MatchFxKind.SuperCaida).DefaultTitle,
                Is.Not.EqualTo(lib.ResolveBannerSet(MatchFxKind.Caida).DefaultTitle));

            Object.DestroyImmediate(lib);
        }

        [Test]
        public void ResolveBannerBackground_PrefersSetOverLegacy()
        {
            MatchPresentationLibrary lib = ScriptableObject.CreateInstance<MatchPresentationLibrary>();
            Texture2D texA = new Texture2D(2, 2);
            Texture2D texB = new Texture2D(2, 2);
            Sprite setBg = Sprite.Create(texA, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            Sprite legacyBg = Sprite.Create(texB, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            lib.SuperCaidaBanner = new MatchBannerSet { Background = setBg };
            lib.BannerBg = legacyBg;

            Assert.That(lib.ResolveBannerBackground(MatchFxKind.SuperCaida), Is.SameAs(setBg));

            lib.SuperCaidaBanner.Background = null;
            Assert.That(lib.ResolveBannerBackground(MatchFxKind.SuperCaida), Is.SameAs(legacyBg));

            Object.DestroyImmediate(lib);
            Object.DestroyImmediate(setBg);
            Object.DestroyImmediate(legacyBg);
            Object.DestroyImmediate(texA);
            Object.DestroyImmediate(texB);
        }

        [Test]
        public void SequenceFor_SuperCaidaIncludesBanner_CaidaDoesNot()
        {
            Assert.That(MatchFxMath.SequenceFor(MatchFxKind.SuperCaida),
                Does.Contain(MatchFxPhase.Banner));
            Assert.That(MatchFxMath.SequenceFor(MatchFxKind.Caida),
                Does.Not.Contain(MatchFxPhase.Banner));
        }

        [Test]
        public void FindFraming_SuperCaidaMaskIsIndependentFromPortrait()
        {
            CharacterDefinition character = ScriptableObject.CreateInstance<CharacterDefinition>();
            MaskDefinition portraitMask = ScriptableObject.CreateInstance<MaskDefinition>();
            MaskDefinition bannerMask = ScriptableObject.CreateInstance<MaskDefinition>();
            character.MaskFramings = new[]
            {
                new CharacterMaskFraming
                {
                    Mask = portraitMask,
                    Situation = CharacterArtSituation.Portrait,
                    Offset = new Vector2(10f, 20f),
                    Zoom = 2f
                },
                new CharacterMaskFraming
                {
                    Mask = bannerMask,
                    Situation = CharacterArtSituation.SuperCaida,
                    Offset = new Vector2(-5f, 8f),
                    Zoom = 1.25f
                }
            };

            CharacterMaskFraming banner = CharacterArtResolve.FindFraming(
                character, bannerMask, CharacterArtSituation.SuperCaida);
            CharacterMaskFraming portrait = CharacterArtResolve.FindFraming(
                character, portraitMask, CharacterArtSituation.Portrait);

            Assert.That(banner, Is.Not.Null);
            Assert.That(portrait, Is.Not.Null);
            Assert.That(banner.Offset, Is.EqualTo(new Vector2(-5f, 8f)));
            Assert.That(portrait.Offset, Is.EqualTo(new Vector2(10f, 20f)));
            Assert.That(banner.Zoom, Is.Not.EqualTo(portrait.Zoom));

            Object.DestroyImmediate(character);
            Object.DestroyImmediate(portraitMask);
            Object.DestroyImmediate(bannerMask);
        }
    }
}
