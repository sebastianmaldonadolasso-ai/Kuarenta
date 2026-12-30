using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Tienda. Madrina usa Shop framing y la máscara de tienda.
    /// En Play cada caja recibe un ítem al azar del pool general.
    /// No escribe textos de la escena ni mueve cajas, botones o el contador.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class StoreScreen : MonoBehaviour
    {
        public CharacterDefinition Shopkeeper;
        public MaskDefinition ShopMask;
        public RectTransform PortraitMask;
        public Image PortraitMaskImage;
        public Image Portrait;

        public StoreItemBox[] Boxes;
        public RunSucreTotalView Sucres;
        public Button SellButton;
        public SceneLoadButton LeaveButton;

        private CharacterDefinition framedCharacter;
        private Vector2 framedOffset;
        private float framedZoom;
        private float framedRotation;
        private bool framedFlipX;
        private bool framedFlipY;
        private bool framingApplied;

        private void OnEnable()
        {
            FillPoolBoxes();
            PaintShopkeeper();
        }

        /// <summary>
        /// En Play llena las 10 cajas con ítems únicos del pool general.
        /// En edición deja los ítems de la escena para no pisar el layout.
        /// </summary>
        public void FillPoolBoxes()
        {
            if (!Application.isPlaying) return;
            if (Boxes == null || Boxes.Length == 0) return;

            ItemDefinition[] stock = LoadShopVisit();
            if (stock == null || stock.Length == 0)
            {
                stock = ItemPool.DrawShop(Boxes.Length);
                RememberShopVisit(stock);
            }

            for (int i = 0; i < Boxes.Length; i++)
            {
                StoreItemBox box = Boxes[i];
                if (box == null) continue;
                box.Item = stock != null && i < stock.Length ? stock[i] : null;
                box.ShowDrawnItem();
            }
        }

        private static ItemDefinition[] LoadShopVisit()
        {
            string[] keys = RunMapState.ShopVisitKeys;
            if (keys == null || keys.Length == 0) return null;
            var items = new ItemDefinition[keys.Length];
            int found = 0;
            for (int i = 0; i < keys.Length; i++)
            {
                items[i] = ItemPool.Load(keys[i]);
                if (items[i] != null && !ItemPool.ShopBelongs(items[i]))
                    items[i] = null;
                if (items[i] != null) found++;
            }
            return found > 0 ? items : null;
        }

        private static void RememberShopVisit(ItemDefinition[] stock)
        {
            if (stock == null)
            {
                RunMapState.RememberShopVisit(null);
                return;
            }

            var keys = new string[stock.Length];
            for (int i = 0; i < stock.Length; i++)
                keys[i] = ItemPool.KeyOf(stock[i]);
            RunMapState.RememberShopVisit(keys);
        }

        public void PaintShopkeeper()
        {
            if (Portrait == null) return;

            CharacterDefinition character = Shopkeeper;
            Sprite art = null;
            if (character != null)
            {
                art = character.ResolveArt(CharacterArtSituation.Portrait, false);
                if (art == null)
                    art = character.MasterArt != null ? character.MasterArt : character.Portrait;
            }

            Portrait.sprite = art;
            Portrait.enabled = art != null;
            Portrait.preserveAspect = false;
            ApplyShopMask();
            ApplyShopFraming(character);
        }

        public void RefreshShopFraming(CharacterDefinition character)
        {
            framingApplied = false;
            if (character != null)
                Shopkeeper = character;
            PaintShopkeeper();
        }

        private void ApplyShopMask()
        {
            if (PortraitMaskImage == null || ShopMask == null) return;
            if (PortraitMaskImage.sprite == null)
            {
                Sprite sprite = ShopMask.ResolvedMaskSprite;
                if (sprite != null)
                    PortraitMaskImage.sprite = sprite;
            }
            PortraitMaskImage.type = Image.Type.Simple;
            PortraitMaskImage.preserveAspect = false;
            PortraitMaskImage.enabled = true;
        }

        /// <summary>
        /// Aplica Shop framing de la ficha a Madrina/Art. Si ya se aplicó el mismo valor, no lo pisa.
        /// </summary>
        public void ApplyShopFraming(CharacterDefinition character)
        {
            if (Portrait == null || character == null) return;
            CharacterShopFraming framing = character.ShopFraming;
            if (framing == null) return;

            ArtFraming resolved = framing.ToFraming();
            if (framingApplied
                && framedCharacter == character
                && framedOffset == framing.Offset
                && Mathf.Approximately(framedZoom, resolved.Zoom)
                && Mathf.Approximately(framedRotation, resolved.RotationDegrees)
                && framedFlipX == resolved.FlipX
                && framedFlipY == resolved.FlipY)
                return;

            RectTransform art = Portrait.rectTransform;
            if (art == null) return;
            Sprite sprite = Portrait.sprite;
            if (sprite == null) return;

            RectTransform mask = PortraitMask != null ? PortraitMask : art.parent as RectTransform;
            Rect maskRect = mask != null ? mask.rect : new Rect(0f, 0f, 900f, 1400f);
            float maskW = Mathf.Max(1f, Mathf.Abs(maskRect.width));
            float maskH = Mathf.Max(1f, Mathf.Abs(maskRect.height));

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                sprite.rect.width, sprite.rect.height,
                resolved, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            art.anchorMin = new Vector2(0.5f, 0.5f);
            art.anchorMax = new Vector2(0.5f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(sizeW, sizeH);
            art.anchoredPosition = new Vector2(posX, posY);
            art.localScale = new Vector3(sx, sy, 1f);
            art.localRotation = Quaternion.Euler(0f, 0f, rot);

            framedCharacter = character;
            framedOffset = framing.Offset;
            framedZoom = resolved.Zoom;
            framedRotation = resolved.RotationDegrees;
            framedFlipX = resolved.FlipX;
            framedFlipY = resolved.FlipY;
            framingApplied = true;
        }
    }
}
