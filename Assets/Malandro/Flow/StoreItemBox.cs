using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Caja de la tienda. Color, icono y descripción viven en la escena.
    /// El diamante es el mismo fondo de tier del preview del popup de versus.
    /// El precio sale del ítem: Precio si está escrito, si no el estándar del tier.
    /// El código no mueve el layout ni pisa la descripción.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class StoreItemBox : MonoBehaviour
    {
        [Tooltip("Fondo de la caja. El color se cambia en el Inspector.")]
        public Image Box;

        public Text Price;
        public Image Diamond;
        public Image Icon;
        public Text Description;

        [Tooltip("Ítem de esta caja. Vacío = caja sin precio.")]
        public ItemDefinition Item;

        [Tooltip("Diamantes del preview de versus: Assets/Art/UI/versus_screen/items/big_item_bg_*.png")]
        public Sprite GrayDiamond;
        public Sprite BlueDiamond;
        public Sprite PurpleDiamond;
        public Sprite GoldDiamond;

        private void OnEnable()
        {
            ShowPrice();
            ShowDiamond();
        }

        private void Update()
        {
            ShowPrice();
            ShowDiamond();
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

        public void ShowDiamond()
        {
            if (Diamond == null || Item == null) return;

            Sprite next = DiamondFor(Item.Tier);
            if (next == null) return;
            if (Diamond.sprite != next)
                Diamond.sprite = next;
            if (!Diamond.enabled)
                Diamond.enabled = true;
            if (Diamond.color != Color.white)
                Diamond.color = Color.white;
            if (!Diamond.preserveAspect)
                Diamond.preserveAspect = true;
            if (Diamond.raycastTarget)
                Diamond.raycastTarget = false;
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
