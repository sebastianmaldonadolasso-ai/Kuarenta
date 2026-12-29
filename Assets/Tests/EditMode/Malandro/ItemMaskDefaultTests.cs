using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemMaskDefaultTests
    {
        [Test]
        public void DefaultMaskButton_CreatesSquareAndRewardWithoutReplacing()
        {
            string src = File.ReadAllText(Path.Combine(
                Application.dataPath, "Editor/Malandro/ItemDefinitionArtEditor.cs"));
            StringAssert.Contains("Crear máscara por defecto", src);
            StringAssert.Contains("ItemArtSituation.Icon", src);
            StringAssert.Contains("ItemArtSituation.Reward", src);
            StringAssert.Contains("HasExactSituationFraming(item, ItemArtSituation.Icon)", src);
            StringAssert.Contains("HasExactSituationFraming(item, ItemArtSituation.Reward)", src);
            StringAssert.Contains("TryAddDefaultSituationFraming", src);
            StringAssert.DoesNotContain("Crear framing Icon por defecto", src);
        }

        [Test]
        public void SquareScreens_ShareIconFraming_RewardStaysSeparate()
        {
            string src = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Content/ItemArtSlots.cs"));
            StringAssert.Contains("FramingSituationForScreen", src);
            StringAssert.Contains("return FindIconFraming(item);", src);
            StringAssert.Contains("ItemArtSituation.Reward", src);
            StringAssert.Contains("FindFramingExactIgnoringMask(item, stored)", src);
        }

        [Test]
        public void ItemVis_ShowsSquareAndRewardPreviews()
        {
            string scene = File.ReadAllText(Path.Combine(
                Application.dataPath, "Scenes/test/item_vis.unity"));
            StringAssert.Contains("m_Name: Preview Seleccion de equipo", scene);
            StringAssert.Contains("m_Name: Preview Versus", scene);
            StringAssert.Contains("m_Name: Preview Popup de versus", scene);
            StringAssert.Contains("m_Name: Preview Partida", scene);
            StringAssert.Contains("m_Name: Preview Popup de recompensa del mapa", scene);
            StringAssert.Contains("m_Name: Preview Pantalla de reward", scene);

            string screen = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Flow/ItemVisScreen.cs"));
            StringAssert.Contains("RewardPreview.ShowIcon", screen);
            StringAssert.Contains("TeamSelectPreview", screen);
            StringAssert.DoesNotContain(".text", screen);
        }

        [Test]
        public void RewardInspectorPreview_DrawsFullArtOnDiamond()
        {
            string src = File.ReadAllText(Path.Combine(
                Application.dataPath, "Editor/Malandro/ItemDefinitionArtEditor.cs"));
            StringAssert.Contains("DrawRewardPreview", src);
            StringAssert.Contains("ItemArtSituation.Reward", src);
            int rewardPreview = src.IndexOf("private void DrawRewardPreview");
            int nextMethod = src.IndexOf("private static Rect SceneBox");
            Assert.That(rewardPreview, Is.GreaterThanOrEqualTo(0));
            Assert.That(nextMethod, Is.GreaterThan(rewardPreview));
            string body = src.Substring(rewardPreview, nextMethod - rewardPreview);
            StringAssert.Contains("LoadRewardDiamond", body);
            StringAssert.Contains("PreserveAspect", body);
            StringAssert.DoesNotContain("BeginClip", body);
            StringAssert.DoesNotContain("ComputeMaskedArtLayout", body);
        }

        [Test]
        public void ArtControls_CopyAndPasteFiveArtValuesWithoutMask()
        {
            string src = File.ReadAllText(Path.Combine(
                Application.dataPath, "Editor/Malandro/ItemDefinitionArtEditor.cs"));
            int art = src.IndexOf("private static bool DrawArtControlsSerialized");
            int next = src.IndexOf("private static void DrawFramedPreview");
            Assert.That(art, Is.GreaterThanOrEqualTo(0));
            Assert.That(next, Is.GreaterThan(art));
            string body = src.Substring(art, next - art);
            StringAssert.Contains("\"Copiar\"", body);
            StringAssert.Contains("\"Pegar\"", body);
            StringAssert.Contains("artClipboardOffset", body);
            StringAssert.Contains("artClipboardZoom", body);
            StringAssert.Contains("artClipboardRotation", body);
            StringAssert.Contains("artClipboardFlipH", body);
            StringAssert.Contains("artClipboardFlipV", body);
            StringAssert.DoesNotContain("MaskOffset", body);
            StringAssert.DoesNotContain("MaskSize", body);
        }
    }
}
