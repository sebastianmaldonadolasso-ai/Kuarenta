using System;

namespace Malandro.Core
{
    /// <summary>Situaciones de arte del personaje (extensible vía string key).</summary>
    public enum CharacterArtSituation
    {
        Portrait = 0,
        Hold = 1,
        Caida = 2,
        SuperCaida = 3,
        FinPartidaVictoria = 4,
        FinPartidaDerrota = 5,
        /// <summary>Portrait en asiento rival (Them: RivalA/RivalB). Fallback a Portrait si no hay entrada.</summary>
        PortraitRival = 6
    }

    /// <summary>Encuadre por personaje+máscara: offset, zoom, rotación y flips.</summary>
    public struct ArtFraming
    {
        public float OffsetX;
        public float OffsetY;
        public float Zoom;
        /// <summary>Rotación Z en grados (sentido antihorario Unity).</summary>
        public float RotationDegrees;
        public bool FlipX;
        public bool FlipY;

        public static ArtFraming Default
        {
            get
            {
                return new ArtFraming
                {
                    OffsetX = 0f,
                    OffsetY = 0f,
                    Zoom = 1f,
                    RotationDegrees = 0f,
                    FlipX = false,
                    FlipY = false
                };
            }
        }

        public static ArtFraming ClampZoom(ArtFraming framing, float minZoom, float maxZoom)
        {
            float z = framing.Zoom;
            if (z < minZoom) z = minZoom;
            if (z > maxZoom) z = maxZoom;
            framing.Zoom = z;
            return framing;
        }
    }

    public static class CharacterArtMath
    {
        public const float MinZoom = 0.1f;
        public const float MaxZoom = 8f;

        public static string SituationKey(CharacterArtSituation situation)
        {
            return situation.ToString();
        }

        /// <summary>
        /// PreviewSituation del Banner Mask (SuperCaidaBanner); distinto del Portrait de asiento.
        /// </summary>
        public static bool IsBannerMaskPreviewSituation(CharacterArtSituation previewSituation)
        {
            return previewSituation == CharacterArtSituation.SuperCaida;
        }

        /// <summary>
        /// True solo si la vista Scene/Prefab coincide con la situación del framing editado.
        /// Portrait no debe tomar Art del Banner Mask (SuperCaida) ni al revés.
        /// </summary>
        public static bool PreviewSituationMatchesFraming(
            CharacterArtSituation viewPreviewSituation,
            CharacterArtSituation framingSituation)
        {
            return PreviewSituationMatchesFraming(
                viewPreviewSituation, framingSituation, allowRivalSeatFallbackToPortrait: false);
        }

        /// <summary>
        /// Como la sobrecarga simple, más: si se edita framing Portrait y el asiento rival
        /// aplica PortraitRival, permitir match cuando no hay MaskFraming PortraitRival propio
        /// (runtime cae al Portrait — sin esto la previa dice «Sin Mask vivo» en RivalA/B).
        /// </summary>
        public static bool PreviewSituationMatchesFraming(
            CharacterArtSituation viewPreviewSituation,
            CharacterArtSituation framingSituation,
            bool allowRivalSeatFallbackToPortrait)
        {
            if (viewPreviewSituation == framingSituation) return true;
            if (!allowRivalSeatFallbackToPortrait) return false;
            if (IsBannerMaskPreviewSituation(viewPreviewSituation)
                || IsBannerMaskPreviewSituation(framingSituation))
                return false;
            return framingSituation == CharacterArtSituation.Portrait
                && viewPreviewSituation == CharacterArtSituation.PortraitRival;
        }

        /// <summary>
        /// Tras Stop, el Art vivo de Scene/Prefab no debe mandar sobre la previa
        /// si difiere del framing de la ficha (p. ej. valores de Play persistidos).
        /// </summary>
        public static bool ShouldIgnoreLiveSceneArtForPreview(
            bool hasMatchingSituationView,
            bool liveArtDiffersFromFraming)
        {
            if (!hasMatchingSituationView) return true;
            return liveArtDiffersFromFraming;
        }

        public static bool TryParseSituationKey(string key, out CharacterArtSituation situation)
        {
            situation = CharacterArtSituation.Portrait;
            if (string.IsNullOrWhiteSpace(key)) return false;
            return Enum.TryParse(key.Trim(), true, out situation);
        }

        public enum ArtResolveKind
        {
            None = 0,
            HoldArt = 1,
            LegacyPortraitHold = 2,
            SituationOverride = 3,
            MasterArt = 4,
            LegacyPortrait = 5
        }

        /// <summary>
        /// Vista previa de Hold Art en el editor: solo con el toggle activo y
        /// fuera de Play (no afecta builds ni runtime).
        /// </summary>
        public static bool UseHoldArtForEditorPreview(bool holdPreviewToggled, bool applicationIsPlaying)
        {
            return holdPreviewToggled && !applicationIsPlaying;
        }

