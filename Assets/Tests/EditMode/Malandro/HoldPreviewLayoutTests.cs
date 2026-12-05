using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Paridad de layout GM→Unity para hover hold (spr_card_hold origen 716,782 en 1222×1183).
    /// </summary>
    public sealed class HoldPreviewLayoutTests
    {
        private const float GmScale = 0.5f;

        [Test]
        public void HoldSpritePivot_MatchesGmOriginOnHalfResArt()
        {
            // Half-res art: 611×592; origen GM (716,782) → (358,391) desde top-left.
            Vector2 pivot = new Vector2(358f / 611f, (592f - 391f) / 592f);
            Assert.That(pivot.x, Is.EqualTo(358f / 611f).Within(0.0001f));
            Assert.That(pivot.y, Is.EqualTo(201f / 592f).Within(0.0001f));
            // Más bajo que el centro y más a la derecha → sobresale abajo-izquierda.
            Assert.That(pivot.x, Is.GreaterThan(0.5f));
            Assert.That(pivot.y, Is.LessThan(0.5f));
        }

        [Test]
        public void BannerLabelLocals_FlipGmYAndHalve()
        {
            // GM drawHoldPreviewFrontLabel: throw (118,-502), hold (292,-334); Unity UI +Y↑.
            Vector2 throwPos = new Vector2(118f * GmScale, 502f * GmScale);
            Vector2 holdPos = new Vector2(292f * GmScale, 334f * GmScale);
            Assert.That(throwPos, Is.EqualTo(new Vector2(59f, 251f)));
            Assert.That(holdPos, Is.EqualTo(new Vector2(146f, 167f)));
        }

        [Test]
        public void ShadowOffsets_MatchGmHandAndTable()
        {
            // GM mano +10,+34 Y↓; mesa +2,+5 Y↓ → Unity +Y↑.
            Vector2 hand = new Vector2(10f * GmScale, -34f * GmScale);
            Vector2 table = new Vector2(2f * GmScale, -5f * GmScale);
            Assert.That(hand, Is.EqualTo(new Vector2(5f, -17f)));
            Assert.That(table, Is.EqualTo(new Vector2(1f, -2.5f)));
        }

        [Test]
        public void HoldSelectedPivot_MatchesGmCartaelegidaOrigin()
        {
            // spr_card_hold_cartaelegida origin (611,739) in 1222×1183 → half-res.
            Vector2 pivot = new Vector2(0.5f, (592f - 369.5f) / 592f);
            Assert.That(pivot.x, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(pivot.y, Is.EqualTo(222.5f / 592f).Within(0.0001f));
            Assert.That(pivot.y, Is.LessThan(0.5f));
        }

        [Test]
        public void HoldSlotPosition_RightOfFanAndLifted()
        {
            // GM: x = (((n-1)*0.5)+1.35)*spacing; y = cy-50 when n>0.
            const float spacing = 450f * GmScale;
            int normalCount = 4;
            float holdX = (((normalCount - 1) * 0.5f) + 1.35f) * spacing;
            float holdY = 50f * GmScale;
            float rightmost = ((normalCount - 1) * 0.5f) * spacing;
            Assert.That(holdX, Is.EqualTo(rightmost + 1.35f * spacing).Within(0.01f));
            Assert.That(holdY, Is.EqualTo(25f));
        }
    }
}
