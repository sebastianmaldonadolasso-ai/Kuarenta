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
            StringAssert.Contains("m_Name: Sucres run", yaml);
            StringAssert.Contains("RunSucreTotalView", yaml);
            StringAssert.Contains("m_Name: Vender", yaml);
            StringAssert.Contains("Spanish: Vender", yaml);
            StringAssert.Contains("m_Name: Salir", yaml);
            StringAssert.Contains("Spanish: Salir", yaml);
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
    }
}
