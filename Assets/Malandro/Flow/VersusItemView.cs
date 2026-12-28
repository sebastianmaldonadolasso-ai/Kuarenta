using System;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Un arte de ítem con su propio size, position y scale en el Inspector.
    /// </summary>
    [Serializable]
    public sealed class VersusFramedArt
    {
        public ItemDefinition Item;
        public Image Art;
    }

    /// <summary>
    /// Ítem o pasiva en la pantalla VS. Arte, fondo de tier y marcos viven en la escena.
    /// El código pinta el sprite y no pisa size, position ni scale del Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemView : MonoBehaviour
    {
        public Image TierBaseImage;
        public Image ArtImage;
        [Tooltip("Arte por ítem. Cada entrada guarda su propio encuadre en el Inspector.")]
        public VersusFramedArt[] FramedArts;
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
            Image framed = FindFramedArt(item);
            if (art == null)
            {
                ArtImage.sprite = null;
                ArtImage.enabled = false;
                HideFramedArts(null);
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

            HideFramedArts(framed);
            if (framed != null)
            {
                ArtImage.enabled = false;
                PaintArt(framed, art);
            }
            else
            {
                PaintArt(ArtImage, art);
            }
            // Size, position, and scale stay the Inspector values on the scene Art.
        }

        private Image FindFramedArt(ItemDefinition item)
        {
            if (item == null || FramedArts == null) return null;
            for (int i = 0; i < FramedArts.Length; i++)
            {
                VersusFramedArt entry = FramedArts[i];
                if (entry == null || entry.Art == null || entry.Item == null) continue;
                if (entry.Item == item || entry.Item.Id == item.Id)
                    return entry.Art;
            }
            return null;
        }

        private void HideFramedArts(Image keep)
        {
            if (FramedArts == null) return;
            for (int i = 0; i < FramedArts.Length; i++)
            {
                VersusFramedArt entry = FramedArts[i];
                if (entry == null || entry.Art == null || entry.Art == keep) continue;
                if (entry.Art == ArtImage) continue;
                entry.Art.sprite = null;
                entry.Art.enabled = false;
                if (entry.Art.gameObject.activeSelf)
                    entry.Art.gameObject.SetActive(false);
            }
        }

        private static void PaintArt(Image image, Sprite art)
        {
            if (image.gameObject.activeSelf == false)
                image.gameObject.SetActive(true);
            image.enabled = true;
            image.sprite = art;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
        }
    }
}
