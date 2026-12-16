using System;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    [Serializable]
    public sealed class CharacterArtSet
    {
        [Tooltip("ID GM de global.content.characters / battle_cast.character_id.")]
        public string CharacterId;
        public Sprite Panel;
        public Sprite PanelHold;
        [Tooltip("Fondo ladrillo detrás del retrato (ch_*_back_1).")]
        public Sprite PanelBack;
        [Tooltip("Flecha/pico hacia la mesa (ch_*_arrow), solo en turno.")]
        public Sprite PanelArrow;
        [Tooltip("Marco de color encima del retrato (ch_*_l) — siempre visible.")]
        public Sprite PanelLight;
        [Tooltip("Capa de retrato full-bleed del banner de super caída (spr_caida_banner_*).")]
        public Sprite KnockdownBanner;
        public string DisplayLabel;
    }

    [Serializable]
    public sealed class CharacterBannerEntry
    {
        public string CharacterId;
        public Sprite KnockdownBanner;
    }

    /// <summary>
    /// Set visual de un tipo de banner (Caída vs Super caída).
    /// Frame/bg/máscara propios; el texto vive en Banner Label del prefab (editable).
    /// </summary>
    [Serializable]
    public sealed class MatchBannerSet
    {
        [Tooltip("Capa de fondo (detrás de todo).")]
        public Sprite Background;
        [Tooltip("Marco encima de todo.")]
        public Sprite Frame;
        [Tooltip("Máscara del personaje para este banner (framing independiente del portrait de partida).")]
        public MaskDefinition Mask;
        [Tooltip("Título default si se pide por código; el Text del prefab sigue siendo editable.")]
        public string DefaultTitle = MatchFxMath.TitleSuperCaida;
    }

    [CreateAssetMenu(menuName = "Malandro/Match Presentation Library")]
    public sealed class MatchPresentationLibrary : ScriptableObject
    {
        [Header("Cursor")]
        public Sprite CursorPointer;
        public Sprite CursorLeftClick;
        public Sprite CursorLeftHold;
        public Sprite CursorRightClick;
        public Sprite CursorMiddleClick;

        [Header("Arena")]
        public Sprite[] FloorBackgrounds;
        public Sprite[] TableOverlays;

        [Header("Score HUD (bg_puntaje_*)")]
        public Sprite ScorePlayerBg;
        public Sprite ScorePlayerSquare;
        public Sprite ScorePlayerLayer;
        public Sprite ScoreCpuBg;
        public Sprite ScoreCpuSquare;
        public Sprite ScoreCpuLayer;

        [Header("Carton frames")]
        public Sprite CartonPlayer;
        public Sprite CartonCpu;

        [Header("Power-up slots")]
        public Sprite PowerupSlotBg;
        public Sprite PowerupSlotFrame;
        public Sprite PowerupSlotBgPressed;
        public Sprite PowerupSlotFrameHover;
        public Sprite PowerupItemSample;

        [Header("Hold preview (spr_card_hold*)")]
        public Sprite[] HoldPreviewFrames;
        public Sprite HoldPreviewFront;
        public Sprite HoldPreviewFrontUnavailable;

        [Header("Hold selected (spr_card_hold_cartaelegida)")]
        public Sprite[] HoldSelectedFrames;

        [Header("Fonts")]
        public Font HudFont;

        [Header("Characters")]
        public CharacterArtSet Player;
        public CharacterArtSet Partner;
        public CharacterArtSet RivalA;
        public CharacterArtSet RivalB;

        [Header("VFX")]
        public Sprite[] VfxCaida;
        [Tooltip("Secuencia del ataque meteorito, un disparo a 24 fps.")]
        public Sprite[] VfxAtaqueMeteorito;
        public Sprite[] VfxSuperCaida;
        public Sprite[] VfxLimpia;
        [Tooltip("Hitspark del panel de puntaje (GM vfx_hitspark).")]
        public Sprite[] VfxHitspark;
        [Tooltip("Segmentos del cuerpo del dragón de partículas al aplicar daño.")]
        public Sprite[] VfxDamageParticle1Hit;
        [Tooltip("Cabeza del dragón de partículas al aplicar daño.")]
        public Sprite[] VfxDamageParticle2Hit;

        [Header("Banner sets (por tipo)")]
        [Tooltip("Super caída: caida_bg + caida_frame + máscara propia.")]
        public MatchBannerSet SuperCaidaBanner;
        [Tooltip("Caída normal (reservado; hoy sin banner por defecto).")]
        public MatchBannerSet CaidaBanner;

        [Header("Banners legacy (desenganchados del Super caída; no borrar assets)")]
        [Tooltip("Legacy: preferí SuperCaidaBanner.Background.")]
        public Sprite BannerBg;
        [Tooltip("Legacy: preferí SuperCaidaBanner.Frame.")]
        public Sprite BannerFrame;
        public Sprite BannerPlayer;
        public Sprite BannerPartner;
        public Sprite BannerRivalA;
        public Sprite BannerRivalB;
        public Sprite BannerGeneric;

        [Header("Character ID → banner legacy (run / battle_cast)")]
        [Tooltip("Retratos extra por character_id. Legacy si el personaje no usa MasterArt.")]
        public CharacterBannerEntry[] CharacterBanners;
        [Tooltip("Si la run elige personaje del jugador, poner su character_id aquí.")]
        public string RunPlayerCharacterId;

        [Header("Seat frames / think")]
        public Sprite FrameAlly;
        public Sprite FrameRival;
        public Sprite ArrowAlly;
        public Sprite ArrowRival;
        public Sprite LightAlly;
        public Sprite LightRival;
        public Sprite ThinkBubble;

        [Header("SFX")]
        public AudioClip SfxCardPlay;
        public AudioClip SfxCardHover;
        public AudioClip SfxCardHold;
        public AudioClip SfxCapture;
        public AudioClip SfxCaida;
        public AudioClip SfxLimpia;
        public AudioClip SfxSuperCaida;
        public AudioClip SfxDamage;
        public AudioClip SfxBanner;
        public AudioClip SfxDeal;
        public AudioClip SfxClick;

        public CharacterArtSet GetCharacter(SeatId seat)
        {
            switch (seat)
            {
                case SeatId.Player: return Player;
                case SeatId.Partner: return Partner;
                case SeatId.RivalA: return RivalA;
                default: return RivalB;
            }
        }

        public string GetCharacterId(SeatId seat)
        {
            CharacterArtSet set = GetCharacter(seat);
            if (set != null && !string.IsNullOrEmpty(set.CharacterId))
                return MatchFxMath.ResolveCharacterId(set.CharacterId, RunPlayerCharacterId, seat);
            return MatchFxMath.ResolveCharacterId(null, RunPlayerCharacterId, seat);
        }

        public MatchBannerSet ResolveBannerSet(MatchFxKind kind)
        {
            if (kind == MatchFxKind.SuperCaida)
                return SuperCaidaBanner;
            return CaidaBanner;
        }

        public Sprite ResolveBannerBackground(MatchFxKind kind)
        {
            MatchBannerSet set = ResolveBannerSet(kind);
            if (set != null && set.Background != null) return set.Background;
            return BannerBg;
        }

        public Sprite ResolveBannerFrame(MatchFxKind kind)
        {
            MatchBannerSet set = ResolveBannerSet(kind);
            if (set != null && set.Frame != null) return set.Frame;
            return BannerFrame;
        }

        public MaskDefinition ResolveBannerMask(MatchFxKind kind)
        {
            MatchBannerSet set = ResolveBannerSet(kind);
            return set != null ? set.Mask : null;
        }

        /// <summary>
        /// Retrato legacy del banner según character_id (fallback si no hay MasterArt).
        /// </summary>
        public Sprite ResolveKnockdownBanner(string characterId, SeatId seat)
        {
            string id = MatchFxMath.ResolveCharacterId(characterId, RunPlayerCharacterId, seat);
            Sprite byId = FindBannerByCharacterId(id);
            if (byId != null) return byId;

            CharacterArtSet set = GetCharacter(seat);
            if (set != null && set.KnockdownBanner != null) return set.KnockdownBanner;

            return GetBannerPortrait(seat);
        }

        public Sprite GetBannerPortrait(SeatId seat)
        {
            CharacterArtSet set = GetCharacter(seat);
            if (set != null && set.KnockdownBanner != null) return set.KnockdownBanner;

            switch (seat)
            {
                case SeatId.Player: return BannerPlayer != null ? BannerPlayer : BannerGeneric;
                case SeatId.Partner: return BannerPartner != null ? BannerPartner : BannerGeneric;
                case SeatId.RivalA: return BannerRivalA != null ? BannerRivalA : BannerGeneric;
                default: return BannerRivalB != null ? BannerRivalB : BannerGeneric;
            }
        }

        public Sprite FindBannerByCharacterId(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;

            if (Player != null && string.Equals(Player.CharacterId, characterId, StringComparison.Ordinal)
                && Player.KnockdownBanner != null)
                return Player.KnockdownBanner;
            if (Partner != null && string.Equals(Partner.CharacterId, characterId, StringComparison.Ordinal)
                && Partner.KnockdownBanner != null)
                return Partner.KnockdownBanner;
            if (RivalA != null && string.Equals(RivalA.CharacterId, characterId, StringComparison.Ordinal)
                && RivalA.KnockdownBanner != null)
                return RivalA.KnockdownBanner;
            if (RivalB != null && string.Equals(RivalB.CharacterId, characterId, StringComparison.Ordinal)
                && RivalB.KnockdownBanner != null)
                return RivalB.KnockdownBanner;

            if (CharacterBanners != null)
            {
                for (int i = 0; i < CharacterBanners.Length; i++)
                {
                    CharacterBannerEntry entry = CharacterBanners[i];
                    if (entry == null || string.IsNullOrEmpty(entry.CharacterId)) continue;
                    if (string.Equals(entry.CharacterId, characterId, StringComparison.Ordinal)
                        && entry.KnockdownBanner != null)
                        return entry.KnockdownBanner;
                }
            }

            // Aliases de asiento por defecto GM.
            if (characterId == MatchFxMath.IdPlayerDefault) return BannerPlayer != null ? BannerPlayer : BannerGeneric;
            if (characterId == MatchFxMath.IdPartnerDefault) return BannerPartner != null ? BannerPartner : BannerGeneric;
            if (characterId == MatchFxMath.IdRivalTopDefault) return BannerRivalA != null ? BannerRivalA : BannerGeneric;
            if (characterId == MatchFxMath.IdRivalBottomDefault) return BannerRivalB != null ? BannerRivalB : BannerGeneric;

            return null;
        }
    }
}
