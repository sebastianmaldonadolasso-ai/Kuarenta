using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class AmuletTooltipTests
    {
        [Test]
        public void MatchCanvas_DeclaresMovableAmuletTooltip()
        {
            string prefab = Path.GetFullPath(Path.Combine(
                Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            Assert.That(File.Exists(prefab), Is.True);
            string yaml = File.ReadAllText(prefab);
            StringAssert.Contains("m_Name: Amulet Tooltip", yaml);
            StringAssert.Contains("Malandro.Presentation.AmuletTooltipView", yaml);
            StringAssert.Contains("AmuletTooltip:", yaml);
            StringAssert.Contains("BesideOffset:", yaml);
        }

        [Test]
        public void AmuletHover_UsesExistingDescriptionAndSceneTooltip()
        {
            string slot = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Presentation/AmuletSlotView.cs"));
            string tip = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Presentation/AmuletTooltipView.cs"));
            StringAssert.Contains("IPointerEnterHandler", slot);
            StringAssert.Contains("IPointerExitHandler", slot);
            StringAssert.Contains("tooltip.Show(item, beside)", slot);
            StringAssert.Contains("MaskImage.raycastTarget = true", slot);
            StringAssert.Contains("ResolvedCodexDescription", tip);
            StringAssert.Contains("Amulet Tooltip", slot);
            StringAssert.Contains("if (!showing)", tip);
            StringAssert.Contains("showing = true", tip);
        }
    }
}
