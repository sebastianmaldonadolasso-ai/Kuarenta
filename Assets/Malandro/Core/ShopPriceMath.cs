using System.Globalization;

namespace Malandro.Core
{
    /// <summary>
    /// Precios de tienda. Precio vacío usa el estándar del tier.
    /// Un número en Precio reemplaza ese estándar.
    /// </summary>
    public static class ShopPriceMath
    {
        public const int GraySucres = 30;
        public const int BlueSucres = 60;
        public const int PurpleSucres = 80;
        public const int GoldSucres = 150;
        public const int CharacterSkinSucres = 200;

        public static int StandardPrice(ItemTier tier)
        {
            switch (ItemMath.ClampTier(tier))
            {
                case ItemTier.Azul: return BlueSucres;
                case ItemTier.Morado: return PurpleSucres;
                case ItemTier.Dorado: return GoldSucres;
                default: return GraySucres;
            }
        }

        public static bool HasWrittenPrice(string precio)
        {
            int written;
            return TryWrittenPrice(precio, out written);
        }

        public static bool TryWrittenPrice(string precio, out int price)
        {
            price = 0;
            if (string.IsNullOrWhiteSpace(precio)) return false;
            return int.TryParse(
                precio.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out price) && price >= 0;
        }

        public static int ResolveItemPrice(ItemTier tier, string precio)
        {
            int written;
            if (TryWrittenPrice(precio, out written)) return written;
            return StandardPrice(tier);
        }

        public static string ResolveItemPriceText(ItemTier tier, string precio)
        {
            return ResolveItemPrice(tier, precio).ToString(CultureInfo.InvariantCulture);
        }

        public static bool CanAfford(int sucres, int price)
        {
            return price >= 0 && sucres >= price;
        }
    }
}
