using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Caja de la tienda. Color, icono, diamante y descripción viven en la escena.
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

        private void OnEnable()
        {
            ShowPrice();
        }

        private void Update()
        {
            ShowPrice();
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
    }
}
