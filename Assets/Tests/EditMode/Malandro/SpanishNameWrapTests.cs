using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class SpanishNameWrapTests
    {
        [Test]
        public void Ecuadromon_SplitsOnSyllables()
        {
            Assert.That(SpanishNameWrap.Syllables("Ecuadromon"), Is.EqualTo(new[] { "E", "cua", "dro", "mon" }));
            Assert.That(SpanishNameWrap.Syllables("ECUADROMON"), Is.EqualTo(new[] { "E", "CUA", "DRO", "MON" }));
        }

        [Test]
        public void Diphthong_StaysTogetherUnlessAccentMakesHiatus()
        {
            Assert.That(SpanishNameWrap.Syllables("cielo"), Is.EqualTo(new[] { "cie", "lo" }));
            Assert.That(SpanishNameWrap.Syllables("aire"), Is.EqualTo(new[] { "ai", "re" }));
            Assert.That(SpanishNameWrap.Syllables("país"), Is.EqualTo(new[] { "pa", "ís" }));
        }

        [Test]
        public void Wrap_MovesWholeWordBeforeBreakingIt()
        {
            string wrapped = SpanishNameWrap.Wrap("Tazo de Ecuadromon", 12f, value => value.Length);
            Assert.That(wrapped, Is.EqualTo("Tazo de\nEcuadromon"));
        }

        [Test]
        public void Wrap_BreaksLongWordOnlyBetweenSyllables()
        {
            string wrapped = SpanishNameWrap.Wrap("Ecuadromon", 7f, value => value.Length);
            Assert.That(wrapped, Is.EqualTo("Ecuadro\nmon"));
            StringAssert.DoesNotContain("Ecuadrom\n", wrapped);
        }
    }
}
