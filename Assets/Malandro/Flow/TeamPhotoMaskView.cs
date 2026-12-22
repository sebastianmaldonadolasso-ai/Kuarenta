using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Foto de equipo. Member A y Member B son las dos ilustraciones.
    /// Sprite, máscara y encuadre salen del asset Team. Los RectTransform se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamPhotoMaskView : MonoBehaviour
    {
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public MaskDefinition PhotoMask;

        [Tooltip("Art único anterior. La foto muestra Member A y Member B.")]
        public RectTransform ArtRect;
        public Image ArtImage;

        public bool CoverMask = true;

        [Tooltip("Ilustración del miembro A, con máscara de portrait.")]
        public CharacterPortraitMaskViewRef MemberA;

        [Tooltip("Ilustración del miembro B, con máscara de portrait.")]
        public CharacterPortraitMaskViewRef MemberB;

        private void OnEnable()
        {
            ApplyMask();
        }

        private void OnValidate()
        {
            ApplyMask();
        }

        public void ApplyMask()
        {
            if (MaskRoot == null)
                MaskRoot = transform as RectTransform;
            if (MaskImage == null)
                MaskImage = GetComponent<Image>();
            if (UiMask == null)
                UiMask = GetComponent<Mask>();
            if (ArtRect == null)
            {
                Transform art = transform.Find("Team Portrait Art");
                if (art != null) ArtRect = art as RectTransform;
            }
            if (ArtImage == null && ArtRect != null)
                ArtImage = ArtRect.GetComponent<Image>();
            if (MaskImage == null || PhotoMask == null) return;

            Sprite sprite = PhotoMask.ResolvedMaskSprite;
            if (sprite != null && MaskImage.sprite != sprite)
                MaskImage.sprite = sprite;
            MaskImage.type = Image.Type.Simple;
            if (UiMask != null)
                UiMask.showMaskGraphic = false;
        }

        public void ShowTeam(TeamDefinition team)
        {
            MaskDefinition mask = team != null ? team.ResolvedPortraitMask(PhotoMask) : PhotoMask;
            ApplySharedMask(mask);
            ClearLegacyArt();
            ShowMember(MemberA, team, TeamSlot.A);
            ShowMember(MemberB, team, TeamSlot.B);
        }

        public void ApplySharedMask(MaskDefinition mask)
        {
            ApplyMask();
            if (MaskImage == null || mask == null) return;

            Sprite sprite = mask.ResolvedMaskSprite;
            if (sprite != null && MaskImage.sprite != sprite)
                MaskImage.sprite = sprite;
            MaskImage.type = Image.Type.Simple;
            MaskImage.preserveAspect = false;
            MaskImage.color = Color.white;
            MaskImage.enabled = true;
            if (UiMask != null)
            {
                UiMask.enabled = true;
                UiMask.showMaskGraphic = false;
            }
        }

        private void ShowMember(CharacterPortraitMaskViewRef member, TeamDefinition team, TeamSlot slot)
        {
            if (member == null || member.View == null) return;
            if (!member.View.gameObject.activeSelf)
                member.View.gameObject.SetActive(true);

            TeamMemberPortrait portrait = team != null ? team.GetMemberPortrait(slot) : null;
            if (portrait != null && portrait.Sprite != null)
            {
                member.View.ApplyExternalPortrait(
                    portrait.Sprite,
                    null,
                    portrait.ResolvedFraming(),
                    member.View.CoverMask,
                    false);
                return;
            }

            member.View.ClearExternalPortrait();
            CharacterDefinition character = null;
            if (team != null)
                character = slot == TeamSlot.B ? team.SeatB : team.SeatA;
            member.Show(character);
            ReleaseMemberMask(member.View);
        }

        private static void ReleaseMemberMask(Malandro.Presentation.CharacterPortraitMaskView view)
        {
            if (view == null) return;
            if (view.UiMask != null)
                view.UiMask.enabled = false;
            if (view.MaskImage != null)
                view.MaskImage.enabled = false;
        }

        private void ClearLegacyArt()
        {
            if (ArtImage == null) return;
            ArtImage.sprite = null;
            ArtImage.enabled = false;
        }
    }

    /// <summary>Puente serializable al portrait de personaje.</summary>
    [System.Serializable]
    public sealed class CharacterPortraitMaskViewRef
    {
        public Malandro.Presentation.CharacterPortraitMaskView View;

        public void Show(CharacterDefinition character)
        {
            if (View == null) return;
            View.ClearExternalPortrait();
            View.PreviewCharacter = character;
            View.Apply(character, false);
        }
    }
}
