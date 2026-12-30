using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class CharacterVisSceneTests
    {
        [Test]
        public void CharacterVisScene_HasLabeledGameMasksAnd4KCanvas()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/test/character_vis.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: CharacterVis", yaml);
            StringAssert.Contains("m_Name: Preview Partida", yaml);
            StringAssert.Contains("m_Name: Preview Partida rival", yaml);
            StringAssert.Contains("m_Name: \"Preview Ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: \"Preview Super ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: Preview Pantalla de reward", yaml);
            StringAssert.Contains("m_Name: Preview Tienda", yaml);
            StringAssert.Contains("m_Name: Label Partida", yaml);
            StringAssert.Contains("m_Name: Label Partida rival", yaml);
            StringAssert.Contains("m_Name: \"Label Ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: \"Label Super ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: Label Pantalla de reward", yaml);
            StringAssert.Contains("m_Name: Label Tienda", yaml);
            StringAssert.Contains("Spanish: Partida", yaml);
            StringAssert.Contains("Spanish: Partida rival", yaml);
            StringAssert.Contains("Spanish: Ca\\xEDda", yaml);
            StringAssert.Contains("Spanish: Super ca\\xEDda", yaml);
            StringAssert.Contains("Spanish: Pantalla de reward", yaml);
            StringAssert.Contains("Spanish: Tienda", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.CharacterVisScreen", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.LocalizedUiText", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Presentation.CharacterPortraitMaskView", yaml);
            StringAssert.Contains("InputSystemUIInputModule", yaml);
            StringAssert.DoesNotContain("StandaloneInputModule", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 805, y: 1202}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 693, y: 600}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: -160, y: -200}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1433.6, y: 1099.1462}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1778.7078, y: 1436.2}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 900, y: 1400}", yaml);
            StringAssert.Contains("guid: 9e267c51933443df90b45a49da5308a1", yaml);
            StringAssert.Contains("guid: e4b7c2a19f8d4e6a9c1d2b3a4e5f6071", yaml);
            StringAssert.Contains("guid: 7c9e4a1b5d8f2036e4a7b9c0d1e2f345", yaml);
            StringAssert.Contains("guid: d5e6f708192a3b4c5d6e7f8091021324", yaml);
            StringAssert.Contains("guid: 468483d7f4f3208448118b70ade5e769", yaml);
            StringAssert.Contains("guid: d8e3f5a29b4c4d7e8f1a2b3c4d5e6072", yaml);
            StringAssert.DoesNotContain("TeamPhotoMaskView", yaml);
            StringAssert.DoesNotContain("TeamThumbnail", yaml);
            StringAssert.DoesNotContain("SeleccionEquipo", yaml);
            StringAssert.DoesNotContain("TeamThumbnailSquare", yaml);
            StringAssert.DoesNotContain("Preview Seleccion", yaml);
            StringAssert.DoesNotContain("m_Name: Seat ", yaml);
        }

        [Test]
        public void CharacterVisScreen_DoesNotWriteLabelText()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/CharacterVisScreen.cs"));
            StringAssert.DoesNotContain("Target.text", src);
            StringAssert.DoesNotContain("label.text", src);
            StringAssert.Contains("No escribe los textos", src);
            StringAssert.Contains("public CharacterDefinition Character", src);
            StringAssert.Contains("CharacterArtSituation.PortraitRival", src);
            StringAssert.Contains("CharacterArtSituation.Caida", src);
            StringAssert.Contains("CharacterArtSituation.SuperCaida", src);
            StringAssert.Contains("RewardFraming", src);
            StringAssert.Contains("ShopFraming", src);
            StringAssert.DoesNotContain("TeamPhotoMaskView", src);
            StringAssert.DoesNotContain("TeamThumbnail", src);
        }

        [Test]
        public void CharacterVisScreen_DefersApplyOutOfOnValidate()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/CharacterVisScreen.cs"));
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

        [Test]
        public void CharacterVisScreen_RefreshesWhenCharacterFramingChanges()
        {
            string editor = File.ReadAllText(Path.Combine(
                Application.dataPath, "Editor/Malandro/CharacterDefinitionArtEditor.cs"));
            StringAssert.Contains("CharacterVisScreen.EditorRefreshAll", editor);
            StringAssert.Contains("\"Ficha\", \"Encuadre\"", editor);
            StringAssert.Contains("DrawFramingPreviewTab", editor);
            StringAssert.Contains("DrawRewardFramingPreview(character)", editor);
            StringAssert.Contains("DrawShopFramingPreview(character)", editor);
            StringAssert.Contains("DrawHoldPreviewControls", editor);

            string builds = File.ReadAllText(Path.Combine(
                Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.DoesNotContain("character_vis", builds);
            StringAssert.DoesNotContain("item_vis", builds);
        }
    }
}
