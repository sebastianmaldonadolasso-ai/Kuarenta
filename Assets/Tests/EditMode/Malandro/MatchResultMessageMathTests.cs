using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchResultMessageMathTests
    {
        [Test]
        public void FallbackFor_MatchesHistoricalEndMatchCopy()
        {
            Assert.That(
                MatchResultMessageMath.FallbackFor(MatchResult.Victory),
                Is.EqualTo("¡Victoria! Los rivales se quedaron sin vida."));
            Assert.That(
                MatchResultMessageMath.FallbackFor(MatchResult.Defeat),
                Is.EqualTo("Derrota. Tu equipo se quedó sin vida."));
        }

        [Test]
        public void Pick_EmptyPool_ReturnsFallback()
        {
            int chosen;
            string text = MatchResultMessageMath.Pick(
                new string[0],
                "FALLBACK",
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("FALLBACK"));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void Pick_NullPool_ReturnsFallback()
        {
            int chosen;
            string text = MatchResultMessageMath.Pick(
                null,
                "FALLBACK",
                3,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("FALLBACK"));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void Pick_OnlyWhitespaceEntries_ReturnsFallback()
        {
            int chosen;
            string text = MatchResultMessageMath.Pick(
                new[] { "  ", "", null },
                "FALLBACK",
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("FALLBACK"));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void Pick_SingleEntry_AlwaysThatEntry()
        {
            int chosen;
            string text = MatchResultMessageMath.Pick(
                new[] { "unico" },
                "FALLBACK",
                0,
                max => 99,
                out chosen);
            Assert.That(text, Is.EqualTo("unico"));
            Assert.That(chosen, Is.EqualTo(0));
        }

        [Test]
        public void Pick_AvoidsLastIndex_WhenMultiple()
        {
            var pool = new List<string> { "A", "B", "C" };
            int chosen;
            // nextExclusive always returns 0 → first candidate after excluding lastIndex=0 → "B"
            string text = MatchResultMessageMath.Pick(
                pool,
                "FALLBACK",
                lastIndex: 0,
                nextExclusive: max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("B"));
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void Pick_UsesInjectedRng()
        {
            var pool = new[] { "A", "B", "C" };
            int chosen;
            string text = MatchResultMessageMath.Pick(
                pool,
                "FALLBACK",
                lastIndex: -1,
                nextExclusive: max => 2,
                out chosen);
            Assert.That(text, Is.EqualTo("C"));
            Assert.That(chosen, Is.EqualTo(2));
        }

        [Test]
        public void PickForResult_RoutesVictoryAndDefeatPools()
        {
            int chosen;
            string win = MatchResultMessageMath.PickForResult(
                MatchResult.Victory,
                new[] { "V1" },
                new[] { "D1" },
                -1,
                -1,
                max => 0,
                out chosen);
            Assert.That(win, Is.EqualTo("V1"));
            Assert.That(chosen, Is.EqualTo(0));

            string loss = MatchResultMessageMath.PickForResult(
                MatchResult.Defeat,
                new[] { "V1" },
                new[] { "D1", "D2" },
                -1,
                0,
                max => 0,
                out chosen);
            Assert.That(loss, Is.EqualTo("D2"));
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void PickForResult_None_ReturnsEmpty()
        {
            int chosen;
            string text = MatchResultMessageMath.PickForResult(
                MatchResult.None,
                new[] { "V" },
                new[] { "D" },
                -1,
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo(string.Empty));
            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void MigrateLegacyLineIntoPool_EmptyPool_BecomesSingleEntry()
        {
            string cleared;
            string[] pool = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                new string[0],
                "  hola  ",
                out cleared);
            Assert.That(pool, Is.EqualTo(new[] { "hola" }));
            Assert.That(cleared, Is.EqualTo(string.Empty));
        }

        [Test]
        public void MigrateLegacyLineIntoPool_PrependsWhenMissing()
        {
            string cleared;
            string[] pool = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                new[] { "ya habia" },
                "nuevo",
                out cleared);
            Assert.That(pool, Is.EqualTo(new[] { "nuevo", "ya habia" }));
            Assert.That(cleared, Is.EqualTo(string.Empty));
        }

        [Test]
        public void MigrateLegacyLineIntoPool_DoesNotDuplicate()
        {
            string cleared;
            string[] original = { "mismo" };
            string[] pool = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                original,
                "mismo",
                out cleared);
            Assert.That(pool, Is.SameAs(original));
            Assert.That(cleared, Is.EqualTo(string.Empty));
        }

        [Test]
        public void MigrateLegacyLineIntoPool_BlankLegacy_LeavesPool()
        {
            string cleared;
            string[] original = { "A" };
            string[] pool = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                original,
                "   ",
                out cleared);
            Assert.That(pool, Is.SameAs(original));
            Assert.That(cleared, Is.EqualTo(string.Empty));
        }

        [Test]
        public void PickWithFallbacks_UsesCharacterPoolFirst()
        {
            int chosen;
            string text = MatchResultMessageMath.PickWithFallbacks(
                MatchResult.Victory,
                new[] { "char" },
                new[] { "global" },
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("char"));
            Assert.That(chosen, Is.EqualTo(0));
        }

        [Test]
        public void PickWithFallbacks_UsesGlobalWhenCharacterEmpty()
        {
            int chosen;
            string text = MatchResultMessageMath.PickWithFallbacks(
                MatchResult.Defeat,
                new string[0],
                new[] { "global-defeat" },
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo("global-defeat"));
        }

        [Test]
        public void PickWithFallbacks_UsesHistoricalFallbackWhenBothEmpty()
        {
            int chosen;
            string text = MatchResultMessageMath.PickWithFallbacks(
                MatchResult.Victory,
                null,
                null,
                -1,
                max => 0,
                out chosen);
            Assert.That(text, Is.EqualTo(MatchResultMessageMath.FallbackVictory));
            Assert.That(chosen, Is.EqualTo(-1));
        }
    }
}
