using System;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Hold: una sola llama por CardId. Captura: FX antes del vuelo. Shake: math GM.
    /// </summary>
    public sealed class HandHoldAndCaptureFlowTests
    {
        [Test]
        public void HoldFlags_ByCardId_NotByHandIndex()
        {
            // Hand order: hold primero. Visuals order: normales luego hold (como RefreshHand).
            Guid holdId = Guid.NewGuid();
            Guid otherId = Guid.NewGuid();
            Guid[] handIds = { holdId, otherId };
            bool[] handHold = { true, false };
            Guid[] visualIds = { otherId, holdId };
            bool[] visualHold = new bool[2];

            int flames = HandHoldVisualMath.ApplyHoldFlagsByCardId(visualIds, visualHold, handIds, handHold);

            Assert.That(flames, Is.EqualTo(1));
            Assert.That(visualHold[0], Is.False, "La carta normal no debe heredar InHold por índice");
            Assert.That(visualHold[1], Is.True, "Solo la carta en hold muestra llama");
            Assert.That(HandHoldVisualMath.IsValidHoldFlameCount(flames), Is.True);
        }

        [Test]
        public void HoldFlags_IndexMismatch_WouldHaveLookedLikeTwoFlamesWithoutFix()
        {
            // Demuestra el bug: mapear Hand[i]→Visual[i] marca mal la normal y apaga el hold.
            Guid holdId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            Guid otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
            Guid[] handIds = { holdId, otherId };
            bool[] handHold = { true, false };
            // Visuals: [other, hold] — orden de abanico.
            bool buggyOther = handHold[0]; // true si se usa índice 0
            bool buggyHold = handHold[1];  // false
            Assert.That(buggyOther && !buggyHold, Is.True);

            bool[] fixedHold = new bool[2];
            HandHoldVisualMath.ApplyHoldFlagsByCardId(
                new[] { otherId, holdId }, fixedHold, handIds, handHold);
            Assert.That(fixedHold[0], Is.False);
            Assert.That(fixedHold[1], Is.True);
        }

        [Test]
        public void CaptureFlow_IsFxThenLeadThenPack()
        {
            var order = MatchFxMath.CaptureFlowOrder();
            Assert.That(order.Count, Is.EqualTo(3));
            Assert.That(order[0], Is.EqualTo(MatchCaptureFlowStep.Fx));
            Assert.That(order[1], Is.EqualTo(MatchCaptureFlowStep.LeadCard));
            Assert.That(order[2], Is.EqualTo(MatchCaptureFlowStep.PackToCarton));
        }

        [Test]
        public void LimpiaFlow_IsLeadThenPackThenFx()
        {
            var order = MatchFxMath.LimpiaFlowOrder();
            Assert.That(order.Count, Is.EqualTo(3));
            Assert.That(order[0], Is.EqualTo(MatchCaptureFlowStep.LeadCard));
            Assert.That(order[1], Is.EqualTo(MatchCaptureFlowStep.PackToCarton));
            Assert.That(order[2], Is.EqualTo(MatchCaptureFlowStep.Fx));
            Assert.That(order[0], Is.Not.EqualTo(MatchFxMath.CaptureFlowOrder()[0]));
        }

        [Test]
        public void CaptureWaitsForKnockdownFx_NotForLimpiaAlone()
        {
            Assert.That(MatchFxMath.CaptureWaitsForKnockdownFx(true), Is.True);
            Assert.That(MatchFxMath.CaptureWaitsForKnockdownFx(false), Is.False);
            Assert.That(MatchFxMath.CaptureWaitsForFx(false), Is.False);
        }

        [Test]
        public void HoldCardFlight_OnlyForPlayer()
        {
            Assert.That(MatchFxMath.ShowsHoldCardFlight(SeatId.Player), Is.True);
            Assert.That(MatchFxMath.ShowsHoldCardFlight(SeatId.Partner), Is.False);
            Assert.That(MatchFxMath.ShowsHoldCardFlight(SeatId.RivalA), Is.False);
            Assert.That(MatchFxMath.ShowsHoldCardFlight(SeatId.RivalB), Is.False);
        }

        [Test]
        public void TableShake_PlayerDamageDetection()
        {
            Assert.That(TableShakeMath.ShouldShakeForPlayerDamage("Nosotros pierde 2 de vida por caída."), Is.True);
            Assert.That(TableShakeMath.ShouldShakeForPlayerDamage("Nosotros pierde 4 de vida por supercaída."), Is.True);
            Assert.That(TableShakeMath.ShouldShakeForPlayerDamage("Rivales pierde 2 de vida por caída."), Is.False);
            Assert.That(TableShakeMath.ShouldShakeForPlayerDamage("Nosotros pierde 2 de vida por limpia."), Is.False);
        }

        [Test]
        public void TableShake_ForceDecaysWithTimer()
        {
            float full = TableShakeMath.CurrentForce(7f, 0.3f, 0.3f);
            float half = TableShakeMath.CurrentForce(7f, 0.15f, 0.3f);
            float none = TableShakeMath.CurrentForce(7f, 0f, 0.3f);
            Assert.That(full, Is.EqualTo(7f).Within(0.001f));
            Assert.That(half, Is.EqualTo(3.5f).Within(0.001f));
            Assert.That(none, Is.EqualTo(0f));
        }

        [Test]
        public void TableShake_DefaultsMatchGmBkMesa()
        {
            Assert.That(TableShakeMath.IntensityCaidaGm, Is.EqualTo(14f));
            Assert.That(TableShakeMath.IntensitySuperCaidaGm, Is.EqualTo(28f));
            Assert.That(TableShakeMath.DurationCaidaSec, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(TableShakeMath.DurationSuperCaidaSec, Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(TableShakeMath.IntensityFor(false, 0.5f), Is.EqualTo(7f).Within(0.001f));
            Assert.That(TableShakeMath.IntensityFor(true, 0.5f), Is.EqualTo(14f).Within(0.001f));
        }

        [Test]
        public void TableShake_AxisOffset_ScalesNoise()
        {
            Assert.That(TableShakeMath.AxisOffset(10f, 1f), Is.EqualTo(10f));
            Assert.That(TableShakeMath.AxisOffset(10f, -0.5f), Is.EqualTo(-5f));
        }
    }
}
