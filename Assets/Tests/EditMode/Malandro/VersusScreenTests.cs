using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de la pantalla VS. El asmdef de tests no referencia Flow.
    /// </summary>
    public sealed class VersusScreenTests
    {
        [Test]
        public void MapScreen_FightOpensVersus()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapScreen.cs"));
            StringAssert.Contains("VersusScene", src);
            StringAssert.Contains("LoadScene(scene)", src);
        }

        [Test]
        public void VersusScreen_PlayLoadsMatchAndKeepsAuthoredLabels()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusScreen.cs"));
            StringAssert.Contains("PlayMatch", src);
            StringAssert.Contains("MalandroMatch", src);
            StringAssert.Contains("CombatRival", src);
            StringAssert.Contains("GetAmuletSlot", src);
            StringAssert.Contains("EnsurePlayReceivesClicks", src);
            StringAssert.Contains("raycastTarget = true", src);
            StringAssert.DoesNotContain("title.text", src);
        }

        [Test]
        public void VsScene_HasEditableVersusLayout()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/VS.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: Background", yaml);
            StringAssert.Contains("m_Name: Player", yaml);
            StringAssert.Contains("m_Name: Rival", yaml);
            StringAssert.Contains("m_Name: Deck Card", yaml);
            StringAssert.Contains("m_Name: Deck Frame", yaml);
            StringAssert.Contains("m_Name: JUGAR", yaml);
            StringAssert.Contains("m_Text: JUGAR!", yaml);
            StringAssert.Contains("Malandro.Flow.VersusScreen", yaml);
            StringAssert.Contains("Malandro.Flow.TeamPhotoMaskView", yaml);
            StringAssert.Contains("m_Name: Frame Off", yaml);
        }

        [Test]
        public void VersusItemView_KeepsInspectorArtTransform()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemView.cs"));
            StringAssert.DoesNotContain("artRect.sizeDelta", src);
            StringAssert.DoesNotContain("artRect.anchoredPosition", src);
            StringAssert.DoesNotContain("artRect.localScale", src);
            StringAssert.DoesNotContain("ComputeMaskedArtLayout", src);
            StringAssert.Contains("FramedArts", src);
            StringAssert.Contains("FindFramedArt", src);
            StringAssert.DoesNotContain("framed.rectTransform", src);
            StringAssert.DoesNotContain("trompo_madera", src);
        }

        [Test]
        public void VsScene_HasEditablePerItemPopupArt()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/VS.unity");
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_Name: Art guagua_rellena", yaml);
            StringAssert.Contains("m_Name: Art licor_durazno", yaml);
            StringAssert.Contains("m_Name: Art licor_guaranda", yaml);
            StringAssert.Contains("m_Name: Art licor_serpiente", yaml);
            StringAssert.Contains("m_Name: Art canica", yaml);
            StringAssert.Contains("m_Name: Art trompo_madera", yaml);
            StringAssert.Contains("m_Name: Art trompo_multiplicador", yaml);
            StringAssert.Contains("FramedArts:", yaml);
            StringAssert.Contains("m_Name: Art diablillo", yaml);
            StringAssert.Contains("m_Name: Art tillo", yaml);
            StringAssert.Contains("m_Name: Art chontacuro", yaml);
            string slot = yaml.Substring(yaml.IndexOf("--- !u!114 &849003732"), 900);
            StringAssert.Contains("FramedArts:", slot);
            StringAssert.DoesNotContain("FramedArts: []", slot);
        }

        [Test]
        public void TeamPhotoMaskView_UsesOwnClipMaterial()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/TeamPhotoMaskView.cs"));
            StringAssert.Contains("clipInstance", src);
            StringAssert.Contains("HideAndDontSave", src);
        }

        [Test]
        public void VersusPhoto_IsReadOnlyByVersusScreen()
        {
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusScreen.cs"));
            string select = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/TeamSelectScreen.cs"));
            string photo = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/TeamPhotoMaskView.cs"));
            string editor = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/TeamDefinitionEditor.cs"));
            string team = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/TeamDefinition.cs"));
            StringAssert.Contains("ShowVersusTeam", versus);
            StringAssert.DoesNotContain("ShowVersusTeam", select);
            StringAssert.Contains("GetVersusMemberPortrait", photo);
            StringAssert.Contains("GetMemberPortrait", photo);
            StringAssert.Contains("Foto versus", editor);
            StringAssert.Contains("PhotoSize", editor);
            StringAssert.Contains("FitUniformCanvas", editor);
            StringAssert.Contains("MemberScale", editor);
            StringAssert.Contains("VersusMemberAPortrait", team);
            StringAssert.Contains("HideInInspector", team);
        }

        [Test]
        public void VersusItemPopup_OpensFromPlayerItemSlots()
        {
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusScreen.cs"));
            string popup = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            string click = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemSlotClick.cs"));
            string cell = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopupCell.cs"));
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/VS.unity"));
            StringAssert.Contains("OpenItemPopup", versus);
            StringAssert.Contains("WirePlayerItemSlots", versus);
            StringAssert.DoesNotContain("RivalItems[i].gameObject.AddComponent<VersusItemSlotClick>", versus);
            StringAssert.Contains("OpenItemPopup", click);
            StringAssert.Contains("EnsureHit", click);
            StringAssert.Contains("raycastTarget = true", click);
            StringAssert.Contains("EquipBattleItem", popup);
            StringAssert.Contains("UnequipBattleSlot", popup);
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            StringAssert.Contains("IsBattleTeam", run);
            StringAssert.Contains("BattleTeam", run);
            StringAssert.Contains("static bool restored", run);
            StringAssert.Contains("if (restored) return;", run);
            StringAssert.Contains("restored = false;", run);
            StringAssert.Contains("AuthoredItemSlot", run);
            StringAssert.Contains("ResolvedCodexDescription", popup);
            StringAssert.Contains("opening", popup);
            StringAssert.Contains("ItemPopup.Hide()", versus);
            StringAssert.Contains("InputButton.Right", cell);
            StringAssert.Contains("m_Name: Item Popup", scene);
            StringAssert.Contains("m_Name: window", scene);
            StringAssert.Contains("m_Name: CERRAR", scene);
            StringAssert.Contains("m_Name: Items", scene);
            StringAssert.Contains("m_Text: Items", scene);
            StringAssert.Contains("m_Name: Grid 0", scene);
            StringAssert.Contains("m_Name: Grid 8", scene);
            StringAssert.Contains("m_Name: Grid 9", scene);
            StringAssert.Contains("m_Name: Grid 15", scene);
            StringAssert.DoesNotContain("m_Name: Grid 16", scene);
            StringAssert.Contains("Malandro.Flow.VersusItemPopup", scene);
            StringAssert.Contains("Malandro.Flow.VersusItemSlotClick", scene);
        }

        [Test]
        public void VersusAmuletPopup_OpensFromPlayerAmuletSlots()
        {
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusScreen.cs"));
            string popup = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            string click = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemSlotClick.cs"));
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            string team = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/TeamDefinition.cs"));
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/VS.unity"));
            StringAssert.Contains("OpenAmuletPopup", versus);
            StringAssert.Contains("WirePlayerAmuletSlots", versus);
            StringAssert.Contains("AmuletPopup.Hide()", versus);
            StringAssert.DoesNotContain("RivalAmulets[i].gameObject.AddComponent<VersusItemSlotClick>", versus);
            StringAssert.Contains("OpensAmulets", click);
            StringAssert.Contains("OpenAmuletPopup", click);
            StringAssert.Contains("EquipBattleAmulet", popup);
            StringAssert.Contains("UnequipBattleAmuletSlot", popup);
            StringAssert.Contains("OwnedBattleAmulets", popup);
            StringAssert.Contains("public bool Amulets", popup);
            StringAssert.DoesNotContain("Amuletos", popup);
            StringAssert.Contains("TryBattleAmulet", team);
            StringAssert.Contains("RememberOwnedAmulet", run);
            int bonusEquip = run.IndexOf("public static void EquipBonusAmulet");
            int bonusEquipEnd = run.IndexOf("public static void EnsureRestored");
            Assert.That(bonusEquip, Is.GreaterThanOrEqualTo(0));
            Assert.That(bonusEquipEnd, Is.GreaterThan(bonusEquip));
            string bonusBody = run.Substring(bonusEquip, bonusEquipEnd - bonusEquip);
            StringAssert.Contains("RememberOwnedAmulet(item)", bonusBody);
            StringAssert.Contains("BattleAmulets[slot] = item", bonusBody);
            StringAssert.Contains("PackItems(BattleAmulets, AmuletBonusCount)", run);
            StringAssert.Contains("AdoptStoredMapAmulets", run);
            StringAssert.Contains("m_Name: Amulet Popup", scene);
            StringAssert.Contains("m_Name: Amuletos", scene);
            StringAssert.Contains("m_Text: Amuletos", scene);
            StringAssert.Contains("m_Name: Item Popup", scene);
            StringAssert.Contains("m_Text: Items", scene);
        }

        [Test]
        public void VersusDeckPopup_OpensFromPlayerDeck()
        {
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusScreen.cs"));
            string popup = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusDeckPopup.cs"));
            string click = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusDeckClick.cs"));
            string deck = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/DeckDefinition.cs"));
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/VS.unity"));
            StringAssert.Contains("OpenDeckPopup", versus);
            StringAssert.Contains("WireDeckClick", versus);
            StringAssert.Contains("DeckPopup.Hide()", versus);
            StringAssert.Contains("OpenDeckPopup", click);
            StringAssert.Contains("BoxArt", deck);
            StringAssert.Contains("ResolvedGameplayText", deck);
            StringAssert.Contains("DeckName.text", popup);
            StringAssert.Contains("GameplayText.text", popup);
            StringAssert.DoesNotContain("title", popup);
            StringAssert.Contains("CloseButton", popup);
            StringAssert.Contains("Confirm()", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/DeckSelectionState.cs")));
            StringAssert.DoesNotContain("DeckSelectionState.Confirm()", popup);
            StringAssert.DoesNotContain("DeckSelectionState.Remember", popup);
            StringAssert.Contains("m_Name: Deck Popup", scene);
            StringAssert.Contains("m_Name: DECK", scene);
            StringAssert.Contains("m_Text: DECK", scene);
            StringAssert.Contains("Malandro.Flow.VersusDeckPopup", scene);
            StringAssert.Contains("Malandro.Flow.VersusDeckClick", scene);
        }
    }
}
