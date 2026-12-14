using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Paridad GM: orden de fases VFX/banner y resolución de character_id → asiento/retrato.
    /// </summary>
    public sealed class MatchFxMathTests
    {
        [Test]
        public void SuperCaida_Sequence_IsBannerThenImpact()
        {
            IReadOnlyList<MatchFxPhase> seq = MatchFxMath.SequenceFor(MatchFxKind.SuperCaida);
            Assert.That(seq.Count, Is.EqualTo(2));
            Assert.That(seq[0], Is.EqualTo(MatchFxPhase.Banner));
            Assert.That(seq[1], Is.EqualTo(MatchFxPhase.ImpactVfx));
        }

        [Test]
        public void NormalCaida_Sequence_IsImpactOnly_NoBanner()
        {
            IReadOnlyList<MatchFxPhase> seq = MatchFxMath.SequenceFor(MatchFxKind.Caida);
            Assert.That(seq.Count, Is.EqualTo(1));
            Assert.That(seq[0], Is.EqualTo(MatchFxPhase.ImpactVfx));
            Assert.That(ContainsPhase(seq, MatchFxPhase.Banner), Is.False);
        }

        [Test]
        public void Limpia_Sequence_IsBurstWithoutCharacterBanner()
        {
            IReadOnlyList<MatchFxPhase> seq = MatchFxMath.SequenceFor(MatchFxKind.Limpia);
            Assert.That(seq.Count, Is.EqualTo(1));
            Assert.That(seq[0], Is.EqualTo(MatchFxPhase.LimpiaBurst));
            Assert.That(ContainsPhase(seq, MatchFxPhase.Banner), Is.False);
        }

        [Test]
        public void KindFromHold_MapsCorrectly()
        {
            Assert.That(MatchFxMath.KindFromHold(true), Is.EqualTo(MatchFxKind.SuperCaida));
            Assert.That(MatchFxMath.KindFromHold(false), Is.EqualTo(MatchFxKind.Caida));
        }

        [Test]
        public void BannerDuration_MatchesGmEightyFramesAt60Fps()
        {
            Assert.That(MatchFxMath.DefaultBannerDurationSec, Is.EqualTo(80f / 60f).Within(0.0001f));
        }

        [Test]
        public void CaidaVfxSize_IsHalfOfGmNativeSprite()
        {
            float w, h;
            MatchFxMath.CaidaVfxSize(0.5f, out w, out h);
            Assert.That(w, Is.EqualTo(4849f * 0.5f).Within(0.01f));
            Assert.That(h, Is.EqualTo(3179f * 0.5f).Within(0.01f));
            Assert.That(w, Is.GreaterThan(MatchFxMath.RefWidth));
        }

        [Test]
        public void BannerTitleFont_Is200On1080pCanvas()
        {
            Assert.That(MatchFxMath.BannerTitleFontSize(0.5f), Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void LimpiaTitleFont_Is150On1080pCanvas()
        {
            Assert.That(MatchFxMath.LimpiaTitleFontSize(0.5f), Is.EqualTo(150f).Within(0.01f));
        }

        [Test]
        public void DefaultCharacterIds_MatchGmContentInit()
        {
            Assert.That(MatchFxMath.DefaultCharacterIdForSeat(SeatId.Player), Is.EqualTo("player_default"));
            Assert.That(MatchFxMath.DefaultCharacterIdForSeat(SeatId.Partner), Is.EqualTo("partner_default"));
            Assert.That(MatchFxMath.DefaultCharacterIdForSeat(SeatId.RivalA), Is.EqualTo("rival_top_default"));
            Assert.That(MatchFxMath.DefaultCharacterIdForSeat(SeatId.RivalB), Is.EqualTo("rival_bottom_default"));
        }

        [Test]
        public void ResolveCharacterId_PlayerUsesRunOverride()
        {
            string id = MatchFxMath.ResolveCharacterId("player_default", "dante", SeatId.Player);
            Assert.That(id, Is.EqualTo("dante"));
        }

        [Test]
        public void ResolveCharacterId_NonPlayerIgnoresRunOverride()
        {
            string partner = MatchFxMath.ResolveCharacterId("partner_default", "dante", SeatId.Partner);
            Assert.That(partner, Is.EqualTo("partner_default"));
            string rival = MatchFxMath.ResolveCharacterId(null, "dante", SeatId.RivalA);
            Assert.That(rival, Is.EqualTo("rival_top_default"));
        }

        [Test]
        public void SeatAliasForCharacterId_MapsGmDefaults()
        {
            Assert.That(MatchFxMath.SeatAliasForCharacterId("player_default"), Is.EqualTo(SeatId.Player));
            Assert.That(MatchFxMath.SeatAliasForCharacterId("partner_default"), Is.EqualTo(SeatId.Partner));
            Assert.That(MatchFxMath.SeatAliasForCharacterId("rival_top_default"), Is.EqualTo(SeatId.RivalA));
            Assert.That(MatchFxMath.SeatAliasForCharacterId("rival_bottom_default"), Is.EqualTo(SeatId.RivalB));
            Assert.That(MatchFxMath.SeatAliasForCharacterId("dante").HasValue, Is.False);
        }

        [Test]
        public void PortraitResolutionPath_ActingSeatOwnsBanner()
        {
            // Simula: compañero hace super caída → character_id partner_default → Seat.Partner.
            SeatId actor = SeatId.Partner;
            string characterId = MatchFxMath.ResolveCharacterId(null, "dante", actor);
            Assert.That(characterId, Is.EqualTo("partner_default"));
            Assert.That(MatchFxMath.SeatAliasForCharacterId(characterId), Is.EqualTo(SeatId.Partner));

            // Jugador con run Dante → banner de Dante, no el genérico de asiento.
            string playerId = MatchFxMath.ResolveCharacterId("player_default", "dante", SeatId.Player);
            Assert.That(playerId, Is.EqualTo("dante"));
            Assert.That(MatchFxMath.SeatAliasForCharacterId(playerId).HasValue, Is.False);
        }

        [Test]
        public void FrameDuration_At30Fps_MatchesGmPlaybackSpeed()
        {
            Assert.That(MatchFxMath.FrameDurationSec(30f), Is.EqualTo(1f / 30f).Within(0.0001f));
        }

        [Test]
        public void Titles_MatchConfiguredSuperCaidaCopy()
        {
            Assert.That(MatchFxMath.TitleSuperCaida, Is.EqualTo("Super caída!"));
            Assert.That(MatchFxMath.TitleLimpia, Is.EqualTo("LIMPIA"));
        }

        [Test]
        public void ResolveBannerTitle_ConfiguredWins_ElseConstant()
        {
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.SuperCaida, "Hola"),
                Is.EqualTo("Hola"));
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.SuperCaida, null),
                Is.EqualTo("Super caída!"));
            Assert.That(
                MatchFxMath.ResolveBannerTitle(MatchFxKind.Caida, null),
                Is.EqualTo(string.Empty));
        }

        [Test]
        public void ShowsBanner_OnlySuperUnlessLayoutAllowsNormal()
        {
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.SuperCaida, false), Is.True);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Caida, false), Is.False);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Caida, true), Is.True);
            Assert.That(MatchFxMath.ShowsBanner(MatchFxKind.Limpia, true), Is.False);
        }

        [Test]
        public void KnockdownSkipsLeadTravel_OnlyWhenHadKnockdownFx()
        {
            Assert.That(MatchFxMath.KnockdownSkipsLeadTravelToFirstStop(true), Is.True);
            Assert.That(MatchFxMath.KnockdownSkipsLeadTravelToFirstStop(false), Is.False);
        }

        [Test]
        public void ImpactVfxCanvasPos_AddsEditableOffset()
        {
            float x, y;
            MatchFxMath.ImpactVfxCanvasPos(100f, -200f, 12f, -8f, out x, out y);
            Assert.That(x, Is.EqualTo(112f).Within(0.0001f));
            Assert.That(y, Is.EqualTo(-208f).Within(0.0001f));
        }

        [Test]
        public void ImpactSfxDelay_AtFortyPercentOfAnimation()
        {
            float frame = MatchFxMath.FrameDurationSec(30f);
            float delay = MatchFxMath.ImpactSfxDelaySec(10, frame, 0.4f);
            Assert.That(delay, Is.EqualTo(10f * frame * 0.4f).Within(0.0001f));
            Assert.That(MatchFxMath.DefaultCaidaImpactSfxNorm, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void CaptureFlowOrder_IsFxThenLeadThenCarton()
        {
            IReadOnlyList<MatchCaptureFlowStep> flow = MatchFxMath.CaptureFlowOrder();
            Assert.That(flow[0], Is.EqualTo(MatchCaptureFlowStep.Fx));
            Assert.That(flow[1], Is.EqualTo(MatchCaptureFlowStep.LeadCard));
            Assert.That(flow[2], Is.EqualTo(MatchCaptureFlowStep.PackToCarton));
        }

        [Test]
        public void BannerLayerOrder_PortraitOverLabel_NotLabelOverPortrait()
        {
            Assert.That(MatchFxMath.BannerLayerOrderMatches(new[]
            {
                "Banner BG", "Banner Label", "Banner Portrait", "Banner Frame"
            }), Is.True);

            // Bug Play pre-fix: ShowBanner ponía Label index 2 → texto sobre arte.
            Assert.That(MatchFxMath.BannerLayerOrderPutsLabelOverPortrait(new[]
            {
                "Banner BG", "Banner Portrait", "Banner Label", "Banner Frame"
            }), Is.True);
            Assert.That(MatchFxMath.BannerLayerOrderPutsLabelOverPortrait(
                MatchFxMath.BannerLayerOrderBackToFront), Is.False);
        }

        [Test]
        public void BannerMaskSize_Design1920x1080_MatchesFramingCalibration()
        {
            float w, h;
            MatchFxMath.BannerMaskSizeForParent(1920f, 1080f, out w, out h);
            Assert.That(w, Is.EqualTo(768f).Within(0.01f));
            Assert.That(h, Is.EqualTo(472.6631f).Within(0.05f));
        }

        [Test]
        public void BannerMaskSize_WrongParent_DiffersFromDesign_ExplainsCropMismatch()
        {
            float designW, designH, envW, envH;
            MatchFxMath.BannerMaskSizeForParent(1920f, 1080f, out designW, out designH);
            // Prefab Mode Environment típico ≠ MatchCanvas → máscara distinta → Offset absoluto mira otra zona.
            MatchFxMath.BannerMaskSizeForParent(800f, 600f, out envW, out envH);
            Assert.That(envW, Is.EqualTo(320f).Within(0.01f));
            Assert.That(envH, Is.EqualTo(107.8631f).Within(0.05f));
            Assert.That(System.Math.Abs(designW - envW), Is.GreaterThan(100f));
            Assert.That(System.Math.Abs(designH - envH), Is.GreaterThan(100f));
        }

        private static bool ContainsPhase(IReadOnlyList<MatchFxPhase> seq, MatchFxPhase phase)
        {
            for (int i = 0; i < seq.Count; i++)
            {
                if (seq[i] == phase) return true;
            }

            return false;
        }
    }
}
