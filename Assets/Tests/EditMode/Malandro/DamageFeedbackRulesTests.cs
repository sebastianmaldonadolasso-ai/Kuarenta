using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class DamageFeedbackRulesTests
    {
        [Test]
        public void ParseDamageDealt_ExtractsTeamAmountReason()
        {
            bool us;
            int amount;
            string reason;
            Assert.That(
                HitCalloutRules.TryParseDamageDealt(
                    "Rivales pierde 4 de vida por caída (+2 cadena).",
                    out us, out amount, out reason),
                Is.True);
            Assert.That(us, Is.False);
            Assert.That(amount, Is.EqualTo(4));
            Assert.That(reason, Does.Contain("caída"));
        }

        [Test]
        public void KindFromReason_MapsCaidaLimpiaSuper()
        {
            Assert.That(HitCalloutRules.KindFromDamageReason("caída"), Is.EqualTo(HitCalloutRules.KindCaida));
            Assert.That(HitCalloutRules.KindFromDamageReason("supercaída (+1 cadena)"), Is.EqualTo(HitCalloutRules.KindCaidaHold));
            Assert.That(HitCalloutRules.KindFromDamageReason("limpia"), Is.EqualTo(HitCalloutRules.KindLimpia));
            Assert.That(HitCalloutRules.KindFromDamageReason("veneno"), Is.EqualTo(HitCalloutRules.KindVeneno));
        }

        [Test]
        public void MergeSublabel_CaidaThenLimpia_BecomesCombined()
        {
            Assert.That(
                HitCalloutRules.MergeSublabelKind(HitCalloutRules.KindCaida, HitCalloutRules.KindLimpia),
                Is.EqualTo(HitCalloutRules.KindCaidaYLimpia));
            Assert.That(
                HitCalloutRules.MergeSublabelKind(HitCalloutRules.KindCaidaHold, HitCalloutRules.KindLimpia),
                Is.EqualTo(HitCalloutRules.KindCaidaHoldYLimpia));
        }

        [Test]
        public void CanMerge_OnlyWithinWindowNearDuration()
        {
            float dur = DamageFeedbackMath.CalloutDurationSec;
            float win = DamageFeedbackMath.CalloutMergeWindowSec;
            Assert.That(HitCalloutRules.CanMerge(dur, dur, win), Is.True);
            Assert.That(HitCalloutRules.CanMerge(dur - win * 0.5f, dur, win), Is.True);
            Assert.That(HitCalloutRules.CanMerge(dur - win - 0.05f, dur, win), Is.False);
        }

        [Test]
        public void FormatBreakdown_OnlyWhenExtras()
        {
            Assert.That(HitCalloutRules.FormatCaidaBreakdown(2, 0, 0), Is.EqualTo(string.Empty));
            Assert.That(HitCalloutRules.FormatCaidaBreakdown(2, 0, 2), Is.EqualTo("2 + 2"));
            Assert.That(HitCalloutRules.FormatCaidaBreakdown(4, 5, 1), Is.EqualTo("4 + 5 + 1"));
        }

        [Test]
        public void DeltaAlpha_FadesInLastWindow()
        {
            Assert.That(DamageFeedbackMath.AlphaForTimer(1f, 0.2f), Is.EqualTo(1f));
            Assert.That(DamageFeedbackMath.AlphaForTimer(0.1f, 0.2f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(DamageFeedbackMath.AlphaForTimer(0f, 0.2f), Is.EqualTo(0f));
        }

        [Test]
        public void ScreenChromatic_PeaksAtStartOfShake()
        {
            float peak = ScreenDamageFxMath.ChromaticIntensity(0.2f, 0.2f, 0.55f);
            float mid = ScreenDamageFxMath.ChromaticIntensity(0.1f, 0.2f, 0.55f);
            Assert.That(peak, Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(mid, Is.EqualTo(0.275f).Within(0.001f));
        }

        [Test]
        public void BadgeOffset_MirrorsForRival()
        {
            Assert.That(DamageFeedbackMath.BadgeOffsetXCanvas(true, 1f), Is.EqualTo(195f).Within(0.01f));
            Assert.That(DamageFeedbackMath.BadgeOffsetXCanvas(false, 1f), Is.EqualTo(-195f).Within(0.01f));
        }

        [Test]
        public void GmTimingDefaults_MatchFramesAt60Fps()
        {
            Assert.That(DamageFeedbackMath.DeltaDurationSec, Is.EqualTo(42f / 60f).Within(0.0001f));
            Assert.That(DamageFeedbackMath.CalloutDurationSec, Is.EqualTo(34f / 60f).Within(0.0001f));
            Assert.That(DamageFeedbackMath.ScoreShakeDurationSec, Is.EqualTo(10f / 60f).Within(0.0001f));
            Assert.That(DamageFeedbackMath.CartonDeltaDurationSec, Is.EqualTo(32f / 60f).Within(0.0001f));
        }

        [Test]
        public void FormatDelta_SupportsHealPlusN()
        {
            Assert.That(DamageFeedbackMath.FormatDeltaText(3, true), Is.EqualTo("+3"));
            Assert.That(DamageFeedbackMath.FormatDeltaText(2, false), Is.EqualTo("-2"));
        }

        [Test]
        public void BadgeSize_MatchesGmSpriteNative()
        {
            Assert.That(DamageFeedbackMath.BadgeWidthCanvas(1f), Is.EqualTo(211f).Within(0.01f));
            Assert.That(DamageFeedbackMath.BadgeHeightCanvas(1f), Is.EqualTo(208f).Within(0.01f));
        }

        [Test]
        public void ScoreHitTint_PeaksAtStartOfShake()
        {
            float r, g, b;
            DamageFeedbackMath.ScoreHitTintRgb(0.1667f, 0.1667f, 0.4f, out r, out g, out b);
            Assert.That(r, Is.EqualTo(1f).Within(0.001f));
            Assert.That(g, Is.EqualTo(1f + (160f / 255f - 1f) * 0.4f).Within(0.01f));
            DamageFeedbackMath.ScoreHitTintRgb(0f, 0.1667f, 0.4f, out r, out g, out b);
            Assert.That(r, Is.EqualTo(1f).Within(0.001f));
            Assert.That(g, Is.EqualTo(1f).Within(0.001f));
        }
    }
}
