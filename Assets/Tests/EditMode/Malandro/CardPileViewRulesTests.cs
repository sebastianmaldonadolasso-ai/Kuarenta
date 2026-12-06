using Malandro.Core;
using Malandro.Presentation;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Reglas de presentación del montón (sin Scene/Play).
    /// </summary>
    public sealed class CardPileViewRulesTests
    {
        [Test]
        public void CountLabel_ShouldStayHiddenByDefault()
        {
            Assert.That(CardPileView.DefaultShowCountLabel, Is.False);
        }

        [Test]
        public void LayoutDefaultFrame_EnclosesTypicalCard()
        {
            float cardSize = 450f * 0.5f;
            Assert.That(CardPileMath.DefaultFrameWidthCanvas, Is.GreaterThan(cardSize));
            Assert.That(CardPileMath.DefaultFrameHeightCanvas, Is.GreaterThan(cardSize * 0.9f));
        }
    }
}
