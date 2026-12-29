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
        public void Store1_HasMovableContinuarWithTranslationSlot()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/Store1.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: Continuar", yaml);
            StringAssert.Contains("m_Name: Label", yaml);
            StringAssert.Contains("Malandro.Flow.LocalizedUiText", yaml);
            StringAssert.Contains("Spanish: Continuar", yaml);
            StringAssert.Contains("m_Text: Continuar", yaml);
            StringAssert.Contains("Malandro.Flow.SceneLoadButton", yaml);
            StringAssert.Contains("SceneName: Mapa", yaml);

            string builds = File.ReadAllText(Path.Combine(Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.Contains("Assets/Scenes/Store1.unity", builds);

            string load = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/SceneLoadButton.cs"));
            StringAssert.DoesNotContain(".text =", load);
            StringAssert.Contains("SceneManager.LoadScene(SceneName)", load);
        }
    }
}
