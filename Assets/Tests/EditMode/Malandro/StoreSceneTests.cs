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
            StringAssert.Contains("HoverScale: 1.05", yaml);
            StringAssert.DoesNotContain("HoverScale: 1.15", yaml);
            StringAssert.DoesNotContain("m_Text: \"\\xCDtem\"", yaml);
            StringAssert.DoesNotContain("m_Text: Amuleto", yaml);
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
            StringAssert.Contains("guid: 1632e59b002d9a442b4ba34ec9769d50", yaml);
            StringAssert.Contains("guid: 48ab9ed8065a56d42958623eff4ce02a", yaml);
            StringAssert.Contains("guid: 96a9b79a7791dfd4ab26a6bfdb2b972b", yaml);
            AssertEmptyBox(yaml, "506203");
            AssertEmptyBox(yaml, "506303");
            AssertEmptyBox(yaml, "509203");
            AssertEmptyBox(yaml, "509303");

            string item = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemDefinition.cs"));
            StringAssert.DoesNotContain("Price", item);
            StringAssert.DoesNotContain("Precio", item);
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
            StringAssert.DoesNotContain(".text =", store);
            StringAssert.DoesNotContain("RewardFraming", store);
            string box = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreItemBox.cs"));
            StringAssert.DoesNotContain(".text =", box);
            StringAssert.DoesNotContain("anchoredPosition", box);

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
    }
}
