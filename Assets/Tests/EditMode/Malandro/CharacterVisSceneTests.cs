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
            StringAssert.Contains("m_Name: \"Preview Partida compa\\xF1ero\"", yaml);
            StringAssert.Contains("m_Name: \"Preview Super ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: Preview Pantalla de reward", yaml);
            StringAssert.DoesNotContain("m_Name: \"Preview Ca\\xEDda\"", yaml);
            StringAssert.DoesNotContain("m_Name: Preview Tienda", yaml);
            StringAssert.Contains("m_Name: Label Partida", yaml);
            StringAssert.Contains("m_Name: Label Partida rival", yaml);
            StringAssert.Contains("m_Name: \"Label Partida compa\\xF1ero\"", yaml);
            StringAssert.Contains("m_Name: \"Label Super ca\\xEDda\"", yaml);
            StringAssert.Contains("m_Name: Label Pantalla de reward", yaml);
            StringAssert.DoesNotContain("m_Name: \"Label Ca\\xEDda\"", yaml);
            StringAssert.DoesNotContain("m_Name: Label Tienda", yaml);
            StringAssert.Contains("Spanish: Partida", yaml);
            StringAssert.Contains("Spanish: Partida rival", yaml);
            StringAssert.Contains("Spanish: \"Compa\\xF1ero\"", yaml);
            StringAssert.Contains("Spanish: Super caida", yaml);
            StringAssert.Contains("Spanish: Pantalla de reward", yaml);
            StringAssert.DoesNotContain("Spanish: Ca\\xEDda", yaml);
            StringAssert.DoesNotContain("Spanish: Tienda", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.CharacterVisScreen", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Flow.LocalizedUiText", yaml);
            StringAssert.Contains("Assembly-CSharp::Malandro.Presentation.CharacterPortraitMaskView", yaml);
            StringAssert.Contains("InputSystemUIInputModule", yaml);
            StringAssert.DoesNotContain("StandaloneInputModule", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 805, y: 1202}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 693, y: 600}", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: -5.8582153, y: -3.183838}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: -38.2836, y: -53.632}", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: 5.029785, y: 6.1452026}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: -39.9408, y: -72.29}", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: 4.8002, y: 7.1626}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: -40.3998, y: -74.3252}", yaml);
            StringAssert.DoesNotContain("m_SizeDelta: {x: -160, y: -200}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1778.7078, y: 1436.2}", yaml);
            StringAssert.Contains("m_Name: Rival", yaml);
            StringAssert.Contains("m_LocalScale: {x: 1.5244, y: 1.5244, z: 1.5244}", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: -616.78345, y: -0.000052691}", yaml);
            StringAssert.Contains("m_Name: Bubble", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: 283, y: 602}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1500, y: 590}", yaml);
            StringAssert.Contains("m_Name: Continuar fase", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: 1280, y: -860}", yaml);
            StringAssert.Contains("m_Name: Popup", yaml);
            StringAssert.Contains("m_Name: Barra", yaml);
            StringAssert.DoesNotContain("m_SizeDelta: {x: 900, y: 1400}", yaml);
            StringAssert.DoesNotContain("Assembly-CSharp::Malandro.Flow.RewardScreen", yaml);
            StringAssert.Contains("guid: 9e267c51933443df90b45a49da5308a1", yaml);
            StringAssert.Contains("guid: e4b7c2a19f8d4e6a9c1d2b3a4e5f6071", yaml);
            StringAssert.DoesNotContain("guid: 7c9e4a1b5d8f2036e4a7b9c0d1e2f345", yaml);
            StringAssert.Contains("guid: d5e6f708192a3b4c5d6e7f8091021324", yaml);
            StringAssert.DoesNotContain("guid: 468483d7f4f3208448118b70ade5e769", yaml);
            StringAssert.Contains("guid: d8e3f5a29b4c4d7e8f1a2b3c4d5e6072", yaml);
            StringAssert.Contains("m_Name: Back", yaml);
            StringAssert.Contains("m_Name: Light", yaml);
            StringAssert.Contains("guid: 5aad303c7f094d66a075f7c091c357e0", yaml);
            StringAssert.Contains("guid: 2cead674e21047b9a5b7aeeeb6fcf121", yaml);
            StringAssert.Contains("guid: 370d49dc849b439b82d73457c3ad233c", yaml);
            StringAssert.Contains("guid: b9391b33618045309a8bbd487afcaecb", yaml);
            StringAssert.DoesNotContain("m_Name: \"Preview Ca\\xEDda Back\"", yaml);
            StringAssert.DoesNotContain("guid: 2d71d61de81cc27448b09e4589113b68", yaml);
            StringAssert.Contains("m_Name: Preview Reward Back", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 3840, y: 2160}", yaml);
            StringAssert.DoesNotContain("m_Name: Preview Tienda Back", yaml);
            StringAssert.Contains("guid: 5e79eee07b2759641bd514b644399ffc", yaml);
            StringAssert.Contains("guid: c4a8f1e29b7d4650a3e6c8d1f0b2a495", yaml);
            StringAssert.Contains("value: SuperCaidaBanner", yaml);
            StringAssert.Contains("Super ca\\xEDda!", yaml);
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
            StringAssert.Contains("MatchPartnerPreview", src);
            StringAssert.Contains("team.SeatB", src);
            StringAssert.Contains("Assets/Teams", src);
            StringAssert.Contains("CharacterArtSituation.SuperCaida", src);
            StringAssert.Contains("RewardFraming", src);
            StringAssert.Contains("ForeignToSelectedPreview", src);
            StringAssert.Contains("SelectedPreviewsDrifted", src);
            StringAssert.Contains("LastAppliedCharacter", src);
            StringAssert.Contains("IsSelectedCharacterPreview", src);
            StringAssert.DoesNotContain("MatchPartnerPreview == view", src);

            string editor = File.ReadAllText(Path.Combine(
                Application.dataPath, "Editor/Malandro/CharacterDefinitionArtEditor.cs"));
            StringAssert.Contains("CharacterVisScreen.ForeignToSelectedPreview", editor);
            StringAssert.DoesNotContain("CharacterArtSituation.Caida", src);
            StringAssert.DoesNotContain("ShopFraming", src);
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
            StringAssert.Contains("CharacterVisScreen", editor);
            StringAssert.Contains("vis.RewardMask", editor);
            StringAssert.Contains("DrawShopFramingPreview(character)", editor);
            StringAssert.Contains("DrawMaskFramingPreview", editor);
            StringAssert.Contains("character.MaskFramings.Length", editor);
            StringAssert.Contains("DrawHoldPreviewControls", editor);
            StringAssert.DoesNotContain("EditorGUILayout.Popup(\"Framing\"", editor);

            string builds = File.ReadAllText(Path.Combine(
                Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.DoesNotContain("character_vis", builds);
            StringAssert.DoesNotContain("item_vis", builds);
        }
    }
}
