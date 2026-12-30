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
        public void TypeFlags_AreExclusive()
        {
            Assert.That(ItemMath.HasType(ItemTypeFlags.Consumable, ItemTypeFlags.Consumable), Is.True);
            Assert.That(ItemMath.HasType(ItemTypeFlags.Consumable, ItemTypeFlags.Cooldown), Is.False);
            Assert.That(ItemMath.HasType(ItemTypeFlags.Cooldown, ItemTypeFlags.Special), Is.False);
            Assert.That(ItemMath.HasType(ItemTypeFlags.None, ItemTypeFlags.Consumable), Is.False);
            Assert.That(
                ItemMath.ClampTypeFlags(ItemTypeFlags.Consumable | ItemTypeFlags.Cooldown),
                Is.EqualTo(ItemTypeFlags.Cooldown));
            Assert.That(
                ItemMath.ClampTypeFlags(ItemTypeFlags.Consumable | ItemTypeFlags.Special),
                Is.EqualTo(ItemTypeFlags.Consumable));
            Assert.That(ItemMath.TypeFlagDisplaySpanish(ItemTypeFlags.None), Is.EqualTo("None"));
            Assert.That(ItemMath.TypeFlagDisplaySpanish(ItemTypeFlags.Special), Is.EqualTo("Special"));
            Assert.That(ItemMath.UsesCooldownSettings(ItemTypeFlags.Consumable), Is.True);
            Assert.That(ItemMath.UsesCooldownSettings(ItemTypeFlags.Cooldown), Is.True);
            Assert.That(ItemMath.UsesCooldownSettings(ItemTypeFlags.None), Is.False);
            Assert.That(ItemMath.UsesCooldownSettings(ItemTypeFlags.Special), Is.False);

            string editorSrc = System.IO.File.ReadAllText(
                System.IO.Path.Combine(UnityEngine.Application.dataPath, "Editor/Malandro/ItemDefinitionArtEditor.cs"));
            StringAssert.Contains("EditorGUILayout.Popup", editorSrc);
            StringAssert.Contains("\"None\"", editorSrc);
            StringAssert.Contains("\"Consumable\"", editorSrc);
            StringAssert.Contains("\"Cooldown\"", editorSrc);
            StringAssert.Contains("\"Special\"", editorSrc);
            StringAssert.DoesNotContain("EnumFlagsField", editorSrc);
            StringAssert.DoesNotContain("PropertyField(\n                typeFlagsProp", editorSrc);
            StringAssert.Contains("UsesCooldownSettings", editorSrc);
            StringAssert.Contains("Unidad", editorSrc);
            StringAssert.Contains("Cantidad", editorSrc);
            StringAssert.Contains("CooldownResumenSpanish", editorSrc);
        }

        [Test]
        public void CooldownKind_ClampAndSpanishLabels()
        {
            Assert.That(
                ItemMath.ClampCooldownKind((ItemCooldownKind)(-1)),
                Is.EqualTo(ItemCooldownKind.PorMano));
            Assert.That(
                ItemMath.ClampCooldownKind((ItemCooldownKind)99),
                Is.EqualTo(ItemCooldownKind.PorRun));
            Assert.That(
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorMano),
                Is.EqualTo("Por mano"));
            Assert.That(
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorTurno),
                Is.EqualTo("Por turno"));
            Assert.That(
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorRonda),
                Is.EqualTo("Por ronda"));
            Assert.That(
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorPartida),
                Is.EqualTo("Por partida"));
            Assert.That(
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorRun),
                Is.EqualTo("Por run"));
            Assert.That(ItemMath.ClampCooldownCount(-3), Is.EqualTo(0));
            Assert.That(ItemMath.ClampCooldownCount(50), Is.EqualTo(50));
            Assert.That(ItemMath.ClampCooldownCount(9999), Is.EqualTo(999));
            Assert.That(ItemMath.TypeFlagDisplaySpanish(ItemTypeFlags.Consumable), Is.EqualTo("Consumable"));
        }

        [Test]
        public void PlayerItems_OnlyOnInOwnTurn()
        {
            Assert.That(ItemCooldownMath.PlayerHasTurnForItems(SeatId.Player, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerHasTurnForItems(SeatId.Player, true), Is.False);
            Assert.That(ItemCooldownMath.DimItemOffTurn(true, false, false), Is.False);
            Assert.That(ItemCooldownMath.DimItemOffTurn(false, false, false), Is.True);
            Assert.That(ItemCooldownMath.DimItemOffTurn(false, true, false), Is.True);
            Assert.That(ItemCooldownMath.DimItemOffTurn(false, true, true), Is.False);
            Assert.That(ItemCooldownMath.PlayerItemLooksInactive(true, true, false, false, false), Is.False);
            Assert.That(ItemCooldownMath.PlayerItemLooksInactive(false, true, false, false, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerItemLooksInactive(true, false, false, false, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerItemLooksInactive(true, true, true, false, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerItemLooksInactive(true, false, false, true, false), Is.False);
            Assert.That(ItemCooldownMath.PlayerSlotLooksInactive(false, true, true, false, false, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerSlotLooksInactive(false, false, false, false, false, false), Is.True);
            Assert.That(ItemCooldownMath.PlayerSlotLooksInactive(true, true, true, false, false, false), Is.False);
            Assert.That(ItemCooldownMath.PlayerSlotLooksInactive(true, false, true, false, false, false), Is.True);

            foreach (SeatId seat in new[] { SeatId.RivalA, SeatId.Partner, SeatId.RivalB })
            {
                Assert.That(ItemCooldownMath.PlayerHasTurnForItems(seat, false), Is.False);
                foreach (ItemEffectKind kind in System.Enum.GetValues(typeof(ItemEffectKind)))
                {
                    var sim = new MatchSimulation(5);
                    sim.State.Table.Add(new Card(Suit.S, 13));
                    sim.State.Hp[0] = 10;
                    sim.State.CurrentSeat = seat;
                    var events = sim.Apply(new UseItemCommand(TeamId.Us, 0, kind, 1, 3, true,
                        ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.Player));
                    Assert.That(events.Exists(e => e.Kind == "IllegalCommand"), Is.True, kind + " " + seat);
                }
            }
        }

        [Test]
        public void HudIconState_EffectActiveBeatsCooldown_AvailableIsNormal()
        {
            Assert.That(
                ItemCooldownMath.ResolveHudIconState(true, false),
                Is.EqualTo(ItemHudIconState.EffectActive));
            Assert.That(
                ItemCooldownMath.ResolveHudIconState(false, false),
                Is.EqualTo(ItemHudIconState.Cooldown));
            Assert.That(
                ItemCooldownMath.ResolveHudIconState(false, true),
                Is.EqualTo(ItemHudIconState.Available));

            float r, g, b;
            ItemCooldownMath.EffectActiveRgb(out r, out g, out b);
            Assert.That(b, Is.GreaterThan(r));
            Assert.That(b, Is.GreaterThan(g));

            ItemCooldownMath.UnavailableRgb(out r, out g, out b);
            Assert.That(r, Is.EqualTo(ItemCooldownMath.UnavailableDimFactor));
            Assert.That(g, Is.EqualTo(r));
            Assert.That(b, Is.EqualTo(r));
        }

        [Test]
        public void SituationKey_MatchesEnumName()
        {
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Icon), Is.EqualTo("Icon"));
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Codex), Is.EqualTo("Codex"));
            Assert.That(ItemMath.SituationKey(ItemArtSituation.TeamSelect), Is.EqualTo("TeamSelect"));
            Assert.That(ItemMath.SituationKey(ItemArtSituation.Reward), Is.EqualTo("Reward"));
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
            Assert.That(ItemMath.DefaultSquareMaskSize, Is.EqualTo(228.736f));
            Assert.That(ItemMath.ClampSquareMaskSize(0f), Is.EqualTo(ItemMath.MinSquareMaskSize));
            Assert.That(ItemMath.ClampSquareMaskSize(9999f), Is.EqualTo(ItemMath.MaxSquareMaskSize));
            Assert.That(ItemMath.ClampSquareMaskSize(228.736f), Is.EqualTo(228.736f));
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
                ItemMath.SquareMaskSizeFromSizeDelta(2000f, 2000f),
                Is.EqualTo(ItemMath.MaxSquareMaskSize));
        }
    }
}
