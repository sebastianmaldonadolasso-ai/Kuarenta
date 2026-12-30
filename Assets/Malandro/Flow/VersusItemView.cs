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
    /// El código pinta el sprite con el framing cuadrado Icon del ítem. No mueve máscara ni retrato.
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
        [Tooltip("Versus en los slots. El popup usa VersusPopup.")]
        public ItemArtSituation ArtSituation = ItemArtSituation.Versus;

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

            HideFramedArts(null);
            PaintArt(ArtImage, art);
            ApplyItemFraming(ArtImage, art, framing);
        }

        public ItemArtSituation ResolvedSituation()
        {
            if (ArtSituation == ItemArtSituation.VersusPopup)
                return ItemArtSituation.VersusPopup;
            Transform walk = transform;
            while (walk != null)
            {
                if (walk.name == "Item Popup" || walk.name == "Amulet Popup")
                    return ItemArtSituation.VersusPopup;
                walk = walk.parent;
            }
            return ItemArtSituation.Versus;
        }

        private void ApplyItemFraming(Image image, Sprite art, ItemMaskFraming framing)
        {
            if (image == null || art == null) return;
            RectTransform artRect = image.rectTransform;
            float liveSide = MaskRoot != null
                ? ItemMath.SquareMaskSizeFromSizeDelta(MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y)
                : ItemMath.DefaultSquareMaskSize;
            if (liveSide < ItemMath.MinSquareMaskSize)
                liveSide = ItemMath.DefaultSquareMaskSize;

            float framingSide = framing != null
                ? framing.ResolvedSquareMaskSize
                : ItemMath.DefaultSquareMaskSize;
            if (framingSide < ItemMath.MinSquareMaskSize)
                framingSide = ItemMath.DefaultSquareMaskSize;

            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            float artW = Mathf.Max(1f, art.rect.width);
            float artH = Mathf.Max(1f, art.rect.height);
            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                framingSide, framingSide, artW, artH, artFraming, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            float fit = liveSide / framingSide;
            artRect.anchorMin = artRect.anchorMax = new Vector2(0.5f, 0.5f);
            artRect.pivot = new Vector2(0.5f, 0.5f);
            artRect.sizeDelta = new Vector2(Mathf.Max(1f, sizeW * fit), Mathf.Max(1f, sizeH * fit));
            artRect.anchoredPosition = new Vector2(posX * fit, posY * fit);
            artRect.localScale = new Vector3(scaleX, scaleY, 1f);
            artRect.localRotation = Quaternion.Euler(0f, 0f, rot);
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
