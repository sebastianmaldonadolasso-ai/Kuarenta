using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemVisSceneTests
    {
        [Test]
        public void ItemVisScene_HasSixLabeledPreviewsAnd4KCanvas()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/test/item_vis.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: ItemVis", yaml);
            StringAssert.Contains("m_Name: Preview Seleccion de equipo", yaml);
            StringAssert.Contains("m_Name: Preview Versus", yaml);
            StringAssert.Contains("m_Name: Preview Popup de versus", yaml);
            StringAssert.Contains("m_Name: Preview Partida", yaml);
            StringAssert.Contains("m_Name: Preview Popup de recompensa del mapa", yaml);
            StringAssert.Contains("m_Name: Preview Pantalla de reward", yaml);
            StringAssert.Contains("m_Name: \"Label Selecci\\xF3n de equipo\"", yaml);
            StringAssert.Contains("m_Name: Label Versus", yaml);
            StringAssert.Contains("m_Name: Label Popup de versus", yaml);
            StringAssert.Contains("m_Name: Label Partida", yaml);
            StringAssert.Contains("m_Name: Label Popup de recompensa del mapa", yaml);
            StringAssert.Contains("m_Name: Label Pantalla de reward", yaml);
            StringAssert.Contains("Selecci\\xF3n de equipo", yaml);
            StringAssert.Contains("Spanish: Versus", yaml);
            StringAssert.Contains("Spanish: Popup de versus", yaml);
            StringAssert.Contains("Spanish: Partida", yaml);
            StringAssert.Contains("Spanish: Popup de recompensa del mapa", yaml);
            StringAssert.Contains("Spanish: Pantalla de reward", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.ItemVisScreen", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.LocalizedUiText", yaml);
            StringAssert.Contains("InputSystemUIInputModule", yaml);
            StringAssert.DoesNotContain("StandaloneInputModule", yaml);
        }

        [Test]
        public void ItemVisScreen_DoesNotWriteLabelText()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/ItemVisScreen.cs"));
            StringAssert.DoesNotContain(".text", src);
            StringAssert.Contains("public ItemDefinition Item", src);
        }

        [Test]
        public void ItemVisScreen_DefersApplyOutOfOnValidate()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/ItemVisScreen.cs"));
            int onValidate = src.IndexOf("private void OnValidate()");
            int onDisable = src.IndexOf("private void OnDisable()");
            Assert.That(onValidate, Is.GreaterThanOrEqualTo(0));
            Assert.That(onDisable, Is.GreaterThan(onValidate));
            string body = src.Substring(onValidate, onDisable - onValidate);
            StringAssert.Contains("delayCall", body);
            int editorBranch = body.IndexOf("#if UNITY_EDITOR");
            int elseBranch = body.IndexOf("#else");
            Assert.That(editorBranch, Is.GreaterThanOrEqualTo(0));
            Assert.That(elseBranch, Is.GreaterThan(editorBranch));
            string editorBody = body.Substring(editorBranch, elseBranch - editorBranch);
            StringAssert.DoesNotContain("Apply();", editorBody);
        }
    }
}
