using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Ítem o pasiva en la pantalla VS. Arte, fondo de tier y marcos viven en la escena.
    /// El código solo pinta el ítem equipado y no mueve el layout.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemView : MonoBehaviour
    {
        public Image TierBaseImage;
        public Image ArtImage;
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
            if (art == null)
            {
                ArtImage.sprite = null;
                ArtImage.enabled = false;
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

            ArtImage.enabled = true;
            ArtImage.sprite = art;
            ArtImage.preserveAspect = true;
            ArtImage.raycastTarget = false;
            ArtImage.color = Color.white;

            RectTransform artRect = ArtImage.rectTransform;
            float side = MaskRoot != null
                ? ItemMath.SquareMaskSizeFromSizeDelta(MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y)
                : ItemMath.DefaultSquareMaskSize;
            if (side < ItemMath.MinSquareMaskSize)
                side = ItemMath.DefaultSquareMaskSize;

            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            // El offset del ítem está en píxeles de su máscara de combate. El slot VS es más chico.
            float authored = framing != null ? framing.ResolvedSquareMaskSize : ItemMath.DefaultSquareMaskSize;
            if (authored > 1f && Mathf.Abs(side - authored) > 0.5f)
            {
                float fit = side / authored;
                artFraming.OffsetX *= fit;
                artFraming.OffsetY *= fit;
            }
            float artW = Mathf.Max(1f, art.rect.width);
            float artH = Mathf.Max(1f, art.rect.height);
            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                side, side, artW, artH, artFraming, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            artRect.anchorMin = artRect.anchorMax = new Vector2(0.5f, 0.5f);
            artRect.pivot = new Vector2(0.5f, 0.5f);
            artRect.sizeDelta = new Vector2(Mathf.Max(1f, sizeW), Mathf.Max(1f, sizeH));
            artRect.anchoredPosition = new Vector2(posX, posY);
            artRect.localScale = new Vector3(scaleX, scaleY, 1f);
            artRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }
    }
}
