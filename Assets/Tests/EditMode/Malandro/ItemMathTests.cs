using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ItemMathTests
    {
        [Test]
        public void SlotsPerTeam_IsTwo()
        {
            Assert.That(ItemMath.SlotsPerTeam, Is.EqualTo(2));
            Assert.That(ItemMath.IsValidSlotIndex(0), Is.True);
            Assert.That(ItemMath.IsValidSlotIndex(1), Is.True);
            Assert.That(ItemMath.IsValidSlotIndex(2), Is.False);
            Assert.That(ItemMath.IsValidSlotIndex(-1), Is.False);
        }

        [Test]
        public void ClampTier_StaysInGrisToDorado()
        {
            Assert.That(ItemMath.ClampTier(0), Is.EqualTo(1));
            Assert.That(ItemMath.ClampTier(99), Is.EqualTo(4));
            Assert.That(ItemMath.ClampTier(ItemTier.Azul), Is.EqualTo(ItemTier.Azul));
            Assert.That(ItemMath.TierDisplayNameSpanish(ItemTier.Dorado), Is.EqualTo("Dorado"));
            Assert.That(ItemMath.TierDisplayNameSpanish(ItemTier.Gris), Is.EqualTo("Gris"));
        }

        [Test]
        public void TypeFlags_CombineAndQuery()
        {
            ItemTypeFlags flags = ItemTypeFlags.Consumable | ItemTypeFlags.Cooldown;
            Assert.That(ItemMath.HasType(flags, ItemTypeFlags.Consumable), Is.True);
            Assert.That(ItemMath.HasType(flags, ItemTypeFlags.Cooldown), Is.True);
            Assert.That(ItemMath.HasType(flags, ItemTypeFlags.Special), Is.False);
            Assert.That(ItemMath.HasType(ItemTypeFlags.None, ItemTypeFlags.Consumable), Is.False);
        }

        [Test]
        public void SituationKey_MatchesEnumName()
        {
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Icon), Is.EqualTo("Icon"));
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Codex), Is.EqualTo("Codex"));
        }

        [Test]
        public void LocaleCodes_DefaultFour_AreEnPtFrEs()
        {
            Assert.That(LocaleCodes.DefaultFour, Is.EqualTo(new[] { "en", "pt", "fr", "es" }));
            Assert.That(LocaleCodes.DisplayLabel("en"), Is.EqualTo("English"));
            Assert.That(LocaleCodes.DisplayLabel("pt"), Is.EqualTo("Portuguese"));
            Assert.That(LocaleCodes.DisplayLabel("fr"), Is.EqualTo("French"));
            Assert.That(LocaleCodes.DisplayLabel("es"), Is.EqualTo("Spanish"));
            Assert.That(LocaleCodes.IsDefaultFour("EN"), Is.True);
            Assert.That(LocaleCodes.Normalize(" PT "), Is.EqualTo("pt"));
        }

        [Test]
        public void TierBaseFileName_MatchesItemsBaseFilenames()
        {
            Assert.That(ItemMath.TierBaseFileName(ItemTier.Gris), Is.EqualTo("gris"));
            Assert.That(ItemMath.TierBaseFileName(ItemTier.Azul), Is.EqualTo("azul"));
            Assert.That(ItemMath.TierBaseFileName(ItemTier.Morado), Is.EqualTo("morado"));
            Assert.That(ItemMath.TierBaseFileName(ItemTier.Dorado), Is.EqualTo("dorado"));
            Assert.That(ItemMath.TierBaseAssetFolder, Is.EqualTo("Assets/Items/base"));
        }

        [Test]
        public void ClampSlot_KeepsValidIndices()
        {
            Assert.That(ItemMath.ClampSlot(ItemSlotId.Slot0), Is.EqualTo(ItemSlotId.Slot0));
            Assert.That(ItemMath.ClampSlot(ItemSlotId.Slot1), Is.EqualTo(ItemSlotId.Slot1));
            Assert.That(ItemMath.ClampSlot((ItemSlotId)(-1)), Is.EqualTo(ItemSlotId.Slot0));
            Assert.That(ItemMath.ClampSlot((ItemSlotId)9), Is.EqualTo(ItemSlotId.Slot1));
        }

        [Test]
        public void SquareMaskSize_ClampsAndDefaults()
        {
            Assert.That(ItemMath.DefaultSquareMaskSize, Is.EqualTo(88f));
            Assert.That(ItemMath.ClampSquareMaskSize(0f), Is.EqualTo(ItemMath.MinSquareMaskSize));
            Assert.That(ItemMath.ClampSquareMaskSize(9999f), Is.EqualTo(ItemMath.MaxSquareMaskSize));
            Assert.That(ItemMath.ClampSquareMaskSize(88f), Is.EqualTo(88f));
        }

        [Test]
        public void SquareMaskSizeFromSizeDelta_UsesLargerAxisAndClamps()
        {
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(120f, 80f), Is.EqualTo(120f));
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(40f, 96f), Is.EqualTo(96f));
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(-150f, 90f), Is.EqualTo(150f));
            Assert.That(
                ItemMath.SquareMaskSizeFromSizeDelta(1f, 1f),
                Is.EqualTo(ItemMath.MinSquareMaskSize));
            Assert.That(
                ItemMath.SquareMaskSizeFromSizeDelta(900f, 900f),
                Is.EqualTo(ItemMath.MaxSquareMaskSize));
        }
    }
}
