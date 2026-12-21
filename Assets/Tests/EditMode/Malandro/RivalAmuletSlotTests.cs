using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class RivalAmuletSlotTests
    {
        [Test]
        public void MatchCanvas_DeclaresFiveEditableRivalAmuletSlots()
        {
            string prefab = Path.GetFullPath(Path.Combine(
                Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            Assert.That(File.Exists(prefab), Is.True);
            string yaml = File.ReadAllText(prefab);
            StringAssert.Contains("RivalAmuletSlots:", yaml);
            for (int i = 0; i < 5; i++)
                StringAssert.Contains("m_Name: Rival Amulet " + i, yaml);
            StringAssert.Contains("m_Name: Amulet Tooltip", yaml);
            StringAssert.Contains("RivalSide: 1", yaml);
            StringAssert.Contains("m_AnchoredPosition: {x: 1662, y: 687.85}", yaml);
            StringAssert.Contains("m_LocalScale: {x: 0.3625717, y: 0.3625717, z: 0.3625717}", yaml);
        }

        [Test]
        public void MatchView_BindsRivalSlotsFromRivalTeamWithoutCreatingThem()
        {
            string view = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            string refs = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Presentation/MatchUiRefs.cs"));
            string slot = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Presentation/AmuletSlotView.cs"));
            StringAssert.Contains("public AmuletSlotView[] RivalAmuletSlots;", refs);
            StringAssert.Contains("RefreshAmuletSlotRow(ui.RivalAmuletSlots, rivalTeam, rivalSide: true)", view);
            StringAssert.Contains("ResolvedAmuletSlotCount", view);
            StringAssert.Contains("public bool RivalSide;", slot);
            StringAssert.Contains("layout.RivalTeam", slot);
            StringAssert.DoesNotContain("new GameObject(\"Rival Amulet", view);
        }

        [Test]
        public void TeamDefinition_DefaultAmuletSlotCountIsFiveAndEditable()
        {
            string team = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Content/TeamDefinition.cs"));
            StringAssert.Contains("public int AmuletSlotCount = 5;", team);
            StringAssert.Contains("ResolvedAmuletSlotCount", team);
        }
    }
}