        /// <summary>
        /// Resolución pura: hold → HoldArt (o PortraitHold legacy); si no,
        /// override de situación; si vacío → MasterArt; si no → Portrait legacy.
        /// </summary>
        public static ArtResolveKind ResolveArtKind(
            bool holdActive,
            bool hasHoldArt,
            bool hasLegacyPortraitHold,
            bool hasSituationOverride,
            bool hasMasterArt,
            bool hasLegacyPortrait)
        {
            if (holdActive)
            {
                if (hasHoldArt) return ArtResolveKind.HoldArt;
                if (hasLegacyPortraitHold) return ArtResolveKind.LegacyPortraitHold;
            }

            if (hasSituationOverride) return ArtResolveKind.SituationOverride;
            if (hasMasterArt) return ArtResolveKind.MasterArt;
            if (hasLegacyPortrait) return ArtResolveKind.LegacyPortrait;
            return ArtResolveKind.None;
        }

        /// <summary>
        /// Resuelve qué arte usar: Hold fuerza HoldArt si hay; si no, override de situación;
        /// si vacío, MasterArt. portraitIndex elige entre varios portraits override.
        /// </summary>
        public static string ResolveArtSourceLabel(
            bool holdActive,
            bool hasHoldArt,
            bool hasSituationOverride,
            bool hasMasterArt,
            int portraitCount,
            int portraitIndex)
        {
            ArtResolveKind kind = ResolveArtKind(
                holdActive,
                hasHoldArt,
                false,
                hasSituationOverride,
                hasMasterArt,
                false);
            switch (kind)
            {
                case ArtResolveKind.HoldArt: return "HoldArt";
                case ArtResolveKind.SituationOverride: return "SituationOverride";
                case ArtResolveKind.MasterArt: return "MasterArt";
                default: return "None";
            }
        }

        public static int ClampPortraitIndex(int index, int portraitCount)
        {
            if (portraitCount <= 0) return 0;
            if (index < 0) return 0;
            if (index >= portraitCount) return portraitCount - 1;
            return index;
        }

        /// <summary>True si los encuadres difieren (personajes/máscaras independientes).</summary>
        public static bool FramingValuesDiffer(ArtFraming a, ArtFraming b)
        {
            return Math.Abs(a.OffsetX - b.OffsetX) > 0.0001f
                || Math.Abs(a.OffsetY - b.OffsetY) > 0.0001f
                || Math.Abs(a.Zoom - b.Zoom) > 0.0001f;
        }

        public static ArtFraming WithPan(ArtFraming framing, float deltaX, float deltaY)
        {
            framing.OffsetX += deltaX;
            framing.OffsetY += deltaY;
            return framing;
        }

        public static ArtFraming WithZoom(ArtFraming framing, float zoomDelta, float pivotIgnored = 0f)
        {
            framing.Zoom += zoomDelta;
            return ArtFraming.ClampZoom(framing, MinZoom, MaxZoom);
        }

        public static float NormalizeRotationDegrees(float degrees)
        {
            float d = degrees % 360f;
            if (d < 0f) d += 360f;
            // Snap near-zero noise
            if (d > 359.5f) d = 0f;
            return d;
        }

        public static ArtFraming WithRotationDelta(ArtFraming framing, float deltaDegrees)
        {
            framing.RotationDegrees = NormalizeRotationDegrees(framing.RotationDegrees + deltaDegrees);
            return framing;
        }

        public static ArtFraming WithFlipX(ArtFraming framing)
        {
            framing.FlipX = !framing.FlipX;
            return framing;
        }

        public static ArtFraming WithFlipY(ArtFraming framing)
        {
            framing.FlipY = !framing.FlipY;
            return framing;
        }

        /// <summary>
        /// Escala local X/Y a aplicar en RectTransform (zoom + flips).
        /// </summary>
        public static void ScaleWithFlips(float zoom, bool flipX, bool flipY, out float scaleX, out float scaleY)
        {
            float z = zoom <= 0.01f ? 1f : zoom;
            scaleX = flipX ? -z : z;
            scaleY = flipY ? -z : z;
        }

        /// <summary>
        /// Con rotación ~90°/270°, el bounding box del arte intercambia ancho/alto.
        /// </summary>
        public static void EffectiveArtPixelSize(
            float artWidth,
            float artHeight,
            float rotationDegrees,
            out float effectiveWidth,
            out float effectiveHeight)
        {
            float r = NormalizeRotationDegrees(rotationDegrees);
            bool swap = (r > 45f && r < 135f) || (r > 225f && r < 315f);
            if (swap)
            {
                effectiveWidth = artHeight;
                effectiveHeight = artWidth;
            }
            else
            {
                effectiveWidth = artWidth;
                effectiveHeight = artHeight;
            }
        }

