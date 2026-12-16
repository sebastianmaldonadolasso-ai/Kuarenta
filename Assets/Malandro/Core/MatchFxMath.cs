using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Paridad GM de VFX/banners de caída, super caída y limpia
    /// (<c>obj_vfx_caida</c>, banner 4K en <c>Draw_0</c>, <c>iniciarVfxLimpia</c>).
    /// Tamaños relativos a canvas 1920×1080 (= room GM 3840×2160 ×0.5).
    /// </summary>
    public enum MatchFxKind
    {
        Caida,
        SuperCaida,
        Limpia
    }

    public enum MatchFxPhase
    {
        /// <summary>Banner full-bleed (solo HOLD / super caída).</summary>
        Banner,
        /// <summary>Sprite animado de impacto en mesa (caída / super).</summary>
        ImpactVfx,
        /// <summary>Destellos + texto LIMPIA centrado.</summary>
        LimpiaBurst
    }

    /// <summary>Orden de presentación de una captura con caída (GM obj_vfx_caida → cartas → cartón).</summary>
    public enum MatchCaptureFlowStep
    {
        Fx,
        LeadCard,
        PackToCarton
    }


    public static class MatchFxMath
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        /// <summary>
        /// Sorting Order del Canvas de FX Overlay (Override Sorting).
        /// Por encima de Pile Us/Them / HUD del MatchCanvas (sorting 0).
        /// </summary>
        public const int DefaultFxOverlaySortingOrder = 100;

        /// <summary>GM <c>fin_ronda_banner_duracion * 2/3</c> = 80 frames @ 60 fps.</summary>
        public const float DefaultBannerDurationSec = 80f / 60f;

        /// <summary>Playback speed for the normal fall effect.</summary>
        public const float DefaultCaidaFrameFps = 24f;
        /// <summary>Playback speed for the super fall effect.</summary>
        public const float DefaultSuperCaidaFrameFps = 24f;

        /// <summary>GM <c>limpia_vfx_duracion = room_speed * 1.5</c>.</summary>
        public const float DefaultLimpiaDurationSec = 1.5f;

        /// <summary>GM <c>ROUND_BANNER_FONT_PX</c> / <c>CAIDA_FONT_PX</c>.</summary>
        public const float GmBannerFontPx = 200f;

        /// <summary>GM <c>draw_text_transformed(..., 2, 2)</c> en banner super caída.</summary>
        public const float GmBannerTextScale = 2f;

        /// <summary>GM <c>draw_text_transformed(..., 1.5, 1.5)</c> en limpia.</summary>
        public const float GmLimpiaTextScale = 1.5f;

        /// <summary>GM sprite nativo <c>vfx_caida</c> 4849×3179 en room 4K.</summary>
        public const float GmCaidaSpriteW = 4849f;
        public const float GmCaidaSpriteH = 3179f;

        /// <summary>GM <c>limpia_vfx_spawn_half_*</c> = room * 0.28.</summary>
        public const float GmLimpiaSpawnHalfNorm = 0.28f;

        /// <summary>GM <c>limpia_vfx_scale_min/max</c> sobre sprite 800×800.</summary>
        public const float GmLimpiaParticleScaleMin = 0.18f;
        public const float GmLimpiaParticleScaleMax = 0.52f;
        public const float GmLimpiaSpriteSize = 800f;

        /// <summary>Título default del banner de Super caída (editable en Banner Label / BannerSet).</summary>
        public const string TitleSuperCaida = "Super caída!";
        public const string TitleLimpia = "LIMPIA";

        /// <summary>
        /// Título a mostrar: el del set (Inspector) gana; si vacío, constante de Super caída.
        /// </summary>
        public static string ResolveBannerTitle(MatchFxKind kind, string configuredTitle)
        {
            if (!string.IsNullOrEmpty(configuredTitle))
                return configuredTitle;
            return kind == MatchFxKind.SuperCaida ? TitleSuperCaida : string.Empty;
        }

        /// <summary>Banner solo en Super caída salvo que layout pida banner en caída normal.</summary>
        public static bool ShowsBanner(MatchFxKind kind, bool bannerOnNormalCaida)
        {
            if (kind == MatchFxKind.SuperCaida) return true;
            if (kind == MatchFxKind.Caida) return bannerOnNormalCaida;
            return false;
        }

        public const string IdPlayerDefault = "player_default";
        public const string IdPartnerDefault = "partner_default";
        public const string IdRivalTopDefault = "rival_top_default";
        public const string IdRivalBottomDefault = "rival_bottom_default";

        /// <summary>
        /// Orden GM: HOLD → banner luego VFX; caída normal → solo VFX; limpia → burst (sin banner de personaje).
        /// </summary>
        public static IReadOnlyList<MatchFxPhase> SequenceFor(MatchFxKind kind)
        {
            switch (kind)
            {
                case MatchFxKind.SuperCaida:
                    return new[] { MatchFxPhase.Banner, MatchFxPhase.ImpactVfx };
                case MatchFxKind.Limpia:
                    return new[] { MatchFxPhase.LimpiaBurst };
                default:
                    return new[] { MatchFxPhase.ImpactVfx };
            }
        }

        public static MatchFxKind KindFromHold(bool fromHold)
        {
            return fromHold ? MatchFxKind.SuperCaida : MatchFxKind.Caida;
        }

        /// <summary>
        /// True si la captura debe esperar FX de <b>caída/supercaída</b> antes del vuelo.
        /// La limpia NO espera: cartas primero, FX después (GM obj_animacion_captura / vfx_caida).
        /// </summary>
        public static bool CaptureWaitsForKnockdownFx(bool hasPendingKnockdownFx)
        {
            return hasPendingKnockdownFx;
        }

        /// <summary>Compat: solo knockdown bloquea; limpia sola no.</summary>
        public static bool CaptureWaitsForFx(bool hasPendingKnockdownFx)
        {
            return CaptureWaitsForKnockdownFx(hasPendingKnockdownFx);
        }

        /// <summary>
        /// Flujo visual GM de una caída: FX primero, luego aparece la carta que cae, luego el paquete al cartón.
        /// </summary>
        public static IReadOnlyList<MatchCaptureFlowStep> CaptureFlowOrder()
        {
            return new[]
            {
                MatchCaptureFlowStep.Fx,
                MatchCaptureFlowStep.LeadCard,
                MatchCaptureFlowStep.PackToCarton
            };
        }

        /// <summary>
        /// En caída/supercaída la carta jugada no viaja: aparece en el objetivo al impacto.
        /// </summary>
        public static bool KnockdownSkipsLeadTravelToFirstStop(bool hadKnockdownFx)
        {
            return hadKnockdownFx;
        }

        /// <summary>Posición canvas del VFX = carta objetivo + offset editable.</summary>
        public static void ImpactVfxCanvasPos(float targetX, float targetY, float offsetX, float offsetY,
            out float x, out float y)
        {
            x = targetX + offsetX;
            y = targetY + offsetY;
        }

        /// <summary>
        /// Momento del SFX de impacto dentro de la animación (0 = inicio, 1 = fin). Default ~0.4.
        /// </summary>
        public const float DefaultCaidaImpactSfxNorm = 0.4f;

        public static float ImpactSfxDelaySec(int frameCount, float frameDurationSec, float impactNorm)
        {
            float n = impactNorm;
            if (n < 0f) n = 0f;
            if (n > 1f) n = 1f;
            int frames = frameCount > 0 ? frameCount : 1;
            float dur = frameDurationSec > 0f ? frameDurationSec : FrameDurationSec(DefaultCaidaFrameFps);
            return frames * dur * n;
        }

        /// <summary>
        /// Flujo limpia (sin caída): lead → paquete (mesa vacía) → FX limpia.
        /// </summary>
        public static IReadOnlyList<MatchCaptureFlowStep> LimpiaFlowOrder()
        {
            return new[]
            {
                MatchCaptureFlowStep.LeadCard,
                MatchCaptureFlowStep.PackToCarton,
                MatchCaptureFlowStep.Fx
            };
        }

        /// <summary>Solo el jugador anima la carta grande al hold; rival/compañero usan panel hold.</summary>
        public static bool ShowsHoldCardFlight(SeatId seat)
        {
            return seat == SeatId.Player;
        }


        /// <summary>Tamaño visual del VFX de caída en canvas 1920×1080 (GM × gmScale).</summary>
        public static void CaidaVfxSize(float gmScale, out float width, out float height)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            width = GmCaidaSpriteW * s;
            height = GmCaidaSpriteH * s;
        }

        /// <summary>Font size Unity para título del banner (GM 200px × scale 2 × gmScale).</summary>
        public static float BannerTitleFontSize(float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            return GmBannerFontPx * GmBannerTextScale * s;
        }

        /// <summary>Font size Unity para LIMPIA (GM 200px × scale 1.5 × gmScale).</summary>
        public static float LimpiaTitleFontSize(float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            return GmBannerFontPx * GmLimpiaTextScale * s;
        }

        /// <summary>Margen derecho del texto del banner (GM <c>max(48, round(room_w*0.065))</c> ×0.5 → canvas).</summary>
        public static float BannerTextRightMargin(float canvasWidth)
        {
            float w = canvasWidth > 0f ? canvasWidth : RefWidth;
            // En room 4K: max(48, 0.065*rw); en canvas 1080p (=×0.5): max(24, 0.065*cw).
            float margin = w * 0.065f;
            float minMargin = 24f * (w / RefWidth);
            if (minMargin < 24f) minMargin = 24f;
            return margin < minMargin ? minMargin : margin;
        }

        public static float FrameDurationSec(float fps)
        {
            float f = fps > 0f ? fps : DefaultCaidaFrameFps;
            return 1f / f;
        }

        /// <summary>IDs GM de <c>global.content.characters</c> / battle_cast por asiento.</summary>
        public static string DefaultCharacterIdForSeat(SeatId seat)
        {
            switch (seat)
            {
                case SeatId.Partner: return IdPartnerDefault;
                case SeatId.RivalA: return IdRivalTopDefault;
                case SeatId.RivalB: return IdRivalBottomDefault;
                default: return IdPlayerDefault;
            }
        }

        /// <summary>
        /// Resuelve el character_id efectivo: override de run/selección, si no el del asiento.
        /// </summary>
        public static string ResolveCharacterId(string seatCharacterId, string runPlayerOverride, SeatId seat)
        {
            if (seat == SeatId.Player && !string.IsNullOrEmpty(runPlayerOverride))
                return runPlayerOverride;
            if (!string.IsNullOrEmpty(seatCharacterId))
                return seatCharacterId;
            return DefaultCharacterIdForSeat(seat);
        }

        /// <summary>
        /// Asiento por defecto asociado a un character_id de contentInit (null si es ID de run/extra).
        /// </summary>
        public static SeatId? SeatAliasForCharacterId(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            if (characterId == IdPlayerDefault) return SeatId.Player;
            if (characterId == IdPartnerDefault) return SeatId.Partner;
            if (characterId == IdRivalTopDefault) return SeatId.RivalA;
            if (characterId == IdRivalBottomDefault) return SeatId.RivalB;
            return null;
        }

        /// <summary>
        /// Orden de hermanos del banner (atrás→adelante). Portrait encima del texto.
        /// Prefab Mode y Play deben coincidir; no poner Label sobre Portrait.
        /// </summary>
        public static readonly string[] BannerLayerOrderBackToFront =
        {
            "Banner BG",
            "Banner Label",
            "Banner Portrait",
            "Banner Frame"
        };

        /// <summary>
        /// Tamaño efectivo de Banner Mask con anchors Rect-tool del prefab
        /// (min 0.08/0.12, max 0.48/0.88, sizeDelta y=-348.1369).
        /// </summary>
        public static void BannerMaskSizeForParent(
            float parentWidth,
            float parentHeight,
            out float maskWidth,
            out float maskHeight)
        {
            maskWidth = (0.48f - 0.08f) * parentWidth;
            maskHeight = (0.88f - 0.12f) * parentHeight - 348.1369f;
        }

        /// <summary>
        /// True si el orden de nombres (atrás→adelante) coincide con BannerLayerOrderBackToFront.
        /// </summary>
        public static bool BannerLayerOrderMatches(string[] siblingNamesBackToFront)
        {
            if (siblingNamesBackToFront == null
                || siblingNamesBackToFront.Length != BannerLayerOrderBackToFront.Length)
                return false;
            for (int i = 0; i < BannerLayerOrderBackToFront.Length; i++)
            {
                if (siblingNamesBackToFront[i] != BannerLayerOrderBackToFront[i])
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Orden incorrecto que ShowBanner aplicaba antes (Label sobre Portrait).
        /// </summary>
        public static bool BannerLayerOrderPutsLabelOverPortrait(string[] siblingNamesBackToFront)
        {
            if (siblingNamesBackToFront == null || siblingNamesBackToFront.Length < 3)
                return false;
            // BG, Portrait, Label, Frame
            return siblingNamesBackToFront[0] == "Banner BG"
                   && siblingNamesBackToFront[1] == "Banner Portrait"
                   && siblingNamesBackToFront[2] == "Banner Label";
        }
    }
}
