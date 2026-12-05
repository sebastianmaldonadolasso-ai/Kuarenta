using System;
using UnityEngine;

namespace Malandro.Presentation
{
    [Serializable]
    public sealed class CharacterArtSet
    {
        public Sprite Panel;
        public Sprite PanelHold;
        public string DisplayLabel;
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
        public Sprite[] VfxSuperCaida;
        public Sprite[] VfxLimpia;

        [Header("Banners")]
        public Sprite BannerBg;
        public Sprite BannerFrame;
        public Sprite BannerPlayer;
        public Sprite BannerPartner;
        public Sprite BannerRivalA;
        public Sprite BannerRivalB;
        public Sprite BannerGeneric;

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

        public CharacterArtSet GetCharacter(Malandro.Core.SeatId seat)
        {
            switch (seat)
            {
                case Malandro.Core.SeatId.Player: return Player;
                case Malandro.Core.SeatId.Partner: return Partner;
                case Malandro.Core.SeatId.RivalA: return RivalA;
                default: return RivalB;
            }
        }

        public Sprite GetBannerPortrait(Malandro.Core.SeatId seat)
        {
            switch (seat)
            {
                case Malandro.Core.SeatId.Player: return BannerPlayer != null ? BannerPlayer : BannerGeneric;
                case Malandro.Core.SeatId.Partner: return BannerPartner != null ? BannerPartner : BannerGeneric;
                case Malandro.Core.SeatId.RivalA: return BannerRivalA != null ? BannerRivalA : BannerGeneric;
                default: return BannerRivalB != null ? BannerRivalB : BannerGeneric;
            }
        }
    }
}
