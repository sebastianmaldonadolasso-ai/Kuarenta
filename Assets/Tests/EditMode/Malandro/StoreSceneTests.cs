using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de la primera tienda. El asmdef de tests no referencia Flow.
    /// </summary>
    public sealed class StoreSceneTests
    {
        [Test]
        public void MapScreen_StoreOpensStore1WithoutMapPopup()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapScreen.cs"));
            StringAssert.Contains("public string StoreScene = \"Store1\"", src);
            StringAssert.Contains("OpenStore()", src);
            StringAssert.Contains("SceneManager.LoadScene(StoreScene)", src);
            StringAssert.Contains("if (node.Kind == MapNodeKind.Event)", src);
            StringAssert.DoesNotContain("MapNodeKind.Event || node.Kind == MapNodeKind.Store", src);
        }

        [Test]
        public void Store1_HasEditableShopLayout()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/Store1.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: Madrina", yaml);
            StringAssert.Contains("m_Name: Art", yaml);
            StringAssert.Contains("ShopPortraitMask", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/Masks/ShopPortraitMask.asset")));
            StringAssert.Contains("guid: 468483d7f4f3208448118b70ade5e769", yaml);
            for (int i = 1; i <= 10; i++)
                StringAssert.Contains("m_Name: Box " + i, yaml);
            StringAssert.Contains("m_Name: Price", yaml);
            StringAssert.Contains("m_Name: Diamond", yaml);
            StringAssert.Contains("m_Name: Icon", yaml);
            StringAssert.Contains("m_Name: Description", yaml);
            StringAssert.Contains("m_Name: Kind", yaml);
            StringAssert.Contains("HoverScale: 1.05", yaml);
            StringAssert.DoesNotContain("HoverScale: 1.15", yaml);
            Assert.That(CountToken(yaml, "m_Name: Kind"), Is.EqualTo(10));
            StringAssert.Contains("Spanish: \"\\xCDtem\"", yaml);
            StringAssert.Contains("Spanish: Amuleto", yaml);
            StringAssert.Contains("English: Item", yaml);
            StringAssert.Contains("English: Amulet", yaml);
            StringAssert.Contains("gasta 5 cartas", yaml);
            StringAssert.Contains("30% de probabilidad", yaml);
            StringAssert.Contains("agrega +3", yaml);
            StringAssert.Contains("tres o m", yaml);
            StringAssert.Contains("recupera +4 HP", yaml);
            StringAssert.Contains("el doble de da", yaml);
            StringAssert.Contains("intercambi", yaml);
            StringAssert.Contains("60% m", yaml);
            StringAssert.Contains("guid: cb6d2811056cddc419ed32bd55c3df32", yaml);
            StringAssert.Contains("guid: f2cc5bc10fbacf442803403cfe1b4311", yaml);
            StringAssert.Contains("guid: 01846d1791a99ce4e92259e57a2acb54", yaml);
            StringAssert.Contains("guid: 049f495b44a8ba94aaa3319cb611bc42", yaml);
            StringAssert.Contains("guid: c1d5ebd895925054c968265098297f86", yaml);
            StringAssert.Contains("guid: 2919ccbf55506e44694cf3b8e6ab65ba", yaml);
            StringAssert.Contains("guid: 032739975a16cf143b39be8ff0228a5a", yaml);
            StringAssert.Contains("guid: 1414c2558997f3548877ca958da83092", yaml);
            StringAssert.Contains("guid: 2492f96d1d82a374191ed462b0a9c7e5", yaml);
            StringAssert.Contains("guid: 45832cd072b0a414a979cceea1729381", yaml);
            StringAssert.Contains("guid: cd29deb6e4f5a2d418663227b99b24e1", yaml);
            StringAssert.Contains("guid: eb42d693404598f4297f2beb7bbab6ea", yaml);
            StringAssert.DoesNotContain("guid: 1632e59b002d9a442b4ba34ec9769d50", yaml);
            StringAssert.DoesNotContain("guid: 48ab9ed8065a56d42958623eff4ce02a", yaml);
            StringAssert.DoesNotContain("guid: 96a9b79a7791dfd4ab26a6bfdb2b972b", yaml);
            AssertDiamond(yaml, "500203", "2492f96d1d82a374191ed462b0a9c7e5");
            AssertDiamond(yaml, "501203", "2492f96d1d82a374191ed462b0a9c7e5");
            AssertDiamond(yaml, "502203", "2492f96d1d82a374191ed462b0a9c7e5");
            AssertDiamond(yaml, "503203", "2492f96d1d82a374191ed462b0a9c7e5");
            AssertDiamond(yaml, "504203", "45832cd072b0a414a979cceea1729381");
            AssertDiamond(yaml, "505203", "45832cd072b0a414a979cceea1729381");
            AssertDiamond(yaml, "506203", "45832cd072b0a414a979cceea1729381");
            AssertDiamond(yaml, "507203", "cd29deb6e4f5a2d418663227b99b24e1");
            AssertDiamond(yaml, "508203", "cd29deb6e4f5a2d418663227b99b24e1");
            AssertDiamond(yaml, "509203", "45832cd072b0a414a979cceea1729381");

            string item = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemDefinition.cs"));
            StringAssert.Contains("public string Precio", item);
            StringAssert.Contains("ResolvedShopPrice", item);
            AssertFilledPrice(yaml, "500103", "500104", "30");
            AssertFilledPrice(yaml, "501103", "501104", "30");
            AssertFilledPrice(yaml, "502103", "502104", "30");
            AssertFilledPrice(yaml, "503103", "503104", "30");
            AssertFilledPrice(yaml, "504103", "504104", "60");
            AssertFilledPrice(yaml, "505103", "505104", "60");
            AssertFilledPrice(yaml, "506103", "506104", "60");
            AssertFilledPrice(yaml, "507103", "507104", "80");
            AssertFilledPrice(yaml, "508103", "508104", "80");
            AssertFilledPrice(yaml, "509103", "509104", "60");
            StringAssert.Contains("guid: d4a8c1e27b9f4a60c3d5e7f8091b2a4c", yaml);
            StringAssert.Contains("guid: e7c1a9b34d8f4062a5b0d3e8c1f79426", yaml);
            StringAssert.Contains("guid: 0bdac753964f5bc448eaae5a78841af8", yaml);
            StringAssert.Contains("guid: b6e1c4a83d924f70a8c5d2e9f1b04763", yaml);
            StringAssert.Contains("guid: b6e1a9c84d2f4a70b8c3d5e7f0192a4b", yaml);
            StringAssert.Contains("guid: 7c2e9a14b6d84f0ea1c3d5e7f8091b2c", yaml);
            StringAssert.Contains("guid: 4e8b1c7a9d2f4b60a3c5e7f8091d2b4c", yaml);
            StringAssert.Contains("guid: c3a7e91b4d2f4860a5c8e1d0b7f39426", yaml);
            StringAssert.Contains("guid: b6e1a9c84d2f4a70b8c3d5e7f0192a4b", yaml);
            StringAssert.Contains("guid: 7c2e9a14b6d84f0ea1c3d5e7f8091b2c", yaml);
            StringAssert.Contains("m_Name: Sucres run", yaml);
            StringAssert.Contains("RunSucreTotalView", yaml);
            StringAssert.Contains("m_Name: Vender", yaml);
            StringAssert.Contains("Spanish: Vender", yaml);
            StringAssert.Contains("m_Name: Salir", yaml);
            StringAssert.Contains("Spanish: Salir", yaml);
            StringAssert.Contains("m_Name: Vender Outline", yaml);
            StringAssert.Contains("m_Name: Salir Outline", yaml);
            StringAssert.Contains("guid: ade85c8c9cf5038418f60fba849da4a8", yaml);
            StringAssert.Contains("Malandro.Flow.MenuButtonOutline", yaml);
            StringAssert.Contains("guid: e3afd21655d34f2eb7217bcfeaf78f3a", yaml);
            StringAssert.Contains("guid: 3c177194426a4aaa8ab230c0babcc120", yaml);
            StringAssert.Contains("SceneName: Mapa", yaml);
            StringAssert.DoesNotContain("m_Name: Continuar", yaml);
            StringAssert.Contains("Malandro.Flow.LocalizedUiText", yaml);

            string store = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreScreen.cs"));
            StringAssert.Contains("ShopFraming", store);
            StringAssert.Contains("ItemPool.DrawShop", store);
            StringAssert.Contains("FillPoolBoxes", store);
            StringAssert.Contains("Application.isPlaying", store);
            StringAssert.DoesNotContain(".text =", store);
            StringAssert.DoesNotContain("RewardFraming", store);
            string box = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreItemBox.cs"));
            StringAssert.Contains("ShowPrice", box);
            StringAssert.Contains("ShowDiamond", box);
            StringAssert.Contains("ResolvedShopPriceText", box);
            StringAssert.Contains("IPointerClickHandler", box);
            StringAssert.Contains("TryBuyShopItem", box);
            StringAssert.Contains("StopHover", box);
            StringAssert.Contains("public Text Kind", box);
            StringAssert.Contains("public Color ColorKindItem", box);
            StringAssert.Contains("public Color ColorKindAmuleto", box);
            StringAssert.Contains("ShowKindColor", box);
            StringAssert.Contains("ShowDrawnItem", box);
            StringAssert.Contains("Application.isPlaying", box);
            StringAssert.Contains("ShowDescriptionSize", box);
            StringAssert.Contains("DescriptionSize = 32", box);
            StringAssert.Contains("DescriptionSizeLong = 28", box);
            StringAssert.Contains("label.fontSize", box);
            StringAssert.DoesNotContain("Description.text", box);
            StringAssert.DoesNotContain("Kind.text", box);
            StringAssert.DoesNotContain("anchoredPosition", box);
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            StringAssert.Contains("BackgroundFor", versus);
            string versusBuilder = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/VersusItemPopupBuilder.cs"));
            StringAssert.Contains("big_item_bg_gris.png", versusBuilder);
            StringAssert.Contains("big_item_bg_azul.png", versusBuilder);
            StringAssert.Contains("big_item_bg_morado.png", versusBuilder);
            StringAssert.Contains("big_item_bg_dorado.png", versusBuilder);
            string priceMath = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Core/ShopPriceMath.cs"));
            StringAssert.Contains("CharacterSkinSucres = 200", priceMath);
            StringAssert.Contains("GraySucres = 30", priceMath);

            string character = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/CharacterDefinition.cs"));
            StringAssert.Contains("CharacterShopFraming ShopFraming", character);
            string editor = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/CharacterDefinitionArtEditor.cs"));
            StringAssert.Contains("DrawShopFramingPreview", editor);
            StringAssert.Contains("DrawRewardFramingPreview", editor);

            string madrina = File.ReadAllText(Path.Combine(Application.dataPath, "Characters/Madrina/Madrina.asset"));
            StringAssert.Contains("Offset: {x: -62, y: -248}", madrina);
            StringAssert.Contains("Offset: {x: -1052, y: -1698}", madrina);
            StringAssert.Contains("Offset: {x: -314.5962, y: -386.40643}", madrina);

            string builds = File.ReadAllText(Path.Combine(Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.Contains("Assets/Scenes/Store1.unity", builds);
        }

        [Test]
        public void Store1_BuyUsesRunSucresAndVersusInventory()
        {
            string box = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreItemBox.cs"));
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            string hover = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/UiHoverScale.cs"));
            string popup = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            string priceMath = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Core/ShopPriceMath.cs"));
            StringAssert.Contains("if (Item == null) return false;", box);
            StringAssert.Contains("Item.ResolvedShopPrice", box);
            StringAssert.Contains("ShopBoxBought", box);
            StringAssert.Contains("ApplySoldLook", box);
            StringAssert.Contains("SoldDarken", box);
            StringAssert.Contains("public static bool TryBuyShopItem", run);
            StringAssert.Contains("ShopPriceMath.CanAfford(Sucres, price)", run);
            StringAssert.Contains("Sucres -= price;", run);
            StringAssert.Contains("RememberOwnedItem(item)", run);
            StringAssert.Contains("RememberOwnedAmulet(item)", run);
            StringAssert.Contains("ShopBoughtItems", run);
            StringAssert.Contains("ShopBoughtBoxes", run);
            StringAssert.Contains("ShopBoxBought", run);
            StringAssert.Contains("public void StopHover()", hover);
            StringAssert.Contains("OwnedBattleItems", popup);
            StringAssert.Contains("OwnedBattleAmulets", popup);
            StringAssert.Contains("public static bool CanAfford", priceMath);
        }

        private static void AssertDiamond(string yaml, string fileId, string guid)
        {
            StringAssert.Contains("guid: " + guid, Block(yaml, fileId));
        }

        private static void AssertEmptyBox(string yaml, string fileId)
        {
            int start = yaml.IndexOf("--- !u!114 &" + fileId, System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), fileId);
            int end = yaml.IndexOf("\n--- ", start + 1, System.StringComparison.Ordinal);
            if (end < 0) end = yaml.Length;
            string block = yaml.Substring(start, end - start);
            StringAssert.Contains("m_Enabled: 0", block);
            StringAssert.Contains("m_Sprite: {fileID: 0}", block);
        }

        private static void AssertFilledPrice(string yaml, string textId, string copyId, string price)
        {
            StringAssert.Contains("m_Text: " + price, Block(yaml, textId));
            string copy = Block(yaml, copyId);
            StringAssert.Contains("English: " + price, copy);
            StringAssert.Contains("French: " + price, copy);
            StringAssert.Contains("Spanish: " + price, copy);
            StringAssert.Contains("Portuguese: " + price, copy);
        }

        private static void AssertEmptyPrice(string yaml, string textId, string copyId)
        {
            string price = Block(yaml, textId);
            Assert.That(
                price.Contains("m_Text: \"\"") || price.Contains("m_Text: \n") || price.Contains("m_Text:\n") || price.TrimEnd().EndsWith("m_Text:"),
                Is.True,
                textId);
            string copy = Block(yaml, copyId);
            Assert.That(copy.Contains("English: \"\"") || copy.Contains("English: \n") || copy.Contains("English:\n") || copy.Contains("English: "), Is.True, copyId);
            Assert.That(copy.Contains("Spanish: \"\"") || copy.Contains("Spanish: \n") || copy.Contains("Spanish:\n") || copy.Contains("Spanish: "), Is.True, copyId);
            StringAssert.DoesNotContain("Spanish: 30", copy);
            StringAssert.DoesNotContain("Spanish: 60", copy);
            StringAssert.DoesNotContain("Spanish: 80", copy);
            StringAssert.DoesNotContain("Spanish: 150", copy);
        }

        private static int CountToken(string yaml, string token)
        {
            int count = 0;
            int index = 0;
            while (true)
            {
                int found = yaml.IndexOf(token, index, System.StringComparison.Ordinal);
                if (found < 0) return count;
                count++;
                index = found + token.Length;
            }
        }

        private static string Block(string yaml, string fileId)
        {
            int start = yaml.IndexOf("--- !u!114 &" + fileId, System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), fileId);
            int end = yaml.IndexOf("\n--- ", start + 1, System.StringComparison.Ordinal);
            if (end < 0) end = yaml.Length;
            return yaml.Substring(start, end - start);
        }
    }
}
