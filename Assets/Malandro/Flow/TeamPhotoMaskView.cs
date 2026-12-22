using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Máscara de la foto de equipo. El RectTransform, la máscara y los dos portraits
    /// se editan en el Inspector. Cada miembro usa CharacterPortraitMaskView.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamPhotoMaskView : MonoBehaviour
    {
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public MaskDefinition PhotoMask;

        [Tooltip("Portrait del asiento A, con el sistema de máscaras de personajes.")]
        public CharacterPortraitMaskViewRef MemberA;

        [Tooltip("Portrait del asiento B, con el sistema de máscaras de personajes.")]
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
            ApplyMask();
            if (MemberA != null)
                MemberA.Show(team != null ? team.SeatA : null);
            if (MemberB != null)
                MemberB.Show(team != null ? team.SeatB : null);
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
