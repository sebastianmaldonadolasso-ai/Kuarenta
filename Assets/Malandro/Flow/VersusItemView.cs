using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Ítem o pasiva en la pantalla VS. Arte, fondo de tier y marcos viven en la escena.
    /// El código pinta el sprite y no pisa size, position ni scale del Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemView : MonoBehaviour
    {
        public Image TierBaseImage;
        public Image ArtImage;
        [Tooltip("Arte de Trompo viejo en el popup. Size, position y scale se editan en el Inspector.")]
        public Image TrompoArtImage;
        public Image FrameImage;
        public Image FrameOffImage;
        public MaskDefinition DefaultMask;
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public bool CoverMask = true;

        public void Show(ItemDefinition item)
        {
            bool filled = item != null;
            if (FrameImage != null && FrameImage.gameObject.activeSelf != filled)
                FrameImage.gameObject.SetActive(filled);
            if (FrameOffImage != null && FrameOffImage.gameObject.activeSelf == filled)
                FrameOffImage.gameObject.SetActive(!filled);

            if (TierBaseImage != null)
            {
                Sprite tier = filled ? ItemTierBaseResolve.Resolve(item.Tier) : null;
                TierBaseImage.sprite = tier;
                TierBaseImage.enabled = tier != null;
                TierBaseImage.color = Color.white;
                TierBaseImage.raycastTarget = false;
                TierBaseImage.preserveAspect = true;
            }

            ApplyArt(item);
        }

        private void ApplyArt(ItemDefinition item)
        {
            if (ArtImage == null) return;
            Sprite art = item != null ? item.ResolveArt(ItemArtSituation.Icon) : null;
            bool trompo = TrompoArtImage != null && item != null && item.Id == "trompo_madera";
            if (art == null)
            {
                ArtImage.sprite = null;
                ArtImage.enabled = false;
                HideTrompoArt();
                return;
            }

            ItemMaskFraming framing = ItemArtResolve.FindIconFraming(item);
            MaskDefinition maskDef = framing != null && framing.Mask != null
                ? framing.Mask
                : DefaultMask;
            if (MaskImage != null)
            {
                Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;
                if (maskSprite != null)
                    MaskImage.sprite = maskSprite;
                MaskImage.enabled = true;
                MaskImage.color = Color.white;
                MaskImage.raycastTarget = false;
            }
            if (UiMask != null)
            {
                UiMask.enabled = true;
                UiMask.showMaskGraphic = false;
            }

            if (trompo)
            {
                ArtImage.enabled = false;
                ShowTrompoArt(art);
            }
            else
            {
                HideTrompoArt();
                ArtImage.enabled = true;
                ArtImage.sprite = art;
                ArtImage.preserveAspect = true;
                ArtImage.raycastTarget = false;
                ArtImage.color = Color.white;
            }
            // Size, position, and scale stay the Inspector values on the scene Art.
        }

        private void ShowTrompoArt(Sprite art)
        {
            if (TrompoArtImage.gameObject.activeSelf == false)
                TrompoArtImage.gameObject.SetActive(true);
            TrompoArtImage.enabled = true;
            TrompoArtImage.sprite = art;
            TrompoArtImage.preserveAspect = true;
            TrompoArtImage.raycastTarget = false;
            TrompoArtImage.color = Color.white;
        }

        private void HideTrompoArt()
        {
            if (TrompoArtImage == null) return;
            TrompoArtImage.sprite = null;
            TrompoArtImage.enabled = false;
            if (TrompoArtImage.gameObject.activeSelf)
                TrompoArtImage.gameObject.SetActive(false);
        }
    }
}
