using System;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Override opcional de una situación (vacío = usar MasterArt).</summary>
    [Serializable]
    public sealed class SituationArtOverride
    {
        public CharacterArtSituation Situation = CharacterArtSituation.Portrait;
        [Tooltip("Clave libre para situaciones futuras (si Situation no alcanza).")]
        public string CustomKey;
        public Sprite OverrideSprite;
    }

    /// <summary>Encuadre por máscara + situación, propio del personaje.</summary>
    [Serializable]
    public sealed class CharacterMaskFraming
    {
        public MaskDefinition Mask;
        public CharacterArtSituation Situation = CharacterArtSituation.Portrait;
        [Tooltip("Clave libre opcional (situaciones futuras).")]
        public string CustomKey;
        public Vector2 Offset;
        [Min(0.1f)] public float Zoom = 1f;
        [Tooltip("Rotación Z en grados (antihorario). Nuevos campos; 0 = compat con fichas viejas.")]
        public float RotationDegrees;
        public bool FlipHorizontal;
        public bool FlipVertical;

        public string ResolvedKey
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(CustomKey)) return CustomKey.Trim();
                return CharacterArtMath.SituationKey(Situation);
            }
        }

        public ArtFraming ToFraming()
        {
            return new ArtFraming
            {
                OffsetX = Offset.x,
                OffsetY = Offset.y,
                Zoom = Zoom,
                RotationDegrees = RotationDegrees,
                FlipX = FlipHorizontal,
                FlipY = FlipVertical
            };
        }

        public void ApplyFraming(ArtFraming framing)
        {
            Offset = new Vector2(framing.OffsetX, framing.OffsetY);
            Zoom = framing.Zoom;
            RotationDegrees = framing.RotationDegrees;
            FlipHorizontal = framing.FlipX;
            FlipVertical = framing.FlipY;
        }
    }

    /// <summary>Resolución de sprites sin UnityEngine.UI (testable vía wrappers).</summary>
    public static class CharacterArtResolve
    {
        public static Sprite ResolveSprite(
            CharacterDefinition character,
            CharacterArtSituation situation,
            bool holdActive,
            int portraitIndex = 0)
        {
            if (character == null) return null;

            Sprite situationOverride = FindSituationOverride(character, situation, portraitIndex);
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive,
                character.HoldArt != null,
                character.PortraitHold != null,
                situationOverride != null,
                character.MasterArt != null,
                character.Portrait != null);

            switch (kind)
            {
                case CharacterArtMath.ArtResolveKind.HoldArt:
                    return character.HoldArt;
                case CharacterArtMath.ArtResolveKind.LegacyPortraitHold:
                    return character.PortraitHold;
                case CharacterArtMath.ArtResolveKind.SituationOverride:
                    return situationOverride;
                case CharacterArtMath.ArtResolveKind.MasterArt:
                    return character.MasterArt;
                case CharacterArtMath.ArtResolveKind.LegacyPortrait:
                    if ((situation == CharacterArtSituation.Caida || situation == CharacterArtSituation.SuperCaida)
                        && character.KnockdownBanner != null)
                        return character.KnockdownBanner;
                    return character.Portrait;
                default:
                    return null;
            }
        }

        public static bool UsesMasterArtPipeline(CharacterDefinition character)
        {
            return character != null && character.MasterArt != null;
        }

        public static CharacterMaskFraming FindFraming(
            CharacterDefinition character,
            MaskDefinition mask,
            CharacterArtSituation situation)
        {
            CharacterMaskFraming exact = FindFramingExact(character, mask, situation);
            if (exact != null) return exact;
            // Rival sin entrada propia: mismo encuadre que Portrait de aliado.
            if (situation == CharacterArtSituation.PortraitRival)
                return FindFramingExact(character, mask, CharacterArtSituation.Portrait);
            return null;
        }

        private static CharacterMaskFraming FindFramingExact(
            CharacterDefinition character,
            MaskDefinition mask,
            CharacterArtSituation situation)
        {
            if (character == null || character.MaskFramings == null) return null;
            string key = CharacterArtMath.SituationKey(situation);
            for (int i = 0; i < character.MaskFramings.Length; i++)
            {
                CharacterMaskFraming entry = character.MaskFramings[i];
                if (entry == null) continue;
                if (mask != null && entry.Mask != mask) continue;
                if (mask == null && entry.Mask != null) continue;
                if (!string.Equals(entry.ResolvedKey, key, StringComparison.OrdinalIgnoreCase))
                    continue;
                return entry;
            }
            return null;
        }

        public static ArtFraming GetFramingOrDefault(
            CharacterDefinition character,
            MaskDefinition mask,
            CharacterArtSituation situation)
        {
            CharacterMaskFraming entry = FindFraming(character, mask, situation);
            return entry != null ? entry.ToFraming() : ArtFraming.Default;
        }

        private static Sprite FindSituationOverride(
            CharacterDefinition character,
            CharacterArtSituation situation,
            int portraitIndex)
        {
            if (situation == CharacterArtSituation.Portrait
                && character.PortraitOverrides != null
                && character.PortraitOverrides.Length > 0)
            {
                int idx = CharacterArtMath.ClampPortraitIndex(portraitIndex, character.PortraitOverrides.Length);
                return character.PortraitOverrides[idx];
            }

            if (character.SituationOverrides == null) return null;
            string key = CharacterArtMath.SituationKey(situation);
            for (int i = 0; i < character.SituationOverrides.Length; i++)
            {
                SituationArtOverride o = character.SituationOverrides[i];
                if (o == null || o.OverrideSprite == null) continue;
                if (!string.IsNullOrWhiteSpace(o.CustomKey))
                {
                    if (string.Equals(o.CustomKey.Trim(), key, StringComparison.OrdinalIgnoreCase))
                        return o.OverrideSprite;
                    continue;
                }
                if (o.Situation == situation) return o.OverrideSprite;
            }

            // Campos fijos de conveniencia
            switch (situation)
            {
                case CharacterArtSituation.Caida: return character.CaidaOverride;
                case CharacterArtSituation.SuperCaida: return character.SuperCaidaOverride;
                case CharacterArtSituation.FinPartidaVictoria: return character.VictoryArtOverride;
                case CharacterArtSituation.FinPartidaDerrota: return character.DefeatArtOverride;
                default: return null;
            }
        }
    }
}