        /// <summary>
        /// Tamaño del arte para cubrir la máscara (CSS object-fit: cover), sin zoom extra.
        /// Respeta el aspecto del arte (nunca deforma).
        /// </summary>
        public static void CoverSize(
            float maskWidth,
            float maskHeight,
            float artWidth,
            float artHeight,
            out float outWidth,
            out float outHeight)
        {
            if (maskWidth <= 0.01f || maskHeight <= 0.01f)
            {
                outWidth = 0f;
                outHeight = 0f;
                return;
            }

            if (artWidth <= 0.01f || artHeight <= 0.01f)
            {
                outWidth = maskWidth;
                outHeight = maskHeight;
                return;
            }

            float maskAspect = maskWidth / maskHeight;
            float artAspect = artWidth / artHeight;
            if (artAspect > maskAspect)
            {
                outHeight = maskHeight;
                outWidth = maskHeight * artAspect;
            }
            else
            {
                outWidth = maskWidth;
                outHeight = maskWidth / artAspect;
            }
        }

        /// <summary>
        /// Layout del hijo Art bajo la máscara (Scene UI y previa del Inspector).
        /// Size = cover (o stretch) sin zoom; Scale = zoom+flips; Pos = offset en espacio máscara.
        /// </summary>
        public static void ComputeMaskedArtLayout(
            float maskWidth,
            float maskHeight,
            float artPixelWidth,
            float artPixelHeight,
            ArtFraming framing,
            bool coverMask,
            out float sizeW,
            out float sizeH,
            out float posX,
            out float posY,
            out float scaleX,
            out float scaleY,
            out float rotationDegrees)
        {
            float artW;
            float artH;
            EffectiveArtPixelSize(
                artPixelWidth, artPixelHeight, framing.RotationDegrees, out artW, out artH);

            if (coverMask)
                CoverSize(maskWidth, maskHeight, artW, artH, out sizeW, out sizeH);
            else
            {
                sizeW = maskWidth;
                sizeH = maskHeight;
            }

            ScaleWithFlips(framing.Zoom, framing.FlipX, framing.FlipY, out scaleX, out scaleY);
            posX = framing.OffsetX;
            posY = framing.OffsetY;
            rotationDegrees = framing.RotationDegrees;
        }

        /// <summary>
        /// Ventana de la máscara en coords normalizadas del Art (centro 0,0; +X der; +Y arriba).
        /// Misma convención que RectTransform UI tras ApplyFramingToArt.
        /// </summary>
        public static void MaskWindowInArtLocal(
            float maskWidth,
            float maskHeight,
            float artSizeW,
            float artSizeH,
            float artPosX,
            float artPosY,
            float artScaleX,
            float artScaleY,
            out float maskMinX,
            out float maskMinY,
            out float maskMaxX,
            out float maskMaxY)
        {
            float visualW = artSizeW * (artScaleX < 0f ? -artScaleX : artScaleX);
            float visualH = artSizeH * (artScaleY < 0f ? -artScaleY : artScaleY);
            if (visualW < 0.01f) visualW = 0.01f;
            if (visualH < 0.01f) visualH = 0.01f;

            // Esquina de la máscara en espacio del Art (origen = centro del Art).
            float halfMaskW = maskWidth * 0.5f;
            float halfMaskH = maskHeight * 0.5f;
            float left = -halfMaskW - artPosX;
            float right = halfMaskW - artPosX;
            float bottom = -halfMaskH - artPosY;
            float top = halfMaskH - artPosY;

            // Normalizar a [-0.5, 0.5] respecto al rect visual del Art.
            maskMinX = left / visualW;
            maskMaxX = right / visualW;
            maskMinY = bottom / visualH;
            maskMaxY = top / visualH;
        }

        /// <summary>
        /// True si el layout vivo del Art (Scene) no coincide con el framing del Inspector.
        /// </summary>
        public static bool ArtLayoutDiffersFromFraming(
            float sizeW, float sizeH, float posX, float posY, float scaleX, float scaleY,
            float expectedSizeW, float expectedSizeH, float expectedPosX, float expectedPosY,
            float expectedScaleX, float expectedScaleY,
            float posTolerance = 0.5f,
            float sizeTolerance = 0.5f,
            float scaleTolerance = 0.01f)
        {
            return Math.Abs(sizeW - expectedSizeW) > sizeTolerance
                || Math.Abs(sizeH - expectedSizeH) > sizeTolerance
                || Math.Abs(posX - expectedPosX) > posTolerance
                || Math.Abs(posY - expectedPosY) > posTolerance
                || Math.Abs(scaleX - expectedScaleX) > scaleTolerance
                || Math.Abs(scaleY - expectedScaleY) > scaleTolerance;
        }

        /// <summary>True si la proporción del rect de máscara en escena difiere de MaskDefinition.</summary>
        public static bool MaskAspectDiffers(
            float seatMaskWidth,
            float seatMaskHeight,
            float definitionWidth,
            float definitionHeight,
            float relativeTolerance = 0.08f)
        {
            if (seatMaskWidth < 1f || seatMaskHeight < 1f || definitionWidth < 1f || definitionHeight < 1f)
                return false;
            float a = seatMaskWidth / seatMaskHeight;
            float b = definitionWidth / definitionHeight;
            float diff = Math.Abs(a - b) / Math.Max(a, b);
            return diff > relativeTolerance;
        }
    }
}
