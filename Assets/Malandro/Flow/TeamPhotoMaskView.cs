using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Máscara de la foto de equipo. El RectTransform, la máscara y el Art
    /// se editan en el Inspector. El sprite y el encuadre salen del asset Team.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamPhotoMaskView : MonoBehaviour
    {
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public MaskDefinition PhotoMask;

        [Tooltip("Hijo Art del portrait de equipo, recortado por la máscara.")]
        public RectTransform ArtRect;
        public Image ArtImage;

        [Tooltip("Si true, el arte cubre la máscara antes del offset y zoom del asset Team.")]
        public bool CoverMask = true;

        [Tooltip("Portrait del asiento A. Se oculta cuando el equipo tiene Portrait.")]
        public CharacterPortraitMaskViewRef MemberA;

        [Tooltip("Portrait del asiento B. Se oculta cuando el equipo tiene Portrait.")]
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
            ApplyMask(PhotoMask);
        }

        public void ApplyMask(MaskDefinition mask)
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
            if (MaskImage == null || mask == null) return;

            Sprite sprite = mask.ResolvedMaskSprite;
            if (sprite != null && MaskImage.sprite != sprite)
                MaskImage.sprite = sprite;
            MaskImage.type = Image.Type.Simple;
            MaskImage.preserveAspect = false;
            if (UiMask != null)
                UiMask.showMaskGraphic = false;
        }

        public void ShowTeam(TeamDefinition team)
        {
            MaskDefinition mask = team != null ? team.ResolvedPortraitMask(PhotoMask) : PhotoMask;
            ApplyMask(mask);

            bool hasPortrait = team != null && team.Portrait != null && ArtImage != null;
            SetMembersVisible(!hasPortrait);

            if (!hasPortrait)
            {
                ClearArt();
                if (MemberA != null)
                    MemberA.Show(team != null ? team.SeatA : null);
                if (MemberB != null)
                    MemberB.Show(team != null ? team.SeatB : null);
                return;
            }

            if (MaskImage != null)
                MaskImage.enabled = true;
            if (UiMask != null)
                UiMask.enabled = true;

            ArtImage.sprite = team.Portrait;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            ArtImage.enabled = true;
            ArtImage.preserveAspect = false;
            ApplyFraming(team.Portrait, team.ResolvedPortraitFraming());
        }

        private void ApplyFraming(Sprite art, ArtFraming framing)
        {
            if (ArtRect == null || art == null) return;

            RectTransform maskRt = MaskRoot != null ? MaskRoot : transform as RectTransform;
            Rect maskRect = maskRt != null ? maskRt.rect : new Rect(0, 0, 100, 100);
            float maskW = Mathf.Abs(maskRect.width);
            float maskH = Mathf.Abs(maskRect.height);
            if (maskW < 1f) maskW = 100f;
            if (maskH < 1f) maskH = 100f;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                art.rect.width, art.rect.height,
                framing, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            ArtRect.sizeDelta = new Vector2(sizeW, sizeH);
            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.localScale = new Vector3(sx, sy, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        private void ClearArt()
        {
            if (ArtImage == null) return;
            ArtImage.sprite = null;
            ArtImage.enabled = false;
        }

        private void SetMembersVisible(bool visible)
        {
            SetMemberVisible(MemberA, visible);
            SetMemberVisible(MemberB, visible);
        }

        private static void SetMemberVisible(CharacterPortraitMaskViewRef member, bool visible)
        {
            if (member == null || member.View == null) return;
            if (member.View.gameObject.activeSelf != visible)
                member.View.gameObject.SetActive(visible);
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
            View.PreviewCharacter = character;
            View.Apply(character, false);
        }
    }
}
