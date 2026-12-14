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
    }
}
