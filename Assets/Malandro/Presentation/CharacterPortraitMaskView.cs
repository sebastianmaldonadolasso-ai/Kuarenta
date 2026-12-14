using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Contenedor editable: máscara UI + hijo Art.
    /// Debe vivir detrás de Frame/Light y delante del Back del asiento.
    /// </summary>
    [ExecuteAlways]
    public sealed class CharacterPortraitMaskView : MonoBehaviour
    {
        [Header("Editable en prefab")]
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public RectTransform ArtRect;
        public Image ArtImage;

        [Tooltip("Máscara default de este asiento (p. ej. portrait rounded).")]
        public MaskDefinition DefaultMask;

        [SerializeField] private bool hideLegacyPortraitWhenActive = true;

        private Image legacyPortrait;

        public void BindLegacyPortrait(Image portrait)
        {
            legacyPortrait = portrait;
        }

        public void Apply(
            CharacterDefinition character,
            bool holdActive,
            CharacterArtSituation situation = CharacterArtSituation.Portrait,
            int portraitIndex = 0)
        {
            if (ArtImage == null) return;

            bool useMaster = CharacterArtResolve.UsesMasterArtPipeline(character);
            if (!useMaster)
            {
                SetMaskedVisible(false);
                return;
            }

            Sprite art = CharacterArtResolve.ResolveSprite(character, situation, holdActive, portraitIndex);
            if (art == null)
            {
                SetMaskedVisible(false);
                return;
            }

            SetMaskedVisible(true);
            ArtImage.sprite = art;
            ArtImage.preserveAspect = true;
            ArtImage.enabled = true;

            MaskDefinition mask = DefaultMask;
            CharacterMaskFraming framingEntry = CharacterArtResolve.FindFraming(character, mask, situation);
            ArtFraming framing = framingEntry != null ? framingEntry.ToFraming() : ArtFraming.Default;

            if (MaskImage != null && mask != null && mask.ResolvedMaskSprite != null)
            {
                MaskImage.sprite = mask.ResolvedMaskSprite;
                MaskImage.type = Image.Type.Simple;
                MaskImage.preserveAspect = false;
            }

            if (ArtRect != null)
            {
                float zoom = framing.Zoom <= 0.01f ? 1f : framing.Zoom;
                ArtRect.anchoredPosition = new Vector2(framing.OffsetX, framing.OffsetY);
                ArtRect.localScale = new Vector3(zoom, zoom, 1f);
            }
        }

        private void SetMaskedVisible(bool visible)
        {
            if (MaskRoot != null)
                MaskRoot.gameObject.SetActive(visible);
            else if (gameObject != null && gameObject != (legacyPortrait != null ? legacyPortrait.gameObject : null))
                gameObject.SetActive(visible);

            if (hideLegacyPortraitWhenActive && legacyPortrait != null)
            {
                // Mantener el Image del asiento para tint/layout, pero sin sprite si la máscara está activa.
                if (visible)
                {
                    legacyPortrait.enabled = false;
                }
                else
                {
                    legacyPortrait.enabled = true;
                }
            }
        }
    }
}
