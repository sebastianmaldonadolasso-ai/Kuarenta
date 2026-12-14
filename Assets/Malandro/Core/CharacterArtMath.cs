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
        FinPartidaDerrota = 5
    }

    /// <summary>Encuadre por personaje+máscara: offset en px locales y zoom (1 = 100%).</summary>
    public struct ArtFraming
    {
        public float OffsetX;
        public float OffsetY;
        public float Zoom;

        public static ArtFraming Default
        {
            get { return new ArtFraming { OffsetX = 0f, OffsetY = 0f, Zoom = 1f }; }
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

        /// <summary>
        /// Tamaño del arte para cubrir la máscara (CSS object-fit: cover), sin zoom extra.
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
    }
}
