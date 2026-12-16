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
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Hold), Is.EqualTo("Hold"));
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Codex), Is.EqualTo("Codex"));
        }

        [Test]
        public void ClampSlot_KeepsValidIndices()
        {
            Assert.That(ItemMath.ClampSlot(ItemSlotId.Slot0), Is.EqualTo(ItemSlotId.Slot0));
            Assert.That(ItemMath.ClampSlot(ItemSlotId.Slot1), Is.EqualTo(ItemSlotId.Slot1));
            Assert.That(ItemMath.ClampSlot((ItemSlotId)(-1)), Is.EqualTo(ItemSlotId.Slot0));
            Assert.That(ItemMath.ClampSlot((ItemSlotId)9), Is.EqualTo(ItemSlotId.Slot1));
        }
    }
}
