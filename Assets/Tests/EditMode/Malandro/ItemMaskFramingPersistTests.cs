using System;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de persistencia MaskSize (Hierarchy Rect Tool → asset).
    /// Solo Malandro.Core + YAML: Malandro.Tests.asmdef no referencia Assembly-CSharp (Content).
    /// </summary>
    public sealed class ItemMaskFramingPersistTests
    {
        private static string MatchCanvasPrefabPath =>
            Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab");

        private static string ItemDefinitionSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Content/ItemDefinition.cs");

        private static string ItemArtSlotsSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Content/ItemArtSlots.cs");

        [Test]
        public void SquareMaskSizeFromSizeDelta_MatchesRectToolLargerAxis()
        {
            // Rect Tool puede dejar width≠height; el lado guardado es el mayor.
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(140f, 100f), Is.EqualTo(140f));
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(40f, 96f), Is.EqualTo(96f));
        }

        [Test]
        public void ItemMaskFraming_SourceDeclaresMaskSizeField()
        {
            // Persist path: SerializedProperty "MaskSize" on ItemMaskFraming (Inspector + Rect Tool capture).
            Assert.That(File.Exists(ItemArtSlotsSourcePath), Is.True);
            string src = File.ReadAllText(ItemArtSlotsSourcePath);
            StringAssert.Contains("public float MaskSize", src);
            StringAssert.Contains("public Vector2 MaskOffset", src);
            StringAssert.Contains("class ItemMaskFraming", src);
        }

        [Test]
        public void ItemDefinition_SourceDeclaresMaskFramingsArray()
        {
            Assert.That(File.Exists(ItemDefinitionSourcePath), Is.True);
            string src = File.ReadAllText(ItemDefinitionSourcePath);
            StringAssert.Contains("ItemMaskFraming[] MaskFramings", src);
        }

        [Test]
        public void ItemDefinition_HasNoHoldArt_AndLocalizedCodexDescription()
        {
            Assert.That(File.Exists(ItemDefinitionSourcePath), Is.True);
            string src = File.ReadAllText(ItemDefinitionSourcePath);
            StringAssert.DoesNotContain("HoldArt", src);
            StringAssert.Contains("LocalizedStringTable CodexDescription", src);
            StringAssert.DoesNotContain("bool holdActive", src);
        }

        [Test]
        public void ItemDefinition_DeclaresCooldownKindAndCount()
        {
            Assert.That(File.Exists(ItemDefinitionSourcePath), Is.True);
            string src = File.ReadAllText(ItemDefinitionSourcePath);
            StringAssert.Contains("ItemCooldownKind CooldownKind", src);
            StringAssert.Contains("int CooldownCount", src);
            StringAssert.Contains("HasCooldown", src);
        }

        [Test]
        public void PCerdos_PlayerTeam_EquipsTrompoOnBothItemSlots()
        {
            string teamPath = Path.Combine(Application.dataPath, "Teams/PCerdos/PCerdos.asset");
            Assert.That(File.Exists(teamPath), Is.True);
            string yaml = File.ReadAllText(teamPath);
            StringAssert.Contains("ItemSlot0:", yaml);
            StringAssert.Contains("ItemSlot1:", yaml);
            StringAssert.Contains("guid: 0bdac753964f5bc448eaae5a78841af8", yaml);
        }

        [Test]
        public void EditMode_PowerupSlotsFollowTeamItemSlots()
        {
            string slotPath = Path.Combine(Application.dataPath, "Malandro/Presentation/ItemSlotView.cs");
            string teamEditorPath = Path.Combine(Application.dataPath, "Editor/Malandro/TeamDefinitionEditor.cs");
            string castPath = Path.Combine(Application.dataPath, "Editor/Malandro/MatchSeatCastPreview.cs");
            string artPath = Path.Combine(Application.dataPath, "Editor/Malandro/ItemDefinitionArtEditor.cs");
            Assert.That(File.Exists(slotPath), Is.True);
            string slotSrc = File.ReadAllText(slotPath);
            StringAssert.Contains("EditorRefreshAllSlotsFromTeam", slotSrc);
            StringAssert.Contains("if (onlyMatching && !view.UsesItem(item))", slotSrc);
            StringAssert.Contains("return teamItem == item;", slotSrc);
            StringAssert.Contains(
                "Assets/Resources/Malandro/MatchLayoutSettings.asset", slotSrc);

            string teamSrc = File.ReadAllText(teamEditorPath);
            StringAssert.Contains("EditorRefreshAllSlotsFromTeam", teamSrc);

            string castSrc = File.ReadAllText(castPath);
            StringAssert.Contains("obj is ItemDefinition", castSrc);
            StringAssert.Contains("EditorRefreshAllSlotsFromTeam", castSrc);

            string artSrc = File.ReadAllText(artPath);
            StringAssert.Contains("EditorApplyItemToAllSlots(item, onlyMatching: true)", artSrc);
            StringAssert.DoesNotContain("EditorApplyItemToAllSlots(item, onlyMatching: false)", artSrc);
            StringAssert.Contains("AmuletSlotView.EditorRefreshAll()", artSrc);
            StringAssert.Contains("AmuletSlotView.EditorApplyItemToMatchingSlots(item)", artSrc);
        }

        [Test]
        public void MultiplierAsset_UsesTrompo2MasterArt()
        {
            string path = Path.Combine(Application.dataPath, "Items/trompos/trompo_multiplicador.asset");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("guid: 37b658fc8cdb0c84186184514a0a21ae", yaml);
            StringAssert.Contains("fileID: -5131565288598712595", yaml);
        }

        [Test]
        public void ItemSlotView_PlayOnEnableResolvesItemBeforeClick()
        {
            string path = Path.Combine(Application.dataPath, "Malandro/Presentation/ItemSlotView.cs");
            Assert.That(File.Exists(path), Is.True);
            string src = File.ReadAllText(path);
            StringAssert.Contains(": ResolveTeamItem();", src);
            StringAssert.Contains("Apply(playItem, applyMaskBoxFromFraming: true);", src);
            StringAssert.DoesNotContain("ItemDefinition playItem = ResolveEditModeItem();", src);
        }

        [Test]
        public void MatchView_ItemClickFailureRefreshesFeedback()
        {
            string path = Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs");
            Assert.That(File.Exists(path), Is.True);
            string src = File.ReadAllText(path);
            StringAssert.Contains("Sin ítem en este Powerup.", src);
            StringAssert.Contains("slot.ClearPlayItem();", src);
            StringAssert.DoesNotContain("if (item == null && team == playerTeam)", src);
            int sinItem = src.IndexOf("Sin ítem en este Powerup.", StringComparison.Ordinal);
            Assert.That(sinItem, Is.GreaterThanOrEqualTo(0));
            string after = src.Substring(sinItem, Math.Min(120, src.Length - sinItem));
            StringAssert.Contains("RefreshUI();", after);
        }

        [Test]
        public void ItemDefinition_DeclaresReusableCaidaBonusFields()
        {
            Assert.That(File.Exists(ItemDefinitionSourcePath), Is.True);
            string src = File.ReadAllText(ItemDefinitionSourcePath);
            StringAssert.Contains("ItemEffectKind EffectKind", src);
            StringAssert.Contains("int EffectDurationTurns", src);
            StringAssert.Contains("int ExtraCaidaDamage", src);
            StringAssert.Contains("int Multiplicador", src);
        }

        [Test]
        public void MatchCanvas_PowerupSlots_HaveItemMaskHierarchy()
        {
            Assert.That(File.Exists(MatchCanvasPrefabPath), Is.True);
            string yaml = File.ReadAllText(MatchCanvasPrefabPath);
            StringAssert.Contains("Item Mask", yaml);
            StringAssert.Contains("Malandro.Presentation.ItemSlotView", yaml);
            // Powerup 0 / Powerup 1 slots present for Rect Tool edits.
            StringAssert.Contains("Powerup 0", yaml);
            StringAssert.Contains("Powerup 1", yaml);
            // Tier Base baked in prefab (no Create during OnValidate).
            StringAssert.Contains("m_Name: Tier Base", yaml);
            StringAssert.Contains("TierBaseImage:", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 228.736, y: 228.736}", yaml);
        }

        [Test]
        public void ItemSlotView_PowerupMaskUsesStandardSize()
        {
            string slotPath = Path.Combine(Application.dataPath, "Malandro/Presentation/ItemSlotView.cs");
            string mathPath = Path.Combine(Application.dataPath, "Malandro/Core/ItemTypes.cs");
            Assert.That(File.Exists(slotPath), Is.True);
            Assert.That(File.Exists(mathPath), Is.True);
            string slotSrc = File.ReadAllText(slotPath);
            string mathSrc = File.ReadAllText(mathPath);
            StringAssert.Contains("float framingSide = ItemMath.DefaultSquareMaskSize;", slotSrc);
            StringAssert.DoesNotContain("framing.ResolvedSquareMaskSize", slotSrc);
            StringAssert.Contains("DefaultSquareMaskSize = 228.736f", mathSrc);
        }

        [Test]
        public void ItemsBase_HasTierSpriteFiles()
        {
            string folder = Path.Combine(Application.dataPath, "Items/base");
            Assert.That(Directory.Exists(folder), Is.True);
            Assert.That(File.Exists(Path.Combine(folder, "gris.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(folder, "azul.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(folder, "morado.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(folder, "dorado.png")), Is.True);
        }

        [Test]
        public void ItemTierBaseLibrary_ResourcesAsset_ReferencesBaseSprites()
        {
            string libPath = Path.Combine(
                Application.dataPath, "Resources/Malandro/ItemTierBaseLibrary.asset");
            Assert.That(File.Exists(libPath), Is.True);
            string yaml = File.ReadAllText(libPath);
            // GUIDs of Assets/Items/base/{gris,azul,morado,dorado}.png
            StringAssert.Contains("guid: 1632e59b002d9a442b4ba34ec9769d50", yaml); // gris
            StringAssert.Contains("guid: 48ab9ed8065a56d42958623eff4ce02a", yaml); // azul
            StringAssert.Contains("guid: 96a9b79a7791dfd4ab26a6bfdb2b972b", yaml); // morado
            StringAssert.Contains("guid: a0bff3a79dac7264c90716f9adc2604e", yaml); // dorado
        }
    }
}
