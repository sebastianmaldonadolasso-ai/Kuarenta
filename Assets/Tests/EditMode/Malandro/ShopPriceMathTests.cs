using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ShopPriceMathTests
    {
        [Test]
        public void StandardPrices_FollowTierAndSkin()
        {
            Assert.That(ShopPriceMath.StandardPrice(ItemTier.Gris), Is.EqualTo(30));
            Assert.That(ShopPriceMath.StandardPrice(ItemTier.Azul), Is.EqualTo(60));
            Assert.That(ShopPriceMath.StandardPrice(ItemTier.Morado), Is.EqualTo(80));
            Assert.That(ShopPriceMath.StandardPrice(ItemTier.Dorado), Is.EqualTo(150));
            Assert.That(ShopPriceMath.CharacterSkinSucres, Is.EqualTo(200));
        }

        [Test]
        public void EmptyPrecio_UsesStandardTierPrice()
        {
            Assert.That(ShopPriceMath.ResolveItemPrice(ItemTier.Gris, null), Is.EqualTo(30));
            Assert.That(ShopPriceMath.ResolveItemPrice(ItemTier.Azul, ""), Is.EqualTo(60));
            Assert.That(ShopPriceMath.ResolveItemPrice(ItemTier.Morado, "  "), Is.EqualTo(80));
            Assert.That(ShopPriceMath.ResolveItemPriceText(ItemTier.Dorado, null), Is.EqualTo("150"));
        }

        [Test]
        public void WrittenPrecio_ReplacesStandardTierPrice()
        {
            Assert.That(ShopPriceMath.ResolveItemPrice(ItemTier.Gris, "45"), Is.EqualTo(45));
            Assert.That(ShopPriceMath.ResolveItemPrice(ItemTier.Azul, "0"), Is.EqualTo(0));
            Assert.That(ShopPriceMath.ResolveItemPriceText(ItemTier.Morado, " 12 "), Is.EqualTo("12"));
            Assert.That(ShopPriceMath.HasWrittenPrice(""), Is.False);
            Assert.That(ShopPriceMath.HasWrittenPrice("45"), Is.True);
        }

        [Test]
        public void CanAfford_RequiresEnoughSucres()
        {
            Assert.That(ShopPriceMath.CanAfford(30, 30), Is.True);
            Assert.That(ShopPriceMath.CanAfford(29, 30), Is.False);
            Assert.That(ShopPriceMath.CanAfford(0, 0), Is.True);
            Assert.That(ShopPriceMath.CanAfford(10, -1), Is.False);
        }
    }
}
