using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Caja de la tienda. Color, icono y descripción viven en la escena.
    /// El diamante es el mismo fondo de tier del preview del popup de versus.
    /// El precio sale del ítem: Precio si está escrito, si no el estándar del tier.
    /// Un click compra el ítem si alcanza el total de sucres. La caja vacía no hace nada.
    /// En edición el código no mueve el layout ni pisa la descripción.
    /// En Play, ShowDrawnItem pinta el ítem sorteado del pool.
    /// Si la descripción no cabe a 32, el tamaño baja a 28.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class StoreItemBox : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("Fondo de la caja. El color se cambia en el Inspector.")]
        public Image Box;

        public Text Price;
        public Image Diamond;
        public Image Icon;
        public Text Description;

        [Tooltip("Ítem o Amuleto. El texto y las traducciones se editan en el Inspector.")]
        public Text Kind;

        [Tooltip("Color del Kind cuando la caja es un ítem.")]
        public Color ColorKindItem = new Color(0.55f, 0.82f, 1f, 1f);

        [Tooltip("Color del Kind cuando la caja es un amuleto.")]
        public Color ColorKindAmuleto = new Color(1f, 0.58f, 0.78f, 1f);

        [Tooltip("Ítem de esta caja. Vacío = caja sin precio.")]
        public ItemDefinition Item;

        [Tooltip("Diamantes del preview de versus: Assets/Art/UI/versus_screen/items/big_item_bg_*.png")]
        public Sprite GrayDiamond;
        public Sprite BlueDiamond;
        public Sprite PurpleDiamond;
        public Sprite GoldDiamond;

        private const float SoldDarken = 0.45f;
        private const int DescriptionSize = 32;
        private const int DescriptionSizeLong = 28;
        private bool sold;
        private bool colorsSaved;
        private Color boxColor;
        private Color diamondColor;
        private Color iconColor;
        private Color priceColor;
        private Color descriptionColor;
        private Color kindColor;

        private void OnEnable()
        {
            ShowPrice();
            ShowDiamond();
            ShowDescriptionSize();
            ShowKindColor();
            ShowBought();
        }

        private void Update()
        {
            ShowPrice();
            ShowDiamond();
            ShowDescriptionSize();
            ShowKindColor();
            ShowBought();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            TryBuy();
        }

        public bool TryBuy()
        {
            if (!Application.isPlaying) return false;
            if (Item == null) return false;
            if (RunMapState.ShopBoxBought(gameObject.name))
            {
                ApplySoldLook();
                return false;
            }

            if (!RunMapState.TryBuyShopItem(Item, Item.ResolvedShopPrice, gameObject.name))
                return false;

            ApplySoldLook();
            return true;
        }

        /// <summary>
        /// Pinta ícono, descripción y tipo del ítem sorteado. Solo en Play.
        /// No mueve el rectángulo del ícono ni el resto del layout.
        /// </summary>
        public void ShowDrawnItem()
        {
            if (!Application.isPlaying) return;

            if (Icon != null)
            {
                Sprite art = Item != null ? Item.ResolveArt(ItemArtSituation.Icon) : null;
                Icon.sprite = art;
                Icon.enabled = art != null;
                Icon.preserveAspect = true;
            }

            if (Description != null && Item != null && Item.CodexDescription != null)
            {
                LocalizedUiText localized = Description.GetComponent<LocalizedUiText>();
                if (localized != null)
                {
                    if (localized.Copy == null)
                        localized.Copy = new LocalizedText4();
                    localized.Copy.English = Item.CodexDescription.GetText(LocaleCodes.English);
                    localized.Copy.French = Item.CodexDescription.GetText(LocaleCodes.French);
                    localized.Copy.Spanish = Item.CodexDescription.GetText(LocaleCodes.Spanish);
                    localized.Copy.Portuguese = Item.CodexDescription.GetText(LocaleCodes.Portuguese);
                    localized.Apply();
                }
            }

            if (Kind != null && Item != null)
            {
                LocalizedUiText localized = Kind.GetComponent<LocalizedUiText>();
                if (localized != null)
                {
                    if (localized.Copy == null)
                        localized.Copy = new LocalizedText4();
                    bool amulet = Item.PassiveAmulet;
                    localized.Copy.English = amulet ? "Amulet" : "Item";
                    localized.Copy.French = amulet ? "Amulette" : "Objet";
                    localized.Copy.Spanish = amulet ? "Amuleto" : "Ítem";
                    localized.Copy.Portuguese = amulet ? "Amuleto" : "Item";
                    localized.Apply();
                }
            }

            ShowPrice();
            ShowDiamond();
            ShowDescriptionSize();
            ShowKindColor();
            ShowBought();
        }

        public void ShowPrice()
        {
            if (Price == null || Item == null) return;

            string next = Item.ResolvedShopPriceText;
            LocalizedUiText localized = Price.GetComponent<LocalizedUiText>();
            if (localized != null)
            {
                if (localized.Copy == null)
                    localized.Copy = new LocalizedText4();
                if (localized.Copy.English != next
                    || localized.Copy.French != next
                    || localized.Copy.Spanish != next
                    || localized.Copy.Portuguese != next)
                {
                    localized.Copy.English = next;
                    localized.Copy.French = next;
                    localized.Copy.Spanish = next;
                    localized.Copy.Portuguese = next;
                }
            }

            if (Price.text != next)
                Price.text = next;
        }

        public void ShowDescriptionSize()
        {
            if (Description == null) return;
            Text label = Description;
            string copy = label.text;
            if (string.IsNullOrEmpty(copy)) return;

            RectTransform rect = label.rectTransform;
            if (rect == null) return;
            Vector2 size = rect.rect.size;
            if (size.x < 1f || size.y < 1f) return;

            int next = DescriptionFits(label, copy, size, DescriptionSize) ? DescriptionSize : DescriptionSizeLong;
            if (label.fontSize != next)
                label.fontSize = next;
        }

        public void ShowKindColor()
        {
            if (Kind == null || Item == null) return;
            if (sold) return;

            Color next = Item.PassiveAmulet ? ColorKindAmuleto : ColorKindItem;
            if (Kind.color != next)
                Kind.color = next;
        }

        public void ShowDiamond()
        {
            if (Diamond == null || Item == null) return;

            Sprite next = DiamondFor(Item.Tier);
            if (next == null) return;
            if (Diamond.sprite != next)
                Diamond.sprite = next;
            if (!Diamond.enabled)
                Diamond.enabled = true;
            if (!sold && Diamond.color != Color.white)
                Diamond.color = Color.white;
            if (!Diamond.preserveAspect)
                Diamond.preserveAspect = true;
            if (Diamond.raycastTarget)
                Diamond.raycastTarget = false;
        }

        private void ShowBought()
        {
            if (!Application.isPlaying || Item == null) return;
            if (RunMapState.ShopBoxBought(gameObject.name))
                ApplySoldLook();
        }

        private void ApplySoldLook()
        {
            if (!Application.isPlaying) return;
            SaveColors();
            if (Box != null)
                Box.color = Darken(boxColor);
            if (Diamond != null)
                Diamond.color = Darken(diamondColor);
            if (Icon != null)
                Icon.color = Darken(iconColor);
            if (Price != null)
                Price.color = Darken(priceColor);
            if (Description != null)
                Description.color = Darken(descriptionColor);
            if (Kind != null)
                Kind.color = Darken(kindColor);

            UiHoverScale hover = GetComponent<UiHoverScale>();
            if (hover != null && hover.enabled)
                hover.StopHover();
            sold = true;
        }

        private void SaveColors()
        {
            if (colorsSaved) return;
            if (Box != null) boxColor = Box.color;
            if (Diamond != null) diamondColor = Diamond.color;
            if (Icon != null) iconColor = Icon.color;
            if (Price != null) priceColor = Price.color;
            if (Description != null) descriptionColor = Description.color;
            if (Kind != null) kindColor = Kind.color;
            colorsSaved = true;
        }

        private static Color Darken(Color color)
        {
            return new Color(color.r * SoldDarken, color.g * SoldDarken, color.b * SoldDarken, color.a);
        }

        private static bool DescriptionFits(Text label, string copy, Vector2 size, int fontSize)
        {
            TextGenerationSettings settings = label.GetGenerationSettings(size);
            settings.fontSize = fontSize;
            settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.generateOutOfBounds = true;
            float unit = label.pixelsPerUnit;
            if (unit <= 0f) unit = 1f;
            float height = label.cachedTextGeneratorForLayout.GetPreferredHeight(copy, settings) / unit;
            return height <= size.y + 0.5f;
        }

        private Sprite DiamondFor(Malandro.Core.ItemTier tier)
        {
            switch (Malandro.Core.ItemMath.ClampTier(tier))
            {
                case Malandro.Core.ItemTier.Azul: return BlueDiamond;
                case Malandro.Core.ItemTier.Morado: return PurpleDiamond;
                case Malandro.Core.ItemTier.Dorado: return GoldDiamond;
                default: return GrayDiamond;
            }
        }
    }
}
